using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using Kazuko_FnB.Theme;

namespace Kazuko_FnB.UI.Touch
{
    /// <summary>Kiểu độ nổi 3D dùng chung cho nút và ô lưới POS cảm ứng.</summary>
    internal enum Touch3DStyle
    {
        Button = 0,
        Tile = 1
    }

    /// <summary>
    /// Lớp vẽ dùng chung khối nổi 3D, viền sáng theo màu nền và bóng mềm cho toàn bộ POS cảm ứng
    /// (TouchButton, TouchPagedGrid, khung hóa đơn và các ô tổng tiền).
    /// Không cấp phát Bitmap khi vẽ; giải phóng đủ Pen/Brush/GraphicsPath trong từng lần vẽ.
    /// </summary>
    internal static class Touch3DSurface
    {
        /// <summary>
        /// Vẽ nút/ô nổi 3D hoàn toàn bên trong <paramref name="bounds"/> và trả về hình chữ nhật mặt nút
        /// để người gọi căn giữa chữ và biểu tượng (tự động dịch xuống theo mặt nút khi bấm giữ).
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
            float fullLip = (isTile ? TouchPalette.TileDepthPx : TouchPalette.ButtonDepthPx) * s * heightFactor;
            float fullShadow = (isTile ? TouchPalette.TileShadowPx : TouchPalette.ButtonShadowPx) * s * heightFactor;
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
            float maxExtra = Math.Max(0f, bounds.Height * 0.45f - 1f);
            if (fullLip + fullShadow > maxExtra && fullLip + fullShadow > 0.01f)
            {
                float k = maxExtra / (fullLip + fullShadow);
                fullLip *= k;
                fullShadow *= k;
            }
            float baseBottom = bounds.Bottom - fullShadow - 0.5f;
            float normalTop = bounds.Y + 0.5f;

            float lip;
            float shadow;
            float faceTop;
            float faceH;

            if (!enabled)
            {
                // Disabled: gần phẳng, không bóng, cạnh dưới tối đa DisabledMaxDepthPx (2px).
                lip = Math.Min(TouchPalette.DisabledMaxDepthPx, fullLip * 0.4f);
                shadow = 0f;
                faceTop = normalTop + Math.Max(0.5f, (fullLip - lip) * 0.5f);
                faceH = Math.Max(2f, baseBottom - faceTop - lip);
            }
            else
            {
                faceH = Math.Max(2f, baseBottom - normalTop - fullLip);
                if (pressed)
                {
                    float wantShift = (isTile ? TouchPalette.TilePressShiftPx : TouchPalette.ButtonPressShiftPx)
                        * s * heightFactor;
                    float minLip = Math.Max(0.8f, 1f * s * heightFactor);
                    float shift = Math.Min(wantShift, Math.Max(0f, fullLip - minLip));
                    lip = Math.Max(minLip, fullLip - shift);
                    faceTop = normalTop + shift;
                    shadow = fullShadow * 0.35f;
                }
                else
                {
                    lip = fullLip;
                    faceTop = normalTop;
                    shadow = fullShadow;
                }
            }

            float safeRadius = ClampRadius(radius, bodyW, faceH);
            var faceRect = new RectangleF(bounds.X + sidePad, faceTop, bodyW, faceH);

            Color faceFill = !enabled
                ? baseFill
                : pressed
                    ? TouchPalette.PressedShade(baseFill)
                    : hovered
                        ? TouchPalette.HoverShade(baseFill)
                        : baseFill;

            Color bottomEdgeColor = TouchPalette.ButtonBottomEdgeShade(baseFill);
            Color borderColor = isSelected
                ? (selectedBorderColor.IsEmpty ? TouchPalette.SelectedAreaBorder : selectedBorderColor)
                : TouchPalette.ButtonBorderShade(faceFill);

