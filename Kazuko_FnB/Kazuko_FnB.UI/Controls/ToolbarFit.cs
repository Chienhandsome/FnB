using System;
using System.Windows.Forms;

namespace Kazuko_FnB.UI.Controls
{
    /// <summary>
    /// Cho hàng nút trong thanh công cụ (FlowLayoutPanel không xuống dòng) vừa bề ngang: khung hẹp thì nén dần lề chữ trong nút
    /// rồi khoảng cách giữa nút, thay vì để nút cuối tràn ra mép phải bị cắt. Khung rộng lại thì trả về số đo ban đầu.
    /// Số đo ban đầu (bề rộng, lề phải từng nút) lấy lúc gắn: gọi sau khi đã thêm và đặt kích thước các nút.
    /// </summary>
    internal static class ToolbarFit
    {
        private static int ContentWidth(Control c, float s, out bool hasIcon)
        {
            int w = TextRenderer.MeasureText(c.Text, c.Font).Width;
            var fb = c as FlatButton;
            hasIcon = fb != null && fb.Icon != null;
            if (hasIcon)
            {
                int gap = string.IsNullOrEmpty(fb.Text) ? 0 : 6;
                w += (int)Math.Round((fb.IconSize + gap) * s);
            }
            return w;
        }

        public static void Attach(FlowLayoutPanel flow)
        {
            int n = flow.Controls.Count;
            if (n == 0)
                return;
            var buttons = new Control[n];
            var contentW = new int[n];
            var isIcon = new bool[n];
            float initScale = flow.DeviceDpi / 96f;
            int textPad = int.MaxValue, gap = 0;
            for (int i = 0; i < n; i++)
            {
                buttons[i] = flow.Controls[i];
                contentW[i] = ContentWidth(buttons[i], initScale, out isIcon[i]);
                textPad = Math.Min(textPad, Math.Max(0, buttons[i].Width - contentW[i]));
                gap = Math.Max(gap, buttons[i].Margin.Right);
            }
            int maxPad = textPad, maxGap = gap;

            Action fit = delegate
            {
                int avail = flow.ClientSize.Width - flow.Padding.Horizontal;
                if (avail <= 0)
                    return;
                float s = flow.DeviceDpi / 96f;
                // Đo lại theo font hiện tại (theme có thể đổi chữ đậm) và giữ chỗ icon cho FlatButton.
                int contentSum = 0;
                int shownIcon = 0, shownPlain = 0;
                for (int i = 0; i < n; i++)
                {
                    contentW[i] = ContentWidth(buttons[i], s, out isIcon[i]);
                    if (buttons[i].Visible || !flow.Visible) // khung chưa hiện thì Visible con luôn false: tính hết như cũ
                    {
                        contentSum += contentW[i];
                        if (isIcon[i])
                            shownIcon++;
                        else
                            shownPlain++;
                    }
                }
                int shown = shownIcon + shownPlain;
                int iconPad = maxPad, plainPad = maxPad, g = maxGap;
                int minPlainPad = Math.Min(maxPad, (int)(6 * s));
                int minIconPad = Math.Min(maxPad, (int)Math.Round(20 * s));
                int minGap = Math.Min(maxGap, Math.Max(1, (int)(2 * s)));
                while (contentSum + shownIcon * iconPad + shownPlain * plainPad + shown * g > avail)
                {
                    if (iconPad > minIconPad && plainPad == iconPad)
                    {
                        iconPad--;
                        plainPad--;
                    }
                    else if (shownIcon == 0 && plainPad > minPlainPad)
                    {
                        plainPad--;
                    }
                    else if (g > minGap)
                    {
                        g--;
                    }
                    else if (plainPad > minPlainPad)
                    {
                        plainPad--;
                    }
                    else
                    {
                        break;
                    }
                }
                flow.SuspendLayout();
                for (int i = 0; i < n; i++)
                {
                    buttons[i].Width = contentW[i] + (isIcon[i] ? iconPad : plainPad);
                    Padding m = buttons[i].Margin;
                    buttons[i].Margin = new Padding(m.Left, m.Top, g, m.Bottom);
                }
                flow.ResumeLayout();
            };

            flow.Resize += delegate { fit(); };

            // Nếu khung đã có kích thước và hàng nút đang tràn ngay lúc gắn (mở hộp không phát sinh Resize) thì co ngay;
            // khi không tràn thì giữ nguyên bề rộng ban đầu của mọi nút.
            int initAvail = flow.ClientSize.Width - flow.Padding.Horizontal;
            if (initAvail > 0)
            {
                int used = 0;
                int lastRightMargin = 0;
                for (int i = 0; i < n; i++)
                {
                    if (buttons[i].Visible || !flow.Visible)
                    {
                        used += buttons[i].Margin.Left + buttons[i].Width + buttons[i].Margin.Right;
                        lastRightMargin = buttons[i].Margin.Right;
                    }
                }
                if (used - lastRightMargin > initAvail)
                    fit();
            }
        }

        /// <summary>
        /// Nhãn tóm tắt cạnh thanh nút (Dock phải, bề rộng cố định): co theo chữ, tối đa bằng bề rộng hiện tại, để phần
        /// dư nhường cho hàng nút. Gọi sau khi đặt Width (làm trần).
        /// </summary>
        public static void FitLabel(Label label)
        {
            int max = label.Width;
            label.AutoEllipsis = true; // chữ dài hơn trần thì cắt "…" thay vì mất đuôi
            EventHandler fit = delegate
            {
                int w = TextRenderer.MeasureText(label.Text ?? "", label.Font).Width + label.Padding.Horizontal + 4;
                label.Width = Math.Min(max, w);
            };
            label.TextChanged += fit;
            label.FontChanged += fit;
        }
    }
}
