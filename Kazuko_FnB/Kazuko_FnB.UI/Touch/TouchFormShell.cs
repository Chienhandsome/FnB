using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Theme;

namespace Kazuko_FnB.UI.Touch
{
    /// <summary>
    /// Khung chung cho các màn cảm ứng dạng biểu mẫu: thanh tiêu đề, các dòng nhãn/ô ở giữa,
    /// bàn phím ảo (nếu cần) và hàng nút to ở đáy.
    /// </summary>
    internal abstract class TouchFormShell : BaseForm
    {
        private sealed class Row
        {
            public Label Caption;
            public Control Field;
            public TouchButton Side;
        }

        private readonly List<Row> _rows = new List<Row>();
        private readonly List<TouchButton> _buttons = new List<TouchButton>();
        private readonly Label _lblTitle = new Label { TextAlign = ContentAlignment.MiddleCenter, UseMnemonic = false };
        private readonly Panel _body = new Panel { AutoScroll = true };
        private readonly TouchQwertyKeyboard _keyboard;
        private readonly Font _titleFont;
        private readonly Font _btnFont;
        private readonly Font _textFont;
        private TextBox _active;
        private Control _sidePanel;
        private bool _built;

        protected TouchFormShell(string title, bool withKeyboard)
        {
            Text = title;
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            Bounds = Screen.PrimaryScreen.Bounds;
            DoubleBuffered = true;
            BackColor = TouchPalette.MapBackground;

            _titleFont = TouchPalette.CreateHeadingFont(2.2f, FontStyle.Bold);
            _btnFont = TouchPalette.CreateHeadingFont(1.8f, FontStyle.Bold);
            _textFont = TouchPalette.CreateHeadingFont(1.5f, FontStyle.Regular);

            _lblTitle.Text = title;
            _lblTitle.Font = _titleFont;
            _lblTitle.BackColor = TouchPalette.PayHeaderBack;
            _lblTitle.ForeColor = TouchPalette.TextLight;
            _body.BackColor = TouchPalette.DialogBackground;
            Controls.Add(_lblTitle);
            Controls.Add(_body);

            if (withKeyboard)
            {
                _keyboard = new TouchQwertyKeyboard();
                _keyboard.AttachTarget(delegate { return _active; });
                _keyboard.CloseRequested += delegate { Close(); };
                Controls.Add(_keyboard);
            }
        }

        protected void SetHeading(string title)
        {
            Text = title;
            _lblTitle.Text = title;
        }

        /// <summary>Gọi ở cuối constructor lớp con.</summary>
        protected void FinishBuild()
        {
            _built = true;
            PerformLayout();
            Shown += delegate
            {
                if (_active != null)
                    _active.Focus();
            };
        }

        protected TouchButton AddButton(string text, Color back, Action click)
        {
            var button = new TouchButton { Text = text, PreventFocus = true, Font = _btnFont, FillColor = back, ForeColor = TouchPalette.TextLight };
            if (click != null)
                button.Click += delegate { click(); };
            _buttons.Add(button);
            Controls.Add(button);
            return button;
        }

        protected TouchButton CreateSideButton(string text, Action click)
        {
            var button = new TouchButton { Text = text, PreventFocus = true, Font = _textFont, FillColor = TouchPalette.NeutralButtonBack, ForeColor = TouchPalette.TextLight };
            button.Click += delegate { click(); };
            return button;
        }

        /// <summary>Dòng nhãn + ô nhập. Ô được chọn là đích của bàn phím ảo.</summary>
        protected TextBox AddField(string caption, bool password = false, bool readOnly = false, TouchButton side = null)
        {
            var box = new TextBox { Font = _textFont, UseSystemPasswordChar = password, ReadOnly = readOnly };
            box.Enter += delegate { _active = box; };
            if (_active == null && !readOnly)
                _active = box;
            AddRow(CreateLabel(caption), box, side);
            return box;
        }

        protected Label AddInfo(string caption, string value)
        {
            Label field = CreateLabel(value);
            AddRow(CreateLabel(caption), field, null);
            return field;
        }

        protected Label AddMessage(string text, bool danger = false)
        {
            Label label = CreateLabel(text);
            if (danger)
                label.ForeColor = TouchPalette.StationWarnFore;
            AddRow(null, label, null);
            return label;
        }

