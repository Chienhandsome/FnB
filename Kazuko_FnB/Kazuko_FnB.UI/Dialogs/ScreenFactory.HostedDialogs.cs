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
            // Danh mục hộp thoại gọn (docs/specs/danh-muc-kho-hang/giao-dien.md & docs/specs/danh-muc-hop-thoai/index.md).
            if (IsWarehouseCatalogMenu(node, session))
            {
                using (CatalogHostDialog dlg = WarehouseCatalogView.CreateHostDialog(session, owner))
                    ShowModalDialog(owner, dlg);
                return true;
            }
            if (IsCashReasonCatalogMenu(node, session))
            {
                using (CatalogHostDialog dlg = CashReasonCatalogView.CreateHostDialog(session, owner))
                    ShowModalDialog(owner, dlg);
                return true;
            }
            if (IsBankAccountCatalogMenu(node, session))
            {
                using (CatalogHostDialog dlg = BankAccountCatalogView.CreateHostDialog(session, owner))
                    ShowModalDialog(owner, dlg);
                return true;
            }
            if (IsShiftCatalogMenu(node, session))
            {
                using (CatalogHostDialog dlg = ShiftCatalogView.CreateHostDialog(session, owner))
                    ShowModalDialog(owner, dlg);
                return true;
            }
            if (IsEmployeeCatalogMenu(node, session))
            {
                using (CatalogHostDialog dlg = EmployeeCatalogView.CreateHostDialog(session, owner))
                    ShowModalDialog(owner, dlg);
                return true;
            }
            if (IsStoreCatalogMenu(node, session))
            {
                using (CatalogHostDialog dlg = StoreCatalogView.CreateHostDialog(session, owner))
                    ShowModalDialog(owner, dlg);
                return true;
            }
            if (IsRoomTypeMenu(node, session))
            {
                using (CatalogHostDialog dlg = RoomTypeCatalogView.CreateHostDialog(session, owner))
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

        /// <summary>Mục "QUỸ > Danh mục lý do thu chi" (theo tên không dấu hoặc bảng DLYDOTHUCHI).</summary>
        internal static bool IsCashReasonCatalogMenu(MenuNode node)
        {
            return IsCashReasonCatalogMenu(node, null);
        }

        internal static bool IsCashReasonCatalogMenu(MenuNode node, UserSession session)
        {
            return IsTableCatalogMenu(node, session, "danh muc ly do thu chi", VoucherConstants.ReasonTableName);
        }

        /// <summary>Mục "QUỸ > Danh mục tài khoản ngân hàng" (theo tên không dấu hoặc bảng DTAIKHOANNGANHANG).</summary>
        internal static bool IsBankAccountCatalogMenu(MenuNode node)
        {
            return IsBankAccountCatalogMenu(node, null);
        }

        internal static bool IsBankAccountCatalogMenu(MenuNode node, UserSession session)
        {
            return IsTableCatalogMenu(node, session, "danh muc tai khoan ngan hang", VoucherConstants.BankTableName);
        }

        private static bool IsTableCatalogMenu(MenuNode node, UserSession session, string foldedTitle, string tableName)
        {
            if (node == null)
                return false;
            string folded = Data.CatalogRepository.Fold((node.Title ?? "").Trim());
            if (string.Equals(folded, foldedTitle, StringComparison.Ordinal))
                return true;
            if (session == null || string.IsNullOrEmpty(session.DatabasePath) || string.IsNullOrEmpty(node.StableDescId))
                return false;
            try
            {
                return string.Equals(
                    new Data.FormRepository(session.DatabasePath).TableNameOf(node.StableDescId),
                    tableName,
                    StringComparison.OrdinalIgnoreCase);
            }
            catch (Exception)
            {
                return false;
            }
        }

        private static Control TryCreateSimpleCatalogView(MenuNode node, UserSession session)
        {
            if (IsWarehouseCatalogMenu(node, session))
                return new WarehouseCatalogView(session);
            if (IsCashReasonCatalogMenu(node, session))
                return new CashReasonCatalogView(session);
            if (IsBankAccountCatalogMenu(node, session))
                return new BankAccountCatalogView(session);
            if (IsShiftCatalogMenu(node, session))
                return new ShiftCatalogView(session);
            if (IsEmployeeCatalogMenu(node, session))
                return new EmployeeCatalogView(session);
            if (IsStoreCatalogMenu(node, session))
                return new StoreCatalogView(session);
            return null;
        }

        private static Form TryCreateSimpleCatalogPreview(string id, UserSession session)
        {
            if (string.Equals(id, "catalog:" + WarehouseText.TableName, StringComparison.OrdinalIgnoreCase)
                || string.Equals(id, "preview.warehouse", StringComparison.OrdinalIgnoreCase))
            {
                return WarehouseCatalogView.CreateHostDialog(session, null);
            }
            if (string.Equals(id, "catalog:" + VoucherConstants.ReasonTableName, StringComparison.OrdinalIgnoreCase)
                || string.Equals(id, "preview.cashreason", StringComparison.OrdinalIgnoreCase))
            {
                return CashReasonCatalogView.CreateHostDialog(session, null);
            }
            if (string.Equals(id, "catalog:" + VoucherConstants.BankTableName, StringComparison.OrdinalIgnoreCase)
                || string.Equals(id, "preview.bankaccount", StringComparison.OrdinalIgnoreCase))
            {
                return BankAccountCatalogView.CreateHostDialog(session, null);
            }
            if (string.Equals(id, "catalog:" + ShiftText.TableName, StringComparison.OrdinalIgnoreCase)
                || string.Equals(id, "preview.shift", StringComparison.OrdinalIgnoreCase))
            {
                return ShiftCatalogView.CreateHostDialog(session, null);
            }
            if (string.Equals(id, "catalog:" + EmployeeText.TableName, StringComparison.OrdinalIgnoreCase)
                || string.Equals(id, "preview.employee", StringComparison.OrdinalIgnoreCase))
            {
                return EmployeeCatalogView.CreateHostDialog(session, null);
            }
            if (string.Equals(id, "catalog:" + StoreText.TableName, StringComparison.OrdinalIgnoreCase)
                || string.Equals(id, "preview.store", StringComparison.OrdinalIgnoreCase))
            {
                return StoreCatalogView.CreateHostDialog(session, null);
            }
            if (string.Equals(id, "catalog:" + UnitText.TableName, StringComparison.OrdinalIgnoreCase)
                || string.Equals(id, "preview.unit", StringComparison.OrdinalIgnoreCase))
            {
                return UnitCatalogView.CreateHostDialog(session, null);
            }
            if (string.Equals(id, "catalog:" + ProductTypeText.TableName, StringComparison.OrdinalIgnoreCase)
                || string.Equals(id, "preview.producttype", StringComparison.OrdinalIgnoreCase))
            {
                return ProductTypeCatalogView.CreateHostDialog(session, null);
            }
            if (string.Equals(id, "catalog:" + CatalogKeys.Province, StringComparison.OrdinalIgnoreCase)
                || string.Equals(id, "preview.province", StringComparison.OrdinalIgnoreCase))
            {
                return ProvinceCatalogView.CreateHostDialog(session, null);
            }
            if (string.Equals(id, "catalog:" + CatalogKeys.RewardPenaltyReason, StringComparison.OrdinalIgnoreCase)
                || string.Equals(id, "preview.rewardpenaltyreason", StringComparison.OrdinalIgnoreCase))
            {
                return RewardPenaltyReasonCatalogView.CreateHostDialog(session, null);
            }
            if (string.Equals(id, "catalog:" + CatalogKeys.RoomType, StringComparison.OrdinalIgnoreCase)
                || string.Equals(id, "preview.roomtype", StringComparison.OrdinalIgnoreCase))
            {
                return RoomTypeCatalogView.CreateHostDialog(session, null);
            }
            if (string.Equals(id, "catalog:" + CatalogKeys.BookingPurpose, StringComparison.OrdinalIgnoreCase)
                || string.Equals(id, "preview.bookingpurpose", StringComparison.OrdinalIgnoreCase))
            {
                return BookingPurposeCatalogView.CreateHostDialog(session, null);
            }
            if (string.Equals(id, "catalog:" + CatalogKeys.BookingMethod, StringComparison.OrdinalIgnoreCase)
                || string.Equals(id, "preview.bookingmethod", StringComparison.OrdinalIgnoreCase))
            {
                return BookingMethodCatalogView.CreateHostDialog(session, null);
            }
            if (string.Equals(id, "catalog:" + CatalogKeys.Area, StringComparison.OrdinalIgnoreCase))
                return AreaCatalogView.CreateHostDialog(session, null);
            if (string.Equals(id, "catalog:" + CatalogKeys.CustomerGroup, StringComparison.OrdinalIgnoreCase))
                return CustomerGroupCatalogView.CreateHostDialog(session, null);
            if (string.Equals(id, "catalog:" + CatalogKeys.ProductGroup, StringComparison.OrdinalIgnoreCase))
                return ProductGroupCatalogView.CreateHostDialog(session, null);
            if (string.Equals(id, "catalog:" + CatalogKeys.SupplierGroup, StringComparison.OrdinalIgnoreCase))
                return SupplierGroupCatalogView.CreateHostDialog(session, null);
            if (string.Equals(id, "catalog:" + CatalogKeys.GiftVoucherGroup, StringComparison.OrdinalIgnoreCase))
                return GiftVoucherGroupCatalogView.CreateHostDialog(session, null);
            if (string.Equals(id, "catalog:" + CatalogKeys.PrepaidCardGroup, StringComparison.OrdinalIgnoreCase))
                return PrepaidCardGroupCatalogView.CreateHostDialog(session, null);
            if (string.Equals(id, "catalog:" + CatalogKeys.WifiGroup, StringComparison.OrdinalIgnoreCase))
                return WifiGroupCatalogView.CreateHostDialog(session, null);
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
