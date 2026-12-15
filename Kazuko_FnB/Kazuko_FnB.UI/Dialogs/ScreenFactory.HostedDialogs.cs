using System;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Theme;

namespace Kazuko_FnB.UI.Dialogs
{
    /// <summary>
    /// Bốn mục app gốc mở dạng hộp thoại (SMENU.OPERATION = 3), FnB trước đây mở tab: Tồn quỹ, Tồn kho ban đầu,
    /// Công nợ khách hàng ban đầu, Công nợ nhà cung cấp ban đầu (Chiến duyệt 14/12, yeu-cau-14-12-toi.md #6).
    /// Giữ nguyên màn có sẵn, chỉ đặt vào <see cref="CatalogHostDialog"/>. CreateView vẫn dựng được các màn này.
    /// </summary>
    internal static partial class ScreenFactory
    {
        private static bool TryOpenViewAsDialog(IWin32Window owner, MenuNode node, UserSession session)
        {
            if (session == null || string.IsNullOrEmpty(session.DatabasePath))
                return false;
            Func<Control> create = null;
            if (string.Equals(node.Id, FundBalanceView.MenuId, StringComparison.Ordinal))
                create = delegate { return new FundBalanceView(session); };
            else if (IsOpeningStockMenu(node))
                create = delegate { return new OpeningStockView(session); };
            else if (IsOpeningCustomerDebtMenu(node))
                create = delegate { return new OpeningDebtView(session, DebtPartyKind.Customer); };
            else if (IsOpeningSupplierDebtMenu(node))
                create = delegate { return new OpeningDebtView(session, DebtPartyKind.Supplier); };
            if (create == null)
                return false;
            CatalogHostDialog.ShowForControl(owner, create, node.Title, ApplyHostedViewTheme);
            return true;
        }

        private static void ApplyHostedViewTheme(Control view, ThemeTokens theme)
        {
            var fund = view as FundBalanceView;
            if (fund != null) { fund.ApplyTheme(theme); return; }
            var stock = view as OpeningStockView;
            if (stock != null) { stock.ApplyTheme(theme); return; }
            var debt = view as OpeningDebtView;
            if (debt != null) debt.ApplyTheme(theme);
        }
    }
}
