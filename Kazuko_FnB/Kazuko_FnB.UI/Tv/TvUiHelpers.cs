using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Windows.Forms;
using Kazuko_FnB.Services.Tv;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Controls;
using Kazuko_FnB.UI.Dialogs;

namespace Kazuko_FnB.UI.Tv
{
    /// <summary>Hàm dựng control, ảnh thu nhỏ an toàn (không khóa file) và hộp xem ảnh lớn cho màn TV quảng cáo.</summary>
    internal static class TvUiHelpers
    {
        public static Font MakeFont(float size, bool bold)
        {
            return new Font(
                bold ? ThemeManager.HeadingFontName : ThemeManager.BodyFontName,
                size,
                bold ? FontStyle.Bold : FontStyle.Regular);
        }

        public static FlatButton MakeButton(float s, Font font, string text, string kind, EventHandler onClick)
        {
            int h = Math.Max(34, (int)Math.Round(34 * s));
            int w = Math.Max((int)Math.Round(76 * s), TextRenderer.MeasureText(text ?? "", font).Width + (int)Math.Round(26 * s));
            var btn = new FlatButton
            {
                Text = text,
                Tag = kind,
                Font = font,
                Radius = (int)Math.Round(6 * s),
                Size = new Size(w, h),
                Margin = new Padding(0, 0, (int)Math.Round(6 * s), 0)
            };
            if (onClick != null)
                btn.Click += onClick;
            return btn;
        }

        public static void StyleGrid(DataGridView grid, float s, Font font, int rowHeightAt96)
        {
            grid.ReadOnly = true;
            grid.AllowUserToAddRows = false;
            grid.AllowUserToDeleteRows = false;
            grid.AllowUserToResizeRows = false;
            grid.RowHeadersVisible = false;
            grid.MultiSelect = false;
            grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            grid.AutoGenerateColumns = false;
            grid.Font = font;
            grid.RowTemplate.Height = Math.Max(28, (int)Math.Round(rowHeightAt96 * s));
            grid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            grid.ColumnHeadersHeight = Math.Max(32, (int)Math.Round(34 * s));
            grid.DataError += delegate (object sender, DataGridViewDataErrorEventArgs e) { e.ThrowException = false; };
        }

        public static DataGridViewTextBoxColumn TextColumn(float s, string name, string header, int widthAt96, bool fill = false)
        {
            var col = new DataGridViewTextBoxColumn
            {
                Name = name,
                HeaderText = header,
                Width = (int)Math.Round(widthAt96 * s),
                SortMode = DataGridViewColumnSortMode.NotSortable,
                ReadOnly = true
            };
            if (fill)
            {
                col.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
                col.MinimumWidth = (int)Math.Round(widthAt96 * s);
            }
            return col;
        }

        public static DataGridViewImageColumn ThumbColumn(float s, string name, int widthAt96)
        {
            return new DataGridViewImageColumn
            {
                Name = name,
                HeaderText = "",
                Width = (int)Math.Round(widthAt96 * s),
                ImageLayout = DataGridViewImageCellLayout.Zoom,
                SortMode = DataGridViewColumnSortMode.NotSortable,
                ReadOnly = true
            };
        }

        /// <summary>Đọc ảnh qua MemoryStream để không khóa file trên đĩa, trả Bitmap thu nhỏ hoặc null nếu không đọc được (vd .webp).</summary>
        public static Bitmap LoadThumbnail(string filePath, int width, int height)
        {
            if (string.IsNullOrWhiteSpace(filePath) || !File.Exists(filePath))
                return null;
            try
            {
                byte[] bytes = File.ReadAllBytes(filePath);
                if (bytes == null || bytes.Length == 0)
                    return null;
                using (var ms = new MemoryStream(bytes))
                using (Image src = Image.FromStream(ms))
                {
                    if (src.Width <= 0 || src.Height <= 0)
                        return null;
                    int tw = Math.Max(16, width);
                    int th = Math.Max(16, height);
                    var bmp = new Bitmap(tw, th);
                    using (Graphics g = Graphics.FromImage(bmp))
                    {
                        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                        g.SmoothingMode = SmoothingMode.AntiAlias;
                        g.Clear(Color.Transparent);
                        float scale = Math.Min((float)tw / src.Width, (float)th / src.Height);
                        float dw = src.Width * scale;
                        float dh = src.Height * scale;
                        g.DrawImage(src, (tw - dw) / 2f, (th - dh) / 2f, dw, dh);
                    }
                    return bmp;
                }
            }
            catch
            {
                return null;
            }
        }

