using System;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.UI.Controls;

namespace Kazuko_FnB.UI
{
    /// <summary>
    /// Chuẩn hóa màu vai trò (Tag), icon và bề rộng nút thanh công cụ cho <see cref="LoyaltyView"/>
    /// (spec docs/specs/nut-chuan-man-con-lai.md §1.1, §2 Nhóm 1).
    /// </summary>
    internal sealed partial class LoyaltyView
    {
        private void ApplyButtonRolesAndSizes(float s)
        {
            SetRole(_btnExcel, "export", "excel");
            _btnRefresh.Icon = IconCatalog.Named("refresh");

            SetRole(_btnExportBills, "export", "excel");

            SetRole(_btnVoucherAdd, "plus", "add");
            SetRole(_btnVoucherEdit, "view_details", "edit");
            SetRole(_btnVoucherDelete, "delete_row", "danger");
            SetRole(_btnExportVouchers, "export", "excel");

            FitRoleButton(_btnExcel, s, 26);
            FitRoleButton(_btnRefresh, s, 26);
            FitRoleButton(_btnExportBills, s, 26);
            FitRoleButton(_btnVoucherAdd, s, 26);
            FitRoleButton(_btnVoucherEdit, s, 26);
            FitRoleButton(_btnVoucherDelete, s, 26);
            FitRoleButton(_btnExportVouchers, s, 26);

            // Nhãn tổng bên phải chỉ chiếm phần còn trống, không lấn dải nút khi nút có icon ở 125% DPI.
            _bar.Resize += delegate { FitSummaryWidth(s); };
            FitSummaryWidth(s);
        }

        private void FitSummaryWidth(float s)
        {
            int used = (int)(20 * s);
            foreach (FlatButton b in new[] { _btnFilter, _btnAddPoint, _btnExcel, _btnRefresh })
                if (b.Visible || !IsHandleCreated)
                    used += b.Width + b.Margin.Horizontal;
            int free = _bar.ClientSize.Width - used;
            int max = (int)(340 * s);
            _summary.Width = Math.Max(0, Math.Min(max, free));
        }

        private static void SetRole(FlatButton button, string iconName, string roleTag)
        {
            button.Icon = IconCatalog.Named(iconName);
            button.Tag = roleTag;
        }

        private static void FitRoleButton(FlatButton button, float s, int padAt96)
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
            button.Width = textW + iconW + (int)Math.Ceiling(padAt96 * s);
        }
    }
}
