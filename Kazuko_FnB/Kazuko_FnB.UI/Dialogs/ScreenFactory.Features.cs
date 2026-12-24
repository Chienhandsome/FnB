using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;

namespace Kazuko_FnB.UI.Dialogs
{
    /// <summary>
    /// Chặn màn của phần chưa có trong gói ở cửa mở màn chung (docs/specs/ban-theo-goi/phan-a-cach-lam.md §2, chỗ 4).
    /// Menu đã ẩn sẵn các mục này; đây là lớp chặn cho đường mở khác (phím tắt, nút ghim, menu dựng trước khi đổi gói).
    /// </summary>
    internal static partial class ScreenFactory
    {
        internal static bool InPlan(MenuNode node)
        {
            return node == null || (FeatureMap.AllowsMenu(node.Id) && FeatureMap.AllowsReport(node.ReportId));
        }

        /// <summary>true khi gói không có phần này; đã báo cho người dùng.</summary>
        internal static bool RefusedByPlan(IWin32Window owner, MenuNode node)
        {
            if (InPlan(node))
                return false;
            Msg.Warning(owner, FeatureGate.RequireMessage);
            return true;
        }

        private static Control NotInPlanView(MenuNode node)
        {
            return new ReportNotImplementedView(node.Title, FeatureGate.RequireMessage);
        }
    }
}
