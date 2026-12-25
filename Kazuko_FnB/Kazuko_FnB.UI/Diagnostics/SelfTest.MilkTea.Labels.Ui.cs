using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using FirebirdSql.Data.FirebirdClient;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Services.MilkTea;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Dialogs;
using Kazuko_FnB.UI.Touch;

namespace Kazuko_FnB.UI.Diagnostics
{
    public static partial class SelfTest
    {
        private static void MilkTeaLabelStoreUpgradeAndUiTests(string sourceDb)
        {
            WithClonedMilkTeaDb(sourceDb, "lblui", (db, tempDir) =>
            {
                new ConfigRepository(db).Save(new[]
                {
                    new ConfigChange { Name = ActivityConstants.ConfigKey, DataType = 3, IntValue = ActivityConstants.ConfigEnabledValue }
                }, "selftest");
                SystemConfig.Reload(db);

                var admin = new UserSession
                {
                    UserId = "st-lu-admin", UserName = "st_lu", DisplayName = "Admin LU",
                    IsAdmin = true, DatabasePath = db, Permissions = new FunctionPermissions(true)
                };
                var noPerm = new UserSession
                {
                    UserId = "st-lu-staff", UserName = "st_staff", DisplayName = "Staff LU",
                    IsAdmin = false, DatabasePath = db, Permissions = new FunctionPermissions(false)
                };
                AppSession.Current = admin;
                KitchenStationCache.Invalidate();

                // 1. Nâng cấp _TRASUA.FDB từ phiên bản 1 lên 2: tự tạo TS_TRAM_TEM và giữ nguyên dữ liệu cũ.
                string v1Main = Path.Combine(tempDir, "UPGRADE_V1.FDB");
                string v1Store = MilkTeaStore.PathFor(v1Main);
                CreateV1MilkTeaStoreForTest(v1Store);
                MilkTeaStore.ResetUpgradeCache(v1Main);

                var upgRepo = new MilkTeaLabelSettingRepository(v1Main);
                StationLabelSetting defSetting = upgRepo.LoadForStation("ST-NEW");
                int newVersion = DbHelper.Read(v1Store, conn => DbHelper.Int(DbHelper.Scalar(conn, null, "SELECT MAX(PHIENBAN) FROM TS_PHIENBAN")));
                int keptMon = DbHelper.Read(v1Store, conn => DbHelper.Int(DbHelper.Scalar(conn, null, "SELECT COUNT(*) FROM TS_MON WHERE ID = 'V1-MON'")));
                int keptSize = DbHelper.Read(v1Store, conn => DbHelper.Int(DbHelper.Scalar(conn, null, "SELECT COUNT(*) FROM TS_SIZE WHERE ID = 'V1-SZ'")));
                int hasTramTem = DbHelper.Read(v1Store, conn => DbHelper.Int(DbHelper.Scalar(conn, null, "SELECT COUNT(*) FROM RDB$RELATIONS WHERE RDB$RELATION_NAME = 'TS_TRAM_TEM'")));

                upgRepo.Save(new StationLabelSetting
                {
                    StationId = "ST-UPG", OutputMode = CupLabelOutputMode.Both,
                    LabelSize = CupLabelSize.Size40x30, LabelPrinterName = "XP-4030", ShowPrice = false
                });
                StationLabelSetting reloaded = upgRepo.LoadForStation("ST-UPG");
                Check("Trà sữa [Nâng cấp _TRASUA v1->v2]: tạo bảng TS_TRAM_TEM, nâng PHIENBAN=2, giữ nguyên TS_MON/TS_SIZE cũ và mặc định trạm chưa cài là Ra phiếu/50x30/Hiện giá",
                    newVersion == 2 && hasTramTem == 1 && keptMon == 1 && keptSize == 1
                    && defSetting.OutputMode == CupLabelOutputMode.TicketOnly && defSetting.LabelSize == CupLabelSize.Size50x30 && defSetting.ShowPrice
                    && reloaded.OutputMode == CupLabelOutputMode.Both && reloaded.LabelSize == CupLabelSize.Size40x30
                    && reloaded.LabelPrinterName == "XP-4030" && !reloaded.ShowPrice,
                    SingleLine("ver=" + newVersion + ", tbl=" + hasTramTem + ", mon=" + keptMon + ", sz=" + keptSize));

                // 2. Quyền sửa cấu hình tem ly, lưu vết, và sao lưu/phục hồi giữ nguyên TS_TRAM_TEM.
                var svc = new MilkTeaLabelSettingService(db, isMilkTeaEnabled: true);
                string deniedErr, okErr;
                bool denied = !svc.Save(new StationLabelSetting { StationId = "ST-P", OutputMode = CupLabelOutputMode.LabelOnly }, "Quầy P", out deniedErr, noPerm);
                bool saved = svc.Save(new StationLabelSetting
                {
                    StationId = KitchenStationConstants.DefaultStationId,
                    OutputMode = CupLabelOutputMode.LabelOnly,
                    LabelSize = CupLabelSize.Size40x30,
                    LabelPrinterName = "XP-TEST",
                    ShowPrice = false
                }, KitchenStationConstants.DefaultStationName, out okErr, admin);

                int auditRows = DbHelper.Read(db, conn =>
                    DbHelper.Int(DbHelper.Scalar(conn, null,
                        "SELECT COUNT(*) FROM TLUUVET WHERE CHUCNANG = @F AND NOTE LIKE 'Cập nhật cấu hình tem ly%'",
                        "@F", AuditText.FuncKitchenStation)));

                var bakRepo = new DatabaseBackupRepository();
                string bakPath = Path.Combine(tempDir, "lbl-bak.gbk");
                string restoredDb = Path.Combine(tempDir, "LBL_RESTORED.FDB");
                MilkTeaBackupCompanion.Backup(bakRepo, db, bakPath);
                MilkTeaBackupCompanion.Restore(bakRepo, bakPath, restoredDb);
                StationLabelSetting restoredSet = new MilkTeaLabelSettingRepository(restoredDb).LoadForStation(KitchenStationConstants.DefaultStationId);

                Check("Trà sữa [TS_TRAM_TEM quyền, lưu vết, sao lưu/phục hồi]: chặn người thiếu quyền, ghi lưu vết và phục hồi giữ nguyên cấu hình tem",
                    denied && saved && auditRows > 0
                    && restoredSet.OutputMode == CupLabelOutputMode.LabelOnly
                    && restoredSet.LabelSize == CupLabelSize.Size40x30
                    && restoredSet.LabelPrinterName == "XP-TEST"
                    && !restoredSet.ShowPrice,
                    SingleLine("denied=" + denied + ", saved=" + saved + ", audit=" + auditRows + ", resPrn=" + restoredSet.LabelPrinterName));

                // 3. UI KitchenStationEditDialog & PrinterSetupDialog.StationTab: bản FnB ẩn nhóm Tem ly; bản trà sữa hiện đủ, vừa 1366x768 không cuộn, lưới trạm hiện cách ra tem.
                bool fnbHiddenOk, mtUiOk, gridShowsModeOk;
                KitchenStationEditDialog.MilkTeaUiOverrideForTest = false;
                try
                {
                    string fnbFreshDb = Path.Combine(tempDir, "FNB_ONLY.FDB");
                    var fnbAdmin = new UserSession { UserId = "u", UserName = "u", IsAdmin = true, DatabasePath = fnbFreshDb, Permissions = new FunctionPermissions(true) };
                    using (var dlgFnb = new KitchenStationEditDialog(fnbAdmin, null, new[] { "PRN-1" }))
                        fnbHiddenOk = !dlgFnb.HasLabelSectionForTest && !MilkTeaStore.Exists(fnbFreshDb);
                }
                finally { KitchenStationEditDialog.MilkTeaUiOverrideForTest = null; }

                KitchenStationEditDialog.MilkTeaUiOverrideForTest = true;
                try
                {
                    List<KitchenStation> stations = new KitchenStationService(db).LoadStations();
                    KitchenStation defSt = stations.Find(s => KitchenStationConstants.IsDefaultStation(s.Id));
                    var fakeLblPrn = new FakeCupLabelPrinter();
                    using (var dlgMt = new KitchenStationEditDialog(admin, defSt, new[] { "PRN-1", "XP-TEST" }))
                    {
                        dlgMt.LabelPrinterOverrideForTest = fakeLblPrn;
                        dlgMt.StartPosition = FormStartPosition.Manual;
                        dlgMt.Location = new Point(-32000, -32000);
                        dlgMt.Show();
                        Application.DoEvents();
                        bool fitsHeight = dlgMt.Height <= 728 && !dlgMt.BodyForTest.AutoScroll;
                        dlgMt.TestLabelButtonForTest.PerformClick();
                        Application.DoEvents();
                        mtUiOk = dlgMt.HasLabelSectionForTest && fitsHeight
                            && dlgMt.LabelModeComboForTest.SelectedIndex == (int)CupLabelOutputMode.LabelOnly
                            && dlgMt.LabelSizeComboForTest.SelectedIndex == (int)CupLabelSize.Size40x30
                            && fakeLblPrn.PrintedLabels.Count == 1;
                        dlgMt.Close();
                    }

                    using (var setup = new PrinterSetupDialog(admin, PrinterSetupTab.KitchenStations))
                    {
                        setup.StartPosition = FormStartPosition.Manual;
                        setup.Location = new Point(-32000, -32000);
                        setup.Show();
                        Application.DoEvents();
                        DataGridView g = setup.StationsGridForTest;
                        string modeCell = g.Rows.Count > 0 ? Convert.ToString(g.Rows[0].Cells["colStationMode"].Value ?? "") : "";
                        gridShowsModeOk = modeCell.Contains("Ra tem");
                        setup.Close();
                    }
                }
                finally { KitchenStationEditDialog.MilkTeaUiOverrideForTest = null; }

                Check("Trà sữa [UI cài đặt tem theo trạm]: bản FnB ẩn nhóm Tem ly; bản trà sữa hiện đủ vừa 1366x768 không cuộn, in thử qua bản giả, lưới trạm hiện cách ra tem",
                    fnbHiddenOk && mtUiOk && gridShowsModeOk,
                    SingleLine("fnb=" + fnbHiddenOk + ", mtDlg=" + mtUiOk + ", grid=" + gridShowsModeOk));

                // 4. Sửa tem 0a & 0b:
                // - Chọn Ra tem / Cả hai mà thiếu máy in tem -> chặn TRƯỚC khi lưu trạm, báo "Mời bạn chọn máy in tem.", MilkTeaLabelSettingService.Save cũng chặn.
                // - Thêm trạm mới mà SaveStation xong nhưng SaveLabelSettings lỗi -> hộp vẫn mở, SavedId đã gán, bắn sự kiện Saved, bấm Lưu lần 2 là cập nhật không trùng trạm.
                string svcMissingErr1, svcMissingErr2;
                bool svcBlocksLabelOnly = !svc.Save(new StationLabelSetting { StationId = "ST-X", OutputMode = CupLabelOutputMode.LabelOnly, LabelPrinterName = "" }, "Trạm X", out svcMissingErr1, admin)
                    && svcMissingErr1 == MilkTeaLabelSettingService.MissingLabelPrinterMessage;
                bool svcBlocksBoth = !svc.Save(new StationLabelSetting { StationId = "ST-X", OutputMode = CupLabelOutputMode.Both, LabelPrinterName = "   " }, "Trạm X", out svcMissingErr2, admin)
                    && svcMissingErr2 == MilkTeaLabelSettingService.MissingLabelPrinterMessage;

                bool uiBlocksMissingPrinter = false;
                bool retrySavesUpdateNotDup = false;
                KitchenStationEditDialog.MilkTeaUiOverrideForTest = true;
                try
                {
                    var stSvc = new KitchenStationService(db);
                    int beforeCount = stSvc.LoadStations().Count;
                    string blockedName = "Trạm thiếu máy tem " + Guid.NewGuid().ToString("N").Substring(0, 5);
                    using (var dlgBlock = new KitchenStationEditDialog(admin, null, new[] { "XP-OK" }))
                    {
                        dlgBlock.StartPosition = FormStartPosition.Manual;
                        dlgBlock.Location = new Point(-32000, -32000);
                        dlgBlock.Show();
                        Application.DoEvents();
                        dlgBlock.NameBoxForTest.Text = blockedName;
                        dlgBlock.LabelModeComboForTest.SelectedIndex = (int)CupLabelOutputMode.LabelOnly;
                        dlgBlock.LabelPrinterComboForTest.SelectedIndex = 0; // rỗng
                        dlgBlock.SaveButtonForTest.PerformClick();
                        Application.DoEvents();
                        int afterBlockCount = stSvc.LoadStations().Count;
                        uiBlocksMissingPrinter = afterBlockCount == beforeCount
                            && dlgBlock.LastLabelWarningForTest == MilkTeaLabelSettingService.MissingLabelPrinterMessage
                            && string.IsNullOrEmpty(dlgBlock.SavedId);
                        dlgBlock.Close();
                    }

                    string retryName = "Trạm lưu 2 lần " + Guid.NewGuid().ToString("N").Substring(0, 5);
                    int savedEvents = 0;
                    string firstSavedId = null;
                    string secondSavedId = null;
                    using (var dlgRetry = new KitchenStationEditDialog(admin, null, new[] { "XP-RETRY" }))
                    {
                        dlgRetry.Saved += delegate { savedEvents++; };
                        dlgRetry.SaveLabelOverrideForTest = _ => "Giả lập lỗi lưu cấu hình tem.";
                        dlgRetry.StartPosition = FormStartPosition.Manual;
                        dlgRetry.Location = new Point(-32000, -32000);
                        dlgRetry.Show();
                        Application.DoEvents();
                        dlgRetry.NameBoxForTest.Text = retryName;
                        dlgRetry.LabelModeComboForTest.SelectedIndex = (int)CupLabelOutputMode.LabelOnly;
                        dlgRetry.LabelPrinterComboForTest.SelectedIndex = 1; // XP-RETRY
                        dlgRetry.SaveButtonForTest.PerformClick();
                        Application.DoEvents();
                        firstSavedId = dlgRetry.SavedId;
                        bool stayedOpenAfterErr = !dlgRetry.IsDisposed && dlgRetry.Visible && !string.IsNullOrEmpty(firstSavedId) && savedEvents == 1;

                        // Lần Lưu 2: bỏ giả lập lỗi -> cập nhật chính trạm đó, không thêm trùng.
                        dlgRetry.SaveLabelOverrideForTest = null;
                        dlgRetry.SaveButtonForTest.PerformClick();
                        Application.DoEvents();
                        secondSavedId = dlgRetry.SavedId;
                        List<KitchenStation> matchedStations = stSvc.LoadStations().FindAll(s => s.Name == retryName);
                        StationLabelSetting savedLbl = new MilkTeaLabelSettingService(db, true).LoadForStation(firstSavedId);
                        retrySavesUpdateNotDup = stayedOpenAfterErr
                            && secondSavedId == firstSavedId
                            && matchedStations.Count == 1
                            && savedLbl.OutputMode == CupLabelOutputMode.LabelOnly
                            && savedLbl.LabelPrinterName == "XP-RETRY";
                        if (!dlgRetry.IsDisposed)
                            dlgRetry.Close();
                    }
                }
                finally { KitchenStationEditDialog.MilkTeaUiOverrideForTest = null; }

                Check("Trà sữa [0b Chặn thiếu máy in tem]: hộp sửa trạm chặn trước khi lưu trạm và MilkTeaLabelSettingService.Save báo 'Mời bạn chọn máy in tem.'",
                    svcBlocksLabelOnly && svcBlocksBoth && uiBlocksMissingPrinter,
                    SingleLine("svcLO=" + svcBlocksLabelOnly + ", svcBoth=" + svcBlocksBoth + ", ui=" + uiBlocksMissingPrinter));

                Check("Trà sữa [0a Lỗi lưu tem sau khi lưu trạm]: gán _station.Id/SavedId và báo màn cha, bấm Lưu lần 2 cập nhật đúng trạm không nhân đôi",
                    retrySavesUpdateNotDup,
                    SingleLine("retryOk=" + retrySavesUpdateNotDup));

                // 5. Sửa tem 0c: KitchenPrintDialog và TouchKitchenPrintDialog cho trạm chỉ ra tem thiếu máy in phiếu.
                VerifyLabelOnlyKitchenDialogsUi(db, admin);
            });
        }

