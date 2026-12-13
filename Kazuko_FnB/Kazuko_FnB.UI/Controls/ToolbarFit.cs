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
        public static void Attach(FlowLayoutPanel flow)
        {
            int n = flow.Controls.Count;
            if (n == 0)
                return;
            var buttons = new Control[n];
            var textW = new int[n];
            int textPad = int.MaxValue, gap = 0, textSum = 0;
            for (int i = 0; i < n; i++)
            {
                buttons[i] = flow.Controls[i];
                textW[i] = TextRenderer.MeasureText(buttons[i].Text, buttons[i].Font).Width;
                textSum += textW[i];
                textPad = Math.Min(textPad, Math.Max(0, buttons[i].Width - textW[i]));
                gap = Math.Max(gap, buttons[i].Margin.Right);
            }
            int maxPad = textPad, maxGap = gap;

            flow.Resize += delegate
            {
                int avail = flow.ClientSize.Width - flow.Padding.Horizontal;
                if (avail <= 0)
                    return;
                float s = flow.DeviceDpi / 96f;
                // Đo lại theo font hiện tại (theme có thể đổi chữ đậm) và chỉ tính nút đang hiện.
                textSum = 0;
                int shown = 0;
                for (int i = 0; i < n; i++)
                {
                    textW[i] = TextRenderer.MeasureText(buttons[i].Text, buttons[i].Font).Width;
                    if (buttons[i].Visible || !flow.Visible) // khung chưa hiện thì Visible con luôn false: tính hết như cũ
                    {
                        textSum += textW[i];
                        shown++;
                    }
                }
                int pad = maxPad, g = maxGap;
                int minPad = Math.Min(maxPad, (int)(6 * s)), minGap = Math.Min(maxGap, Math.Max(1, (int)(2 * s)));
                while (textSum + shown * (pad + g) > avail)
                {
                    if (pad > minPad)
                        pad--;
                    else if (g > minGap)
                        g--;
                    else
                        break;
                }
                flow.SuspendLayout();
                for (int i = 0; i < n; i++)
                {
                    buttons[i].Width = textW[i] + pad;
                    Padding m = buttons[i].Margin;
                    buttons[i].Margin = new Padding(m.Left, m.Top, g, m.Bottom);
                }
                flow.ResumeLayout();
            };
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
