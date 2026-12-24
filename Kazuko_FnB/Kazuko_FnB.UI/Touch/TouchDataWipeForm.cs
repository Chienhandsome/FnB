using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Controls;
using Kazuko_FnB.UI.Dialogs;

namespace Kazuko_FnB.UI.Touch
{
    /// <summary>
    /// Xóa dữ liệu bản cảm ứng (docs/specs/pos-cam-ung/man-dot-4.md §4). Dùng chung <see cref="DataWipeService"/> và
    /// <see cref="DataWipeAction"/> với hộp desktop. Bàn phím ảo chỉ hiện khi chạm ô mật khẩu.
    /// </summary>
    internal sealed class TouchDataWipeForm : BaseForm, IBusyForm
    {
        private readonly DataWipeService _service;
        private readonly Label _lblTitle = new Label { Text = "XÓA DỮ LIỆU", TextAlign = ContentAlignment.MiddleCenter };
        private readonly Label _lblWarning = new Label { TextAlign = ContentAlignment.MiddleLeft, UseMnemonic = false };
        private readonly Label _lblDate = new Label { Text = "Xóa dữ liệu trước ngày", TextAlign = ContentAlignment.MiddleLeft };
        private readonly DateBox _date = new DateBox(true);
        private readonly TouchCheckBox _all = new TouchCheckBox { Text = "Tất cả" };
        private readonly TouchCheckBox _backup = new TouchCheckBox { Text = "Sao lưu trước khi xóa", Checked = true, Enabled = false };
        private readonly List<TouchCheckBox> _targets = new List<TouchCheckBox>();
        private readonly Label _lblPassword = new Label { Text = "Mật khẩu", TextAlign = ContentAlignment.MiddleLeft };
        private readonly TextBox _password = new TextBox { UseSystemPasswordChar = true };
        private readonly Label _lblHint = new Label { Text = "Xóa hóa đơn gồm cả hóa đơn chưa thanh toán.", TextAlign = ContentAlignment.MiddleLeft };
        private readonly Label _lblStatus = new Label { TextAlign = ContentAlignment.MiddleLeft };
        private readonly TouchButton _btnExecute = new TouchButton { Text = "THỰC HIỆN" };
        private readonly TouchButton _btnCancel = new TouchButton { Text = "HỦY BỎ" };
        private readonly TouchQwertyKeyboard _keyboard = new TouchQwertyKeyboard { Visible = false };
        private readonly Font _titleFont;
        private readonly Font _textFont;
        private readonly Font _btnFont;
        private bool _busy;
        public bool IsBusy { get { return _busy; } }
        private readonly bool _built;

        public TouchDataWipeForm(UserSession session)
        {
            _service = new DataWipeService(session);
            Text = DataWipeCatalog.DialogTitle;
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            Bounds = Screen.PrimaryScreen.Bounds;
            DoubleBuffered = true;
            BackColor = TouchPalette.DialogBackground;

            _titleFont = TouchPalette.CreateHeadingFont(2.2f, FontStyle.Bold);
            _textFont = TouchPalette.CreateHeadingFont(1.5f, FontStyle.Regular);
            _btnFont = TouchPalette.CreateHeadingFont(1.8f, FontStyle.Bold);

            _lblTitle.Font = _titleFont;
            _lblTitle.BackColor = TouchPalette.PayHeaderBack;
            _lblTitle.ForeColor = TouchPalette.TextLight;
            Controls.Add(_keyboard);
            Controls.Add(_lblTitle);

            _lblWarning.Text = _service.CanRun
                ? "Cảnh báo: Dữ liệu đã xóa không thể hoàn tác (tồn kho, quỹ, công nợ sẽ đổi)."
                : DataWipeRules.AdminRequiredMessage;
            foreach (Control c in new Control[] { _lblWarning, _lblDate, _lblPassword, _lblHint, _lblStatus })
            {
                c.Font = _textFont;
                Controls.Add(c);
            }
            _lblWarning.ForeColor = TouchPalette.StationWarnFore;

            _date.Inner.Font = _textFont;
            Controls.Add(_date);
            AddCheck(_all);
            AddCheck(_backup);
            foreach (DataWipeTargetInfo info in DataWipeCatalog.OrderedTargets)
            {
                var box = new TouchCheckBox { Text = info.Label, Tag = info.Target };
                _targets.Add(box);
                AddCheck(box);
            }
            _all.CheckedChanged += delegate { SyncEnabled(); };

            _password.Font = _textFont;
            _password.Enter += delegate { ShowKeyboard(); };
            _password.Click += delegate { ShowKeyboard(); };
            Controls.Add(_password);
            _keyboard.AttachTarget(delegate { return _password; });
            _keyboard.CloseRequested += delegate { _keyboard.Visible = false; };

            StyleButton(_btnExecute, TouchPalette.NumpadCancelBack, Execute);
            StyleButton(_btnCancel, TouchPalette.NeutralButtonBack, Close);

            _built = true;
            SyncEnabled();
            PerformLayout();
            Shown += delegate { _btnCancel.Focus(); };
        }

