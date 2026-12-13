using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;
using Kazuko_FnB.Theme;

namespace Kazuko_FnB.UI.Controls
{
    /// <summary>Phần tính bố cục, ẩn mũi tên UpDown và vẽ của <see cref="ThemedTabControl"/>.</summary>
    internal sealed partial class ThemedTabControl
    {
        private const int SW_HIDE = 0;
        private const uint SWP_NOZORDER = 0x0004;
        private const uint SWP_NOACTIVATE = 0x0010;

        internal bool IsTabTruncatedForTest(int index)
        {
            EnsureLayout();
            if (index < 0 || index >= _tabTruncated.Length)
                return false;
            return _tabTruncated[index];
        }

        internal bool HasVisibleUpDownForTest()
        {
            if (!IsHandleCreated)
                return false;
            bool visible = false;
            EnumChildWindows(Handle, delegate(IntPtr child, IntPtr lParam)
            {
                if (IsUpDownWindow(child) && IsWindowVisible(child))
                {
                    visible = true;
                    return false;
                }
                return true;
            }, IntPtr.Zero);
            return visible;
        }

        /// <summary>Tính mức đệm ngang theo bậc 14 → 10 → 6px × DPI (giữ hành vi FitPadding cũ mà không dựng lại handle).</summary>
        private static int FitPaddingX(float s, int avail, int[] textWidths)
        {
            int textSum = 0;
            for (int i = 0; i < textWidths.Length; i++)
                textSum += textWidths[i];
            int gap = Math.Max(2, (int)Math.Round(4 * s));
            int gapSum = textWidths.Length > 1 ? (textWidths.Length - 1) * gap : 0;
            foreach (int level in new[] { 14, 10 })
            {
                int pad = (int)Math.Round(level * s);
                if (textSum + textWidths.Length * 2 * pad + gapSum <= avail)
                    return pad;
            }
            return (int)Math.Round(6 * s);
        }

        private void ComputeTabLayout()
        {
            _layoutDirty = false;
            _lastLayoutWidth = Width;
            _lastLayoutDpi = DeviceDpi;

            float s = DpiScale;
            int count = TabCount;
            int tabH = Math.Max(24, (int)Math.Round(30 * s));
            int minTabW = Math.Max(72, (int)Math.Round(96 * s));
            int gap = Math.Max(2, (int)Math.Round(4 * s));
            int leftMargin = Math.Max(2, (int)Math.Round(2 * s));
            int rightMargin = Math.Max(2, (int)Math.Round(2 * s));

            SyncNativeItemSize(count, tabH, minTabW);

            int dispTop = IsHandleCreated && DisplayRectangle.Top > tabH ? DisplayRectangle.Top : (tabH + Math.Max(4, (int)Math.Round(4 * s)));
            _stripBottom = Math.Max(tabH + 1, dispTop - 1);
            int tabTop = Math.Max(1, _stripBottom - tabH);

            _tabRects = new Rectangle[count];
            _tabTruncated = new bool[count];
            _overflowRect = Rectangle.Empty;
            _hasOverflow = false;

            if (count == 0 || Width <= 4)
            {
                _firstVisible = 0;
                HideUpDown();
                return;
            }

            int avail = Math.Max(0, Width - leftMargin - rightMargin);
            int sel = SelectedIndex >= 0 && SelectedIndex < count ? SelectedIndex : -1;
            var textWidths = new int[count];
            for (int i = 0; i < count; i++)
                textWidths[i] = TextRenderer.MeasureText(TabPages[i].Text ?? "", _boldFont).Width;

            int padH = FitPaddingX(s, avail, textWidths);
            int minTextPad = Math.Max(4, (int)Math.Round(6 * s));
            var natural = new int[count];
            var floorW = new int[count];
            int totalNatural = 0;
            int totalFloor = 0;
            for (int i = 0; i < count; i++)
            {
                natural[i] = Math.Max(textWidths[i] + minTextPad * 2, textWidths[i] + padH * 2);
                floorW[i] = (i == sel) ? natural[i] : Math.Min(natural[i], minTabW);
                totalNatural += natural[i];
                totalFloor += floorW[i];
                if (i > 0)
                {
                    totalNatural += gap;
                    totalFloor += gap;
                }
            }

            if (totalNatural <= avail)
            {
                _firstVisible = 0;
                PlaceSlice(0, count - 1, natural, textWidths, minTextPad, sel, leftMargin, tabTop, tabH, gap);
            }
            else if (totalFloor <= avail)
            {
                _firstVisible = 0;
                int[] widths = DistributeSliceWidths(natural, floorW, 0, count - 1, sel, avail, gap);
                PlaceSlice(0, count - 1, widths, textWidths, minTextPad, sel, leftMargin, tabTop, tabH, gap);
            }
            else
            {
                _hasOverflow = true;
                int overflowW = Math.Max(24, (int)Math.Round(28 * s));
                _overflowRect = new Rectangle(Math.Max(leftMargin, Width - rightMargin - overflowW), tabTop, overflowW, tabH);
                int tabsAvail = Math.Max(0, _overflowRect.Left - gap - leftMargin);

                if (sel >= 0 && floorW[sel] > tabsAvail)
                    floorW[sel] = Math.Max(20, tabsAvail);

                int start = Math.Max(0, Math.Min(_firstVisible, count - 1));
                if (sel >= 0 && sel < start)
                    start = sel;
                while (sel >= 0 && start < sel && SliceSum(floorW, start, sel, gap) > tabsAvail)
                    start++;

                int end = sel >= 0 ? Math.Max(start, sel) : start;
                while (end + 1 < count && SliceSum(floorW, start, end + 1, gap) <= tabsAvail)
                    end++;
                while (start > 0 && SliceSum(floorW, start - 1, end, gap) <= tabsAvail)
                    start--;

                _firstVisible = start;
                int[] widths = DistributeSliceWidths(natural, floorW, start, end, sel, tabsAvail, gap);
                PlaceSlice(start, end, widths, textWidths, minTextPad, sel, leftMargin, tabTop, tabH, gap);
            }

            HideUpDown();
        }

