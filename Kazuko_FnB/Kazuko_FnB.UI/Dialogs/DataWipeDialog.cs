using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Threading.Tasks;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Controls;

namespace Kazuko_FnB.UI.Dialogs
{
    /// <summary>
    /// Hộp thoại Quản trị &gt; Xóa dữ liệu ("admin.wipe", docs/specs/xoa-du-lieu.md §1, §7):
    /// đủ 19 ô chọn chia 2 cột gọn (không cuộn ở 1366x768 DPI 100-125%), ô ngày mốc, ô Tất cả,
    /// ô "Sao lưu trước khi xóa" luôn tích và khóa, ô mật khẩu người đang đăng nhập, nút Thực hiện (danger) và Hủy bỏ.
    /// Không chứa SQL; kiểm quyền, mật khẩu, đếm bản ghi, sao lưu và xóa đều đi qua DataWipeService.
    /// </summary>
    internal sealed class DataWipeDialog : ThemedDialog, IScreenPreview
    {
        private readonly UserSession _session;
        private readonly DataWipeService _service;
        private readonly Font _bodyFont;
        private readonly Font _warningFont;
        private readonly Font _smallFont;
        private readonly Font _iconFont;

        private readonly Panel _pnlWarnIcon = new Panel();
        private readonly Label _lblWarning = new Label { AutoSize = false, UseMnemonic = false, TextAlign = ContentAlignment.MiddleLeft };
        private readonly Label _lblDate = new Label { AutoSize = false, UseMnemonic = false, TextAlign = ContentAlignment.MiddleLeft };
        private readonly DateBox _dtCutoff = new DateBox(true);
        private readonly ThemedCheckBox _chkAll = new ThemedCheckBox { Text = "Tất cả", AutoSize = false, UseMnemonic = false };
        private readonly ThemedCheckBox _chkBackup = new ThemedCheckBox { Text = "Sao lưu trước khi xóa", AutoSize = false, UseMnemonic = false, Checked = true, Enabled = false };
        private readonly ThemedGroupBox _grpTargets = new ThemedGroupBox { Text = "Chọn dữ liệu cần xóa" };
        private readonly List<ThemedCheckBox> _targetBoxes = new List<ThemedCheckBox>(19);
        private readonly Label _lblOpenBillHint = new Label { AutoSize = false, UseMnemonic = false, TextAlign = ContentAlignment.MiddleLeft, Tag = "muted" };
        private readonly Label _lblPassword = new Label { AutoSize = false, UseMnemonic = false, TextAlign = ContentAlignment.MiddleLeft };
        private readonly InputBox _txtPassword = new InputBox { IsPassword = true };
        private readonly Label _lblStatus = new Label { AutoSize = false, UseMnemonic = false, TextAlign = ContentAlignment.MiddleLeft, Tag = "muted" };
        private readonly FlatButton _btnCancel;
        private readonly FlatButton _btnExecute;

        private volatile bool _busy;

        public DataWipeDialog(UserSession session)
            : this(session, null)
        {
        }

        public DataWipeDialog(UserSession session, DataWipeService service)
            : base(DataWipeCatalog.DialogTitle, "Xóa dữ liệu giao dịch cũ theo mốc ngày (luôn sao lưu trước khi xóa)", 650, 512)
        {
            _session = session ?? AppSession.Current;
            _service = service ?? new DataWipeService(_session);
            _bodyFont = new Font(ThemeManager.BodyFontName, ThemeManager.BodyFontSize);
            _warningFont = new Font(ThemeManager.HeadingFontName, ThemeManager.BodyFontSize, FontStyle.Bold);
            _smallFont = new Font(ThemeManager.BodyFontName, ThemeManager.SmallFontSize);
            _iconFont = new Font(ThemeManager.HeadingFontName, ThemeManager.BodyFontSize, FontStyle.Bold);

            _btnCancel = AddButton("Hủy bỏ", null, delegate
            {
                if (_busy)
                    return;
                DialogResult = DialogResult.Cancel;
                Close();
            });
            _btnExecute = AddButton("Thực hiện", "danger", delegate { DoExecute(); });
            CancelButton = _btnCancel;
            AcceptButton = _btnExecute;

            FitBody(650, 396);
            BuildBody(Dpi);

            _chkAll.CheckedChanged += delegate { SyncDateState(); };
            _chkBackup.CheckedChanged += delegate
            {
                if (!_chkBackup.Checked)
                    _chkBackup.Checked = true;
            };

            ApplyAccessState();
            SyncDateState();
            ApplyDialogTheme();
        }