        /// <summary>Dòng nhãn + ô tự tạo (ô chọn, ô nhiều dòng...).</summary>
        protected T AddControl<T>(string caption, T field) where T : Control
        {
            field.Font = _textFont;
            var box = field as TextBox;
            if (box != null)
                box.Enter += delegate { _active = box; };
            AddRow(CreateLabel(caption), field, null);
            return field;
        }

        /// <summary>Cột phụ bên phải các dòng (ví dụ danh sách tích chọn).</summary>
        protected void SetSidePanel(Control panel)
        {
            panel.Font = _textFont;
            _sidePanel = panel;
            _body.Controls.Add(panel);
        }

        protected void FocusField(TextBox box)
        {
            _active = box;
            box.Focus();
            box.SelectAll();
        }

        private Label CreateLabel(string text)
        {
            return new Label { Text = text, Font = _textFont, AutoSize = false, UseMnemonic = false, TextAlign = ContentAlignment.MiddleLeft };
        }

        private void AddRow(Label caption, Control field, TouchButton side)
        {
            _rows.Add(new Row { Caption = caption, Field = field, Side = side });
            if (caption != null)
                _body.Controls.Add(caption);
            _body.Controls.Add(field);
            if (side != null)
                _body.Controls.Add(side);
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
            int cw = w - pad * 2;
            int keyboardH = _keyboard == null ? 0 : Math.Max(220, h * 40 / 100);

            _lblTitle.SetBounds(pad, pad, cw, titleH);
            int buttonY = h - pad - buttonH;
            int bodyY = pad * 2 + titleH;
            int bodyBottom = buttonY - pad - (_keyboard == null ? 0 : keyboardH + pad);
            _body.SetBounds(pad, bodyY, cw, Math.Max(60, bodyBottom - bodyY));
            if (_keyboard != null)
                _keyboard.SetBounds(pad, buttonY - pad - keyboardH, cw, keyboardH);

            LayoutRows(s, pad);

            if (_buttons.Count == 0)
                return;
            int bw = (cw - pad * (_buttons.Count - 1)) / _buttons.Count;
            for (int i = 0; i < _buttons.Count; i++)
                _buttons[i].SetBounds(pad + i * (bw + pad), buttonY, bw, buttonH);
        }

        private void LayoutRows(float s, int pad)
        {
            int rowH = (int)(46 * s);
            int content = Math.Min(_body.ClientSize.Width - pad * 4, (int)(960 * s));
            int left = Math.Max(pad, (_body.ClientSize.Width - content) / 2);
            if (_sidePanel != null)
            {
                int panelW = (int)(360 * s);
                content = _body.ClientSize.Width - panelW - pad * 3;
                left = pad;
                _sidePanel.SetBounds(left + content + pad, pad, panelW, _body.ClientSize.Height - pad * 2);
            }
            int captionW = (int)(250 * s);
            int sideW = (int)(150 * s);
            int y = pad + _body.AutoScrollPosition.Y;
            foreach (Row row in _rows)
            {
                if (row.Caption == null)
                {
                    row.Field.SetBounds(left, y, content, rowH);
                }
                else
                {
                    row.Caption.SetBounds(left, y, captionW, rowH);
                    int fieldW = content - captionW - (row.Side == null ? 0 : sideW + pad);
                    var text = row.Field as TextBox;
                    var combo = row.Field as ComboBox;
                    if (text != null && text.Multiline)
                        row.Field.SetBounds(left + captionW, y, fieldW, rowH * 3);
                    else if (text != null)
                        row.Field.SetBounds(left + captionW, y + (rowH - text.PreferredHeight) / 2, fieldW, text.PreferredHeight);
                    else if (combo != null)
                        row.Field.SetBounds(left + captionW, y + (rowH - combo.PreferredHeight) / 2, fieldW, combo.PreferredHeight);
                    else
                        row.Field.SetBounds(left + captionW, y, fieldW, rowH);
                    if (row.Side != null)
                        row.Side.SetBounds(left + content - sideW, y + (int)(2 * s), sideW, rowH - (int)(4 * s));
                }
                var multi = row.Field as TextBox;
                y += (multi != null && multi.Multiline ? rowH * 3 : rowH) + (int)(4 * s);
            }
        }

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
            if (disposing)
            {
                _titleFont.Dispose();
                _btnFont.Dispose();
                _textFont.Dispose();
            }
        }
    }
}
