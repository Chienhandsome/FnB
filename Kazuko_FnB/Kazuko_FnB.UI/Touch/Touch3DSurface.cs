using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using Kazuko_FnB.Theme;

namespace Kazuko_FnB.UI.Touch
{
    /// <summary>Cỡ bo góc, viền dùng chung cho nút và ô lưới POS cảm ứng.</summary>
    internal enum Touch3DStyle
    {
        Button = 0,
        Tile = 1
    }

    /// <summary>
    /// Lớp vẽ dùng chung mặt nút phẳng, viền theo màu nền cho toàn bộ POS cảm ứng (theo-kivaro/giao-dien.md §6)
    /// (TouchButton, TouchPagedGrid, khung hóa đơn và các ô tổng tiền).
    /// Không cấp phát Bitmap khi vẽ; giải phóng đủ Pen/Brush/GraphicsPath trong từng lần vẽ.
    /// </summary>
    internal static class Touch3DSurface
    {
        /// <summary>
        /// Vẽ nút/ô phẳng hoàn toàn bên trong <paramref name="bounds"/> và trả về hình chữ nhật mặt nút
        /// để người gọi căn giữa chữ và biểu tượng.
        /// </summary>
        public static Rectangle DrawRaisedSurface(
            Graphics g,
            RectangleF bounds,
            Color baseFill,
            Color selectedBorderColor,
            float dpiScale,
            Touch3DStyle style,
            bool enabled,
            bool pressed,
            bool hovered,
            bool isSelected,
            int cornerRadiusOverride = 0)
        {
            if (bounds.Width < 4f || bounds.Height < 4f)
            {
                using (var br = new SolidBrush(baseFill))
                    g.FillRectangle(br, bounds);
                return Rectangle.Round(bounds);
            }

            float s = Math.Max(0.75f, dpiScale);
            float logicalH = bounds.Height / s;
            float heightFactor = logicalH >= TouchPalette.LowButtonHeightThresholdPx
                ? 1f
                : Math.Max(0.35f, (logicalH - 14f) / (TouchPalette.LowButtonHeightThresholdPx - 14f));

            bool isTile = style == Touch3DStyle.Tile;
            float baseRadius = cornerRadiusOverride > 0
                ? cornerRadiusOverride
                : (isTile ? TouchPalette.TileCornerRadius : TouchPalette.ButtonCornerRadius);
            float radius = baseRadius * s * (0.65f + 0.35f * heightFactor);

            float normalBorderW = (isTile ? TouchPalette.TileBorderWidthPx : TouchPalette.ButtonBorderWidthPx)
                * s * (0.75f + 0.25f * heightFactor);
            float borderW = isSelected
                ? Math.Max(normalBorderW, TouchPalette.SelectedBorderWidthPx * s * (0.8f + 0.2f * heightFactor))
                : normalBorderW;

            float sidePad = Math.Max(0.5f, 0.75f * s);
            float bodyW = Math.Max(2f, bounds.Width - sidePad * 2f);
            float faceTop = bounds.Y + 0.5f;
            float faceH = Math.Max(2f, bounds.Height - 1f);

            float safeRadius = ClampRadius(radius, bodyW, faceH);
            var faceRect = new RectangleF(bounds.X + sidePad, faceTop, bodyW, faceH);

            Color faceFill = !enabled
                ? baseFill
                : pressed
                    ? TouchPalette.PressedShade(baseFill)
                    : hovered
                        ? TouchPalette.HoverShade(baseFill)
                        : baseFill;

            Color borderColor = isSelected
                ? (selectedBorderColor.IsEmpty ? TouchPalette.SelectedAreaBorder : selectedBorderColor)
                : TouchPalette.ButtonBorderShade(faceFill);

            SmoothingMode prevMode = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            try
            {
                // 1. Mặt nút giữ nguyên màu gốc (hoặc sắc hover/pressed).
                FillRounded(g, faceRect, safeRadius, faceFill);

                // 2. Viền 2px sáng hơn màu nền của chính nút (hoặc viền vàng dày khi IsSelected).
                float halfPen = borderW * 0.5f;
                var borderRect = new RectangleF(
                    faceRect.X + halfPen,
                    faceRect.Y + halfPen,
                    Math.Max(1f, faceRect.Width - borderW),
                    Math.Max(1f, faceRect.Height - borderW));
                float borderRadius = ClampRadius(Math.Max(0.5f, safeRadius - halfPen), borderRect.Width, borderRect.Height);
                using (GraphicsPath borderPath = Draw.Rounded(borderRect, borderRadius))
                using (var pen = new Pen(borderColor, borderW))
                {
                    pen.LineJoin = LineJoin.Round;
                    g.DrawPath(pen, borderPath);
                }
            }
            finally
            {
                g.SmoothingMode = prevMode;
            }

            return Rectangle.Round(faceRect);
        }