        /// <summary>Vẽ biểu tượng thu nhỏ theo theme cho ảnh chưa tải/webp, clip, nhạc, hoặc file bị thiếu.</summary>
        public static Bitmap BuildKindIcon(TvMediaKind kind, bool missing, ThemeTokens tokens, int size)
        {
            ThemeTokens t = tokens ?? ThemeManager.Current;
            int sz = Math.Max(24, size);
            var bmp = new Bitmap(sz, sz);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(Color.Transparent);

                Color accent = missing ? t.Danger
                    : kind == TvMediaKind.Clip ? t.Primary
                    : kind == TvMediaKind.Music ? t.Info
                    : t.TextMuted;
                Color bg = Draw.Mix(t.Surface, accent, 0.16f);

                var rect = new RectangleF(1f, 1f, sz - 2.5f, sz - 2.5f);
                using (GraphicsPath path = Draw.Rounded(rect, sz * 0.18f))
                {
                    using (var br = new SolidBrush(bg))
                        g.FillPath(br, path);
                    using (var pen = new Pen(Draw.Mix(accent, t.Border, 0.35f), 1.2f))
                        g.DrawPath(pen, path);
                }

                string label = missing ? "!"
                    : kind == TvMediaKind.Clip ? "▶"
                    : kind == TvMediaKind.Music ? "♫"
                    : "IMG";
                float fontSize = label.Length > 1 ? Math.Max(7.5f, sz * 0.22f) : Math.Max(10f, sz * 0.38f);
                using (Font f = MakeFont(fontSize, true))
                {
                    TextRenderer.DrawText(
                        g,
                        label,
                        f,
                        new Rectangle(0, 0, sz, sz),
                        accent,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                }
            }
            return bmp;
        }
    }

    /// <summary>Hộp xem lớn file ảnh trong thư viện TV (đọc qua bộ nhớ, không khóa file đĩa).</summary>
    internal sealed class TvImagePreviewDialog : ThemedDialog
    {
        private readonly PictureBox _pic = new PictureBox
        {
            Dock = DockStyle.Fill,
            SizeMode = PictureBoxSizeMode.Zoom,
            BorderStyle = BorderStyle.FixedSingle
        };
        private readonly Label _lblFallback = new Label
        {
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleCenter,
            UseMnemonic = false,
            Tag = "muted",
            Visible = false
        };

        public TvImagePreviewDialog(string displayName, string filePath)
            : base("XEM ẢNH", displayName ?? "", 760, 520)
        {
            FlatButton btnClose = AddButton("Đóng", "primary", delegate { Close(); });
            CancelButton = btnClose;
            AcceptButton = btnClose;

            Body.Controls.Add(_pic);
            Body.Controls.Add(_lblFallback);

            LoadImage(filePath);
            ApplyDialogTheme();
        }

        private void LoadImage(string filePath)
        {
            try
            {
                byte[] data = File.ReadAllBytes(filePath);
                _pic.Image = ImageUtil.FromBytes(data);
                _pic.Visible = _pic.Image != null;
                _lblFallback.Visible = !_pic.Visible;
            }
            catch
            {
                _pic.Visible = false;
                _lblFallback.Text = "Không hiển thị được định dạng ảnh này trong ứng dụng.\r\nBạn có thể mở bằng trình xem ảnh của Windows từ nút \"Mở thư mục\".";
                _lblFallback.Visible = true;
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && _pic.Image != null)
            {
                _pic.Image.Dispose();
                _pic.Image = null;
            }
            base.Dispose(disposing);
        }
    }
}
