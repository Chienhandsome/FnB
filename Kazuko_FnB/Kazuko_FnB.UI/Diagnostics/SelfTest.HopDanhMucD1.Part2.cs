using System;
using System.Collections.Generic;
using System.Windows.Forms;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Dialogs;

namespace Kazuko_FnB.UI.Diagnostics
{
    /// <summary>
    /// Phần 2 của selftest Đợt 1 (docs/specs/danh-muc-hop-thoai/index.md):
    /// lọc ITEMTYPE 1 &amp; 2 ở hộp danh mục và mọi combo/bộ lọc/báo cáo, phân quyền chỉ xem,
    /// luật chặn xóa lý do hệ thống / TK ngân hàng đang tham chiếu và đổi bảng màu trực tiếp.
    /// </summary>
    public static partial class SelfTest
    {
        // Spec §5 #5: Bỏ qua dòng ITEMTYPE = 1 (thư mục) và 2 (phân cách) ở hộp danh mục và mọi combo/bộ lọc/báo cáo;
        // dòng thường (ITEMTYPE = 0 và ITEMTYPE IS NULL) vẫn hiện đủ.
        private static void HopDanhMucD1_ExcludeFolderAndSeparator(string db, UserSession admin)
        {
            string tag = DbHelper.NewId().Substring(0, 8);
            var catRepo = new CatalogRepository(db);
            var formRepo = new FormRepository(db);
            var cfgRepo = new ConfigRepository(db);
            var sqlRepRepo = new SqlReportRepository(db);

            string rFolder = DbHelper.NewId(), rSep = DbHelper.NewId(), rChild0 = DbHelper.NewId(), rNull = DbHelper.NewId();
            string bFolder = DbHelper.NewId(), bSep = DbHelper.NewId(), bChild0 = DbHelper.NewId(), bNull = DbHelper.NewId();
            string sFolder = DbHelper.NewId(), sSep = DbHelper.NewId(), sChild0 = DbHelper.NewId(), sNull = DbHelper.NewId();

            try
            {
                DateTime now = DbHelper.Now();
                bool rHasParent = DbHelper.Read(db, c => EmployeeRepository.ColumnExistsIn(c, null, CashReasonRepository.TableName, "PARENTID"));
                bool bHasParent = DbHelper.Read(db, c => EmployeeRepository.ColumnExistsIn(c, null, BankAccountRepository.TableName, "PARENTID"));
                bool sHasParent = DbHelper.Read(db, c => EmployeeRepository.ColumnExistsIn(c, null, ShiftText.TableName, "PARENTID"));

                BookingExec(db, "INSERT INTO DLYDOTHUCHI (ID, NAME, LALYDOTHU, LOAILYDO, STATUS, ITEMTYPE, USERCREATEDID, TIMECREATED) VALUES (@I, @N, 30, -1, 30, 1, 'selftest_hdmd1', @T)", "@I", rFolder, "@N", "000 TM Lý do " + tag, "@T", now);
                BookingExec(db, "INSERT INTO DLYDOTHUCHI (ID, NAME, LALYDOTHU, LOAILYDO, STATUS, ITEMTYPE, USERCREATEDID, TIMECREATED) VALUES (@I, @N, 0, -1, 30, 2, 'selftest_hdmd1', @T)", "@I", rSep, "@N", "000 --- Lý do " + tag, "@T", now);
                if (rHasParent)
                    BookingExec(db, "INSERT INTO DLYDOTHUCHI (ID, NAME, LALYDOTHU, LOAILYDO, PARENTID, STATUS, ITEMTYPE, USERCREATEDID, TIMECREATED) VALUES (@I, @N, 30, -1, @P, 30, 0, 'selftest_hdmd1', @T)", "@I", rChild0, "@N", "LD Con0 " + tag, "@P", rFolder, "@T", now);
                else
                    BookingExec(db, "INSERT INTO DLYDOTHUCHI (ID, NAME, LALYDOTHU, LOAILYDO, STATUS, ITEMTYPE, USERCREATEDID, TIMECREATED) VALUES (@I, @N, 30, -1, 30, 0, 'selftest_hdmd1', @T)", "@I", rChild0, "@N", "LD Con0 " + tag, "@T", now);
                BookingExec(db, "INSERT INTO DLYDOTHUCHI (ID, NAME, LALYDOTHU, LOAILYDO, STATUS, ITEMTYPE, USERCREATEDID, TIMECREATED) VALUES (@I, @N, 0, 2, 30, NULL, 'selftest_hdmd1', @T)", "@I", rNull, "@N", "LD Null " + tag, "@T", now);

                BookingExec(db, "INSERT INTO DTAIKHOANNGANHANG (ID, NAME, STATUS, ITEMTYPE, USERCREATEDID, TIMECREATED) VALUES (@I, @N, 30, 1, 'selftest_hdmd1', @T)", "@I", bFolder, "@N", "000 TM TK " + tag, "@T", now);
                BookingExec(db, "INSERT INTO DTAIKHOANNGANHANG (ID, NAME, STATUS, ITEMTYPE, USERCREATEDID, TIMECREATED) VALUES (@I, @N, 30, 2, 'selftest_hdmd1', @T)", "@I", bSep, "@N", "000 --- TK " + tag, "@T", now);
                if (bHasParent)
                    BookingExec(db, "INSERT INTO DTAIKHOANNGANHANG (ID, NAME, PARENTID, STATUS, ITEMTYPE, USERCREATEDID, TIMECREATED) VALUES (@I, @N, @P, 30, 0, 'selftest_hdmd1', @T)", "@I", bChild0, "@N", "TK Con0 " + tag, "@P", bFolder, "@T", now);
                else
                    BookingExec(db, "INSERT INTO DTAIKHOANNGANHANG (ID, NAME, STATUS, ITEMTYPE, USERCREATEDID, TIMECREATED) VALUES (@I, @N, 30, 0, 'selftest_hdmd1', @T)", "@I", bChild0, "@N", "TK Con0 " + tag, "@T", now);
                BookingExec(db, "INSERT INTO DTAIKHOANNGANHANG (ID, NAME, STATUS, ITEMTYPE, USERCREATEDID, TIMECREATED) VALUES (@I, @N, 30, NULL, 'selftest_hdmd1', @T)", "@I", bNull, "@N", "TK Null " + tag, "@T", now);

                BookingExec(db, "INSERT INTO DCALAMVIEC (ID, NAME, TILELUONG, STATUS, ITEMTYPE, USERCREATEDID, TIMECREATED) VALUES (@I, @N, 100, 30, 1, 'selftest_hdmd1', @T)", "@I", sFolder, "@N", "000 TM Ca " + tag, "@T", now);
                BookingExec(db, "INSERT INTO DCALAMVIEC (ID, NAME, TILELUONG, STATUS, ITEMTYPE, USERCREATEDID, TIMECREATED) VALUES (@I, @N, 100, 30, 2, 'selftest_hdmd1', @T)", "@I", sSep, "@N", "000 --- Ca " + tag, "@T", now);
                if (sHasParent)
                    BookingExec(db, "INSERT INTO DCALAMVIEC (ID, NAME, TILELUONG, PARENTID, STATUS, ITEMTYPE, USERCREATEDID, TIMECREATED) VALUES (@I, @N, 100, @P, 30, 0, 'selftest_hdmd1', @T)", "@I", sChild0, "@N", "Ca Con0 " + tag, "@P", sFolder, "@T", now);
                else
                    BookingExec(db, "INSERT INTO DCALAMVIEC (ID, NAME, TILELUONG, STATUS, ITEMTYPE, USERCREATEDID, TIMECREATED) VALUES (@I, @N, 100, 30, 0, 'selftest_hdmd1', @T)", "@I", sChild0, "@N", "Ca Con0 " + tag, "@T", now);
                BookingExec(db, "INSERT INTO DCALAMVIEC (ID, NAME, TILELUONG, STATUS, ITEMTYPE, USERCREATEDID, TIMECREATED) VALUES (@I, @N, 100, 30, NULL, 'selftest_hdmd1', @T)", "@I", sNull, "@N", "Ca Null " + tag, "@T", now);

                List<CashReasonRow> rAll = new CashReasonRepository(db).LoadAll();
                bool rRepoOk = !rAll.Exists(x => x.Id == rFolder || x.Id == rSep) && rAll.Exists(x => x.Id == rChild0) && rAll.Exists(x => x.Id == rNull);
                List<LookupItem> rInc = formRepo.LoadIncomeReasons();
                List<LookupItem> rExp = formRepo.LoadExpenseReasons();
                bool rFormOk = !rInc.Exists(x => x.Id == rFolder || x.Id == rSep) && rInc.Exists(x => x.Id == rChild0)
                    && !rExp.Exists(x => x.Id == rFolder || x.Id == rSep) && rExp.Exists(x => x.Id == rNull);
                string rTid = catRepo.FindIdByTable(CashReasonRepository.TableName);
                List<KeyValuePair<string, string>> rCfg = cfgRepo.LoadLookup(rTid, null);
                bool rCfgOk = !rCfg.Exists(x => x.Key == rFolder || x.Key == rSep) && rCfg.Exists(x => x.Key == rChild0) && rCfg.Exists(x => x.Key == rNull);
                bool rUiOk = VerifySimpleCatalogItemTypeUi(new CashReasonCatalogView(admin), rFolder, rSep, rChild0, rNull);

                Check("Hộp danh mục Đ1 (Lý do thu chi) - lọc ITEMTYPE 1,2: loại thư mục/phân cách ở hộp, repo, FormRepository, ConfigRepository; giữ ITEMTYPE 0 và NULL",
                    rRepoOk && rFormOk && rCfgOk && rUiOk,
                    "repo=" + rRepoOk + ", form=" + rFormOk + ", cfg=" + rCfgOk + ", ui=" + rUiOk);

                List<BankAccountRow> bAll = new BankAccountRepository(db).LoadAll();
                bool bRepoOk = !bAll.Exists(x => x.Id == bFolder || x.Id == bSep) && bAll.Exists(x => x.Id == bChild0) && bAll.Exists(x => x.Id == bNull);
                List<LookupItem> bForm = formRepo.LoadAll(BankAccountRepository.TableName);
                bool bFormOk = !bForm.Exists(x => x.Id == bFolder || x.Id == bSep) && bForm.Exists(x => x.Id == bChild0) && bForm.Exists(x => x.Id == bNull);
                List<LookupItem> bPay = new ServicePaymentRepository(db).LoadBankAccounts();
                bool bPayOk = !bPay.Exists(x => x.Id == bFolder || x.Id == bSep) && bPay.Exists(x => x.Id == bChild0) && bPay.Exists(x => x.Id == bNull);
                List<FundAccount> bFund = new FundRepository(db).Load(DateTime.Today).Accounts;
                bool bFundOk = !bFund.Exists(x => x.Id == bFolder || x.Id == bSep) && bFund.Exists(x => x.Id == bChild0) && bFund.Exists(x => x.Id == bNull);
                List<SqlReportLookupItem> bRep = sqlRepRepo.LoadLookupItems(BankAccountRepository.TableName);
                bool bRepOk = !bRep.Exists(x => x.Id == bFolder || x.Id == bSep) && bRep.Exists(x => x.Id == bChild0) && bRep.Exists(x => x.Id == bNull);
                string bTid = catRepo.FindIdByTable(BankAccountRepository.TableName);
                List<KeyValuePair<string, string>> bCfg = cfgRepo.LoadLookup(bTid, null);
                bool bCfgOk = !bCfg.Exists(x => x.Key == bFolder || x.Key == bSep) && bCfg.Exists(x => x.Key == bChild0) && bCfg.Exists(x => x.Key == bNull);
                bool bUiOk = VerifySimpleCatalogItemTypeUi(new BankAccountCatalogView(admin), bFolder, bSep, bChild0, bNull);

                Check("Hộp danh mục Đ1 (Tài khoản ngân hàng) - lọc ITEMTYPE 1,2: loại thư mục/phân cách ở hộp, repo, Form, Payment, Fund, Config, SqlReport; giữ ITEMTYPE 0 và NULL",
                    bRepoOk && bFormOk && bPayOk && bFundOk && bRepOk && bCfgOk && bUiOk,
                    "repo=" + bRepoOk + ", form=" + bFormOk + ", pay=" + bPayOk + ", fund=" + bFundOk + ", rep=" + bRepOk + ", cfg=" + bCfgOk + ", ui=" + bUiOk);

                List<ShiftRow> sAll = new ShiftRepository(db).LoadAll();
                bool sRepoOk = !sAll.Exists(x => x.Id == sFolder || x.Id == sSep) && sAll.Exists(x => x.Id == sChild0) && sAll.Exists(x => x.Id == sNull);
                List<LookupItem> sForm = formRepo.LoadAll(ShiftText.TableName);
                bool sFormOk = !sForm.Exists(x => x.Id == sFolder || x.Id == sSep) && sForm.Exists(x => x.Id == sChild0) && sForm.Exists(x => x.Id == sNull);
                List<LookupItem> sEmp = new EmployeeRepository(db).LoadActiveShifts();
                bool sEmpOk = !sEmp.Exists(x => x.Id == sFolder || x.Id == sSep) && sEmp.Exists(x => x.Id == sChild0) && sEmp.Exists(x => x.Id == sNull);
                List<PayrollShiftInfo> sPay = new PayrollRepository(db).LoadActiveShifts();
                bool sPayOk = !sPay.Exists(x => x.Id == sFolder || x.Id == sSep) && sPay.Exists(x => x.Id == sChild0) && sPay.Exists(x => x.Id == sNull);
                string sTid = catRepo.FindIdByTable(ShiftText.TableName);
                List<KeyValuePair<string, string>> sCfg = cfgRepo.LoadLookup(sTid, null);
                bool sCfgOk = !sCfg.Exists(x => x.Key == sFolder || x.Key == sSep) && sCfg.Exists(x => x.Key == sChild0) && sCfg.Exists(x => x.Key == sNull);
                bool sUiOk = VerifySimpleCatalogItemTypeUi(new ShiftCatalogView(admin), sFolder, sSep, sChild0, sNull);

                Check("Hộp danh mục Đ1 (Ca làm việc) - lọc ITEMTYPE 1,2: loại thư mục/phân cách ở hộp, repo, Form, Employee, Payroll, Config; giữ ITEMTYPE 0 và NULL",
                    sRepoOk && sFormOk && sEmpOk && sPayOk && sCfgOk && sUiOk,
                    "repo=" + sRepoOk + ", form=" + sFormOk + ", emp=" + sEmpOk + ", pay=" + sPayOk + ", cfg=" + sCfgOk + ", ui=" + sUiOk);
            }
            finally
            {
                CleanupRecycleRows(db, CashReasonRepository.TableName, rChild0, rNull, rSep, rFolder);
                CleanupRecycleRows(db, BankAccountRepository.TableName, bChild0, bNull, bSep, bFolder);
                CleanupRecycleRows(db, ShiftText.TableName, sChild0, sNull, sSep, sFolder);
            }
        }