        private static void VerifyLabelOnlyKitchenDialogsUi(string db, UserSession admin)
        {
            ConfigureOrderTestConfig(db);
            KitchenStationCache.Invalidate();
            string tag = "L0C-" + Guid.NewGuid().ToString("N").Substring(0, 5);
            string storeId = DbHelper.Read(db, conn => DbHelper.Str(DbHelper.Scalar(conn, null, "SELECT FIRST 1 ID FROM DCUAHANG WHERE STATUS = 30")));
            string unitId = DbHelper.Read(db, conn => DbHelper.Str(DbHelper.Scalar(conn, null, "SELECT FIRST 1 ID FROM DDONVITINH WHERE STATUS = 30")));
            string groupId = DbHelper.Read(db, conn => DbHelper.Str(DbHelper.Scalar(conn, null, "SELECT FIRST 1 ID FROM DNHOMMATHANG WHERE STATUS = 30 AND COALESCE(DLOAIDOID, '1') = '1'")));
            string whId = DbHelper.NewId(), areaId = DbHelper.NewId(), tbId = DbHelper.NewId();
            BookingExec(db, "INSERT INTO DKHOHANG (ID, NAME, STATUS, DCUAHANGID, CHOPHEPAMKHO, USERCREATEDID, TIMECREATED) VALUES (@I, @N, 30, @S, 30, 'selftest', CURRENT_TIMESTAMP)", "@I", whId, "@N", "Kho " + tag, "@S", storeId);
            InsertOrderTestArea(db, areaId, "KV " + tag, whId, "1");
            InsertOrderTestTable(db, tbId, "B-" + tag, areaId);

            string idCup = DbHelper.NewId(), idCake = DbHelper.NewId();
            InsertOrderTestItem(db, idCup, unitId, groupId, "1", tag + "-M", "Trà sữa M " + tag, 30000m, 30000m, 10000m);
            InsertOrderTestItem(db, idCake, unitId, groupId, "0", tag + "-CK", "Bánh " + tag, 20000m, 20000m, 8000m);

            var stSvc = new KitchenStationService(db);
            string stErr, lblErr;
            string stId = stSvc.SaveStation(new KitchenStation { Name = "Quầy tem " + tag, PrinterName = "", Copies = 1, Active = true, DisplayMode = KitchenDisplayMode.Paper }, out stErr);
            stSvc.SaveGroupSetting(groupId, stId, null);
            new MilkTeaLabelSettingService(db, true).Save(new StationLabelSetting
            {
                StationId = stId, OutputMode = CupLabelOutputMode.LabelOnly, LabelSize = CupLabelSize.Size50x30, LabelPrinterName = "XP-LABEL-0C", ShowPrice = true
            }, "Quầy tem " + tag, out lblErr, admin);

            var mtSvc = new MilkTeaService(db, true);
            MilkTeaProductSaveResult pRes = mtSvc.SaveProduct(new MilkTeaProduct
            {
                Name = "Trà sữa " + tag, UsesSugar = true, UsesIce = true,
                Sizes = new List<MilkTeaSize> { new MilkTeaSize { ProductId = idCup, SizeName = "M", IsDefault = true } }
            }, admin);
            MilkTeaCatalogSnapshot cat = mtSvc.LoadCatalog(forSale: false);
            MilkTeaProduct mtProd = cat.Products.Find(p => p.Id == pRes.SavedId);
            MilkTeaOption s50 = cat.Options.Find(o => o.Group == MilkTeaOptionGroupKind.Sugar && o.Name == "50%");
            MilkTeaOption iLess = cat.Options.Find(o => o.Group == MilkTeaOptionGroupKind.Ice && o.Name == "Ít đá");

            var ts = new TableService(admin);
            ServiceOpResult open = ts.OpenTable(tbId);
            string billId = open.Bill.Id;
            ts.AddCup(billId, tbId, new MilkTeaCupChoice { Product = mtProd, Size = mtProd.Sizes[0], SugarOption = s50, IceOption = iLess, CupCount = 1m });

            bool deskLabelOnlyOk = false, touchLabelOnlyOk = false;
            bool deskMixedWarnOk = false, touchMixedWarnOk = false;
            KitchenPrintDialog.MilkTeaLabelsUiOverrideForTest = true;
            TouchKitchenPrintDialog.MilkTeaLabelsUiOverrideForTest = true;
            try
            {
                ThemeTokens t = ThemeManager.Current;
                // Ca 1: mọi món đều ra tem -> hiện "Ra tem: XP-LABEL-0C", "Sẵn sàng", không tô đỏ.
                using (var dlg = new KitchenPrintDialog(ts, admin, billId, new[] { "OTHER" }, true, ""))
                {
                    DataGridViewRow row = dlg.StationGridForTest.Rows[0];
                    string prnCell = Convert.ToString(row.Cells["colPrinter"].Value ?? "");
                    string stCell = Convert.ToString(row.Cells["colStatus"].Value ?? "");
                    Label hdr = null;
                    foreach (Control c in dlg.TabsForTest.TabPages[0].Controls)
                    {
                        if (c is Label) { hdr = (Label)c; break; }
                    }
                    deskLabelOnlyOk = prnCell == "Ra tem: XP-LABEL-0C"
                        && stCell == "Sẵn sàng"
                        && row.DefaultCellStyle.ForeColor != t.Danger
                        && hdr != null && hdr.Text.Contains("Ra tem: XP-LABEL-0C") && hdr.ForeColor != t.Danger
                        && dlg.PrintButtonForTest.Enabled;
                }
                using (var tdlg = new TouchKitchenPrintDialog(ts, admin, billId, new[] { "OTHER" }, true, ""))
                {
                    TouchGridTile tile = tdlg.StationGridForTest.GetItemAt(0);
                    touchLabelOnlyOk = tile != null
                        && (tile.Subtitle ?? "").Contains("Ra tem: XP-LABEL-0C")
                        && (tile.Subtitle ?? "").Contains("Sẵn sàng")
                        && tile.BackColor == TouchPalette.StationReadyBack
                        && tdlg.StationInfoLabelForTest.Text.Contains("Ra tem: XP-LABEL-0C")
                        && tdlg.StationInfoLabelForTest.ForeColor != TouchPalette.StationWarnFore
                        && tdlg.PrintButtonForTest.Enabled;
                }

                // Ca 2: thêm món thường (cần ra phiếu mà thiếu máy in phiếu) -> vẫn cảnh báo "Thiếu máy in" và tô đỏ.
                ts.AddItem(billId, tbId, idCake, 1m);
                using (var dlg2 = new KitchenPrintDialog(ts, admin, billId, new[] { "OTHER" }, true, ""))
                {
                    DataGridViewRow row = dlg2.StationGridForTest.Rows[0];
                    string stCell = Convert.ToString(row.Cells["colStatus"].Value ?? "");
                    deskMixedWarnOk = stCell == "Thiếu máy in" && row.DefaultCellStyle.ForeColor == t.Danger;
                }
                using (var tdlg2 = new TouchKitchenPrintDialog(ts, admin, billId, new[] { "OTHER" }, true, ""))
                {
                    TouchGridTile tile = tdlg2.StationGridForTest.GetItemAt(0);
                    touchMixedWarnOk = tile != null
                        && tile.Subtitle == "Thiếu máy in"
                        && tile.BackColor == TouchPalette.StationWarnBack
                        && tdlg2.StationInfoLabelForTest.ForeColor == TouchPalette.StationWarnFore;
                }
            }
            finally
            {
                KitchenPrintDialog.MilkTeaLabelsUiOverrideForTest = null;
                TouchKitchenPrintDialog.MilkTeaLabelsUiOverrideForTest = null;
            }

            Check("Trà sữa [0c Hộp in bếp trạm chỉ tem]: mọi món ra tem hiện 'Ra tem: <máy>', 'Sẵn sàng', không tô đỏ; còn món thường thiếu máy phiếu vẫn báo 'Thiếu máy in' đỏ",
                deskLabelOnlyOk && touchLabelOnlyOk && deskMixedWarnOk && touchMixedWarnOk,
                SingleLine("deskLO=" + deskLabelOnlyOk + ", touchLO=" + touchLabelOnlyOk + ", deskMix=" + deskMixedWarnOk + ", touchMix=" + touchMixedWarnOk));
        }

