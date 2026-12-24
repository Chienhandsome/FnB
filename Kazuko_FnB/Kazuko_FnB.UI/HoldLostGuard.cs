using System.Windows.Forms;

namespace Kazuko_FnB.UI
{
    /// <summary>Rời bill khi mất quyền giữ bàn: chỉ làm khi không có hộp thoại nào đang mở đè lên màn gọi món.</summary>
    internal static class HoldLostGuard
    {
        public static bool IsFrontmost(Form host)
        {
            Form top = null;
            foreach (Form f in Application.OpenForms)
                if (f.Modal)
                    top = f;
            return top == null || top == host;
        }
    }
}
