using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using Kazuko_FnB.Services.Remote;

namespace Kazuko_FnB.UI
{
    /// <summary>
    /// Vẽ ma trận bool[,] của QrEncoder ra Bitmap đen/trắng sắc nét có vùng trắng tĩnh (quiet zone 4 ô)
    /// để camera điện thoại quét ổn định từ khoảng cách ~1m.
    /// </summary>
    internal static class QrBitmapRenderer
    {
        public static Bitmap Render(string text, int targetSizePx, int quietZoneModules = 4)
        {
            if (string.IsNullOrWhiteSpace(text))
                return null;

            bool[,] matrix = QrEncoder.Encode(text);
            int n = matrix.GetLength(0);
            int qz = Math.Max(2, quietZoneModules);
            int totalModules = n + qz * 2;
            int minSize = Math.Max(totalModules, targetSizePx);
            int scale = Math.Max(1, minSize / totalModules);
            int bmpSize = totalModules * scale;

            var bmp = new Bitmap(bmpSize, bmpSize);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.InterpolationMode = InterpolationMode.NearestNeighbor;
                g.PixelOffsetMode = PixelOffsetMode.Half;
                g.SmoothingMode = SmoothingMode.None;
                g.FillRectangle(Brushes.White, 0, 0, bmpSize, bmpSize);

                for (int r = 0; r < n; r++)
                {
                    int y = (r + qz) * scale;
                    for (int c = 0; c < n; c++)
                    {
                        if (matrix[r, c])
                            g.FillRectangle(Brushes.Black, (c + qz) * scale, y, scale, scale);
                    }
                }
            }
            return bmp;
        }
    }
}
