using System;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.UI.Controls;

namespace Kazuko_FnB.UI.Dialogs
{
    /// <summary>
    /// Chuẩn hóa màu vai trò (Tag), icon và bề rộng thanh nút lưới chi tiết cho <see cref="QuoteEditDialog"/>
    /// (spec docs/specs/nut-chuan-man-con-lai.md §1.1, §2 Nhóm 2):
    /// Thêm, Xóa dòng (F8), Nhập Excel, Xuất excel; giữ nguyên thanh điều hướng trên cùng và chân hộp.
    /// </summary>
    internal sealed partial class QuoteEditDialog
    {
        internal FlatButton DeleteLineButtonForTest { get { return _btnDeleteLine; } }
        internal FlatButton ImportExcelButtonForTest { get { return _btnImportExcel; } }
        internal FlatButton DeleteButtonForTest { get { return _btnDelete; } }

        private void ApplyDetailButtonRoles(TableLayoutPanel searchRow, FlowLayoutPanel lineFlow, float s)
        {
            SetDetailRole(_btnAddProduct, "plus", "add");
            SetDetailRole(_btnDeleteLine, "delete_row", "danger");
            SetDetailRole(_btnImportExcel, "import", "excel");
            SetDetailRole(_btnExportExcel, "export", "excel");

            int addW = MeasureDetailRoleButtonWidth(_btnAddProduct, _btnAddProduct.Width, s, 26);
            if (searchRow != null && searchRow.ColumnStyles.Count > 4)
            {
                // Đặt rộng cột trước rồi mới đặt Width nút trong SuspendLayout để TableLayoutPanel không kẹp lại theo cột cũ.
                searchRow.SuspendLayout();
                searchRow.ColumnStyles[4].Width = addW + _btnAddProduct.Margin.Horizontal;
                _btnAddProduct.Width = addW;
                searchRow.ResumeLayout(true);
            }
            else
            {
                _btnAddProduct.Width = addW;
            }

            _btnDeleteLine.Width = MeasureDetailRoleButtonWidth(_btnDeleteLine, _btnDeleteLine.Width, s, 26);
            _btnImportExcel.Width = MeasureDetailRoleButtonWidth(_btnImportExcel, _btnImportExcel.Width, s, 26);
            _btnExportExcel.Width = MeasureDetailRoleButtonWidth(_btnExportExcel, _btnExportExcel.Width, s, 26);

            // Gắn ToolbarFit sau khi ThemedDialog.Load → ApplyDialogTheme đã in đậm nút danger.
            if (lineFlow != null)
                Load += delegate { ToolbarFit.Attach(lineFlow); };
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
