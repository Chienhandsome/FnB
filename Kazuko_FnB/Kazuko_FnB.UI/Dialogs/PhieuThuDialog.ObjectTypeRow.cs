using System;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.UI.Dialogs
{
    /// <summary>
    /// T1 (soát UI nhóm 2): layout gốc đặt nhãn "Loại đối tượng" phía trên ô và ô nằm cạnh "Tên đối tượng", thò ra ngoài
    /// mép phải các ô khác. Trước khi dựng form, chuyển ô này thành một hàng riêng ngay trên "Tên đối tượng":
    /// nhãn bên trái như mọi hàng, ô thẳng cột với các ô khác (giữ nguyên độ rộng gốc). Chỉ đổi vị trí, không đổi nghiệp vụ.
    /// </summary>
    internal sealed partial class PhieuThuDialog
    {
        private static void MoveObjectTypeToOwnRow(ScreenLayout layout)
        {
            if (layout == null)
                return;
            LayoutControl combo = layout.Find("cboLOAIDOITUONG");
            LayoutControl name = layout.Find("txtTENDOITUONG");
            if (combo == null || name == null)
                return;
            int oldRight = EditorsRight(layout);
            LayoutControl comboLabel = FindLabelControl(layout, combo.Name);
            LayoutControl nameLabel = FindLabelControl(layout, name.Name);

            // Tâm hàng mới nằm giữa hàng liền trên và hàng "Tên đối tượng" (DynamicForm gom hàng theo tâm, lệch ≤ 8 px).
            int prevCenter = int.MinValue;
            foreach (LayoutControl c in layout.Controls)
            {
                if (c == combo || c == name || !IsInput(c.Kind))
                    continue;
                if (c.CenterY < name.CenterY - 8 && c.CenterY > prevCenter)
                    prevCenter = c.CenterY;
            }
            int center = prevCenter == int.MinValue ? name.CenterY - name.Height - 10 : (prevCenter + name.CenterY) / 2;
            if (name.CenterY - center <= 8)
            {
                // Hai hàng quá sát: đẩy "Tên đối tượng" và mọi thứ bên dưới xuống một khoảng để hàng mới không bị gộp.
                int shift = name.Height + 10;
                int fromY = name.Y;
                foreach (LayoutControl c in layout.Controls)
                    if (c != combo && c != comboLabel && c.Y >= fromY - 2)
                        c.Y += shift;
                center = (prevCenter == int.MinValue ? name.CenterY - name.Height - 10 : (prevCenter + name.CenterY) / 2);
            }

            combo.X = name.X;
            combo.Width = Math.Min(Math.Max(combo.Width, 120), name.Width);
            combo.Y = center - combo.Height / 2;
            if (comboLabel != null)
            {
                comboLabel.X = nameLabel != null ? nameLabel.X : Math.Max(0, name.X - 120);
                comboLabel.Height = Math.Max(comboLabel.Height, combo.Height);
                comboLabel.Y = combo.Y; // nhãn cùng hàng, không còn nằm trên ô
            }

            // Bề rộng form gốc tính cả chỗ ô cũ thò ra; thu lại theo mép phải mới (giữ lề phải gốc) để các ô giãn kín hộp.
            int newRight = EditorsRight(layout);
            if (layout.Width > oldRight && newRight < oldRight)
                layout.Width -= oldRight - newRight;
        }

        private static int EditorsRight(ScreenLayout layout)
        {
            int right = 0;
            foreach (LayoutControl c in layout.Controls)
                if (IsInput(c.Kind)) // khung chứa (Container) phủ cả form nên không tính
                    right = Math.Max(right, c.X + c.Width);
            return right;
        }

        private static bool IsInput(LayoutKind k)
        {
            return k == LayoutKind.Text || k == LayoutKind.Number || k == LayoutKind.Date
                || k == LayoutKind.Combo || k == LayoutKind.Lookup || k == LayoutKind.Check;
        }

        private static LayoutControl FindLabelControl(ScreenLayout layout, string editorName)
        {
            foreach (FieldMap m in layout.Maps)
                if (string.Equals(m.EditControl, editorName, StringComparison.OrdinalIgnoreCase) && !string.IsNullOrEmpty(m.LabelControl))
                    return layout.Find(m.LabelControl);
            return null;
        }
    }
}
