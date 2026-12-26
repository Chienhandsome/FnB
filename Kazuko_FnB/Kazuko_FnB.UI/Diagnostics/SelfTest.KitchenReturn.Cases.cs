using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.UI.Printing;
using Kazuko_FnB.UI.Touch;

namespace Kazuko_FnB.UI.Diagnostics
{
    public static partial class SelfTest
    {
        // N4 (Ca G: trả khi chưa gửi bếp rồi gửi) + N5 (còn món mới chưa gửi, tắt tự in: chỉ hủy đi)
        private static void KitchenReturn_TestN4AndN5(
            string db, ConfigRepository cfgRepo, UserSession admin, ServicePrintFixture fx, string stBoth)
        {
            SetPrintConfigInt(db, cfgRepo, fx, "TuDongInPhaCheSauKhiGoiMon", 0);
            var svc = new TableService(admin);
            var kdsRepo = new KdsRepository(db);
            var store = new MemoryKitchenPrinterStore("FAKE-KR-PAPER", "FAKE-KR-BOTH");
            ServiceTableInfo tbl1 = svc.LoadTables().Find(t => t.Id == fx.Table1Id);

            // N4 (Ca G)
            ServiceOpResult openG = svc.OpenTable(fx.Table1Id, true, null);
            fx.CreatedBillIds.Add(openG.Bill.Id);
            svc.AddItem(openG.Bill.Id, fx.Table1Id, fx.ProdFoodId, 2m, 100000m);
            var recG = new ServicePrintOutputRecorder();
            bool n4Ok = false;
            using (var form = new TouchOrderForm(admin, svc, tbl1, svc.LoadBill(openG.Bill.Id)))
            {
                form.SuppressPopup = true;
                form.KitchenPrinterStoreForTest = store;
                form.PrintOutputHandlerForTest = recG;
                ShowFormOffscreen(form, new Size(1366, 768));
                try
                {
                    ExecuteTouchCheckReturn(form, fx.ProdFoodId, 1m);
                    int callsRightAfterReturn = recG.PrintCalls.Count; // 0 vì chưa gửi bếp
                    form.KitchenButtonForTest.PerformClick();
                    Application.DoEvents();
                    List<KdsItem> kdsG = kdsRepo.LoadByOrder(openG.Bill.Id, KdsSource.Table);
                    List<KitchenRawLine> tcbG = LoadTinCheBienForTest(db, openG.Bill.Id);
                    bool hasRawPos2 = tcbG.Exists(r => r.Quantity == 2m && r.Note == "");
                    bool hasRawRet1 = tcbG.Exists(r => r.Quantity == -1m && r.Note == ReturnItemRules.ReturnNote);
                    bool resendEmpty = svc.BuildKitchenPrintPlan(openG.Bill.Id, store).NoItemsToPrint;
                    n4Ok = callsRightAfterReturn == 0
                        && recG.PrintCalls.Count == 1
                        && PageTextsContainNumber(recG.PrintCalls[0].PageTexts, 1m)
                        && !PageTextsContainNumber(recG.PrintCalls[0].PageTexts, 2m)
                        && !PageTextsContain(recG.PrintCalls[0].PageTexts, "-1")
                        && !PageTextsContain(recG.PrintCalls[0].PageTexts, ReturnItemRules.ReturnNote)
                        && kdsG.Count == 1 && kdsG[0].Quantity == 1m
                        && hasRawPos2 && hasRawRet1 && resendEmpty;
                }
                finally { if (!form.IsDisposed) form.Close(); }
            }
            svc.CancelBill(new CancelBillRequest { BillId = openG.Bill.Id, TableId = fx.Table1Id, Reason = "Dọn N4" });

            Check("Trả món báo bếp [N4/Ca G]: Trả khi chưa gửi rồi mới gửi -> bếp chỉ nhận +1 không có dòng hủy, TR_KDS_MON hiện 1, TINCHEBIEN ghi (+2, -1 Trả đồ), gửi lại rỗng",
                n4Ok,
                SingleLine("n4=" + n4Ok));

            // N5: Còn món mới chưa gửi, tắt tự in -> trả 1 Phở chỉ gửi phần hủy Phở, Trà mới vẫn chờ gửi
            ServiceOpResult open5 = svc.OpenTable(fx.Table1Id, true, null);
            fx.CreatedBillIds.Add(open5.Bill.Id);
            svc.AddItem(open5.Bill.Id, fx.Table1Id, fx.ProdFoodId, 2m, 100000m);
            var rec5 = new ServicePrintOutputRecorder();
            bool n5Ok = false;
            using (var form = new TouchOrderForm(admin, svc, tbl1, svc.LoadBill(open5.Bill.Id)))
            {
                form.SuppressPopup = true;
                form.KitchenPrinterStoreForTest = store;
                form.PrintOutputHandlerForTest = rec5;
                ShowFormOffscreen(form, new Size(1366, 768));
                try
                {
                    form.KitchenButtonForTest.PerformClick();
                    Application.DoEvents();
                    rec5.PrintCalls.Clear();

                    TapTouchItem(form, fx.GroupDrinkId, fx.ProdDrinkId);
                    ExecuteTouchCheckReturn(form, fx.ProdFoodId, 1m);

                    List<KitchenPendingItem> stillPending = svc.LoadKitchenPendingItems(open5.Bill.Id);
                    List<KdsItem> kds5 = kdsRepo.LoadByOrder(open5.Bill.Id, KdsSource.Table);
                    n5Ok = rec5.PrintCalls.Count == 1
                        && rec5.PrintCalls[0].PrinterName == "FAKE-KR-BOTH"
                        && PageTextsContain(rec5.PrintCalls[0].PageTexts, "-1")
                        && kds5.Count == 1 && kds5[0].StationId == stBoth && kds5[0].Quantity == 1m
                        && stillPending.Count == 1
                        && stillPending[0].ProductId == fx.ProdDrinkId
                        && stillPending[0].Quantity == 1m;
                }
                finally { if (!form.IsDisposed) form.Close(); }
            }
            svc.CancelBill(new CancelBillRequest { BillId = open5.Bill.Id, TableId = fx.Table1Id, Reason = "Dọn N5" });

            Check("Trả món báo bếp [N5]: Tắt tự in, còn món mới chưa gửi -> trả 1 món đã gửi chỉ gửi phần hủy, món mới vẫn chờ gửi",
                n5Ok,
                SingleLine("n5=" + n5Ok));
        }