        private static bool VerifySimpleCatalogItemTypeUi(SimpleCatalogView view, string folderId, string sepId, string child0Id, string nullId)
        {
            using (var host = MakeOffscreenHost())
            {
                view.Dock = DockStyle.Fill;
                host.Controls.Add(view);
                host.Show();
                Application.DoEvents();
                try
                {
                    bool badGrid = false, has0Grid = false, hasNullGrid = false;
                    foreach (DataGridViewRow r in view.GridForTest.Rows)
                    {
                        string rid = r.Tag as string;
                        if (rid == folderId || rid == sepId) badGrid = true;
                        if (rid == child0Id) has0Grid = true;
                        if (rid == nullId) hasNullGrid = true;
                    }
                    bool badDef = false, has0Def = false, hasNullDef = false;
                    foreach (object obj in view.DefaultComboForTest.Items)
                    {
                        var li = obj as LookupItem;
                        if (li == null) continue;
                        if (li.Id == folderId || li.Id == sepId) badDef = true;
                        if (li.Id == child0Id) has0Def = true;
                        if (li.Id == nullId) hasNullDef = true;
                    }
                    return !badGrid && has0Grid && hasNullGrid && !badDef && has0Def && hasNullDef;
                }
                finally { host.Close(); }
            }
        }

        // Spec §5 #6, #7: Chỉ xem khóa CRUD/Mặc định và nhấp đôi mở hộp chỉ đọc; chặn xóa lý do hệ thống & TK có tham chiếu; đổi bảng màu trực tiếp.
        private static void HopDanhMucD1_PermissionsRulesAndTheme(string db, UserSession admin)
        {
            string tag = DbHelper.NewId().Substring(0, 8);
            var reasonRepo = new CashReasonRepository(db);
            var bankRepo = new BankAccountRepository(db);
            string sysReasonId = DbHelper.NewId();
            string bankRefId = null;
            string voucherRefId = DbHelper.NewId();

            try
            {
                BookingExec(db,
                    "INSERT INTO DLYDOTHUCHI (ID, NAME, LALYDOTHU, LOAILYDO, STATUS, USERCREATEDID, TIMECREATED) " +
                    "VALUES (@I, @N, 0, 0, 30, 'selftest_hdmd1', @T)",
                    "@I", sysReasonId, "@N", "LD Hệ Thống Đ1 " + tag, "@T", DbHelper.Now());
                bankRefId = bankRepo.Save(new BankAccountRow { Name = "TK Ref Đ1 " + tag }, admin.UserId).SavedId;
                BookingExec(db,
                    "INSERT INTO TTHUCHI (ID, NAME, NGAY, LOAI, THU, CHI, CHUYENKHOAN, DTAIKHOANNGANHANGID, STATUS, USERCREATEDID, TIMECREATED) " +
                    "VALUES (@I, @N, @D, 0, 10000, 0, 30, @B, 30, 'selftest_hdmd1', @T)",
                    "@I", voucherRefId, "@N", "PT-D1-" + tag, "@D", DateTime.Today, "@B", bankRefId, "@T", DbHelper.Now());

                bool sysBlocked = false;
                using (CatalogHostDialog host = CashReasonCatalogView.CreateHostDialog(admin, null))
                {
                    var view = (CashReasonCatalogView)host.ContentViewForTest;
                    view.SuppressPopupForTest = true;
                    ShowDialogOffscreen(host);
                    try
                    {
                        bool sel = view.SelectRowByIdForTest(sysReasonId);
                        view.RemoveButtonForTest.PerformClick();
                        Application.DoEvents();
                        CashReasonRow after = reasonRepo.LoadById(sysReasonId);
                        sysBlocked = sel && after != null && after.Status == 30
                            && !string.IsNullOrEmpty(view.LastMessageForTest);
                    }
                    finally { host.Close(); }
                }

                bool bankRefBlocked = false;
                using (CatalogHostDialog host = BankAccountCatalogView.CreateHostDialog(admin, null))
                {
                    var view = (BankAccountCatalogView)host.ContentViewForTest;
                    view.SuppressPopupForTest = true;
                    ShowDialogOffscreen(host);
                    try
                    {
                        bool sel = view.SelectRowByIdForTest(bankRefId);
                        view.RemoveButtonForTest.PerformClick();
                        Application.DoEvents();
                        string warn = null;
                        using (RecycleBinDialog trash = view.CreateTrashDialogForTest())
                        {
                            trash.SuppressConfirmForTest = true;
                            ShowDialogOffscreen(trash);
                            try
                            {
                                foreach (DataGridViewRow r in trash.GridForTest.Rows)
                                    if (string.Equals(r.Tag as string, bankRefId, StringComparison.Ordinal))
                                    {
                                        trash.GridForTest.CurrentCell = r.Cells[0];
                                        break;
                                    }
                                trash.DeleteButtonForTest.PerformClick();
                                Application.DoEvents();
                                warn = trash.LastErrorForTest ?? view.LastMessageForTest;
                            }
                            finally { trash.Close(); }
                        }
                        bankRefBlocked = sel && bankRepo.LoadById(bankRefId) != null
                            && !string.IsNullOrEmpty(warn) && warn.IndexOf("(1)", StringComparison.Ordinal) >= 0;
                    }
                    finally { host.Close(); }
                }

                bool reasonRoOk = false, bankRoOk = false;
                var roPerms = new FunctionPermissions(false);
                roPerms.Add("fn_ld", VoucherConstants.FunctionReasonCatalog, RoleModes.View);
                roPerms.Add("fn_tk", VoucherConstants.FunctionBankAccountCatalog, RoleModes.View);
                var roSess = new UserSession { UserId = "u_d1_ro", IsAdmin = false, DatabasePath = db, Permissions = roPerms };

                using (var host = MakeOffscreenHost())
                {
                    var view = new CashReasonCatalogView(roSess) { Dock = DockStyle.Fill };
                    host.Controls.Add(view);
                    host.Show();
                    Application.DoEvents();
                    view.EditDialogOpenerForTest = dlg =>
                    {
                        dlg.SuppressPopup = true;
                        ShowDialogOffscreen(dlg);
                        try { reasonRoOk = dlg.IsReadOnlyForTest && dlg.NameBoxForTest.ReadOnly && !dlg.SaveButtonForTest.Visible; }
                        finally { dlg.Close(); }
                        return DialogResult.Cancel;
                    };
                    if (view.SelectRowByIdForTest(sysReasonId) && view.GridForTest.CurrentRow != null)
                        InvokeGridDoubleClick(view.GridForTest, 1, view.GridForTest.CurrentRow.Index);
                    host.Close();
                }

                bankRepo.RestoreBankAccount(bankRefId, admin.UserId);
                using (var host = MakeOffscreenHost())
                {
                    var view = new BankAccountCatalogView(roSess) { Dock = DockStyle.Fill };
                    host.Controls.Add(view);
                    host.Show();
                    Application.DoEvents();
                    view.EditDialogOpenerForTest = dlg =>
                    {
                        dlg.SuppressPopup = true;
                        ShowDialogOffscreen(dlg);
                        try { bankRoOk = dlg.IsReadOnlyForTest && dlg.NameBoxForTest.ReadOnly && !dlg.SaveButtonForTest.Visible; }
                        finally { dlg.Close(); }
                        return DialogResult.Cancel;
                    };
                    if (view.SelectRowByIdForTest(bankRefId) && view.GridForTest.CurrentRow != null)
                        InvokeGridDoubleClick(view.GridForTest, 1, view.GridForTest.CurrentRow.Index);
                    host.Close();
                }

                Check("Hộp danh mục Đ1 - luật nghiệp vụ & chỉ xem: chặn xóa lý do hệ thống, chặn xóa vĩnh viễn TK có tham chiếu, chỉ xem nhấp đôi mở hộp chỉ đọc",
                    sysBlocked && bankRefBlocked && reasonRoOk && bankRoOk,
                    "sysBlk=" + sysBlocked + ", bankRefBlk=" + bankRefBlocked + ", rRo=" + reasonRoOk + ", bRo=" + bankRoOk);

                var themes = new List<ThemeTokens>(BuiltInThemes.All());
                ThemeTokens tA = themes[0];
                ThemeTokens tB = themes.Count > 1 ? themes[1] : themes[0];
                ThemeManager.Apply(tA);
                using (CatalogHostDialog hReason = CashReasonCatalogView.CreateHostDialog(admin, null))
                using (CatalogHostDialog hBank = BankAccountCatalogView.CreateHostDialog(admin, null))
                using (CatalogHostDialog hShift = ShiftCatalogView.CreateHostDialog(admin, null))
                {
                    ShowDialogOffscreen(hReason);
                    ShowDialogOffscreen(hBank);
                    ShowDialogOffscreen(hShift);
                    try
                    {
                        ThemeManager.Apply(tB);
                        Application.DoEvents();
                        bool okR = CheckSimpleCatalogHostTheme(hReason, tB);
                        bool okB = CheckSimpleCatalogHostTheme(hBank, tB);
                        bool okS = CheckSimpleCatalogHostTheme(hShift, tB);
                        Check("Hộp danh mục Đ1 - đổi bảng màu trực tiếp: cả 3 hộp Lý do, TK ngân hàng và Ca đổi đúng màu nền, nút và ô lưới theo ThemeTokens",
                            okR && okB && okS,
                            "reason=" + okR + ", bank=" + okB + ", shift=" + okS);
                    }
                    finally { hShift.Close(); hBank.Close(); hReason.Close(); }
                }
            }
            finally
            {
                SafeDeleteById(db, "TTHUCHI", voucherRefId);
                CleanupRecycleRows(db, BankAccountRepository.TableName, bankRefId);
                CleanupRecycleRows(db, CashReasonRepository.TableName, sysReasonId);
            }
        }

        private static bool CheckSimpleCatalogHostTheme(CatalogHostDialog host, ThemeTokens t)
        {
            var view = host.ContentViewForTest as SimpleCatalogView;
            if (view == null)
                return false;
            DataGridView g = view.GridForTest;
            bool cellOk = g.Rows.Count == 0
                || (g.Rows[0].Cells[1].InheritedStyle.BackColor == ThemeApplier.GridRowBack(t)
                    && g.Rows[0].Cells[1].InheritedStyle.SelectionBackColor == ThemeApplier.GridSelectionBack(t));
            bool btnOk = view.AddButtonForTest.FillColor == t.RoleAdd
                && view.EditButtonForTest.FillColor == t.RoleEdit
                && view.RemoveButtonForTest.FillColor == t.Danger;
            return host.BackColor == t.Background && g.BackgroundColor == t.Surface
                && g.DefaultCellStyle.SelectionBackColor == ThemeApplier.GridSelectionBack(t)
                && cellOk && btnOk;
        }
    }
}
