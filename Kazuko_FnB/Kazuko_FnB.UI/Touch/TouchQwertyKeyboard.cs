using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Theme;

namespace Kazuko_FnB.UI.Touch
{
    /// <summary>
    /// Bàn phím QWERTY tự vẽ trong app (dùng cho G1 Đăng nhập và nhập tên món mở),
    /// không phụ thuộc bàn phím Windows và không làm mất tiêu điểm ô đang nhập.
    /// </summary>
    internal sealed class TouchQwertyKeyboard : Panel
    {
        private static readonly string[][] Rows =
        {
            new[] { "1", "2", "3", "4", "5", "6", "7", "8", "9", "0" },
            new[] { "q", "w", "e", "r", "t", "y", "u", "i", "o", "p" },
            new[] { "a", "s", "d", "f", "g", "h", "j", "k", "l", "⌫" },
            new[] { "⇧", "z", "x", "c", "v", "b", "n", "m", ".", "-" },
            new[] { "Xóa hết", "Khoảng trắng", "Đóng" }
        };

        private readonly List<TouchButton> _letterKeys = new List<TouchButton>();
        private readonly List<TouchButton[]> _rowButtons = new List<TouchButton[]>();
        private readonly Font _keyFont;
        private bool _upper;

        public event EventHandler<string> KeyTextPressed;
        public event EventHandler BackspacePressed;
        public event EventHandler ClearAllPressed;
        public event EventHandler CloseRequested;

        public TouchQwertyKeyboard()
        {
            DoubleBuffered = true;
            BackColor = TouchPalette.PanelSurface;
            _keyFont = TouchPalette.CreateHeadingFont(1f, FontStyle.Bold);
            BuildKeys();
        }

        /// <summary>Gắn bàn phím vào một hàm trả về TextBox đang được chọn để gửi ký tự trực tiếp.</summary>
        public void AttachTarget(Func<TextBox> getActiveBox)
        {
            KeyTextPressed += delegate(object sender, string text)
            {
                TextBox tb = getActiveBox != null ? getActiveBox() : null;
                if (tb == null || tb.ReadOnly)
                    return;
                InsertText(tb, text);
            };
            BackspacePressed += delegate
            {
                TextBox tb = getActiveBox != null ? getActiveBox() : null;
                if (tb == null || tb.ReadOnly)
                    return;
                ApplyBackspace(tb);
            };
            ClearAllPressed += delegate
            {
                TextBox tb = getActiveBox != null ? getActiveBox() : null;
                if (tb == null || tb.ReadOnly)
                    return;
                tb.Text = "";
                tb.SelectionStart = 0;
            };
        }

        internal TouchButton FindKeyForTest(string label)
        {
            for (int r = 0; r < _rowButtons.Count; r++)
            {
                TouchButton[] row = _rowButtons[r];
                for (int c = 0; c < row.Length; c++)
                {
                    if (string.Equals(row[c].Text, label, StringComparison.OrdinalIgnoreCase))
                        return row[c];
                }
            }
            return null;
        }

        private void BuildKeys()
        {
            for (int r = 0; r < Rows.Length; r++)
            {
                string[] labels = Rows[r];
                var btns = new TouchButton[labels.Length];
                for (int c = 0; c < labels.Length; c++)
                {
                    string lbl = labels[c];
                    var btn = new TouchButton
                    {
                        Text = lbl,
                        Font = _keyFont,
                        PreventFocus = true,
                        CornerRadius = 5
                    };
                    StyleKey(btn, lbl);
                    string captured = lbl;
                    btn.Click += delegate { HandleKeyClick(captured); };
                    if (lbl.Length == 1 && char.IsLetter(lbl[0]))
                        _letterKeys.Add(btn);
                    btns[c] = btn;
                    Controls.Add(btn);
                }
                _rowButtons.Add(btns);
            }
        }

        private void StyleKey(TouchButton btn, string label)
        {
            if (label == "⌫" || label == "Xóa hết")
            {
                btn.FillColor = TouchPalette.WarningButtonBack;
                btn.ForeColor = TouchPalette.TextLight;
            }
            else if (label == "Đóng")
            {
                btn.FillColor = TouchPalette.NeutralButtonBack;
                btn.ForeColor = TouchPalette.TextLight;
            }
            else if (label == "⇧" || label == "Khoảng trắng")
            {
                btn.FillColor = TouchPalette.KeyAccentBack;
                btn.ForeColor = TouchPalette.TextDark;
            }
            else
            {
                btn.FillColor = TouchPalette.KeyButtonBack;
                btn.ForeColor = TouchPalette.TextDark;
            }
        }

