using System;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services.MilkTea;

namespace Kazuko_FnB.UI.Dialogs
{
    /// <summary>
    /// Phần mở rộng <see cref="ScreenFactory"/> cho các màn riêng của bản Kivaro Trà Sữa.
    /// Khi không phải bản trà sữa, mọi hàm đều trả null để bản FnB giữ nguyên hành vi cũ.
    /// </summary>
    internal static partial class ScreenFactory
    {
        internal static bool? MilkTeaEnabledOverrideForTest { get; set; }

        internal static Control TryCreateMilkTeaView(MenuNode node, UserSession session)
        {
            bool enabled = MilkTeaEnabledOverrideForTest ?? MilkTeaService.IsMilkTeaEdition;
            if (node == null || session == null || !enabled)
                return null;
            if (string.Equals(node.Id, CounterOrderConstants.CounterMenuId, StringComparison.Ordinal))
                return ServiceOrderView.CreateInCounterMode(session);
            return null;
        }

        internal static MenuNode CreateCounterMenuNode()
        {
            return new MenuNode
            {
                Id = CounterOrderConstants.CounterMenuId,
                Title = CounterOrderConstants.CounterMenuTitle,
                RawName = CounterOrderConstants.CounterMenuTitle,
                Action = MenuAction.OpenTab
            };
        }
    }
}
