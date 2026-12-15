using System;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.UI.Controls;

namespace Kazuko_FnB.UI
{
    /// <summary>
    /// Chuẩn hóa màu vai trò (Tag), icon và bề rộng nút cho <see cref="PayrollView"/>
    /// (spec docs/specs/nut-chuan-man-con-lai.md §1.1, §2 Nhóm 1):
    /// chỉ đổi Thêm, Xóa (kỳ lương), Tải lại; giữ nguyên Cập nhật, Chi lương và 4 nút chấm công 0..3.
    /// </summary>
    internal sealed partial class PayrollView
    {
        private void ApplyButtonRolesAndSizes(float s)
        {
            SetRole(_btnAdd, "plus", "add");
            SetRole(_btnDelete, "delete_row", "danger");
            _btnReload.Icon = IconCatalog.Named("refresh");

            FitRoleButton(_btnAdd, (int)(78 * s), s, 26);
            FitRoleButton(_btnDelete, (int)(78 * s), s, 26);
            FitRoleButton(_btnReload, 0, s, 26);
        }

        private static void SetRole(FlatButton button, string iconName, string roleTag)
        {
            button.Icon = IconCatalog.Named(iconName);
            button.Tag = roleTag;
        }

        private static void FitRoleButton(FlatButton button, int minWidth, float s, int padAt96)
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
            button.Width = Math.Max(minWidth, textW + iconW + (int)Math.Ceiling(padAt96 * s));
        }
    }
}
