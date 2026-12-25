using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.UI.Dialogs;

namespace Kazuko_FnB.UI.Touch
{
    /// <summary>Mục menu cảm ứng có màn riêng thay cho hộp desktop.</summary>
    internal static class TouchSystemScreens
    {
        public static Form Create(string menuId, UserSession session)
        {
            switch (menuId)
            {
                case "sys.password": return new TouchChangePasswordForm(session);
                case "help.license": return new RegisterForm(true, false);
                case "help.about": return new TouchAboutForm(session);
                case "sys.db.new": return new TouchNewDatabaseForm();
                case "admin.wipe": return new TouchDataWipeForm(session);
                case "sys.db.backup": return new TouchBackupForm(session);
                case "sys.db.restore": return new TouchRestoreForm(session);
                case "admin.users": return new TouchUserManagerForm(session);
                case "admin.config":
                    var config = new ConfigDialog(session);
                    config.UseTouchLayout();
                    return config;
                default: return null;
            }
        }

        public static bool TryShow(IWin32Window owner, MenuNode node, UserSession session)
        {
            if (ScreenFactory.StopServerOnly(owner, node, session))
                return true;
            using (Form form = Create(node.Id, session))
            {
                if (form == null)
                    return false;
                form.ShowDialog(owner);
                return true;
            }
        }
    }
}
