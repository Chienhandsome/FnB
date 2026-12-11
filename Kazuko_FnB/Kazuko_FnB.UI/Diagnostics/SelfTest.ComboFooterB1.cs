using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows.Forms;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.UI.Controls;
using Kazuko_FnB.UI.Dialogs;

namespace Kazuko_FnB.UI.Diagnostics
{
    /// <summary>
    /// Selftest Đợt B Cụm 1 — gắn <see cref="LookupCatalogLink"/> cho 21 combo thuộc 6 nhóm danh mục:
    /// Khách hàng, Nhóm khách hàng, Nhân viên, Nhà cung cấp, Thẻ trả trước, Nhóm NCC/voucher/thẻ/wifi
    /// (docs/specs/combo-chan-them-tai-danh-muc/anh-xa-combo.md, cột Chắc? = C).
    /// </summary>
    public static partial class SelfTest
    {
        private static void ComboFooterB1Tests(string db)
        {
            UserSession savedSession = AppSession.Current;
            try
            {
                UserSession adminSession = CreateComboB1AdminSession(db);
                UserSession viewOnlySession = CreateComboB1ViewOnlySession(db);

                ComboFooterB1_Test1_CustomerCombos(adminSession, viewOnlySession);
                ComboFooterB1_Test2_EmployeeSupplierCardCombos(adminSession, viewOnlySession);
                ComboFooterB1_Test3_GroupCombosAndSkippedQuestionMarks(adminSession, viewOnlySession);
                ComboFooterB1_Test4_RealDbReloadAndCatalogHost(db, adminSession);
            }
            finally
            {
                AppSession.Current = savedSession;
            }
        }

        private static UserSession CreateComboB1AdminSession(string db)
        {
            return new UserSession
            {
                UserId = "selftest_combo_b1",
                UserName = "selftest_combo_b1",
                DisplayName = "Admin Combo B1",
                IsAdmin = true,
                DatabasePath = db,
                Permissions = new FunctionPermissions(true)
            };
        }

        private static UserSession CreateComboB1ViewOnlySession(string db)
        {
            var perms = new FunctionPermissions(false);
            perms.Add("fn_kh", CustomerText.FunctionName, RoleModes.View);
            perms.Add("fn_nv", EmployeeText.FunctionName, RoleModes.View);
            perms.Add("fn_ncc", SupplierText.FunctionName, RoleModes.View);
            perms.Add("fn_the", PrepaidCardText.FunctionName, RoleModes.View);
            perms.Add("fn_vc", GiftVoucherText.FunctionName, RoleModes.View);
            perms.Add("fn_wf", WifiPasswordText.FunctionName, RoleModes.View);
            return new UserSession
            {
                UserId = "selftest_combo_b1_ro",
                UserName = "selftest_combo_b1_ro",
                DisplayName = "ViewOnly Combo B1",
                IsAdmin = false,
                DatabasePath = db,
                Permissions = perms
            };
        }

        private static PaymentDialogContext BuildComboB1PaymentContext(TableService svc)
        {
            return new PaymentDialogContext
            {
                Ok = true,
                PrimaryBillId = "selftest_bill_b1",
                PrimaryTableId = "selftest_table_b1",
                TotalBills = 100000m,
                Customers = svc.LoadCustomers(),
                BankAccounts = new List<LookupItem>(),
                Employees = svc.LoadEmployees(),
                IsEditPaidBill = true,
                ExistingPayment = new ExistingPaymentSnapshot { EmployeeId = "selftest_emp_flag" }
            };
        }

        private static void VerifyComboLink(
            LookupCombo combo,
            string expectedKey,
            bool expectCanAdd,
            bool expectCanView,
            bool checkLoadedIds,
            List<string> failures,
            string label)
        {
            if (combo == null)
            {
                failures.Add(label + ":combo=null");
                return;
            }
            LookupCatalogLink lnk = combo.CatalogLink;
            if (lnk == null)
            {
                failures.Add(label + ":link=null");
                return;
            }
            if (string.IsNullOrWhiteSpace(lnk.CatalogName))
                failures.Add(label + ":nameEmpty");
            if (!string.Equals(lnk.CatalogKey, expectedKey, StringComparison.OrdinalIgnoreCase))
                failures.Add(label + ":key=" + (lnk.CatalogKey ?? "null"));
            if (lnk.LoadItems == null)
                failures.Add(label + ":loadNull");
            if (lnk.OpenAdd == null)
                failures.Add(label + ":addNull");
            if (lnk.OpenCatalog == null)
                failures.Add(label + ":catNull");
            if (lnk.ResolveCanAdd() != expectCanAdd)
                failures.Add(label + ":canAdd=" + lnk.ResolveCanAdd());
            if (lnk.ResolveCanView() != expectCanView)
                failures.Add(label + ":canView=" + lnk.ResolveCanView());

            if (checkLoadedIds && lnk.LoadItems != null)
            {
                IList<LookupItem> loaded = lnk.LoadItems() ?? new List<LookupItem>();
                if (!SameLookupIdSet(combo, loaded))
                    failures.Add(label + ":idsMismatch(combo=" + combo.Items.Count + ",loaded=" + loaded.Count + ")");
            }
        }

