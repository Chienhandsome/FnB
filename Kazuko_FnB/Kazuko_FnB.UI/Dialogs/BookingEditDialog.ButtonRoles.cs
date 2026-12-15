using System;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.UI.Controls;

namespace Kazuko_FnB.UI.Dialogs
{
    /// <summary>
    /// Chuẩn hóa màu vai trò (Tag), icon và bề rộng thanh nút lưới chi tiết cho <see cref="BookingEditDialog"/>
    /// (spec docs/specs/nut-chuan-man-con-lai.md §1.1, §2 Nhóm 2):
    /// Thêm, Xóa dòng (F8), Nhập từ excel, Xuất excel; giữ nguyên Đặt tiền trước, Chọn (F8), thanh điều hướng và chân hộp.
    /// </summary>
    internal sealed partial class BookingEditDialog
    {
        internal TextBox SearchBoxForTest { get { return _txtSearch; } }
        internal FlatButton DeleteLineButtonForTest { get { return _btnDeleteLine; } }
        internal FlatButton PickRoomButtonForTest { get { return _btnPickRoom; } }
        internal FlatButton DeleteButtonForTest { get { return _btnDelete; } }

        private void ApplyDetailButtonRoles()
        {
            float s = Dpi;
            SetDetailRole(_btnAddProduct, "plus", "add");
            SetDetailRole(_btnDeleteLine, "delete_row", "danger");
            SetDetailRole(_btnImportExcel, "import", "excel");
            SetDetailRole(_btnExportExcel, "export", "excel");

            FitSearchRowAddButton(s);
            FitDetailLineRowButtons(s);
        }

        private void FitSearchRowAddButton(float s)
        {
            int newW = MeasureDetailRoleButtonWidth(_btnAddProduct, _btnAddProduct.Width, s, 26);
            int delta = Math.Max(0, newW - _btnAddProduct.Width);
            if (delta > 0 && _btnAddProduct.Parent != null)
            {
                int minSearchW = (int)(80 * s);
                int targetSearchW = Math.Max(minSearchW, _txtSearch.Width - delta);
                int shift = _txtSearch.Width - targetSearchW;
                _txtSearch.Width = targetSearchW;
                foreach (Control c in _btnAddProduct.Parent.Controls)
                {
                    if (c is Label && c.Left > _txtSearch.Left)
                        c.Left -= shift;
                }
                _numQty.Left -= shift;
                _btnAddProduct.Left -= shift;
            }
            _btnAddProduct.Width = newW;
        }

        private void FitDetailLineRowButtons(float s)
        {
            int gap = (int)(6 * s);
            _btnDeleteLine.Width = MeasureDetailRoleButtonWidth(_btnDeleteLine, _btnDeleteLine.Width, s, 26);
            _btnImportExcel.Width = MeasureDetailRoleButtonWidth(_btnImportExcel, _btnImportExcel.Width, s, 26);
            _btnExportExcel.Width = MeasureDetailRoleButtonWidth(_btnExportExcel, _btnExportExcel.Width, s, 26);

            _btnImportExcel.Left = _btnDeleteLine.Right + gap;
            _btnExportExcel.Left = _btnImportExcel.Right + gap;
        }

        private static void SetDetailRole(FlatButton button, string iconName, string roleTag)
        {
            button.Icon = IconCatalog.Named(iconName);
            button.Tag = roleTag;
        }

        private static int MeasureDetailRoleButtonWidth(FlatButton button, int minWidth, float s, int padAt96)
        {
            Font f = button.Font;
            bool needBold = string.Equals(button.Tag as string, "danger", StringComparison.Ordinal)
                && !f.Bold && f.FontFamily.IsStyleAvailable(f.Style | FontStyle.Bold);
            int textW;
            if (needBold)
            {
                using (var bf = new Font(f, f.Style | FontStyle.Bold))
                    textW = TextRenderer.MeasureText(button.Text ?? "", bf).Width;
            }
            else
            {
                textW = TextRenderer.MeasureText(button.Text ?? "", f).Width;
            }
            int iconW = button.Icon != null ? (int)Math.Round((button.IconSize + 6) * s) : 0;
            return Math.Max(minWidth, textW + iconW + (int)Math.Ceiling(padAt96 * s));
        }
    }
}
