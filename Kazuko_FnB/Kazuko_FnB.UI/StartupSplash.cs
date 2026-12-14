using System;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Theme;

namespace Kazuko_FnB.UI
{
    /// <summary>
    /// Cửa sổ chờ nhỏ giữa màn hình, che khoảng từ lúc đăng nhập xong tới khi khung chính vẽ xong
    /// (spec fb1412-sua-nho S1): người dùng không thấy desktop trống.
    /// </summary>
    internal sealed class StartupSplash : Form
    {
        private StartupSplash()
        {
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterScreen;
            ShowInTaskbar = false;
            TopMost = true;
            AutoScaleMode = AutoScaleMode.Dpi;
            AutoScaleDimensions = new SizeF(96F, 96F);
            ClientSize = new Size(340, 96);
            UseWaitCursor = true;

            ThemeTokens t = ThemeManager.Current;
            BackColor = t.Primary;
            Padding = new Padding(2);
            var inner = new Panel { Dock = DockStyle.Fill, BackColor = t.Surface };
            var label = new Label
            {
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleCenter,
                Text = "Đang mở chương trình...",
                ForeColor = t.Text,
                Font = AppFonts.Bold(12f)
            };
            inner.Controls.Add(label);
            Controls.Add(inner);
        }

        /// <summary>Hiện cửa sổ chờ và vẽ ngay (luồng giao diện đang bận tạo khung chính).</summary>
        public static StartupSplash ShowNow()
        {
            var s = new StartupSplash();
            s.Show();
            s.Refresh();
            Application.DoEvents();
            return s;
        }

        /// <summary>
        /// Giữ nguyên hình màn đăng nhập (trông như "đơ") đúng chỗ cũ tới khi khung chính vẽ xong (yeu-cau-14-12-toi #11).
        /// Chụp không được thì rơi về cửa sổ chờ thường.
        /// </summary>
        public static StartupSplash ShowFrozen(Form from)
        {
            var s = new StartupSplash();
            try
            {
                var bmp = new Bitmap(from.Width, from.Height);
                from.DrawToBitmap(bmp, new Rectangle(Point.Empty, from.Size));
                s.Controls.Clear();
                s.Padding = Padding.Empty;
                s.AutoScaleMode = AutoScaleMode.None;
                s.StartPosition = FormStartPosition.Manual;
                s.Bounds = from.Bounds;
                s.BackgroundImage = bmp;
                s.BackgroundImageLayout = ImageLayout.None;
            }
            catch (ArgumentException)
            {
                // Giữ cửa sổ chờ thường.
            }
            s.Show();
            s.Refresh();
            Application.DoEvents();
            return s;
        }

        /// <summary>Đóng cửa sổ chờ sau khi <paramref name="main"/> hiện và vẽ xong lần đầu.</summary>
        public void CloseWhenShown(Form main)
        {
            main.Shown += (s, e) => main.BeginInvoke((Action)(() =>
            {
                main.Update();
                CloseQuietly();
                main.Activate();
            }));
        }

        public void CloseQuietly()
        {
            if (IsDisposed) return;
            Image img = BackgroundImage;
            Close();
            Dispose();
            if (img != null)
                img.Dispose();
        }
    }
}
