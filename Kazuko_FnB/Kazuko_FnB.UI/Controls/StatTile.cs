using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Infrastructure;
using Kazuko_FnB.Services;
using Kazuko_FnB.Data;
using Kazuko_FnB.Theme;

namespace Kazuko_FnB.UI.Controls
{
    /// <summary>Ô thống kê nhỏ ở cuối màn Truy cập nhanh: icon + tên chỉ tiêu + giá trị ("—" khi chưa có số liệu).</summary>
    internal sealed class StatTile : Control
    {
        private readonly Font _captionFont;
        private readonly Font _valueFont;
        private readonly Font _unitFont;
        private string _value = "—";

        public string Caption { get; set; }
        /// <summary>Chức năng mở khi bấm ô (null = ô chỉ hiện số).</summary>
        public object Target { get; set; }
        private bool _hot;
        public Image Icon { get; set; }

        public Color PageColor { get; set; }
        public Color SurfaceColor { get; set; }
        public Color BorderColor { get; set; }
        public Color IconBackColor { get; set; }
        public Color CaptionColor { get; set; }
        public Color ValueColor { get; set; }
        public Color UnitColor { get; set; }
        public Color AccentFrom { get; set; }
        public Color AccentTo { get; set; }

        /// <summary>Giá trị hiển thị; để trống/null thì hiện "—". Chữ dài hơn ô thì co cỡ chữ cho vừa, không cắt số.</summary>
        public string Value
        {
            get { return _value; }
            set
            {
                _value = string.IsNullOrEmpty(value) ? "—" : value;
                Invalidate();
            }
        }

        public StatTile()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            _captionFont = AppFonts.Bold(9.75f);
            _valueFont = AppFonts.Bold(13.5f);
            _unitFont = AppFonts.Body(10.5f);
            PageColor = Color.White;
            SurfaceColor = Color.White;
            BorderColor = Color.LightGray;
            IconBackColor = Color.Empty;
            CaptionColor = Color.Black;
            ValueColor = Color.OrangeRed;
            UnitColor = Color.Black;
            AccentFrom = Color.Orange;
            AccentTo = Color.OrangeRed;
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            base.OnMouseEnter(e);
            if (Target == null)
                return;
            _hot = true;
            Cursor = Cursors.Hand;
            Invalidate();
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            _hot = false;
            Cursor = Cursors.Default;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            float s = DeviceDpi / 96f;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(PageColor);

            var r = new RectangleF(0.6f * s, 0.6f * s, Width - 1.2f * s - 0.5f, Height - 1.2f * s - 0.5f);
            using (GraphicsPath p = Draw.Rounded(r, 10f * s))
            {
                using (var b = new SolidBrush(SurfaceColor))
                    g.FillPath(b, p);
                using (var pen = new Pen(_hot ? AccentFrom : BorderColor, (_hot ? 1.8f : 1.1f) * s))
                    g.DrawPath(pen, p);
            }

            int pad = (int)(9 * s);
            int boxSz = Math.Max((int)(26 * s), Math.Min((int)(46 * s), Height - pad * 2));
            var iconBox = new Rectangle(pad, (Height - boxSz) / 2, boxSz, boxSz);
            Color boxFill = IconBackColor.IsEmpty ? Draw.Mix(SurfaceColor, AccentFrom, 0.13f) : IconBackColor;
            using (GraphicsPath ibp = Draw.Rounded(new RectangleF(iconBox.X, iconBox.Y, iconBox.Width, iconBox.Height), 9f * s))
            using (var ib = new SolidBrush(boxFill))
                g.FillPath(ib, ibp);

            if (Icon != null)
            {
                int isz = (int)(boxSz * 0.62f);
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.DrawImage(Icon, new Rectangle(iconBox.X + (iconBox.Width - isz) / 2, iconBox.Y + (iconBox.Height - isz) / 2, isz, isz));
            }

            int tx = iconBox.Right + (int)(6 * s);
            int tw = Math.Max(0, Width - tx - (int)(7 * s));
            const TextFormatFlags centerFlags = TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
                                                TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding;
            int capH = (int)(19 * s);
            int valH = (int)(24 * s);
            int top = (Height - capH - valH - (int)(2 * s)) / 2;
            var capRect = new Rectangle(tx, top, tw, capH);
            string cap = Caption ?? "";
            int capNeed = TextRenderer.MeasureText(g, cap, _captionFont, Size.Empty, TextFormatFlags.SingleLine | TextFormatFlags.NoPadding).Width;
            if (capNeed > tw && tw > 0)
            {
                float capSz = Math.Max(_captionFont.Size * 0.72f, _captionFont.Size * tw / (float)capNeed);
                using (var fitCap = new Font(_captionFont.FontFamily, capSz, _captionFont.Style))
                    TextRenderer.DrawText(g, cap, fitCap, capRect, CaptionColor, centerFlags);
            }
            else
            {
                TextRenderer.DrawText(g, cap, _captionFont, capRect, CaptionColor, centerFlags);
            }

            var valueRect = new Rectangle(tx, top + capH + (int)(2 * s), tw, valH);
            DrawCenteredValue(g, valueRect);
        }