        // N6: Máy in lỗi lúc Kiểm đồ -> vẫn trả, cảnh báo; thanh toán gửi lại, vẫn lỗi thì hỏi mặc định Không -> bill còn mở; sửa máy in -> gửi hủy và đóng bill
        private static void KitchenReturn_TestN6(
            string db, ConfigRepository cfgRepo, UserSession admin, ServicePrintFixture fx)
        {
            SetPrintConfigInt(db, cfgRepo, fx, "TuDongInPhaCheSauKhiGoiMon", 0);
            var svc = new TableService(admin);
            var store = new MemoryKitchenPrinterStore("FAKE-KR-PAPER", "FAKE-KR-BOTH");
            ServiceTableInfo tbl1 = svc.LoadTables().Find(t => t.Id == fx.Table1Id);

            ServiceOpResult open6 = svc.OpenTable(fx.Table1Id, true, null);
            fx.CreatedBillIds.Add(open6.Bill.Id);
            svc.AddItem(open6.Bill.Id, fx.Table1Id, fx.ProdDrinkId, 2m, 40000m);

            var rec6 = new ServicePrintOutputRecorder();
            bool returnedWithWarning = false;
            bool askedAndStayedOpen = false;
            bool suppressDefaultsNo = false;
            bool paidAfterFixed = false;

            using (var form = new TouchOrderForm(admin, svc, tbl1, svc.LoadBill(open6.Bill.Id)))
            {
                form.SuppressPopup = true;
                form.KitchenPrinterStoreForTest = store;
                form.PrintOutputHandlerForTest = rec6;
                ShowFormOffscreen(form, new Size(1366, 768));
                try
                {
                    form.KitchenButtonForTest.PerformClick();
                    Application.DoEvents();
                    rec6.PrintCalls.Clear();

                    rec6.ThrowOnPrint = true;
                    rec6.ThrowMessage = "Kẹt giấy trạm Bar";
                    ExecuteTouchCheckReturn(form, fx.ProdDrinkId, 1m);

                    ServiceOrderHeader afterFailRet = svc.LoadBill(open6.Bill.Id);
                    returnedWithWarning = afterFailRet.Lines.Exists(l => l.Quantity == -1m && l.Note == ReturnItemRules.ReturnNote)
                        && !string.IsNullOrEmpty(form.LastWarningForTest)
                        && form.LastWarningForTest.IndexOf("Đã trả món nhưng chưa báo hủy được cho bếp", StringComparison.Ordinal) >= 0
                        && svc.HasKitchenCancelPending(open6.Bill.Id);

                    string askedPrompt = null;
                    int payDlgOpened = 0;
                    form.ConfirmPayAfterKitchenErrorOverrideForTest = p => { askedPrompt = p; return false; };
                    form.PaymentDialogOverrideForTest = (ctx, d) =>
                    {
                        payDlgOpened++;
                        return svc.ExecutePayment(new PaymentRequest { PrimaryBillId = open6.Bill.Id, PrimaryTableId = fx.Table1Id, CashTendered = ctx.TotalBills });
                    };
                    form.PayButtonForTest.PerformClick();
                    Application.DoEvents();
                    askedAndStayedOpen = askedPrompt == CounterOrderConstants.KitchenCancelErrorBeforePayPrompt
                        && payDlgOpened == 0
                        && svc.LoadBill(open6.Bill.Id).PaidFlag == 0;

                    form.ConfirmPayAfterKitchenErrorOverrideForTest = null;
                    form.PayButtonForTest.PerformClick();
                    Application.DoEvents();
                    suppressDefaultsNo = payDlgOpened == 0 && svc.LoadBill(open6.Bill.Id).PaidFlag == 0;

                    rec6.ThrowOnPrint = false;
                    form.PayButtonForTest.PerformClick();
                    Application.DoEvents();
                    paidAfterFixed = rec6.PrintCalls.Count == 1
                        && PageTextsContain(rec6.PrintCalls[0].PageTexts, "-1")
                        && payDlgOpened == 1
                        && form.BillPaid;
                }
                finally { if (!form.IsDisposed) form.Close(); }
            }

            Check("Trả món báo bếp [N6]: Máy in lỗi vẫn trả món kèm cảnh báo; thanh toán hỏi đúng câu chuẩn (mặc định Không giữ mở bill); sửa máy in thì báo hủy và thanh toán được",
                returnedWithWarning && askedAndStayedOpen && suppressDefaultsNo && paidAfterFixed,
                SingleLine("warn=" + returnedWithWarning + ", no=" + askedAndStayedOpen + ", supNo=" + suppressDefaultsNo + ", fix=" + paidAfterFixed));
        }

