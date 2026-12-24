using System;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Dialogs;

namespace Kazuko_FnB.UI.Touch
{
    /// <summary>
    /// Ghi chú nhanh bản cảm ứng (docs/specs/pos-cam-ung/man-dot-1.md §2): toàn màn hình, chỉ ghi chú đầu tiên của người dùng,
    /// gõ bằng bàn phím ảo. Nội dung vẫn là RTF như bản desktop: chỉ chèn và xóa qua vùng chọn, không gán lại Text.
    /// </summary>
    internal sealed class TouchQuickNoteForm : BaseForm
    {
        internal const string DiscardQuestion = "DỮ LIỆU ĐÃ THAY ĐỔI, BẠN CÓ MUỐN THOÁT KHÔNG?";

        private readonly string _userId;
        private readonly QuickNoteService _service;
        private readonly bool _built;

        private readonly Label _lblTitle = new Label { Text = "GHI CHÚ NHANH", TextAlign = ContentAlignment.MiddleCenter };
        private readonly RichTextBox _editor = new RichTextBox { DetectUrls = false, HideSelection = false };
        private readonly TouchQwertyKeyboard _keyboard = new TouchQwertyKeyboard();
        private readonly TouchButton _btnCancel = new TouchButton { Text = "HỦY BỎ", PreventFocus = true };
        private readonly TouchButton _btnNewLine = new TouchButton { Text = "XUỐNG DÒNG", PreventFocus = true };
        private readonly TouchButton _btnSave = new TouchButton { Text = "LƯU  →", PreventFocus = true };

        private readonly Font _titleFont;
        private readonly Font _noteFont = new Font(QuickNoteConstants.DefaultFontName, QuickNoteConstants.DefaultFontSize);
        private readonly Font _btnFont;

        private QuickNoteRecord _note;
        private bool _changed;
        private bool _loadFailed;

        public TouchQuickNoteForm(UserSession session)
        {
            _userId = session != null ? session.UserId ?? "" : "";
            _service = session != null && !string.IsNullOrEmpty(session.DatabasePath) && _userId.Length > 0
                ? new QuickNoteService(session.DatabasePath)
                : null;

            Text = "GHI CHÚ NHANH";
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            Bounds = Screen.PrimaryScreen.Bounds;
            DoubleBuffered = true;
            BackColor = TouchPalette.DialogBackground;

            _titleFont = TouchPalette.CreateHeadingFont(2.5f, FontStyle.Bold);
            _btnFont = TouchPalette.CreateHeadingFont(2f, FontStyle.Bold);

            _lblTitle.Font = _titleFont;
            _lblTitle.BackColor = TouchPalette.PayHeaderBack;
            _lblTitle.ForeColor = TouchPalette.TextLight;
            _editor.BackColor = TouchPalette.InputSurface;
            // Chữ phóng to để đọc trên màn cảm ứng; cỡ chữ lưu trong RTF không đổi.
            _editor.Font = _noteFont;

            StyleButton(_btnCancel, TouchPalette.NumpadCancelBack, delegate { Close(); });
            StyleButton(_btnNewLine, TouchPalette.NeutralButtonBack, delegate { TypeText("\n"); });
            StyleButton(_btnSave, TouchPalette.NumpadOkBack, delegate { SaveAndClose(); });

            _keyboard.KeyTextPressed += delegate(object sender, string text) { TypeText(text); };
            _keyboard.BackspacePressed += delegate { Backspace(); };
            _keyboard.ClearAllPressed += delegate { ClearAll(); };
            _keyboard.CloseRequested += delegate { Close(); };

            Controls.AddRange(new Control[] { _lblTitle, _editor, _keyboard, _btnCancel, _btnNewLine, _btnSave });

            LoadNote();
            _editor.TextChanged += delegate { _changed = true; };
            Shown += delegate
            {
                _editor.ZoomFactor = 1.6f;
                _editor.SelectionStart = _editor.TextLength;
                _editor.Focus();
            };
            _built = true;
            PerformLayout();
        }

        internal RichTextBox EditorForTest { get { return _editor; } }

        private void StyleButton(TouchButton button, Color back, EventHandler click)
        {
            button.Font = _btnFont;
            button.FillColor = back;
            button.ForeColor = TouchPalette.TextLight;
            button.Click += click;
        }

        private void LoadNote()
        {
            if (_service == null)
                return;
            try
            {
                _note = _service.Count(_userId) > 0 ? _service.LoadAt(_userId, 0) : null;
                QuickNoteDialog.ImportRtfBytes(_editor, _note == null ? null : _note.NoteData, _noteFont);
            }
            catch (Exception ex)
            {
                // Không nạp được thì khóa lưu để không ghi đè ghi chú cũ bằng ô trống.
                _loadFailed = true;
                _btnSave.Enabled = false;
                Msg.Error(this, "Không nạp được ghi chú: " + UserError.Text(ex));
            }
        }

        private void TypeText(string text)
        {
            _editor.SelectionStart = _editor.TextLength;
            _editor.SelectionLength = 0;
            _editor.SelectedText = text;
            _editor.ScrollToCaret();
        }

        private void Backspace()
        {
            if (_editor.SelectionLength == 0)
            {
                if (_editor.TextLength == 0)
                    return;
                _editor.Select(_editor.TextLength - 1, 1);
            }
            _editor.SelectedText = "";
        }

        private void ClearAll()
        {
            _editor.SelectAll();
            _editor.SelectedText = "";
        }

        private void SaveAndClose()
        {
            if (_service != null && _changed && !_loadFailed && (_note != null || _editor.Text.Trim().Length > 0))
            {
                try
                {
                    byte[] bytes = QuickNoteDialog.ExportRtfBytes(_editor);
                    string title = AuditText.ExtractQuickNoteTitle(_editor.Text);
                    if (_note == null)
                        _note = _service.Create(_userId, bytes, title);
                    else
                        _service.Save(_note.Id, bytes, _userId, title);
                }
                catch (Exception ex)
                {
                    Msg.Error(this, "Không lưu được ghi chú: " + UserError.Text(ex));
                    return;
                }
            }
            _changed = false;
            Close();
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (_changed && !Msg.Confirm(this, DiscardQuestion))
                e.Cancel = true;
            base.OnFormClosing(e);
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
            int buttonH = Math.Max(52, (int)(60 * s));
            int keyboardH = Math.Max(220, h * 42 / 100);
            int cw = w - pad * 2;

            int buttonY = h - pad - buttonH;
            int keyboardY = buttonY - pad - keyboardH;
            _lblTitle.SetBounds(pad, pad, cw, titleH);
            int editorY = pad + titleH + pad;
            _editor.SetBounds(pad, editorY, cw, Math.Max(60, keyboardY - pad - editorY));
            _keyboard.SetBounds(pad, keyboardY, cw, keyboardH);

            int bw = (cw - pad * 2) / 3;
            _btnCancel.SetBounds(pad, buttonY, bw, buttonH);
            _btnNewLine.SetBounds(pad * 2 + bw, buttonY, bw, buttonH);
            _btnSave.SetBounds(pad * 3 + bw * 2, buttonY, cw - bw * 2 - pad * 2, buttonH);
        }

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
            if (disposing)
            {
                _titleFont.Dispose();
                _noteFont.Dispose();
                _btnFont.Dispose();
            }
        }
    }
}