        private static bool SameLookupIdSet(LookupCombo combo, IList<LookupItem> loaded)
        {
            var comboIds = new HashSet<string>(StringComparer.Ordinal);
            foreach (object obj in combo.Items)
            {
                var item = obj as LookupItem;
                comboIds.Add(item == null ? "" : (item.Id ?? ""));
            }
            var loadedIds = new HashSet<string>(StringComparer.Ordinal);
            foreach (LookupItem item in loaded)
                loadedIds.Add(item == null ? "" : (item.Id ?? ""));
            return comboIds.SetEquals(loadedIds);
        }

        private static string FormatB1Detail(List<string> failures, int checkedCount)
        {
            if (failures.Count == 0)
                return "checked=" + checkedCount;
            return "fail(" + failures.Count + "): " + string.Join("; ", failures.ToArray()).Replace("\r", " ").Replace("\n", " ");
        }

        // Nhóm a: 6 combo Khách hàng (BookingEdit, LoyaltyPoint, QuoteEdit, Payment, SalesManage, ServiceOrder).
        private static void ComboFooterB1_Test1_CustomerCombos(UserSession admin, UserSession viewOnly)
        {
            var failures = new List<string>();
            int checkedCount = 0;

            CheckCustomerCombosForSession(admin, true, true, true, failures, ref checkedCount);
            CheckCustomerCombosForSession(viewOnly, false, true, false, failures, ref checkedCount);

            Check("ComboFooterB1 (a) Tiêu chí 5&10: 6 combo Khách hàng (Booking/Loyalty/Quote/Payment/SalesManage/ServiceOrder) đủ CatalogLink, quyền & tập Id khớp",
                failures.Count == 0,
                FormatB1Detail(failures, checkedCount));
        }

        private static void CheckCustomerCombosForSession(
            UserSession session,
            bool expectAdd,
            bool expectView,
            bool checkIds,
            List<string> failures,
            ref int checkedCount)
        {
            AppSession.Current = session;
            string tag = expectAdd ? "adm" : "ro";

            using (var dlg = new BookingEditDialog(session, null, null) { SuppressPopup = true })
            {
                ShowDialogOffscreen(dlg);
                try
                {
                    VerifyComboLink(dlg.CustomerComboForTest, CatalogKeys.Customer, expectAdd, expectView, checkIds, failures, "Booking." + tag);
                    checkedCount++;
                }
                finally { dlg.Close(); }
            }

            using (var dlg = new LoyaltyPointDialog(session, null, null, false) { SuppressPopup = true })
            {
                ShowDialogOffscreen(dlg);
                try
                {
                    VerifyComboLink(dlg.CustomerComboForTest, CatalogKeys.Customer, expectAdd, expectView, checkIds, failures, "Loyalty." + tag);
                    checkedCount++;
                }
                finally { dlg.Close(); }
            }

            using (var dlg = new QuoteEditDialog(session, null, null) { SuppressPopup = true })
            {
                ShowDialogOffscreen(dlg);
                try
                {
                    VerifyComboLink(dlg.CustomerComboForTest, CatalogKeys.Customer, expectAdd, expectView, checkIds, failures, "Quote." + tag);
                    checkedCount++;
                }
                finally { dlg.Close(); }
            }

            var tblSvc = new TableService(session);
            PaymentDialogContext payCtx = BuildComboB1PaymentContext(tblSvc);
            using (var dlg = new PaymentDialog(tblSvc, session, payCtx) { SuppressPopup = true })
            {
                ShowDialogOffscreen(dlg);
                try
                {
                    VerifyComboLink(dlg.CustomerComboForTest, CatalogKeys.Customer, expectAdd, expectView, checkIds, failures, "Payment.Cust." + tag);
                    checkedCount++;
                }
                finally { dlg.Close(); }
            }

            using (Form host = CreateOffscreenHostForm(1180, 700))
            using (var view = new SalesManageView(session, BillManageMode.Manage) { Dock = DockStyle.Fill, SuppressPopup = true })
            {
                host.Controls.Add(view);
                ShowDialogOffscreen(host);
                try
                {
                    VerifyComboLink(view.CustomerComboForTest, CatalogKeys.Customer, expectAdd, expectView, checkIds, failures, "SalesManage." + tag);
                    checkedCount++;
                }
                finally { host.Close(); }
            }

            using (Form host = CreateOffscreenHostForm(1180, 700))
            using (var view = new ServiceOrderView(session) { Dock = DockStyle.Fill, SuppressPopup = true })
            {
                host.Controls.Add(view);
                ShowDialogOffscreen(host);
                try
                {
                    VerifyComboLink(view.CustomerComboForTest, CatalogKeys.Customer, expectAdd, expectView, checkIds, failures, "ServiceOrder." + tag);
                    checkedCount++;
                }
                finally { host.Close(); }
            }
        }

