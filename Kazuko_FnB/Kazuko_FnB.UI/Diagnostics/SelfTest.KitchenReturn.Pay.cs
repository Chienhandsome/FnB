using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Windows.Forms;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Services.MilkTea;
using Kazuko_FnB.Services.Remote;
using Kazuko_FnB.UI.Printing;
using Kazuko_FnB.UI.Touch;
using Newtonsoft.Json.Linq;

namespace Kazuko_FnB.UI.Diagnostics
{
    public static partial class SelfTest
    {
        private static void KitchenReturnPayAndSpecialTests(
            string db, ConfigRepository cfgRepo, UserSession admin, ServicePrintFixture fx, string stBoth)
        {
            KitchenReturn_TestN7DesktopAndTouchAndNoteChange(db, cfgRepo, admin, fx, stBoth);
            KitchenReturn_TestN7Phone(db, cfgRepo, admin, fx, stBoth);
            KitchenReturn_TestN9ComboToppingAndCounter(db, cfgRepo, admin, fx, stBoth);
        }

        // N7 (Ca F: máy bàn DoPay, DoGroupPay + gỡ nhóm khi chọn Không, cảm ứng DoPay) + đổi ghi chú thanh toán ngay không sinh hủy
        private static void KitchenReturn_TestN7DesktopAndTouchAndNoteChange(
            string db, ConfigRepository cfgRepo, UserSession admin, ServicePrintFixture fx, string stBoth)
        {
            SetPrintConfigInt(db, cfgRepo, fx, "TuDongInPhaCheSauKhiGoiMon", 0);
            var svc = new TableService(admin);
            var kdsRepo = new KdsRepository(db);
            var coord = new KitchenPrintCoordinator();
            var store = new MemoryKitchenPrinterStore("FAKE-KR-PAPER", "FAKE-KR-BOTH");

            // 1. Máy bàn DoPay: giảm 1 món đã gửi -> thanh toán gửi hủy (-1) + cập nhật KDS; máy in lỗi chọn Không -> bill còn mở
            ServiceOpResult openD = svc.OpenTable(fx.Table1Id, true, null);
            fx.CreatedBillIds.Add(openD.Bill.Id);
            svc.AddItem(openD.Bill.Id, fx.Table1Id, fx.ProdDrinkId, 2m, 40000m); // Paper thuần để thử lỗi in
            svc.AddItem(openD.Bill.Id, fx.Table1Id, fx.ProdFoodId, 2m, 100000m); // PaperAndScreen
            var initRec = new ServicePrintOutputRecorder();
            coord.ExecuteBatches(null, null, svc, db, admin, svc.BuildKitchenPrintPlan(openD.Bill.Id, store), true, initRec, null, null);
            ServiceOrderHeader bD = svc.LoadBill(openD.Bill.Id);
            svc.ReduceLineQty(openD.Bill.Id, fx.Table1Id, bD.Lines.Find(l => l.ProductId == fx.ProdDrinkId).Id, 1m, false);
            svc.ReduceLineQty(openD.Bill.Id, fx.Table1Id, bD.Lines.Find(l => l.ProductId == fx.ProdFoodId).Id, 1m, false);

            var recDesk = new ServicePrintOutputRecorder { ThrowOnPrint = true, ThrowMessage = "Lỗi máy in desktop" };
            bool desktopNoKeepsOpen = false;
            bool desktopPayCancelsOk = false;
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
                    string promptAsked = null;
                    view.ConfirmPayAfterKitchenErrorOverrideForTest = p => { promptAsked = p; return false; };
                    view.PaymentDialogOverrideForTest = ctx => svc.ExecutePayment(new PaymentRequest
                    {
                        PrimaryBillId = openD.Bill.Id, PrimaryTableId = fx.Table1Id, CashTendered = ctx.TotalBills
                    });
                    view.PayButtonForTest.PerformClick();
                    Application.DoEvents();
                    desktopNoKeepsOpen = promptAsked == CounterOrderConstants.KitchenCancelErrorBeforePayPrompt
                        && svc.LoadBill(openD.Bill.Id).PaidFlag == 0;

                    // Sửa máy in -> thanh toán thành công, báo hủy món còn lỗi
                    recDesk.ThrowOnPrint = false;
                    view.PayButtonForTest.PerformClick();
                    Application.DoEvents();
                    List<KdsItem> kdsD = kdsRepo.LoadByOrder(openD.Bill.Id, KdsSource.Table);
                    desktopPayCancelsOk = svc.LoadBill(openD.Bill.Id).PaidFlag == 30
                        && recDesk.PrintCalls.Count >= 1
                        && recDesk.PrintCalls.Exists(c => PageTextsContain(c.PageTexts, "-1"))
                        && kdsD.Exists(k => k.StationId == stBoth && k.Quantity == 1m);
                }
                finally { host.Close(); }
            }

