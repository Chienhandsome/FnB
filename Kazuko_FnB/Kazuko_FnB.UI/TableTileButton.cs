using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Controls;

namespace Kazuko_FnB.UI
{
    /// <summary>
    /// Ô bàn tự vẽ theo ThemeTokens, cỡ cố định không dãn ngang (S8). Trên là ảnh và tên bàn; bàn đang có bill có dải
    /// màu ở đáy ghi tổng tiền kèm "đ", "vào 11:35" và ghi chú bill (khi bật HienThiGhiChuTrenGiaoDienBan); bàn khác ghi
    /// "Trống", tên khách đặt hoặc trạng thái. Nhãn góc trên phải như app gốc (giờ đã ngồi "1h 25'", "Tạm tính", "Đặt"...).
    /// </summary>
    internal sealed class TableTileButton : Control
    {
        private ServiceTableInfo _table;
        private readonly bool _showBillNote;
        private bool _showBillTotal;
        private ThemeTokens _theme;
        private bool _selected;
        private bool _hover;
        private Color _borderColor;

        public ServiceTableInfo TableInfo { get { return _table; } }
        /// <summary>Biểu tượng khu vực (do <see cref="TableIconCache"/> giữ, ô không hủy); null = không vẽ.</summary>
        public Image Icon { get; set; }
        internal Color BorderColorForTest { get { return _borderColor; } }
        internal string BadgeTextForTest { get { return BadgeText(ServerClock.Now); } }
        internal string BillTotalTextForTest { get { return BillTotalText(); } }
        internal string SubTextForTest { get { return SubText(); } }
        internal void PerformClick() { OnClick(EventArgs.Empty); }

        public TableTileButton(ServiceTableInfo table, bool showBillNote, Size size, ThemeTokens theme, bool showBillTotal = true)
        {
            _table = table;
            _showBillNote = showBillNote;
            _showBillTotal = showBillTotal;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.StandardDoubleClick, true);
            Size = size;
            Margin = new Padding((int)(5 * DeviceDpi / 96f));
            Cursor = Cursors.Hand;
            Text = table.Name ?? "";
            ApplyTheme(theme);
        }

        /// <summary>Đổ số liệu mới vào ô đang có (cùng bàn), vẽ lại vì giờ đã ngồi cũng đổi.</summary>
        public void Rebind(ServiceTableInfo table, Image icon)
        {
            _table = table;
            Icon = icon;
            if (Text != (table.Name ?? ""))
                Text = table.Name ?? "";
            ApplyTheme(_theme);
        }

        public void SetSelected(bool selected)
        {
            if (_selected == selected)
                return;
            _selected = selected;
            Invalidate();
        }

        public void SetShowBillTotal(bool show)
        {
            if (_showBillTotal == show)
                return;
            _showBillTotal = show;
            Invalidate();
        }

        public void UpdateBillTotal(decimal billTotal)
        {
            if (_table.BillTotal == billTotal)
                return;
            _table.BillTotal = billTotal;
            Invalidate();
        }