        // N8 + trả hai lần liên tiếp ở hai ghi chú + trả ly rỗng rồi xóa dòng rỗng hủy tiếp ly còn lại
        private static void KitchenReturn_TestN8AndMultiNote(
            string db, ConfigRepository cfgRepo, UserSession admin, ServicePrintFixture fx, string stBoth)
        {
            SetPrintConfigInt(db, cfgRepo, fx, "TuDongInPhaCheSauKhiGoiMon", 0);
            var svc = new TableService(admin);
            var kdsRepo = new KdsRepository(db);
            var store = new MemoryKitchenPrinterStore("FAKE-KR-PAPER", "FAKE-KR-BOTH");
            ServiceTableInfo tbl1 = svc.LoadTables().Find(t => t.Id == fx.Table1Id);

            // 1. N8: 1 rỗng + 1 "ít hành" -> trả lần 1 hủy rỗng, trả lần 2 hủy "ít hành", gửi lại rỗng
            ServiceOpResult open8 = svc.OpenTable(fx.Table1Id, true, null);
            fx.CreatedBillIds.Add(open8.Bill.Id);
            svc.AddItem(open8.Bill.Id, fx.Table1Id, fx.ProdFoodId, 1m, 100000m, null, null, "");
            svc.AddItem(open8.Bill.Id, fx.Table1Id, fx.ProdFoodId, 1m, 100000m, null, null, "ít hành");
            var rec8 = new ServicePrintOutputRecorder();
            bool n8Ok = false;
            using (var form = new TouchOrderForm(admin, svc, tbl1, svc.LoadBill(open8.Bill.Id)))
            {
                form.SuppressPopup = true;
                form.KitchenPrinterStoreForTest = store;
                form.PrintOutputHandlerForTest = rec8;
                ShowFormOffscreen(form, new Size(1366, 768));
                try
                {
                    form.KitchenButtonForTest.PerformClick();
                    Application.DoEvents();
                    rec8.PrintCalls.Clear();

                    ExecuteTouchCheckReturn(form, fx.ProdFoodId, 1m);
                    List<KdsItem> kdsAfter1 = kdsRepo.LoadByOrder(open8.Bill.Id, KdsSource.Table);
                    bool step1Ok = rec8.PrintCalls.Count == 1
                        && !PageTextsContain(rec8.PrintCalls[0].PageTexts, "ít hành")
                        && !PageTextsContain(rec8.PrintCalls[0].PageTexts, ReturnItemRules.ReturnNote)
                        && kdsAfter1.Count == 1 && kdsAfter1[0].Note == "ít hành" && kdsAfter1[0].Quantity == 1m;

                    rec8.PrintCalls.Clear();
                    ExecuteTouchCheckReturn(form, fx.ProdFoodId, 1m);
                    List<KdsItem> kdsAfter2 = kdsRepo.LoadByOrder(open8.Bill.Id, KdsSource.Table);
                    bool step2Ok = rec8.PrintCalls.Count == 1
                        && PageTextsContain(rec8.PrintCalls[0].PageTexts, "ít hành")
                        && !PageTextsContain(rec8.PrintCalls[0].PageTexts, ReturnItemRules.ReturnNote)
                        && kdsAfter2.Count == 0
                        && svc.BuildKitchenPrintPlan(open8.Bill.Id, store).NoItemsToPrint;

                    n8Ok = step1Ok && step2Ok;
                }
                finally { if (!form.IsDisposed) form.Close(); }
            }
            svc.CancelBill(new CancelBillRequest { BillId = open8.Bill.Id, TableId = fx.Table1Id, Reason = "Dọn N8" });

            // 2. Trả hai lần liên tiếp ở hai ghi chú ("ít hành" gửi trước, "nhiều hành" gửi sau)
            ServiceOpResult openTwo = svc.OpenTable(fx.Table1Id, true, null);
            fx.CreatedBillIds.Add(openTwo.Bill.Id);
            svc.AddItem(openTwo.Bill.Id, fx.Table1Id, fx.ProdFoodId, 1m, 100000m, null, null, "ít hành");
            var coord = new KitchenPrintCoordinator();
            var recTwo = new ServicePrintOutputRecorder();
            coord.ExecuteBatches(null, null, svc, db, admin, svc.BuildKitchenPrintPlan(openTwo.Bill.Id, store), true, recTwo, null, null);
            svc.AddItem(openTwo.Bill.Id, fx.Table1Id, fx.ProdFoodId, 1m, 100000m, null, null, "nhiều hành");
            coord.ExecuteBatches(null, null, svc, db, admin, svc.BuildKitchenPrintPlan(openTwo.Bill.Id, store), true, recTwo, null, null);
            recTwo.PrintCalls.Clear();

            bool twoNotesOk = false;
            using (var form = new TouchOrderForm(admin, svc, tbl1, svc.LoadBill(openTwo.Bill.Id)))
            {
                form.SuppressPopup = true;
                form.KitchenPrinterStoreForTest = store;
                form.PrintOutputHandlerForTest = recTwo;
                ShowFormOffscreen(form, new Size(1366, 768));
                try
                {
                    ExecuteTouchCheckReturn(form, fx.ProdFoodId, 1m);
                    bool firstLastSent = recTwo.PrintCalls.Count == 1
                        && PageTextsContain(recTwo.PrintCalls[0].PageTexts, "nhiều hành")
                        && kdsRepo.LoadByOrder(openTwo.Bill.Id, KdsSource.Table).Exists(k => k.Note == "ít hành");
                    recTwo.PrintCalls.Clear();

                    ExecuteTouchCheckReturn(form, fx.ProdFoodId, 1m);
                    bool secondPrevSent = recTwo.PrintCalls.Count == 1
                        && PageTextsContain(recTwo.PrintCalls[0].PageTexts, "ít hành")
                        && kdsRepo.LoadByOrder(openTwo.Bill.Id, KdsSource.Table).Count == 0;
                    twoNotesOk = firstLastSent && secondPrevSent;
                }
                finally { if (!form.IsDisposed) form.Close(); }
            }
            svc.CancelBill(new CancelBillRequest { BillId = openTwo.Bill.Id, TableId = fx.Table1Id, Reason = "Dọn 2 ghi chú" });

            // 3. Trả ly không ghi chú rồi xóa dòng không ghi chú -> hủy tiếp ly còn lại ("ít hành")
            ServiceOpResult openDel = svc.OpenTable(fx.Table1Id, true, null);
            fx.CreatedBillIds.Add(openDel.Bill.Id);
            svc.AddItem(openDel.Bill.Id, fx.Table1Id, fx.ProdFoodId, 1m, 100000m, null, null, "");
            svc.AddItem(openDel.Bill.Id, fx.Table1Id, fx.ProdFoodId, 1m, 100000m, null, null, "ít hành");
            var recDel = new ServicePrintOutputRecorder();
            bool returnThenDeleteOk = false;
            using (var form = new TouchOrderForm(admin, svc, tbl1, svc.LoadBill(openDel.Bill.Id)))
            {
                form.SuppressPopup = true;
                form.KitchenPrinterStoreForTest = store;
                form.PrintOutputHandlerForTest = recDel;
                ShowFormOffscreen(form, new Size(1366, 768));
                try
                {
                    form.KitchenButtonForTest.PerformClick();
                    Application.DoEvents();
                    ExecuteTouchCheckReturn(form, fx.ProdFoodId, 1m);
                    recDel.PrintCalls.Clear();

                    ServiceOrderLine emptyLine = svc.LoadBill(openDel.Bill.Id).Lines.Find(l => l.Quantity > 0m && string.IsNullOrEmpty(l.Note));
                    svc.DeleteLine(openDel.Bill.Id, fx.Table1Id, emptyLine.Id, "");
                    string cancelErr;
                    bool sentOverflow = coord.SendCancelOnly(form, null, svc, admin, openDel.Bill.Id, store, "", recDel, null, null, out cancelErr);
                    List<KdsItem> kdsLeft = kdsRepo.LoadByOrder(openDel.Bill.Id, KdsSource.Table);
                    returnThenDeleteOk = sentOverflow
                        && recDel.PrintCalls.Count == 1
                        && PageTextsContain(recDel.PrintCalls[0].PageTexts, "ít hành")
                        && kdsLeft.Count == 0
                        && svc.BuildKitchenPrintPlan(openDel.Bill.Id, store).NoItemsToPrint;
                }
                finally { if (!form.IsDisposed) form.Close(); }
            }
            svc.CancelBill(new CancelBillRequest { BillId = openDel.Bill.Id, TableId = fx.Table1Id, Reason = "Dọn trả+xóa" });

            Check("Trả món báo bếp [N8 + Điểm 3]: Hủy ghi chú rỗng trước rồi gửi sau cùng, trả hai lần ở hai ghi chú, trả rỗng rồi xóa dòng rỗng hủy tiếp ly còn lại",
                n8Ok && twoNotesOk && returnThenDeleteOk,
                SingleLine("n8=" + n8Ok + ", two=" + twoNotesOk + ", retDel=" + returnThenDeleteOk));
        }