        // Nhóm b, c, d, e: Nhóm KH, Nhân viên (7 combo), NCC (2 combo), Thẻ trả trước; cùng CatalogKey ở StockDocumentEditDialog.
        private static void ComboFooterB1_Test2_EmployeeSupplierCardCombos(UserSession admin, UserSession viewOnly)
        {
            var failures = new List<string>();
            int checkedCount = 0;

            CheckCoreEntityCombosForSession(admin, true, true, true, failures, ref checkedCount);
            CheckCoreEntityCombosForSession(viewOnly, false, true, false, failures, ref checkedCount);

            Check("ComboFooterB1 (b-e) Tiêu chí 5,6&10: Nhóm KH, 7 combo Nhân viên, 2 combo NCC, Thẻ trả trước đủ CatalogLink, quyền, tập Id & cùng CatalogKey",
                failures.Count == 0,
                FormatB1Detail(failures, checkedCount));
        }

        private static void CheckCoreEntityCombosForSession(
            UserSession session,
            bool expectAdd,
            bool expectView,
            bool checkIds,
            List<string> failures,
            ref int checkedCount)
        {
            AppSession.Current = session;
            string tag = expectAdd ? "adm" : "ro";

            using (var dlg = new CustomerEditDialog(session, null, null) { SuppressPopup = true })
            {
                ShowDialogOffscreen(dlg);
                try
                {
                    VerifyComboLink(dlg.GroupComboForTest, CatalogKeys.CustomerGroup, expectAdd, expectView, checkIds, failures, "CustEdit.Group." + tag);
                    VerifyComboLink(dlg.EmployeeComboForTest, CatalogKeys.Employee, expectAdd, expectView, checkIds, failures, "CustEdit.Emp." + tag);
                    VerifyComboLink(dlg.PrepaidCardComboForTest, CatalogKeys.PrepaidCard, expectAdd, expectView, checkIds, failures, "CustEdit.Card." + tag);
                    if (dlg.ProvinceComboForTest.CatalogLink == null)
                        failures.Add("CustEdit.ProvinceLinkMissing." + tag);
                    checkedCount += 3;
                }
                finally { dlg.Close(); }
            }

            var tblSvc = new TableService(session);
            PaymentDialogContext payCtx = BuildComboB1PaymentContext(tblSvc);
            using (var dlg = new PaymentDialog(tblSvc, session, payCtx) { SuppressPopup = true })
            {
                ShowDialogOffscreen(dlg);
                try
                {
                    VerifyComboLink(dlg.EmployeeComboForTest, CatalogKeys.Employee, expectAdd, expectView, checkIds, failures, "Payment.Emp." + tag);
                    checkedCount++;
                }
                finally { dlg.Close(); }
            }

            using (var dlg = new PurchaseEditDialog(session, null) { SuppressPopup = true })
            {
                ShowDialogOffscreen(dlg);
                try
                {
                    VerifyComboLink(dlg.SupplierComboForTest, CatalogKeys.Supplier, expectAdd, expectView, checkIds, failures, "Purchase.Sup." + tag);
                    VerifyComboLink(dlg.EmployeeComboForTest, CatalogKeys.Employee, expectAdd, expectView, checkIds, failures, "Purchase.Emp." + tag);
                    checkedCount += 2;
                }
                finally { dlg.Close(); }
            }

            using (var dlg = new RepairNoticeEditDialog(session) { SuppressPopup = true })
            {
                ShowDialogOffscreen(dlg);
                try
                {
                    VerifyComboLink(dlg.EmployeeComboForTest, CatalogKeys.Employee, expectAdd, expectView, checkIds, failures, "Repair.Emp." + tag);
                    checkedCount++;
                }
                finally { dlg.Close(); }
            }

            using (var dlg = new RewardPenaltyEditDialog(session) { SuppressPopup = true })
            {
                ShowDialogOffscreen(dlg);
                try
                {
                    VerifyComboLink(dlg.EmployeeComboForTest, CatalogKeys.Employee, expectAdd, expectView, checkIds, failures, "Reward.Emp." + tag);
                    checkedCount++;
                }
                finally { dlg.Close(); }
            }

            using (var dlg = new StockDocumentEditDialog(session, StockDocumentKind.Export, null) { SuppressPopup = true })
            {
                ShowDialogOffscreen(dlg);
                try
                {
                    VerifyComboLink(dlg.SupplierComboForTest, CatalogKeys.Supplier, expectAdd, expectView, checkIds, failures, "StockDoc.Sup." + tag);
                    VerifyComboLink(dlg.ExportEmployeeComboForTest, CatalogKeys.Employee, expectAdd, expectView, checkIds, failures, "StockDoc.ExpEmp." + tag);
                    VerifyComboLink(dlg.ImportEmployeeComboForTest, CatalogKeys.Employee, expectAdd, expectView, checkIds, failures, "StockDoc.ImpEmp." + tag);
                    string k1 = dlg.ExportEmployeeComboForTest.CatalogLink == null ? "" : dlg.ExportEmployeeComboForTest.CatalogLink.CatalogKey;
                    string k2 = dlg.ImportEmployeeComboForTest.CatalogLink == null ? "" : dlg.ImportEmployeeComboForTest.CatalogLink.CatalogKey;
                    if (!string.Equals(k1, k2, StringComparison.OrdinalIgnoreCase) || string.IsNullOrEmpty(k1))
                        failures.Add("StockDoc.EmpSameKey." + tag);
                    checkedCount += 3;
                }
                finally { dlg.Close(); }
            }
        }

