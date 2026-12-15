using System;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.UI.Controls;

namespace Kazuko_FnB.UI
{
    /// <summary>
    /// Chuẩn hóa màu vai trò (Tag), icon và bề rộng nút In / Xuất Excel cho <see cref="AutoReportView"/>
    /// (spec docs/specs/nut-chuan-man-con-lai.md §1.1, §2 Nhóm 1).
    /// </summary>
    internal sealed partial class AutoReportView
    {
        private void ApplyButtonRolesAndSizes()
        {
            _btnLoad.Icon = IconCatalog.Named("refresh");
            _btnPrint.Icon = IconCatalog.Named("print");
            _btnPrint.Tag = "print";
            _btnExcel.Icon = IconCatalog.Named("export");
            _btnExcel.Tag = "excel";

            FitRoleButton(_btnLoad, 128, _scale);
            FitRoleButton(_btnPrint, 68, _scale);
            FitRoleButton(_btnExcel, 100, _scale);
        }

        private static void FitRoleButton(FlatButton button, int minWidthAt96, float s)
        {
            int textW = TextRenderer.MeasureText(button.Text ?? "", button.Font).Width;
            int iconW = button.Icon != null ? (int)Math.Round((button.IconSize + 6) * s) : 0;
            int w = Math.Max((int)(minWidthAt96 * s), textW + iconW + (int)Math.Ceiling(26 * s));
            button.Size = new Size(w, button.Height);
        }
    }
}
