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
        /// <summary>Đặt các nút từ mép trái và ô lọc ở mép phải; trả về tọa độ x ngay sau nút cuối (kèm khoảng cách).</summary>
        private int PlaceSearchAndButtons(IList<FlatButton> buttons, int pad, int h, float s)
        {
            int right = _bar.ClientSize.Width - pad;
            int searchW = (int)(260 * s), minSearchW = (int)(160 * s);
            int textPad = (int)(28 * s), minTextPad = (int)(12 * s);
            int gap = pad, minGap = (int)(4 * s);
            int step = System.Math.Max(1, (int)(4 * s));

            // Ô "Lọc" bên phải thanh (style-v8 giao-dien.md §5): nhãn "Lọc" + ô tìm, nút xếp từ mép trái.
            int labelGap = (int)(6 * s);
            int labelW = TextRenderer.MeasureText("Lọc", _filterLabel.Font).Width + labelGap;
            // Nén hết cỡ vẫn tràn (mặt hàng có 9 nút): bỏ cụm phím tắt "(Insert)", "(F4)"… khỏi chữ nút thay vì cắt chữ.
            for (int i = 0; i < buttons.Count; i++)
                buttons[i].Text = FullText(buttons[i]);
            int reserve = minSearchW + labelW + minGap;
            bool compact = EndOfButtons(MeasureButtons(buttons, s), pad, reserve, minTextPad, minGap) > right;
            if (compact)
                for (int i = 0; i < buttons.Count; i++)
                    buttons[i].Text = StripShortcut(buttons[i].Text);
            // Vẫn tràn: nút Excel / In chỉ còn icon, chữ đưa vào chú thích khi rê chuột.
            bool iconOnly = compact && EndOfButtons(MeasureButtons(buttons, s), pad, reserve, minTextPad, minGap) > right;
            for (int i = 0; i < buttons.Count; i++)
            {
                bool shrink = iconOnly && buttons[i].Icon != null && IsSecondaryRole(buttons[i].Tag as string);
                string tip = shrink ? StripShortcut(FullText(buttons[i])) : null;
                if (shrink)
                    buttons[i].Text = "";
                _barTips.SetToolTip(buttons[i], tip);
            }
            int[] textW = MeasureButtons(buttons, s);

            while (EndOfButtons(textW, pad, searchW + labelW + gap, textPad, gap) > right)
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

            _search.SetBounds(right - searchW, pad + (h - _search.Height) / 2, searchW, _search.Height);
            _filterLabel.SetBounds(_search.Left - labelW, pad, labelW - labelGap, h);
            _filterLabel.Visible = true;
            int x = pad;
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

        private readonly Dictionary<FlatButton, string> _fullButtonText = new Dictionary<FlatButton, string>();

        /// <summary>Chữ đầy đủ của nút (có phím tắt). Chế độ đổi chữ nút (ví dụ "Thêm mới (Insert) ▾") thì ghi nhận chữ mới.</summary>
        private string FullText(FlatButton b)
        {
            string full;
            string cur = b.Text ?? "";
            if (!_fullButtonText.TryGetValue(b, out full) || (cur.Length > 0 && cur != full && cur != StripShortcut(full)))
            {
                full = b.Text ?? "";
                _fullButtonText[b] = full;
            }
            return full;
        }

        private readonly ToolTip _barTips = new ToolTip();

        private static bool IsSecondaryRole(string tag)
        {
            return tag == "excel" || tag == "print";
        }

        /// <summary>Bỏ cụm "(…)" trong chữ nút: "Thêm mới (Insert) ▾" → "Thêm mới ▾".</summary>
        internal static string StripShortcut(string text)
        {
            if (string.IsNullOrEmpty(text))
                return text ?? "";
            int open = text.IndexOf('(');
            int close = open < 0 ? -1 : text.IndexOf(')', open);
            if (close < 0)
                return text;
            string rest = text.Substring(close + 1).Trim();
            string head = text.Substring(0, open).TrimEnd();
            return rest.Length == 0 ? head : head + " " + rest;
        }

        /// <summary>Bề rộng chữ từng nút; nút có icon cộng icon + khoảng 6px + phần lề trong FlatButton vượt lề tối thiểu (14px).</summary>
        private int[] MeasureButtons(IList<FlatButton> buttons, float s)
        {
            var w = new int[buttons.Count];
            using (Graphics g = CreateGraphics())
                for (int i = 0; i < buttons.Count; i++)
                    w[i] = (string.IsNullOrEmpty(buttons[i].Text) ? 0 : TextRenderer.MeasureText(g, buttons[i].Text, buttons[i].Font).Width)
                        + (buttons[i].Icon != null ? (int)System.Math.Round((buttons[i].IconSize + 20) * s) : 0);
            return w;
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