        private void AddCheck(TouchCheckBox box)
        {
            box.Font = _textFont;
            box.BackColor = BackColor;
            box.ForeColor = TouchPalette.ReadableForeColor(BackColor);
            box.MarkColor = TouchPalette.LoginBackground;
            Controls.Add(box);
        }

        private void StyleButton(TouchButton button, Color back, Action click)
        {
            button.Font = _btnFont;
            button.FillColor = back;
            button.ForeColor = TouchPalette.TextLight;
            button.Click += delegate { click(); };
            Controls.Add(button);
        }

        private void ShowKeyboard()
        {
            if (_busy || !_password.Enabled)
                return;
            _keyboard.Visible = true;
            _keyboard.BringToFront();
        }

        private void SyncEnabled()
        {
            bool enabled = !_busy && _service.CanRun;
            _all.Enabled = enabled;
            _date.Enabled = enabled && !_all.Checked;
            _password.Enabled = enabled;
            _btnExecute.Enabled = enabled;
            _btnCancel.Enabled = !_busy;
            foreach (TouchCheckBox box in _targets)
                box.Enabled = enabled;
        }

        private void Execute()
        {
            if (_busy || !_service.CanRun)
                return;
            _keyboard.Visible = false;

            var request = new DataWipeRequest
            {
                CutoffDate = _all.Checked ? (DateTime?)null : _date.NullableValue,
                DeleteAll = _all.Checked,
                BackupBeforeWipe = true,
                Password = _password.Text ?? ""
            };
            foreach (TouchCheckBox box in _targets)
            {
                if (box.Checked)
                    request.Targets.Add((DataWipeTarget)box.Tag);
            }

            DataWipeAction.Run(this, _service, request,
                delegate(bool busy, string status)
                {
                    _busy = busy;
                    UseWaitCursor = busy;
                    _lblStatus.Text = status;
                    SyncEnabled();
                    Refresh();
                },
                status => _lblStatus.Text = status,
                delegate
                {
                    _password.Focus();
                    _password.SelectAll();
                    ShowKeyboard();
                },
                delegate
                {
                    _password.Text = "";
                    Close();
                });
        }

        protected override void OnLayout(LayoutEventArgs levent)
        {
            base.OnLayout(levent);
            if (!_built)
                return;
            float s = DeviceDpi / 96f;
            int w = ClientSize.Width;
            int h = ClientSize.Height;
            int pad = Math.Max(6, (int)(8 * s));
            int titleH = Math.Max(44, (int)(52 * s));
            int rowH = (int)(40 * s);
            int buttonH = Math.Max(52, (int)(60 * s));
            int content = Math.Min(w - pad * 4, (int)(1100 * s));
            int left = (w - content) / 2;

            _lblTitle.SetBounds(pad, pad, w - pad * 2, titleH);
            int y = pad * 2 + titleH;
            _lblWarning.SetBounds(left, y, content, rowH);
            y += rowH;
            _lblDate.SetBounds(left, y, (int)(230 * s), rowH);
            _date.SetBounds(left + (int)(234 * s), y + (int)(3 * s), (int)(180 * s), rowH - (int)(6 * s));
            _all.SetBounds(_date.Right + pad * 2, y, (int)(130 * s), rowH);
            _backup.SetBounds(_all.Right + pad, y, left + content - _all.Right - pad, rowH);
            y += rowH + pad;
            // Mật khẩu nằm trên các ô chọn để bàn phím ảo không che.
            _lblPassword.SetBounds(left, y, (int)(120 * s), rowH);
            int boxH = _password.PreferredHeight;
            _password.SetBounds(left + (int)(124 * s), y + (rowH - boxH) / 2, (int)(290 * s), boxH);
            _lblStatus.SetBounds(_password.Right + pad * 2, y, left + content - _password.Right - pad * 2, rowH);
            y += rowH + pad;

            const int leftCount = 10;
            int colW = (content - pad * 2) / 2;
            int buttonY = h - pad - buttonH;
            int itemH = Math.Min(rowH, Math.Max(24, (buttonY - pad - y) / leftCount));
            for (int i = 0; i < _targets.Count; i++)
            {
                bool right = i >= leftCount;
                _targets[i].SetBounds(left + (right ? colW + pad * 2 : 0), y + (right ? i - leftCount : i) * itemH, colW, itemH);
            }
            _lblHint.SetBounds(left + colW + pad * 2, y + (leftCount - 1) * itemH, colW, itemH);

            int bw = (content - pad) / 2;
            _btnCancel.SetBounds(left, buttonY, bw, buttonH);
            _btnExecute.SetBounds(left + bw + pad, buttonY, bw, buttonH);

            int keyboardH = Math.Max(220, h * 40 / 100);
            // Nằm trên hàng nút để vẫn bấm được Thực hiện, Hủy bỏ.
            _keyboard.SetBounds(pad, buttonY - pad - keyboardH, w - pad * 2, keyboardH);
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

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
            if (disposing)
            {
                _titleFont.Dispose();
                _textFont.Dispose();
                _btnFont.Dispose();
            }
        }
    }
}
