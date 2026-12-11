using Kazuko_FnB.Domain;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Dialogs;

namespace Kazuko_FnB.UI.Touch
{
    /// <summary>Thông tin phần mềm bản cảm ứng: cùng nội dung AboutDialog.</summary>
    internal sealed class TouchAboutForm : TouchFormShell
    {
        public TouchAboutForm(UserSession session)
            : base("PHẦN MỀM QUẢN LÝ NHÀ HÀNG", false)
        {
            foreach (string[] row in AboutDialog.InfoRows())
            {
                if (row[0] == null)
                    AddMessage(row[1]);
                else
                    AddInfo(row[0], row[1]);
            }
            AddButton("ĐÓNG", TouchPalette.NumpadCancelBack, Close);
            AddButton("ĐĂNG KÝ", TouchPalette.NumpadOkBack, delegate
            {
                using (var form = new TouchLicenseForm(session))
                    form.ShowDialog(this);
            });
            FinishBuild();
        }
    }
}
