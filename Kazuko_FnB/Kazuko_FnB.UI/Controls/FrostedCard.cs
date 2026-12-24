using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

namespace Kazuko_FnB.UI.Controls
{
    /// <summary>Khung kính mờ: làm mờ phần nền nằm dưới khung rồi phủ một lớp màu hơi trong, có bóng nhẹ quanh khung.</summary>
    internal static class FrostedCard
    {
        /// <summary>Độ đục của lớp phủ; thấp hơn thì chữ khó đọc trên ảnh nền rối.</summary>
        private const int VeilAlpha = 216;
        private const int EdgeAlpha = 200;
        private const int ShadowAlpha = 7;
        private const int BlurStep = 32;

        /// <param name="backdrop">Ảnh nền đã vẽ, cùng hệ tọa độ với <paramref name="card"/>; được phép là ảnh mà g đang vẽ lên.</param>
        /// <param name="scale">DPI / 96.</param>
        public static void Paint(Graphics g, Image backdrop, Rectangle card, float radius, float scale, Color surface)
        {
            using (var edgeMode = new ImageAttributes())
            using (var blurred = new Bitmap(Math.Max(4, card.Width / BlurStep), Math.Max(4, card.Height / BlurStep)))
            {
                edgeMode.SetWrapMode(WrapMode.TileFlipXY); // không lấy mẫu ra ngoài mép, tránh viền tối
                using (Graphics small = Graphics.FromImage(blurred))
                    DrawSmooth(small, backdrop, new Rectangle(Point.Empty, blurred.Size), card, edgeMode);

                PaintShadow(g, card, radius, scale);
                using (GraphicsPath path = Draw.Rounded(card, radius))
                using (var veil = new SolidBrush(Color.FromArgb(VeilAlpha, surface)))
                using (var edge = new Pen(Color.FromArgb(EdgeAlpha, surface), 1.5f * scale))
                {
                    GraphicsState saved = g.Save();
                    g.SetClip(path);
                    DrawSmooth(g, blurred, card, new Rectangle(Point.Empty, blurred.Size), edgeMode);
                    g.Restore(saved);
                    g.FillPath(veil, path);
                    g.DrawPath(edge, path);
                }
            }
        }

        private static void PaintShadow(Graphics g, Rectangle card, float radius, float scale)
        {
            using (var brush = new SolidBrush(Color.FromArgb(ShadowAlpha, Color.Black)))
                for (int i = 1; i <= 6; i++)
                {
                    float grow = i * 2 * scale;
                    RectangleF r = RectangleF.Inflate(card, grow, grow);
                    r.Offset(0, 4 * scale);
                    using (GraphicsPath path = Draw.Rounded(r, radius + grow))
                        g.FillPath(brush, path);
                }
        }

        private static void DrawSmooth(Graphics g, Image source, Rectangle target, Rectangle part, ImageAttributes edgeMode)
        {
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.DrawImage(source, target, part.X, part.Y, part.Width, part.Height, GraphicsUnit.Pixel, edgeMode);
        }
    }
}