        public void ApplyTheme(ThemeTokens t)
        {
            _theme = t ?? ThemeManager.Current;
            Color fill;
            Color border;
            Color fore;
            TableMapView.ResolveTileColors(_table.Status, _theme, out fill, out border, out fore);
            BackColor = fill;
            ForeColor = fore;
            _borderColor = border;
            Invalidate();
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            _hover = true;
            Invalidate();
            base.OnMouseEnter(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            _hover = false;
            Invalidate();
            base.OnMouseLeave(e);
        }

        private bool IsBusy
        {
            get { return _table.Status == TableStatus.InUse || _table.Status == TableStatus.TempPrinted; }
        }

        /// <summary>Thời gian đã ngồi kiểu app gốc: "35'", "1h 25'".</summary>
        internal static string FormatElapsed(DateTime start, DateTime now)
        {
            int minutes = Math.Max(0, (int)(now - start).TotalMinutes);
            return minutes < 60 ? minutes + "'" : (minutes / 60) + "h " + (minutes % 60) + "'";
        }

        private string BadgeText(DateTime now)
        {
            switch (_table.Status)
            {
                case TableStatus.InUse:
                    return _table.BillStartTime.HasValue ? FormatElapsed(_table.BillStartTime.Value, now) : "";
                case TableStatus.TempPrinted: return "Tạm tính";
                case TableStatus.Reserved: return "Đặt";
                case TableStatus.NeedCleaning: return "Báo dọn";
                case TableStatus.Cleaning: return "Dọn dẹp";
                case TableStatus.UnderRepair: return "Sửa chữa";
                default: return "";
            }
        }

        private string BillTotalText()
        {
            if (!_showBillTotal || !IsBusy)
                return "";
            return NumberInput.FormatForDisplay(_table.BillTotal, 0, true) + " đ";
        }

        private string SubText()
        {
            if (IsBusy)
            {
                if (!_table.BillStartTime.HasValue)
                    return "";
                string text = "vào " + _table.BillStartTime.Value.ToString("HH:mm");
                if (_table.Status == TableStatus.TempPrinted)
                    text += " · " + FormatElapsed(_table.BillStartTime.Value, ServerClock.Now);
                return text;
            }
            if (_table.Status == TableStatus.Reserved)
                return _table.ReservationText ?? "";
            return _table.Status == TableStatus.Empty ? "Trống" : "";
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            ThemeTokens t = _theme ?? ThemeManager.Current;
            float s = DeviceDpi / 96f;

            g.Clear(Parent != null ? Parent.BackColor : t.Background);

            bool empty = _table.Status == TableStatus.Empty;
            Color tone = TableMapView.StatusTone(_table.Status, t);
            // Bàn trống và bàn đang có khách để thân trắng (dải màu ở đáy nói trạng thái); trạng thái khác nhuốm nhạt.
            Color body = empty || IsBusy ? t.Surface : Draw.Mix(t.Surface, tone, 0.16f);
            if (_hover)
                body = Draw.Mix(body, t.Primary, 0.08f);
            float penWidth = (_selected ? 3.2f : empty ? 1.2f : 1.8f) * s;
            Color border = _selected ? t.Primary : empty ? Draw.Mix(t.Surface, _borderColor, 0.60f) : _borderColor;

            var rect = new RectangleF(1.5f * s, 1.5f * s, Width - 3.5f * s, Height - 3.5f * s);
            using (GraphicsPath path = Draw.Rounded(rect, (int)(10 * s)))
            {
                using (var brush = new SolidBrush(body))
                    g.FillPath(brush, path);
                using (var nameFont = new Font(ThemeManager.HeadingFontName, ThemeManager.BodyFontSize * 1.25f, FontStyle.Bold))
                using (var totalFont = new Font(ThemeManager.HeadingFontName, ThemeManager.BodyFontSize * 1.15f, FontStyle.Bold))
                using (var subFont = new Font(ThemeManager.BodyFontName, ThemeManager.SmallFontSize))
                using (var badgeFont = new Font(ThemeManager.BodyFontName, ThemeManager.SmallFontSize - 0.5f, FontStyle.Bold))
                    DrawContent(g, path, t, tone, s, nameFont, totalFont, subFont, badgeFont);
                using (var pen = new Pen(border, penWidth))
                    g.DrawPath(pen, path);
            }
        }

        /// <summary>
        /// Từ trên xuống: ảnh, tên bàn; đáy là dải màu (tổng tiền, "vào …", ghi chú) với bàn có khách,
        /// hoặc dòng chữ trạng thái với bàn khác. Nhãn trạng thái ở góc trên phải. Ô thấp thì bỏ bớt dòng phụ rồi tới ảnh.
        /// </summary>
        private void DrawContent(Graphics g, GraphicsPath card, ThemeTokens t, Color tone, float s,
            Font nameFont, Font totalFont, Font subFont, Font badgeFont)
        {
            const TextFormatFlags center = TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter
                | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine
                | TextFormatFlags.PreserveGraphicsClipping;
            int pad = (int)(5 * s);
            int textW = Math.Max(0, Width - pad * 2);
            string badge = BadgeText(ServerClock.Now);
            string total = BillTotalText();

            var lines = new List<string>();
            string sub = SubText();
            if (string.IsNullOrEmpty(sub) && !IsBusy)
                sub = badge;
            if (!string.IsNullOrEmpty(sub))
                lines.Add(sub);
            if (_showBillNote && IsBusy && !string.IsNullOrEmpty(_table.BillNote))
                lines.Add(_table.BillNote);

            int nameH = TextRenderer.MeasureText("Ag", nameFont).Height;
            int totalH = string.IsNullOrEmpty(total) ? 0 : TextRenderer.MeasureText("Ag", totalFont).Height;
            int subH = TextRenderer.MeasureText("Ag", subFont).Height;
            int minIcon = Icon == null ? 0 : (int)(26 * s);
            int room = Height - pad * 2 - nameH;

            while (lines.Count > 0 && room - totalH - lines.Count * subH < minIcon)
                lines.RemoveAt(lines.Count - 1);
            if (totalH > 0 && room - totalH < 0)
                totalH = 0;

            int footH = totalH + lines.Count * subH;
            if (footH > 0)
                footH += (int)(5 * s);
            int footTop = Height - footH - (int)(2 * s);

            if (IsBusy && footH > 0)
            {
                GraphicsState state = g.Save();
                g.SetClip(card);
                using (var brush = new SolidBrush(tone))
                    g.FillRectangle(brush, 0, footTop, Width, Height - footTop);
                g.Restore(state);
            }

            Size badgeSize = Size.Empty;
            if (_table.Status != TableStatus.Empty && !string.IsNullOrEmpty(badge))
                badgeSize = TextRenderer.MeasureText(badge, badgeFont, Size.Empty, TextFormatFlags.NoPadding);
            var pill = new Rectangle(0, pad, Math.Min(badgeSize.Width + (int)(12 * s), Width - pad * 2), badgeSize.Height + (int)(3 * s));
            pill.X = Width - pad - pill.Width;

            int top = pad;
            int side = Icon == null ? 0 : Math.Min(Width - pad * 2, footTop - pad - nameH);
            // Ảnh chạm nhãn thì hạ ảnh xuống dưới nhãn.
            if (side > 0 && !badgeSize.IsEmpty && (Width + side) / 2 > pill.Left)
            {
                int below = Math.Min(side, footTop - pill.Bottom - nameH);
                if (below >= minIcon)
                {
                    top = pill.Bottom;
                    side = below;
                }
            }
            side = Math.Min(side, (int)(56 * s));
            bool hasIcon = side >= (int)(20 * s);
            int blockH = (hasIcon ? side : 0) + nameH;
            int y = top + Math.Max(0, (footTop - top - blockH) / 2);
            if (hasIcon)
            {
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                int x = (Width - side) / 2;
                // Ô nhỏ không hạ được ảnh: đẩy ảnh sang trái cho khỏi bị nhãn che.
                if (!badgeSize.IsEmpty && y < pill.Bottom && x + side > pill.Left)
                    x = Math.Max(pad, pill.Left - side - (int)(2 * s));
                g.DrawImage(Icon, x, y, side, side);
                y += side;
            }
            bool empty = _table.Status == TableStatus.Empty;
            Color nameColor = empty ? Draw.Mix(t.Text, t.TextMuted, 0.35f) : t.Text;
            TextRenderer.DrawText(g, _table.Name ?? "", nameFont, new Rectangle(pad, y, textW, nameH), nameColor, center);

            // Ô thấp không còn chỗ trên tên thì bỏ nhãn (màu viền và dải đáy vẫn cho biết trạng thái).
            if (!badgeSize.IsEmpty && (hasIcon || y >= pill.Bottom))
            {
                using (GraphicsPath path = Draw.Rounded(pill, pill.Height / 2f))
                using (var brush = new SolidBrush(tone))
                    g.FillPath(brush, path);
                TextRenderer.DrawText(g, badge, badgeFont, pill, ReadableOn(tone, t), center | TextFormatFlags.NoPadding);
            }

            Color footColor = IsBusy ? ReadableOn(tone, t) : t.TextMuted;
            int fy = footTop + Math.Max(0, (Height - (int)(2 * s) - footTop - totalH - lines.Count * subH) / 2);
            if (totalH > 0)
            {
                TextRenderer.DrawText(g, total, totalFont, new Rectangle(pad, fy, textW, totalH), footColor, center);
                fy += totalH;
            }
            foreach (string line in lines)
            {
                TextRenderer.DrawText(g, line, subFont, new Rectangle(pad, fy, textW, subH), footColor, center);
                fy += subH;
            }
        }

        /// <summary>Chữ trên nền màu: nền sáng dùng chữ thường của theme, nền tối dùng chữ trên màu chính.</summary>
        internal static Color ReadableOn(Color bg, ThemeTokens t)
        {
            double lum = (0.299 * bg.R + 0.587 * bg.G + 0.114 * bg.B) / 255.0;
            return lum > 0.6 ? t.Text : t.OnPrimary;
        }
    }
}
