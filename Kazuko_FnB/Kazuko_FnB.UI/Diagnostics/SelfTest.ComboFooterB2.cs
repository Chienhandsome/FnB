using System;
using System.Collections.Generic;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.UI.Controls;
using Kazuko_FnB.UI.Dialogs;

namespace Kazuko_FnB.UI.Diagnostics
{
    /// <summary>
    /// Selftest Đợt B Cụm 2 — gắn <see cref="LookupCatalogLink"/> cho 18 combo thuộc 8 danh mục:
    /// Kho hàng (6), Cửa hàng (2), Khu vực (1), Phòng/Bàn (1), Ca làm việc (1), Tài khoản ngân hàng (4),
    /// Lý do thu chi (2), Phương thức đặt phòng (1) (anh-xa-combo.md, cột Chắc? = C).
    /// </summary>
    public static partial class SelfTest
    {
        private static void ComboFooterB2Tests(string db)
        {
            UserSession savedSession = AppSession.Current;
            try
            {
                UserSession adminSession = CreateComboB2AdminSession(db);
                UserSession viewOnlySession = CreateComboB2ViewOnlySession(db);

                ComboFooterB2_Test1_WarehouseCombos(adminSession, viewOnlySession);
                ComboFooterB2_Test2_StoreAreaRoomShiftCombos(adminSession, viewOnlySession);
                ComboFooterB2_Test3_BankReasonBookingMethodCombos(adminSession, viewOnlySession);
                ComboFooterB2_Test4_RealDbReloadAndCatalogHosts(db, adminSession);
            }
            finally
            {
                AppSession.Current = savedSession;
            }
        }

        private static UserSession CreateComboB2AdminSession(string db)
        {
            return new UserSession
            {
                UserId = "selftest_combo_b2",
                UserName = "selftest_combo_b2",
                DisplayName = "Admin Combo B2",
                IsAdmin = true,
                DatabasePath = db,
                Permissions = new FunctionPermissions(true)
            };
        }

        private static UserSession CreateComboB2ViewOnlySession(string db)
        {
            var perms = new FunctionPermissions(false);
            perms.Add("fn_kho", WarehouseText.FunctionName, RoleModes.View);
            perms.Add("fn_ch", StoreText.FunctionName, RoleModes.View);
            perms.Add("fn_ban", RoomRules.FunctionName, RoleModes.View);
            perms.Add("fn_ca", ShiftText.FunctionName, RoleModes.View);
            perms.Add("fn_tknh", VoucherConstants.FunctionBankAccountCatalog, RoleModes.View);
            perms.Add("fn_ldtc", VoucherConstants.FunctionReasonCatalog, RoleModes.View);
            perms.Add("fn_dh", BookingText.FunctionName, RoleModes.View);
            return new UserSession
            {
                UserId = "selftest_combo_b2_ro",
                UserName = "selftest_combo_b2_ro",
                DisplayName = "ViewOnly Combo B2",
                IsAdmin = false,
                DatabasePath = db,
                Permissions = perms
            };
        }

        private static PaymentDialogContext BuildComboB2PaymentContext(TableService svc)
        {
            return new PaymentDialogContext
            {
                Ok = true,
                PrimaryBillId = "selftest_bill_b2",
                PrimaryTableId = "selftest_table_b2",
                TotalBills = 100000m,
                Customers = svc.LoadCustomers(),
                BankAccounts = svc.LoadBankAccounts(),
                Employees = svc.LoadEmployees(),
                IsEditPaidBill = true,
                ExistingPayment = new ExistingPaymentSnapshot { AccountId = "selftest_bank_flag" }
            };
        }

        private static DebtPartnerRow BuildComboB2SampleCustomer()
        {
            return new DebtPartnerRow
            {
                Id = "selftest_debt_cust_b2",
                Code = "KH_B2",
                Name = "Khách hàng B2",
                RemainingDebt = 0m
            };
        }

        private static PaymentExecutionResult BuildComboB2RefundPayment()
        {
            return new PaymentExecutionResult
            {
                Ok = true,
                PrimaryBillId = "selftest_bill_b2",
                PaidBillNames = "HD_B2",
                PaymentDate = DateTime.Today,
                ExcessDeposit = 50000m,
                CustomerName = "Khách B2"
            };
        }

