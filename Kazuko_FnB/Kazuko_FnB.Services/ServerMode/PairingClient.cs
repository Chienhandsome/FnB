using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Newtonsoft.Json;

namespace Kazuko_FnB.Services.ServerMode
{
    public enum PairingCheckState
    {
        Passed,
        Warning,
        Failed
    }

    /// <summary>Một dòng kết quả kiểm tra khi ghép máy.</summary>
    public sealed class PairingCheck
    {
        public PairingCheckState State { get; set; }
        public string Name { get; set; }
        public string Detail { get; set; }
    }

    /// <summary>
    /// Phía máy con: "Kiểm tra và ghép" (may-chu-may-con/ket-noi.md §3). Mỗi bước là một dòng Đạt hoặc Lỗi kèm cách sửa;
    /// hỏng ở bước nào thì dừng ở đó và giữ nguyên thiết lập cũ.
    /// </summary>
    public sealed class PairingClient
    {
        private const int ConnectTimeoutMs = 4000;
        private const int DiagnoseTimeoutMs = 1000;
        private const int ClockLimitSeconds = 120;

        private readonly Action<PairingCheck> _report;

        public PairingClient(Action<PairingCheck> report)
        {
            _report = report ?? delegate { };
        }

        /// <summary><paramref name="printers"/>: máy in có trên máy này, để báo máy in bếp nào còn thiếu.</summary>
        public bool Run(string address, string code, ICollection<string> printers)
        {
            address = (address ?? "").Trim();
            code = (code ?? "").Replace(" ", "");
            if (address.Length == 0)
                return Fail("Địa chỉ máy chủ", "Hãy nhập địa chỉ đang hiện ở hộp Thêm máy con trên máy chủ.");
            if (code.Length != 6 || !code.All(c => c >= '0' && c <= '9'))
                return Fail("Mã ghép", "Mã ghép gồm 6 số, xem ở hộp Thêm máy con trên máy chủ.");
            if (ServerModeStore.IsOn)
                return Fail("Máy này", "Máy này đang là máy chủ nên không làm máy con được.");

            ServerLink before = KazukoConnection.Link;
            try
            {
                if (Pair(address, code, printers))
                    return true;
            }
            catch (Exception ex) when (ex is IOException || ex is SocketException || ex is CryptographicException || ex is JsonException)
            {
                UserError.WriteLog(ex);
                Fail("Ghép máy", "Máy chủ ngắt giữa chừng. Hãy kiểm tra hộp Thêm máy con còn mở rồi thử lại.");
            }
            KazukoConnection.Join(before);
            return false;
        }

        private bool Pair(string address, string code, ICollection<string> printers)
        {
            IPAddress ip = ClientGate.Resolve(address).FirstOrDefault();
            if (ip == null)
                return Fail("Thấy máy chủ", "Không tìm thấy máy \"" + address + "\" trong mạng. Hãy nhập đúng địa chỉ hiện trên máy chủ.");
            TcpClient tcp = Connect(ip);
            if (tcp == null)
                return Fail("Thấy máy chủ", WhyUnreachable(ip));

            using (var wire = new PairingWire(tcp))
            {
                wire.Send(new PairingMessage { PublicKey = wire.PublicKey, Nonce = wire.Nonce, Version = SharedShop.AppVersion });
                PairingMessage hello = wire.Receive();
                Pass("Thấy máy chủ", hello.Machine + " (" + ip + ")");
                string version = ClientGate.CompareVersions(SharedShop.AppVersion, hello.Version);
                if (version != null)
                    return Fail("Cùng phiên bản", version);
                Pass("Cùng phiên bản", hello.Version);

                wire.Agree(hello.PublicKey, hello.Nonce, true);
                wire.UseCode(code);
                wire.Send(new PairingMessage { Proof = wire.Proof("client"), Sealed = wire.Seal(Environment.MachineName) });
                PairingMessage answer = wire.Receive();
                if (answer.Error != null)
                    return Fail("Mã ghép", ErrorText(answer.Error));
                if (!PairingWire.SameBytes(wire.Proof("server"), answer.Proof))
                    return Fail("Mã ghép", "Máy trả lời không phải máy chủ của quán. Hãy kiểm tra lại địa chỉ.");
                PairingGrant grant = wire.Unseal<PairingGrant>(answer.Sealed);
                Pass("Mã ghép", "Đúng");

                double lag = (grant.ServerNow - DateTime.Now).TotalSeconds;
                var link = new ServerLink(hello.Machine, ip.ToString(), grant.Port, grant.Database, grant.Password, grant.ClientId);
                KazukoConnection.Join(link);
                string open = OpenData(link);
                if (open != null)
                    return Fail("Mở dữ liệu", open);
                Pass("Mở dữ liệu", grant.Database);

                wire.Send(new PairingMessage { Sealed = wire.Seal("ok") });
                PairingMessage done = wire.Receive();
                if (done.Error != null)
                    return Fail("Ghép máy", ErrorText(done.Error));
                wire.Unseal<string>(done.Sealed);
                try
                {
                    ClientModeStore.Save(link);
                }
                catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
                {
                    return Fail("Lưu trên máy này", UserError.Text(ex));
                }

                CheckClock(lag);
                CheckPrinters(link.DatabasePath, printers);
                return true;
            }
        }

