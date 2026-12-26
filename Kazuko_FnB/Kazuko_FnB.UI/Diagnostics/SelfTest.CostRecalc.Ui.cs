using System;
using System.Collections.Generic;
using System.Data;
using System.Windows.Forms;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Dialogs;

namespace Kazuko_FnB.UI.Diagnostics
{
    /// <summary>
    /// Selftest giao diện hộp thoại modal Tính lại giá vốn (docs/specs/don-gian-gia-von-dinh-luong.md §6 #1–#4):
    /// mở qua ScreenFactory.TryOpen, PerformClick chạy nền qua sự kiện thật, lỗi giữa chừng không báo xong, quyền chỉ Xem / ẩn menu.
    /// </summary>
    public static partial class SelfTest
    {
        private static void CostRecalcDialogTests(string db)
        {
            var cfgRepo = new ConfigRepository(db);
            var cfgBackups = BackupOpeningConfigs(db, new[] { "TuDongTinhGiaVon" });
            var lineSnap = new Dictionary<string, decimal>();
            var prodSnap = new Dictionary<string, decimal>();
            ThemeTokens savedTheme = ThemeManager.Current;

            string tag = DbHelper.NewId().Substring(0, 8);
            string storeId = DbHelper.NewId();
            string whId = DbHelper.NewId();
            string unitId = DbHelper.NewId();
            string prodA = DbHelper.NewId();
            string prodX = DbHelper.NewId();
            string recipeId = DbHelper.NewId();
            var createdOrders = new List<string>();

            var adminSess = new UserSession
            {
                UserId = "selftest_gv_dlg",
                UserName = "selftest_gv_dlg",
                DisplayName = "Selftest GiaVon Dialog",
                IsAdmin = true,
                DatabasePath = db,
                Permissions = new FunctionPermissions(true)
            };

            try
            {
                foreach (DataRow r in DbHelper.Read(db, conn => DbHelper.Table(conn, null, "SELECT ID, COALESCE(GIAVON, 0) AS GV FROM TDONHANGCHITIET")).Rows)
                    lineSnap[DbHelper.Str(r["ID"])] = DbHelper.Dec(r["GV"]);
                foreach (DataRow r in DbHelper.Read(db, conn => DbHelper.Table(conn, null, "SELECT ID, COALESCE(GIAVON, 0) AS GV FROM DMATHANG")).Rows)
                    prodSnap[DbHelper.Str(r["ID"])] = DbHelper.Dec(r["GV"]);

                SetOpeningConfigInt(db, cfgRepo, cfgBackups, "TuDongTinhGiaVon", 0);

                DateTime now = DbHelper.Now();
                BookingExec(db, "INSERT INTO DCUAHANG (ID, NAME, STATUS, USERCREATEDID) VALUES (@I, @N, 30, 'selftest_gv_dlg')",
                    "@I", storeId, "@N", "CH GV Dlg " + tag);
                BookingExec(db, "INSERT INTO DKHOHANG (ID, NAME, DCUAHANGID, CHOPHEPAMKHO, STATUS, USERCREATEDID, TIMECREATED) VALUES (@I, @N, @S, 30, 30, 'selftest_gv_dlg', @T)",
                    "@I", whId, "@N", "Kho GV Dlg " + tag, "@S", storeId, "@T", now);
                BookingExec(db, "INSERT INTO DDONVITINH (ID, NAME, STATUS, USERCREATEDID) VALUES (@I, @N, 30, 'selftest_gv_dlg')",
                    "@I", unitId, "@N", "Kg " + tag);
                BookingExec(db, "INSERT INTO DMATHANG (ID, CODE, NAME, DLOAIMATHANGID, DDONVITINHID, GIANHAP, GIABAN, GIAVON, STATUS, USERCREATEDID, TIMECREATED) " +
                    "VALUES (@I, @C, @N, '2', @U, 10000, 15000, 1, 30, 'selftest_gv_dlg', @T)",
                    "@I", prodA, "@C", "GVD-A-" + tag, "@N", "NL Dlg A " + tag, "@U", unitId, "@T", now);
                BookingExec(db, "INSERT INTO DMATHANG (ID, CODE, NAME, DLOAIMATHANGID, DDONVITINHID, GIANHAP, GIABAN, GIAVON, STATUS, USERCREATEDID, TIMECREATED) " +
                    "VALUES (@I, @C, @N, '1', @U, 0, 50000, 1, 30, 'selftest_gv_dlg', @T)",
                    "@I", prodX, "@C", "GVD-X-" + tag, "@N", "Món Dlg X " + tag, "@U", unitId, "@T", now);
                BookingExec(db, "INSERT INTO DDINHLUONG (ID, STATUS, USERCREATEDID, TIMECREATED, DMATHANGID, SOLUONG, DVATTUID) VALUES (@I, 30, 'selftest_gv_dlg', @T, @P, 2, @V)",
                    "@I", recipeId, "@T", now, "@P", prodX, "@V", prodA);

                string pn1 = MrInsertPurchase(db, createdOrders, "PN-GVD1-" + tag, new DateTime(2005, 1, 15), whId, storeId, prodA, unitId, 10m, 100000m);
                string pn2 = MrInsertPurchase(db, createdOrders, "PN-GVD2-" + tag, new DateTime(2005, 2, 10), whId, storeId, prodA, unitId, 10m, 140000m);
                string bill1 = MrInsertBill(db, createdOrders, "HD-GVD1-" + tag, new DateTime(2005, 1, 20), 0, 30, 30, null, storeId);
                string saleLineA = MrInsertDetail(db, bill1, prodA, "NL Dlg A " + tag, unitId, whId, 4m, 0, 0m);
                string saleLineX = MrInsertDetail(db, bill1, prodX, "Món Dlg X " + tag, unitId, whId, 1m, 0, 0m);

                // §6 #1: Mở từ menu qua TryOpen thành hộp modal, đúng tiêu đề/mô tả/phương pháp/nút, tiến độ ẩn ban đầu, gọn 150% DPI, đổi theme sống.
                TestCostRecalcMenuAndLayout(adminSess, savedTheme);

                // §6 #2: Bấm Thực hiện thật (PerformClick) chạy nền -> báo tiến độ, đồng hồ, đúng 1 hộp "xong", tự đóng hộp, giá vốn 10.000 rồi 12.500.
                TestCostRecalcRunSuccessUi(db, adminSess, pn1, pn2, saleLineA, saleLineX, prodA, prodX);

                // §6 #3: Lỗi giữa chừng (hook) -> rollback, báo lỗi, KHÔNG báo xong, hộp không đóng, nút mở lại.
                TestCostRecalcRunErrorUi(db, adminSess, prodA);

                // §6 #4: Chỉ Xem -> nút Thực hiện khóa + hiện dòng chỉ xem; không quyền Xem -> menu ẩn.
                TestCostRecalcPermissionUi(db, adminSess);
            }
            catch (Exception ex)
            {
                Check("Giá vốn dialog §6: ngoại lệ không mong đợi", false, MrOneLine(ex.ToString()));
            }
            finally
            {
                ThemeManager.Apply(savedTheme);
                ScreenFactory.ModalDialogOpenerForTest = null;
                try
                {
                    BookingExec(db, "DELETE FROM TLUUVET WHERE CHUCNANG = @F AND USERCREATEDID = 'selftest_gv_dlg'",
                        "@F", CostRecalcConstants.FunctionName);
                    foreach (string oid in createdOrders)
                    {
                        BookingExec(db, "DELETE FROM TDONHANGCHITIET WHERE TDONHANGID = @I", "@I", oid);
                        SafeDeleteById(db, "TDONHANG", oid);
                    }
                    SafeDeleteById(db, "DDINHLUONG", recipeId);
                    SafeDeleteById(db, "DMATHANG", prodX);
                    SafeDeleteById(db, "DMATHANG", prodA);
                    SafeDeleteById(db, "DKHOHANG", whId);
                    SafeDeleteById(db, "DDONVITINH", unitId);
                    SafeDeleteById(db, "DCUAHANG", storeId);
                    RestoreOpeningConfigs(db, cfgRepo, cfgBackups);
                    foreach (KeyValuePair<string, decimal> kv in lineSnap)
                        BookingExec(db, "UPDATE TDONHANGCHITIET SET GIAVON = @G WHERE ID = @I AND COALESCE(GIAVON, 0) <> @G", "@G", kv.Value, "@I", kv.Key);
                    foreach (KeyValuePair<string, decimal> kv in prodSnap)
                        BookingExec(db, "UPDATE DMATHANG SET GIAVON = @G WHERE ID = @I AND COALESCE(GIAVON, 0) <> @G", "@G", kv.Value, "@I", kv.Key);
                }
                catch (Exception ex)
                {
                    Check("Giá vốn dialog §6: dọn dữ liệu", false, MrOneLine(ex.Message));
                }
            }
        }

