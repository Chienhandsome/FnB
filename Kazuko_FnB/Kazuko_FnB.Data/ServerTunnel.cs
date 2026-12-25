using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Threading.Tasks;

namespace Kazuko_FnB.Data
{
    /// <summary>
    /// Cầu nối trong app giữa thư viện Firebird và máy chủ. Thư viện 2.5.2 đứng hơn 20 giây khi rút dây mạng và không có cách
    /// hủy; đi qua cầu này thì app tự cắt được ngay (may-chu-may-con/ket-noi.md §4). Chỉ nghe trên 127.0.0.1.
    /// </summary>
    internal sealed class ServerTunnel : IDisposable
    {
        private const int ConnectTotalMs = 4500;
        private const int ConnectTryMs = 2250; // dài hơn lúc Windows báo máy chủ từ chối (khoảng 2 giây)
        private const int BufferBytes = 32 * 1024;
        private const uint KeepAliveIdleMs = 5000;
        private const uint KeepAliveStepMs = 1000;

        private volatile ServerLink _link;
        private readonly TcpListener _listener;
        private readonly HashSet<TcpClient> _open = new HashSet<TcpClient>();
        private bool _blocked;
        private volatile bool _closed;

        public ServerTunnel(ServerLink link)
        {
            _link = link;
            _listener = new TcpListener(IPAddress.Loopback, 0);
            _listener.Start();
            LocalPort = ((IPEndPoint)_listener.LocalEndpoint).Port;
            Task.Run((Func<Task>)AcceptLoop);
        }

        public int LocalPort { get; private set; }

        /// <summary>Cùng máy chủ, chỉ đổi tên dữ liệu: giữ cầu nối và cổng cũ.</summary>
        public void Follow(ServerLink link)
        {
            _link = link;
        }

        /// <summary>Cắt mọi kết nối đang mở. Đang chặn thì lần mở mới hỏng ngay, không bắt màn hình chờ mạng.</summary>
        public void Cut(bool blockNew)
        {
            TcpClient[] all;
            lock (_open)
            {
                _blocked = blockNew;
                all = new TcpClient[_open.Count];
                _open.CopyTo(all);
                _open.Clear();
            }
            foreach (TcpClient c in all)
                Reset(c);
        }

        public void Allow()
        {
            lock (_open)
                _blocked = false;
        }

        private async Task AcceptLoop()
        {
            while (!_closed)
            {
                TcpClient near;
                try
                {
                    near = await _listener.AcceptTcpClientAsync().ConfigureAwait(false);
                }
                catch (Exception ex) when (ex is SocketException || ex is ObjectDisposedException || ex is InvalidOperationException)
                {
                    if (_closed)
                        return;
                    await Task.Delay(100).ConfigureAwait(false);
                    continue;
                }
                Task ignored = Carry(near);
            }
        }

        private async Task Carry(TcpClient near)
        {
            TcpClient far = null;
            try
            {
                if (!Track(near))
                    return;
                far = await Connect().ConfigureAwait(false);
                if (far == null)
                    return;
                near.NoDelay = far.NoDelay = true;
                KeepAlive(far.Client);
                NetworkStream a = near.GetStream(), b = far.GetStream();
                Task up = Pump(a, b), down = Pump(b, a);
                // Máy chủ đóng trước: đóng dứt khoát phía thư viện. Đóng êm thì thư viện 2.5.2 nhận trả lời rỗng và coi Commit là xong.
                if (await Task.WhenAny(up, down).ConfigureAwait(false) == down)
                    Reset(near);
            }
            catch (Exception ex) when (IsClosed(ex))
            {
                // Bên kia đóng hoặc app vừa cắt: thư viện Firebird sẽ báo lỗi cho nơi đang gọi.
            }
            finally
            {
                lock (_open)
                {
                    _open.Remove(near);
                    if (far != null)
                        _open.Remove(far);
                }
                near.Close();
                if (far != null)
                    far.Close();
            }
        }

        /// <summary>
        /// Máy chủ đang bận có thể bỏ sót lời gọi nối, và Windows đợi lâu mới gọi lại; nên im lặng thì gọi lại
        /// bằng cổng khác. Chưa gửi lệnh nào nên không làm trùng việc. null = không nối được.
        /// </summary>
        private async Task<TcpClient> Connect()
        {
            Stopwatch time = Stopwatch.StartNew();
            while (time.ElapsedMilliseconds < ConnectTotalMs)
            {
                var far = new TcpClient(AddressFamily.InterNetwork);
                if (!Track(far))
                {
                    far.Close();
                    return null;
                }
                ServerLink link = _link;
                Task connect = far.ConnectAsync(link.Address, link.Port);
                await Task.WhenAny(connect, Task.Delay(ConnectTryMs)).ConfigureAwait(false);
                if (connect.Status == TaskStatus.RanToCompletion && far.Connected)
                    return far;
                Task unobserved = connect.ContinueWith(t => t.Exception, TaskContinuationOptions.OnlyOnFaulted);
                lock (_open)
                    _open.Remove(far);
                far.Close();
                if (connect.IsCompleted)
                    return null; // máy chủ từ chối thẳng: gọi lại cũng vậy, đừng bắt màn hình chờ thêm
            }
            return null;
        }

        private bool Track(TcpClient client)
        {
            lock (_open)
            {
                if (_blocked || _closed)
                    return false;
                _open.Add(client);
                return true;
            }
        }

        private static async Task Pump(NetworkStream from, NetworkStream to)
        {
            var buffer = new byte[BufferBytes];
            try
            {
                int n;
                while ((n = await from.ReadAsync(buffer, 0, buffer.Length).ConfigureAwait(false)) > 0)
                    await to.WriteAsync(buffer, 0, n).ConfigureAwait(false);
            }
            catch (Exception ex) when (IsClosed(ex))
            {
            }
        }

        private static bool IsClosed(Exception ex)
        {
            return ex is IOException || ex is SocketException || ex is ObjectDisposedException || ex is InvalidOperationException
                || ex is NullReferenceException; // TcpClient đóng giữa lúc đang nối
        }

        /// <summary>Windows tự dò kết nối đang im: mất mạng thì đứt sau khoảng 15 giây dù chưa ai theo dõi (lúc đăng nhập).</summary>
        private static void KeepAlive(Socket socket)
        {
            var values = new byte[12];
            BitConverter.GetBytes(1u).CopyTo(values, 0);
            BitConverter.GetBytes(KeepAliveIdleMs).CopyTo(values, 4);
            BitConverter.GetBytes(KeepAliveStepMs).CopyTo(values, 8);
            socket.IOControl(IOControlCode.KeepAliveValues, values, null);
        }

        /// <summary>Đóng dứt khoát, bỏ phần chưa gửi: một lệnh Lưu kẹt trong máy không được tới máy chủ sau khi đã báo đứt.</summary>
        private static void Reset(TcpClient client)
        {
            try
            {
                client.LingerState = new LingerOption(true, 0);
            }
            catch (Exception ex) when (IsClosed(ex))
            {
            }
            client.Close();
        }

        public void Dispose()
        {
            _closed = true;
            _listener.Stop();
            Cut(true);
        }
    }
}
