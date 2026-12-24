using System;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Controls;

namespace Kazuko_FnB.UI.Dialogs
{
    /// <summary>
    /// Hộp con "Cấu hình cách sinh &lt;chứng từ&gt;" mở từ nút "…" trên nhóm Số phiếu của ConfigDialog
    /// (docs/specs/so-phieu.md B.2, B.5). Kiểm tra mỗi lần gõ, khóa "Ghi dữ liệu" khi sai.
    /// </summary>
    internal sealed class NumberTemplateDialog : ThemedDialog
    {
        private readonly ConfigViewModel _vm;
        private readonly NumberTemplateItem _item;
        private readonly UserSession _session;
        private readonly string _originalTemplate;

        private readonly Font _bodyFont;
        private readonly Font _headingFont;

        private readonly TextBox _txtTemplate = new TextBox();
        private readonly Label _lblInfo = new Label { AutoSize = false, UseMnemonic = false };
        private readonly Label _lblChangeNotice = new Label { AutoSize = false, UseMnemonic = false, Visible = false };
        private readonly Panel _guidePanel = new Panel { Tag = "surface" };
        private readonly FlatButton _btnExit;
        private readonly FlatButton _btnSave;

        private bool _isValid;

        internal bool SuppressPopup { get; set; }
        internal string LastErrorForTest { get; private set; }
        internal string SavedTemplate { get; private set; }
        internal TextBox TemplateBoxForTest { get { return _txtTemplate; } }
        internal Label InfoLabelForTest { get { return _lblInfo; } }
        internal Label ChangeNoticeLabelForTest { get { return _lblChangeNotice; } }
        internal FlatButton SaveButtonForTest { get { return _btnSave; } }
        internal FlatButton ExitButtonForTest { get { return _btnExit; } }
        internal Panel GuidePanelForTest { get { return _guidePanel; } }

        public NumberTemplateDialog(ConfigViewModel vm, NumberTemplateItem item, UserSession session)
            : base(
                "Cấu hình cách sinh " + (item != null ? item.Label : ""),
                "Định dạng sinh số tự động cho " + (item != null ? item.Label : ""),
                740,
                420)
        {
            if (vm == null)
                throw new ArgumentNullException("vm");
            if (item == null)
                throw new ArgumentNullException("item");

            _vm = vm;
            _item = item;
            _session = session;
            _originalTemplate = item.Template ?? "";

            _bodyFont = new Font(ThemeManager.BodyFontName, ThemeManager.BodyFontSize);
            _headingFont = new Font(ThemeManager.HeadingFontName, ThemeManager.BodyFontSize, FontStyle.Bold);

            _btnExit = AddButton("Đóng", null, delegate { DialogResult = DialogResult.Cancel; Close(); });
            _btnSave = AddButton("Ghi dữ liệu", "primary", delegate { DoSave(); });
            CancelButton = _btnExit;
            AcceptButton = _btnSave;

            BuildBody(Dpi);

            _txtTemplate.Text = _originalTemplate;
            _txtTemplate.TextChanged += delegate { ValidateInput(); };
            ValidateInput();
            ApplyDialogTheme();

            Shown += delegate
            {
                _txtTemplate.Focus();
                _txtTemplate.SelectAll();
            };
        }