        private static string OpenData(ServerLink link)
        {
            if (!ClientGate.CanReach(link.Address, link.Port, ConnectTimeoutMs))
                return "Máy chủ chưa cho nối vào cổng dữ liệu " + link.Port + ". Trên máy chủ, hãy bấm Thôi làm máy chủ rồi bật lại.";
            try
            {
                KazukoConnection.OpenOnce(link.DatabasePath).Dispose();
                return null;
            }
            catch (DataAccessException ex)
            {
                return UserError.Text(ex);
            }
        }

        private void CheckClock(double lagSeconds)
        {
            if (Math.Abs(lagSeconds) <= ClockLimitSeconds)
            {
                Pass("Giờ hai máy", "Khớp");
                return;
            }
            Report(PairingCheckState.Warning, "Giờ hai máy", "Máy này " + (lagSeconds > 0 ? "chậm" : "nhanh") + " "
                + Math.Round(Math.Abs(lagSeconds) / 60) + " phút so với máy chủ. Hãy chỉnh lại giờ Windows. Phiếu vẫn ghi theo giờ máy chủ.");
        }

        private void CheckPrinters(string databasePath, ICollection<string> printers)
        {
            try
            {
                List<string> missing = new KitchenStationService(databasePath).LoadActiveStations()
                    .Where(s => s.DisplayMode != KitchenDisplayMode.Screen && !string.IsNullOrWhiteSpace(s.PrinterName)
                        && !printers.Contains(s.PrinterName, StringComparer.OrdinalIgnoreCase))
                    .Select(s => s.PrinterName).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
                if (missing.Count == 0)
                    Pass("Máy in bếp", "Đủ");
                else
                    Report(PairingCheckState.Warning, "Máy in bếp", "Máy này chưa có: " + string.Join(", ", missing)
                        + ". Hãy cài máy in đúng tên này để in bếp được.");
            }
            catch (DataAccessException ex)
            {
                Report(PairingCheckState.Warning, "Máy in bếp", "Chưa kiểm tra được. " + UserError.Text(ex));
            }
        }

        private static string ErrorText(string error)
        {
            switch (error)
            {
                case PairingErrors.WrongCode: return "Sai mã ghép. Hãy nhập lại đúng 6 số đang hiện trên máy chủ.";
                case PairingErrors.Expired: return "Mã ghép đã hết hạn. Trên máy chủ hãy bấm Tạo mã mới.";
                case PairingErrors.Cancelled: return "Mã ghép không còn dùng được (đã dùng, hoặc nhập sai quá nhiều lần). Trên máy chủ hãy bấm Tạo mã mới.";
                case PairingErrors.Full: return "Key của máy chủ đã hết số máy con. Hãy gỡ bớt máy ở máy chủ, hoặc liên hệ Kivaro để mua thêm.";
                default: return "Máy chủ chưa ghi được máy này vào danh sách. Hãy thử lại.";
            }
        }

        // ------------------------------------------------------------------ nối

        private static TcpClient Connect(IPAddress ip)
        {
            var tcp = new TcpClient(AddressFamily.InterNetwork);
            try
            {
                if (tcp.ConnectAsync(ip, PairingWire.Port).Wait(ConnectTimeoutMs))
                    return tcp;
            }
            catch (AggregateException)
            {
                // Bị từ chối hoặc không có đường đi: WhyUnreachable nói rõ.
            }
            tcp.Close();
            return null;
        }

        /// <summary>Phân biệt ba trường hợp: máy chủ chưa mở hộp Thêm máy con, tường lửa chặn, không có máy nào ở địa chỉ đó.</summary>
        private static string WhyUnreachable(IPAddress ip)
        {
            if (Enumerable.Range(ServerInstaller.FirstPort, ServerInstaller.LastPort - ServerInstaller.FirstPort + 1)
                .AsParallel().WithDegreeOfParallelism(10).Any(p => ClientGate.CanReach(ip.ToString(), p, DiagnoseTimeoutMs)))
                return "Đã thấy máy chủ nhưng chưa ghép được. Trên máy chủ hãy mở Quản trị, Máy chủ và máy con, bấm Thêm máy con.";
            return AnswersOnLan(ip)
                ? "Có máy ở địa chỉ " + ip + " nhưng không nối vào được: tường lửa đang chặn, hoặc máy đó chưa bật làm máy chủ."
                : "Không có máy nào ở địa chỉ " + ip + ". Hãy kiểm tra lại địa chỉ, và hai máy phải cùng một mạng.";
        }

        /// <summary>Hỏi địa chỉ card mạng (ARP): tường lửa chặn cổng thì máy vẫn trả lời câu này.</summary>
        private static bool AnswersOnLan(IPAddress ip)
        {
            var mac = new byte[6];
            int length = mac.Length;
            return SendARP(BitConverter.ToInt32(ip.GetAddressBytes(), 0), 0, mac, ref length) == 0;
        }

        [DllImport("iphlpapi.dll", ExactSpelling = true)]
        private static extern int SendARP(int destination, int source, byte[] mac, ref int length);

        // ------------------------------------------------------------------ báo

        private void Pass(string name, string detail)
        {
            Report(PairingCheckState.Passed, name, detail);
        }

        private bool Fail(string name, string detail)
        {
            Report(PairingCheckState.Failed, name, detail);
            return false;
        }

        private void Report(PairingCheckState state, string name, string detail)
        {
            _report(new PairingCheck { State = state, Name = name, Detail = detail });
        }
    }
}