        // Nhóm a: 6 combo Kho hàng (Purchase, StockDocument _sourceWarehouse/_destWarehouse cùng CatalogKey, StockTake, Area, Store).
        private static void ComboFooterB2_Test1_WarehouseCombos(UserSession admin, UserSession viewOnly)
        {
            var failures = new List<string>();
            int checkedCount = 0;

            CheckWarehouseCombosForSession(admin, true, true, true, failures, ref checkedCount);
            CheckWarehouseCombosForSession(viewOnly, false, true, false, failures, ref checkedCount);

            Check("ComboFooterB2 (a) Tiêu chí 5,6&10: 6 combo Kho hàng (Purchase/StockDoc/StockTake/Area/Store) đủ CatalogLink, quyền, tập Id & cùng CatalogKey",
                failures.Count == 0,
                FormatB1Detail(failures, checkedCount));
        }

        private static void CheckWarehouseCombosForSession(
            UserSession session,
            bool expectAdd,
            bool expectView,
            bool checkIds,
            List<string> failures,
            ref int checkedCount)
        {
            AppSession.Current = session;
            string tag = expectAdd ? "adm" : "ro";

            using (var dlg = new PurchaseEditDialog(session, null) { SuppressPopup = true })
            {
                ShowDialogOffscreen(dlg);
                try
                {
                    VerifyComboLink(dlg.WarehouseComboForTest, CatalogKeys.Warehouse, expectAdd, expectView, checkIds, failures, "Purchase.Wh." + tag);
                    checkedCount++;
                }
                finally { dlg.Close(); }
            }

            using (var dlg = new StockDocumentEditDialog(session, StockDocumentKind.Transfer, null) { SuppressPopup = true })
            {
                ShowDialogOffscreen(dlg);
                try
                {
                    VerifyComboLink(dlg.SourceWarehouseComboForTest, CatalogKeys.Warehouse, expectAdd, expectView, checkIds, failures, "StockDoc.SrcWh." + tag);
                    VerifyComboLink(dlg.DestWarehouseComboForTest, CatalogKeys.Warehouse, expectAdd, expectView, checkIds, failures, "StockDoc.DstWh." + tag);
                    string k1 = dlg.SourceWarehouseComboForTest.CatalogLink == null ? "" : dlg.SourceWarehouseComboForTest.CatalogLink.CatalogKey;
                    string k2 = dlg.DestWarehouseComboForTest.CatalogLink == null ? "" : dlg.DestWarehouseComboForTest.CatalogLink.CatalogKey;
                    if (!string.Equals(k1, k2, StringComparison.OrdinalIgnoreCase) || string.IsNullOrEmpty(k1))
                        failures.Add("StockDoc.WhSameKey." + tag);
                    checkedCount += 2;
                }
                finally { dlg.Close(); }
            }

            using (var dlg = new StockTakeEditDialog(session, null) { SuppressPopup = true })
            {
                ShowDialogOffscreen(dlg);
                try
                {
                    VerifyComboLink(dlg.WarehouseComboForTest, CatalogKeys.Warehouse, expectAdd, expectView, checkIds, failures, "StockTake.Wh." + tag);
                    checkedCount++;
                }
                finally { dlg.Close(); }
            }

            using (var dlg = new AreaEditDialog(session, null, null) { SuppressPopup = true })
            {
                ShowDialogOffscreen(dlg);
                try
                {
                    VerifyComboLink(dlg.WarehouseComboForTest, CatalogKeys.Warehouse, expectAdd, expectView, checkIds, failures, "Area.Wh." + tag);
                    if (dlg.IconComboForTest.CatalogLink != null)
                        failures.Add("Area.IconMustBeNull." + tag);
                    if (dlg.TemplateComboForTest.CatalogLink != null)
                        failures.Add("Area.TemplateMustBeNull." + tag);
                    checkedCount++;
                }
                finally { dlg.Close(); }
            }

            using (var dlg = new StoreEditDialog(session, null) { SuppressPopup = true })
            {
                ShowDialogOffscreen(dlg);
                try
                {
                    VerifyComboLink(dlg.WarehouseComboForTest, CatalogKeys.Warehouse, expectAdd, expectView, checkIds, failures, "Store.Wh." + tag);
                    if (dlg.TemplateComboForTest.CatalogLink != null)
                        failures.Add("Store.TemplateMustBeNull." + tag);
                    checkedCount++;
                }
                finally { dlg.Close(); }
            }
        }

