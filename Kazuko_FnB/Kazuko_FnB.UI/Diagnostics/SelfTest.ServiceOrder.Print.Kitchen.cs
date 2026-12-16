using System;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.UI.Printing;

namespace Kazuko_FnB.UI.Diagnostics
{
    public static partial class SelfTest
    {
        private static void ServicePrintKitchenTests(string db, ConfigRepository cfgRepo, UserSession admin, ServicePrintFixture fx)
        {
            var svc = new TableService(admin);
            var stationSvc = new KitchenStationService(db);
            var coord = new KitchenPrintCoordinator();

            // Mở bill trên Table2 với 2 Phở (nhóm ăn), 3 Trà Đào (nhóm uống), 1 Khăn lạnh (nhóm dịch vụ không gán trạm).
            ServiceOpResult open = svc.OpenTable(fx.Table2Id, true, null);
            fx.CreatedBillIds.Add(open.Bill.Id);
            svc.AddItem(open.Bill.Id, fx.Table2Id, fx.ProdFoodId, 2m, 120000m);
            svc.AddItem(open.Bill.Id, fx.Table2Id, fx.ProdDrinkId, 3m, 40000m);
            svc.AddItem(open.Bill.Id, fx.Table2Id, fx.ProdServiceId, 1m, 10000m);

            var installed = new[] { "MAY-IN-BEP", "MAY-IN-BAR" };
            string stationBepId = null;
            string stationBarId = null;

            try
            {
                // 1. Tắt SuDungChucNangInXuongBep -> chặn rõ ràng.
                SetPrintConfigInt(db, cfgRepo, fx, "SuDungChucNangInXuongBep", 0);
                KitchenPrintPlan disabledPlan = svc.BuildKitchenPrintPlan(open.Bill.Id, installed);
                Check("SDDV In Bếp §1 Tắt SuDungChucNangInXuongBep chặn in với thông báo chuẩn",
                    !disabledPlan.Ok && disabledPlan.ErrorMessage == ServicePrintConstants.KitchenFeatureDisabled,
                    SingleLineDetail(disabledPlan.ErrorMessage));

                // 2. Bật In bếp nhưng chưa gán nhóm nào vào trạm -> tự tạo trạm mặc định TRAM_MAC_DINH, gom toàn bộ 3 món và dùng máy in mặc định Windows.
                SetPrintConfigInt(db, cfgRepo, fx, "SuDungChucNangInXuongBep", 30);
                SetPrintConfigInt(db, cfgRepo, fx, "InDonGiaTrenMauInBep", 30);
                SetPrintConfigInt(db, cfgRepo, fx, "SoLienInCheBien", 1);
                SetPrintConfigInt(db, cfgRepo, fx, "InMoiDoRa1To", 0);
                SetPrintConfigInt(db, cfgRepo, fx, "InThem1LienTaiQuay", 0);

                KitchenPrintPlan defaultPlan = svc.BuildKitchenPrintPlan(open.Bill.Id, installed, "MAY-IN-BEP");
                Check("SDDV In Bếp §2 Chưa có món thuộc trạm chế biến báo hướng dẫn Cấu hình Trạm chế biến",
                    defaultPlan.Ok && !defaultPlan.NoStationItems
                    && defaultPlan.Batches.Count == 1
                    && defaultPlan.Batches[0].StationId == KitchenStationConstants.DefaultStationId
                    && defaultPlan.Batches[0].Items.Count == 3
                    && !defaultPlan.Batches[0].PrinterMissing
                    && defaultPlan.Batches[0].PrinterName == "MAY-IN-BEP"
                    && defaultPlan.SkippedItemCount == 0
                    && ServicePrintConstants.KitchenNoStationItems == "Chưa có trạm chế biến để in. Vui lòng tạo trạm in.",
                    "ok=" + defaultPlan.Ok + ", batches=" + defaultPlan.Batches.Count + ", skipped=" + defaultPlan.SkippedItemCount);

                // 3. Tạo 2 trạm Bếp + Bar, gán nhóm ăn/uống (nhóm dịch vụ để trống -> vào trạm mặc định); kiểm in lỗi KHÔNG ghi TINCHEBIEN.
                string err;
                stationBepId = stationSvc.SaveStation(new KitchenStation { Name = "Bếp PRT " + fx.Tag, PrinterName = "MAY-IN-BEP", Copies = 1, Active = true }, out err);
                stationBarId = stationSvc.SaveStation(new KitchenStation { Name = "Bar PRT " + fx.Tag, PrinterName = "MAY-IN-BAR", Copies = 1, Active = true }, out err);
                stationSvc.SaveGroupSetting(fx.GroupFoodId, stationBepId, null);
                stationSvc.SaveGroupSetting(fx.GroupDrinkId, stationBarId, null);

                KitchenPrintPlan readyPlan = svc.BuildKitchenPrintPlan(open.Bill.Id, installed, "MAY-IN-BEP");
                var failRec = new ServicePrintOutputRecorder { ThrowOnPrint = true, ThrowMessage = "Hết giấy bếp" };
                bool failOk = coord.ExecuteBatches(null, null, svc, db, admin, readyPlan, false, failRec, null, null);
                int printedAfterFail = CountKitchenRows(db, open.Bill.Id);
                Check("SDDV In Bếp §3 Lỗi máy in bếp không ghi TINCHEBIEN để tránh mất món chưa in",
                    readyPlan.Ok && readyPlan.Batches.Count == 3 && readyPlan.SkippedItemCount == 0
                    && !failOk && failRec.ErrorMessages.Count >= 1 && printedAfterFail == 0,
                    "batches=" + readyPlan.Batches.Count + ", skipped=" + readyPlan.SkippedItemCount + ", rows=" + printedAfterFail);

                // 4. In bếp thành công: 3 phiếu (Bếp -> MAY-IN-BEP, Bar -> MAY-IN-BAR, Trạm mặc định -> MAY-IN-BEP), tất cả ghi TINCHEBIEN.
                var okRec = new ServicePrintOutputRecorder();
                bool execOk = coord.ExecuteBatches(null, null, svc, db, admin, readyPlan, false, okRec, null, null);
                int printedAfterOk = CountKitchenRows(db, open.Bill.Id);
                bool hasFoodSlip = okRec.PrintCalls.Exists(c => c.PrinterName == "MAY-IN-BEP"
                    && PageTextsContain(c.PageTexts, "Pho Bo PRT " + fx.Tag)
                    && PageTextsContain(c.PageTexts, fx.AreaName)
                    && PageTextsContain(c.PageTexts, admin.DisplayName));
                bool hasDrinkSlip = okRec.PrintCalls.Exists(c => c.PrinterName == "MAY-IN-BAR"
                    && PageTextsContain(c.PageTexts, "Tra Dao PRT " + fx.Tag));
                bool hasDefaultSlip = okRec.PrintCalls.Exists(c => c.PrinterName == "MAY-IN-BEP"
                    && PageTextsContain(c.PageTexts, "Khan Lanh PRT " + fx.Tag));
                bool slipContentOk = okRec.PrintCalls.Count == 3 && hasFoodSlip && hasDrinkSlip && hasDefaultSlip;

                // Lần gọi thứ 2 khi không thêm món -> không còn món chưa in (NoItemsToPrint = true).
                KitchenPrintPlan secondPlan = svc.BuildKitchenPrintPlan(open.Bill.Id, installed, "MAY-IN-BEP");
                Check("SDDV In Bếp §4 In bếp theo trạm thành công, bỏ món không trạm, ghi TINCHEBIEN và lần sau không còn món thuộc trạm",
                    execOk && slipContentOk && printedAfterOk == 3
                    && !secondPlan.Ok && secondPlan.NoItemsToPrint,
                    "calls=" + okRec.PrintCalls.Count + ", rows=" + printedAfterOk + ", msg2=" + SingleLineDetail(secondPlan.ErrorMessage));

                // 5. Thêm 2 Phở mới & giảm 1 Trà (kiểm KhongDuocGiamDoSauKhiInPhaChe, delta +2 / -1, InMoiDoRa1To + InThem1LienTaiQuay).
                svc.AddItem(open.Bill.Id, fx.Table2Id, fx.ProdFoodId, 2m, 120000m);
                ServiceOrderHeader loadedBill = svc.LoadBill(open.Bill.Id);
                ServiceOrderLine drinkLine = loadedBill.Lines.Find(l => l.ProductId == fx.ProdDrinkId);

                SetPrintConfigInt(db, cfgRepo, fx, "KhongDuocGiamDoSauKhiInPhaChe", 30);
                ServiceOpResult blockedReduce = svc.ReduceLineQty(open.Bill.Id, fx.Table2Id, drinkLine.Id, 1m, false, null);

                SetPrintConfigInt(db, cfgRepo, fx, "KhongDuocGiamDoSauKhiInPhaChe", 0);
                ServiceOpResult allowedReduce = svc.ReduceLineQty(open.Bill.Id, fx.Table2Id, drinkLine.Id, 1m, false, null);

                SetPrintConfigInt(db, cfgRepo, fx, "InMoiDoRa1To", 30);
                SetPrintConfigInt(db, cfgRepo, fx, "InThem1LienTaiQuay", 30);
                KitchenPrintPlan deltaPlan = svc.BuildKitchenPrintPlan(open.Bill.Id, installed);
                var deltaRec = new ServicePrintOutputRecorder();
                bool deltaOk = coord.ExecuteBatches(null, null, svc, db, admin, deltaPlan, false, deltaRec, null, null);
                int maxSeq = DbHelper.Read(db, conn => DbHelper.Int(DbHelper.Scalar(conn, null,
                    "SELECT COALESCE(MAX(LANSO), 0) FROM TINCHEBIEN WHERE TDONHANGID = @I", "@I", open.Bill.Id)));
                KitchenPrintPlan afterDeltaPlan = svc.BuildKitchenPrintPlan(open.Bill.Id, installed);

                Check("SDDV In Bếp §5 KhongDuocGiamDoSauKhiInPhaChe chặn giảm món đã in; in bổ sung đúng delta (+2 Phở, -1 Trà), InMoiDoRa1To + InThem1LienTaiQuay và tăng LANSO",
                    !blockedReduce.Ok && allowedReduce.Ok
                    && deltaPlan.Ok && deltaPlan.Batches.Count == 2
                    && deltaOk && deltaRec.PrintCalls.Count == 4 && maxSeq >= 2
                    && afterDeltaPlan.NoItemsToPrint,
                    "blk=" + !blockedReduce.Ok + ", alw=" + allowedReduce.Ok + ", calls=" + deltaRec.PrintCalls.Count + ", seq=" + maxSeq);

                // 6. Đóng bill -> xóa TINCHEBIEN và chặn in chế biến hóa đơn đã thanh toán.
                PaymentExecutionResult paid = svc.ExecutePayment(new PaymentRequest
                {
                    PrimaryBillId = open.Bill.Id,
                    PrimaryTableId = fx.Table2Id,
                    CashTendered = 1000000m,
                    PrintAfterClose = false
                });
                int rowsAfterPay = CountKitchenRows(db, open.Bill.Id);
                KitchenPrintPlan paidKitchenPlan = svc.BuildKitchenPrintPlan(open.Bill.Id, installed);
                Check("SDDV In Bếp §6 Sau thanh toán xóa sạch TINCHEBIEN và chặn in bếp với thông báo hóa đơn đã thanh toán",
                    paid.Ok && rowsAfterPay == 0 && !paidKitchenPlan.Ok
                    && paidKitchenPlan.ErrorMessage == ServicePrintConstants.KitchenBillAlreadyPaid,
                    "rows=" + rowsAfterPay + ", msg=" + SingleLineDetail(paidKitchenPlan.ErrorMessage));
            }
            finally
            {
                try { stationSvc.SaveGroupSetting(fx.GroupFoodId, null, null); } catch { }
                try { stationSvc.SaveGroupSetting(fx.GroupDrinkId, null, null); } catch { }
                if (!string.IsNullOrEmpty(stationBepId))
                    try { stationSvc.DeleteStation(stationBepId); } catch { }
                if (!string.IsNullOrEmpty(stationBarId))
                    try { stationSvc.DeleteStation(stationBarId); } catch { }
                KitchenStationCache.Invalidate();
            }
        }

        private static int CountKitchenRows(string db, string billId)
        {
            return DbHelper.Read(db, conn => DbHelper.Int(DbHelper.Scalar(conn, null,
                "SELECT COUNT(*) FROM TINCHEBIEN WHERE TDONHANGID = @I AND COALESCE(STATUS, 30) <> -30",
                "@I", billId)));
        }
    }
}
