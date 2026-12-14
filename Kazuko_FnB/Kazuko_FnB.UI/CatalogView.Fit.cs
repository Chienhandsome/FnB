using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.UI.Controls;

namespace Kazuko_FnB.UI
{
    /// <summary>
    /// Cho thanh công cụ và cột lưới danh mục vừa chỗ. Thanh công cụ: xếp hàng nút bên trái và ô tìm bên phải
    /// (không hiện nhãn "Lọc" và số dòng để dành tối đa chỗ cho chữ nút). Cửa sổ hẹp thì nén dần:
    /// bỏ phím tắt → co ô tìm / lề chữ / khoảng cách → nút phụ chỉ còn icon vuông gọn; cực hẹp thì đưa ô tìm xuống hàng 2.
    /// </summary>
    internal sealed partial class CatalogView
    {
        /// <summary>Đặt các nút từ mép trái và ô tìm ở mép phải; trả về tọa độ x ngay sau nút cuối (kèm khoảng cách).</summary>
        private int PlaceSearchAndButtons(IList<FlatButton> buttons, int pad, int h, float s)
        {
            int singleBarH = (int)(44 * s);
            int rowH = singleBarH - 2 * pad;
            int right = _bar.ClientSize.Width - pad;
            int searchW = (int)(220 * s), minSearchW = (int)(135 * s);
            int textPad = (int)(20 * s), minTextPad = (int)(16 * s);
            int gap = (int)(5 * s), minGap = (int)(3 * s);
            int step = System.Math.Max(1, (int)(4 * s));

            // Ẩn nhãn "Lọc" và nhãn đếm ("6 dòng") để nhường chỗ cho toàn bộ chữ nút trên thanh công cụ.
            _filterLabel.Visible = false;
            _count.Visible = false;

            // Khôi phục chữ đầy đủ trước khi đo (màn rộng sẽ giữ đủ phím tắt "(Insert)", "(F4)"…).
            for (int i = 0; i < buttons.Count; i++)
                buttons[i].Text = FullText(buttons[i]);

            int reserve = minSearchW + minGap;
            bool compact = EndOfButtons(buttons, MeasureButtons(buttons, rowH, s), pad, reserve, minTextPad, minGap) > right;
            if (compact)
                for (int i = 0; i < buttons.Count; i++)
                    buttons[i].Text = StripShortcut(buttons[i].Text);

            // Vẫn tràn: nút phụ (Excel / In) chỉ còn icon vuông gọn, chữ đưa vào chú thích khi rê chuột.
            bool iconOnly = compact && EndOfButtons(buttons, MeasureButtons(buttons, rowH, s), pad, reserve, minTextPad, minGap) > right;
            ApplyIconOnlyMode(buttons, iconOnly, false);

            // Nếu vẫn tràn (màn rất hẹp như 1300px ở 125% DPI với 10 nút Mặt hàng): thu gọn luôn nút "Làm mới" về icon.
            bool shrinkRefresh = iconOnly && EndOfButtons(buttons, MeasureButtons(buttons, rowH, s), pad, reserve, minTextPad, minGap) > right;
            if (shrinkRefresh)
                ApplyIconOnlyMode(buttons, true, true);

            int[] widths = MeasureButtons(buttons, rowH, s);
            while (EndOfButtons(buttons, widths, pad, searchW + gap, textPad, gap) > right)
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

            // Cực hẹp mà vẫn không đủ chỗ 1 hàng: đưa ô tìm xuống hàng 2 để không bao giờ đè lên nút.
            bool wrapSearch = EndOfButtons(buttons, widths, pad, searchW + gap, textPad, gap) > right;
            int wantBarH = wrapSearch ? (rowH * 2 + pad * 3) : singleBarH;
            if (_bar.Height != wantBarH)
                _bar.Height = wantBarH;

            int x = pad;
            for (int i = 0; i < buttons.Count; i++)
            {
                int bw = IsIconOnlyButton(buttons[i]) ? widths[i] : widths[i] + textPad;
                buttons[i].SetBounds(x, pad, bw, rowH);
                x = buttons[i].Right + gap;
            }

            int searchY = wrapSearch ? (pad * 2 + rowH) : pad;
            int actualSearchW = wrapSearch ? System.Math.Min((int)(240 * s), System.Math.Max(minSearchW, right - pad)) : searchW;
            _search.SetBounds(right - actualSearchW, searchY + (rowH - _search.Height) / 2, actualSearchW, _search.Height);
            return x;
        }

        private void ApplyIconOnlyMode(IList<FlatButton> buttons, bool secondaryIconOnly, bool includeRefresh)
        {
            for (int i = 0; i < buttons.Count; i++)
            {
                bool isTarget = IsSecondaryRole(buttons[i].Tag as string) || (includeRefresh && ReferenceEquals(buttons[i], _refresh));
                bool shrink = secondaryIconOnly && buttons[i].Icon != null && isTarget;
                string tip = shrink ? StripShortcut(FullText(buttons[i])) : null;
                if (shrink)
                    buttons[i].Text = "";
                _barTips.SetToolTip(buttons[i], tip);
            }
        }

        private static bool IsIconOnlyButton(FlatButton b)
        {
            return b.Icon != null && string.IsNullOrEmpty(b.Text);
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

        /// <summary>Bề rộng từng nút: nút chỉ có icon gọn thành hình vuông theo chiều cao hàng; nút có chữ cộng vừa đủ icon + khoảng cách.</summary>
        private int[] MeasureButtons(IList<FlatButton> buttons, int rowH, float s)
        {
            var w = new int[buttons.Count];
            int iconSquare = System.Math.Max(rowH, (int)System.Math.Round(34 * s));
            using (Graphics g = CreateGraphics())
                for (int i = 0; i < buttons.Count; i++)
                {
                    if (IsIconOnlyButton(buttons[i]))
                        w[i] = iconSquare;
                    else
                        w[i] = (string.IsNullOrEmpty(buttons[i].Text) ? 0 : TextRenderer.MeasureText(g, buttons[i].Text, buttons[i].Font).Width)
                            + (buttons[i].Icon != null ? (int)System.Math.Round((buttons[i].IconSize + 10) * s) : 0);
                }
            return w;
        }

        private static int EndOfButtons(IList<FlatButton> buttons, int[] widths, int pad, int searchW, int textPad, int gap)
        {
            int x = pad + searchW;
            for (int i = 0; i < buttons.Count; i++)
                x += gap + (IsIconOnlyButton(buttons[i]) ? widths[i] : widths[i] + textPad);
            return x;
        }
    }
}
