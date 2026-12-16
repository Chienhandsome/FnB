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
    /// Danh mục kho hàng cũng mở theo kiểu này (docs/specs/danh-muc-kho-hang/giao-dien.md).
    /// </summary>
    internal static partial class ScreenFactory
    {
        private static bool TryOpenViewAsDialog(IWin32Window owner, MenuNode node, UserSession session)
        {
            if (session == null || string.IsNullOrEmpty(session.DatabasePath))
                return false;
            // Danh mục kho hàng: hộp gọn WarehouseCatalogView (docs/specs/danh-muc-kho-hang/giao-dien.md).
            if (IsWarehouseCatalogMenu(node, session))
            {
                using (CatalogHostDialog dlg = WarehouseCatalogView.CreateHostDialog(session, owner))
                    ShowModalDialog(owner, dlg);
                return true;
            }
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

        /// <summary>Mục "KHO HÀNG > Danh mục kho hàng" (nhận diện theo tên không dấu, không phân biệt hoa thường).</summary>
        internal static bool IsWarehouseCatalogMenu(MenuNode node)
        {
            return IsWarehouseCatalogMenu(node, null);
        }

        internal static bool IsWarehouseCatalogMenu(MenuNode node, UserSession session)
        {
            if (node == null)
                return false;
            string folded = Data.CatalogRepository.Fold((node.Title ?? "").Trim());
            if (string.Equals(folded, "danh muc kho hang", StringComparison.Ordinal))
                return true;
            if (session == null || string.IsNullOrEmpty(session.DatabasePath) || string.IsNullOrEmpty(node.StableDescId))
                return false;
            try
            {
                return string.Equals(
                    new Data.FormRepository(session.DatabasePath).TableNameOf(node.StableDescId),
                    WarehouseText.TableName,
                    StringComparison.OrdinalIgnoreCase);
            }
            catch (Exception)
            {
                return false;
            }
        }

        private static Control TryCreateWarehouseView(MenuNode node, UserSession session)
        {
            return IsWarehouseCatalogMenu(node, session) ? new WarehouseCatalogView(session) : null;
        }

        private static Form TryCreateWarehousePreview(string id, UserSession session)
        {
            if (string.Equals(id, "catalog:" + WarehouseText.TableName, StringComparison.OrdinalIgnoreCase)
                || string.Equals(id, "preview.warehouse", StringComparison.OrdinalIgnoreCase))
            {
                return WarehouseCatalogView.CreateHostDialog(session, null);
            }
            return null;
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
