using System;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.UI.Controls;

namespace Kazuko_FnB.UI
{
    internal sealed partial class BookingListView
    {
        /// <summary>
        /// Cho 9 nút thanh công cụ vừa một hàng: khung hẹp thì nén dần lề chữ trong nút rồi khoảng cách giữa nút
        /// (như <c>CatalogView.PlaceSearchAndButtons</c>), thay vì để nút cuối tràn ra mép phải bị cắt ("P...").
        /// </summary>
        private void FitBarButtons()
        {
            int avail = _barFlow.ClientSize.Width - _barFlow.Padding.Horizontal;
            if (avail <= 0 || _barFlow.Controls.Count == 0)
                return;
            float s = DeviceDpi / 96f;
            int textPad = (int)(22 * s), minTextPad = (int)(10 * s);
            int gap = (int)(5 * s), minGap = Math.Max(1, (int)(2 * s));

            var buttons = new FlatButton[_barFlow.Controls.Count];
            var textW = new int[buttons.Length];
            int textSum = 0;
            for (int i = 0; i < buttons.Length; i++)
            {
                buttons[i] = (FlatButton)_barFlow.Controls[i];
                textW[i] = TextRenderer.MeasureText(buttons[i].Text, buttons[i].Font).Width;
                textSum += textW[i];
            }

            while (textSum + buttons.Length * (textPad + gap) > avail)
            {
                if (textPad > minTextPad)
                    textPad--;
                else if (gap > minGap)
                    gap--;
                else
                    break;
            }

            _barFlow.SuspendLayout();
            for (int i = 0; i < buttons.Length; i++)
            {
                buttons[i].Width = textW[i] + textPad;
                buttons[i].Margin = new Padding(0, 0, gap, 0);
            }
            _barFlow.ResumeLayout();
        }
    }
}