        private static void TestCostRecalcMenuAndLayout(UserSession adminSess, ThemeTokens savedTheme)
        {
            MenuModel adminMenu = MainMenuBuilder.Build(adminSess);
            MenuNode costNode = FindMenuLeaf(adminMenu.Roots, n => ScreenFactory.IsCostRecalcMenu(n));
            Control tabView = costNode != null ? ScreenFactory.CreateView(costNode, adminSess) : null;
            bool notTab = tabView == null;
            if (tabView != null)
                tabView.Dispose();

            bool openedModal = false;
            bool textsOk = false;
            bool buttonsOk = false;
            bool progressHiddenInit = false;
            bool layoutOk = false;
            bool themeOk = false;

            try
            {
                ScreenFactory.ModalDialogOpenerForTest = (owner, form) =>
                {
                    var dlg = form as CostRecalcDialog;
                    if (dlg == null)
                        return DialogResult.None;
                    openedModal = true;
                    dlg.SuppressPopup = true;
                    ShowDialogOffscreen(dlg);
                    try
                    {
                        textsOk = dlg.Text == CostRecalcDialog.DialogTitle
                            && dlg.DescriptionLabelForTest.Text == CostRecalcDialog.DialogDescription
                            && dlg.MethodLabelForTest.Text == CostRecalcDialog.MethodText
                            && !dlg.ViewOnlyLabelForTest.Visible;
                        buttonsOk = dlg.RunButtonForTest.Text == "Thực hiện"
                            && dlg.RunButtonForTest.Enabled
                            && dlg.ExitButtonForTest.Text == "Đóng"
                            && dlg.ExitButtonForTest.Enabled;
                        progressHiddenInit = !dlg.ProgressForTest.Visible && !dlg.TimerLabelForTest.Visible;

                        float scale = dlg.DeviceDpi / 96f;
                        layoutOk = !dlg.AutoScroll
                            && !dlg.VerticalScroll.Visible
                            && (dlg.ClientSize.Width / scale) * 1.5f <= 1320f
                            && (dlg.ClientSize.Height / scale) * 1.5f <= 740f;

                        ThemeTokens t0 = BuiltInThemes.Orange;
                        ThemeTokens t1 = BuiltInThemes.Ocean;
                        ThemeManager.Apply(t0);
                        Application.DoEvents();
                        bool c0 = dlg.BackColor == t0.Background && dlg.RunButtonForTest.FillColor == t0.Primary;
                        ThemeManager.Apply(t1);
                        Application.DoEvents();
                        bool c1 = dlg.BackColor == t1.Background && dlg.RunButtonForTest.FillColor == t1.Primary;
                        themeOk = c0 && c1;
                    }
                    finally
                    {
                        if (!dlg.IsDisposed)
                            dlg.Close();
                    }
                    return DialogResult.Cancel;
                };

                bool tryOpenRes = costNode != null && ScreenFactory.TryOpen(null, costNode, adminSess);
                Check("Giá vốn dialog §6: menu mở hộp modal qua TryOpen, tiêu đề/mô tả/phương pháp đúng chữ gốc, tiến độ ẩn ban đầu, gọn 150% DPI và đổi theme sống",
                    costNode != null && notTab && tryOpenRes && openedModal && textsOk && buttonsOk && progressHiddenInit && layoutOk && themeOk,
                    MrOneLine("node=" + (costNode != null) + ", notTab=" + notTab + ", open=" + openedModal
                        + ", txt=" + textsOk + ", btn=" + buttonsOk + ", hid=" + progressHiddenInit
                        + ", lay=" + layoutOk + ", theme=" + themeOk));
            }
            finally
            {
                ScreenFactory.ModalDialogOpenerForTest = null;
                ThemeManager.Apply(savedTheme);
            }
        }