            // 2. Máy bàn DoGroupPay: gộp 2 bàn đều có giảm món đã gửi; lỗi máy in chọn Không phải gỡ nhóm NHOMGUID; sửa máy in -> gửi hủy cả 2 bàn và đóng bill
            ServiceOpResult openG1 = svc.OpenTable(fx.Table1Id, true, null);
            ServiceOpResult openG2 = svc.OpenTable(fx.Table2Id, true, null);
            fx.CreatedBillIds.Add(openG1.Bill.Id);
            fx.CreatedBillIds.Add(openG2.Bill.Id);
            svc.AddItem(openG1.Bill.Id, fx.Table1Id, fx.ProdDrinkId, 2m, 40000m);
            svc.AddItem(openG2.Bill.Id, fx.Table2Id, fx.ProdFoodId, 2m, 100000m);
            coord.ExecuteBatches(null, null, svc, db, admin, svc.BuildKitchenPrintPlan(openG1.Bill.Id, store), true, initRec, null, null);
            coord.ExecuteBatches(null, null, svc, db, admin, svc.BuildKitchenPrintPlan(openG2.Bill.Id, store), true, initRec, null, null);
            svc.ReduceLineQty(openG1.Bill.Id, fx.Table1Id, svc.LoadBill(openG1.Bill.Id).Lines[0].Id, 1m, false);
            svc.ReduceLineQty(openG2.Bill.Id, fx.Table2Id, svc.LoadBill(openG2.Bill.Id).Lines[0].Id, 1m, false);

            var recGrp = new ServicePrintOutputRecorder { ThrowOnPrint = true, ThrowMessage = "Lỗi in nhóm" };
            bool grpNoRestored = false;
            bool grpPayBothOk = false;
            using (var host = MakeOffscreenHost())
            {
                host.ClientSize = new Size(1360, 760);
                var view = new ServiceOrderView(admin) { Dock = DockStyle.Fill, SuppressPopup = true };
                view.TableMapForTest.StopAutoRefresh();
                view.KitchenPrinterStoreForTest = store;
                view.PrintOutputHandlerForTest = recGrp;
                host.Controls.Add(view);
                host.Show();
                Application.DoEvents();
                try
                {
                    ClickServiceTable(view, fx.Table1Id);
                    view.GroupPayPickerOverrideForTest = busy => new List<string> { openG1.Bill.Id, openG2.Bill.Id };
                    int askCount = 0;
                    view.ConfirmPayAfterKitchenErrorOverrideForTest = p => { askCount++; return false; };
                    view.GroupPayDialogOverrideForTest = ctx => svc.ExecutePayment(new PaymentRequest
                    {
                        PrimaryBillId = ctx.PrimaryBillId, PrimaryTableId = fx.Table1Id, GroupGuid = ctx.GroupGuid, CashTendered = ctx.TotalBills
                    });

                    view.GroupPayButtonForTest.PerformClick();
                    Application.DoEvents();
                    ServiceOrderHeader g1AfterNo = svc.LoadBill(openG1.Bill.Id);
                    ServiceOrderHeader g2AfterNo = svc.LoadBill(openG2.Bill.Id);
                    grpNoRestored = askCount == 1
                        && g1AfterNo.PaidFlag == 0 && string.IsNullOrEmpty(g1AfterNo.GroupGuid)
                        && g2AfterNo.PaidFlag == 0 && string.IsNullOrEmpty(g2AfterNo.GroupGuid);

                    recGrp.ThrowOnPrint = false;
                    view.GroupPayButtonForTest.PerformClick();
                    Application.DoEvents();
                    List<KdsItem> kdsG2 = kdsRepo.LoadByOrder(openG2.Bill.Id, KdsSource.Table);
                    grpPayBothOk = svc.LoadBill(openG1.Bill.Id).PaidFlag == 30
                        && svc.LoadBill(openG2.Bill.Id).PaidFlag == 30
                        && recGrp.PrintCalls.Exists(c => c.PrinterName == "FAKE-KR-PAPER" && PageTextsContain(c.PageTexts, "-1"))
                        && kdsG2.Exists(k => k.StationId == stBoth && k.Quantity == 1m);
                }
                finally { host.Close(); }
            }

