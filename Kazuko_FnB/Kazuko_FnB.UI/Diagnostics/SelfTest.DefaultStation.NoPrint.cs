using System;
using System.Collections.Generic;
using System.Windows.Forms;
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
        /// Kiểm thử tự động §6 Check box "Trạm in" ở nhóm mặt hàng (docs/specs/tram-mac-dinh.md §6, Nghiệm thu 8–9).
        /// </summary>
        private static void DefaultStationNoPrintTests(string db)
        {
            var cfgRepo = new ConfigRepository(db);
            bool oldUseKitchen = SystemConfig.SuDungChucNangInXuongBep;
            bool oldIncludePrice = SystemConfig.InDonGiaTrenMauInBep;
            int oldCopies = SystemConfig.SoLienInCheBien;
            bool oldOnePerSlip = SystemConfig.InMoiDoRa1To;
            bool oldExtraCounter = SystemConfig.InThem1LienTaiQuay;
            bool oldBlockReduce = SystemConfig.KhongDuocGiamDoSauKhiInPhaChe;

            var admin = new UserSession
            {
                UserId = "selftest-ds-np",
                UserName = "ds_noprint",
                DisplayName = "Thu Ngan NP",
                IsAdmin = true,
                DatabasePath = db,
                Permissions = new FunctionPermissions(true)
            };

            var svc = new TableService(admin);
            var groupRepo = new ProductGroupRepository(db);
            var stationSvc = new KitchenStationService(db);
            var coord = new KitchenPrintCoordinator();
            ServicePrintFixture fx = SeedServicePrintFixture(db);
            KitchenStation savedDefault = null;
            string stBepId = null;
            string stDummyId = null;
            string parentGrpId = null;
            string childGrpId = null;
            string newChildGrpId = null;
            string childProdId = null;

            try
            {
                SetPrintConfigInt(db, cfgRepo, fx, "SuDungChucNangInXuongBep", 30);
                SetPrintConfigInt(db, cfgRepo, fx, "InDonGiaTrenMauInBep", 0);
                SetPrintConfigInt(db, cfgRepo, fx, "SoLienInCheBien", 1);
                SetPrintConfigInt(db, cfgRepo, fx, "InMoiDoRa1To", 0);
                SetPrintConfigInt(db, cfgRepo, fx, "InThem1LienTaiQuay", 0);
                SetPrintConfigInt(db, cfgRepo, fx, "KhongDuocGiamDoSauKhiInPhaChe", 0);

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
                stBepId = stationSvc.SaveStation(new KitchenStation { Name = "Bếp NP " + fx.Tag, PrinterName = "PRN-BEP-NP", Copies = 1, Active = true }, out err);
                stDummyId = stationSvc.SaveStation(new KitchenStation { Name = "Trạm Xóa NP " + fx.Tag, PrinterName = "PRN-DEL-NP", Copies = 1, Active = true }, out err);
                stationSvc.SaveGroupSetting(fx.GroupFoodId, stBepId, null);
                stationSvc.SaveGroupSetting(fx.GroupDrinkId, null, null);
                stationSvc.SaveGroupSetting(fx.GroupServiceId, null, null);
                KitchenStationCache.Invalidate();

                var installed = new[] { "PRN-BEP-NP", "WIN-DEF-NP" };

                // -------------------- Nghiệm thu 8 --------------------
                // 8a. Mở hộp sửa nhóm thật: mặc định bật -> tắt "Trạm in" khóa combobox & nút danh mục, nút Lưu bật -> lưu -> mở lại vẫn tắt.
                bool dlgInitialOnOk = false;
                bool dlgOffLockedAndDirtyOk = false;
                ProductGroupRow srvRow = groupRepo.Load(fx.GroupServiceId);
                using (var dlg = new ProductGroupEditDialog(admin, srvRow, srvRow.ParentId))
                {
                    ShowFormOffscreen(dlg, dlg.Size);
                    try
                    {
                        dlgInitialOnOk = dlg.PrintStationCheckForTest.Checked
                            && dlg.StationComboForTest.Enabled
                            && !dlg.SaveButtonForTest.Enabled;

                        dlg.PrintStationCheckForTest.Checked = false;
                        Application.DoEvents();
                        bool linkLocked = dlg.StationComboForTest.CatalogLink != null
                            && !dlg.StationComboForTest.CatalogLink.ResolveCanAdd()
                            && !dlg.StationComboForTest.CatalogLink.ResolveCanEdit()
                            && !dlg.StationComboForTest.CatalogLink.ResolveCanView();
                        dlgOffLockedAndDirtyOk = !dlg.StationComboForTest.Enabled
                            && linkLocked
                            && dlg.SaveButtonForTest.Enabled;

                        dlg.SaveCloseButtonForTest.PerformClick();
                        Application.DoEvents();
                    }
                    finally { if (!dlg.IsDisposed) dlg.Close(); }
                }

                bool reopenOffOk = false;
                ProductGroupRow srvRowReloaded = groupRepo.Load(fx.GroupServiceId);
                using (var dlg2 = new ProductGroupEditDialog(admin, srvRowReloaded, srvRowReloaded.ParentId))
                {
                    ShowFormOffscreen(dlg2, dlg2.Size);
                    try
                    {
                        reopenOffOk = !dlg2.PrintStationCheckForTest.Checked && !dlg2.StationComboForTest.Enabled;
                    }
                    finally { if (!dlg2.IsDisposed) dlg2.Close(); }
                }

                ProductGroupStationSetting savedSrvSetting = stationSvc.LoadGroupSetting(fx.GroupServiceId);
                bool storedKhongInOk = savedSrvSetting != null
                    && savedSrvSetting.StationId == KitchenStationConstants.NoPrintStationId;
                List<KitchenStation> allStations = stationSvc.LoadStations();
                bool notInStationListOk = !allStations.Exists(s => KitchenStationConstants.IsNoPrintStation(s.Id));
                string delDummyErr = stationSvc.DeleteStation(stDummyId);
                bool noBlockDeleteOk = delDummyErr == null;
                if (noBlockDeleteOk)
                    stDummyId = null;

                // 8b. Bill có món nhóm Bếp + món nhóm tắt Trạm in: chỉ in nhóm Bếp, KHÔNG in món tắt, SkippedItemCount == 0, không ghi TINCHEBIEN cho món tắt.
                ServiceOpResult open8 = svc.OpenTable(fx.Table1Id, true, null);
                fx.CreatedBillIds.Add(open8.Bill.Id);
                svc.AddItem(open8.Bill.Id, fx.Table1Id, fx.ProdFoodId, 1m, 120000m);
                svc.AddItem(open8.Bill.Id, fx.Table1Id, fx.ProdServiceId, 2m, 10000m);

                KitchenPrintPlan plan8 = svc.BuildKitchenPrintPlan(open8.Bill.Id, installed, "WIN-DEF-NP");
                var rec8 = new ServicePrintOutputRecorder();
                bool exec8Ok = coord.ExecuteBatches(null, null, svc, db, admin, plan8, false, rec8, null, null);
                int rowsAfter8 = CountKitchenRows(db, open8.Bill.Id);
                bool paperExcludesNoPrintOk = plan8.Ok && plan8.Batches.Count == 1
                    && plan8.Batches[0].StationId == stBepId
                    && plan8.Batches[0].Items.Count == 1
                    && plan8.SkippedItemCount == 0
                    && exec8Ok && rec8.PrintCalls.Count == 1 && rowsAfter8 == 1;

                // 8c. Màn hình bếp KDS: món nhóm tắt Trạm in không vào KDS; món nhóm khác (rơi về trạm mặc định có bật KDS) vẫn vào KDS.
                KitchenStationSnapshot dbSnap = KitchenStationCache.GetSnapshot(db);
                var kdsStations = new List<KitchenStation>();
                for (int i = 0; i < dbSnap.Stations.Count; i++)
                {
                    KitchenStation s = dbSnap.Stations[i];
                    kdsStations.Add(new KitchenStation
                    {
                        Id = s.Id,
                        Name = s.Name,
                        PrinterName = s.PrinterName,
                        Copies = s.Copies,
                        Active = s.Active,
                        SortOrder = s.SortOrder,
                        DisplayMode = KitchenStationConstants.IsDefaultStation(s.Id) ? KitchenDisplayMode.PaperAndScreen : s.DisplayMode
                    });
                }
                var kdsSnap = new KitchenStationSnapshot(kdsStations, dbSnap.ResolvedByGroupId, null);
                var appFoodOrder = new AppFoodOrder
                {
                    Id = "AF-NP-" + fx.Tag,
                    Platform = AppFoodPlatform.GrabFood,
                    PlatformOrderId = "GF-NP-1",
                    ShortCode = "101",
                    Lines = new List<AppFoodOrderLine>
                    {
                        new AppFoodOrderLine { ProductId = fx.ProdServiceId, PlatformItemName = "Khan lanh", Quantity = 1m },
                        new AppFoodOrderLine { ProductId = fx.ProdDrinkId, PlatformItemName = "Tra dao", Quantity = 1m }
                    }
                };
                var prodGroupMap = new Dictionary<string, string>(StringComparer.Ordinal)
                {
                    { fx.ProdServiceId, fx.GroupServiceId },
                    { fx.ProdDrinkId, fx.GroupDrinkId }
                };
                List<KdsItem> kdsItems = KdsRules.BuildAppFoodKdsItems(appFoodOrder, prodGroupMap, kdsSnap, DateTime.Now, "selftest", "PC");
                bool kdsExcludesNoPrintOk = kdsItems.Count == 1
                    && kdsItems[0].ProductId == fx.ProdDrinkId
                    && kdsItems[0].StationId == KitchenStationConstants.DefaultStationId;

                // 8d. Bill chỉ còn món tắt Trạm in -> báo KitchenNoItemToPrint (KHÔNG NoStationItems), tự in bếp im lặng.
                KitchenPrintPlan onlyNoPrintPlan = svc.BuildKitchenPrintPlan(open8.Bill.Id, installed, "WIN-DEF-NP");
                var autoRec = new ServicePrintOutputRecorder();
                int autoErrCount = 0;
                bool autoRunRes = coord.RunKitchenPrint(
                    null, null, svc, admin, open8.Bill.Id, true, true, true,
                    new MemoryKitchenPrinterStore("PRN-BEP-NP", "WIN-DEF-NP"), autoRec, null,
                    null, null, null, delegate (IList<string> errs) { autoErrCount += errs.Count; }, "WIN-DEF-NP");
                bool onlyNoPrintBehaviorOk = !onlyNoPrintPlan.Ok && onlyNoPrintPlan.NoItemsToPrint
                    && !onlyNoPrintPlan.NoStationItems
                    && onlyNoPrintPlan.ErrorMessage == ServicePrintConstants.KitchenNoItemToPrint
                    && !autoRunRes && autoErrCount == 0 && autoRec.PrintCalls.Count == 0;

                // 8e. Bật lại Trạm in -> món chưa in trên bill đang mở được in ở lần sau; sau khi in rồi tắt lại & giảm SL -> không sinh phiếu báo hủy.
                using (var dlgOn = new ProductGroupEditDialog(admin, groupRepo.Load(fx.GroupServiceId), srvRowReloaded.ParentId))
                {
                    ShowFormOffscreen(dlgOn, dlgOn.Size);
                    try
                    {
                        dlgOn.PrintStationCheckForTest.Checked = true;
                        Application.DoEvents();
                        dlgOn.SaveCloseButtonForTest.PerformClick();
                        Application.DoEvents();
                    }
                    finally { if (!dlgOn.IsDisposed) dlgOn.Close(); }
                }
                KitchenPrintPlan afterReEnablePlan = svc.BuildKitchenPrintPlan(open8.Bill.Id, installed, "WIN-DEF-NP");
                var recReEnable = new ServicePrintOutputRecorder();
                bool execReEnableOk = coord.ExecuteBatches(null, null, svc, db, admin, afterReEnablePlan, false, recReEnable, null, null);
                bool reEnablePrintedOk = afterReEnablePlan.Ok && afterReEnablePlan.Batches.Count == 1
                    && afterReEnablePlan.Batches[0].StationId == KitchenStationConstants.DefaultStationId
                    && afterReEnablePlan.Batches[0].Items[0].ItemName.Contains("Khan Lanh PRT")
                    && execReEnableOk && CountKitchenRows(db, open8.Bill.Id) == 2;

                stationSvc.SaveGroupSetting(fx.GroupServiceId, KitchenStationConstants.NoPrintStationId, null);
                ServiceOrderHeader loaded8 = svc.LoadBill(open8.Bill.Id);
                ServiceOrderLine srvLine = loaded8.Lines.Find(l => l.ProductId == fx.ProdServiceId);
                svc.ReduceLineQty(open8.Bill.Id, fx.Table1Id, srvLine.Id, 1m, false, null);
                KitchenPrintPlan cancelSlipPlan = svc.BuildKitchenPrintPlan(open8.Bill.Id, installed, "WIN-DEF-NP");
                bool noCancelSlipOk = !cancelSlipPlan.Ok && cancelSlipPlan.NoItemsToPrint && !cancelSlipPlan.NoStationItems;

                Check("Trạm mặc định [Nghiệm thu 8]: tắt Trạm in khóa combobox và nút danh mục, lưu KHONG_IN, không in giấy/KDS/báo hủy, bill chỉ có món tắt báo không có món và bật lại in tiếp",
                    dlgInitialOnOk && dlgOffLockedAndDirtyOk && reopenOffOk && storedKhongInOk
                    && notInStationListOk && noBlockDeleteOk && paperExcludesNoPrintOk
                    && kdsExcludesNoPrintOk && onlyNoPrintBehaviorOk && reEnablePrintedOk && noCancelSlipOk,
                    SingleLine("dlg=" + dlgInitialOnOk + "/" + dlgOffLockedAndDirtyOk + "/" + reopenOffOk
                        + ", db=" + storedKhongInOk + "/" + notInStationListOk + "/" + noBlockDeleteOk
                        + ", paper=" + paperExcludesNoPrintOk + ", kds=" + kdsExcludesNoPrintOk
                        + ", only=" + onlyNoPrintBehaviorOk + ", reOn=" + reEnablePrintedOk + ", noCancel=" + noCancelSlipOk));

                // -------------------- Nghiệm thu 9 --------------------
                // Tạo nhóm cha (tắt Trạm in) + nhóm con chưa đặt + mặt hàng của nhóm con.
                DateTime now = new InvoiceNumberRepository(db).GetServerTimestamp();
                string gErr;
                parentGrpId = groupRepo.Save(new ProductGroupRow { Name = "Cha NP " + fx.Tag, DrinkTypeId = "1", ParentId = "" }, admin.UserId, out gErr);
                childGrpId = groupRepo.Save(new ProductGroupRow { Name = "Con NP " + fx.Tag, DrinkTypeId = "1", ParentId = parentGrpId }, admin.UserId, out gErr);
                DbHelper.InTransaction(db, (conn, tx) =>
                {
                    childProdId = InsertTestProduct(conn, tx, "Mon Con NP " + fx.Tag, childGrpId, fx.UnitId, "0", 30000m, 30000m, 0, now);
                    InsertOpeningStockLine(conn, tx, fx.StockOrderId, childProdId, fx.UnitId, fx.WarehouseId, 100m, now);
                });

                stationSvc.SaveGroupSetting(parentGrpId, KitchenStationConstants.NoPrintStationId, null);
                KitchenStationCache.Invalidate();

                // 9a. Nhóm con chưa đặt: hộp hiện ô đang tắt & combobox khóa; đổi tên không đụng ô Trạm in -> lưu vẫn giữ null (tiếp tục theo cha), không in.
                bool childInheritedOffOk = false;
                ProductGroupRow childRow = groupRepo.Load(childGrpId);
                using (var cDlg = new ProductGroupEditDialog(admin, childRow, parentGrpId))
                {
                    ShowFormOffscreen(cDlg, cDlg.Size);
                    try
                    {
                        childInheritedOffOk = !cDlg.PrintStationCheckForTest.Checked && !cDlg.StationComboForTest.Enabled;
                        cDlg.NameBoxForTest.Text = "Con NP Sua " + fx.Tag;
                        Application.DoEvents();
                        cDlg.SaveCloseButtonForTest.PerformClick();
                        Application.DoEvents();
                    }
                    finally { if (!cDlg.IsDisposed) cDlg.Close(); }
                }
                ProductGroupStationSetting childSettingAfterRename = stationSvc.LoadGroupSetting(childGrpId);
                bool childStayedUnsetOk = childSettingAfterRename == null || string.IsNullOrEmpty(childSettingAfterRename.StationId);

                ServiceOpResult open9 = svc.OpenTable(fx.Table2Id, true, null);
                fx.CreatedBillIds.Add(open9.Bill.Id);
                svc.AddItem(open9.Bill.Id, fx.Table2Id, childProdId, 1m, 30000m);
                KitchenPrintPlan childNoPrintPlan = svc.BuildKitchenPrintPlan(open9.Bill.Id, installed, "WIN-DEF-NP");
                bool childNoPrintOk = !childNoPrintPlan.Ok && childNoPrintPlan.NoItemsToPrint && !childNoPrintPlan.NoStationItems;

                // 9b. Thêm mới nhóm con dưới cha đang tắt: hộp mở ra ô đã tắt, lưu xong cũng theo cha (KHONG_IN).
                bool newChildStartsOffOk = false;
                using (var addDlg = new ProductGroupEditDialog(admin, null, parentGrpId))
                {
                    ShowFormOffscreen(addDlg, addDlg.Size);
                    try
                    {
                        newChildStartsOffOk = !addDlg.PrintStationCheckForTest.Checked && !addDlg.StationComboForTest.Enabled;
                        addDlg.NameBoxForTest.Text = "Con Moi NP " + fx.Tag;
                        Application.DoEvents();
                        addDlg.SaveCloseButtonForTest.PerformClick();
                        Application.DoEvents();
                        newChildGrpId = addDlg.SavedId;
                    }
                    finally { if (!addDlg.IsDisposed) addDlg.Close(); }
                }
                bool newChildFollowsParentOk = !string.IsNullOrEmpty(newChildGrpId)
                    && KitchenStationCache.GetSnapshot(db).IsGroupNoPrint(newChildGrpId);

                // 9c. Bật lại ở nhóm con mà để trống trạm trong khi cha đang tắt -> lưu TRAM_MAC_DINH và in ở trạm mặc định.
                using (var cDlgDef = new ProductGroupEditDialog(admin, groupRepo.Load(childGrpId), parentGrpId))
                {
                    ShowFormOffscreen(cDlgDef, cDlgDef.Size);
                    try
                    {
                        cDlgDef.PrintStationCheckForTest.Checked = true;
                        cDlgDef.StationComboForTest.SelectedIndex = 0; // để trống trạm
                        Application.DoEvents();
                        cDlgDef.SaveCloseButtonForTest.PerformClick();
                        Application.DoEvents();
                    }
                    finally { if (!cDlgDef.IsDisposed) cDlgDef.Close(); }
                }
                ProductGroupStationSetting childDefSetting = stationSvc.LoadGroupSetting(childGrpId);
                KitchenPrintPlan childDefaultPlan = svc.BuildKitchenPrintPlan(open9.Bill.Id, installed, "WIN-DEF-NP");
                bool childEnableEmptySavesDefaultOk = childDefSetting != null
                    && childDefSetting.StationId == KitchenStationConstants.DefaultStationId
                    && childDefaultPlan.Ok && childDefaultPlan.Batches.Count == 1
                    && childDefaultPlan.Batches[0].StationId == KitchenStationConstants.DefaultStationId;

                // 9d. Chọn trạm cụ thể (Bếp) ở nhóm con -> lưu và in đúng trạm Bếp.
                using (var cDlgBep = new ProductGroupEditDialog(admin, groupRepo.Load(childGrpId), parentGrpId))
                {
                    ShowFormOffscreen(cDlgBep, cDlgBep.Size);
                    try
                    {
                        cDlgBep.StationComboForTest.SelectId(stBepId);
                        Application.DoEvents();
                        cDlgBep.SaveCloseButtonForTest.PerformClick();
                        Application.DoEvents();
                    }
                    finally { if (!cDlgBep.IsDisposed) cDlgBep.Close(); }
                }
                KitchenPrintPlan childBepPlan = svc.BuildKitchenPrintPlan(open9.Bill.Id, installed, "WIN-DEF-NP");
                bool childAssignedStationOk = childBepPlan.Ok && childBepPlan.Batches.Count == 1
                    && childBepPlan.Batches[0].StationId == stBepId;

                Check("Trạm mặc định [Nghiệm thu 9]: nhóm con chưa đặt kế thừa tắt Trạm in của cha, lưu không đụng vẫn theo cha, thêm mới cũng tắt, bật lại để trống lưu TRAM_MAC_DINH và chọn trạm in đúng trạm",
                    childInheritedOffOk && childStayedUnsetOk && childNoPrintOk
                    && newChildStartsOffOk && newChildFollowsParentOk
                    && childEnableEmptySavesDefaultOk && childAssignedStationOk,
                    SingleLine("inh=" + childInheritedOffOk + "/" + childStayedUnsetOk + "/" + childNoPrintOk
                        + ", new=" + newChildStartsOffOk + "/" + newChildFollowsParentOk
                        + ", def=" + childEnableEmptySavesDefaultOk + ", bep=" + childAssignedStationOk));
            }
            finally
            {
                try { stationSvc.SaveGroupSetting(fx.GroupFoodId, null, null); } catch { }
                try { stationSvc.SaveGroupSetting(fx.GroupDrinkId, null, null); } catch { }
                try { stationSvc.SaveGroupSetting(fx.GroupServiceId, null, null); } catch { }
                if (!string.IsNullOrEmpty(childGrpId)) try { stationSvc.SaveGroupSetting(childGrpId, null, null); } catch { }
                if (!string.IsNullOrEmpty(newChildGrpId)) try { stationSvc.SaveGroupSetting(newChildGrpId, null, null); } catch { }
                if (!string.IsNullOrEmpty(parentGrpId)) try { stationSvc.SaveGroupSetting(parentGrpId, null, null); } catch { }
                if (!string.IsNullOrEmpty(stBepId)) try { stationSvc.DeleteStation(stBepId); } catch { }
                if (!string.IsNullOrEmpty(stDummyId)) try { stationSvc.DeleteStation(stDummyId); } catch { }
                if (savedDefault != null)
                {
                    string restoreErr;
                    try { stationSvc.SaveStation(savedDefault, out restoreErr); } catch { }
                }
                KitchenStationCache.Invalidate();

                CleanupServicePrintFixture(db, fx);
                if (!string.IsNullOrEmpty(childProdId))
                    try { BookingExec(db, "DELETE FROM DMATHANG WHERE ID = @I", "@I", childProdId); } catch { }
                if (!string.IsNullOrEmpty(newChildGrpId))
                    try { groupRepo.Delete(newChildGrpId); } catch { }
                if (!string.IsNullOrEmpty(childGrpId))
                    try { groupRepo.Delete(childGrpId); } catch { }
                if (!string.IsNullOrEmpty(parentGrpId))
                    try { groupRepo.Delete(parentGrpId); } catch { }

                cfgRepo.Save(new[]
                {
                    new ConfigChange { Name = "SuDungChucNangInXuongBep", DataType = 3, IntValue = oldUseKitchen ? 30 : 0 },
                    new ConfigChange { Name = "InDonGiaTrenMauInBep", DataType = 3, IntValue = oldIncludePrice ? 30 : 0 },
                    new ConfigChange { Name = "SoLienInCheBien", DataType = 3, IntValue = oldCopies },
                    new ConfigChange { Name = "InMoiDoRa1To", DataType = 3, IntValue = oldOnePerSlip ? 30 : 0 },
                    new ConfigChange { Name = "InThem1LienTaiQuay", DataType = 3, IntValue = oldExtraCounter ? 30 : 0 },
                    new ConfigChange { Name = "KhongDuocGiamDoSauKhiInPhaChe", DataType = 3, IntValue = oldBlockReduce ? 30 : 0 }
                }, "selftest");
                SystemConfig.Reload(db);
            }
        }
    }
}
