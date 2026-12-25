using System;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;

namespace Kazuko_FnB.UI.Dialogs
{
    /// <summary>Màn của quán nhiều máy, và việc chỉ máy chủ được làm (may-chu-may-con/nghiep-vu.md §7).</summary>
    internal static partial class ScreenFactory
    {
        /// <summary>Hộp Máy chủ và máy con; các mã <c>preview.</c> chỉ cho --render-screen.</summary>
        private static Form TryCreateServerScreen(string id, UserSession session)
        {
            switch (id)
            {
                case ServerModeDialog.MenuId: return new ServerModeDialog(session);
                case "preview.ghepmay": return new JoinServerDialog();
                case "preview.matketnoi": return new ServerLostNotice("QUAY-1", delegate { });
                case "preview.themmaycon": return new AddClientDialog(session);
                default: return null;
            }
        }

        /// <summary>Máy con bấm việc chỉ máy chủ được làm: báo ngay, không mở hộp. Lớp Services cũng tự chặn.</summary>
        internal static bool StopServerOnly(IWin32Window owner, MenuNode node, UserSession session)
        {
            string message = Services.ServerMode.SharedShop.ServerOnly(session);
            if (message == null || !(Array.IndexOf(ServerOnlyMenus, node.Id) >= 0 || IsCostRecalcMenu(node) || IsMaterialRegenMenu(node)))
                return false;
            Msg.Info(owner, message);
            return true;
        }

        private static readonly string[] ServerOnlyMenus = { "sys.db.new", "sys.db.backup", "sys.db.restore", "admin.wipe", ServerModeDialog.MenuId };
    }
}