            // 3. Cảm ứng DoPay (Ca F tắt tự in): giảm món đã gửi rồi bấm Thanh toán -> gửi hủy -1
            ServiceOpResult openT = svc.OpenTable(fx.Table1Id, true, null);
            fx.CreatedBillIds.Add(openT.Bill.Id);
            svc.AddItem(openT.Bill.Id, fx.Table1Id, fx.ProdFoodId, 2m, 100000m);
            coord.ExecuteBatches(null, null, svc, db, admin, svc.BuildKitchenPrintPlan(openT.Bill.Id, store), true, initRec, null, null);
            svc.ReduceLineQty(openT.Bill.Id, fx.Table1Id, svc.LoadBill(openT.Bill.Id).Lines[0].Id, 1m, false);
            var recTouch = new ServicePrintOutputRecorder();
            bool touchPayOk = false;
            ServiceTableInfo tbl1 = svc.LoadTables().Find(t => t.Id == fx.Table1Id);
            using (var form = new TouchOrderForm(admin, svc, tbl1, svc.LoadBill(openT.Bill.Id)))
            {
                form.SuppressPopup = true;
                form.KitchenPrinterStoreForTest = store;
                form.PrintOutputHandlerForTest = recTouch;
                form.PaymentDialogOverrideForTest = (ctx, d) => svc.ExecutePayment(new PaymentRequest
                {
                    PrimaryBillId = openT.Bill.Id, PrimaryTableId = fx.Table1Id, CashTendered = ctx.TotalBills
                });
                ShowFormOffscreen(form, new Size(1366, 768));
                try
                {
                    form.PayButtonForTest.PerformClick();
                    Application.DoEvents();
                    List<KdsItem> kdsT = kdsRepo.LoadByOrder(openT.Bill.Id, KdsSource.Table);
                    touchPayOk = form.BillPaid
                        && recTouch.PrintCalls.Count == 1
                        && PageTextsContain(recTouch.PrintCalls[0].PageTexts, "-1")
                        && kdsT.Count == 1 && kdsT[0].Quantity == 1m;
                }
                finally { if (!form.IsDisposed) form.Close(); }
            }

            Check("Trả món báo bếp [N7/Ca F - Desktop, TT chung, Cảm ứng]: Giảm món đã gửi thanh toán ngay gửi phần hủy; lỗi máy in hỏi 1 lần (chọn Không giữ bill mở và gỡ nhóm)",
                desktopNoKeepsOpen && desktopPayCancelsOk && grpNoRestored && grpPayBothOk && touchPayOk,
                SingleLine("dNo=" + desktopNoKeepsOpen + ", dOk=" + desktopPayCancelsOk + ", gNo=" + grpNoRestored + ", gOk=" + grpPayBothOk + ", tOk=" + touchPayOk));