        private void BuildBody(float s)
        {
            Body.Padding = new Padding(0);
            int outer = (int)(16 * s);
            int innerW = Body.ClientSize.Width - outer * 2;

            // Dòng cảnh báo + biểu tượng cảnh báo.
            int iconSz = (int)(22 * s);
            _pnlWarnIcon.SetBounds(outer, (int)(11 * s), iconSz, iconSz);
            _pnlWarnIcon.Paint += PaintWarningIcon;
            Body.Controls.Add(_pnlWarnIcon);

            _lblWarning.Font = _warningFont;
            _lblWarning.Text = "Cảnh báo: Dữ liệu đã xóa không thể hoàn tác (tồn kho, quỹ, công nợ sẽ đổi).";
            _lblWarning.SetBounds(outer + iconSz + (int)(8 * s), (int)(8 * s), innerW - iconSz - (int)(8 * s), (int)(28 * s));
            Body.Controls.Add(_lblWarning);

            // Dòng mốc ngày + Tất cả + Sao lưu trước khi xóa (luôn tích và khóa).
            int rowDateY = (int)(42 * s);
            int rowDateH = (int)(28 * s);
            int lblDateW = (int)(156 * s);
            int dtW = (int)(126 * s);
            int allW = (int)(74 * s);
            int gap = (int)(10 * s);

            _lblDate.Font = _bodyFont;
            _lblDate.Text = "Xóa dữ liệu trước ngày:";
            _lblDate.SetBounds(outer, rowDateY, lblDateW, rowDateH);
            Body.Controls.Add(_lblDate);

            _dtCutoff.Inner.Font = _bodyFont;
            _dtCutoff.SetBounds(outer + lblDateW + (int)(4 * s), rowDateY, dtW, rowDateH);
            Body.Controls.Add(_dtCutoff);

            _chkAll.Font = _bodyFont;
            _chkAll.SetBounds(_dtCutoff.Right + gap, rowDateY, allW, rowDateH);
            Body.Controls.Add(_chkAll);

            int bakX = _chkAll.Right + gap;
            _chkBackup.Font = _bodyFont;
            _chkBackup.Checked = true;
            _chkBackup.Enabled = false;
            _chkBackup.SetBounds(bakX, rowDateY, Math.Max((int)(180 * s), outer + innerW - bakX), rowDateH);
            Body.Controls.Add(_chkBackup);

            // Khung 19 mục chọn chia 2 cột (trái 10 mục, phải 9 mục + chú thích hóa đơn mở).
            int grpY = (int)(80 * s);
            int grpH = (int)(264 * s);
            _grpTargets.Font = _bodyFont;
            _grpTargets.SetBounds(outer, grpY, innerW, grpH);
            Body.Controls.Add(_grpTargets);

            int padX = (int)(14 * s);
            int colGap = (int)(14 * s);
            int colW = (_grpTargets.Width - padX * 2 - colGap) / 2;
            int startY = (int)(22 * s);
            int itemStep = (int)(23 * s);
            int itemH = (int)(22 * s);
            const int leftCount = 10;

            for (int i = 0; i < DataWipeCatalog.OrderedTargets.Length; i++)
            {
                DataWipeTargetInfo info = DataWipeCatalog.OrderedTargets[i];
                bool rightCol = i >= leftCount;
                int row = rightCol ? i - leftCount : i;
                int x = rightCol ? padX + colW + colGap : padX;
                int y = startY + row * itemStep;

                var chk = new ThemedCheckBox
                {
                    Text = info.Label,
                    Tag = info.Target,
                    Font = _bodyFont,
                    AutoSize = false,
                    UseMnemonic = false,
                    Checked = false
                };
                chk.SetBounds(x, y, colW, itemH);
                _targetBoxes.Add(chk);
                _grpTargets.Controls.Add(chk);
            }

            _lblOpenBillHint.Font = _smallFont;
            _lblOpenBillHint.Text = "Xóa hóa đơn gồm cả hóa đơn chưa thanh toán.";
            _lblOpenBillHint.SetBounds(padX + colW + colGap, startY + (leftCount - 1) * itemStep, colW, itemH);
            _grpTargets.Controls.Add(_lblOpenBillHint);

            // Dòng mật khẩu + trạng thái.
            int pwdY = (int)(354 * s);
            int pwdH = (int)(30 * s);
            int lblPwdW = (int)(82 * s);
            int txtPwdW = (int)(292 * s);

            _lblPassword.Font = _bodyFont;
            _lblPassword.Text = "Mật khẩu:";
            _lblPassword.SetBounds(outer, pwdY, lblPwdW, pwdH);
            Body.Controls.Add(_lblPassword);

            _txtPassword.Inner.Font = _bodyFont;
            _txtPassword.Placeholder = "Mật khẩu tài khoản đang đăng nhập";
            _txtPassword.SetBounds(outer + lblPwdW + (int)(4 * s), pwdY, txtPwdW, pwdH);
            Body.Controls.Add(_txtPassword);

            int statusX = _txtPassword.Right + gap;
            _lblStatus.Font = _smallFont;
            _lblStatus.Text = "";
            _lblStatus.SetBounds(statusX, pwdY, Math.Max((int)(120 * s), outer + innerW - statusX), pwdH);
            Body.Controls.Add(_lblStatus);
        }

