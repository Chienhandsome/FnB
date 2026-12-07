using System;
using System.Collections.Generic;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.UI.Controls;
using Kazuko_FnB.UI.Dialogs;

namespace Kazuko_FnB.UI.Diagnostics
{
    /// <summary>
    /// Selftest bổ sung 07/12: 6 ô chọn của phiếu thu/chi (<see cref="PhieuThuDialog"/>) có thanh chân
    /// Thêm / Tải / Danh mục (anh-xa-combo.md: Nhân viên, Khách hàng, Nhà cung cấp, Cửa hàng, Tài khoản ngân hàng, Lý do thu chi).
    /// </summary>
    public static partial class SelfTest
    {
        private static void ComboFooterB4Tests(string db)
        {
            UserSession saved = AppSession.Current;
            try
            {
                UserSession admin = CreateComboB4Session(db, true);
                UserSession viewOnly = CreateComboB4Session(db, false);
                ComboFooterB4_Test1_VoucherCombos(admin, VoucherKind.Income, true, "adm-thu");
                ComboFooterB4_Test1_VoucherCombos(admin, VoucherKind.Expense, true, "adm-chi");
                ComboFooterB4_Test1_VoucherCombos(viewOnly, VoucherKind.Income, false, "ro-thu");
                ComboFooterB4_Test2_ReasonFollowsKind(db, admin);
            }
            finally
            {
                AppSession.Current = saved;
            }
        }

        private static UserSession CreateComboB4Session(string db, bool admin)
        {
            var perms = new FunctionPermissions(admin);
            if (!admin)
            {
                perms.Add("fn_nv", EmployeeText.FunctionName, RoleModes.View);
                perms.Add("fn_kh", CustomerText.FunctionName, RoleModes.View);
                perms.Add("fn_ncc", SupplierText.FunctionName, RoleModes.View);
                perms.Add("fn_ch", StoreText.FunctionName, RoleModes.View);
                perms.Add("fn_tknh", VoucherConstants.FunctionBankAccountCatalog, RoleModes.View);
                perms.Add("fn_ldtc", VoucherConstants.FunctionReasonCatalog, RoleModes.View);
            }
            return new UserSession
            {
                UserId = admin ? "selftest_combo_b4" : "selftest_combo_b4_ro",
                UserName = admin ? "selftest_combo_b4" : "selftest_combo_b4_ro",
                DisplayName = admin ? "Admin Combo B4" : "ViewOnly Combo B4",
                IsAdmin = admin,
                DatabasePath = db,
                Permissions = perms
            };
        }

        // Tiêu chí 5, 6 & 10: đủ 6 CatalogLink đúng khóa danh mục, nút Thêm/Danh mục theo quyền,
        // LoadItems (nút Tải) trả đúng tập Id đang đổ vào combo lúc mở hộp.
        private static void ComboFooterB4_Test1_VoucherCombos(UserSession session, VoucherKind kind, bool expectAdd, string tag)
        {
            AppSession.Current = session;
            var failures = new List<string>();
            int checkedCount = 0;
            try
            {
                using (var dlg = new PhieuThuDialog(session, kind))
                {
                    ShowDialogOffscreen(dlg);
                    try
                    {
                        VerifyComboLink(dlg.EmployeeComboForTest, CatalogKeys.Employee, expectAdd, true, true, failures, "PT.Employee." + tag);
                        VerifyComboLink(dlg.CustomerComboForTest, CatalogKeys.Customer, expectAdd, true, true, failures, "PT.Customer." + tag);
                        VerifyComboLink(dlg.SupplierComboForTest, CatalogKeys.Supplier, expectAdd, true, true, failures, "PT.Supplier." + tag);
                        VerifyComboLink(dlg.BankComboForTest, CatalogKeys.BankAccount, expectAdd, true, true, failures, "PT.Bank." + tag);
                        VerifyComboLink(dlg.StoreComboForTest, CatalogKeys.Store, expectAdd, true, true, failures, "PT.Store." + tag);
                        VerifyComboLink(dlg.ReasonComboForTest, CatalogKeys.CashReason, expectAdd, true, true, failures, "PT.Reason." + tag);
                        checkedCount += 6;
                    }
                    finally { dlg.Close(); }
                }
            }
            catch (Exception ex)
            {
                failures.Add("exception:" + ex.Message);
            }
            Check("ComboFooterB4 (" + tag + ") Tiêu chí 5,6&10: 6 combo phiếu thu/chi (NV/KH/NCC/Ngân hàng/Cửa hàng/Lý do) đủ CatalogLink, quyền, tập Id",
                failures.Count == 0,
                FormatB1Detail(failures, checkedCount));
        }

        // Nút Tải của ô Lý do nạp đúng danh sách theo loại phiếu: phiếu thu = lý do thu, phiếu chi = lý do chi.
        private static void ComboFooterB4_Test2_ReasonFollowsKind(string db, UserSession admin)
        {
            AppSession.Current = admin;
            var failures = new List<string>();
            try
            {
                var repo = new FormRepository(db);
                CheckReasonReload(admin, VoucherKind.Income, repo.LoadIncomeReasons(), failures, "thu");
                CheckReasonReload(admin, VoucherKind.Expense, repo.LoadExpenseReasons(), failures, "chi");
            }
            catch (Exception ex)
            {
                failures.Add("exception:" + ex.Message);
            }
            Check("ComboFooterB4 (lý do) Tải ở ô Lý do: phiếu thu nạp lý do thu, phiếu chi nạp lý do chi",
                failures.Count == 0,
                FormatB1Detail(failures, 2));
        }

        private static void CheckReasonReload(UserSession session, VoucherKind kind, IList<LookupItem> expected, List<string> failures, string tag)
        {
            using (var dlg = new PhieuThuDialog(session, kind))
            {
                ShowDialogOffscreen(dlg);
                try
                {
                    LookupCatalogLink lnk = dlg.ReasonComboForTest.CatalogLink;
                    if (lnk == null || lnk.LoadItems == null)
                    {
                        failures.Add(tag + ":link=null");
                        return;
                    }
                    IList<LookupItem> reloaded = lnk.LoadItems() ?? new List<LookupItem>();
                    if (!SameLookupIdSet(dlg.ReasonComboForTest, expected))
                        failures.Add(tag + ":comboVsRepo(combo=" + dlg.ReasonComboForTest.Items.Count + ",repo=" + expected.Count + ")");
                    if (!SameLookupIdSet(dlg.ReasonComboForTest, reloaded))
                        failures.Add(tag + ":comboVsReload(reload=" + reloaded.Count + ")");
                }
                finally { dlg.Close(); }
            }
        }
    }
}