        private static void TestCostRecalcRunSuccessUi(
            string db, UserSession adminSess, string pn1, string pn2, string saleLineA, string saleLineX, string prodA, string prodX)
        {
            using (var dlg = new CostRecalcDialog(adminSess) { SuppressPopup = true })
            {
                ShowDialogOffscreen(dlg);
                try
                {
                    dlg.RunButtonForTest.PerformClick();
                    bool shownDuringRun = dlg.ProgressForTest.Visible && dlg.TimerLabelForTest.Visible;
                    WaitUntilDialogNotBusy(delegate { return dlg.IsBusy; }, 15000);

                    bool popupOk = dlg.LastResultForTest != null && dlg.LastResultForTest.Ok
                        && dlg.SuccessPopupShownForTest
                        && dlg.PopupCountForTest == 1
                        && dlg.LastPopupMessageForTest == CostRecalcDialog.DonePopupMessage;
                    bool closedAfterOk = dlg.ClosedAfterSuccessForTest && dlg.DialogResult == DialogResult.OK && (dlg.IsDisposed || !dlg.Visible);
                    string timerText = dlg.LastTimerTextForTest ?? "";
                    bool timerFormatOk = timerText.StartsWith("Thời gian: ", StringComparison.Ordinal)
                        && timerText.IndexOf(" phút ", StringComparison.Ordinal) > 0
                        && timerText.EndsWith(" giây", StringComparison.Ordinal);
                    bool progressReported = dlg.ProgressReportCountForTest >= 2 && dlg.LastProgressValueForTest == 100;

                    decimal pn1Cost = ReadOrderLineCost(db, pn1);
                    decimal pn2Cost = ReadOrderLineCost(db, pn2);
                    decimal saleACost = ReadLineCost(db, saleLineA);
                    decimal saleXCost = ReadLineCost(db, saleLineX);
                    decimal prodACost = ReadProductCost(db, prodA);
                    decimal prodXCost = ReadProductCost(db, prodX);
                    bool numbersOk = pn1Cost == 10000m && saleACost == 10000m && pn2Cost == 12500m
                        && saleXCost == 20000m && prodACost == 12500m && prodXCost == 25000m;

                    Check("Giá vốn dialog §6: bấm Thực hiện thật chạy nền, báo tiến độ và đồng hồ, hiện đúng một thông báo xong rồi đóng hộp, tính đúng 10.000 rồi 12.500",
                        shownDuringRun && progressReported && timerFormatOk && popupOk && closedAfterOk && numbersOk,
                        MrOneLine("show=" + shownDuringRun + ", prog=" + dlg.ProgressReportCountForTest + "/" + dlg.LastProgressValueForTest
                            + ", timer=" + timerText + ", pop=" + popupOk + ", closed=" + closedAfterOk
                            + ", pn1=" + pn1Cost + ", pn2=" + pn2Cost + ", A=" + prodACost + ", X=" + prodXCost));
                }
                finally
                {
                    if (!dlg.IsDisposed)
                        dlg.Close();
                }
            }
        }