        // Nhóm b, c, d, e: Cửa hàng (2), Khu vực (1), Phòng/Bàn (1), Ca làm việc (1); bỏ qua combo ?.
        private static void ComboFooterB2_Test2_StoreAreaRoomShiftCombos(UserSession admin, UserSession viewOnly)
        {
            var failures = new List<string>();
            int checkedCount = 0;

            CheckStoreAreaRoomShiftForSession(admin, true, true, true, failures, ref checkedCount);
            CheckStoreAreaRoomShiftForSession(viewOnly, false, true, false, failures, ref checkedCount);

            Check("ComboFooterB2 (b-e) Tiêu chí 5,9&10: 5 combo Cửa hàng/Khu vực/Phòng/Ca đủ CatalogLink, quyền, tập Id & bỏ qua mục ?",
                failures.Count == 0,
                FormatB1Detail(failures, checkedCount));
        }

        private static void CheckStoreAreaRoomShiftForSession(
            UserSession session,
            bool expectAdd,
            bool expectView,
            bool checkIds,
            List<string> failures,
            ref int checkedCount)
        {
            AppSession.Current = session;
            string tag = expectAdd ? "adm" : "ro";

            using (var dlg = new WarehouseEditDialog(session, null) { SuppressPopup = true })
            {
                ShowDialogOffscreen(dlg);
                try
                {
                    VerifyComboLink(dlg.StoreComboForTest, CatalogKeys.Store, expectAdd, expectView, checkIds, failures, "Warehouse.Store." + tag);
                    checkedCount++;
                }
                finally { dlg.Close(); }
            }

            using (var dlg = new CustomerDebtCollectDialog(session, BuildComboB2SampleCustomer()) { SuppressPopup = true })
            {
                ShowDialogOffscreen(dlg);
                try
                {
                    VerifyComboLink(dlg.StoreComboForTest, CatalogKeys.Store, expectAdd, expectView, checkIds, failures, "DebtCollect.Store." + tag);
                    checkedCount++;
                }
                finally { dlg.Close(); }
            }

            using (var dlg = new RoomEditDialog(session, null, null, null))
            {
                ShowDialogOffscreen(dlg);
                try
                {
                    VerifyComboLink(dlg.AreaComboForTest, CatalogKeys.Area, expectAdd, expectView, checkIds, failures, "Room.Area." + tag);
                    if (dlg.GroupComboForTest.CatalogLink != null)
                        failures.Add("Room.GroupMustBeNull." + tag);
                    // Loại phòng có Thêm/Tải/Danh mục từ patch danh-muc-loai-phong (15/12).
                    if (dlg.TypeComboForTest.CatalogLink == null)
                        failures.Add("Room.TypeMustHaveLink." + tag);
                    if (dlg.PriceListComboForTest.CatalogLink != null)
                        failures.Add("Room.PriceListMustBeNull." + tag);
                    checkedCount++;
                }
                finally { dlg.Close(); }
            }

            using (var dlg = new RepairNoticeEditDialog(session) { SuppressPopup = true })
            {
                ShowDialogOffscreen(dlg);
                try
                {
                    VerifyComboLink(dlg.RoomComboForTest, CatalogKeys.Room, expectAdd, expectView, checkIds, failures, "Repair.Room." + tag);
                    if (dlg.RoomTypeComboForTest.CatalogLink == null)
                        failures.Add("Repair.RoomTypeMustHaveLink." + tag);
                    checkedCount++;
                }
                finally { dlg.Close(); }
            }

            using (var dlg = new EmployeeEditDialog(session, null) { SuppressPopup = true })
            {
                ShowDialogOffscreen(dlg);
                try
                {
                    VerifyComboLink(dlg.ShiftComboForTest, CatalogKeys.Shift, expectAdd, expectView, checkIds, failures, "Employee.Shift." + tag);
                    checkedCount++;
                }
                finally { dlg.Close(); }
            }
        }