        // N11: Gói không có màn hình bếp, trạm đặt "Màn hình" -> trả 1 thì phiếu hủy in ra giấy (máy in mặc định Windows)
        private static void KitchenReturn_TestN11(
            string db, ConfigRepository cfgRepo, UserSession admin, ServicePrintFixture fx, string stScreen)
        {
            SetPrintConfigInt(db, cfgRepo, fx, "TuDongInPhaCheSauKhiGoiMon", 0);
            var svc = new TableService(admin);
            var store = new MemoryKitchenPrinterStore("WIN-DEFAULT-KR");
            var rec = new ServicePrintOutputRecorder();
            ServiceTableInfo tbl1 = svc.LoadTables().Find(t => t.Id == fx.Table1Id);

            ServiceOpResult open11 = svc.OpenTable(fx.Table1Id, true, null);
            fx.CreatedBillIds.Add(open11.Bill.Id);
            svc.AddItem(open11.Bill.Id, fx.Table1Id, fx.ProdServiceId, 2m, 10000m);

            bool n11Ok = false;
            try
            {
                LicenseGate.Configure(
                    () => new KeyInfo { Valid = true, Features = "GOI" },
                    () => 7);

                using (var form = new TouchOrderForm(admin, svc, tbl1, svc.LoadBill(open11.Bill.Id)))
                {
                    form.SuppressPopup = true;
                    form.KitchenPrinterStoreForTest = store;
                    form.DefaultWindowsPrinterForTest = "WIN-DEFAULT-KR";
                    form.PrintOutputHandlerForTest = rec;
                    ShowFormOffscreen(form, new Size(1366, 768));
                    try
                    {
                        form.KitchenButtonForTest.PerformClick();
                        Application.DoEvents();
                        int initialPaperCalls = rec.PrintCalls.Count;
                        rec.PrintCalls.Clear();

                        ExecuteTouchCheckReturn(form, fx.ProdServiceId, 1m);
                        List<KitchenRawLine> tcb = LoadTinCheBienForTest(db, open11.Bill.Id);
                        n11Ok = !FeatureGate.Has(FeaturePart.Bep)
                            && initialPaperCalls == 1
                            && rec.PrintCalls.Count == 1
                            && rec.PrintCalls[0].PrinterName == "WIN-DEFAULT-KR"
                            && PageTextsContain(rec.PrintCalls[0].PageTexts, "-1")
                            && !PageTextsContain(rec.PrintCalls[0].PageTexts, ReturnItemRules.ReturnNote)
                            && tcb.Exists(r => r.Quantity == -1m && r.Note == ReturnItemRules.ReturnNote);
                    }
                    finally { if (!form.IsDisposed) form.Close(); }
                }
            }
            finally
            {
                LicenseGate.Configure(null, null);
                svc.CancelBill(new CancelBillRequest { BillId = open11.Bill.Id, TableId = fx.Table1Id, Reason = "Dọn N11" });
            }

            Check("Trả món báo bếp [N11]: Gói không có màn hình bếp, trạm đặt Màn hình -> trả 1 in phiếu hủy ra giấy máy in mặc định Windows và ghi TINCHEBIEN",
                n11Ok,
                SingleLine("n11=" + n11Ok + ", calls=" + rec.PrintCalls.Count));
        }
    }
}