            // 4. Extra: Đổi ghi chú món đã gửi rồi thanh toán ngay (tắt tự in) KHÔNG sinh dòng hủy
            ServiceOpResult openNc = svc.OpenTable(fx.Table1Id, true, null);
            fx.CreatedBillIds.Add(openNc.Bill.Id);
            svc.AddItem(openNc.Bill.Id, fx.Table1Id, fx.ProdFoodId, 1m, 100000m, null, null, "");
            coord.ExecuteBatches(null, null, svc, db, admin, svc.BuildKitchenPrintPlan(openNc.Bill.Id, store), true, initRec, null, null);
            svc.ChangeLineNote(openNc.Bill.Id, fx.Table1Id, svc.LoadBill(openNc.Bill.Id).Lines[0].Id, "ít hành");
            bool hasCancelAfterNote = svc.HasKitchenCancelPending(openNc.Bill.Id);
            var recNc = new ServicePrintOutputRecorder();
            bool ncPaidNoCancel = false;
            using (var form = new TouchOrderForm(admin, svc, tbl1, svc.LoadBill(openNc.Bill.Id)))
            {
                form.SuppressPopup = true;
                form.KitchenPrinterStoreForTest = store;
                form.PrintOutputHandlerForTest = recNc;
                form.PaymentDialogOverrideForTest = (ctx, d) => svc.ExecutePayment(new PaymentRequest
                {
                    PrimaryBillId = openNc.Bill.Id, PrimaryTableId = fx.Table1Id, CashTendered = ctx.TotalBills
                });
                ShowFormOffscreen(form, new Size(1366, 768));
                try
                {
                    form.PayButtonForTest.PerformClick();
                    Application.DoEvents();
                    List<KdsItem> kdsNc = kdsRepo.LoadByOrder(openNc.Bill.Id, KdsSource.Table);
                    ncPaidNoCancel = !hasCancelAfterNote && form.BillPaid && recNc.PrintCalls.Count == 0
                        && kdsNc.Count == 1 && kdsNc[0].Quantity == 1m && !kdsNc[0].CancelUnconfirmed;
                }
                finally { if (!form.IsDisposed) form.Close(); }
            }

