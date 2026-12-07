using System;
using System.Collections.Generic;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.UI.Controls;

namespace Kazuko_FnB.UI.Dialogs
{
    /// <summary>
    /// Hằng khóa danh mục dùng chung cho <see cref="LookupCatalogLink.CatalogKey"/> để các combo
    /// cùng danh mục trong cùng dialog/màn nạp lại đồng bộ sau khi Thêm hoặc đóng Danh mục.
    /// </summary>
    internal static class CatalogKeys
    {
        public const string Customer = "DKHACHHANG";
        public const string CustomerGroup = "DNHOMKHACHHANG";
        public const string Employee = EmployeeText.TableName;
        public const string Supplier = SupplierText.TableName;
        public const string PrepaidCard = PrepaidCardText.TableName;
        public const string SupplierGroup = SupplierText.GroupTableName;
        public const string GiftVoucherGroup = GiftVoucherText.GroupTableName;
        public const string PrepaidCardGroup = PrepaidCardText.GroupTableName;
        public const string WifiGroup = WifiPasswordText.GroupTableName;
    }

    /// <summary>
    /// Tiện ích dùng chung tạo <see cref="LookupCatalogLink"/> cho các danh mục (Đợt B Cụm 1):
    /// gom mở dialog Thêm mới, mở <see cref="CatalogHostDialog"/> và đánh giá quyền theo <see cref="AppSession.Can"/>
    /// để tránh chép lặp giữa nhiều dialog/màn.
    /// </summary>
    internal static class CatalogLinks
    {
        private const string CustomerTableName = "DKHACHHANG";

        public static LookupCatalogLink Customers(UserSession session, Func<IList<LookupItem>> loadItems)
        {
            return Build(
                "Khách hàng",
                CatalogKeys.Customer,
                CustomerTableName,
                CustomerText.FunctionName,
                session,
                loadItems,
                delegate(IWin32Window owner)
                {
                    return RunAddDialog(owner, delegate { return new CustomerEditDialog(ResolveSession(session), null, null); }, dlg => dlg.SavedId);
                });
        }

        public static LookupCatalogLink CustomerGroups(UserSession session, Func<IList<LookupItem>> loadItems)
        {
            return Build(
                "Nhóm khách hàng",
                CatalogKeys.CustomerGroup,
                CustomerTableName,
                CustomerText.FunctionName,
                session,
                loadItems,
                delegate(IWin32Window owner)
                {
                    return RunAddDialog(owner, delegate { return new CustomerGroupEditDialog(ResolveSession(session), null, null); }, dlg => dlg.SavedId);
                });
        }

        public static LookupCatalogLink Employees(UserSession session, Func<IList<LookupItem>> loadItems)
        {
            return Build(
                "Nhân viên",
                CatalogKeys.Employee,
                EmployeeText.TableName,
                EmployeeText.FunctionName,
                session,
                loadItems,
                delegate(IWin32Window owner)
                {
                    return RunAddDialog(owner, delegate { return new EmployeeEditDialog(ResolveSession(session), null); }, dlg => dlg.SavedId);
                });
        }

        public static LookupCatalogLink Suppliers(UserSession session, Func<IList<LookupItem>> loadItems)
        {
            return Build(
                "Nhà cung cấp",
                CatalogKeys.Supplier,
                SupplierText.TableName,
                SupplierText.FunctionName,
                session,
                loadItems,
                delegate(IWin32Window owner)
                {
                    return RunAddDialog(owner, delegate { return new SupplierEditDialog(ResolveSession(session), null, null); }, dlg => dlg.SavedId);
                });
        }

        public static LookupCatalogLink PrepaidCards(UserSession session, Func<IList<LookupItem>> loadItems)
        {
            return Build(
                "Thẻ trả trước",
                CatalogKeys.PrepaidCard,
                PrepaidCardText.TableName,
                PrepaidCardText.FunctionName,
                session,
                loadItems,
                delegate(IWin32Window owner)
                {
                    return RunAddDialog(owner, delegate { return new PrepaidCardEditDialog(ResolveSession(session), null, null); }, dlg => dlg.SavedId);
                });
        }

