using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Printing;

namespace Kazuko_FnB.UI
{
    /// <summary>
    /// Bộ đếm ngược và thanh tiến trình tự in chế biến của màn Sử dụng dịch vụ (docs/specs/tu-in-che-bien/index.md):
    /// - Chỉ chạy khi SuDungChucNangInXuongBep và TuDongInPhaCheSauKhiGoiMon cùng bật.
    /// - Đếm ThoiGianTuDongIn giây (mặc định 10) sau mỗi lần thêm/tăng/giảm/đặt SL/xóa món; 0 giây thì in ngay.
    /// - Nhớ ID hóa đơn đang đếm để in đúng hóa đơn đó khi hết giờ hoặc trước khi đổi bàn, tải lại, thanh toán,
    ///   chuyển/gộp bàn, rời màn, đăng xuất, đóng app. Lỗi báo một lần cho mỗi lần tự in.
    /// </summary>
    internal sealed partial class ServiceOrderView
    {
        private readonly Timer _autoPrintTimer = new Timer();
        private readonly Stopwatch _autoPrintWatch = new Stopwatch();
        private AutoKitchenProgressBar _autoPrintBar;
        private string _autoPrintBillId;
        private int _autoPrintTotalMs;
        private bool _autoPrintActive;
        private bool _autoPrintRunning;
        private Form _autoPrintHostForm;

        internal Timer AutoPrintTimerForTest { get { return _autoPrintTimer; } }
        internal Control AutoPrintProgressBarForTest { get { return _autoPrintBar; } }
        internal Panel BottomPanelForTest { get { return _bottomPanel; } }
        internal float AutoPrintProgressForTest { get { return _autoPrintBar != null ? _autoPrintBar.Progress : 0f; } }
        internal Color AutoPrintFillColorForTest { get { return _autoPrintBar != null ? _autoPrintBar.FillColor : Color.Empty; } }
        internal Color AutoPrintTrackColorForTest { get { return _autoPrintBar != null ? _autoPrintBar.TrackColor : Color.Empty; } }
        internal string AutoPrintBillIdForTest { get { return _autoPrintBillId; } }
        internal bool IsAutoPrintCountingForTest { get { return _autoPrintActive; } }
        internal string LastAutoPrintErrorForTest { get; private set; }
        internal int AutoPrintErrorAlertCountForTest { get; private set; }

        internal void ResetAutoPrintErrorStatsForTest()
        {
            LastAutoPrintErrorForTest = null;
            AutoPrintErrorAlertCountForTest = 0;
            LastWarningForTest = null;
        }

        private void InitAutoKitchenPrint(float s)
        {
            _autoPrintBar = new AutoKitchenProgressBar
            {
                Dock = DockStyle.Bottom,
                Height = Math.Max(10, (int)(12 * s)),
                Visible = false
            };
            _autoPrintTimer.Interval = 100;
            _autoPrintTimer.Tick += OnAutoKitchenPrintTick;
            ParentChanged += OnAutoPrintParentChanged;
        }

        private void ApplyAutoKitchenPrintTheme(ThemeTokens t)
        {
            if (_autoPrintBar == null || t == null)
                return;
            _autoPrintBar.TrackColor = Draw.Mix(t.Surface, t.Border, 0.35f);
            _autoPrintBar.FillColor = t.Primary;
            _autoPrintBar.BorderColor = t.Border;
            _autoPrintBar.Invalidate();
        }

        private void OnAutoPrintParentChanged(object sender, EventArgs e)
        {
            AttachAutoPrintHostForm();
        }

        private void AttachAutoPrintHostForm()
        {
            Form host = IsDisposed ? null : FindForm();
            if (host == _autoPrintHostForm)
                return;
            DetachAutoPrintHostForm();
            _autoPrintHostForm = host;
            if (_autoPrintHostForm != null)
                _autoPrintHostForm.FormClosing += OnAutoPrintHostFormClosing;
        }

        private void DetachAutoPrintHostForm()
        {
            if (_autoPrintHostForm != null)
            {
                _autoPrintHostForm.FormClosing -= OnAutoPrintHostFormClosing;
                _autoPrintHostForm = null;
            }
        }

        private void OnAutoPrintHostFormClosing(object sender, FormClosingEventArgs e)
        {
            if (!e.Cancel)
                FlushAutoKitchenPrintIfPending();
        }

        private void OnOrderItemsChangedForAutoPrint()
        {
            if (IsDisposed)
                return;
            if (!KitchenPrintCoordinator.IsAutoPrintEnabled())
            {
                StopAutoKitchenPrint();
                return;
            }
            if (_currentBill == null || string.IsNullOrEmpty(_currentBill.Id) || _currentBill.PaidFlag != 0)
                return;

            if (_autoPrintActive && !string.Equals(_autoPrintBillId, _currentBill.Id, StringComparison.Ordinal))
                FlushAutoKitchenPrintIfPending();

            int delaySeconds = KitchenPrintCoordinator.AutoPrintDelaySeconds;
            if (delaySeconds <= 0)
            {
                StopAutoKitchenPrint();
                ExecuteAutoKitchenPrintForBill(_currentBill.Id);
                return;
            }

            AttachAutoPrintHostForm();
            _autoPrintBillId = _currentBill.Id;
            _autoPrintTotalMs = delaySeconds * 1000;
            _autoPrintActive = true;
            _autoPrintWatch.Restart();
            if (_autoPrintBar != null && !_autoPrintBar.IsDisposed)
            {
                _autoPrintBar.Progress = 1f;
                _autoPrintBar.Visible = true;
            }
            if (!_autoPrintTimer.Enabled)
                _autoPrintTimer.Start();
        }