        private void PlaceSlice(int start, int end, int[] widths, int[] textWidths, int minTextPad, int sel, int leftMargin, int tabTop, int tabH, int gap)
        {
            int x = leftMargin;
            for (int i = start; i <= end; i++)
            {
                int w = widths[i];
                _tabRects[i] = new Rectangle(x, tabTop, w, tabH);
                _tabTruncated[i] = (i != sel) && (textWidths[i] + minTextPad * 2 > w);
                x += w + gap;
            }
        }

        private static int SliceSum(int[] arr, int start, int end, int gap)
        {
            int sum = 0;
            for (int i = start; i <= end; i++)
            {
                sum += arr[i];
                if (i > start)
                    sum += gap;
            }
            return sum;
        }

        private static int[] DistributeSliceWidths(int[] natural, int[] floorW, int start, int end, int sel, int avail, int gap)
        {
            var widths = new int[natural.Length];
            int used = 0;
            for (int i = start; i <= end; i++)
            {
                widths[i] = floorW[i];
                used += widths[i];
                if (i > start)
                    used += gap;
            }

            int surplus = Math.Max(0, avail - used);
            while (surplus > 0)
            {
                int growable = 0;
                for (int i = start; i <= end; i++)
                    if (i != sel && widths[i] < natural[i])
                        growable++;
                if (growable == 0)
                    break;
                int share = Math.Max(1, surplus / growable);
                int spent = 0;
                for (int i = start; i <= end && surplus > 0; i++)
                {
                    if (i == sel || widths[i] >= natural[i])
                        continue;
                    int add = Math.Min(surplus, Math.Min(share, natural[i] - widths[i]));
                    widths[i] += add;
                    surplus -= add;
                    spent += add;
                }
                if (spent == 0)
                    break;
            }
            return widths;
        }

        private void SyncNativeItemSize(int count, int tabH, int minTabW)
        {
            if (_updatingItemSize)
                return;
            int targetW = count > 0 && Width > 24
                ? Math.Max(8, Math.Min(minTabW, (Width - 16) / count))
                : minTabW;
            if (ItemSize.Width == targetW && ItemSize.Height == tabH)
                return;
            _updatingItemSize = true;
            try
            {
                ItemSize = new Size(targetW, tabH);
            }
            finally
            {
                _updatingItemSize = false;
            }
        }