        private static void TestCostRecalcRunErrorUi(string db, UserSession adminSess, string prodA)
        {
            BookingExec(db, "UPDATE DMATHANG SET GIAVON = 7 WHERE ID = @I", "@I", prodA);
            using (var dlg = new CostRecalcDialog(adminSess) { SuppressPopup = true })
            {
                dlg.TestHookAfterWriteForTest = delegate { throw new InvalidOperationException("gia lap loi tinh gia von"); };
                ShowDialogOffscreen(dlg);
                try
                {
                    dlg.RunButtonForTest.PerformClick();
                    WaitUntilDialogNotBusy(delegate { return dlg.IsBusy; }, 15000);

                    decimal costAfterFail = ReadProductCost(db, prodA);
                    string popMsg = dlg.LastPopupMessageForTest ?? "";
                    bool noDonePopup = !dlg.SuccessPopupShownForTest
                        && dlg.LastPopupSucceededForTest == false
                        && dlg.PopupCountForTest == 1
                        && popMsg.StartsWith("Không tính lại được giá vốn: ", StringComparison.Ordinal)
                        && popMsg.IndexOf("gia lap loi", StringComparison.Ordinal) < 0 // chi tiết kỹ thuật chỉ ghi nhật ký
                        && popMsg.IndexOf("tính toán xong", StringComparison.OrdinalIgnoreCase) < 0;
                    bool staysOpenAndReenabled = !dlg.IsDisposed && dlg.Visible
                        && dlg.RunButtonForTest.Enabled && dlg.ExitButtonForTest.Enabled;

                    Check("Giá vốn dialog §6: lỗi giữa chừng rollback không đổi dòng nào, cảnh báo lỗi không báo xong, hộp không đóng và mở lại nút",
                        costAfterFail == 7m && noDonePopup && staysOpenAndReenabled,
                        MrOneLine("A=" + costAfterFail + ", doneShown=" + dlg.SuccessPopupShownForTest
                            + ", popCnt=" + dlg.PopupCountForTest + ", open=" + staysOpenAndReenabled + ", msg=" + popMsg));
                }
                finally
                {
                    if (!dlg.IsDisposed)
                        dlg.Close();
                }
            }
        }