        private void PaintWarningIcon(object sender, PaintEventArgs e)
        {
            ThemeTokens t = ThemeManager.Current;
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            var rect = new RectangleF(1f, 1f, _pnlWarnIcon.Width - 3f, _pnlWarnIcon.Height - 3f);
            using (var bg = new SolidBrush(t.Danger))
                e.Graphics.FillEllipse(bg, rect);
            using (var fg = new SolidBrush(t.OnPrimary))
            using (var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                e.Graphics.DrawString("!", _iconFont, fg, rect, sf);
        }

        private void ApplyAccessState()
        {
            bool canRun = _service.CanRun;
            if (!canRun)
                _lblWarning.Text = DataWipeRules.AdminRequiredMessage;

            _dtCutoff.Enabled = canRun && !_chkAll.Checked;
            _chkAll.Enabled = canRun;
            _chkBackup.Checked = true;
            _chkBackup.Enabled = false;
            _txtPassword.Enabled = canRun;
            _btnExecute.Enabled = canRun;
            for (int i = 0; i < _targetBoxes.Count; i++)
                _targetBoxes[i].Enabled = canRun;
        }

        private void SyncDateState()
        {
            _dtCutoff.Enabled = !_busy && _service.CanRun && !_chkAll.Checked;
        }

        private DataWipeRequest BuildRequest()
        {
            var req = new DataWipeRequest
            {
                CutoffDate = _chkAll.Checked ? (DateTime?)null : _dtCutoff.NullableValue,
                DeleteAll = _chkAll.Checked,
                BackupBeforeWipe = true,
                Password = _txtPassword.Text ?? ""
            };
            for (int i = 0; i < _targetBoxes.Count; i++)
            {
                if (_targetBoxes[i].Checked && _targetBoxes[i].Tag is DataWipeTarget)
                    req.Targets.Add((DataWipeTarget)_targetBoxes[i].Tag);
            }
            return req;
        }

        private void DoExecute()
        {
            if (_busy || !_service.CanRun)
                return;

            DataWipeRequest request = BuildRequest();
            DataWipePreviewResult preview = _service.Preview(request);
            if (!preview.Ok)
            {
                Msg.Warning(this, preview.ErrorMessage);
                if (preview.IsWrongPassword)
                {
                    _txtPassword.Focus();
                    _txtPassword.Inner.SelectAll();
                }
                return;
            }

            string plannedBackup;
            try
            {
                plannedBackup = System.IO.Path.GetFullPath(_service.ResolveBackupPath(request.BackupFilePath, DateTime.Now));
            }
            catch (Exception ex)
            {
                Msg.Error(this, DatabaseMaintenanceService.ShortErrorMessage("Đường dẫn sao lưu không hợp lệ", ex));
                return;
            }

            string confirmMsg = DataWipeRules.BuildConfirmationMessage(
                request.CutoffDate,
                request.DeleteAll,
                preview.Counts,
                plannedBackup);

            DialogResult ans = Msg.Show(
                this,
                confirmMsg,
                "Xác nhận xóa dữ liệu",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning,
                MessageBoxDefaultButton.Button2);
            if (ans != DialogResult.Yes)
                return;

            request.BackupFilePath = plannedBackup;
            _busy = true;
            SetBusyUi(true, "Đang sao lưu trước khi xóa...");

            Task.Run(delegate
            {
                return _service.Execute(request, status => PostToUi(delegate
                {
                    if (!IsDisposed && _busy)
                        _lblStatus.Text = status ?? "";
                }));
            }).ContinueWith(delegate(Task<DataWipeResult> t)
            {
                DataWipeResult res = t.IsFaulted
                    ? new DataWipeResult
                    {
                        Ok = false,
                        Message = DatabaseMaintenanceService.ShortErrorMessage("Xóa dữ liệu không thành công", t.Exception)
                    }
                    : t.Result;

                PostToUi(delegate { HandleCompleted(res); });
            });
        }

        private void HandleCompleted(DataWipeResult res)
        {
            if (IsDisposed)
            {
                _busy = false;
                return;
            }

            _busy = false;
            SetBusyUi(false, "");

            if (res != null && res.Ok)
            {
                _txtPassword.Text = "";
                Msg.Info(this, res.Message);
                DialogResult = DialogResult.OK;
                Close();
                return;
            }

            string err = res != null && !string.IsNullOrWhiteSpace(res.Message)
                ? res.Message
                : "Xóa dữ liệu không thành công.";
            Msg.Error(this, err);
            if (res != null && res.IsWrongPassword)
            {
                _txtPassword.Focus();
                _txtPassword.Inner.SelectAll();
            }
        }

        private void SetBusyUi(bool busy, string statusText)
        {
            UseWaitCursor = busy;
            bool enabled = !busy && _service.CanRun;
            _chkAll.Enabled = enabled;
            _dtCutoff.Enabled = enabled && !_chkAll.Checked;
            _chkBackup.Checked = true;
            _chkBackup.Enabled = false;
            _txtPassword.Enabled = enabled;
            _btnExecute.Enabled = enabled;
            _btnCancel.Enabled = !busy;
            for (int i = 0; i < _targetBoxes.Count; i++)
                _targetBoxes[i].Enabled = enabled;
            _lblStatus.Text = statusText ?? "";
            Refresh();
        }

        private void PostToUi(Action action)
        {
            if (IsDisposed)
                return;
            if (IsHandleCreated)
            {
                try { BeginInvoke(action); }
                catch (ObjectDisposedException) { }
                catch (InvalidOperationException) { }
                return;
            }
            action();
        }

        public void Preview(string option)
        {
            if (string.IsNullOrEmpty(option))
                return;
            if (string.Equals(option, "all", StringComparison.OrdinalIgnoreCase))
            {
                _chkAll.Checked = true;
                for (int i = 0; i < _targetBoxes.Count; i++)
                    _targetBoxes[i].Checked = i < 4;
            }
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (_busy && e.CloseReason == CloseReason.UserClosing)
            {
                e.Cancel = true;
                return;
            }
            base.OnFormClosing(e);
        }

        protected override void ApplyDialogTheme()
        {
            base.ApplyDialogTheme();
            _lblWarning.ForeColor = ThemeManager.Current.Danger;
            _pnlWarnIcon.BackColor = Body.BackColor;
            _pnlWarnIcon.Invalidate();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _bodyFont.Dispose();
                _warningFont.Dispose();
                _smallFont.Dispose();
                _iconFont.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
