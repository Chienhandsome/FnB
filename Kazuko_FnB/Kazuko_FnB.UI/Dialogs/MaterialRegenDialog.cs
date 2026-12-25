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
    /// Hộp thoại modal "Xuất lại định lượng" (KHO HÀNG &gt; Xuất lại định lượng, docs/specs/don-gian-gia-von-dinh-luong.md §5.2):
    /// Từ ngày, Đến ngày (mặc định tháng hiện tại), Mật khẩu (ẩn ký tự, của chính tài khoản đăng nhập), Thực hiện, Hủy bỏ;
    /// thanh tiến độ theo hóa đơn và đồng hồ "Thời gian: N phút M giây" khi chạy.
    /// Thứ tự khi bấm Thực hiện: quyền Sửa → ngày → mật khẩu → hộp Có/Không (mặc định Không) → chạy nền.
    /// </summary>
    internal sealed class MaterialRegenDialog : ThemedDialog, IBusyForm
    {
        internal sealed class ConfirmPromptSpec
        {
            public string Message;
            public MessageBoxButtons Buttons;
            public MessageBoxDefaultButton DefaultButton;
        }

        private readonly UserSession _session;
        private readonly MaterialRegenService _service;
        private readonly Font _bodyFont;

        private readonly Label _lblDesc = new Label { AutoSize = false, UseMnemonic = false, TextAlign = ContentAlignment.TopLeft };
        private readonly Label _lblFrom = new Label { Text = "Từ ngày:", AutoSize = false, UseMnemonic = false, TextAlign = ContentAlignment.MiddleLeft };
        private readonly DateBox _dtFrom = new DateBox(true);
        private readonly Label _lblTo = new Label { Text = "Đến ngày:", AutoSize = false, UseMnemonic = false, TextAlign = ContentAlignment.MiddleLeft };
        private readonly DateBox _dtTo = new DateBox(true);
        private readonly Label _lblPassword = new Label { Text = "Mật khẩu:", AutoSize = false, UseMnemonic = false, TextAlign = ContentAlignment.MiddleLeft };
        private readonly TextBox _txtPassword = new TextBox { UseSystemPasswordChar = true };
        private readonly Label _lblViewOnly = new Label { AutoSize = false, UseMnemonic = false, TextAlign = ContentAlignment.MiddleLeft };
        private readonly ProgressBar _progress = new ProgressBar { Minimum = 0, Maximum = 100, Style = ProgressBarStyle.Continuous, Visible = false };
        private readonly Label _lblProgress = new Label { AutoSize = false, UseMnemonic = false, TextAlign = ContentAlignment.MiddleLeft, Tag = "muted", Visible = false };
        private readonly Label _lblTimer = new Label { AutoSize = false, UseMnemonic = false, TextAlign = ContentAlignment.MiddleRight, Tag = "muted", Visible = false };
        private readonly FlatButton _btnCancel;
        private readonly FlatButton _btnRun;

        private readonly Timer _clock = new Timer { Interval = 500 };
        private readonly Stopwatch _watch = new Stopwatch();
        private volatile bool _busy;

        // Hook kiểm thử UI (selftest).
        internal bool SuppressPopup { get; set; }
        internal Func<ConfirmPromptSpec, bool> ConfirmPromptForTest { get; set; }
        internal Action<string> TestHookAfterBillForTest { get; set; }
        internal Func<UserSession, string> CostRecalcRunnerForTest { get; set; }
        public bool IsBusy { get { return _busy; } }
        internal Label DescriptionLabelForTest { get { return _lblDesc; } }
        internal DateBox FromDateBoxForTest { get { return _dtFrom; } }
        internal DateBox ToDateBoxForTest { get { return _dtTo; } }
        internal TextBox PasswordBoxForTest { get { return _txtPassword; } }
        internal Label ViewOnlyLabelForTest { get { return _lblViewOnly; } }
        internal ProgressBar ProgressForTest { get { return _progress; } }
        internal Label TimerLabelForTest { get { return _lblTimer; } }
        internal FlatButton RunButtonForTest { get { return _btnRun; } }
        internal FlatButton CancelButtonForTest { get { return _btnCancel; } }
        internal ConfirmPromptSpec LastConfirmSpecForTest { get; private set; }
        internal bool PasswordCheckedForTest { get; private set; }
        internal MaterialRegenResult LastResultForTest { get; private set; }
        internal string LastPopupMessageForTest { get; private set; }
        internal bool? LastPopupSucceededForTest { get; private set; }
        internal int PopupCountForTest { get; private set; }

        public MaterialRegenDialog(UserSession session)
            : base(MaterialRegenConstants.DialogTitle, "Sinh lại dòng xuất vật tư theo công thức định lượng hiện tại", 560, 348)
        {
            _session = session ?? AppSession.Current;
            _service = new MaterialRegenService(_session);
            _bodyFont = new Font(ThemeManager.BodyFontName, ThemeManager.BodyFontSize);

            _btnCancel = AddButton("Hủy bỏ", null, delegate
            {
                if (IsBusy)
                    return;
                DialogResult = DialogResult.Cancel;
                Close();
            });
            _btnRun = AddButton("Thực hiện", "primary", delegate { StartExecute(); });
            CancelButton = _btnCancel;
            AcceptButton = _btnRun;

            BuildBody(Dpi);
            InitializeDefaultDates();

            bool canRun = _service.CanRun;
            _btnRun.Enabled = canRun;
            _lblViewOnly.Text = canRun ? "" : MaterialRegenConstants.ViewOnlyNote;
            _lblViewOnly.Visible = !canRun;

            _clock.Tick += delegate { UpdateClock(); };
            ApplyDialogTheme();
            Shown += delegate
            {
                if (_service.CanRun)
                    _txtPassword.Focus();
            };
        }

        internal static ConfirmPromptSpec BuildConfirmSpec(DateTime fromDate, DateTime toDate)
        {
            return new ConfirmPromptSpec
            {
                Message = MaterialRegenRules.BuildConfirmQuestion(fromDate, toDate),
                Buttons = MessageBoxButtons.YesNo,
                DefaultButton = MessageBoxDefaultButton.Button2
            };
        }

        private readonly ThemedCheckBox _includeNeverExported = new ThemedCheckBox
        {
            Text = MaterialRegenConstants.IncludeNeverExportedLabel
        };

        private void BuildBody(float s)
        {
            int outer = (int)(16 * s);
            int innerW = ClientSize.Width - outer * 2;
            int y = (int)(10 * s);

            _lblDesc.Text = MaterialRegenConstants.DialogDescription;
            _lblDesc.Font = _bodyFont;
            _lblDesc.SetBounds(outer, y, innerW, (int)(54 * s));
            Body.Controls.Add(_lblDesc);

            y += (int)(60 * s);
            int labelW = (int)(84 * s);
            int gap = (int)(16 * s);
            int dateW = (innerW - labelW * 2 - gap - (int)(8 * s)) / 2;
            int inputH = (int)(32 * s);

            _lblFrom.Font = _bodyFont;
            _lblFrom.SetBounds(outer, y, labelW, inputH);
            Body.Controls.Add(_lblFrom);

            _dtFrom.Inner.Font = _bodyFont;
            _dtFrom.SetBounds(outer + labelW + (int)(4 * s), y, dateW, inputH);
            Body.Controls.Add(_dtFrom);

            int rightLabelX = _dtFrom.Right + gap;
            _lblTo.Font = _bodyFont;
            _lblTo.SetBounds(rightLabelX, y, labelW, inputH);
            Body.Controls.Add(_lblTo);

            _dtTo.Inner.Font = _bodyFont;
            int toLeft = rightLabelX + labelW + (int)(4 * s);
            _dtTo.SetBounds(toLeft, y, outer + innerW - toLeft, inputH);
            Body.Controls.Add(_dtTo);

            y += inputH + (int)(12 * s);
            _lblPassword.Font = _bodyFont;
            _lblPassword.SetBounds(outer, y, labelW, (int)(28 * s));
            Body.Controls.Add(_lblPassword);

            _txtPassword.Font = _bodyFont;
            _txtPassword.SetBounds(outer + labelW + (int)(4 * s), y + (int)(2 * s), innerW - labelW - (int)(4 * s), (int)(26 * s));
            Body.Controls.Add(_txtPassword);

            y += (int)(34 * s);
            _lblViewOnly.Font = _bodyFont;
            _lblViewOnly.SetBounds(outer, y, innerW, (int)(20 * s));
            Body.Controls.Add(_lblViewOnly);

            // Cùng chỗ với dòng "chỉ xem": người chạy được thì thấy ô này, người chỉ xem thì thấy dòng kia.
            _includeNeverExported.Font = _bodyFont;
            _includeNeverExported.SetBounds(outer, y, innerW, (int)(22 * s));
            _includeNeverExported.Visible = _service.CanRun && FeatureSet.Current().IsPackaged;
            Body.Controls.Add(_includeNeverExported);

            y += (int)(24 * s);
            _progress.SetBounds(outer, y, innerW, (int)(18 * s));
            Body.Controls.Add(_progress);

            y += (int)(22 * s);
            int timerW = (int)(196 * s);
            _lblProgress.Font = _bodyFont;
            _lblProgress.SetBounds(outer, y, Math.Max(40, innerW - timerW - (int)(8 * s)), (int)(22 * s));
            Body.Controls.Add(_lblProgress);

            _lblTimer.Font = _bodyFont;
            _lblTimer.Text = MaterialRegenRules.FormatElapsed(TimeSpan.Zero);
            _lblTimer.SetBounds(outer + innerW - timerW, y, timerW, (int)(22 * s));
            Body.Controls.Add(_lblTimer);
        }

        private void InitializeDefaultDates()
        {
            DateTime serverDate;
            try { serverDate = _service.GetServerDate(); }
            catch (Exception) { serverDate = ServerClock.Today; }

            DateTime from, to;
            MaterialRegenRules.DefaultDateRange(serverDate, out from, out to);
            _dtFrom.NullableValue = from;
            _dtTo.NullableValue = to;
        }

        internal void ApplyDateTextForTest(string fromText, string toText)
        {
            _dtFrom.Inner.Text = fromText ?? "";
            _dtFrom.Commit();
            _dtTo.Inner.Text = toText ?? "";
            _dtTo.Commit();
        }

        /// <summary>
        /// Kiểm tra theo đúng thứ tự §5.2: quyền Sửa → ngày → mật khẩu → hộp Có/Không (mặc định Không) → chạy nền.
        /// Trả false nếu bị chặn ở bất kỳ bước nào hoặc người dùng chọn Không.
        /// </summary>
        internal bool StartExecute()
        {
            if (IsBusy)
                return false;

            LastResultForTest = null;
            LastPopupMessageForTest = null;
            LastPopupSucceededForTest = null;
            LastConfirmSpecForTest = null;
            PasswordCheckedForTest = false;

            // 1. Quyền Sửa.
            if (!_service.CanRun)
            {
                ShowWarning(MaterialRegenConstants.NoPermission);
                return false;
            }

            // 2. Khoảng ngày (kiểm trước mật khẩu).
            _dtFrom.Commit();
            _dtTo.Commit();
            DateTime? fromDate = _dtFrom.NullableValue;
            DateTime? toDate = _dtTo.NullableValue;
            string dateErr = MaterialRegenRules.ValidateDateRange(fromDate, toDate);
            if (dateErr != null)
            {
                ShowWarning(dateErr);
                return false;
            }

            // 3. Mật khẩu của chính tài khoản đang đăng nhập.
            PasswordCheckedForTest = true;
            bool pwdOk;
            try
            {
                pwdOk = _service.CheckPassword(_txtPassword.Text);
            }
            catch (Exception ex)
            {
                ShowWarning(MaterialRegenConstants.ErrorPrefix + ": " + SingleSentence(UserError.Text(ex)));
                return false;
            }

            if (!pwdOk)
            {
                _txtPassword.Text = "";
                _txtPassword.Focus();
                ShowWarning(MaterialRegenConstants.WrongPassword);
                _txtPassword.Focus();
                return false;
            }

            // 4. Hộp xác nhận Có/Không (mặc định Không).
            ConfirmPromptSpec confirmSpec = BuildConfirmSpec(fromDate.Value, toDate.Value);
            LastConfirmSpecForTest = confirmSpec;
            bool confirmed = ConfirmPromptForTest != null
                ? ConfirmPromptForTest(confirmSpec)
                : (!SuppressPopup && Msg.Confirm(this, confirmSpec.Message));
            if (!confirmed)
                return false;

            // 5. Chạy nền MaterialRegenService.Execute (StoreId để rỗng: mọi cửa hàng user được xem, admin tất cả).
            var req = new MaterialRegenRequest
            {
                FromDate = fromDate,
                ToDate = toDate,
                StoreId = "",
                StoreName = "",
                IncludeNeverExported = _includeNeverExported.Visible && _includeNeverExported.Checked
            };

            _busy = true;
            SetInputsEnabled(false);
            UseWaitCursor = true;
            _progress.Value = 0;
            _progress.Visible = true;
            _lblProgress.Text = "Đang xuất lại định lượng...";
            _lblProgress.Visible = true;
            _lblTimer.Visible = true;
            _watch.Reset();
            _watch.Start();
            UpdateClock();
            _clock.Start();

            Action<string> billHook = TestHookAfterBillForTest;
            Func<UserSession, string> costRunner = CostRecalcRunnerForTest;

            Task.Run(delegate
            {
                MaterialRegenResult res;
                try
                {
                    res = _service.Execute(
                        req,
                        (done, total) =>
                        {
                            int pct = total <= 0 ? 100 : (int)(100L * done / total);
                            string msg = string.Format("Đang xử lý hóa đơn {0}/{1}...", done, total);
                            PostToUi(delegate { HandleProgress(pct, msg); });
                        },
                        billHook,
                        costRunner);
                }
                catch (Exception ex)
                {
                    res = MaterialRegenResult.Fail(MaterialRegenConstants.ErrorPrefix + ": " + SingleSentence(UserError.Text(ex)));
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

        private void HandleProgress(int pct, string text)
        {
            if (IsDisposed || !_busy)
                return;
            _progress.Value = Math.Max(0, Math.Min(100, pct));
            if (!string.IsNullOrEmpty(text))
                _lblProgress.Text = text;
        }

        private void HandleCompleted(MaterialRegenResult result)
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

            bool ok = result != null && result.Ok;
            if (ok)
            {
                _progress.Value = 100;
                _lblProgress.Text = "";
                string msg = !string.IsNullOrEmpty(result.Message) ? result.Message : MaterialRegenConstants.DoneMessage;
                bool hasWarn = result.NegativeStockProductCount > 0 || !string.IsNullOrEmpty(result.CostWarning);
                LastPopupMessageForTest = msg;
                LastPopupSucceededForTest = true;
                PopupCountForTest++;
                _busy = false;
                SetInputsEnabled(true);
                if (!SuppressPopup)
                {
                    if (hasWarn)
                        Msg.Warning(this, msg);
                    else
                        Msg.Info(this, msg);
                }
                return;
            }

            string errMsg = result != null && !string.IsNullOrWhiteSpace(result.Message)
                ? result.Message
                : MaterialRegenConstants.ErrorPrefix;
            if (!errMsg.StartsWith(MaterialRegenConstants.ErrorPrefix, StringComparison.Ordinal))
                errMsg = MaterialRegenConstants.ErrorPrefix + ": " + SingleSentence(errMsg);
            _lblProgress.Text = "";
            LastPopupMessageForTest = errMsg;
            LastPopupSucceededForTest = false;
            PopupCountForTest++;
            _busy = false;
            SetInputsEnabled(true);
            if (!SuppressPopup)
                Msg.Warning(this, errMsg);
        }

        private void SetInputsEnabled(bool enabled)
        {
            _dtFrom.Enabled = enabled;
            _dtTo.Enabled = enabled;
            _txtPassword.Enabled = enabled;
            _btnCancel.Enabled = enabled;
            _btnRun.Enabled = enabled && _service.CanRun;
        }

        private void ShowWarning(string message)
        {
            LastPopupMessageForTest = message;
            LastPopupSucceededForTest = false;
            PopupCountForTest++;
            if (!SuppressPopup && !string.IsNullOrEmpty(message))
                Msg.Warning(this, message);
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
            ThemeTokens t = ThemeManager.Current;
            _dtFrom.ApplyTheme(t, t.Background);
            _dtTo.ApplyTheme(t, t.Background);
            _lblViewOnly.ForeColor = t.Danger;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _clock.Stop();
                _clock.Dispose();
                _bodyFont.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
