using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.UI.Touch;

namespace Kazuko_FnB.UI.Diagnostics
{
    public static partial class SelfTest
    {
        // Hủy cả hóa đơn: trạm giấy nhận phiếu hủy mọi món còn giữ (docs/specs/tra-mon-bao-bep.md §6).
        private static void KitchenReturn_TestCancelWholeBill(
            string db, ConfigRepository cfgRepo, UserSession admin, ServicePrintFixture fx)
        {
            SetPrintConfigInt(db, cfgRepo, fx, "TuDongInPhaCheSauKhiGoiMon", 0);
            var svc = new TableService(admin);
            var store = new MemoryKitchenPrinterStore("FAKE-KR-PAPER", "FAKE-KR-BOTH");
            var kdsRepo = new KdsRepository(db);
            ServiceTableInfo tbl1 = svc.LoadTables().Find(t => t.Id == fx.Table1Id);

            // 1. Cảm ứng: gửi 3 món ở trạm cả hai + 2 ly ở trạm giấy, trả 1 món, gọi thêm 1 ly chưa gửi -> phiếu hủy -2 và -2.
            ServiceOpResult open = svc.OpenTable(fx.Table1Id, true, null);
            fx.CreatedBillIds.Add(open.Bill.Id);
            svc.AddItem(open.Bill.Id, fx.Table1Id, fx.ProdFoodId, 3m, 100000m);
            svc.AddItem(open.Bill.Id, fx.Table1Id, fx.ProdDrinkId, 2m, 40000m);
            var rec = new ServicePrintOutputRecorder();
            bool touchOk;
            using (var form = CancelWholeBillTouchForm(admin, svc, tbl1, open.Bill.Id, store, rec))
            {
                form.KitchenButtonForTest.PerformClick();
                Application.DoEvents();
                ExecuteTouchCheckReturn(form, fx.ProdFoodId, 1m);
                svc.AddItem(open.Bill.Id, fx.Table1Id, fx.ProdDrinkId, 1m, 40000m);
                rec.PrintCalls.Clear();
                form.CancelBillButtonForTest.PerformClick();
                Application.DoEvents();
                CapturedPrintCall paper = rec.PrintCalls.Find(c => c.PrinterName == "FAKE-KR-PAPER");
                CapturedPrintCall both = rec.PrintCalls.Find(c => c.PrinterName == "FAKE-KR-BOTH");
                touchOk = form.BillCancelled && rec.PrintCalls.Count == 2
                    && paper != null && PageTextsContain(paper.PageTexts, "-2") && !PageTextsContain(paper.PageTexts, "-3")
                    && both != null && PageTextsContain(both.PageTexts, "-2") && !PageTextsContain(both.PageTexts, "-3")
                    && !PageTextsContain(both.PageTexts, ReturnItemRules.ReturnNote)
                    && kdsRepo.LoadByOrder(open.Bill.Id, KdsSource.Table).Count == 0;
            }

            // 2. Cảm ứng, máy in lỗi: hóa đơn vẫn hủy, câu báo nêu tên món để báo bếp.
            ServiceOpResult openErr = svc.OpenTable(fx.Table1Id, true, null);
            fx.CreatedBillIds.Add(openErr.Bill.Id);
            svc.AddItem(openErr.Bill.Id, fx.Table1Id, fx.ProdDrinkId, 2m, 40000m);
            string drinkName = svc.LoadBill(openErr.Bill.Id).Lines[0].ItemName;
            var recErr = new ServicePrintOutputRecorder();
            bool errorOk;
            using (var form = CancelWholeBillTouchForm(admin, svc, tbl1, openErr.Bill.Id, store, recErr))
            {
                form.KitchenButtonForTest.PerformClick();
                Application.DoEvents();
                recErr.ThrowOnPrint = true;
                form.CancelBillButtonForTest.PerformClick();
                Application.DoEvents();
                string warn = form.LastWarningForTest ?? "";
                errorOk = form.BillCancelled && warn.StartsWith("Đã hủy hóa đơn nhưng", StringComparison.Ordinal)
                    && warn.IndexOf("2 " + drinkName, StringComparison.Ordinal) >= 0;
            }

            // 3. Chưa gửi bếp lần nào: không có phiếu hủy, không báo gì.
            ServiceOpResult openNew = svc.OpenTable(fx.Table1Id, true, null);
            fx.CreatedBillIds.Add(openNew.Bill.Id);
            svc.AddItem(openNew.Bill.Id, fx.Table1Id, fx.ProdDrinkId, 2m, 40000m);
            TableTransferResult neverSent = svc.CancelBill(new CancelBillRequest { BillId = openNew.Bill.Id, TableId = fx.Table1Id, Reason = "Chưa gửi" });
            bool neverSentOk = neverSent.Ok && neverSent.KitchenSnapshot == null;

            // 4. Máy bàn: trạm giấy có phiếu hủy, trạm chỉ màn hình thì không in.
            ServiceOpResult openDesk = svc.OpenTable(fx.Table1Id, true, null);
            fx.CreatedBillIds.Add(openDesk.Bill.Id);
            svc.AddItem(openDesk.Bill.Id, fx.Table1Id, fx.ProdDrinkId, 2m, 40000m);
            svc.AddItem(openDesk.Bill.Id, fx.Table1Id, fx.ProdServiceId, 1m, 10000m);
            var recDesk = new ServicePrintOutputRecorder();
            new Printing.KitchenPrintCoordinator().ExecuteBatches(
                null, null, svc, db, admin, svc.BuildKitchenPrintPlan(openDesk.Bill.Id, store), true, recDesk, null, null);
            recDesk.PrintCalls.Clear();
            bool deskOk;
            using (var host = MakeOffscreenHost())
            {
                host.ClientSize = new Size(1360, 760);
                var view = new ServiceOrderView(admin) { Dock = DockStyle.Fill, SuppressPopup = true };
                view.TableMapForTest.StopAutoRefresh();
                view.KitchenPrinterStoreForTest = store;
                view.PrintOutputHandlerForTest = recDesk;
                host.Controls.Add(view);
                host.Show();
                Application.DoEvents();
                try
                {
                    ClickServiceTable(view, fx.Table1Id);
                    view.CancelReasonOverrideForTest = () => "Hủy test";
                    view.CancelBillButtonForTest.RaiseClick();
                    Application.DoEvents();
                    deskOk = view.LastTransferResultForTest != null && view.LastTransferResultForTest.Ok
                        && recDesk.PrintCalls.Count == 1
                        && recDesk.PrintCalls[0].PrinterName == "FAKE-KR-PAPER"
                        && PageTextsContain(recDesk.PrintCalls[0].PageTexts, "-2");
                }
                finally { host.Close(); }
            }

            Check("Trả món báo bếp [Hủy cả bàn]: trạm giấy có phiếu hủy đúng số bếp còn giữ, máy in lỗi vẫn hủy và báo tên món, chưa gửi thì không in",
                touchOk && errorOk && neverSentOk && deskOk,
                SingleLine("touch=" + touchOk + ", err=" + errorOk + ", never=" + neverSentOk + ", desk=" + deskOk));
        }

        private static TouchOrderForm CancelWholeBillTouchForm(
            UserSession admin, TableService svc, ServiceTableInfo table, string billId,
            MemoryKitchenPrinterStore store, ServicePrintOutputRecorder rec)
        {
            var form = new TouchOrderForm(admin, svc, table, svc.LoadBill(billId))
            {
                SuppressPopup = true,
                KitchenPrinterStoreForTest = store,
                PrintOutputHandlerForTest = rec,
                CancelReasonOverrideForTest = () => "Hủy test"
            };
            ShowFormOffscreen(form, new Size(1366, 768));
            return form;
        }
    }
}
