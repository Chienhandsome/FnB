using System;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.UI.Controls;

namespace Kazuko_FnB.UI.Dialogs
{
    /// <summary>
    /// Chuẩn hóa màu vai trò (Tag), icon và bề rộng thanh nút tab Mặt hàng mặc định cho <see cref="AreaEditDialog"/>
    /// (spec docs/specs/nut-chuan-man-con-lai.md §1.1, §2 Nhóm 2):
    /// Thêm dòng (F4), Xóa dòng (F8); giữ nguyên thanh điều hướng trên cùng và chân hộp.
    /// </summary>
    internal sealed partial class AreaEditDialog
    {
        internal FlatButton DeleteButtonForTest { get { return _btnDelete; } }

        private void ApplyDetailButtonRoles(float s)
        {
            SetDetailRole(_btnAddLine, "plus", "add");
            SetDetailRole(_btnDelLine, "delete_row", "danger");

            Font measureFont = Font;
            _btnAddLine.Width = MeasureDetailRoleButtonWidth(_btnAddLine, measureFont, _btnAddLine.Width, s, 26);
            _btnDelLine.Width = MeasureDetailRoleButtonWidth(_btnDelLine, measureFont, _btnDelLine.Width, s, 26);
            _btnDelLine.Left = _btnAddLine.Right + (int)(6 * s);
        }

        private static void SetDetailRole(FlatButton button, string iconName, string roleTag)
        {
            button.Icon = IconCatalog.Named(iconName);
            button.Tag = roleTag;
        }

        private static int MeasureDetailRoleButtonWidth(FlatButton button, Font font, int minWidth, float s, int padAt96)
        {
            Font f = font ?? button.Font;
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
