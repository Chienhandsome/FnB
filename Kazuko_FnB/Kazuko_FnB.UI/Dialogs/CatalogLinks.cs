using System;
using System.Collections.Generic;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Theme;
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
                });
            link.OpenCatalog = delegate(IWin32Window owner) { EmployeeCatalogView.ShowCatalogDialog(owner, ResolveSession(session)); };
            return link;
        }

        public static LookupCatalogLink ProductGroups(UserSession session, Func<IList<LookupItem>> loadItems)
        {
            return Build(
                "Nhóm mặt hàng",
                CatalogKeys.ProductGroup,
                "DMATHANG",
                ProductText.FunctionName,
                session,
                loadItems,
                delegate(IWin32Window owner)
                {
                    return RunAddDialog(owner, delegate { return new ProductGroupEditDialog(ResolveSession(session), null, null); }, dlg => dlg.SavedId);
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
                });
            link.OpenCatalog = delegate(IWin32Window owner) { StoreCatalogView.ShowCatalogDialog(owner, ResolveSession(session)); };
            return link;
        }

        public static LookupCatalogLink Areas(UserSession session, Func<IList<LookupItem>> loadItems)
        {
            return Build(
                "Khu vực",
                CatalogKeys.Area,
                CatalogKeys.Room,
                RoomRules.FunctionName,
                session,
                loadItems,
                delegate(IWin32Window owner)
                {
                    return RunAddDialog(owner, delegate { return new AreaEditDialog(ResolveSession(session), null, null); }, dlg => dlg.SavedId);
                });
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
                });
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
                });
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
                });
            link.OpenCatalog = delegate(IWin32Window owner) { BankAccountCatalogView.ShowCatalogDialog(owner, ResolveSession(session)); };
            link.CanAdd = VoucherRules.CanBankAccountCatalog(AppSession.Current, RoleModes.Add);
            link.CanView = VoucherRules.CanBankAccountCatalog(AppSession.Current, RoleModes.View);
            link.CanAddEvaluator = delegate { return VoucherRules.CanBankAccountCatalog(AppSession.Current, RoleModes.Add); };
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
                });
            link.OpenCatalog = delegate(IWin32Window owner) { CashReasonCatalogView.ShowCatalogDialog(owner, ResolveSession(session)); };
            return link;
        }

        public static LookupCatalogLink BookingMethods(UserSession session, Func<IList<LookupItem>> loadItems)
        {
            return new LookupCatalogLink
            {
                CatalogName = "Phương thức đặt phòng",
                CatalogKey = CatalogKeys.BookingMethod,
                LoadItems = loadItems,
                OpenAdd = delegate(IWin32Window owner)
                {
                    return RunAddDialog(owner, delegate { return new BookingMethodEditDialog(ResolveSession(session), null, null); }, dlg => dlg.SavedId);
                },
                OpenCatalog = delegate(IWin32Window owner)
                {
                    string dbPath = ResolveDatabasePath(session);
                    if (string.IsNullOrEmpty(dbPath))
                        return;
                    CatalogHostDialog.ShowForControl(
                        owner,
                        delegate { return new BookingListView(dbPath); },
                        BookingText.FunctionName,
                        delegate(Control view, ThemeTokens theme)
                        {
                            var bookingView = view as BookingListView;
                            if (bookingView != null)
                                bookingView.ApplyTheme(theme);
                        });
                },
                CanAdd = AppSession.Can(BookingText.FunctionName, RoleModes.Add),
                CanView = AppSession.Can(BookingText.FunctionName, RoleModes.View),
                CanAddEvaluator = delegate { return AppSession.Can(BookingText.FunctionName, RoleModes.Add); },
                CanViewEvaluator = delegate { return AppSession.Can(BookingText.FunctionName, RoleModes.View); }
            };
        }

        /// <summary>
        /// Mục đích đặt (DMUCDICHDAT): app gốc không có menu riêng; dùng quyền Đặt phòng như Phương thức đặt.
        /// </summary>
        public static LookupCatalogLink BookingPurposes(UserSession session, Func<IList<LookupItem>> loadItems)
        {
            return new LookupCatalogLink
            {
                CatalogName = "Mục đích đặt",
                CatalogKey = CatalogKeys.BookingPurpose,
                LoadItems = loadItems,
                OpenAdd = delegate(IWin32Window owner)
                {
                    return RunAddDialog(owner, delegate { return new BookingPurposeEditDialog(ResolveSession(session), null); }, dlg => dlg.SavedId);
                },
                OpenCatalog = delegate(IWin32Window owner)
                {
                    CatalogHostDialog.ShowForControl(
                        owner,
                        delegate { return new BookingPurposeCatalogView(ResolveSession(session)); },
                        "Danh mục mục đích đặt",
                        delegate(Control view, ThemeTokens theme)
                        {
                            var purposeView = view as BookingPurposeCatalogView;
                            if (purposeView != null)
                                purposeView.ApplyTheme(theme);
                        });
                },
                CanAdd = AppSession.Can(BookingText.FunctionName, RoleModes.Add),
                CanView = AppSession.Can(BookingText.FunctionName, RoleModes.View),
                CanAddEvaluator = delegate { return AppSession.Can(BookingText.FunctionName, RoleModes.Add); },
                CanViewEvaluator = delegate { return AppSession.Can(BookingText.FunctionName, RoleModes.View); }
            };
        }

        /// <summary>
        /// Loại phòng (DLOAIPHONG): quyền theo "Danh mục bàn khu vực" (docs/specs/danh-muc-loai-phong/ Q2).
        /// </summary>
        public static LookupCatalogLink RoomTypes(UserSession session, Func<IList<LookupItem>> loadItems)
        {
            return new LookupCatalogLink
            {
                CatalogName = "Loại phòng",
                CatalogKey = CatalogKeys.RoomType,
                LoadItems = loadItems,
                OpenAdd = delegate(IWin32Window owner)
                {
                    return RunAddDialog(owner, delegate { return new RoomTypeEditDialog(ResolveSession(session), null); }, dlg => dlg.SavedId);
                },
                OpenCatalog = delegate(IWin32Window owner)
                {
                    CatalogHostDialog.ShowForControl(
                        owner,
                        delegate { return new RoomTypeCatalogView(ResolveSession(session)); },
                        "Danh mục loại phòng",
                        delegate(Control view, ThemeTokens theme)
                        {
                            var typeView = view as RoomTypeCatalogView;
                            if (typeView != null)
                                typeView.ApplyTheme(theme);
                        });
                },
                CanAdd = AppSession.Can(RoomRules.FunctionName, RoleModes.Add),
                CanView = AppSession.Can(RoomRules.FunctionName, RoleModes.View),
                CanAddEvaluator = delegate { return AppSession.Can(RoomRules.FunctionName, RoleModes.Add); },
                CanViewEvaluator = delegate { return AppSession.Can(RoomRules.FunctionName, RoleModes.View); }
            };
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
                OpenCatalog = delegate(IWin32Window owner)
                {
                    CatalogHostDialog.ShowForControl(
                        owner,
                        delegate { return new ProvinceCatalogView(ResolveSession(session)); },
                        "Danh mục tỉnh thành",
                        delegate(Control view, ThemeTokens theme)
                        {
                            var provinceView = view as ProvinceCatalogView;
                            if (provinceView != null)
                                provinceView.ApplyTheme(theme);
                        });
                }
            };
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
