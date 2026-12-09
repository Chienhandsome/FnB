using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using Kazuko_FnB.Services;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Infrastructure;
using Kazuko_FnB.Data;

namespace Kazuko_FnB.UI.Controls
{
    /// <summary>
    /// Thẻ "Truy cập nhanh": tiêu đề nhóm (icon + tên) và các hàng chức năng bấm được.
    /// Vẽ toàn bộ trong một control để bo góc, viền đậm và đổi màu theo theme.
    /// </summary>
    internal sealed class QuickAccessCard : Control
    {
        private readonly List<MenuNode> _items = new List<MenuNode>();
        private int _hover = -1;
        private readonly Font _titleFont;
        private readonly Font _rowFont;
        private readonly Font _iconFont;
        private readonly Font _badgeFont;

        public event EventHandler<MenuNode> ItemClicked;

        public string Title { get; set; }
        public string Glyph { get; set; }

        public Color SurfaceColor { get; set; }
        public Color PageColor { get; set; }
        public Color HeaderColor { get; set; }
        public Color BorderColor { get; set; }
        public Color RowColor { get; set; }
        public Color RowHoverColor { get; set; }
        public Color TextColor { get; set; }
        public Color AccentColor { get; set; }

        /// <summary>Hai đầu dải màu riêng của thẻ (gradient tiêu đề, badge, viền).</summary>
        public Color GradientFrom { get; set; }
        public Color GradientTo { get; set; }

        /// <summary>Hệ số nén chiều cao hàng (1 = đầy đủ) để vừa màn hình, không cần cuộn dọc.</summary>
        public float Density { get; set; }

        /// <summary>Số cột của các hàng chức năng (mặc định 1).</summary>
        public int Columns { get; set; }

        /// <summary>Huy hiệu số ở góc phải tiêu đề thẻ (0 = ẩn).</summary>
        public int BadgeCount { get; set; }
        public Color BadgeBackColor { get; set; }
        public Color BadgeForeColor { get; set; }

        private int ColumnCount
        {
            get { return Math.Max(1, Columns); }
        }

        public QuickAccessCard()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            _titleFont = new Font("Segoe UI Semibold", 12.5f);
            _rowFont = new Font("Segoe UI Semibold", 10.5f);
            _iconFont = new Font(Draw.IconFont, 13f);
            _badgeFont = new Font(Draw.IconFont, 11f);
            SurfaceColor = Color.White;
            PageColor = Color.White;
            HeaderColor = Color.Khaki;
            BorderColor = Color.Gray;
            RowColor = Color.White;
            RowHoverColor = Color.LightGray;
            TextColor = Color.Black;
            AccentColor = Color.OrangeRed;
            GradientFrom = Color.OrangeRed;
            GradientTo = Color.DeepPink;
            BadgeBackColor = Color.Firebrick;
            BadgeForeColor = Color.White;
            Density = 1f;
        }

        private float DpiScale
        {
            get { return DeviceDpi / 96f; }
        }

        public void SetItems(IEnumerable<MenuNode> items)
        {
            _items.Clear();
            _items.AddRange(items);
            _hover = -1;
            Invalidate();
        }

        /// <summary>Chiều cao cần để hiện hết các hàng.</summary>
        public int RequiredHeight(float s)
        {
            return HeaderHeight(s) + TopGap(s) + ((_items.Count + ColumnCount - 1) / ColumnCount) * (RowHeight(s) + RowGap(s)) + (int)(6 * s * Density);
        }

        private int HeaderHeight(float s)
        {
            return (int)(48 * s * (0.75f + 0.25f * Density));
        }

        private int TopGap(float s)
        {
            return (int)(14 * s * Density);
        }

        private int RowGap(float s)
        {
            return (int)(8 * s * Density);
        }

        private int RowHeight(float s)
        {
            return (int)(44 * s * Density);
        }

        private Rectangle RowRect(int i, float s)
        {
            int pad = (int)(14 * s);
            int cols = ColumnCount;
            int gap = (int)(8 * s);
            int w = (Width - pad * 2 - gap * (cols - 1)) / cols;
            int y = HeaderHeight(s) + TopGap(s) + (i / cols) * (RowHeight(s) + RowGap(s));
            return new Rectangle(pad + (i % cols) * (w + gap), y, w, RowHeight(s));
        }