        private void HideUpDown()
        {
            if (!IsHandleCreated)
                return;
            EnumChildWindows(Handle, delegate(IntPtr child, IntPtr lParam)
            {
                if (IsUpDownWindow(child))
                {
                    ShowWindow(child, SW_HIDE);
                    SetWindowPos(child, IntPtr.Zero, -1000, -1000, 0, 0, SWP_NOZORDER | SWP_NOACTIVATE);
                }
                return true;
            }, IntPtr.Zero);
        }

        private static bool IsUpDownWindow(IntPtr hWnd)
        {
            var sb = new StringBuilder(64);
            int len = GetClassName(hWnd, sb, sb.Capacity);
            return len > 0 && string.Equals(sb.ToString(), "msctls_updown32", StringComparison.OrdinalIgnoreCase);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            EnsureLayout();
            ThemeTokens t = ThemeManager.Current;
            Graphics g = e.Graphics;
            float s = DpiScale;

            g.Clear(t.Background);

            if (TabCount == 0)
                return;

            Rectangle page = DisplayRectangle;
            int contentTop = Math.Min(_stripBottom, Math.Max(0, page.Top - 2));
            if (Height > contentTop)
            {
                Color pageBg = SelectedTab != null && !SelectedTab.BackColor.IsEmpty
                    ? SelectedTab.BackColor
                    : t.Surface;
                using (var pageBrush = new SolidBrush(pageBg))
                    g.FillRectangle(pageBrush, 0, contentTop, Width, Height - contentTop);
                using (var border = new Pen(t.Border, 1f))
                {
                    g.DrawLine(border, 0, _stripBottom, Width, _stripBottom);
                    g.DrawLine(border, 0, _stripBottom, 0, Height - 1);
                    g.DrawLine(border, Width - 1, _stripBottom, Width - 1, Height - 1);
                    g.DrawLine(border, 0, Height - 1, Width - 1, Height - 1);
                }
            }

            g.SmoothingMode = SmoothingMode.AntiAlias;

            for (int i = 0; i < _tabRects.Length; i++)
            {
                if (i == SelectedIndex || _tabRects[i].IsEmpty)
                    continue;
                DrawTab(g, t, i, false, i == _hoverTab, s);
            }

            if (_hasOverflow && !_overflowRect.IsEmpty)
                DrawOverflowButton(g, t, s);

            if (SelectedIndex >= 0 && SelectedIndex < _tabRects.Length && !_tabRects[SelectedIndex].IsEmpty)
                DrawTab(g, t, SelectedIndex, true, false, s);
        }