        // Nhóm f, g, h: Tài khoản ngân hàng (4), Lý do thu chi (2), Phương thức đặt phòng (1); bỏ qua BookingEdit._purpose (?).
        private static void ComboFooterB2_Test3_BankReasonBookingMethodCombos(UserSession admin, UserSession viewOnly)
        {
            var failures = new List<string>();
            int checkedCount = 0;

            CheckBankReasonMethodForSession(admin, true, true, true, failures, ref checkedCount);
            CheckBankReasonMethodForSession(viewOnly, false, true, false, failures, ref checkedCount);

            Check("ComboFooterB2 (f-h) Tiêu chí 5,9&10: 7 combo Ngân hàng/Lý do thu chi/Phương thức đặt đủ CatalogLink, quyền, tập Id & bỏ qua _purpose",
                failures.Count == 0,
                FormatB1Detail(failures, checkedCount));
        }

        private static void CheckBankReasonMethodForSession(
            UserSession session,
            bool expectAdd,
            bool expectView,
            bool checkIds,
            List<string> failures,
            ref int checkedCount)
        {
            AppSession.Current = session;
            string tag = expectAdd ? "adm" : "ro";

            var tblSvc = new TableService(session);
            PaymentDialogContext payCtx = BuildComboB2PaymentContext(tblSvc);
            using (var dlg = new PaymentDialog(tblSvc, session, payCtx) { SuppressPopup = true })
            {
                ShowDialogOffscreen(dlg);
                try
                {
                    VerifyComboLink(dlg.BankComboForTest, CatalogKeys.BankAccount, expectAdd, expectView, checkIds, failures, "Payment.Bank." + tag);
                    checkedCount++;
                }
                finally { dlg.Close(); }
            }

            using (var dlg = new CustomerDebtCollectDialog(session, BuildComboB2SampleCustomer()) { SuppressPopup = true })
            {
                ShowDialogOffscreen(dlg);
                try
                {
                    VerifyComboLink(dlg.BankComboForTest, CatalogKeys.BankAccount, expectAdd, expectView, checkIds, failures, "DebtCollect.Bank." + tag);
                    VerifyComboLink(dlg.ReasonComboForTest, CatalogKeys.CashReason, expectAdd, expectView, checkIds, failures, "DebtCollect.Reason." + tag);
                    checkedCount += 2;
                }
                finally { dlg.Close(); }
            }

            using (var dlg = new RefundDepositDialog(tblSvc, BuildComboB2RefundPayment(), tblSvc.LoadBankAccounts()) { SuppressPopup = true })
            {
                ShowDialogOffscreen(dlg);
                try
                {
                    VerifyComboLink(dlg.BankComboForTest, CatalogKeys.BankAccount, expectAdd, expectView, checkIds, failures, "Refund.Bank." + tag);
                    VerifyComboLink(dlg.ReasonComboForTest, CatalogKeys.CashReason, expectAdd, expectView, checkIds, failures, "Refund.Reason." + tag);
                    checkedCount += 2;
                }
                finally { dlg.Close(); }
            }

            using (var dlg = new PurchaseEditDialog(session, null) { SuppressPopup = true })
            {
                ShowDialogOffscreen(dlg);
                try
                {
                    VerifyComboLink(dlg.BankAccountComboForTest, CatalogKeys.BankAccount, expectAdd, expectView, checkIds, failures, "Purchase.Bank." + tag);
                    checkedCount++;
                }
                finally { dlg.Close(); }
            }

            using (var dlg = new BookingEditDialog(session, null, null) { SuppressPopup = true })
            {
                ShowDialogOffscreen(dlg);
                try
                {
                    VerifyComboLink(dlg.MethodComboForTest, CatalogKeys.BookingMethod, expectAdd, expectView, checkIds, failures, "Booking.Method." + tag);
                    // Mục đích đặt có Thêm/Tải/Danh mục từ patch muc-dich-dat-danh-muc (15/12).
                    if (dlg.PurposeComboForTest.CatalogLink == null)
                        failures.Add("Booking.PurposeMustHaveLink." + tag);
                    checkedCount++;
                }
                finally { dlg.Close(); }
            }
        }
    }
}