        private void BuildBody(float s)
        {
            int outer = (int)(12 * s);
            int innerW = ClientSize.Width - outer * 2;
            int y = outer;

            var lblSample = new Label
            {
                Text = "Mẫu",
                Font = _headingFont,
                AutoSize = false,
                UseMnemonic = false,
                Left = outer,
                Top = y,
                Width = (int)(52 * s),
                Height = (int)(30 * s),
                TextAlign = ContentAlignment.MiddleLeft
            };

            _txtTemplate.Font = _bodyFont;
            _txtTemplate.Left = lblSample.Right + (int)(6 * s);
            _txtTemplate.Top = y + (int)(3 * s);
            _txtTemplate.Width = (int)(210 * s);

            _lblInfo.Font = _bodyFont;
            _lblInfo.Left = _txtTemplate.Right + (int)(12 * s);
            _lblInfo.Top = y;
            _lblInfo.Width = Math.Max((int)(200 * s), outer + innerW - _lblInfo.Left);
            _lblInfo.Height = (int)(44 * s);
            _lblInfo.TextAlign = ContentAlignment.MiddleLeft;

            Body.Controls.Add(lblSample);
            Body.Controls.Add(_txtTemplate);
            Body.Controls.Add(_lblInfo);

            y += (int)(46 * s);
            _lblChangeNotice.Font = _bodyFont;
            _lblChangeNotice.Text = DocumentNumber.ChangeNoticeText;
            _lblChangeNotice.Left = outer;
            _lblChangeNotice.Top = y;
            _lblChangeNotice.Width = innerW;
            _lblChangeNotice.Height = (int)(24 * s);
            _lblChangeNotice.TextAlign = ContentAlignment.MiddleLeft;
            Body.Controls.Add(_lblChangeNotice);

            y += (int)(28 * s);
            _guidePanel.Left = outer;
            _guidePanel.Top = y;
            _guidePanel.Width = innerW;
            _guidePanel.Height = (int)(194 * s);
            _guidePanel.Paint += OnGuidePaint;

            int pad = (int)(12 * s);
            int lineW = _guidePanel.Width - pad * 2;
            int gy = (int)(10 * s);

            var lblGuideTitle = new Label
            {
                Text = "Hướng dẫn:",
                Font = _headingFont,
                AutoSize = false,
                UseMnemonic = false,
                Left = pad,
                Top = gy,
                Width = lineW,
                Height = (int)(22 * s)
            };
            _guidePanel.Controls.Add(lblGuideTitle);
            gy += (int)(26 * s);

            string[] guideLines =
            {
                "• (*) là phần số tự tăng (tối đa 9 chữ số). Ví dụ: HD(**) và HD(***).",
                "• (MM): tháng (2 chữ số)   • (yy): năm (2 chữ số)   • (yyyy): năm (4 chữ số)   • (dd): ngày (2 chữ số).",
                "• Nếu số có chứa năm, (*) sẽ chạy lại từ 01 ở đầu năm mới.",
                "• Nếu số có chứa tháng, (*) sẽ chạy lại từ 01 ở đầu tháng mới.",
                "• Nếu số có chứa ngày, (*) sẽ chạy lại từ 01 ở đầu ngày mới."
            };
            int rowH = (int)(28 * s);
            for (int i = 0; i < guideLines.Length; i++)
            {
                var line = new Label
                {
                    Text = guideLines[i],
                    Font = _bodyFont,
                    AutoSize = false,
                    UseMnemonic = false,
                    Left = pad,
                    Top = gy,
                    Width = lineW,
                    Height = rowH,
                    TextAlign = ContentAlignment.MiddleLeft
                };
                _guidePanel.Controls.Add(line);
                gy += rowH + (int)(2 * s);
            }

            Body.Controls.Add(_guidePanel);
        }

        private void OnGuidePaint(object sender, PaintEventArgs e)
        {
            using (var pen = new Pen(ThemeManager.Current.Border, 1f))
                e.Graphics.DrawRectangle(pen, 0, 0, _guidePanel.Width - 1, _guidePanel.Height - 1);
        }

        private void ValidateInput()
        {
            DocumentNumberValidation v = _vm.ValidateNumberTemplate(_txtTemplate.Text);
            _isValid = v.IsValid;
            _lblInfo.Text = v.IsValid ? v.InfoText : v.ErrorMessage;
            _btnSave.Enabled = v.IsValid;
            _lblChangeNotice.Visible = v.IsValid
                && !string.Equals(_txtTemplate.Text, _originalTemplate, StringComparison.Ordinal);
            ApplyInfoColor();
        }

        private void ApplyInfoColor()
        {
            ThemeTokens t = ThemeManager.Current;
            _lblInfo.ForeColor = _isValid ? t.Info : t.Danger;
            _lblChangeNotice.ForeColor = t.Accent;
        }

        private void DoSave()
        {
            ValidateInput();
            if (!_isValid)
                return;
            try
            {
                string userId = _session != null ? _session.UserId : AppSession.UserId;
                string userName = _session != null ? _session.UserName : null;
                _vm.SaveNumberTemplate(_item.Kind, _txtTemplate.Text, userId, userName);
                SavedTemplate = _txtTemplate.Text;
                DialogResult = DialogResult.OK;
                Close();
            }
            catch (InvalidOperationException ex)
            {
                LastErrorForTest = UserError.Text(ex);
                if (!SuppressPopup)
                    Msg.Warning(this, UserError.Text(ex));
            }
            catch (DataAccessException ex)
            {
                LastErrorForTest = UserError.Text(ex);
                if (!SuppressPopup)
                    Msg.Error(this, "Không ghi được dữ liệu: " + UserError.Text(ex));
            }
        }

        protected override void ApplyDialogTheme()
        {
            base.ApplyDialogTheme();
            ApplyInfoColor();
            _guidePanel.Invalidate();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _bodyFont.Dispose();
                _headingFont.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