        private void DrawCenteredValue(Graphics g, Rectangle area)
        {
            if (area.Width <= 0)
                return;
            string numPart, unitPart;
            SplitNumberAndUnit(_value, out numPart, out unitPart);
            Color unitCol = UnitColor.IsEmpty ? CaptionColor : UnitColor;
            const TextFormatFlags measureFlags = TextFormatFlags.SingleLine | TextFormatFlags.NoPadding;
            const TextFormatFlags drawFlags = TextFormatFlags.SingleLine | TextFormatFlags.NoPadding |
                                              TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis;

            if (numPart == null)
            {
                // Chuỗi trạng thái chữ (vd. "Chưa gắn cửa hàng"): dùng cỡ chữ vừa, căn giữa.
                int needText = TextRenderer.MeasureText(g, unitPart, _unitFont, Size.Empty, measureFlags).Width;
                if (needText > area.Width)
                {
                    float sz = Math.Max(_unitFont.Size * 0.65f, _unitFont.Size * area.Width / (float)needText);
                    using (var fit = new Font(_unitFont.FontFamily, sz, FontStyle.Bold))
                        TextRenderer.DrawText(g, unitPart, fit, area, unitCol, drawFlags | TextFormatFlags.HorizontalCenter);
                }
                else
                {
                    using (var boldUnit = new Font(_unitFont.FontFamily, _unitFont.Size, FontStyle.Bold))
                        TextRenderer.DrawText(g, unitPart, boldUnit, area, unitCol, drawFlags | TextFormatFlags.HorizontalCenter);
                }
                return;
            }

            if (string.IsNullOrEmpty(unitPart))
            {
                int need = TextRenderer.MeasureText(g, numPart, _valueFont, Size.Empty, measureFlags).Width;
                if (need > area.Width)
                {
                    float size = Math.Max(_valueFont.Size * 0.55f, _valueFont.Size * area.Width / (float)need);
                    using (var fit = new Font(_valueFont.FontFamily, size, _valueFont.Style))
                        TextRenderer.DrawText(g, numPart, fit, area, ValueColor, drawFlags | TextFormatFlags.HorizontalCenter);
                }
                else
                {
                    TextRenderer.DrawText(g, numPart, _valueFont, area, ValueColor, drawFlags | TextFormatFlags.HorizontalCenter);
                }
                return;
            }

            int nw = TextRenderer.MeasureText(g, numPart, _valueFont, Size.Empty, measureFlags).Width;
            int uw = TextRenderer.MeasureText(g, unitPart, _unitFont, Size.Empty, measureFlags).Width;
            int total = nw + uw;
            if (total <= area.Width)
            {
                int sx = area.X + (area.Width - total) / 2;
                TextRenderer.DrawText(g, numPart, _valueFont, new Rectangle(sx, area.Y, nw, area.Height), ValueColor, drawFlags | TextFormatFlags.Left);
                TextRenderer.DrawText(g, unitPart, _unitFont, new Rectangle(sx + nw, area.Y + 1, uw, area.Height), unitCol, drawFlags | TextFormatFlags.Left);
            }
            else
            {
                float ratio = Math.Max(0.55f, area.Width / (float)total);
                using (var fn = new Font(_valueFont.FontFamily, _valueFont.Size * ratio, _valueFont.Style))
                using (var fu = new Font(_unitFont.FontFamily, _unitFont.Size * ratio, _unitFont.Style))
                {
                    int fnw = TextRenderer.MeasureText(g, numPart, fn, Size.Empty, measureFlags).Width;
                    int fuw = TextRenderer.MeasureText(g, unitPart, fu, Size.Empty, measureFlags).Width;
                    int ftot = Math.Min(area.Width, fnw + fuw);
                    int sx = area.X + (area.Width - ftot) / 2;
                    TextRenderer.DrawText(g, numPart, fn, new Rectangle(sx, area.Y, Math.Min(fnw, area.Width), area.Height), ValueColor, drawFlags | TextFormatFlags.Left);
                    int rem = Math.Max(0, area.Right - (sx + fnw));
                    if (rem > 0)
                        TextRenderer.DrawText(g, unitPart, fu, new Rectangle(sx + fnw, area.Y + 1, rem, area.Height), unitCol, drawFlags | TextFormatFlags.Left);
                }
            }
        }

        private static void SplitNumberAndUnit(string text, out string numPart, out string unitPart)
        {
            if (string.IsNullOrEmpty(text) || text == "—")
            {
                numPart = "—";
                unitPart = null;
                return;
            }
            int i = 0;
            if (text[0] == '-' && text.Length > 1 && char.IsDigit(text[1]))
                i = 1;
            else if (!char.IsDigit(text[0]))
            {
                numPart = null;
                unitPart = text;
                return;
            }
            while (i < text.Length)
            {
                char c = text[i];
                if (char.IsDigit(c) || c == '.' || c == ',' || c == '/')
                {
                    i++;
                    continue;
                }
                if (c == ' ' && i + 1 < text.Length && (char.IsDigit(text[i + 1]) || text[i + 1] == '/'))
                {
                    i++;
                    continue;
                }
                break;
            }
            numPart = text.Substring(0, i);
            unitPart = i < text.Length ? text.Substring(i) : null;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _captionFont.Dispose();
                _valueFont.Dispose();
                _unitFont.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
