using System;
using System.Diagnostics;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Controls;

namespace Kazuko_FnB.UI.Dialogs
{
    /// <summary>
    /// Hộp thoại modal "Tính lại giá vốn" (KHO HÀNG &gt; Tính lại giá vốn, docs/specs/don-gian-gia-von-dinh-luong.md §5.1):
    /// tiêu đề và mô tả đúng chữ app gốc, dòng phương pháp tính, nút Thực hiện / Thoát, thanh tiến độ theo tháng
    /// và đồng hồ "Thời gian: N phút M giây" ẩn tới khi bấm Thực hiện. Chạy nền BackgroundWorker; thành công báo
    /// "Chương trình đã thực hiện tính toán xong" rồi đóng hộp; lỗi chỉ cảnh báo một câu, không báo xong, giữ hộp mở.
    /// </summary>
    internal sealed class CostRecalcDialog : ThemedDialog, IBusyForm
    {
        internal const string DialogTitle = "TÍNH LẠI GIÁ VỐN";
        internal const string DialogDescription =
            "Chức năng này sử dụng để đánh giá lại hàng giá trị tồn kho của bạn và cho bạn biết một cách tương đối thực tế nhất lợi nhuận của mình.";
        internal const string MethodText = "Phương pháp tính: BÌNH QUÂN CUỐI KỲ THEO THÁNG";
        internal const string DonePopupMessage = "Chương trình đã thực hiện tính toán xong";
        internal const string ViewOnlyText = "Bạn chỉ có quyền xem.";

        private readonly UserSession _session;
        private readonly CostRecalcService _service;
        private readonly Font _bodyFont;
        private readonly Font _methodFont;

        private readonly Label _lblDesc = new Label { AutoSize = false, UseMnemonic = false, TextAlign = ContentAlignment.TopLeft };
        private readonly Label _lblMethod = new Label { AutoSize = false, UseMnemonic = false, TextAlign = ContentAlignment.MiddleLeft };
        private readonly Label _lblViewOnly = new Label { AutoSize = false, UseMnemonic = false, TextAlign = ContentAlignment.MiddleLeft };
        private readonly ProgressBar _progress = new ProgressBar { Minimum = 0, Maximum = 100, Style = ProgressBarStyle.Continuous, Visible = false };
        private readonly Label _lblTimer = new Label { AutoSize = false, UseMnemonic = false, TextAlign = ContentAlignment.MiddleLeft, Tag = "muted", Visible = false };
        private readonly FlatButton _btnExit;
        private readonly FlatButton _btnRun;

        private readonly Timer _clock = new Timer { Interval = 500 };
        private readonly Stopwatch _watch = new Stopwatch();
        private volatile bool _busy;

        // Hook kiểm thử UI (selftest).
        internal bool SuppressPopup { get; set; }
        internal Action TestHookAfterWriteForTest { get; set; }
        public bool IsBusy { get { return _busy; } }
        internal Label DescriptionLabelForTest { get { return _lblDesc; } }
        internal Label MethodLabelForTest { get { return _lblMethod; } }
        internal Label ViewOnlyLabelForTest { get { return _lblViewOnly; } }
        internal ProgressBar ProgressForTest { get { return _progress; } }
        internal Label TimerLabelForTest { get { return _lblTimer; } }
        internal FlatButton RunButtonForTest { get { return _btnRun; } }
        internal FlatButton ExitButtonForTest { get { return _btnExit; } }
        internal CostRecalcResult LastResultForTest { get; private set; }
        internal string LastPopupMessageForTest { get; private set; }
        internal bool? LastPopupSucceededForTest { get; private set; }
        internal bool SuccessPopupShownForTest { get; private set; }
        internal int PopupCountForTest { get; private set; }
        internal int ProgressReportCountForTest { get; private set; }
        internal int LastProgressValueForTest { get; private set; }
        internal string LastTimerTextForTest { get; private set; }
        internal bool ClosedAfterSuccessForTest { get; private set; }

        public CostRecalcDialog(UserSession session)
            : base(DialogTitle, "Đánh giá lại giá trị tồn kho theo tháng", 520, 296)
        {
            _session = session ?? AppSession.Current;
            _service = new CostRecalcService(_session);
            _bodyFont = new Font(ThemeManager.BodyFontName, ThemeManager.BodyFontSize);
            _methodFont = new Font(ThemeManager.HeadingFontName, ThemeManager.BodyFontSize, FontStyle.Bold);

            _btnExit = AddButton("Đóng", null, delegate
            {
                if (IsBusy)
                    return;
                DialogResult = DialogResult.Cancel;
                Close();
            });
            _btnRun = AddButton("Thực hiện", "primary", delegate { StartRun(); });
            CancelButton = _btnExit;
            AcceptButton = _btnRun;

            BuildBody(Dpi);

            bool canRun = _service.CanRun;
            _btnRun.Enabled = canRun;
            _lblViewOnly.Text = canRun ? "" : ViewOnlyText;
            _lblViewOnly.Visible = !canRun;

            _clock.Tick += delegate { UpdateClock(); };
            ApplyDialogTheme();
        }

