using System;
using System.Windows.Forms;
using Kazuko_FnB.UI.Controls;

namespace Kazuko_FnB.UI
{
    /// <summary>
    /// Chuẩn hóa màu vai trò (Tag), icon và bề rộng nút cho <see cref="OpeningDebtView"/>
    /// (spec docs/specs/nut-chuan-man-con-lai.md §1.1, §2 Nhóm 1):
    /// Xuất excel, Làm mới (F5); giữ nguyên Lưu (Ctrl+L).
    /// </summary>
    internal sealed partial class OpeningDebtView
    {
        private void ApplyButtonRolesAndSizes(float s)
        {
            _btnExcel.Icon = IconCatalog.Named("export");
            _btnExcel.Tag = "excel";
            _btnRefresh.Icon = IconCatalog.Named("refresh");

            FitRoleButton(_btnExcel, s, 26);
            FitRoleButton(_btnRefresh, s, 26);
        }

        private static void FitRoleButton(FlatButton button, float s, int padAt96)
        {
            int textW = TextRenderer.MeasureText(button.Text ?? "", button.Font).Width;
            int iconW = button.Icon != null ? (int)Math.Round((button.IconSize + 6) * s) : 0;
            button.Width = textW + iconW + (int)Math.Ceiling(padAt96 * s);
        }
    }
}
