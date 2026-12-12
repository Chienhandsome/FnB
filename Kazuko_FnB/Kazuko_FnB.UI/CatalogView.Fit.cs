using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.UI.Controls;

namespace Kazuko_FnB.UI
{
    /// <summary>
    /// Cho thanh công cụ và cột lưới danh mục vừa chỗ. Thanh công cụ: xếp ô tìm + hàng nút cho vừa bề ngang. Cửa sổ hẹp (màn 1366 px, 125%...)
    /// thì nén dần: ô tìm → lề chữ trong nút → khoảng cách giữa nút, thay vì để nút cuối tràn ra mép phải bị cắt.
    /// </summary>
    internal sealed partial class CatalogView
    {
        /// <summary>Đặt ô tìm và các nút; trả về tọa độ x ngay sau nút cuối (kèm khoảng cách).</summary>
        private int PlaceSearchAndButtons(IList<FlatButton> buttons, int pad, int h, float s)
        {
            int right = _bar.ClientSize.Width - pad;
            int searchW = (int)(260 * s), minSearchW = (int)(160 * s);
            int textPad = (int)(28 * s), minTextPad = (int)(12 * s);
            int gap = pad, minGap = (int)(4 * s);
            int step = System.Math.Max(1, (int)(4 * s));

            var textW = new int[buttons.Count];
            using (Graphics g = CreateGraphics())
                for (int i = 0; i < buttons.Count; i++)
                    textW[i] = TextRenderer.MeasureText(g, buttons[i].Text, buttons[i].Font).Width;

            while (EndOfButtons(textW, pad, searchW, textPad, gap) > right)
            {
                if (searchW > minSearchW)
                    searchW = System.Math.Max(minSearchW, searchW - step);
                else if (textPad > minTextPad)
                    textPad = System.Math.Max(minTextPad, textPad - step);
                else if (gap > minGap)
                    gap = System.Math.Max(minGap, gap - 1);
                else
                    break;
            }

            _search.SetBounds(pad, pad + (h - _search.Height) / 2, searchW, _search.Height);
            int x = _search.Right + gap;
            for (int i = 0; i < buttons.Count; i++)
            {
                buttons[i].SetBounds(x, pad, textW[i] + textPad, h);
                x = buttons[i].Right + gap;
            }
            return x;
        }

        /// <summary>
        /// Nới cột chữ cho vừa nội dung dài nhất (chỉ nới, tối đa 320 px ở 96 DPI). Độ rộng gốc lấy theo app cũ,
        /// font bản mới to hơn nên "Mặt hàng kiêm vật tư" bị cắt thành "Mặt hàng kiêm vậ...".
        /// </summary>
        private void WidenColumnToContent(string columnName)
        {
            DataGridViewColumn col = _grid.Columns[columnName];
            if (col == null || !col.Visible || col.AutoSizeMode == DataGridViewAutoSizeColumnMode.Fill)
                return;
            int need = System.Math.Min(col.GetPreferredWidth(DataGridViewAutoSizeColumnMode.AllCells, true), (int)(320 * DeviceDpi / 96f));
            if (need > col.Width)
                col.Width = need;
        }

        private static int EndOfButtons(int[] textW, int pad, int searchW, int textPad, int gap)
        {
            int x = pad + searchW;
            foreach (int w in textW)
                x += gap + w + textPad;
            return x;
        }
    }
}
