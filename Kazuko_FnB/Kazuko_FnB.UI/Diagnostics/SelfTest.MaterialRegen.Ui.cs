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
    /// Selftest giao diện hộp thoại modal Xuất lại định lượng (docs/specs/don-gian-gia-von-dinh-luong.md §6 #6–#12):
    /// mở qua ScreenFactory.TryOpen, đúng control/bố cục 150% DPI, thứ tự kiểm ngày -> mật khẩu -> Có/Không (mặc định Không),
    /// chạy nền BackgroundWorker, báo tồn âm/lỗi giá vốn/rollback, quyền chỉ Xem và hàm trợ giúp dữ liệu mẫu.
    /// </summary>
    public static partial class SelfTest
    {
        private static void MaterialRegenUiAndMenuTests(string db)
        {
            var cfgRepo = new ConfigRepository(db);
            var cfgBackups = BackupOpeningConfigs(db, new[] { "TuDongTinhGiaVon", "KichHoatLuuVetHoatDong" });
            var lineSnap = new Dictionary<string, decimal>();
            var prodSnap = new Dictionary<string, decimal>();
            ThemeTokens savedTheme = ThemeManager.Current;

            string tag = DbHelper.NewId().Substring(0, 8);
            string storeId = DbHelper.NewId();
            string whId = DbHelper.NewId(), whNeg = DbHelper.NewId();
            string areaId = DbHelper.NewId(), areaNeg = DbHelper.NewId();
            string tableId = null, tableNeg = null;
            string unitId = DbHelper.NewId();
            string prodA = DbHelper.NewId(), prodX = DbHelper.NewId(), prodNeg = DbHelper.NewId();
            string recipeX = DbHelper.NewId(), recipeNeg = DbHelper.NewId();
            string userEditId = DbHelper.NewId(), userEditStoreLink = DbHelper.NewId();
            string userCashierId = DbHelper.NewId(), userCashierStoreLink = DbHelper.NewId();
            var createdOrders = new List<string>();

            string adminPwd = DbHelper.Read(db, conn => DbHelper.Str(DbHelper.Scalar(conn, null,
                "SELECT FIRST 1 \"PASSWORD\" FROM SUSER WHERE ISADMIN = 1"))) ?? "";
            string cashierPwd = string.Equals(adminPwd, "tn1", StringComparison.Ordinal) ? "tn2" : "tn1";

            try
            {
                foreach (DataRow r in DbHelper.Read(db, conn => DbHelper.Table(conn, null, "SELECT ID, COALESCE(GIAVON, 0) AS GV FROM TDONHANGCHITIET")).Rows)
                    lineSnap[DbHelper.Str(r["ID"])] = DbHelper.Dec(r["GV"]);
                foreach (DataRow r in DbHelper.Read(db, conn => DbHelper.Table(conn, null, "SELECT ID, COALESCE(GIAVON, 0) AS GV FROM DMATHANG")).Rows)
                    prodSnap[DbHelper.Str(r["ID"])] = DbHelper.Dec(r["GV"]);

                SetOpeningConfigInt(db, cfgRepo, cfgBackups, "TuDongTinhGiaVon", 0);
                SetOpeningConfigInt(db, cfgRepo, cfgBackups, "KichHoatLuuVetHoatDong", 30);

                DateTime now = DbHelper.Now();
                DbHelper.InTransaction(db, (conn, tx) =>
                {
                    DbHelper.Exec(conn, tx, "INSERT INTO DCUAHANG (ID, NAME, STATUS, USERCREATEDID) VALUES (@I, @N, 30, 'selftest_xl')", "@I", storeId, "@N", "CH XL UI " + tag);
                    DbHelper.Exec(conn, tx, "INSERT INTO DKHOHANG (ID, NAME, DCUAHANGID, CHOPHEPAMKHO, STATUS, USERCREATEDID, TIMECREATED) VALUES (@I, @N, @S, 30, 30, 'selftest_xl', @T)",
                        "@I", whId, "@N", "Kho XL UI " + tag, "@S", storeId, "@T", now);
                    DbHelper.Exec(conn, tx, "INSERT INTO DKHOHANG (ID, NAME, DCUAHANGID, CHOPHEPAMKHO, STATUS, USERCREATEDID, TIMECREATED) VALUES (@I, @N, @S, 0, 30, 'selftest_xl', @T)",
                        "@I", whNeg, "@N", "Kho XL UI Neg " + tag, "@S", storeId, "@T", now);
                    DbHelper.Exec(conn, tx,
                        "INSERT INTO DKHUVUC (ID, NAME, DKHOHANGID, DGIAMATHANGID, CACHTINHGIO, TABHIENTHI, STATUS, PARENTID, PARENTDIR, SORTORDER, USERCREATEDID, TIMECREATED) " +
                        "VALUES (@I, @N, @W, '1', 1, 0, 30, '', '', 'ZZZU', 'selftest_xl', @T)",
                        "@I", areaId, "@N", "KV XL UI " + tag, "@W", whId, "@T", now);
                    DbHelper.Exec(conn, tx,
                        "INSERT INTO DKHUVUC (ID, NAME, DKHOHANGID, DGIAMATHANGID, CACHTINHGIO, TABHIENTHI, STATUS, PARENTID, PARENTDIR, SORTORDER, USERCREATEDID, TIMECREATED) " +
                        "VALUES (@I, @N, @W, '1', 1, 0, 30, '', '', 'ZZZV', 'selftest_xl', @T)",
                        "@I", areaNeg, "@N", "KV XL UI Neg " + tag, "@W", whNeg, "@T", now);
                    tableId = InsertTestTable(conn, tx, "XL-UI-" + tag, areaId, 0, now);
                    tableNeg = InsertTestTable(conn, tx, "XL-UIN-" + tag, areaNeg, 0, now);
                    DbHelper.Exec(conn, tx, "INSERT INTO DDONVITINH (ID, NAME, STATUS, USERCREATEDID) VALUES (@I, @N, 30, 'selftest_xl')", "@I", unitId, "@N", "G " + tag);
                    DbHelper.Exec(conn, tx,
                        "INSERT INTO DMATHANG (ID, CODE, NAME, DLOAIMATHANGID, DDONVITINHID, GIANHAP, GIABAN, GIAVON, STATUS, USERCREATEDID, TIMECREATED) " +
                        "VALUES (@I, @C, @N, '2', @U, 10000, 15000, 10000, 30, 'selftest_xl', @T)",
                        "@I", prodA, "@C", "XLUA-" + tag, "@N", "NL UI A " + tag, "@U", unitId, "@T", now);
                    DbHelper.Exec(conn, tx,
                        "INSERT INTO DMATHANG (ID, CODE, NAME, DLOAIMATHANGID, DDONVITINHID, GIANHAP, GIABAN, GIAVON, STATUS, USERCREATEDID, TIMECREATED) " +
                        "VALUES (@I, @C, @N, '1', @U, 0, 45000, 20000, 30, 'selftest_xl', @T)",
                        "@I", prodX, "@C", "XLUX-" + tag, "@N", "Món UI X " + tag, "@U", unitId, "@T", now);
                    DbHelper.Exec(conn, tx,
                        "INSERT INTO DMATHANG (ID, CODE, NAME, DLOAIMATHANGID, DDONVITINHID, GIANHAP, GIABAN, GIAVON, STATUS, USERCREATEDID, TIMECREATED) " +
                        "VALUES (@I, @C, @N, '1', @U, 0, 45000, 0, 30, 'selftest_xl', @T)",
                        "@I", prodNeg, "@C", "XLUN-" + tag, "@N", "Món UI Âm " + tag, "@U", unitId, "@T", now);
                    DbHelper.Exec(conn, tx,
                        "INSERT INTO DDINHLUONG (ID, STATUS, USERCREATEDID, TIMECREATED, DMATHANGID, SOLUONG, DVATTUID) VALUES (@I, 30, 'selftest_xl', @T, @P, 3, @V)",
                        "@I", recipeX, "@T", now, "@P", prodX, "@V", prodA);
                    DbHelper.Exec(conn, tx,
                        "INSERT INTO DDINHLUONG (ID, STATUS, USERCREATEDID, TIMECREATED, DMATHANGID, SOLUONG, DVATTUID) VALUES (@I, 30, 'selftest_xl', @T, @P, 9, @V)",
                        "@I", recipeNeg, "@T", now, "@P", prodNeg, "@V", prodA);
                    DbHelper.Exec(conn, tx,
                        "INSERT INTO SUSER (ID, USERNAME, NAME, \"PASSWORD\", ISADMIN, STATUS, USERCREATEDID, TIMECREATED) " +
                        "VALUES (@I, @U, @N, 'abc', 0, 30, 'selftest_xl', @T)",
                        "@I", userEditId, "@U", "xl_ui_edit_" + tag, "@N", "User Sua XL", "@T", now);
                    DbHelper.Exec(conn, tx,
                        "INSERT INTO TNGUOIDUNGTHEOCUAHANG (ID, SUSERID, DCUAHANGID, STATUS, USERCREATEDID, TIMECREATED) " +
                        "VALUES (@I, @U, @S, 30, 'selftest_xl', @T)",
                        "@I", userEditStoreLink, "@U", userEditId, "@S", storeId, "@T", now);
                    DbHelper.Exec(conn, tx,
                        "INSERT INTO SUSER (ID, USERNAME, NAME, \"PASSWORD\", ISADMIN, STATUS, USERCREATEDID, TIMECREATED) " +
                        "VALUES (@I, @U, @N, @P, 0, 30, 'selftest_xl', @T)",
                        "@I", userCashierId, "@U", "xl_ui_tn_" + tag, "@N", "Thu ngan XL UI", "@P", cashierPwd, "@T", now);
                    DbHelper.Exec(conn, tx,
                        "INSERT INTO TNGUOIDUNGTHEOCUAHANG (ID, SUSERID, DCUAHANGID, STATUS, USERCREATEDID, TIMECREATED) " +
                        "VALUES (@I, @U, @S, 30, 'selftest_xl', @T)",
                        "@I", userCashierStoreLink, "@U", userCashierId, "@S", storeId, "@T", now);
                });

                // Nhập 50 A vào whId (tồn dương) và 5 A vào whNeg (để billNeg bán 9 A ra tồn -4).
                MrInsertPurchase(db, createdOrders, "PN-XLUI-" + tag, new DateTime(2004, 3, 1), whId, storeId, prodA, unitId, 50m, 500000m);
                MrInsertPurchase(db, createdOrders, "PN-XLUIN-" + tag, new DateTime(2004, 4, 1), whNeg, storeId, prodA, unitId, 5m, 50000m);

                string billId = MrInsertBill(db, createdOrders, "HD-XLUI-" + tag, new DateTime(2004, 3, 15), 0, 30, 30, tableId, storeId);
                MrInsertDetail(db, billId, prodX, "Món UI X " + tag, unitId, null, 2m, 0, 0m);
                MrInsertDetail(db, billId, prodA, "NL UI A " + tag, unitId, whId, 4m, 30, 0m);

                string billNeg = MrInsertBill(db, createdOrders, "HD-XLUIN-" + tag, new DateTime(2004, 4, 10), 0, 30, 30, tableNeg, storeId);
                MrInsertDetail(db, billNeg, prodNeg, "Món UI Âm " + tag, unitId, null, 1m, 0, 0m);

                var adminSess = new UserSession
                {
                    UserId = "selftest_xl_ui", UserName = "selftest_xl_ui", DisplayName = "Admin XL UI",
                    IsAdmin = true, DatabasePath = db, Permissions = new FunctionPermissions(true)
                };
                var editPerms = new FunctionPermissions(false);
                editPerms.Add("fn_xl", MaterialRegenConstants.FunctionName, RoleModes.View | RoleModes.Edit);
                var editSess = new UserSession
                {
                    UserId = userEditId, UserName = "xl_ui_edit_" + tag, DisplayName = "User Sua XL",
                    IsAdmin = false, DatabasePath = db, Permissions = editPerms,
                    Stores = new List<StoreRecord> { new StoreRecord { Id = storeId, Name = "CH XL UI" } }
                };
                var cashierSess = new UserSession
                {
                    UserId = userCashierId, UserName = "xl_ui_tn_" + tag, DisplayName = "Thu ngan XL UI",
                    IsAdmin = false, DatabasePath = db, Permissions = editPerms,
                    Stores = new List<StoreRecord> { new StoreRecord { Id = storeId, Name = "CH XL UI" } }
                };

                TestMaterialRegenMenuAndLayout(db, adminSess, savedTheme);
                TestMaterialRegenDateAndPasswordFlow(db, editSess, cashierSess, adminPwd, billId, prodA);
                TestMaterialRegenConfirmAndRunFlow(db, editSess, billId, billNeg, prodA, prodX);
                TestMaterialRegenViewOnlyUi(db, storeId, tag);
            }
            catch (Exception ex)
            {
                Check("Xuất lại dialog §6: ngoại lệ không mong đợi", false, MrOneLine(ex.ToString()));
            }
            finally
            {
                ThemeManager.Apply(savedTheme);
                ScreenFactory.ModalDialogOpenerForTest = null;
                BookingExec(db, "DELETE FROM TLUUVET WHERE CHUCNANG = @F AND USERCREATEDID IN ('selftest_xl_ui', @U1, @U2)",
                    "@F", MaterialRegenConstants.FunctionName, "@U1", userEditId, "@U2", userCashierId);
                foreach (string oid in createdOrders)
                {
                    BookingExec(db, "DELETE FROM TDONHANGCHITIET WHERE TDONHANGID = @I", "@I", oid);
                    SafeDeleteById(db, "TDONHANG", oid);
                }
                SafeDeleteById(db, "DDINHLUONG", recipeX);
                SafeDeleteById(db, "DDINHLUONG", recipeNeg);
                SafeDeleteById(db, "DMATHANG", prodX);
                SafeDeleteById(db, "DMATHANG", prodNeg);
                SafeDeleteById(db, "DMATHANG", prodA);
                if (!string.IsNullOrEmpty(tableId)) SafeDeleteById(db, "DBAN", tableId);
                if (!string.IsNullOrEmpty(tableNeg)) SafeDeleteById(db, "DBAN", tableNeg);
                SafeDeleteById(db, "DKHUVUC", areaId);
                SafeDeleteById(db, "DKHUVUC", areaNeg);
                SafeDeleteById(db, "DKHOHANG", whId);
                SafeDeleteById(db, "DKHOHANG", whNeg);
                SafeDeleteById(db, "DDONVITINH", unitId);
                SafeDeleteById(db, "TNGUOIDUNGTHEOCUAHANG", userEditStoreLink);
                SafeDeleteById(db, "TNGUOIDUNGTHEOCUAHANG", userCashierStoreLink);
                SafeDeleteById(db, "SUSER", userEditId);
                SafeDeleteById(db, "SUSER", userCashierId);
                SafeDeleteById(db, "DCUAHANG", storeId);
                RestoreOpeningConfigs(db, cfgRepo, cfgBackups);
                foreach (KeyValuePair<string, decimal> kv in lineSnap)
                    BookingExec(db, "UPDATE TDONHANGCHITIET SET GIAVON = @G WHERE ID = @I AND COALESCE(GIAVON, 0) <> @G", "@G", kv.Value, "@I", kv.Key);
                foreach (KeyValuePair<string, decimal> kv in prodSnap)
                    BookingExec(db, "UPDATE DMATHANG SET GIAVON = @G WHERE ID = @I AND COALESCE(GIAVON, 0) <> @G", "@G", kv.Value, "@I", kv.Key);
            }
        }

        private static void TestMaterialRegenMenuAndLayout(string db, UserSession adminSess, ThemeTokens savedTheme)
        {
            MenuModel adminMenu = MainMenuBuilder.Build(adminSess);
            MenuNode regenNode = FindMenuLeaf(adminMenu.Roots, n => ScreenFactory.IsMaterialRegenMenu(n));
            Control tabView = regenNode != null ? ScreenFactory.CreateView(regenNode, adminSess) : null;
            bool notTab = tabView == null;
            if (tabView != null)
                tabView.Dispose();
            bool previewRemoved = !ScreenFactory.Has("preview.materialregen");

            MenuModel deniedMenu = MainMenuBuilder.Build(new UserSession
            {
                UserId = "u_no_xl", UserName = "u_no_xl", DisplayName = "Không quyền XL",
                IsAdmin = false, DatabasePath = db, Permissions = new FunctionPermissions(false)
            });
            bool deniedMenuOk = regenNode != null
                && (string.IsNullOrEmpty(regenNode.FunctionId)
                    || FindMenuLeaf(deniedMenu.Roots, n => ScreenFactory.IsMaterialRegenMenu(n)) == null);

            bool openedModal = false, controlsOk = false, noExtras = false, layoutOk = false, themeOk = false;
            try
            {
                ScreenFactory.ModalDialogOpenerForTest = (owner, form) =>
                {
                    var dlg = form as MaterialRegenDialog;
                    if (dlg == null) return DialogResult.None;
                    openedModal = true;
                    dlg.SuppressPopup = true;
                    ShowDialogOffscreen(dlg);
                    try
                    {
                        DateTime defFrom, defTo;
                        MaterialRegenRules.DefaultDateRange(new MaterialRegenRepository(db).GetServerDate(), out defFrom, out defTo);
                        controlsOk = dlg.Text == MaterialRegenConstants.DialogTitle
                            && dlg.DescriptionLabelForTest.Text == MaterialRegenConstants.DialogDescription
                            && dlg.FromDateBoxForTest.NullableValue == defFrom
                            && dlg.ToDateBoxForTest.NullableValue == defTo
                            && dlg.PasswordBoxForTest.UseSystemPasswordChar
                            && dlg.PasswordBoxForTest.Tag == null
                            && dlg.RunButtonForTest.Text == "Thực hiện" && dlg.RunButtonForTest.Enabled
                            && dlg.CancelButtonForTest.Text == "Hủy bỏ" && dlg.CancelButtonForTest.Enabled;

                        bool hasCombo = false, hasPreviewBtn = false, hasResultCard = false;
                        AuditMaterialRegenControls(dlg, ref hasCombo, ref hasPreviewBtn, ref hasResultCard);
                        noExtras = !hasCombo && !hasPreviewBtn && !hasResultCard;

                        float scale = dlg.DeviceDpi / 96f;
                        layoutOk = !dlg.AutoScroll && !dlg.VerticalScroll.Visible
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
                    finally { if (!dlg.IsDisposed) dlg.Close(); }
                    return DialogResult.Cancel;
                };

                bool tryOpenRes = regenNode != null && ScreenFactory.TryOpen(null, regenNode, adminSess);
                Check("Xuất lại dialog §6: menu mở hộp modal qua TryOpen, đúng control/tiêu đề/mô tả, không có Cửa hàng/Xem trước/vùng kết quả, gọn 150% DPI, đổi theme sống",
                    regenNode != null && notTab && previewRemoved && deniedMenuOk && tryOpenRes && openedModal && controlsOk && noExtras && layoutOk && themeOk,
                    MrOneLine("node=" + (regenNode != null) + ", notTab=" + notTab + ", noPv=" + previewRemoved
                        + ", denied=" + deniedMenuOk + ", open=" + openedModal + ", ctrl=" + controlsOk
                        + ", noExtra=" + noExtras + ", lay=" + layoutOk + ", theme=" + themeOk));
            }
            finally
            {
                ScreenFactory.ModalDialogOpenerForTest = null;
                ThemeManager.Apply(savedTheme);
            }
        }

        private static void TestMaterialRegenDateAndPasswordFlow(
            string db, UserSession editSess, UserSession cashierSess, string adminPwd, string billId, string prodA)
        {
            // §6 #7: Trống Từ/Đến hoặc Từ > Đến bị chặn TRƯỚC bước kiểm mật khẩu, không xóa dòng nào.
            using (var dlg = new MaterialRegenDialog(editSess) { SuppressPopup = true })
            {
                ShowDialogOffscreen(dlg);
                try
                {
                    dlg.PasswordBoxForTest.Text = "sai_mat_khau";
                    dlg.ApplyDateTextForTest("", "31/03/2004");
                    dlg.RunButtonForTest.PerformClick();
                    bool emptyFromOk = dlg.LastPopupMessageForTest == MaterialRegenConstants.DateRequired
                        && !dlg.PasswordCheckedForTest && dlg.LastConfirmSpecForTest == null;

                    dlg.ApplyDateTextForTest("01/03/2004", "");
                    dlg.RunButtonForTest.PerformClick();
                    bool emptyToOk = dlg.LastPopupMessageForTest == MaterialRegenConstants.DateRequired
                        && !dlg.PasswordCheckedForTest;

                    dlg.ApplyDateTextForTest("20/03/2004", "10/03/2004");
                    dlg.RunButtonForTest.PerformClick();
                    bool reversedOk = dlg.LastPopupMessageForTest == MaterialRegenConstants.DateRangeInvalid
                        && !dlg.PasswordCheckedForTest && MrReadExportQty(db, billId, prodA) == 4m;

                    Check("Xuất lại dialog §6: trống Từ/Đến hoặc Từ sau Đến bị chặn trước bước mật khẩu và không xóa dòng nào",
                        emptyFromOk && emptyToOk && reversedOk,
                        MrOneLine("empFrom=" + emptyFromOk + ", empTo=" + emptyToOk + ", rev=" + reversedOk));
                }
                finally { if (!dlg.IsDisposed) dlg.Close(); }
            }

            // §6 #8: Thu ngân gõ mật khẩu admin bị từ chối; non-admin quyền Sửa gõ đuôi 6666 bị từ chối, xóa ô; gõ đúng mật khẩu mới qua.
            bool cashierAdminRejected = false;
            using (var dlg = new MaterialRegenDialog(cashierSess) { SuppressPopup = true })
            {
                ShowDialogOffscreen(dlg);
                try
                {
                    dlg.ApplyDateTextForTest("01/03/2004", "31/03/2004");
                    dlg.PasswordBoxForTest.Text = adminPwd;
                    dlg.RunButtonForTest.PerformClick();
                    cashierAdminRejected = dlg.PasswordCheckedForTest
                        && dlg.LastPopupMessageForTest == MaterialRegenConstants.WrongPassword
                        && dlg.PasswordBoxForTest.Text == ""
                        && dlg.LastConfirmSpecForTest == null
                        && MrReadExportQty(db, billId, prodA) == 4m;
                }
                finally { if (!dlg.IsDisposed) dlg.Close(); }
            }

            bool suffix6666Rejected = false, rightPwdPassed = false;
            using (var dlg = new MaterialRegenDialog(editSess) { SuppressPopup = true })
            {
                ShowDialogOffscreen(dlg);
                try
                {
                    dlg.ApplyDateTextForTest("01/03/2004", "31/03/2004");
                    dlg.PasswordBoxForTest.Text = "abc6666";
                    dlg.RunButtonForTest.PerformClick();
                    suffix6666Rejected = dlg.PasswordCheckedForTest
                        && dlg.LastPopupMessageForTest == MaterialRegenConstants.WrongPassword
                        && dlg.PasswordBoxForTest.Text == ""
                        && dlg.LastConfirmSpecForTest == null
                        && MrReadExportQty(db, billId, prodA) == 4m;

                    dlg.ConfirmPromptForTest = delegate { return false; };
                    dlg.PasswordBoxForTest.Text = "abc";
                    dlg.RunButtonForTest.PerformClick();
                    rightPwdPassed = dlg.PasswordCheckedForTest
                        && dlg.LastConfirmSpecForTest != null
                        && !dlg.IsBusy;
                }
                finally { if (!dlg.IsDisposed) dlg.Close(); }
            }

            Check("Xuất lại dialog §6: mật khẩu sai (kể cả thu ngân gõ mật khẩu admin hoặc non-admin gõ đuôi 6666) bị từ chối và xóa ô, đúng mật khẩu chính tài khoản mới qua",
                cashierAdminRejected && suffix6666Rejected && rightPwdPassed,
                MrOneLine("cashierAdminRej=" + cashierAdminRejected + ", no6666=" + suffix6666Rejected + ", rightPass=" + rightPwdPassed));
        }

        private static void TestMaterialRegenConfirmAndRunFlow(
            string db, UserSession editSess, string billId, string billNeg, string prodA, string prodX)
        {
            MaterialRegenDialog.ConfirmPromptSpec spec = MaterialRegenDialog.BuildConfirmSpec(new DateTime(2004, 3, 1), new DateTime(2004, 3, 31));
            bool specDefaultNoOk = spec.Buttons == MessageBoxButtons.YesNo
                && spec.DefaultButton == MessageBoxDefaultButton.Button2
                && spec.Message == "Sẽ xóa và sinh lại dòng xuất vật tư của hóa đơn từ 01/03/2004 đến 31/03/2004. Thao tác này thay đổi tồn kho và giá vốn, không hoàn tác được. Tiếp tục?"
                && IsMsgConfirmDefaultNo();

            int logBefore = BookingCount(db, "SELECT COUNT(*) FROM TLUUVET WHERE CHUCNANG = @F AND USERCREATEDID = @U",
                "@F", MaterialRegenConstants.FunctionName, "@U", editSess.UserId);

            using (var dlg = new MaterialRegenDialog(editSess) { SuppressPopup = true })
            {
                ShowDialogOffscreen(dlg);
                try
                {
                    dlg.ApplyDateTextForTest("01/03/2004", "31/03/2004");
                    dlg.PasswordBoxForTest.Text = "abc";

                    // §6 #9: Chọn Không -> không chạy, không đổi dòng nào.
                    dlg.ConfirmPromptForTest = delegate { return false; };
                    dlg.RunButtonForTest.PerformClick();
                    bool noNotRunOk = !dlg.IsBusy && dlg.LastResultForTest == null && MrReadExportQty(db, billId, prodA) == 4m;

                    // §6 #9-#10: Chọn Có -> chạy nền ra A=6, thông báo đúng chữ (không có dòng tồn âm), hộp không tự đóng, lưu vết đúng 1 dòng không chứa mật khẩu.
                    dlg.ConfirmPromptForTest = delegate { return true; };
                    dlg.RunButtonForTest.PerformClick();
                    WaitUntilDialogNotBusy(delegate { return dlg.IsBusy; }, 15000);

                    bool yesRunOk = dlg.LastResultForTest != null && dlg.LastResultForTest.Ok
                        && MrReadExportQty(db, billId, prodA) == 6m
                        && dlg.LastPopupMessageForTest == MaterialRegenConstants.DoneMessage
                        && !dlg.IsDisposed && dlg.Visible;

                    int logAfter = BookingCount(db, "SELECT COUNT(*) FROM TLUUVET WHERE CHUCNANG = @F AND USERCREATEDID = @U",
                        "@F", MaterialRegenConstants.FunctionName, "@U", editSess.UserId);
                    DataTable lastLog = DbHelper.Read(db, conn => DbHelper.Table(conn, null,
                        "SELECT FIRST 1 BAN, NOTE FROM TLUUVET WHERE CHUCNANG = @F AND USERCREATEDID = @U ORDER BY TIMECREATED DESC",
                        "@F", MaterialRegenConstants.FunctionName, "@U", editSess.UserId));
                    string logNote = lastLog.Rows.Count > 0 ? (DbHelper.Str(lastLog.Rows[0]["NOTE"]) ?? "") : "";
                    string logBan = lastLog.Rows.Count > 0 ? (DbHelper.Str(lastLog.Rows[0]["BAN"]) ?? "") : "";
                    bool logNoPwdOk = logAfter == logBefore + 1
                        && logNote.IndexOf("abc", StringComparison.Ordinal) < 0
                        && logBan.IndexOf("abc", StringComparison.Ordinal) < 0;

                    Check("Xuất lại dialog §6: hộp Có/Không mặc định Không (và Msg.Confirm mặc định Button2), chọn Không không chạy, chọn Có chạy nền ra A=6, hộp không đóng, lưu vết không lộ mật khẩu",
                        specDefaultNoOk && noNotRunOk && yesRunOk && logNoPwdOk,
                        MrOneLine("spec=" + specDefaultNoOk + ", no=" + noNotRunOk + ", yes=" + yesRunOk
                            + ", log=" + logNoPwdOk + ", qty=" + MrReadExportQty(db, billId, prodA) + ", msg=" + dlg.LastPopupMessageForTest));

                    // §6 #11a: Có tồn âm -> thông báo có dòng "Có 1 mặt hàng tồn âm, hãy kiểm tra kho.".
                    dlg.ApplyDateTextForTest("10/04/2004", "10/04/2004");
                    dlg.RunButtonForTest.PerformClick();
                    WaitUntilDialogNotBusy(delegate { return dlg.IsBusy; }, 15000);
                    bool negMsgOk = dlg.LastResultForTest != null && dlg.LastResultForTest.Ok
                        && dlg.LastPopupMessageForTest == MaterialRegenConstants.DoneMessage + "\r\nCó 1 mặt hàng tồn âm, hãy kiểm tra kho."
                        && MrReadExportQty(db, billNeg, prodA) == 9m;

                    // §6 #11b: Lỗi tính lại giá vốn chỉ cảnh báo, kết quả xuất lại (A=8) còn nguyên.
                    BookingExec(db, "UPDATE DDINHLUONG SET SOLUONG = 4 WHERE DMATHANGID = @P AND DVATTUID = @V", "@P", prodX, "@V", prodA);
                    dlg.ApplyDateTextForTest("01/03/2004", "31/03/2004");
                    dlg.CostRecalcRunnerForTest = delegate { return MaterialRegenConstants.CostRecalcFailedWarning; };
                    dlg.RunButtonForTest.PerformClick();
                    WaitUntilDialogNotBusy(delegate { return dlg.IsBusy; }, 15000);
                    bool costWarnOk = dlg.LastResultForTest != null && dlg.LastResultForTest.Ok
                        && dlg.LastPopupMessageForTest == MaterialRegenConstants.DoneMessage + "\r\n" + MaterialRegenConstants.CostRecalcFailedWarning
                        && MrReadExportQty(db, billId, prodA) == 8m;

                    // §6 #11c: Lỗi giữa chừng -> rollback, cảnh báo bắt đầu bằng chuỗi lỗi, KHÔNG báo xong, hộp không đóng.
                    BookingExec(db, "UPDATE DDINHLUONG SET SOLUONG = 5 WHERE DMATHANGID = @P AND DVATTUID = @V", "@P", prodX, "@V", prodA);
                    dlg.CostRecalcRunnerForTest = null;
                    dlg.TestHookAfterBillForTest = delegate { throw new InvalidOperationException("gia lap loi xuat lai"); };
                    dlg.RunButtonForTest.PerformClick();
                    WaitUntilDialogNotBusy(delegate { return dlg.IsBusy; }, 15000);
                    string errPop = dlg.LastPopupMessageForTest ?? "";
                    bool errRollbackOk = dlg.LastPopupSucceededForTest == false
                        && errPop.StartsWith(MaterialRegenConstants.ErrorPrefix, StringComparison.Ordinal)
                        && errPop.IndexOf(MaterialRegenConstants.DoneMessage, StringComparison.Ordinal) < 0
                        && MrReadExportQty(db, billId, prodA) == 8m
                        && !dlg.IsDisposed && dlg.Visible && dlg.RunButtonForTest.Enabled;

                    Check("Xuất lại dialog §6: báo đúng số mặt hàng tồn âm, cảnh báo giá vốn khi lỗi giá vốn, và rollback không báo xong khi lỗi giữa chừng",
                        negMsgOk && costWarnOk && errRollbackOk,
                        MrOneLine("neg=" + negMsgOk + ", costWarn=" + costWarnOk + ", errRb=" + errRollbackOk + ", errMsg=" + errPop));
                }
                finally { if (!dlg.IsDisposed) dlg.Close(); }
            }
        }

        private static void TestMaterialRegenViewOnlyUi(string db, string storeId, string tag)
        {
            var viewPerms = new FunctionPermissions(false);
            viewPerms.Add("fn_xl", MaterialRegenConstants.FunctionName, RoleModes.View);
            var viewSess = new UserSession
            {
                UserId = "u_xl_ro_" + tag, UserName = "u_xl_ro", DisplayName = "Chỉ xem XL",
                IsAdmin = false, DatabasePath = db, Permissions = viewPerms,
                Stores = new List<StoreRecord> { new StoreRecord { Id = storeId, Name = "CH XL" } }
            };

            using (var dlg = new MaterialRegenDialog(viewSess) { SuppressPopup = true })
            {
                ShowDialogOffscreen(dlg);
                try
                {
                    bool locked = !dlg.RunButtonForTest.Enabled
                        && dlg.ViewOnlyLabelForTest.Visible
                        && dlg.ViewOnlyLabelForTest.Text == MaterialRegenConstants.ViewOnlyNote;
                    dlg.RunButtonForTest.PerformClick();
                    Application.DoEvents();
                    bool blocked = locked && !dlg.IsBusy && dlg.LastResultForTest == null && !dlg.StartExecute();
                    Check("Xuất lại dialog §6: chỉ Xem thì khóa nút Thực hiện và hiện dòng chỉ xem",
                        blocked,
                        MrOneLine("runEn=" + dlg.RunButtonForTest.Enabled + ", lbl=" + dlg.ViewOnlyLabelForTest.Text));
                }
                finally { if (!dlg.IsDisposed) dlg.Close(); }
            }
        }
    }
}
