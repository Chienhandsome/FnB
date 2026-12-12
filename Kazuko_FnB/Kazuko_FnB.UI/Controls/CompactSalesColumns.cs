using System.Windows.Forms;

namespace Kazuko_FnB.UI.Controls
{
    /// <summary>
    /// Bề rộng cột lưới món ở "Sử dụng dịch vụ" và "Quản lý bán hàng" khi màn hẹp (vd. 1366×768 ở 125%):
    /// các cột số thu lại, cột "Tên hàng" có bề rộng tối thiểu để không bị ép mất.
    /// </summary>
    internal static class CompactSalesColumns
    {
        /// <summary>Màn hẹp hơn mức này (px ở 96 DPI) thì dùng bố cục gọn.</summary>
        internal const int Threshold96 = 1420;

        private const int NameMin96 = 96;
        private static readonly string[] Names = { "colUnit", "colQty", "colPrice", "colDisc", "colAmount", "colNote" };
        private static readonly int[] Compact96 = { 44, 40, 68, 42, 78, 64 };

        internal static bool IsCompact(int width, float s)
        {
            return width > 0 && width < Threshold96 * s;
        }

        /// <param name="wide96">Bề rộng thường của ĐVT, SL, Đ giá, CK%, T tiền, Ghi chú (px ở 96 DPI).</param>
        internal static void Apply(DataGridView grid, bool compact, float s, int[] wide96)
        {
            DataGridViewColumn name = grid.Columns["colItemName"];
            if (name != null)
                name.MinimumWidth = (int)(NameMin96 * s);
            for (int i = 0; i < Names.Length; i++)
            {
                DataGridViewColumn col = grid.Columns[Names[i]];
                if (col != null)
                    col.Width = (int)((compact ? Compact96[i] : wide96[i]) * s);
            }
            // Khung hẹp giữ tiêu đề viết tắt như gốc; đủ rộng thì ghi đầy đủ.
            SetHeader(grid, "colPrice", compact ? "Đ giá" : "Đơn giá");
            SetHeader(grid, "colAmount", compact ? "T tiền" : "Thành tiền");
        }

        private static void SetHeader(DataGridView grid, string name, string text)
        {
            DataGridViewColumn col = grid.Columns[name];
            if (col != null)
                col.HeaderText = text;
        }
    }
}
