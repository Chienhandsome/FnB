using System;
using System.Diagnostics;
using System.IO.Ports;
using System.Threading;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Services.CustomerDisplay
{
    /// <summary>
    /// Giao diện nhỏ cho cây hiển thị giá cổng COM để tách phần gọi ở UI khỏi cổng nối tiếp thật
    /// và cho phép kiểm thử bằng lớp giả không mở cổng COM.
    /// </summary>
    public interface IPoleDisplayWriter
    {
        void NotifyItemAdded(string itemName, decimal quantity, decimal unitPrice, decimal amount, decimal billTotal);
        void NotifyBillTotalChanged(decimal billTotal);
        void NotifyPaymentTotal(decimal totalAmount);
        void Stop();
    }

    /// <summary>
    /// Bộ ghi cây hiển thị giá cổng COM (docs/specs/man-hinh-phu/nghiep-vu.md §6):
    /// - Chỉ mở cổng khi CoCayHienThiGia = 30 và CongSuDung không trống.
    /// - Chạy trên một luồng nền duy nhất, mở-ghi-đóng mỗi lần, ghi chồng thì lần sau thắng (không làm chậm quầy).
    /// - Luồng bán hàng nuốt mọi lỗi; chỉ nút Thử cây giá gọi TestWrite để báo rõ lỗi cổng COM.
    /// </summary>
    public sealed class PoleDisplayWriter : IPoleDisplayWriter, IDisposable
    {
        private static readonly PoleDisplayWriter _instance = new PoleDisplayWriter();
        private static volatile IPoleDisplayWriter _overrideForTest;

        public static PoleDisplayWriter Instance { get { return _instance; } }

        /// <summary>Nguồn ghi hiện hành: trả về lớp giả khi đang chạy selftest, ngược lại trả về <see cref="Instance"/>.</summary>
        public static IPoleDisplayWriter Current { get { return _overrideForTest ?? _instance; } }

        /// <summary>Chỉ dùng cho selftest thay thế bộ ghi cổng COM bằng lớp giả (nhớ gán lại null trong finally).</summary>
        public static IPoleDisplayWriter OverrideForTest
        {
            get { return _overrideForTest; }
            set { _overrideForTest = value; }
        }

        private sealed class PendingWrite
        {
            public string PortName;
            public int BaudRate;
            public byte[] Payload;
        }

        private readonly object _sync = new object();
        private readonly AutoResetEvent _signal = new AutoResetEvent(false);
        private PendingWrite _pending;
        private Thread _worker;
        private volatile bool _stopped;

        public static bool IsConfiguredEnabled()
        {
            return SystemConfig.CoCayHienThiGia && FeatureGate.Has(FeaturePart.ManPhu) && !string.IsNullOrWhiteSpace(SystemConfig.CongSuDung);
        }

        /// <summary>Gọi sau khi thêm món thành công ở quầy: kiểu 2 dòng hiện món vừa thêm, kiểu 1 dòng hiện tổng bill.</summary>
        public void NotifyItemAdded(string itemName, decimal quantity, decimal unitPrice, decimal amount, decimal billTotal)
        {
            if (!IsConfiguredEnabled())
                return;
            string port = (SystemConfig.CongSuDung ?? "").Trim();
            if (SystemConfig.CayHienThiGia1Dong)
                Enqueue(port, PoleDisplayText.OneLineBaudRate, PoleDisplayText.BuildOneLineBytes(billTotal));
            else
                Enqueue(port, PoleDisplayText.TwoLineBaudRate, PoleDisplayText.BuildTwoLineItemBytes(itemName, quantity, unitPrice, amount));
        }

        /// <summary>Gọi mỗi lần tổng bill được tính lại ở quầy (chỉ tác dụng với cây kiểu 1 dòng).</summary>
        public void NotifyBillTotalChanged(decimal billTotal)
        {
            if (!IsConfiguredEnabled() || !SystemConfig.CayHienThiGia1Dong)
                return;
            string port = (SystemConfig.CongSuDung ?? "").Trim();
            Enqueue(port, PoleDisplayText.OneLineBaudRate, PoleDisplayText.BuildOneLineBytes(billTotal));
        }

        /// <summary>Gọi khi bấm Thanh toán: kiểu 2 dòng ghi THANH TOAN / tổng, kiểu 1 dòng ghi tổng.</summary>
        public void NotifyPaymentTotal(decimal totalAmount)
        {
            if (!IsConfiguredEnabled())
                return;
            string port = (SystemConfig.CongSuDung ?? "").Trim();
            if (SystemConfig.CayHienThiGia1Dong)
                Enqueue(port, PoleDisplayText.OneLineBaudRate, PoleDisplayText.BuildOneLineBytes(totalAmount));
            else
                Enqueue(port, PoleDisplayText.TwoLineBaudRate, PoleDisplayText.BuildTwoLinePaymentBytes(totalAmount));
        }

        /// <summary>
        /// Ghi thử ra cổng COM (dùng cho nút "Thử cây giá", nên gọi trên luồng nền).
        /// Trả về false kèm thông báo lỗi rõ ràng nếu không mở/ghi được cổng.
        /// </summary>
        public static bool TestWrite(string portName, bool oneLine, out string errorMessage)
        {
            errorMessage = "";
            string cleanPort = (portName ?? "").Trim();
            if (cleanPort.Length == 0)
            {
                errorMessage = "Chưa cấu hình cổng COM (khóa CongSuDung trong nhóm Thiết bị khác).";
                return false;
            }

            int baud = oneLine ? PoleDisplayText.OneLineBaudRate : PoleDisplayText.TwoLineBaudRate;
            byte[] payload = oneLine
                ? PoleDisplayText.BuildOneLineTestBytes()
                : PoleDisplayText.BuildTwoLineTestBytes();

            try
            {
                WritePortBytes(cleanPort, baud, payload);
                return true;
            }
            catch (Exception ex)
            {
                errorMessage = "Không ghi được ra cổng " + cleanPort + " (" + baud + " bps): " + UserError.Text(ex);
                return false;
            }
        }

        private void Enqueue(string portName, int baudRate, byte[] payload)
        {
            if (string.IsNullOrWhiteSpace(portName) || payload == null || payload.Length == 0)
                return;

            lock (_sync)
            {
                _stopped = false;
                _pending = new PendingWrite
                {
                    PortName = portName.Trim(),
                    BaudRate = baudRate,
                    Payload = payload
                };
                if (_worker == null || !_worker.IsAlive)
                {
                    _worker = new Thread(WorkerLoop)
                    {
                        Name = "KazukoPoleDisplayWriter",
                        IsBackground = true
                    };
                    _worker.Start();
                }
            }
            try { _signal.Set(); }
            catch { }
        }

        private void WorkerLoop()
        {
            while (!_stopped)
            {
                PendingWrite job;
                lock (_sync)
                {
                    job = _pending;
                    _pending = null;
                }

                if (job == null)
                {
                    try { _signal.WaitOne(500); }
                    catch { break; }
                    continue;
                }

                try
                {
                    WritePortBytes(job.PortName, job.BaudRate, job.Payload);
                }
                catch (Exception ex)
                {
                    Trace.TraceWarning("PoleDisplay write failed (" + job.PortName + "): " + ex.Message);
                }
            }
        }

        private static void WritePortBytes(string portName, int baudRate, byte[] payload)
        {
            using (var port = new SerialPort(portName, baudRate, Parity.None, 8, StopBits.One))
            {
                port.WriteTimeout = 1000;
                port.ReadTimeout = 1000;
                port.Open();
                port.Write(payload, 0, payload.Length);
            }
        }

        public void Stop()
        {
            lock (_sync)
            {
                _stopped = true;
                _pending = null;
            }
            try { _signal.Set(); }
            catch { }
        }

        public void Dispose()
        {
            Stop();
            try { _signal.Dispose(); }
            catch { }
        }
    }
}
