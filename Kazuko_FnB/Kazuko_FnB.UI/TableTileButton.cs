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
    /// Ô bàn tự vẽ theo ThemeTokens, cỡ cố định không dãn ngang (S8).
    /// Tên bàn to canh giữa (cắt "..." khi dài); bàn đang có bill hiện tổng tiền định dạng #,##0 ngay dưới tên bàn;
    /// nhãn góc trên trái như app gốc (thời gian đã ngồi "1h 25'", "Tạm tính", "Đặt"...);
    /// dòng phụ ngắn bên dưới ("vào 11:35", tên khách đặt, "Trống"); ghi chú bill khi bật HienThiGhiChuTrenGiaoDienBan.
    /// </summary>
    internal sealed class TableTileButton : Control
    {
        private readonly ServiceTableInfo _table;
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
        internal string BadgeTextForTest { get { return BadgeText(DateTime.Now); } }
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
            return NumberInput.FormatForDisplay(_table.BillTotal, 0, true);
        }

        private string SubText()
        {
            if (IsBusy)
            {
                if (!_table.BillStartTime.HasValue)
                    return "";
                string text = "vào " + _table.BillStartTime.Value.ToString("HH:mm");
                if (_table.Status == TableStatus.TempPrinted)
                    text += " · " + FormatElapsed(_table.BillStartTime.Value, DateTime.Now);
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

            Color fill = _hover ? Draw.Mix(BackColor, t.Primary, 0.10f) : BackColor;
            float penWidth = _selected ? 2.8f * s : 1.4f * s;
            Color border = _selected ? t.Primary : _borderColor;

            var rect = new RectangleF(1.5f * s, 1.5f * s, Width - 3.5f * s, Height - 3.5f * s);
            using (GraphicsPath path = Draw.Rounded(rect, (int)(8 * s)))
            {
                using (var brush = new SolidBrush(fill))
                    g.FillPath(brush, path);
                using (var pen = new Pen(border, penWidth))
                    g.DrawPath(pen, path);
            }

            int pad = (int)(6 * s);
            const TextFormatFlags center = TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter
                | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine;
            bool empty = _table.Status == TableStatus.Empty;
            Color subColor = empty ? t.TextMuted : Draw.Mix(ForeColor, t.TextMuted, 0.30f);

            using (var nameFont = new Font(ThemeManager.HeadingFontName, ThemeManager.BodyFontSize * 1.3f, FontStyle.Bold))
            using (var totalFont = new Font(ThemeManager.HeadingFontName, ThemeManager.SmallFontSize, FontStyle.Bold))
            using (var subFont = new Font(ThemeManager.BodyFontName, ThemeManager.SmallFontSize))
            using (var badgeFont = new Font(ThemeManager.BodyFontName, ThemeManager.SmallFontSize - 0.5f, FontStyle.Bold))
            {
                int top = pad;
                int badgeTop = pad;
                string badge = BadgeText(DateTime.Now);
                string billTotal = BillTotalText();
                bool hasTotal = !string.IsNullOrEmpty(billTotal);
                int nameH = TextRenderer.MeasureText("Ag", nameFont).Height;
                int totalH = hasTotal ? TextRenderer.MeasureText("Ag", totalFont).Height : 0;
                int subH = TextRenderer.MeasureText("Ag", subFont).Height;
                if (Icon == null && !string.IsNullOrEmpty(badge) && Height >= nameH + (hasTotal ? totalH : subH) + (int)(30 * s))
                    top = DrawBadge(g, badge, badgeFont, pad, s) + (int)(2 * s);

                var lines = new List<string>();
                string sub = SubText();
                if (!string.IsNullOrEmpty(sub))
                    lines.Add(sub);
                if (_showBillNote && IsBusy && !string.IsNullOrEmpty(_table.BillNote))
                    lines.Add(_table.BillNote);

                if (Icon != null)
                {
                    // Ảnh nằm trên, tên, tổng tiền và dòng phụ dồn xuống đáy; bỏ bớt dòng phụ trước để ảnh còn đủ lớn.
                    int minIcon = (int)(28 * s);
                    while (lines.Count > 0 && Height - pad * 2 - nameH - totalH - lines.Count * subH < minIcon)
                        lines.RemoveAt(lines.Count - 1);
                    if (hasTotal && Height - pad * 2 - nameH - totalH < minIcon)
                    {
                        hasTotal = false;
                        totalH = 0;
                    }
                    int side = Math.Min(Width - pad * 2, Height - pad * 2 - nameH - totalH - lines.Count * subH);
                    if (side > 0)
                    {
                        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                        g.DrawImage(Icon, (Width - side) / 2, pad, side, side);
                        top = pad + side;
                    }
                    if (!string.IsNullOrEmpty(badge))
                        DrawBadge(g, badge, badgeFont, badgeTop, s);
                }

                // Bỏ bớt dòng phụ khi ô thấp; ưu tiên giữ tên bàn và tổng tiền bill.
                int avail = Height - top - pad;
                while (lines.Count > 0 && nameH + totalH + lines.Count * subH > avail)
                    lines.RemoveAt(lines.Count - 1);
                if (hasTotal && nameH + totalH > avail)
                {
                    hasTotal = false;
                    totalH = 0;
                }

                int blockH = nameH + totalH + lines.Count * subH;
                int y = top + Math.Max(0, (avail - blockH) / 2);
                int textW = Math.Max(0, Width - pad * 2);
                Color nameColor = empty ? Draw.Mix(ForeColor, t.TextMuted, 0.35f) : ForeColor;
                TextRenderer.DrawText(g, _table.Name ?? "", nameFont, new Rectangle(pad, y, textW, nameH), nameColor, center);
                y += nameH;
                if (hasTotal)
                {
                    TextRenderer.DrawText(g, billTotal, totalFont, new Rectangle(pad, y, textW, totalH), ForeColor, center);
                    y += totalH;
                }
                foreach (string line in lines)
                {
                    TextRenderer.DrawText(g, line, subFont, new Rectangle(pad, y, textW, subH), subColor, center);
                    y += subH;
                }
            }
        }

        /// <summary>Vẽ nhãn góc trên trái theo màu trạng thái; trả về mép dưới của nhãn.</summary>
        private int DrawBadge(Graphics g, string text, Font font, int pad, float s)
        {
            ThemeTokens t = _theme ?? ThemeManager.Current;
            Size sz = TextRenderer.MeasureText(text, font, Size.Empty, TextFormatFlags.NoPadding);
            int padX = (int)(5 * s), padY = (int)(1 * s);
            var r = new Rectangle(pad, pad, Math.Min(sz.Width + padX * 2, Width - pad * 2), sz.Height + padY * 2);
            Color bg = _table.Status == TableStatus.InUse ? t.Danger : _borderColor;
            using (GraphicsPath path = Draw.Rounded(r, (int)(4 * s)))
            using (var brush = new SolidBrush(bg))
                g.FillPath(brush, path);
            TextRenderer.DrawText(g, text, font, r, ReadableOn(bg, t),
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding
                | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
            return r.Bottom;
        }

        /// <summary>Chữ trên nền màu: nền sáng dùng chữ thường của theme, nền tối dùng chữ trên màu chính.</summary>
        internal static Color ReadableOn(Color bg, ThemeTokens t)
        {
            double lum = (0.299 * bg.R + 0.587 * bg.G + 0.114 * bg.B) / 255.0;
            return lum > 0.6 ? t.Text : t.OnPrimary;
        }
    }
}