        private void BuildBody(float s)
        {
            int outer = (int)(16 * s);
            int innerW = ClientSize.Width - outer * 2;
            int y = (int)(12 * s);

            _lblDesc.Text = DialogDescription;
            _lblDesc.Font = _bodyFont;
            _lblDesc.SetBounds(outer, y, innerW, (int)(56 * s));
            Body.Controls.Add(_lblDesc);

            y += (int)(62 * s);
            _lblMethod.Text = MethodText;
            _lblMethod.Font = _methodFont;
            _lblMethod.SetBounds(outer, y, innerW, (int)(24 * s));
            Body.Controls.Add(_lblMethod);

            y += (int)(28 * s);
            _lblViewOnly.Font = _bodyFont;
            _lblViewOnly.SetBounds(outer, y, innerW, (int)(22 * s));
            Body.Controls.Add(_lblViewOnly);

            y += (int)(26 * s);
            _progress.SetBounds(outer, y, innerW, (int)(20 * s));
            Body.Controls.Add(_progress);

            y += (int)(26 * s);
            _lblTimer.Font = _bodyFont;
            _lblTimer.Text = MaterialRegenRules.FormatElapsed(TimeSpan.Zero);
            _lblTimer.SetBounds(outer, y, innerW, (int)(22 * s));
            Body.Controls.Add(_lblTimer);
        }

        /// <summary>Bắt đầu chạy nền tính lại giá vốn. Trả false nếu không có quyền Sửa hoặc đang chạy.</summary>
        internal bool StartRun()
        {
            if (!_service.CanRun || IsBusy)
                return false;

            LastResultForTest = null;
            LastPopupMessageForTest = null;
            LastPopupSucceededForTest = null;
            SuccessPopupShownForTest = false;
            ProgressReportCountForTest = 0;
            LastProgressValueForTest = 0;
            LastTimerTextForTest = "";
            ClosedAfterSuccessForTest = false;

            _busy = true;
            _btnRun.Enabled = false;
            _btnExit.Enabled = false;
            UseWaitCursor = true;

            _progress.Value = 0;
            _progress.Visible = true;
            _lblTimer.Visible = true;
            _watch.Reset();
            _watch.Start();
            UpdateClock();
            _clock.Start();

            Action hook = TestHookAfterWriteForTest;
            Task.Run(delegate
            {
                CostRecalcResult res;
                try
                {
                    res = _service.Run(
                        (done, total) =>
                        {
                            int pct = total <= 0 ? 100 : (int)(100L * done / total);
                            PostToUi(delegate { HandleProgress(pct); });
                        },
                        hook);
                }
                catch (Exception ex)
                {
                    res = CostRecalcResult.Fail("Không tính lại được giá vốn: " + SingleSentence(UserError.Text(ex)));
                }
                PostToUi(delegate { HandleCompleted(res); });
            });
            return true;
        }

        private void PostToUi(Action action)
        {
            if (IsDisposed)
            {
                _busy = false;
                return;
            }
            if (IsHandleCreated)
            {
                try { BeginInvoke(action); }
                catch (ObjectDisposedException) { _busy = false; }
                catch (InvalidOperationException) { _busy = false; }
                return;
            }
            action();
        }

        private void HandleProgress(int pct)
        {
            if (IsDisposed || !_busy)
                return;
            ProgressReportCountForTest++;
            _progress.Value = Math.Max(0, Math.Min(100, pct));
        }

        private void HandleCompleted(CostRecalcResult result)
        {
            if (IsDisposed)
            {
                _busy = false;
                return;
            }

            _clock.Stop();
            _watch.Stop();
            UpdateClock();
            UseWaitCursor = false;

            LastResultForTest = result;

            if (result != null && result.Ok)
            {
                _progress.Value = 100;
                LastProgressValueForTest = _progress.Value;
                LastTimerTextForTest = _lblTimer.Text;
                LastPopupMessageForTest = DonePopupMessage;
                LastPopupSucceededForTest = true;
                SuccessPopupShownForTest = true;
                PopupCountForTest++;
                _busy = false;
                if (!SuppressPopup)
                    Msg.Info(this, DonePopupMessage);
                ClosedAfterSuccessForTest = true;
                DialogResult = DialogResult.OK;
                Close();
                return;
            }

            string errMsg = result != null && !string.IsNullOrWhiteSpace(result.Message)
                ? SingleSentence(result.Message)
                : "Không tính lại được giá vốn.";
            LastProgressValueForTest = _progress.Value;
            LastTimerTextForTest = _lblTimer.Text;
            LastPopupMessageForTest = errMsg;
            LastPopupSucceededForTest = false;
            PopupCountForTest++;
            _busy = false;
            _btnRun.Enabled = _service.CanRun;
            _btnExit.Enabled = true;
            if (!SuppressPopup)
                Msg.Warning(this, errMsg);
        }

        private void UpdateClock()
        {
            _lblTimer.Text = MaterialRegenRules.FormatElapsed(_watch.Elapsed);
        }

        private static string SingleSentence(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
                return "Có lỗi không xác định.";
            return text.Replace("\r", " ").Replace("\n", " ").Trim();
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (IsBusy && e.CloseReason == CloseReason.UserClosing)
            {
                e.Cancel = true;
                return;
            }
            base.OnFormClosing(e);
        }

        protected override void ApplyDialogTheme()
        {
            base.ApplyDialogTheme();
            _lblViewOnly.ForeColor = ThemeManager.Current.Danger;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _clock.Stop();
                _clock.Dispose();
                _bodyFont.Dispose();
                _methodFont.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