        private void DrawTab(Graphics g, ThemeTokens t, int index, bool selected, bool hover, float s)
        {
            Rectangle b = _tabRects[index];
            float radius = 6f * s;
            float bottom = selected ? _stripBottom + 1f : _stripBottom;
            var rf = new RectangleF(b.X + 0.5f, b.Y + 0.5f, Math.Max(1f, b.Width - 1f), Math.Max(1f, bottom - b.Y - 0.5f));

            Color rest = Draw.Mix(t.Surface, t.Primary, 0.12f);
            Color fill = selected ? t.Surface : (hover ? Draw.Mix(rest, t.Surface, 0.50f) : rest);
            Color borderColor = selected ? t.Border : Draw.Mix(t.Border, t.Background, 0.25f);

            using (GraphicsPath path = CreateTopRoundedPath(rf, radius))
            {
                using (var br = new SolidBrush(fill))
                    g.FillPath(br, path);

                if (selected)
                {
                    float accentH = Math.Max(2f, 3f * s);
                    GraphicsState state = g.Save();
                    try
                    {
                        g.SetClip(path, CombineMode.Intersect);
                        using (var accent = new SolidBrush(t.Primary))
                            g.FillRectangle(accent, rf.X - 1f, rf.Y - 0.5f, rf.Width + 2f, accentH + 0.5f);
                    }
                    finally
                    {
                        g.Restore(state);
                    }
                }

                using (var pen = new Pen(borderColor, 1f))
                    DrawTopRoundedBorder(g, pen, rf, radius, !selected);
            }

            if (selected)
            {
                using (var cover = new SolidBrush(t.Surface))
                    g.FillRectangle(cover, b.X + 1f, _stripBottom - 0.5f, Math.Max(0f, b.Width - 2f), 2.5f);
            }

            int padH = Math.Max(4, (int)Math.Round(6 * s));
            int accentOffset = selected ? Math.Max(1, (int)Math.Round(1.5f * s)) : 0;
            var textRect = new Rectangle(b.X + padH, b.Y + accentOffset, Math.Max(1, b.Width - padH * 2), Math.Max(1, b.Height - accentOffset));
            Font font = selected ? _boldFont : _bodyFont;
            Color textColor = selected ? t.Text : t.TextMuted;

            TextRenderer.DrawText(g, TabPages[index].Text ?? "", font, textRect, textColor,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine |
                TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
        }

        private void DrawOverflowButton(Graphics g, ThemeTokens t, float s)
        {
            Rectangle b = _overflowRect;
            float radius = 6f * s;
            var rf = new RectangleF(b.X + 0.5f, b.Y + 0.5f, Math.Max(1f, b.Width - 1f), Math.Max(1f, _stripBottom - b.Y - 0.5f));
            Color rest = Draw.Mix(t.Surface, t.Primary, 0.12f);
            Color fill = _hoverOverflow ? Draw.Mix(rest, t.Surface, 0.50f) : rest;

            using (GraphicsPath path = CreateTopRoundedPath(rf, radius))
            {
                using (var br = new SolidBrush(fill))
                    g.FillPath(br, path);
                using (var pen = new Pen(t.Border, 1f))
                    DrawTopRoundedBorder(g, pen, rf, radius, true);
            }

            TextRenderer.DrawText(g, "»", _boldFont, b, _hoverOverflow ? t.Primary : t.Text,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine |
                TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
        }

        private static GraphicsPath CreateTopRoundedPath(RectangleF r, float radius)
        {
            var p = new GraphicsPath();
            float d = Math.Min(radius * 2f, Math.Min(r.Width, r.Height));
            if (d <= 1f)
            {
                p.AddRectangle(r);
                return p;
            }
            p.AddArc(r.X, r.Y, d, d, 180f, 90f);
            p.AddArc(r.Right - d, r.Y, d, d, 270f, 90f);
            p.AddLine(r.Right, r.Bottom, r.X, r.Bottom);
            p.CloseFigure();
            return p;
        }

        private static void DrawTopRoundedBorder(Graphics g, Pen pen, RectangleF r, float radius, bool drawBottom)
        {
            float d = Math.Min(radius * 2f, Math.Min(r.Width, r.Height));
            using (var p = new GraphicsPath())
            {
                if (d <= 1f)
                {
                    p.AddLine(r.X, r.Bottom, r.X, r.Y);
                    p.AddLine(r.X, r.Y, r.Right, r.Y);
                    p.AddLine(r.Right, r.Y, r.Right, r.Bottom);
                }
                else
                {
                    p.AddLine(r.X, r.Bottom, r.X, r.Y + d / 2f);
                    p.AddArc(r.X, r.Y, d, d, 180f, 90f);
                    p.AddArc(r.Right - d, r.Y, d, d, 270f, 90f);
                    p.AddLine(r.Right, r.Y + d / 2f, r.Right, r.Bottom);
                }
                if (drawBottom)
                    p.AddLine(r.Right, r.Bottom, r.X, r.Bottom);
                g.DrawPath(pen, p);
            }
        }

        private delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

        [DllImport("user32.dll")]
        private static extern bool EnumChildWindows(IntPtr hWndParent, EnumWindowsProc lpEnumFunc, IntPtr lParam);

        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        private static extern int GetClassName(IntPtr hWnd, StringBuilder lpClassName, int nMaxCount);

        [DllImport("user32.dll")]
        private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

        [DllImport("user32.dll")]
        private static extern bool IsWindowVisible(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int x, int y, int cx, int cy, uint uFlags);
    }
}
