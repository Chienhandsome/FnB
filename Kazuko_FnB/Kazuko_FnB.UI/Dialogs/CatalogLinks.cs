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
        public const string ProductGroup = "DNHOMMATHANG";
        public const string PrepaidCard = PrepaidCardText.TableName;
        public const string SupplierGroup = SupplierText.GroupTableName;
        public const string GiftVoucherGroup = GiftVoucherText.GroupTableName;
        public const string PrepaidCardGroup = PrepaidCardText.GroupTableName;
        public const string WifiGroup = WifiPasswordText.GroupTableName;
        public const string Warehouse = WarehouseText.TableName;
        public const string Store = StoreText.TableName;
        public const string Area = "DKHUVUC";
        public const string Room = "DBAN";
        public const string Shift = ShiftText.TableName;
        public const string BankAccount = "DTAIKHOANNGANHANG";
        public const string CashReason = "DLYDOTHUCHI";
        public const string BookingMethod = "DPHUONGTHUCDAT";
        public const string Province = "DTINHTHANH";
        public const string BookingPurpose = "DMUCDICHDAT";
        public const string RoomType = "DLOAIPHONG";
        public const string RewardPenaltyReason = "DLYDOTHUONGPHAT";
        public const string Unit = UnitText.TableName;
    }

    /// <summary>
    /// Tiện ích dùng chung tạo <see cref="LookupCatalogLink"/> cho các danh mục (Đợt B Cụm 1):
    /// gom mở dialog Thêm mới, mở <see cref="CatalogHostDialog"/> và đánh giá quyền theo <see cref="AppSession.Can"/>
    /// để tránh chép lặp giữa nhiều dialog/màn.
    /// </summary>
    internal static partial class CatalogLinks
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
                },
                BindEdit(session, EditCustomer));
        }

        public static LookupCatalogLink CustomerGroups(UserSession session, Func<IList<LookupItem>> loadItems)
        {
            LookupCatalogLink link = Build(
                "Nhóm khách hàng",
                CatalogKeys.CustomerGroup,
                CustomerTableName,
                CustomerText.FunctionName,
                session,
                loadItems,
                delegate(IWin32Window owner)
                {
                    return RunAddDialog(owner, delegate { return new CustomerGroupEditDialog(ResolveSession(session), null, null); }, dlg => dlg.SavedId);
                },
                BindEdit(session, EditCustomerGroup));
            link.OpenCatalog = delegate(IWin32Window owner) { CustomerGroupCatalogView.ShowCatalogDialog(owner, ResolveSession(session)); };
            return link;
        }

        public static LookupCatalogLink Employees(UserSession session, Func<IList<LookupItem>> loadItems)
        {
            LookupCatalogLink link = Build(
                "Nhân viên",
                CatalogKeys.Employee,
                EmployeeText.TableName,
                EmployeeText.FunctionName,
                session,
                loadItems,
                delegate(IWin32Window owner)
                {
                    return RunAddDialog(owner, delegate { return new EmployeeEditDialog(ResolveSession(session), null); }, dlg => dlg.SavedId);
                },
                BindEdit(session, EditEmployee));
            link.OpenCatalog = delegate(IWin32Window owner) { EmployeeCatalogView.ShowCatalogDialog(owner, ResolveSession(session)); };
            return link;
        }

        public static LookupCatalogLink ProductGroups(UserSession session, Func<IList<LookupItem>> loadItems)
        {
            LookupCatalogLink link = Build(
                "Nhóm mặt hàng",
                CatalogKeys.ProductGroup,
                "DMATHANG",
                ProductText.FunctionName,
                session,
                loadItems,
                delegate(IWin32Window owner)
                {
                    return RunAddDialog(owner, delegate { return new ProductGroupEditDialog(ResolveSession(session), null, null); }, dlg => dlg.SavedId);
                },
                BindEdit(session, EditProductGroup));
            link.OpenCatalog = delegate(IWin32Window owner) { ProductGroupCatalogView.ShowCatalogDialog(owner, ResolveSession(session)); };
            return link;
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
                },
                BindEdit(session, EditSupplier));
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
                },
                BindEdit(session, EditPrepaidCard));
        }

        public static LookupCatalogLink SupplierGroups(UserSession session, Func<IList<LookupItem>> loadItems)
        {
            LookupCatalogLink link = Build(
                "Nhóm nhà cung cấp",
                CatalogKeys.SupplierGroup,
                SupplierText.TableName,
                SupplierText.FunctionName,
                session,
                loadItems,
                delegate(IWin32Window owner)
                {
                    return RunAddDialog(owner, delegate { return new SupplierGroupEditDialog(ResolveSession(session), null, null); }, dlg => dlg.SavedId);
                },
                BindEdit(session, EditSupplierGroup));
            link.OpenCatalog = delegate(IWin32Window owner) { SupplierGroupCatalogView.ShowCatalogDialog(owner, ResolveSession(session)); };
            return link;
        }

        public static LookupCatalogLink GiftVoucherGroups(UserSession session, Func<IList<LookupItem>> loadItems)
        {
            LookupCatalogLink link = Build(
                "Nhóm voucher",
                CatalogKeys.GiftVoucherGroup,
                GiftVoucherText.TableName,
                GiftVoucherText.FunctionName,
                session,
                loadItems,
                delegate(IWin32Window owner)
                {
                    return RunAddDialog(owner, delegate { return new GiftVoucherGroupEditDialog(ResolveSession(session), null, null); }, dlg => dlg.SavedId);
                },
                BindEdit(session, EditGiftVoucherGroup));
            link.OpenCatalog = delegate(IWin32Window owner) { GiftVoucherGroupCatalogView.ShowCatalogDialog(owner, ResolveSession(session)); };
            return link;
        }

        public static LookupCatalogLink PrepaidCardGroups(UserSession session, Func<IList<LookupItem>> loadItems)
        {
            LookupCatalogLink link = Build(
                "Nhóm thẻ trả trước",
                CatalogKeys.PrepaidCardGroup,
                PrepaidCardText.TableName,
                PrepaidCardText.FunctionName,
                session,
                loadItems,
                delegate(IWin32Window owner)
                {
                    return RunAddDialog(owner, delegate { return new PrepaidCardGroupEditDialog(ResolveSession(session), null, null); }, dlg => dlg.SavedId);
                },
                BindEdit(session, EditPrepaidCardGroup));
            link.OpenCatalog = delegate(IWin32Window owner) { PrepaidCardGroupCatalogView.ShowCatalogDialog(owner, ResolveSession(session)); };
            return link;
        }

        public static LookupCatalogLink WifiGroups(UserSession session, Func<IList<LookupItem>> loadItems)
        {
            LookupCatalogLink link = Build(
                "Nhóm wifi",
                CatalogKeys.WifiGroup,
                WifiPasswordText.TableName,
                WifiPasswordText.FunctionName,
                session,
                loadItems,
                delegate(IWin32Window owner)
                {
                    return RunAddDialog(owner, delegate { return new WifiGroupEditDialog(ResolveSession(session), null, null); }, dlg => dlg.SavedId);
                },
                BindEdit(session, EditWifiGroup));
            link.OpenCatalog = delegate(IWin32Window owner) { WifiGroupCatalogView.ShowCatalogDialog(owner, ResolveSession(session)); };
            return link;
        }

        public static LookupCatalogLink Stores(UserSession session, Func<IList<LookupItem>> loadItems)
        {
            LookupCatalogLink link = Build(
                "Cửa hàng",
                CatalogKeys.Store,
                StoreText.TableName,
                StoreText.FunctionName,
                session,
                loadItems,
                delegate(IWin32Window owner)
                {
                    return RunAddDialog(owner, delegate { return new StoreEditDialog(ResolveSession(session), null); }, dlg => dlg.SavedId);
                },
                BindEdit(session, EditStore));
            link.OpenCatalog = delegate(IWin32Window owner) { StoreCatalogView.ShowCatalogDialog(owner, ResolveSession(session)); };
            return link;
        }

        public static LookupCatalogLink Areas(UserSession session, Func<IList<LookupItem>> loadItems)
        {
            LookupCatalogLink link = Build(
                "Khu vực",
                CatalogKeys.Area,
                CatalogKeys.Room,
                RoomRules.FunctionName,
                session,
                loadItems,
                delegate(IWin32Window owner)
                {
                    return RunAddDialog(owner, delegate { return new AreaEditDialog(ResolveSession(session), null, null); }, dlg => dlg.SavedId);
                },
                BindEdit(session, EditArea));
            link.OpenCatalog = delegate(IWin32Window owner) { AreaCatalogView.ShowCatalogDialog(owner, ResolveSession(session)); };
            return link;
        }

        public static LookupCatalogLink Rooms(UserSession session, Func<IList<LookupItem>> loadItems)
        {
            return Build(
                "Phòng/Bàn",
                CatalogKeys.Room,
                CatalogKeys.Room,
                RoomRules.FunctionName,
                session,
                loadItems,
                delegate(IWin32Window owner)
                {
                    return RunAddDialog(owner, delegate { return new RoomEditDialog(ResolveSession(session), null, null, null); }, dlg => dlg.SavedId);
                },
                BindEdit(session, EditRoom));
        }

        public static LookupCatalogLink Shifts(UserSession session, Func<IList<LookupItem>> loadItems)
        {
            LookupCatalogLink link = Build(
                "Ca làm việc",
                CatalogKeys.Shift,
                ShiftText.TableName,
                ShiftText.FunctionName,
                session,
                loadItems,
                delegate(IWin32Window owner)
                {
                    return RunAddDialog(owner, delegate { return new ShiftEditDialog(ResolveSession(session), null); }, dlg => dlg.SavedId);
                },
                BindEdit(session, EditShift));
            link.OpenCatalog = delegate(IWin32Window owner) { ShiftCatalogView.ShowCatalogDialog(owner, ResolveSession(session)); };
            return link;
        }

        public static LookupCatalogLink BankAccounts(UserSession session, Func<IList<LookupItem>> loadItems)
        {
            LookupCatalogLink link = Build(
                "Tài khoản ngân hàng",
                CatalogKeys.BankAccount,
                CatalogKeys.BankAccount,
                VoucherConstants.FunctionBankAccountCatalog,
                session,
                loadItems,
                delegate(IWin32Window owner)
                {
                    return RunAddDialog(owner, delegate { return new BankAccountEditDialog(ResolveSession(session), null); }, dlg => dlg.SavedId);
                },
                BindEdit(session, EditBankAccount));
            link.OpenCatalog = delegate(IWin32Window owner) { BankAccountCatalogView.ShowCatalogDialog(owner, ResolveSession(session)); };
            link.CanAdd = VoucherRules.CanBankAccountCatalog(AppSession.Current, RoleModes.Add);
            link.CanEdit = VoucherRules.CanBankAccountCatalog(AppSession.Current, RoleModes.Edit);
            link.CanView = VoucherRules.CanBankAccountCatalog(AppSession.Current, RoleModes.View);
            link.CanAddEvaluator = delegate { return VoucherRules.CanBankAccountCatalog(AppSession.Current, RoleModes.Add); };
            link.CanEditEvaluator = delegate { return VoucherRules.CanBankAccountCatalog(AppSession.Current, RoleModes.Edit); };
            link.CanViewEvaluator = delegate { return VoucherRules.CanBankAccountCatalog(AppSession.Current, RoleModes.View); };
            return link;
        }

        public static LookupCatalogLink CashReasons(UserSession session, Func<IList<LookupItem>> loadItems)
        {
            LookupCatalogLink link = Build(
                "Lý do thu chi",
                CatalogKeys.CashReason,
                CatalogKeys.CashReason,
                VoucherConstants.FunctionReasonCatalog,
                session,
                loadItems,
                delegate(IWin32Window owner)
                {
                    return RunAddDialog(owner, delegate { return new CashReasonEditDialog(ResolveSession(session), null); }, dlg => dlg.SavedId);
                },
                BindEdit(session, EditCashReason));
            link.OpenCatalog = delegate(IWin32Window owner) { CashReasonCatalogView.ShowCatalogDialog(owner, ResolveSession(session)); };
            return link;
        }

        public static LookupCatalogLink BookingMethods(UserSession session, Func<IList<LookupItem>> loadItems)
        {
            LookupCatalogLink link = Build(
                "Phương thức đặt phòng",
                CatalogKeys.BookingMethod,
                CatalogKeys.BookingMethod,
                BookingText.FunctionName,
                session,
                loadItems,
                delegate(IWin32Window owner)
                {
                    return RunAddDialog(owner, delegate { return new BookingMethodEditDialog(ResolveSession(session), null, null); }, dlg => dlg.SavedId);
                },
                BindEdit(session, EditBookingMethod));
            link.OpenCatalog = delegate(IWin32Window owner) { BookingMethodCatalogView.ShowCatalogDialog(owner, ResolveSession(session)); };
            return link;
        }

        /// <summary>
        /// Mục đích đặt (DMUCDICHDAT): app gốc không có menu riêng; dùng quyền Đặt phòng như Phương thức đặt.
        /// </summary>
        public static LookupCatalogLink BookingPurposes(UserSession session, Func<IList<LookupItem>> loadItems)
        {
            LookupCatalogLink link = Build(
                "Mục đích đặt",
                CatalogKeys.BookingPurpose,
                CatalogKeys.BookingPurpose,
                BookingText.FunctionName,
                session,
                loadItems,
                delegate(IWin32Window owner)
                {
                    return RunAddDialog(owner, delegate { return new BookingPurposeEditDialog(ResolveSession(session), null); }, dlg => dlg.SavedId);
                },
                BindEdit(session, EditBookingPurpose));
            link.OpenCatalog = delegate(IWin32Window owner) { BookingPurposeCatalogView.ShowCatalogDialog(owner, ResolveSession(session)); };
            return link;
        }

        /// <summary>
        /// Loại phòng (DLOAIPHONG): quyền theo "Danh mục bàn khu vực" (docs/specs/danh-muc-loai-phong/ Q2).
        /// </summary>
        public static LookupCatalogLink RoomTypes(UserSession session, Func<IList<LookupItem>> loadItems)
        {
            LookupCatalogLink link = Build(
                "Loại phòng",
                CatalogKeys.RoomType,
                CatalogKeys.RoomType,
                RoomRules.FunctionName,
                session,
                loadItems,
                delegate(IWin32Window owner)
                {
                    return RunAddDialog(owner, delegate { return new RoomTypeEditDialog(ResolveSession(session), null); }, dlg => dlg.SavedId);
                },
                BindEdit(session, EditRoomType));
            link.OpenCatalog = delegate(IWin32Window owner) { RoomTypeCatalogView.ShowCatalogDialog(owner, ResolveSession(session)); };
            return link;
        }

        /// <summary>Tỉnh thành không gắn quyền ở app gốc (STABLEDESC không có SFUNCTIONID).</summary>
        public static LookupCatalogLink Provinces(UserSession session, Func<IList<LookupItem>> loadItems)
        {
            return new LookupCatalogLink
            {
                CatalogName = "Tỉnh thành",
                CatalogKey = CatalogKeys.Province,
                LoadItems = loadItems,
                OpenAdd = delegate(IWin32Window owner)
                {
                    return RunAddDialog(owner, delegate { return new ProvinceEditDialog(ResolveSession(session), null); }, dlg => dlg.SavedId);
                },
                OpenEdit = BindEdit(session, EditProvince),
                OpenCatalog = delegate(IWin32Window owner)
                {
                    ProvinceCatalogView.ShowCatalogDialog(owner, ResolveSession(session));
                }
            };
        }

        /// <summary>
        /// Dùng cho ô lọc có mục rỗng đầu danh sách (nghĩa là "Tất cả"): mục rỗng không phải bản ghi nên không cho Sửa.
        /// </summary>
        public static LookupCatalogLink ForFilter(LookupCatalogLink link)
        {
            if (link != null)
                link.CanEditItem = delegate(string id) { return !string.IsNullOrEmpty(id); };
            return link;
        }

        private static LookupCatalogLink Build(
            string catalogName,
            string catalogKey,
            string catalogTableName,
            string functionName,
            UserSession session,
            Func<IList<LookupItem>> loadItems,
            Func<IWin32Window, string> openAdd,
            Action<IWin32Window, string> openEdit)
        {
            return new LookupCatalogLink
            {
                CatalogName = catalogName,
                CatalogKey = catalogKey,
                LoadItems = loadItems,
                OpenAdd = openAdd,
                OpenEdit = openEdit,
                OpenCatalog = delegate(IWin32Window owner)
                {
                    CatalogHostDialog.ShowForTable(owner, ResolveDatabasePath(session), catalogTableName, functionName);
                },
                CanAdd = AppSession.Can(functionName, RoleModes.Add),
                CanEdit = AppSession.Can(functionName, RoleModes.Edit),
                CanView = AppSession.Can(functionName, RoleModes.View),
                CanAddEvaluator = delegate { return AppSession.Can(functionName, RoleModes.Add); },
                CanEditEvaluator = delegate { return AppSession.Can(functionName, RoleModes.Edit); },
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