            Check("Trả món báo bếp [Phần B - Đổi ghi chú]: Đổi ghi chú món đã gửi rồi thanh toán ngay không sinh dòng hủy và không hủy thẻ TR_KDS_MON",
                ncPaidNoCancel,
                SingleLine("hasCancel=" + hasCancelAfterNote + ", ok=" + ncPaidNoCancel));
        }

        // N7 Điện thoại (RemoteOrderServer / RemoteOrderRouter.Payment.cs + WebApp/js/pay.js)
        private static void KitchenReturn_TestN7Phone(
            string db, ConfigRepository cfgRepo, UserSession admin, ServicePrintFixture fx, string stBoth)
        {
            SetPrintConfigInt(db, cfgRepo, fx, "TuDongInPhaCheSauKhiGoiMon", 0);
            var svc = new TableService(admin);
            var kdsRepo = new KdsRepository(db);
            var coord = new KitchenPrintCoordinator();
            var store = new MemoryKitchenPrinterStore("FAKE-KR-PAPER", "FAKE-KR-BOTH");
            var initRec = new ServicePrintOutputRecorder();

            string userId = DbHelper.NewId();
            string userName = "krphone_" + fx.Tag.ToLowerInvariant();
            string pass = "1234";
            string accessKey = "KEY-" + fx.Tag;

            BookingExec(db,
                "INSERT INTO SUSER (ID, NAME, USERNAME, \"PASSWORD\", ISADMIN, STATUS, USERCREATEDID) " +
                "VALUES (@I, 'Phone KR', @U, @P, 1, 30, 'selftest')",
                "@I", userId, "@U", userName, "@P", pass);

            try
            {
                // 1. Điện thoại thanh toán khi có món giảm đã gửi -> handler hủy chạy thành công, phiếu hủy + KDS cập nhật, kitchenWarning rỗng
                ServiceOpResult openP1 = svc.OpenTable(fx.Table1Id, true, null);
                fx.CreatedBillIds.Add(openP1.Bill.Id);
                svc.AddItem(openP1.Bill.Id, fx.Table1Id, fx.ProdFoodId, 2m, 100000m);
                coord.ExecuteBatches(null, null, svc, db, admin, svc.BuildKitchenPrintPlan(openP1.Bill.Id, store), true, initRec, null, null);
                svc.ReduceLineQty(openP1.Bill.Id, fx.Table1Id, svc.LoadBill(openP1.Bill.Id).Lines[0].Id, 1m, false);

                var phoneRec = new ServicePrintOutputRecorder();
                int cancelHandlerCalls = 0;
                RemoteKitchenPrintHandler okCancelHandler = (u, bid, tid, dev) =>
                {
                    cancelHandlerCalls++;
                    var ts = new TableService(u) { ActivityDevice = dev };
                    string err;
                    bool ok = new KitchenPrintCoordinator().SendCancelOnly(null, null, ts, u, bid, store, "", phoneRec, null, null, out err);
                    return new RemoteKitchenResult { Ok = ok, Message = err ?? "" };
                };

                bool phoneOkCase = false;
                bool payJsShowsWarning = false;
                bool shortfallKeepsOldError = false;
                RunRemoteServerForTest(db, accessKey, okCancelHandler, (baseUrl, cookies) =>
                {
                    RemotePostJson(baseUrl + "/api/login", cookies, new { k = accessKey, user = userName, pass = pass });
                    string jsText = RemoteGetText(baseUrl + "/app/js/pay.js", cookies);
                    payJsShowsWarning = jsText != null && jsText.IndexOf("kitchenWarning", StringComparison.Ordinal) >= 0;

                    // Thử trả thiếu tiền -> ExecutePayment/kiểm tra thất bại giữ lỗi cũ
                    JObject shortRes = RemotePostJson(baseUrl + "/api/pay/execute", cookies, new
                    {
                        billId = openP1.Bill.Id, tableId = fx.Table1Id, cash = 1000m, transfer = 0m, print = false
                    });
                    shortfallKeepsOldError = shortRes != null && !(bool)shortRes["ok"]
                        && ((string)shortRes["message"] ?? "").IndexOf("thiếu", StringComparison.OrdinalIgnoreCase) >= 0;

                    JObject payRes = RemotePostJson(baseUrl + "/api/pay/execute", cookies, new
                    {
                        billId = openP1.Bill.Id, tableId = fx.Table1Id, cash = 100000m, transfer = 0m, print = false
                    });
                    List<KdsItem> kds1 = kdsRepo.LoadByOrder(openP1.Bill.Id, KdsSource.Table);
                    phoneOkCase = payRes != null && (bool)payRes["ok"]
                        && cancelHandlerCalls == 1
                        && string.IsNullOrEmpty((string)payRes["data"]["kitchenWarning"])
                        && phoneRec.PrintCalls.Count == 1
                        && PageTextsContain(phoneRec.PrintCalls[0].PageTexts, "-1")
                        && kds1.Count == 1 && kds1[0].StationId == stBoth && kds1[0].Quantity == 1m
                        && svc.LoadBill(openP1.Bill.Id).PaidFlag == 30;
                });

                // 2. Handler hủy lỗi -> VẪN thanh toán, trả kitchenWarning và nối vào message; handler null cũng tương tự
                ServiceOpResult openP2 = svc.OpenTable(fx.Table2Id, true, null);
                fx.CreatedBillIds.Add(openP2.Bill.Id);
                svc.AddItem(openP2.Bill.Id, fx.Table2Id, fx.ProdDrinkId, 2m, 40000m);
                coord.ExecuteBatches(null, null, svc, db, admin, svc.BuildKitchenPrintPlan(openP2.Bill.Id, store), true, initRec, null, null);
                svc.ReduceLineQty(openP2.Bill.Id, fx.Table2Id, svc.LoadBill(openP2.Bill.Id).Lines[0].Id, 1m, false);

                bool phoneFailHandlerStillPays = false;
                RunRemoteServerForTest(db, accessKey, (u, bid, tid, dev) => new RemoteKitchenResult { Ok = false, Message = "Mất kết nối máy in bar" }, (baseUrl, cookies) =>
                {
                    RemotePostJson(baseUrl + "/api/login", cookies, new { k = accessKey, user = userName, pass = pass });
                    JObject payRes = RemotePostJson(baseUrl + "/api/pay/execute", cookies, new
                    {
                        billId = openP2.Bill.Id, tableId = fx.Table2Id, cash = 40000m, transfer = 0m, print = false
                    });
                    string kw = payRes != null && payRes["data"] != null ? ((string)payRes["data"]["kitchenWarning"] ?? "") : "";
                    string msg = payRes != null ? ((string)payRes["message"] ?? "") : "";
                    phoneFailHandlerStillPays = payRes != null && (bool)payRes["ok"]
                        && kw.IndexOf("Mất kết nối máy in bar", StringComparison.Ordinal) >= 0
                        && msg.IndexOf("Mất kết nối máy in bar", StringComparison.Ordinal) >= 0
                        && svc.LoadBill(openP2.Bill.Id).PaidFlag == 30;
                });

                ServiceOpResult openP3 = svc.OpenTable(fx.Table3Id, true, null);
                fx.CreatedBillIds.Add(openP3.Bill.Id);
                svc.AddItem(openP3.Bill.Id, fx.Table3Id, fx.ProdDrinkId, 2m, 40000m);
                coord.ExecuteBatches(null, null, svc, db, admin, svc.BuildKitchenPrintPlan(openP3.Bill.Id, store), true, initRec, null, null);
                svc.ReduceLineQty(openP3.Bill.Id, fx.Table3Id, svc.LoadBill(openP3.Bill.Id).Lines[0].Id, 1m, false);

                bool phoneNullHandlerStillPays = false;
                RunRemoteServerForTest(db, accessKey, null, (baseUrl, cookies) =>
                {
                    RemotePostJson(baseUrl + "/api/login", cookies, new { k = accessKey, user = userName, pass = pass });
                    JObject payRes = RemotePostJson(baseUrl + "/api/pay/execute", cookies, new
                    {
                        billId = openP3.Bill.Id, tableId = fx.Table3Id, cash = 40000m, transfer = 0m, print = false
                    });
                    string kw = payRes != null && payRes["data"] != null ? ((string)payRes["data"]["kitchenWarning"] ?? "") : "";
                    phoneNullHandlerStillPays = payRes != null && (bool)payRes["ok"]
                        && kw.Length > 0
                        && svc.LoadBill(openP3.Bill.Id).PaidFlag == 30;
                });

                Check("Trả món báo bếp [N7 - Điện thoại]: Thanh toán gửi hủy trước ExecutePayment; handler lỗi/null vẫn thanh toán và trả kitchenWarning nối vào message; pay.js hiện kitchenWarning",
                    phoneOkCase && phoneFailHandlerStillPays && phoneNullHandlerStillPays && payJsShowsWarning && shortfallKeepsOldError,
                    SingleLine("ok=" + phoneOkCase + ", errPay=" + phoneFailHandlerStillPays + ", nullPay=" + phoneNullHandlerStillPays + ", js=" + payJsShowsWarning + ", short=" + shortfallKeepsOldError));
            }
            finally
            {
                try { BookingExec(db, "DELETE FROM TLUUVET WHERE USERCREATEDID = @I", "@I", userId); } catch { }
                try { BookingExec(db, "DELETE FROM SUSER WHERE ID = @I", "@I", userId); } catch { }
            }
        }
    }
}
