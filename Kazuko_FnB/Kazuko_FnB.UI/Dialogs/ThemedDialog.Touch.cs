using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.UI.Touch;

namespace Kazuko_FnB.UI.Dialogs
{
    /// <summary>
    /// Phóng một hộp desktop lên cỡ cảm ứng (docs/specs/pos-cam-ung/man-dot-4.md §5): chữ, ô và nút to hơn cùng một tỉ lệ,
    /// bàn phím ảo hiện ở đáy hộp khi chạm ô chữ hoặc số. Trường và cách ghi giữ nguyên.
    /// </summary>
    internal partial class ThemedDialog
    {
        private TouchQwertyKeyboard _scaleKeyboard;
        private TextBox _scaleTarget;

        internal void UseTouchScale()
        {
            Rectangle screen = Screen.PrimaryScreen.Bounds;
            Size client = ClientSize;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            ControlBox = false;
            ClientSize = client;
            int frameW = Width - client.Width;
            int frameH = Height - client.Height;
            float f = Math.Min(1.4f, Math.Min((screen.Width - 20f - frameW) / client.Width, (screen.Height - 8f - frameH) / client.Height));
            if (f > 1f)
            {
                ScaleForTouch(f);
                ClientSize = new Size((int)(client.Width * f), (int)(client.Height * f));
            }
            StartPosition = FormStartPosition.Manual;
            Location = new Point(screen.Left + (screen.Width - Width) / 2, screen.Top + Math.Max(0, (screen.Height - Height) / 2));

            _scaleKeyboard = new TouchQwertyKeyboard { Visible = false };
            _scaleKeyboard.AttachTarget(delegate { return _scaleTarget; });
            _scaleKeyboard.CloseRequested += delegate { _scaleKeyboard.Visible = false; };
            Controls.Add(_scaleKeyboard);
            HookScaleKeyboard(Body);
        }

        /// <summary>Hộp mở tiếp từ một hộp đã ở cỡ cảm ứng cũng phóng theo.</summary>
        protected bool IsTouchScaled
        {
            get { return _scaleKeyboard != null; }
        }

        protected void ScaleChild(ThemedDialog child)
        {
            if (IsTouchScaled)
                child.UseTouchScale();
        }

        private void ScaleForTouch(float f)
        {
            // Chụp cỡ chữ trước khi đổi vì control con thừa hưởng chữ của cha.
            var fonts = new List<KeyValuePair<Control, Font>>();
            CollectFonts(this, fonts);
            Scale(new SizeF(f, f));
            foreach (KeyValuePair<Control, Font> pair in fonts)
                pair.Key.Font = new Font(pair.Value.FontFamily, pair.Value.Size * f, pair.Value.Style, pair.Value.Unit);
            foreach (KeyValuePair<Control, Font> pair in fonts)
            {
                var tabs = pair.Key as TabControl;
                if (tabs != null)
                    FitTabHeaders(tabs, f);
                var grid = pair.Key as DataGridView;
                if (grid == null)
                    continue;
                grid.RowTemplate.Height = (int)(grid.RowTemplate.Height * f);
                foreach (DataGridViewRow row in grid.Rows)
                    row.Height = grid.RowTemplate.Height;
                if (grid.ColumnHeadersHeightSizeMode != DataGridViewColumnHeadersHeightSizeMode.AutoSize)
                    grid.ColumnHeadersHeight = (int)(grid.ColumnHeadersHeight * f);
                foreach (DataGridViewColumn column in grid.Columns)
                    if (column.AutoSizeMode != DataGridViewAutoSizeColumnMode.Fill)
                        column.Width = (int)(column.Width * f);
            }
        }

        /// <summary>Tab tự vẽ không gửi chữ xuống Windows nên bề ngang thẻ không tự nở: đặt cố định theo thẻ dài nhất.</summary>
        private static void FitTabHeaders(TabControl tabs, float f)
        {
            int width = 0;
            using (var bold = new Font(tabs.Font, FontStyle.Bold))
                foreach (TabPage page in tabs.TabPages)
                    width = Math.Max(width, TextRenderer.MeasureText(page.Text, bold).Width);
            tabs.SizeMode = TabSizeMode.Fixed;
            tabs.ItemSize = new Size(width + (int)(24 * f), (int)(tabs.ItemSize.Height * f));
        }

        private static void CollectFonts(Control control, List<KeyValuePair<Control, Font>> into)
        {
            into.Add(new KeyValuePair<Control, Font>(control, control.Font));
            foreach (Control child in control.Controls)
                CollectFonts(child, into);
        }

        private void HookScaleKeyboard(Control root)
        {
            foreach (Control control in root.Controls)
            {
                var box = control as TextBox;
                if (box != null && !box.ReadOnly)
                {
                    box.Click += delegate { ShowScaleKeyboard(box); };
                    box.Enter += delegate
                    {
                        _scaleTarget = box;
                        if (_scaleKeyboard.Visible)
                            ShowScaleKeyboard(box);
                    };
                }
                HookScaleKeyboard(control);
            }
        }

        private void ShowScaleKeyboard(TextBox box)
        {
            _scaleTarget = box;
            int height = Math.Min(ClientSize.Height / 2, Math.Max(220, Screen.PrimaryScreen.Bounds.Height * 34 / 100));
            _scaleKeyboard.SetBounds(0, ClientSize.Height - height, ClientSize.Width, height);
            _scaleKeyboard.Visible = true;
            _scaleKeyboard.BringToFront();
        }
    }
}