            SmoothingMode prevMode = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            try
            {
                // 1. Bóng mềm nhẹ phía dưới (2 lớp alpha chồng mượt, nằm hoàn toàn trong bounds).
                if (shadow > 0.35f)
                {
                    float outerInset = 0.5f * s;
                    float innerInset = 1.0f * s;
                    var outerRect = new RectangleF(
                        faceRect.X + outerInset,
                        faceRect.Y + lip + shadow,
                        Math.Max(2f, faceRect.Width - outerInset * 2f),
                        faceRect.Height);
                    var innerRect = new RectangleF(
                        faceRect.X + innerInset,
                        faceRect.Y + lip + shadow * 0.5f,
                        Math.Max(2f, faceRect.Width - innerInset * 2f),
                        faceRect.Height);

                    FillRounded(g, outerRect, ClampRadius(safeRadius, outerRect.Width, outerRect.Height),
                        TouchPalette.ShadowColorOuter);
                    FillRounded(g, innerRect, ClampRadius(safeRadius, innerRect.Width, innerRect.Height),
                        pressed ? TouchPalette.ShadowColorPressed : TouchPalette.ShadowColorInner);
                }

                // 2. Cạnh dưới đậm tạo khối 3D (trượt đúng độ dày lip phía sau mặt nút).
                if (lip > 0.25f)
                {
                    var extrudeRect = new RectangleF(faceRect.X, faceRect.Y + lip, faceRect.Width, faceRect.Height);
                    FillRounded(g, extrudeRect, safeRadius, bottomEdgeColor);
                }

                // 3. Mặt nút giữ nguyên màu gốc (hoặc sắc hover/pressed).
                FillRounded(g, faceRect, safeRadius, faceFill);

                // 4. Viền 2px sáng hơn màu nền của chính nút (hoặc viền vàng dày khi IsSelected).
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
        /// Gắn viền 1px và bóng nhẹ cho khung hóa đơn và các ô tổng tiền trên màn gọi món
        /// mà không thay đổi bố cục, vị trí hay kích thước của bất kỳ control nào.
        /// </summary>
        public static void AttachBillFrameStyle(
            Control billHeader,
            Control lineGrid,
            Control totalsPanel,
            Control rightNeighbor,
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
                    PaintTotalPillShadows(e.Graphics, totalsPanel, totalPills);
                    PaintBillSectionFrame(e.Graphics, totalsPanel.ClientSize, false, true, false);
                    if (totalsPanel.ClientSize.Width > 2)
                    {
                        using (var divPen = new Pen(TouchPalette.LineSeparator, 1f))
                            e.Graphics.DrawLine(divPen, 1, 0, totalsPanel.ClientSize.Width - 2, 0);
                    }
                };
                totalsPanel.Resize += delegate { totalsPanel.Invalidate(); };
            }

            if (rightNeighbor != null)
            {
                rightNeighbor.Paint += delegate(object sender, PaintEventArgs e)
                {
                    PaintRightEdgeShadow(e.Graphics, rightNeighbor);
                };
                rightNeighbor.Resize += delegate { rightNeighbor.Invalidate(); };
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

        private static void PaintTotalPillShadows(Graphics g, Control container, Label[] pills)
        {
            if (pills == null || pills.Length == 0)
                return;
            float s = Math.Max(0.75f, container.DeviceDpi / 96f);
            int innerH = Math.Max(1, (int)Math.Round(1.2f * s));
            int outerH = Math.Max(1, (int)Math.Round(1.2f * s));

            using (var innerBr = new SolidBrush(TouchPalette.SoftBoxShadowInner))
            using (var outerBr = new SolidBrush(TouchPalette.SoftBoxShadowOuter))
            {
                for (int i = 0; i < pills.Length; i++)
                {
                    Label pill = pills[i];
                    if (pill == null || !pill.Visible || pill.Width < 4 || pill.Height < 4)
                        continue;
                    int x = pill.Left + 1;
                    int y = pill.Bottom;
                    int w = Math.Max(2, pill.Width - 1);
                    if (y < container.ClientSize.Height)
                        g.FillRectangle(innerBr, x, y, w, Math.Min(innerH, container.ClientSize.Height - y));
                    int y2 = y + innerH;
                    if (y2 < container.ClientSize.Height)
                        g.FillRectangle(outerBr, x + 1, y2, Math.Max(1, w - 1), Math.Min(outerH, container.ClientSize.Height - y2));
                }
            }
        }

        private static void PaintRightEdgeShadow(Graphics g, Control neighbor)
        {
            int h = neighbor.ClientSize.Height;
            int w = neighbor.ClientSize.Width;
            if (h <= 0 || w < 3)
                return;
            float s = Math.Max(0.75f, neighbor.DeviceDpi / 96f);
            int w1 = Math.Min(w, Math.Max(1, (int)Math.Round(1.5f * s)));
            int w2 = Math.Min(Math.Max(0, w - w1), Math.Max(1, (int)Math.Round(1.5f * s)));

            using (var innerBr = new SolidBrush(TouchPalette.SoftBoxShadowInner))
                g.FillRectangle(innerBr, 0, 0, w1, h);
            if (w2 > 0)
            {
                using (var outerBr = new SolidBrush(TouchPalette.SoftBoxShadowOuter))
                    g.FillRectangle(outerBr, w1, 0, w2, h);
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
