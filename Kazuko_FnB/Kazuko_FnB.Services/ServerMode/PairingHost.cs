using System;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Threading.Tasks;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Services.ServerMode
{
    /// <summary>
    /// Phía máy chủ khi "Thêm máy con" (may-chu-may-con/ket-noi.md §3): mã 6 số dùng một lần, hết hạn sau 10 phút, sai 5 lần
    /// thì hủy. Chỉ nghe mạng trong lúc hộp Thêm máy con đang mở.
    /// </summary>
    public sealed class PairingHost : IDisposable
    {
        public static readonly TimeSpan CodeLife = TimeSpan.FromMinutes(10);
        public const int MaxWrong = 5;
        private const int MaxAtOnce = 4;

        private readonly object _sync = new object();
        private readonly string _databasePath;
        private readonly TcpListener _listener;
        private string _code;
        private DateTime _expiresUtc;
        private int _wrong;
        private int _busy;
        private volatile bool _closed;

        /// <summary>Một máy vừa ghép xong (tên máy). Phát trên luồng nền.</summary>
        public event Action<string> Paired;

        /// <summary>Mã vừa bị hủy vì nhập sai quá số lần. Phát trên luồng nền.</summary>
        public event Action CodeCancelled;

        public PairingHost(string databasePath)
            : this(databasePath, IPAddress.Any)
        {
        }

        public PairingHost(string databasePath, IPAddress listenOn)
        {
            if (!KazukoConnection.IsServed(databasePath))
                throw new InvalidOperationException("Dữ liệu đang mở không nằm trong thư mục của máy chủ.");
            _databasePath = databasePath;
            _listener = new TcpListener(listenOn, PairingWire.Port) { ExclusiveAddressUse = true };
        }

        /// <summary>null = đang chờ máy con; ngược lại là câu báo.</summary>
        public string Start()
        {
            try
            {
                _listener.Start();
            }
            catch (SocketException ex)
            {
                UserError.WriteLog(ex);
                return "Cổng " + PairingWire.Port + " đang bị phần mềm khác dùng nên chưa ghép được máy con.";
            }
            Task.Run((Func<Task>)AcceptLoop);
            return null;
        }

        public string NewCode()
        {
            lock (_sync)
            {
                _code = RandomCode();
                _expiresUtc = DateTime.UtcNow + CodeLife;
                _wrong = 0;
                return _code;
            }
        }

        public TimeSpan TimeLeft
        {
            get
            {
                lock (_sync)
                    return _code == null || _expiresUtc <= DateTime.UtcNow ? TimeSpan.Zero : _expiresUtc - DateTime.UtcNow;
            }
        }

        /// <summary>Chỉ để thử: làm mã hết hạn ngay.</summary>
        internal void ExpireNow()
        {
            lock (_sync)
                _expiresUtc = DateTime.UtcNow;
        }

        private static string RandomCode()
        {
            var bytes = new byte[4];
            using (var rng = RandomNumberGenerator.Create())
                while (true)
                {
                    rng.GetBytes(bytes);
                    uint n = BitConverter.ToUInt32(bytes, 0);
                    if (n < 4294000000) // bội của 1.000.000, để mọi mã có cơ hội như nhau
                        return (n % 1000000).ToString("000000");
                }
        }

        private async Task AcceptLoop()
        {
            while (!_closed)
            {
                TcpClient tcp;
                try
                {
                    tcp = await _listener.AcceptTcpClientAsync().ConfigureAwait(false);
                }
                catch (Exception ex) when (ex is ObjectDisposedException || ex is SocketException || ex is InvalidOperationException)
                {
                    if (_closed)
                        return;
                    await Task.Delay(200).ConfigureAwait(false);
                    continue;
                }
                lock (_sync)
                {
                    if (_busy >= MaxAtOnce)
                    {
                        tcp.Close();
                        continue;
                    }
                    _busy++;
                }
                Task ignored = Task.Run(delegate { Serve(tcp); });
            }
        }

        private void Serve(TcpClient tcp)
        {
            try
            {
                using (var wire = new PairingWire(tcp))
                    Talk(wire);
            }
            catch (Exception ex)
            {
                UserError.WriteLog(ex); // máy con ngắt giữa chừng hoặc gửi gói lạ
            }
            finally
            {
                lock (_sync)
                    _busy--;
            }
        }

        private void Talk(PairingWire wire)
        {
            PairingMessage hello = wire.Receive();
            wire.Send(new PairingMessage
            {
                PublicKey = wire.PublicKey,
                Nonce = wire.Nonce,
                Machine = Environment.MachineName,
                Version = SharedShop.AppVersion
            });
            if (ClientGate.CompareVersions(hello.Version, SharedShop.AppVersion) != null)
                return; // máy con tự so và báo
            wire.Agree(hello.PublicKey, hello.Nonce, false);

            PairingMessage ask = wire.Receive();
            string code;
            string error = CheckProof(wire, ask.Proof, out code);
            if (error != null)
            {
                wire.Send(new PairingMessage { Error = error });
                return;
            }
            string machine = wire.Unseal<string>(ask.Sealed);
            if (string.IsNullOrWhiteSpace(machine) || machine.Length > 100)
                throw new InvalidDataException("pairing machine");

            ClientMachine known = Known(machine);
            if ((known == null || known.Removed) && SharedLicence.WhyFull(ClientRegistry.Load().Count) != null)
            {
                wire.Send(new PairingMessage { Error = PairingErrors.Full });
                return;
            }
            // Máy ghép lại thì giữ mã cũ, để danh sách không có hai dòng cho một máy.
            string id = known == null ? DbHelper.NewId() : known.Id;
            ServedData served = KazukoConnection.Served;
            wire.Send(new PairingMessage
            {
                Proof = wire.Proof("server"),
                Sealed = wire.Seal(new PairingGrant
                {
                    Port = served.Port,
                    Database = Path.GetFileName(_databasePath),
                    Password = served.Password,
                    ClientId = id,
                    ServerNow = DateTime.Now
                })
            });

            // Máy con mở thử dữ liệu rồi mới báo xong; hỏng thì mã còn dùng lại được.
            wire.Unseal<string>(wire.Receive().Sealed);
            lock (_sync)
            {
                if (_code != code)
                {
                    wire.Send(new PairingMessage { Error = PairingErrors.Cancelled });
                    return;
                }
                _code = null;
            }
            try
            {
                ClientRegistry.Add(_databasePath, id, machine);
            }
            catch (DataAccessException ex)
            {
                UserError.WriteLog(ex);
                wire.Send(new PairingMessage { Error = PairingErrors.Failed });
                return;
            }
            wire.Send(new PairingMessage { Sealed = wire.Seal("ok") });
            Action<string> h = Paired;
            if (h != null)
                h(machine);
        }

        private string CheckProof(PairingWire wire, byte[] proof, out string code)
        {
            bool cancelled = false;
            lock (_sync)
            {
                code = _code;
                if (code == null)
                    return PairingErrors.Cancelled;
                if (_expiresUtc <= DateTime.UtcNow)
                    return PairingErrors.Expired;
                wire.UseCode(code); // trong khóa: nhiều kết nối cùng lúc cũng không thử được quá 5 mã
                if (PairingWire.SameBytes(wire.Proof("client"), proof))
                    return null;
                if (++_wrong >= MaxWrong)
                {
                    _code = null;
                    cancelled = true;
                }
            }
            Action h = CodeCancelled;
            if (cancelled && h != null)
                h();
            return cancelled ? PairingErrors.Cancelled : PairingErrors.WrongCode;
        }

        private static ClientMachine Known(string machine)
        {
            string active = ClientRegistry.ActiveDatabase();
            return active == null ? null : new ClientRepository(active).FindByMachineName(machine);
        }

        public void Dispose()
        {
            _closed = true;
            _listener.Stop();
        }
    }
}