        private void HandleKeyClick(string key)
        {
            if (key == "⇧")
            {
                _upper = !_upper;
                for (int i = 0; i < _letterKeys.Count; i++)
                {
                    string t = _letterKeys[i].Text;
                    _letterKeys[i].Text = _upper ? t.ToUpperInvariant() : t.ToLowerInvariant();
                }
                return;
            }
            if (key == "⌫")
            {
                if (BackspacePressed != null)
                    BackspacePressed(this, EventArgs.Empty);
                return;
            }
            if (key == "Xóa hết")
            {
                if (ClearAllPressed != null)
                    ClearAllPressed(this, EventArgs.Empty);
                return;
            }
            if (key == "Đóng")
            {
                if (CloseRequested != null)
                    CloseRequested(this, EventArgs.Empty);
                return;
            }
            if (key == "Khoảng trắng")
            {
                if (KeyTextPressed != null)
                    KeyTextPressed(this, " ");
                return;
            }
            string send = _upper && key.Length == 1 && char.IsLetter(key[0])
                ? key.ToUpperInvariant()
                : key;
            if (KeyTextPressed != null)
                KeyTextPressed(this, send);
        }

        protected override void OnLayout(LayoutEventArgs levent)
        {
            base.OnLayout(levent);
            float s = DeviceDpi / 96f;
            int pad = Math.Max(4, (int)(6 * s));
            int gap = Math.Max(3, (int)(5 * s));
            int w = ClientSize.Width - pad * 2;
            int h = ClientSize.Height - pad * 2;
            if (w <= 20 || h <= 20 || _rowButtons.Count == 0)
                return;

            int rowCount = _rowButtons.Count;
            float rowH = (h - gap * (rowCount - 1)) / (float)rowCount;

            for (int r = 0; r < rowCount; r++)
            {
                int y1 = pad + (int)Math.Round(r * (rowH + gap));
                int y2 = r == rowCount - 1 ? pad + h : pad + (int)Math.Round(r * (rowH + gap) + rowH);
                int bh = Math.Max(20, y2 - y1);
                TouchButton[] row = _rowButtons[r];

                if (r == rowCount - 1 && row.Length == 3)
                {
                    int sideW = Math.Max((int)(96 * s), w * 22 / 100);
                    int spaceW = Math.Max(40, w - sideW * 2 - gap * 2);
                    row[0].SetBounds(pad, y1, sideW, bh);
                    row[1].SetBounds(pad + sideW + gap, y1, spaceW, bh);
                    row[2].SetBounds(pad + sideW + gap + spaceW + gap, y1, w - sideW - gap - spaceW - gap, bh);
                    continue;
                }

                float colW = (w - gap * (row.Length - 1)) / (float)row.Length;
                for (int c = 0; c < row.Length; c++)
                {
                    int x1 = pad + (int)Math.Round(c * (colW + gap));
                    int x2 = c == row.Length - 1 ? pad + w : pad + (int)Math.Round(c * (colW + gap) + colW);
                    row[c].SetBounds(x1, y1, Math.Max(18, x2 - x1), bh);
                }
            }
        }

        private static void InsertText(TextBox tb, string text)
        {
            int start = tb.SelectionStart;
            int len = tb.SelectionLength;
            string current = tb.Text ?? "";
            if (start < 0 || start > current.Length)
                start = current.Length;
            if (len < 0 || start + len > current.Length)
                len = 0;
            tb.Text = current.Substring(0, start) + text + current.Substring(start + len);
            tb.SelectionStart = start + text.Length;
            tb.SelectionLength = 0;
        }

        private static void ApplyBackspace(TextBox tb)
        {
            string current = tb.Text ?? "";
            if (current.Length == 0)
                return;
            int start = tb.SelectionStart;
            int len = tb.SelectionLength;
            if (len > 0 && start >= 0 && start + len <= current.Length)
            {
                tb.Text = current.Substring(0, start) + current.Substring(start + len);
                tb.SelectionStart = start;
                return;
            }
            if (start <= 0 || start > current.Length)
                start = current.Length;
            tb.Text = current.Substring(0, start - 1) + current.Substring(start);
            tb.SelectionStart = start - 1;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
                _keyFont.Dispose();
            base.Dispose(disposing);
        }
    }
}