        private void OnAutoKitchenPrintTick(object sender, EventArgs e)
        {
            if (!_autoPrintActive || IsDisposed)
            {
                StopAutoKitchenPrint();
                return;
            }
            if (!KitchenPrintCoordinator.IsAutoPrintEnabled())
            {
                StopAutoKitchenPrint();
                return;
            }

            long elapsed = _autoPrintWatch.ElapsedMilliseconds;
            if (elapsed >= _autoPrintTotalMs)
            {
                FlushAutoKitchenPrintIfPending();
                return;
            }

            if (_autoPrintBar != null && !_autoPrintBar.IsDisposed)
            {
                float ratio = 1f - (float)elapsed / _autoPrintTotalMs;
                _autoPrintBar.Progress = Math.Max(0f, Math.Min(1f, ratio));
            }
        }

        /// <summary>
        /// Nếu bộ đếm đang chạy thì dừng đếm và in ngay phần chưa in của hóa đơn đang nhớ ID.
        /// Không đang đếm thì không làm gì.
        /// </summary>
        internal void FlushAutoKitchenPrintIfPending()
        {
            if (!_autoPrintActive || _autoPrintRunning || IsDisposed)
                return;

            string billId = _autoPrintBillId;
            StopAutoKitchenPrint();

            if (!KitchenPrintCoordinator.IsAutoPrintEnabled() || string.IsNullOrEmpty(billId))
                return;

            ExecuteAutoKitchenPrintForBill(billId);
        }

        private void StopAutoKitchenPrint()
        {
            _autoPrintActive = false;
            _autoPrintBillId = null;
            _autoPrintTotalMs = 0;
            _autoPrintWatch.Reset();
            if (_autoPrintTimer.Enabled)
                _autoPrintTimer.Stop();
            if (_autoPrintBar != null && !_autoPrintBar.IsDisposed)
            {
                _autoPrintBar.Progress = 0f;
                _autoPrintBar.Visible = false;
            }
        }

        private void ExecuteAutoKitchenPrintForBill(string billId)
        {
            if (_autoPrintRunning || IsDisposed || string.IsNullOrEmpty(billId))
                return;
            if (!KitchenPrintCoordinator.IsAutoPrintEnabled())
                return;

            _autoPrintRunning = true;
            try
            {
                IList<string> errors = null;
                _kitchenPrintCoordinator.RunKitchenPrint(
                    this,
                    null,
                    _service,
                    _session,
                    billId,
                    true,
                    true,
                    SuppressPopup,
                    KitchenPrinterStoreForTest,
                    PrintOutputHandlerForTest,
                    KitchenTemplateOverrideForTest,
                    null,
                    delegate (string msg) { LastPrintMessageForTest = msg; },
                    null,
                    delegate (IList<string> errs) { errors = errs; },
                    DefaultWindowsPrinterForTest);

                if (errors != null && errors.Count > 0)
                {
                    string summary = string.Join(Environment.NewLine, new List<string>(errors).ToArray());
                    LastAutoPrintErrorForTest = summary;
                    AutoPrintErrorAlertCountForTest++;
                    ShowWarning(summary);
                }
            }
            finally
            {
                _autoPrintRunning = false;
            }
        }

        private void DisposeAutoKitchenPrint()
        {
            ParentChanged -= OnAutoPrintParentChanged;
            DetachAutoPrintHostForm();
            StopAutoKitchenPrint();
            _autoPrintTimer.Tick -= OnAutoKitchenPrintTick;
            _autoPrintTimer.Dispose();
        }

        /// <summary>Thanh tiến trình tự vẽ theo ThemeTokens, chạy từ đầy (1.0) về rỗng (0.0).</summary>
        private sealed class AutoKitchenProgressBar : Control
        {
            private float _progress;

            public Color TrackColor { get; set; }
            public Color FillColor { get; set; }
            public Color BorderColor { get; set; }

            public float Progress
            {
                get { return _progress; }
                set
                {
                    float clamped = Math.Max(0f, Math.Min(1f, value));
                    if (Math.Abs(clamped - _progress) < 0.0005f)
                        return;
                    _progress = clamped;
                    Invalidate();
                }
            }

            public AutoKitchenProgressBar()
            {
                SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint
                    | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
                TabStop = false;
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                int w = ClientSize.Width;
                int h = ClientSize.Height;
                if (w <= 0 || h <= 0)
                    return;

                using (var trackBrush = new SolidBrush(TrackColor))
                    e.Graphics.FillRectangle(trackBrush, 0, 0, w, h);

                int fillW = (int)Math.Round(w * _progress);
                if (fillW > 0)
                {
                    using (var fillBrush = new SolidBrush(FillColor))
                        e.Graphics.FillRectangle(fillBrush, 0, 0, Math.Min(w, fillW), h);
                }

                using (var pen = new Pen(BorderColor, 1f))
                    e.Graphics.DrawLine(pen, 0, 0, w, 0);
            }
        }
    }
}