        /// <summary>
        /// Gắn viền 1px cho khung hóa đơn và các ô tổng tiền trên màn gọi món
        /// mà không thay đổi bố cục, vị trí hay kích thước của bất kỳ control nào.
        /// </summary>
        public static void AttachBillFrameStyle(
            Control billHeader,
            Control lineGrid,
            Control totalsPanel,
            params Label[] totalPills)
        {
            if (billHeader != null)
            {
                billHeader.Paint += delegate(object sender, PaintEventArgs e)
                {
                    PaintBillSectionFrame(e.Graphics, billHeader.ClientSize, true, false, true);
                };
                billHeader.Resize += delegate { billHeader.Invalidate(); };
            }

            if (lineGrid != null)
            {
                lineGrid.Paint += delegate(object sender, PaintEventArgs e)
                {
                    bool drawBottom = totalsPanel == null || !totalsPanel.Visible;
                    PaintBillSectionFrame(e.Graphics, lineGrid.ClientSize, false, drawBottom, false);
                };
            }

            if (totalsPanel != null)
            {
                totalsPanel.Paint += delegate(object sender, PaintEventArgs e)
                {
                    PaintBillSectionFrame(e.Graphics, totalsPanel.ClientSize, false, true, false);
                    if (totalsPanel.ClientSize.Width > 2)
                    {
                        using (var divPen = new Pen(TouchPalette.LineSeparator, 1f))
                            e.Graphics.DrawLine(divPen, 1, 0, totalsPanel.ClientSize.Width - 2, 0);
                    }
                };
                totalsPanel.Resize += delegate { totalsPanel.Invalidate(); };
            }

            if (totalPills != null)
            {
                for (int i = 0; i < totalPills.Length; i++)
                {
                    Label pill = totalPills[i];
                    if (pill == null)
                        continue;
                    pill.Paint += delegate(object sender, PaintEventArgs e)
                    {
                        PaintFlatBoxBorder(e.Graphics, pill.ClientSize, pill.BackColor);
                    };
                }
            }
        }

        private static void PaintBillSectionFrame(Graphics g, Size size, bool top, bool bottom, bool bottomDivider)
        {
            int w = size.Width;
            int h = size.Height;
            if (w < 3 || h < 3)
                return;

            using (var pen = new Pen(TouchPalette.BillFrameBorderColor, 1f))
            {
                g.DrawLine(pen, 0, 0, 0, h - 1);
                g.DrawLine(pen, w - 1, 0, w - 1, h - 1);
                if (top)
                    g.DrawLine(pen, 0, 0, w - 1, 0);
                if (bottom)
                    g.DrawLine(pen, 0, h - 1, w - 1, h - 1);
            }
            if (bottomDivider)
            {
                using (var divPen = new Pen(TouchPalette.LineSeparator, 1f))
                    g.DrawLine(divPen, 1, h - 1, w - 2, h - 1);
            }
        }

        private static void PaintFlatBoxBorder(Graphics g, Size size, Color fill)
        {
            if (size.Width < 3 || size.Height < 3)
                return;
            using (var pen = new Pen(TouchPalette.FlatBoxBorderShade(fill), 1f))
                g.DrawRectangle(pen, 0, 0, size.Width - 1, size.Height - 1);
        }

        private static void FillRounded(Graphics g, RectangleF rect, float radius, Color color)
        {
            if (rect.Width < 1f || rect.Height < 1f)
                return;
            using (GraphicsPath path = Draw.Rounded(rect, radius))
            using (var br = new SolidBrush(color))
                g.FillPath(br, path);
        }

        private static float ClampRadius(float radius, float width, float height)
        {
            float maxR = Math.Min(width, height) * 0.45f;
            if (maxR < 0.5f)
                return 0f;
            return Math.Min(Math.Max(0f, radius), maxR);
        }
    }
}
