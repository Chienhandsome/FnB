using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using Kazuko_FnB.Services;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Infrastructure;
using Kazuko_FnB.Data;
using Kazuko_FnB.Theme;

namespace Kazuko_FnB.UI.Controls
{
    /// <summary>
    /// Thẻ "Truy cập nhanh": dải tiêu đề nền màu chính (icon tròn trắng + tên canh trái), ô icon lớn minh họa nhóm bên trái,
    /// các hàng chức năng chữ đậm, icon nhỏ trước chữ (Chiến chọn theo ảnh mẫu 13/12/2026).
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
        /// <summary>Màu chữ trên dải tiêu đề (nền màu chính).</summary>
        public Color HeaderTextColor { get; set; }
        public Color BorderColor { get; set; }
        public Color PanelBackColor { get; set; }
        public Color RowColor { get; set; }
        public Color RowBorderColor { get; set; }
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
            // Có ô icon lớn thì hàng hẹp lại: xếp một cột để chữ không bị cắt.
            get { return PanelWidth(DpiScale) > 0 ? 1 : Math.Max(1, Columns); }
        }

        public QuickAccessCard()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            _titleFont = AppFonts.Bold(11f);
            _rowFont = AppFonts.Bold(9.75f);
            _iconFont = new Font(Draw.IconFont, 12f);
            _badgeFont = new Font(Draw.IconFont, 10.5f);
            SurfaceColor = Color.White;
            PageColor = Color.White;
            HeaderColor = Color.Khaki;
            HeaderTextColor = Color.White;
            BorderColor = Color.LightGray;
            PanelBackColor = Color.Empty;
            RowColor = Color.FromArgb(248, 249, 250);
            RowBorderColor = Color.FromArgb(222, 222, 226);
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
            int rows = (_items.Count + ColumnCount - 1) / ColumnCount;
            int rowsH = rows > 0 ? rows * RowHeight(s) + (rows - 1) * RowGap(s) : 0;
            return HeaderHeight(s) + TopGap(s) + rowsH + BottomGap(s);
        }

        private int HeaderHeight(float s)
        {
            return (int)(38 * s * (0.78f + 0.22f * Density));
        }

        private int TopGap(float s)
        {
            return (int)(10 * s * Density);
        }

        private int BottomGap(float s)
        {
            return (int)(10 * s * Density);
        }

        private int RowGap(float s)
        {
            return (int)(6 * s * Density);
        }

        private int RowHeight(float s)
        {
            return (int)(35 * s * Density);
        }

        private Rectangle RowRect(int i, float s)
        {
            int pad = (int)(10 * s);
            int left = pad + PanelWidth(s);
            left += left > pad ? (int)(10 * s) : 0;
            int cols = ColumnCount;
            int gap = (int)(6 * s);
            int w = (Width - left - pad - gap * (cols - 1)) / cols;
            int y = HeaderHeight(s) + TopGap(s) + (i / cols) * (RowHeight(s) + RowGap(s));
            return new Rectangle(left + (i % cols) * (w + gap), y, w, RowHeight(s));
        }

        /// <summary>Bề ngang ô icon lớn bên trái (0 = thẻ hẹp, bỏ ô).</summary>
        private int PanelWidth(float s)
        {
            if (Width < (int)(290 * s))
                return 0;
            return Math.Min((int)(76 * s), Width / 5);
        }

        private Rectangle PanelRect(float s)
        {
            int pw = PanelWidth(s);
            if (pw <= 0)
                return Rectangle.Empty;
            int pad = (int)(10 * s);
            int top = HeaderHeight(s) + TopGap(s);
            int bottomPad = BottomGap(s);
            int rows = (_items.Count + ColumnCount - 1) / ColumnCount;
            int rowsH = rows > 0 ? rows * RowHeight(s) + (rows - 1) * RowGap(s) : 0;
            int h = Math.Max(rowsH, Height - top - bottomPad);
            return new Rectangle(pad, top, pw, Math.Max(0, h));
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

            float radius = 10f * s;
            var outer = new RectangleF(0.6f * s, 0.6f * s, Width - 1.2f * s - 0.5f, Height - 1.2f * s - 0.5f);
            using (GraphicsPath card = Draw.Rounded(outer, radius))
            {
                using (var b = new SolidBrush(SurfaceColor))
                    g.FillPath(b, card);

                using (var pen = new Pen(BorderColor, 1.1f * s))
                    g.DrawPath(pen, card);
            }

            int hh = HeaderHeight(s);
            using (GraphicsPath hdrPath = TopRounded(outer, radius, hh))
            using (var hb = new SolidBrush(HeaderColor))
                g.FillPath(hb, hdrPath);

            // Tiêu đề: icon (vòng tròn trắng) + tên chữ đậm, canh trái
            string title = Title ?? "";
            int x = (int)(11 * s);
            int hdr = hh;
            int dia = (int)(24 * s);
            int iconW = dia + (int)(9 * s);
            var circle = new Rectangle(x, (hdr - dia) / 2, dia, dia);
            Image groupIcon = IconCatalog.ForGroup(Title);
            if (groupIcon != null)
            {
                using (var cb = new SolidBrush(Color.White))
                    g.FillEllipse(cb, circle);
                DrawIcon(g, groupIcon, circle, (int)(16 * s));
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
                int bh = (int)(20 * s);
                int bw = Math.Max(bh, bsz.Width + (int)(10 * s));
                var br = new Rectangle(Width - bw - (int)(10 * s), (hdr - bh) / 2, bw, bh);
                using (GraphicsPath bp = Draw.Rounded(new RectangleF(br.X, br.Y, br.Width, br.Height), bh / 2f))
                using (var bb = new SolidBrush(BadgeBackColor))
                    g.FillPath(bb, bp);
                TextRenderer.DrawText(g, badgeText, _rowFont, br, BadgeForeColor,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                badgeReserve = bw + (int)(10 * s);
            }
            var titleRect = new Rectangle(x + iconW, 0, Math.Max(0, Width - x - iconW - (int)(10 * s) - badgeReserve), hdr);
            TextRenderer.DrawText(g, title, _titleFont, titleRect, HeaderTextColor,
                TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.SingleLine |
                TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);

            PaintPanel(g, s, groupIcon);

            Color rowBorder = RowBorderColor.IsEmpty ? BorderColor : RowBorderColor;
            for (int i = 0; i < _items.Count; i++)
            {
                Rectangle r = RowRect(i, s);
                var rf = new RectangleF(r.X + 0.5f, r.Y + 0.5f, r.Width - 1f, r.Height - 1f);
                bool hot = i == _hover;
                using (GraphicsPath p = Draw.Rounded(rf, 7f * s))
                {
                    if (hot)
                    {
                        using (var hb = new SolidBrush(RowHoverColor))
                            g.FillPath(hb, p);
                        using (var pen = new Pen(AccentColor, 1.3f * s))
                            g.DrawPath(pen, p);
                    }
                    else
                    {
                        using (var b = new SolidBrush(RowColor))
                            g.FillPath(b, p);
                        using (var pen = new Pen(rowBorder, 1f * s))
                            g.DrawPath(pen, p);
                    }
                }

                // Icon nhỏ trước chữ, chữ đậm.
                int bs = Math.Min((int)(19 * s), r.Height - (int)(8 * s));
                int lead = (int)((ColumnCount > 1 ? 8 : 10) * s);
                var badge = new Rectangle(r.X + lead, r.Y + (r.Height - bs) / 2, bs, bs);
                Image rowIcon = IconCatalog.ForItem(_items[i].Title);
                if (rowIcon != null)
                {
                    DrawIcon(g, rowIcon, badge, bs);
                }
                else
                {
                    TextRenderer.DrawText(g, GlyphMap.ForItem(_items[i].Title), _badgeFont, badge, AccentColor,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                }

                int textX = badge.Right + (int)(8 * s);
                var textRect = new Rectangle(textX, r.Y, Math.Max(0, r.Right - textX - (int)(7 * s)), r.Height);
                string rowTitle = _items[i].Title ?? "";
                const TextFormatFlags rowFlags = TextFormatFlags.VerticalCenter | TextFormatFlags.Left |
                                                 TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding;
                int rowNeed = TextRenderer.MeasureText(g, rowTitle, _rowFont, Size.Empty, TextFormatFlags.SingleLine | TextFormatFlags.NoPadding).Width;
                if (rowNeed > textRect.Width && textRect.Width > 0)
                {
                    float rowSz = Math.Max(_rowFont.Size * 0.84f, _rowFont.Size * textRect.Width / (float)rowNeed);
                    using (var fitRow = new Font(_rowFont.FontFamily, rowSz, _rowFont.Style))
                        TextRenderer.DrawText(g, rowTitle, fitRow, textRect, TextColor, rowFlags);
                }
                else
                {
                    TextRenderer.DrawText(g, rowTitle, _rowFont, textRect, TextColor, rowFlags);
                }
            }
        }

        private static GraphicsPath TopRounded(RectangleF r, float radius, float bottom)
        {
            var p = new GraphicsPath();
            float h = Math.Max(1f, bottom - r.Y);
            float d = Math.Min(radius * 2f, Math.Min(r.Width, h * 2f));
            if (d <= 1f)
            {
                p.AddRectangle(new RectangleF(r.X, r.Y, r.Width, h));
                return p;
            }
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddLine(r.Right, bottom, r.X, bottom);
            p.CloseFigure();
            return p;
        }

        /// <summary>Ô nền nhạt không viền bên trái với icon lớn của nhóm.</summary>
        private void PaintPanel(Graphics g, float s, Image groupIcon)
        {
            Rectangle pr = PanelRect(s);
            if (pr.IsEmpty || pr.Height <= 0)
                return;
            Color panelFill = PanelBackColor.IsEmpty ? Draw.Mix(SurfaceColor, AccentColor, 0.07f) : PanelBackColor;
            using (GraphicsPath pp = Draw.Rounded(new RectangleF(pr.X, pr.Y, pr.Width, pr.Height), 8f * s))
            using (var b = new SolidBrush(panelFill))
                g.FillPath(b, pp);
            int size = (int)(Math.Min(pr.Width, pr.Height) * 0.68f);
            if (groupIcon != null)
                DrawIcon(g, groupIcon, pr, size);
            else
                using (var f = new Font(Draw.IconFont, Math.Max(8f, size * 0.55f / s)))
                    TextRenderer.DrawText(g, Glyph ?? "", f, pr, AccentColor,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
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