        public static LookupCatalogLink SupplierGroups(UserSession session, Func<IList<LookupItem>> loadItems)
        {
            return Build(
                "Nhóm nhà cung cấp",
                CatalogKeys.SupplierGroup,
                SupplierText.TableName,
                SupplierText.FunctionName,
                session,
                loadItems,
                delegate(IWin32Window owner)
                {
                    return RunAddDialog(owner, delegate { return new SupplierGroupEditDialog(ResolveSession(session), null, null); }, dlg => dlg.SavedId);
                });
        }

        public static LookupCatalogLink GiftVoucherGroups(UserSession session, Func<IList<LookupItem>> loadItems)
        {
            return Build(
                "Nhóm voucher",
                CatalogKeys.GiftVoucherGroup,
                GiftVoucherText.TableName,
                GiftVoucherText.FunctionName,
                session,
                loadItems,
                delegate(IWin32Window owner)
                {
                    return RunAddDialog(owner, delegate { return new GiftVoucherGroupEditDialog(ResolveSession(session), null, null); }, dlg => dlg.SavedId);
                });
        }

        public static LookupCatalogLink PrepaidCardGroups(UserSession session, Func<IList<LookupItem>> loadItems)
        {
            return Build(
                "Nhóm thẻ trả trước",
                CatalogKeys.PrepaidCardGroup,
                PrepaidCardText.TableName,
                PrepaidCardText.FunctionName,
                session,
                loadItems,
                delegate(IWin32Window owner)
                {
                    return RunAddDialog(owner, delegate { return new PrepaidCardGroupEditDialog(ResolveSession(session), null, null); }, dlg => dlg.SavedId);
                });
        }

        public static LookupCatalogLink WifiGroups(UserSession session, Func<IList<LookupItem>> loadItems)
        {
            return Build(
                "Nhóm wifi",
                CatalogKeys.WifiGroup,
                WifiPasswordText.TableName,
                WifiPasswordText.FunctionName,
                session,
                loadItems,
                delegate(IWin32Window owner)
                {
                    return RunAddDialog(owner, delegate { return new WifiGroupEditDialog(ResolveSession(session), null, null); }, dlg => dlg.SavedId);
                });
        }

        private static LookupCatalogLink Build(
            string catalogName,
            string catalogKey,
            string catalogTableName,
            string functionName,
            UserSession session,
            Func<IList<LookupItem>> loadItems,
            Func<IWin32Window, string> openAdd)
        {
            return new LookupCatalogLink
            {
                CatalogName = catalogName,
                CatalogKey = catalogKey,
                LoadItems = loadItems,
                OpenAdd = openAdd,
                OpenCatalog = delegate(IWin32Window owner)
                {
                    CatalogHostDialog.ShowForTable(owner, ResolveDatabasePath(session), catalogTableName, functionName);
                },
                CanAdd = AppSession.Can(functionName, RoleModes.Add),
                CanView = AppSession.Can(functionName, RoleModes.View),
                CanAddEvaluator = delegate { return AppSession.Can(functionName, RoleModes.Add); },
                CanViewEvaluator = delegate { return AppSession.Can(functionName, RoleModes.View); }
            };
        }

        private static UserSession ResolveSession(UserSession session)
        {
            return session ?? AppSession.Current;
        }

        private static string ResolveDatabasePath(UserSession session)
        {
            UserSession s = ResolveSession(session);
            return s == null ? null : s.DatabasePath;
        }

        private static string RunAddDialog<TDialog>(
            IWin32Window owner,
            Func<TDialog> createDialog,
            Func<TDialog, string> getSavedId)
            where TDialog : ThemedDialog
        {
            string savedId = null;
            using (TDialog dlg = createDialog())
            {
                dlg.Saved += delegate
                {
                    string id = getSavedId(dlg);
                    if (!string.IsNullOrEmpty(id))
                        savedId = id;
                };
                dlg.ShowDialog(owner);
                string finalId = getSavedId(dlg);
                if (!string.IsNullOrEmpty(finalId))
                    savedId = finalId;
            }
            return savedId;
        }
    }
}