        // Nhóm f: 4 combo nhóm (NCC, Voucher, Thẻ trả trước, Wifi) & không gắn GiftVoucherEditDialog._partner (mục ?).
        private static void ComboFooterB1_Test3_GroupCombosAndSkippedQuestionMarks(UserSession admin, UserSession viewOnly)
        {
            var failures = new List<string>();
            int checkedCount = 0;

            CheckGroupCombosForSession(admin, true, true, true, failures, ref checkedCount);
            CheckGroupCombosForSession(viewOnly, false, true, false, failures, ref checkedCount);

            Check("ComboFooterB1 (f) Tiêu chí 5,9&10: 4 combo Nhóm (NCC/Voucher/Thẻ/Wifi) đủ CatalogLink & quyền; không gắn GiftVoucher._partner",
                failures.Count == 0,
                FormatB1Detail(failures, checkedCount));
        }

        private static void CheckGroupCombosForSession(
            UserSession session,
            bool expectAdd,
            bool expectView,
            bool checkIds,
            List<string> failures,
            ref int checkedCount)
        {
            AppSession.Current = session;
            string tag = expectAdd ? "adm" : "ro";

            using (var dlg = new SupplierEditDialog(session, null, null) { SuppressPopup = true })
            {
                ShowDialogOffscreen(dlg);
                try
                {
                    VerifyComboLink(dlg.GroupComboForTest, CatalogKeys.SupplierGroup, expectAdd, expectView, checkIds, failures, "Supplier.Group." + tag);
                    checkedCount++;
                }
                finally { dlg.Close(); }
            }

            using (var dlg = new GiftVoucherEditDialog(session, null, null) { SuppressPopup = true })
            {
                ShowDialogOffscreen(dlg);
                try
                {
                    VerifyComboLink(dlg.GroupComboForTest, CatalogKeys.GiftVoucherGroup, expectAdd, expectView, checkIds, failures, "Voucher.Group." + tag);
                    if (dlg.PartnerComboForTest.CatalogLink != null)
                        failures.Add("Voucher.PartnerMustBeNull." + tag);
                    checkedCount++;
                }
                finally { dlg.Close(); }
            }

            using (var dlg = new PrepaidCardEditDialog(session, null, null) { SuppressPopup = true })
            {
                ShowDialogOffscreen(dlg);
                try
                {
                    VerifyComboLink(dlg.GroupComboForTest, CatalogKeys.PrepaidCardGroup, expectAdd, expectView, checkIds, failures, "Card.Group." + tag);
                    checkedCount++;
                }
                finally { dlg.Close(); }
            }

            using (var dlg = new WifiPasswordEditDialog(session, null, null) { SuppressPopup = true })
            {
                ShowDialogOffscreen(dlg);
                try
                {
                    VerifyComboLink(dlg.GroupComboForTest, CatalogKeys.WifiGroup, expectAdd, expectView, checkIds, failures, "Wifi.Group." + tag);
                    checkedCount++;
                }
                finally { dlg.Close(); }
            }
        }
    }
}
