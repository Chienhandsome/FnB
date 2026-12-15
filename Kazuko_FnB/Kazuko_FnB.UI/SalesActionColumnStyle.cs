using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.UI.Controls;

namespace Kazuko_FnB.UI
{
    /// <summary>
    /// Kiểu nút dọc icon-trên-chữ và logic đo/xếp cột thao tác dùng chung giữa
    /// "Sử dụng dịch vụ" (ServiceOrderView) và "Quản lý bán hàng / Điều chỉnh hóa đơn" (SalesManageView).
    /// </summary>
    internal static class SalesActionColumnStyle
    {
        internal const int IconSize96 = 14;
        internal const float CompactFontSize = 8.2f;
        internal const float WideFontSize = 8.5f;

        internal static int InitialColumnWidth(float s)
        {
            return (int)(80 * s);
        }

        internal static int SingleLineHeight(float s)
        {
            return (int)Math.Round(42 * s);
        }

        internal static int TwoLineHeight(float s)
        {
            return (int)Math.Round(54 * s);
        }

        internal static Padding ButtonMargin(float s)
        {
            return new Padding(0, (int)Math.Round(2 * s), 0, (int)Math.Round(2 * s));
        }

        /// <summary>Gán icon, bật IconAboveText và gắn vai trò màu (ThemeTokens qua Tag).</summary>
        internal static void ConfigureButton(FlatButton button, string iconName, string roleTag)
        {
            button.Icon = IconCatalog.Named(iconName);
            button.IconSize = IconSize96;
            button.IconAboveText = true;
            button.Tag = roleTag;
        }

        /// <summary>Đổi cỡ chữ gọn/rộng cho nút cột thao tác, giữ nguyên kiểu đậm/thường (vd. nút Xóa in đậm).</summary>
        internal static void ApplyButtonFont(Control button, Font baseFont, bool compact, Dictionary<string, Font> cache)
        {
            float size = compact ? CompactFontSize : WideFontSize;
            FontStyle style = button.Font.Style;
            string key = size + "|" + style;
            Font font;
            if (!cache.TryGetValue(key, out font))
                cache[key] = font = new Font(baseFont.FontFamily, size, style);
            button.Font = font;
        }

        internal static void ApplyFlowButtonFonts(FlowLayoutPanel flow, Font baseFont, bool compact, Dictionary<string, Font> cache)
        {
            if (flow == null)
                return;
            foreach (Control c in flow.Controls)
                if (c is FlatButton)
                    ApplyButtonFont(c, baseFont, compact, cache);
        }

        internal static void DisposeFonts(Dictionary<string, Font> cache)
        {
            foreach (Font f in cache.Values)
                f.Dispose();
            cache.Clear();
        }

        /// <summary>Đo bề rộng nút theo dòng chữ dài nhất (IconAboveText không cộng bề ngang icon), kẹp theo ngưỡng gọn/rộng.</summary>
        internal static int MeasureButtonWidth(IEnumerable<Control> controls, bool compact, float s)
        {
            int textW = 0;
            foreach (Control c in controls)
            {
                var fb = c as FlatButton;
                if (fb == null)
                    continue;
                if (fb.IconAboveText && fb.Icon != null)
                {
                    string l1, l2;
                    FlatButton.SplitStackedLines(fb.Text, out l1, out l2);
                    int w1 = string.IsNullOrEmpty(l1) ? 0 : TextRenderer.MeasureText(l1, fb.Font).Width;
                    int w2 = string.IsNullOrEmpty(l2) ? 0 : TextRenderer.MeasureText(l2, fb.Font).Width;
                    textW = Math.Max(textW, Math.Max(w1, w2));
                }
                else
                {
                    textW = Math.Max(textW, TextRenderer.MeasureText(c.Text, c.Font).Width
                        + (fb.Icon != null ? (int)((fb.IconSize + 6) * s) : 0));
                }
            }
            int minW = compact ? 66 : 70;
            int maxW = compact ? 84 : 92;
            return Math.Min(Math.Max((int)(minW * s), textW + (int)(8 * s)), (int)(maxW * s));
        }

        /// <summary>
        /// Xếp cột nút thao tác: ưu tiên 1 cột (nếu có <paramref name="spacer"/> thì giãn đẩy nhóm dưới xuống đáy);
        /// không đủ chiều cao thì xếp 2 cột; vẫn thiếu thì bật cuộn dọc, không bao giờ cuộn ngang.
        /// </summary>
        internal static void Arrange(
            Panel actionCol,
            FlowLayoutPanel flow,
            Control spacer,
            Control groupEndControl,
            bool compact,
            float s)
        {
            if (actionCol == null || flow == null || !flow.Visible || actionCol.Height <= 0)
                return;

            var shown = new List<Control>();
            foreach (Control c in flow.Controls)
            {
                if (c == spacer || !c.Visible)
                    continue;
                shown.Add(c);
            }

            int avail = actionCol.ClientSize.Height - actionCol.Padding.Vertical;
            int oneColumn = 0;
            foreach (Control c in shown)
                oneColumn += c.Height + c.Margin.Vertical;
            bool two = oneColumn > avail;
            int gap = (int)(4 * s);
            int btnW = MeasureButtonWidth(shown, compact, s);
            int rowW = two ? btnW * 2 + gap : btnW;

            flow.SuspendLayout();
            // Tắt cuộn trước khi xếp lại: thanh cuộn dọc còn sót làm hẹp vùng xếp, ép nút về một cột.
            flow.AutoScroll = false;
            flow.FlowDirection = two ? FlowDirection.LeftToRight : FlowDirection.TopDown;
            flow.WrapContents = two;
            if (spacer != null)
            {
                spacer.Width = rowW;
                spacer.Height = two ? 0 : Math.Max(0, avail - oneColumn - (int)(2 * s));
                flow.SetFlowBreak(spacer, two);
            }
            int needed = 0, inRow = 0;
            for (int i = 0; i < shown.Count; i++)
            {
                Control c = shown[i];
                bool full = !(c is FlatButton);
                Control next = i + 1 < shown.Count ? shown[i + 1] : null;
                bool nextFull = next != null && !(next is FlatButton);
                bool groupEnd = groupEndControl != null && c == groupEndControl;
                c.Width = full ? rowW : btnW;
                c.Margin = new Padding(0, c.Margin.Top, two && !full ? gap : 0, c.Margin.Bottom);
                bool breaks = two && (full || nextFull || groupEnd || inRow == 1);
                flow.SetFlowBreak(c, breaks);
                if (!two || full || inRow == 0)
                    needed += c.Height + c.Margin.Vertical;
                inRow = !two || breaks || full ? 0 : inRow + 1;
            }
            int width = rowW + (two ? gap : 0) + actionCol.Padding.Horizontal + (int)(4 * s);
            bool tooShort = needed > avail;
            if (tooShort)
                width += SystemInformation.VerticalScrollBarWidth; // quá thấp: chỉ cuộn dọc.
            actionCol.Width = width;
            flow.ResumeLayout(true);
            flow.AutoScroll = tooShort;
        }
    }
}
