using System;
using System.Collections.Generic;
using System.IO;
using System.Windows.Forms;
using FirebirdSql.Data.FirebirdClient;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.UI.Dialogs;
using Kazuko_FnB.UI.Printing;

namespace Kazuko_FnB.UI.Diagnostics
{
    public static partial class SelfTest
    {
        /// <summary>
        /// Kiểm thử tự động chức năng Trạm chế biến mặc định (docs/specs/tram-mac-dinh.md §1–§5).
        /// Dữ liệu thử trên DB chính được dọn sạch trong finally; ca kiểm xóa file _TRAM.FDB chạy trên thư mục tạm riêng.
        /// </summary>
        private static void DefaultStationTests(string db)
        {
            string tempDir = Path.Combine(Path.GetTempPath(), "kazuko-defst-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tempDir);
            try
            {
                DefaultStationCreationAndEditTests(tempDir);
                DefaultStationRoutingAndPrinterTests(db);
                DefaultStationAlertUiTests(db, tempDir);
                DefaultStationNoPrintTests(db);
            }
            finally
            {
                KitchenStationCache.Invalidate();
                try { FbConnection.ClearAllPools(); } catch { }
                try
                {
                    if (Directory.Exists(tempDir))
                        Directory.Delete(tempDir, true);
                }
                catch
                {
                }
            }
        }

        private static void DefaultStationCreationAndEditTests(string tempDir)
        {
            // Tiêu chí 1: không có _TRAM.FDB -> mở tab trạm có đúng 1 "Trạm chế biến mặc định", mở lại không sinh thêm;
            // quán đã có trạm -> tự thêm trạm mặc định xếp cuối, không ghi đè khi đã sửa; lỗi tạo không văng.
            string freshDb = Path.Combine(tempDir, "FRESH.FDB");
            var freshSession = new UserSession
            {
                UserId = "selftest-ds-1",
                UserName = "ds_admin",
                DisplayName = "Admin DS",
                IsAdmin = true,
                DatabasePath = freshDb,
                Permissions = new FunctionPermissions(true)
            };
            var store = new MemoryKitchenPrinterStore("PRN-A", "PRN-B");
            bool createdOnceOk = false;
            bool reopenNoDupOk = false;
            string createDetail = "";

            using (var dlg1 = new PrinterSetupDialog(freshSession, PrinterSetupTab.KitchenStations, store, new List<AreaRow>()))
            {
                ShowFormOffscreen(dlg1, dlg1.Size);
                try
                {
                    DataGridView g = dlg1.StationsGridForTest;
                    var st0 = g.Rows.Count == 1 ? g.Rows[0].Tag as KitchenStation : null;
                    createdOnceOk = g.Rows.Count == 1 && st0 != null
                        && st0.Id == KitchenStationConstants.DefaultStationId
                        && st0.Name == KitchenStationConstants.DefaultStationName
                        && st0.DisplayMode == KitchenDisplayMode.Paper
                        && st0.Copies == 1 && st0.Active && string.IsNullOrEmpty(st0.PrinterName)
                        && Convert.ToString(g.Rows[0].Cells["colStationName"].Value) == KitchenStationConstants.DefaultStationName
                        && Convert.ToString(g.Rows[0].Cells["colStationPrinter"].Value) == KitchenStationConstants.WindowsDefaultPrinterLabel
                        && Convert.ToString(g.Rows[0].Cells["colStationCopies"].Value) == "1"
                        && Convert.ToString(g.Rows[0].Cells["colStationActive"].Value) == "Có";
                    createDetail = "rows1=" + g.Rows.Count + ", prn=" + (g.Rows.Count > 0 ? Convert.ToString(g.Rows[0].Cells["colStationPrinter"].Value) : "");
                }
                finally { if (!dlg1.IsDisposed) dlg1.Close(); }
            }

            using (var dlg2 = new PrinterSetupDialog(freshSession, PrinterSetupTab.KitchenStations, store, new List<AreaRow>()))
            {
                ShowFormOffscreen(dlg2, dlg2.Size);
                try
                {
                    reopenNoDupOk = dlg2.StationsGridForTest.Rows.Count == 1;
                }
                finally { if (!dlg2.IsDisposed) dlg2.Close(); }
            }

            // Quán đã có trạm -> tự thêm TRAM_MAC_DINH xếp cuối và không ghi đè sau khi đổi tên.
            string existDb = Path.Combine(tempDir, "EXIST.FDB");
            var existRepo = new KitchenStationRepository(existDb);
            string err;
            string existingBepId = existRepo.SaveStation(new KitchenStation { Name = "Bếp cũ", PrinterName = "PRN-A", Copies = 1, Active = true }, out err);
            List<KitchenStation> existLoaded = existRepo.LoadStations();
            bool existingShopLastOk = !string.IsNullOrEmpty(existingBepId)
                && existLoaded.Count == 2
                && existLoaded[0].Id == existingBepId
                && existLoaded[1].Id == KitchenStationConstants.DefaultStationId
                && existLoaded[1].SortOrder > existLoaded[0].SortOrder;

            // Lỗi tạo file (đặt thư mục trùng tên _TRAM.FDB) -> không văng, trả danh sách rỗng.
            string lockedDb = Path.Combine(tempDir, "LOCKED.FDB");
            Directory.CreateDirectory(KitchenStationStore.PathFor(lockedDb));
            bool createErrorSafe = false;
            try
            {
                List<KitchenStation> lockedStations = new KitchenStationService(lockedDb).LoadStations();
                createErrorSafe = lockedStations != null && lockedStations.Count == 0;
            }
            catch
            {
                createErrorSafe = false;
            }

            Check("Trạm mặc định [Nghiệm thu 1]: tự tạo đúng 1 trạm mặc định khi chưa có _TRAM.FDB, mở lại không sinh thêm, quán đã có trạm xếp cuối, tạo lỗi không văng",
                createdOnceOk && reopenNoDupOk && existingShopLastOk && createErrorSafe,
                SingleLine(createDetail + ", reopen=" + reopenNoDupOk + ", existLast=" + existingShopLastOk + ", errSafe=" + createErrorSafe));

            // Tiêu chí 2: không xóa, không tắt được trạm mặc định (repo/service/UI); đổi tên, máy in, số liên, chế độ nhận món lưu được.
            var freshSvc = new KitchenStationService(freshDb);
            var freshRepo = new KitchenStationRepository(freshDb);
            string delSvcErr = freshSvc.DeleteStation(KitchenStationConstants.DefaultStationId);
            string delRepoErr = freshRepo.DeleteStation(KitchenStationConstants.DefaultStationId);

            KitchenStation defCurrent = freshSvc.LoadStation(KitchenStationConstants.DefaultStationId);
            string deactSvcErr;
            string deactSvcId = freshSvc.SaveStation(new KitchenStation
            {
                Id = KitchenStationConstants.DefaultStationId,
                Name = defCurrent.Name,
                PrinterName = defCurrent.PrinterName,
                Copies = defCurrent.Copies,
                Active = false,
                DisplayMode = defCurrent.DisplayMode
            }, out deactSvcErr);
            string deactRepoErr;
            string deactRepoId = freshRepo.SaveStation(new KitchenStation
            {
                Id = KitchenStationConstants.DefaultStationId,
                Name = defCurrent.Name,
                PrinterName = defCurrent.PrinterName,
                Copies = defCurrent.Copies,
                Active = false,
                DisplayMode = defCurrent.DisplayMode
            }, out deactRepoErr);

            // Kiểm UI nút Xóa mờ khi chọn trạm mặc định, sáng khi chọn trạm thường.
            string normalId = freshSvc.SaveStation(new KitchenStation { Name = "Bếp phụ", PrinterName = "PRN-B", Copies = 1, Active = true }, out err);
            bool deleteBtnDisabledForDefault = false;
            bool deleteBtnEnabledForNormal = false;
            using (var dlg = new PrinterSetupDialog(freshSession, PrinterSetupTab.KitchenStations, store, new List<AreaRow>()))
            {
                ShowFormOffscreen(dlg, dlg.Size);
                try
                {
                    DataGridView g = dlg.StationsGridForTest;
                    for (int r = 0; r < g.Rows.Count; r++)
                    {
                        var st = g.Rows[r].Tag as KitchenStation;
                        g.ClearSelection();
                        g.Rows[r].Selected = true;
                        g.CurrentCell = g.Rows[r].Cells[0];
                        Application.DoEvents();
                        if (st != null && KitchenStationConstants.IsDefaultStation(st.Id))
                            deleteBtnDisabledForDefault = !dlg.DeleteStationButtonForTest.Enabled;
                        else if (st != null && st.Id == normalId)
                            deleteBtnEnabledForNormal = dlg.DeleteStationButtonForTest.Enabled;
                    }
                }
                finally { if (!dlg.IsDisposed) dlg.Close(); }
            }

            // Kiểm hộp sửa: ô "Đang dùng" khóa + tích sẵn; máy in trống hiện "Mặc định của Windows"; đổi tên/máy in/số liên lưu được và chọn lại mục đầu lưu chuỗi rỗng.
            bool editLockedAndLabelOk = false;
            bool editSavedOk = false;
            bool editResetToWinDefaultOk = false;
            KitchenStation defBeforeEdit = freshSvc.LoadStation(KitchenStationConstants.DefaultStationId);
            using (var editDlg = new KitchenStationEditDialog(freshSession, defBeforeEdit, new[] { "PRN-A", "PRN-B" }))
            {
                ShowFormOffscreen(editDlg, editDlg.Size);
                try
                {
                    editLockedAndLabelOk = editDlg.ActiveCheckForTest.Checked
                        && !editDlg.ActiveCheckForTest.Enabled
                        && editDlg.PrinterComboForTest.SelectedIndex == 0
                        && Convert.ToString(editDlg.PrinterComboForTest.SelectedItem) == KitchenStationConstants.WindowsDefaultPrinterLabel;

                    editDlg.NameBoxForTest.Text = "Quầy chế biến chung";
                    editDlg.PrinterComboForTest.SelectedIndex = 1; // PRN-A
                    editDlg.CopiesBoxForTest.Value = 2;
                    editDlg.SaveButtonForTest.PerformClick();
                    Application.DoEvents();
                }
                finally { if (!editDlg.IsDisposed) editDlg.Close(); }
            }
            KitchenStation defAfterEdit = freshSvc.LoadStation(KitchenStationConstants.DefaultStationId);
            List<KitchenStation> reloadAfterEdit = freshSvc.LoadStations();
            KitchenStation defReloaded = reloadAfterEdit.Find(s => KitchenStationConstants.IsDefaultStation(s.Id));
            editSavedOk = defAfterEdit != null
                && defAfterEdit.Name == "Quầy chế biến chung"
                && defAfterEdit.PrinterName == "PRN-A"
                && defAfterEdit.Copies == 2
                && defAfterEdit.Active
                && defReloaded != null && defReloaded.Name == "Quầy chế biến chung";

            using (var editDlg2 = new KitchenStationEditDialog(freshSession, defAfterEdit, new[] { "PRN-A", "PRN-B" }))
            {
                ShowFormOffscreen(editDlg2, editDlg2.Size);
                try
                {
                    editDlg2.PrinterComboForTest.SelectedIndex = 0; // Mặc định của Windows
                    editDlg2.SaveButtonForTest.PerformClick();
                    Application.DoEvents();
                }
                finally { if (!editDlg2.IsDisposed) editDlg2.Close(); }
            }
            KitchenStation defReset = freshSvc.LoadStation(KitchenStationConstants.DefaultStationId);
            editResetToWinDefaultOk = defReset != null && defReset.PrinterName == "" && defReset.Active;

            Check("Trạm mặc định [Nghiệm thu 2]: chặn xóa và tắt Đang dùng ở repo/service/UI; đổi tên, máy in, số liên lưu được và không bị ghi đè",
                delSvcErr != null && delRepoErr != null
                && deactSvcId == null && deactSvcErr != null
                && deactRepoId == null && deactRepoErr != null
                && deleteBtnDisabledForDefault && deleteBtnEnabledForNormal
                && editLockedAndLabelOk && editSavedOk && editResetToWinDefaultOk,
                SingleLine("del=" + (delSvcErr != null) + "/" + (delRepoErr != null)
                    + ", deact=" + (deactSvcId == null) + "/" + (deactRepoId == null)
                    + ", btn=" + deleteBtnDisabledForDefault + "/" + deleteBtnEnabledForNormal
                    + ", edit=" + editLockedAndLabelOk + "/" + editSavedOk + "/" + editResetToWinDefaultOk));
        }

        private static void DefaultStationRoutingAndPrinterTests(string db)
        {
            var cfgRepo = new ConfigRepository(db);
            bool oldUseKitchen = SystemConfig.SuDungChucNangInXuongBep;
            bool oldIncludePrice = SystemConfig.InDonGiaTrenMauInBep;
            int oldCopies = SystemConfig.SoLienInCheBien;
            bool oldOnePerSlip = SystemConfig.InMoiDoRa1To;
            bool oldExtraCounter = SystemConfig.InThem1LienTaiQuay;

            var admin = new UserSession
            {
                UserId = "selftest-ds-route",
                UserName = "ds_route",
                DisplayName = "Thu Ngan DS",
                IsAdmin = true,
                DatabasePath = db,
                Permissions = new FunctionPermissions(true)
            };
            var svc = new TableService(admin);
            var stationSvc = new KitchenStationService(db);
            ServicePrintFixture fx = SeedServicePrintFixture(db);
            KitchenStation savedDefault = null;
            string stBepId = null;
            string stOffId = null;

            try
            {
                SetPrintConfigInt(db, cfgRepo, fx, "SuDungChucNangInXuongBep", 30);
                SetPrintConfigInt(db, cfgRepo, fx, "InDonGiaTrenMauInBep", 0);
                SetPrintConfigInt(db, cfgRepo, fx, "SoLienInCheBien", 1);
                SetPrintConfigInt(db, cfgRepo, fx, "InMoiDoRa1To", 0);
                SetPrintConfigInt(db, cfgRepo, fx, "InThem1LienTaiQuay", 0);

                // Đảm bảo trạm mặc định đang ở trạng thái máy in trống, in giấy.
                stationSvc.LoadStations();
                KitchenStation curDef = stationSvc.LoadStation(KitchenStationConstants.DefaultStationId);
                if (curDef != null)
                {
                    savedDefault = new KitchenStation
                    {
                        Id = curDef.Id,
                        Name = curDef.Name,
                        PrinterName = curDef.PrinterName,
                        Copies = curDef.Copies,
                        Active = curDef.Active,
                        DisplayMode = curDef.DisplayMode
                    };
                    string defErr;
                    stationSvc.SaveStation(new KitchenStation
                    {
                        Id = KitchenStationConstants.DefaultStationId,
                        Name = curDef.Name,
                        PrinterName = "",
                        Copies = 1,
                        Active = true,
                        DisplayMode = KitchenDisplayMode.Paper
                    }, out defErr);
                }

                string err;
                stBepId = stationSvc.SaveStation(new KitchenStation { Name = "Bếp MD " + fx.Tag, PrinterName = "PRN-BEP-MD", Copies = 1, Active = true }, out err);
                stOffId = stationSvc.SaveStation(new KitchenStation { Name = "Bar Tắt MD " + fx.Tag, PrinterName = "PRN-BAR-MD", Copies = 1, Active = false }, out err);
                stationSvc.SaveGroupSetting(fx.GroupFoodId, stBepId, null);
                stationSvc.SaveGroupSetting(fx.GroupDrinkId, stOffId, null);
                stationSvc.SaveGroupSetting(fx.GroupServiceId, null, null);
                KitchenStationCache.Invalidate();

                // Tiêu chí 3: bill có món nhóm đã gán Bếp và món nhóm chưa gán -> 2 phiếu, món chưa gán về trạm mặc định.
                ServiceOpResult open3 = svc.OpenTable(fx.Table1Id, true, null);
                fx.CreatedBillIds.Add(open3.Bill.Id);
                svc.AddItem(open3.Bill.Id, fx.Table1Id, fx.ProdFoodId, 1m, 120000m);
                svc.AddItem(open3.Bill.Id, fx.Table1Id, fx.ProdServiceId, 2m, 10000m);

                KitchenPrintPlan plan3 = svc.BuildKitchenPrintPlan(open3.Bill.Id, new[] { "PRN-BEP-MD", "WIN-DEF-PRN" }, "WIN-DEF-PRN");
                KitchenPrintBatch bBep = plan3.Batches.Find(b => b.StationId == stBepId);
                KitchenPrintBatch bDef = plan3.Batches.Find(b => b.StationId == KitchenStationConstants.DefaultStationId);
                KitchenStationSnapshot snap = KitchenStationCache.GetSnapshot(db);
                bool emptyGroupRouted = snap.ResolveStationId("") == KitchenStationConstants.DefaultStationId
                    && snap.ResolveStationId(null) == KitchenStationConstants.DefaultStationId;

                Check("Trạm mặc định [Nghiệm thu 3]: bill có món nhóm đã gán Bếp và món nhóm chưa gán sinh 2 phiếu, món chưa gán hoặc rỗng nhóm về trạm mặc định",
                    plan3.Ok && plan3.Batches.Count == 2 && plan3.SkippedItemCount == 0
                    && bBep != null && bBep.Items.Count == 1 && bBep.Items[0].ItemName.Contains("Pho Bo PRT")
                    && bDef != null && bDef.Items.Count == 1 && bDef.Items[0].ItemName.Contains("Khan Lanh PRT")
                    && emptyGroupRouted,
                    SingleLine("batches=" + plan3.Batches.Count + ", skipped=" + plan3.SkippedItemCount + ", emptyGrp=" + emptyGroupRouted));

                // Tiêu chí 4: nhóm gán trạm đang tắt (hoặc trạm không còn) -> món về trạm mặc định; hộp sửa nhóm vẫn giữ cấu hình đã lưu.
                ServiceOpResult open4 = svc.OpenTable(fx.Table2Id, true, null);
                fx.CreatedBillIds.Add(open4.Bill.Id);
                svc.AddItem(open4.Bill.Id, fx.Table2Id, fx.ProdDrinkId, 1m, 40000m);

                KitchenPrintPlan plan4 = svc.BuildKitchenPrintPlan(open4.Bill.Id, new[] { "PRN-BEP-MD", "WIN-DEF-PRN" }, "WIN-DEF-PRN");
                var orphanSnap = new KitchenStationSnapshot(
                    new List<KitchenStation> { new KitchenStation { Id = KitchenStationConstants.DefaultStationId, Name = KitchenStationConstants.DefaultStationName, Active = true } },
                    new Dictionary<string, ProductGroupStationSetting>(StringComparer.Ordinal)
                    {
                        { "G-ORPHAN", new ProductGroupStationSetting { GroupId = "G-ORPHAN", StationId = "ST-DELETED" } }
                    },
                    null);
                bool deletedStationRouted = orphanSnap.ResolveStationId("G-ORPHAN") == KitchenStationConstants.DefaultStationId;
                ProductGroupStationSetting savedDrinkSetting = stationSvc.LoadGroupSetting(fx.GroupDrinkId);
                bool groupSettingKept = savedDrinkSetting != null && savedDrinkSetting.StationId == stOffId;

                Check("Trạm mặc định [Nghiệm thu 4]: nhóm gán trạm đang tắt hoặc không còn định tuyến về trạm mặc định và giữ nguyên cấu hình nhóm đã lưu",
                    plan4.Ok && plan4.Batches.Count == 1
                    && plan4.Batches[0].StationId == KitchenStationConstants.DefaultStationId
                    && plan4.Batches[0].Items.Count == 1 && plan4.Batches[0].Items[0].ItemName.Contains("Tra Dao PRT")
                    && deletedStationRouted && groupSettingKept,
                    SingleLine("batches=" + plan4.Batches.Count + ", orphan=" + deletedStationRouted + ", kept=" + groupSettingKept));

                // Tiêu chí 5: máy in trạm mặc định để trống -> dùng máy in mặc định Windows, không báo thiếu;
                // không có máy in mặc định Windows -> báo thiếu; đã chọn máy không tồn tại -> báo thiếu (không tự đổi); trạm thường để trống -> báo thiếu; in thử theo cùng luật.
                bool batchWinDefOk = bDef != null && !bDef.PrinterMissing && bDef.PrinterName == "WIN-DEF-PRN";
                KitchenPrintPlan noWinDefPlan = svc.BuildKitchenPrintPlan(open4.Bill.Id, new[] { "PRN-BEP-MD" }, "");
                bool noWinDefMissing = noWinDefPlan.Ok && noWinDefPlan.Batches.Count == 1 && noWinDefPlan.Batches[0].PrinterMissing;

                var defExplicitMissing = new KitchenStation
                {
                    Id = KitchenStationConstants.DefaultStationId,
                    Name = KitchenStationConstants.DefaultStationName,
                    PrinterName = "PRN-NOT-INSTALLED",
                    Copies = 1,
                    Active = true,
                    DisplayMode = KitchenDisplayMode.Paper
                };
                var normalEmpty = new KitchenStation
                {
                    Id = "ST-NORMAL-EMPTY",
                    Name = "Quầy thường",
                    PrinterName = "",
                    Copies = 1,
                    Active = true,
                    DisplayMode = KitchenDisplayMode.Paper
                };
                bool explicitMissingFlag, normalEmptyFlag;
                string explicitMissingErr, normalEmptyErr;
                KitchenPrintRules.ResolveStationPrinter(defExplicitMissing, new[] { "WIN-DEF-PRN" }, "WIN-DEF-PRN", out explicitMissingFlag, out explicitMissingErr);
                KitchenPrintRules.ResolveStationPrinter(normalEmpty, new[] { "WIN-DEF-PRN" }, "WIN-DEF-PRN", out normalEmptyFlag, out normalEmptyErr);

                KitchenStation defStationNow = stationSvc.LoadStation(KitchenStationConstants.DefaultStationId);
                var testRec = new ServicePrintOutputRecorder();
                string usedTestPrinter, testErr;
                bool testPrintOk = KitchenPrintCoordinator.PrintTestStation(
                    null, db, admin, defStationNow, out usedTestPrinter, out testErr, testRec,
                    new[] { "WIN-DEF-PRN" }, "WIN-DEF-PRN");
                string usedMissingPrn, testMissingErr;
                bool testPrintNoWinDefBlocked = !KitchenPrintCoordinator.PrintTestStation(
                    null, db, admin, defStationNow, out usedMissingPrn, out testMissingErr, testRec,
                    new[] { "WIN-DEF-PRN" }, "");

                Check("Trạm mặc định [Nghiệm thu 5]: để trống máy in dùng máy in mặc định Windows (kể cả in thử); không đổi khi chọn máy thiếu hoặc trạm thường để trống",
                    batchWinDefOk && noWinDefMissing && explicitMissingFlag && normalEmptyFlag
                    && testPrintOk && usedTestPrinter == "WIN-DEF-PRN"
                    && testRec.PrintCalls.Count == 1 && testRec.PrintCalls[0].PrinterName == "WIN-DEF-PRN"
                    && testPrintNoWinDefBlocked && !string.IsNullOrEmpty(testMissingErr),
                    SingleLine("winDef=" + batchWinDefOk + ", noWin=" + noWinDefMissing + ", expMiss=" + explicitMissingFlag
                        + ", normEmpty=" + normalEmptyFlag + ", testPrn=" + testPrintOk + "/" + usedTestPrinter));
            }
            finally
            {
                try { stationSvc.SaveGroupSetting(fx.GroupFoodId, null, null); } catch { }
                try { stationSvc.SaveGroupSetting(fx.GroupDrinkId, null, null); } catch { }
                try { stationSvc.SaveGroupSetting(fx.GroupServiceId, null, null); } catch { }
                if (!string.IsNullOrEmpty(stBepId)) try { stationSvc.DeleteStation(stBepId); } catch { }
                if (!string.IsNullOrEmpty(stOffId)) try { stationSvc.DeleteStation(stOffId); } catch { }
                if (savedDefault != null)
                {
                    string restoreErr;
                    try { stationSvc.SaveStation(savedDefault, out restoreErr); } catch { }
                }
                KitchenStationCache.Invalidate();
                CleanupServicePrintFixture(db, fx);
                cfgRepo.Save(new[]
                {
                    new ConfigChange { Name = "SuDungChucNangInXuongBep", DataType = 3, IntValue = oldUseKitchen ? 30 : 0 },
                    new ConfigChange { Name = "InDonGiaTrenMauInBep", DataType = 3, IntValue = oldIncludePrice ? 30 : 0 },
                    new ConfigChange { Name = "SoLienInCheBien", DataType = 3, IntValue = oldCopies },
                    new ConfigChange { Name = "InMoiDoRa1To", DataType = 3, IntValue = oldOnePerSlip ? 30 : 0 },
                    new ConfigChange { Name = "InThem1LienTaiQuay", DataType = 3, IntValue = oldExtraCounter ? 30 : 0 }
                }, "selftest");
                SystemConfig.Reload(db);
            }
        }
    }
}