        private int HitRow(Point p)
        {
            float s = DpiScale;
            for (int i = 0; i < _items.Count; i++)
                if (RowRect(i, s).Contains(p))
                    return i;
            return -1;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int h = HitRow(e.Location);
            if (h != _hover)
            {
                _hover = h;
                Cursor = h >= 0 ? Cursors.Hand : Cursors.Default;
                Invalidate();
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            _hover = -1;
            Invalidate();
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (e.Button != MouseButtons.Left)
                return;
            int h = HitRow(e.Location);
            if (h >= 0)
            {
                EventHandler<MenuNode> handler = ItemClicked;
                if (handler != null)
                    handler(this, _items[h]);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            float s = DpiScale;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(PageColor);

            float radius = 14 * s;
            var outer = new RectangleF(1.2f * s, 1.2f * s, Width - 2.4f * s - 0.5f, Height - 2.4f * s - 0.5f);
            using (GraphicsPath card = Draw.Rounded(outer, radius))
            {
                using (var b = new SolidBrush(SurfaceColor))
                    g.FillPath(b, card);

                // Dải tiêu đề gradient: cắt theo hình thẻ để góc trên bo đúng.
                int hh = HeaderHeight(s);
                var old = g.Clip;
                g.SetClip(card, CombineMode.Intersect);
                using (var hb = new SolidBrush(HeaderColor))
                    g.FillRectangle(hb, 0, 0, Width, hh);
                using (var pen = new Pen(Draw.Mix(HeaderColor, GradientTo, 0.35f), 1.2f * s))
                    g.DrawLine(pen, 0, hh, Width, hh);
                g.Clip = old;

                // Viền thẻ: gradient cùng tông, đậm.
                using (var pen = new Pen(Draw.Mix(GradientFrom, BorderColor, 0.25f), 2.2f * s))
                    g.DrawPath(pen, card);
            }

            // Tiêu đề: icon (trong vòng tròn mờ) + tên, căn giữa
            string title = Title ?? "";
            Size ts = TextRenderer.MeasureText(title, _titleFont, new Size(int.MaxValue, int.MaxValue), TextFormatFlags.NoPadding);
            int iconW = (int)(34 * s);
            int totalW = iconW + ts.Width;
            int x = Math.Max((int)(12 * s), (Width - totalW) / 2);
            int hdr = HeaderHeight(s);
            int dia = (int)(28 * s);
            var circle = new Rectangle(x, (hdr - dia) / 2, dia, dia);
            Image groupIcon = IconCatalog.ForGroup(Title);
            if (groupIcon != null)
            {
                // Icon màu: nền tròn trắng, viền cam nhạt.
                using (var cb = new SolidBrush(Color.White))
                    g.FillEllipse(cb, circle);
                using (var cp = new Pen(Draw.Mix(HeaderColor, GradientTo, 0.45f), 1.4f * s))
                    g.DrawEllipse(cp, circle);
                DrawIcon(g, groupIcon, circle, (int)(20 * s));
            }
            else
            {
                using (var cb = new LinearGradientBrush(circle, GradientFrom, GradientTo, LinearGradientMode.ForwardDiagonal))
                    g.FillEllipse(cb, circle);
                TextRenderer.DrawText(g, Glyph ?? "", _iconFont, circle, Color.White,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            }
            int badgeReserve = 0;
            if (BadgeCount > 0)
            {
                string badgeText = BadgeCount > 99 ? "99+" : BadgeCount.ToString();
                Size bsz = TextRenderer.MeasureText(badgeText, _rowFont, new Size(int.MaxValue, int.MaxValue), TextFormatFlags.NoPadding);
                int bh = (int)(22 * s);
                int bw = Math.Max(bh, bsz.Width + (int)(12 * s));
                var br = new Rectangle(Width - bw - (int)(10 * s), (hdr - bh) / 2, bw, bh);
                using (GraphicsPath bp = Draw.Rounded(new RectangleF(br.X, br.Y, br.Width, br.Height), bh / 2f))
                using (var bb = new SolidBrush(BadgeBackColor))
                    g.FillPath(bb, bp);
                TextRenderer.DrawText(g, badgeText, _rowFont, br, BadgeForeColor,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                badgeReserve = bw + (int)(10 * s);
            }
            var titleRect = new Rectangle(x + iconW, 0, Math.Max(0, Width - x - iconW - (int)(10 * s) - badgeReserve), hdr);
            TextRenderer.DrawText(g, title, _titleFont, titleRect, TextColor,
                TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.SingleLine |
                TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);

            for (int i = 0; i < _items.Count; i++)
            {
                Rectangle r = RowRect(i, s);
                var rf = new RectangleF(r.X + 0.5f, r.Y + 0.5f, r.Width - 1.5f, r.Height - 1.5f);
                bool hot = i == _hover;
                using (GraphicsPath p = Draw.Rounded(rf, 9 * s))
                {
                    if (hot)
                    {
                        // Hover: nền gradient nhẹ + quầng sáng quanh viền.
                        using (var hb = new LinearGradientBrush(r, Draw.Mix(SurfaceColor, GradientFrom, 0.22f),
                            Draw.Mix(SurfaceColor, GradientTo, 0.22f), LinearGradientMode.Horizontal))
                            g.FillPath(hb, p);
                        using (var glow = new Pen(Color.FromArgb(70, GradientFrom), 5f * s))
                            g.DrawPath(glow, p);
                        using (var pen = new Pen(GradientFrom, 1.8f * s))
                            g.DrawPath(pen, p);
                    }
                    else
                    {
                        using (var b = new SolidBrush(RowColor))
                            g.FillPath(b, p);
                        using (var pen = new Pen(Draw.Mix(BorderColor, GradientFrom, 0.35f), 1.4f * s))
                            g.DrawPath(pen, p);
                    }
                }

                int bs = Math.Min((int)(30 * s), r.Height - (int)(6 * s));
                // Nhiều cột thì ô hẹp: thu lề quanh icon để chữ đủ chỗ.
                int lead = (int)((ColumnCount > 1 ? 6 : 10) * s);
                var badge = new Rectangle(r.X + lead, r.Y + (r.Height - bs) / 2, bs, bs);
                Image rowIcon = IconCatalog.ForItem(_items[i].Title);
                if (rowIcon != null)
                {
                    // Icon màu trên ô trắng viền nhạt.
                    using (GraphicsPath bp = Draw.Rounded(badge, 8 * s))
                    {
                        using (var bb = new SolidBrush(Color.White))
                            g.FillPath(bb, bp);
                        using (var bpen = new Pen(Draw.Mix(BorderColor, Color.White, 0.55f), 1.2f * s))
                            g.DrawPath(bpen, bp);
                    }
                    DrawIcon(g, rowIcon, badge, (int)(22 * s));
                }
                else
                {
                    using (GraphicsPath bp = Draw.Rounded(badge, 8 * s))
                    using (var bb = new LinearGradientBrush(badge, GradientFrom, GradientTo, LinearGradientMode.ForwardDiagonal))
                        g.FillPath(bb, bp);
                    TextRenderer.DrawText(g, GlyphMap.ForItem(_items[i].Title), _badgeFont, badge, Color.White,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                }

                int textGap = (int)((ColumnCount > 1 ? 6 : 12) * s);
                var textRect = new Rectangle(badge.Right + textGap, r.Y,
                    r.Right - badge.Right - textGap - (int)((ColumnCount > 1 ? 4 : 8) * s), r.Height);
                TextRenderer.DrawText(g, _items[i].Title, _rowFont, textRect, TextColor,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.SingleLine |
                    TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
            }
        }

        private static void DrawIcon(Graphics g, Image icon, Rectangle area, int size)
        {
            size = Math.Min(size, Math.Min(area.Width, area.Height));
            var r = new Rectangle(area.X + (area.Width - size) / 2, area.Y + (area.Height - size) / 2, size, size);
            InterpolationMode oldMode = g.InterpolationMode;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.DrawImage(icon, r);
            g.InterpolationMode = oldMode;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _titleFont.Dispose();
                _rowFont.Dispose();
                _iconFont.Dispose();
                _badgeFont.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