        private static void CreateV1MilkTeaStoreForTest(string storePath)
        {
            FbConnection.CreateDatabase(KazukoConnection.BuildConnectionString(storePath), 8192, true, false);
            const string utf = " CHARACTER SET UTF8";
            string[] v1Sql =
            {
                "CREATE TABLE TS_PHIENBAN (PHIENBAN INTEGER NOT NULL)",
                "CREATE TABLE TS_MON (ID VARCHAR(40)" + utf + " NOT NULL PRIMARY KEY, TEN VARCHAR(200)" + utf + " NOT NULL, SIMAGEID VARCHAR(40)" + utf + ", THUTU INTEGER NOT NULL, DANGDUNG SMALLINT NOT NULL, DUNGDUONG SMALLINT NOT NULL, DUNGDA SMALLINT NOT NULL)",
                "CREATE TABLE TS_SIZE (ID VARCHAR(40)" + utf + " NOT NULL PRIMARY KEY, MONID VARCHAR(40)" + utf + " NOT NULL, DMATHANGID VARCHAR(40)" + utf + " NOT NULL, TENSIZE VARCHAR(100)" + utf + " NOT NULL, THUTU INTEGER NOT NULL, MACDINH SMALLINT NOT NULL)",
                "CREATE TABLE TS_NHOMLUACHON (NHOM INTEGER NOT NULL PRIMARY KEY, TEN VARCHAR(100)" + utf + " NOT NULL, BATBUOC SMALLINT NOT NULL)",
                "CREATE TABLE TS_LUACHON (ID VARCHAR(40)" + utf + " NOT NULL PRIMARY KEY, NHOM INTEGER NOT NULL, TEN VARCHAR(100)" + utf + " NOT NULL, THUTU INTEGER NOT NULL, MACDINH SMALLINT NOT NULL)",
                "CREATE TABLE TS_TOPPING (DMATHANGID VARCHAR(40)" + utf + " NOT NULL PRIMARY KEY, THUTU INTEGER NOT NULL, TOIDA INTEGER NOT NULL)",
                "CREATE TABLE TS_MON_TOPPING (MONID VARCHAR(40)" + utf + " NOT NULL, DMATHANGID VARCHAR(40)" + utf + " NOT NULL, CONSTRAINT TS_MON_TOPPING_PK PRIMARY KEY (MONID, DMATHANGID))",
                "INSERT INTO TS_PHIENBAN (PHIENBAN) VALUES (1)",
                "INSERT INTO TS_MON (ID, TEN, THUTU, DANGDUNG, DUNGDUONG, DUNGDA) VALUES ('V1-MON', 'Trà sữa v1', 1, 1, 1, 1)",
                "INSERT INTO TS_SIZE (ID, MONID, DMATHANGID, TENSIZE, THUTU, MACDINH) VALUES ('V1-SZ', 'V1-MON', 'MH-V1', 'M', 1, 1)"
            };
            using (FbConnection conn = KazukoConnection.Open(storePath))
            {
                foreach (string sql in v1Sql)
                {
                    using (FbTransaction tx = DbHelper.BeginWrite(conn))
                    {
                        DbHelper.Exec(conn, tx, sql);
                        tx.Commit();
                    }
                }
            }
        }
    }
}