        private static void TestCostRecalcPermissionUi(string db, UserSession adminSess)
        {
            var viewPerms = new FunctionPermissions(false);
            viewPerms.Add("fn_gv", CostRecalcConstants.FunctionName, RoleModes.View);
            var viewSess = new UserSession
            {
                UserId = "u_gv_view",
                UserName = "u_gv_view",
                DisplayName = "Chỉ xem GV",
                IsAdmin = false,
                DatabasePath = db,
                Permissions = viewPerms
            };

            bool viewOnlyLocked = false;
            using (var dlg = new CostRecalcDialog(viewSess) { SuppressPopup = true })
            {
                ShowDialogOffscreen(dlg);
                try
                {
                    bool lockedInit = !dlg.RunButtonForTest.Enabled
                        && dlg.ViewOnlyLabelForTest.Visible
                        && dlg.ViewOnlyLabelForTest.Text == CostRecalcDialog.ViewOnlyText;
                    dlg.RunButtonForTest.PerformClick();
                    Application.DoEvents();
                    viewOnlyLocked = lockedInit && !dlg.IsBusy && dlg.LastResultForTest == null && !dlg.StartRun();
                }
                finally
                {
                    if (!dlg.IsDisposed)
                        dlg.Close();
                }
            }

            MenuModel adminMenu = MainMenuBuilder.Build(adminSess);
            MenuNode adminCostNode = FindMenuLeaf(adminMenu.Roots, n => ScreenFactory.IsCostRecalcMenu(n));
            MenuModel deniedMenu = MainMenuBuilder.Build(new UserSession
            {
                UserId = "u_gv_none",
                UserName = "u_gv_none",
                DisplayName = "Không quyền GV",
                IsAdmin = false,
                DatabasePath = db,
                Permissions = new FunctionPermissions(false)
            });
            bool hiddenWhenNoView = adminCostNode != null
                && (string.IsNullOrEmpty(adminCostNode.FunctionId)
                    || FindMenuLeaf(deniedMenu.Roots, n => ScreenFactory.IsCostRecalcMenu(n)) == null);

            Check("Giá vốn dialog §6: chỉ Xem thì khóa nút Thực hiện và hiện dòng chỉ xem, không quyền Xem thì ẩn menu",
                viewOnlyLocked && hiddenWhenNoView,
                MrOneLine("viewOnly=" + viewOnlyLocked + ", hidden=" + hiddenWhenNoView));
        }
    }
}
