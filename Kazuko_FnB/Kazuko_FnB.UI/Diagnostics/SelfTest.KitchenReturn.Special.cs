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
using Kazuko_FnB.UI.Touch;
using Newtonsoft.Json.Linq;

namespace Kazuko_FnB.UI.Diagnostics
{
    public static partial class SelfTest
    {
        // N9: Combo, ly có topping (bản Trà Sữa), đơn tại quầy
        private static void KitchenReturn_TestN9ComboToppingAndCounter(
            string db, ConfigRepository cfgRepo, UserSession admin, ServicePrintFixture fx, string stBoth)
        {
            SetPrintConfigInt(db, cfgRepo, fx, "TuDongInPhaCheSauKhiGoiMon", 0);
            var svc = new TableService(admin);
            var kdsRepo = new KdsRepository(db);
            var store = new MemoryKitchenPrinterStore("FAKE-KR-PAPER", "FAKE-KR-BOTH");
            ServiceTableInfo tbl1 = svc.LoadTables().Find(t => t.Id == fx.Table1Id);

            // 1. Combo: gọi 2 Combo -> gửi bếp -> trả 1 Combo bằng Kiểm đồ -> bếp bớt đúng thành phần của 1 Combo
            ServiceOpResult openCombo = svc.OpenTable(fx.Table1Id, true, null);
            fx.CreatedBillIds.Add(openCombo.Bill.Id);
            svc.AddItem(openCombo.Bill.Id, fx.Table1Id, fx.ProdComboId, 2m, 150000m);
            var recCombo = new ServicePrintOutputRecorder();
            bool comboOk = false;
            using (var form = new TouchOrderForm(admin, svc, tbl1, svc.LoadBill(openCombo.Bill.Id)))
            {
                form.SuppressPopup = true;
                form.KitchenPrinterStoreForTest = store;
                form.PrintOutputHandlerForTest = recCombo;
                ShowFormOffscreen(form, new Size(1366, 768));
                try
                {
                    form.KitchenButtonForTest.PerformClick();
                    Application.DoEvents();
                    List<KdsItem> kdsBefore = kdsRepo.LoadByOrder(openCombo.Bill.Id, KdsSource.Table);
                    decimal qtyBefore = kdsBefore.Count == 1 ? kdsBefore[0].Quantity : 0m;
                    recCombo.PrintCalls.Clear();

                    ExecuteTouchCheckReturn(form, fx.ProdComboId, 1m);
                    List<KdsItem> kdsAfter = kdsRepo.LoadByOrder(openCombo.Bill.Id, KdsSource.Table);
                    comboOk = qtyBefore > 0m
                        && recCombo.PrintCalls.Count == 1
                        && kdsAfter.Count == 1
                        && kdsAfter[0].Quantity == qtyBefore / 2m;
                }
                finally { if (!form.IsDisposed) form.Close(); }
            }
            svc.CancelBill(new CancelBillRequest { BillId = openCombo.Bill.Id, TableId = fx.Table1Id, Reason = "Dọn N9 Combo" });

            // 2. Ly có topping (bản Trà Sữa): 2 ly cùng tên khác topping -> trả ly có topping hủy đúng ghi chú ly đó
            var mtSvc = new TableService(admin) { MilkTeaPrintOverrideForTest = true };
            ServiceOpResult openTop = mtSvc.OpenTable(fx.Table1Id, true, null);
            fx.CreatedBillIds.Add(openTop.Bill.Id);
            var topProd = new MilkTeaTopping { ProductId = fx.ProdDrinkId, ProductName = "Trân châu KR", Price = 5000m, ProductExists = true, IsAvailable = true };
            var cupSize = new MilkTeaSize { ProductId = fx.ProdFoodId, ProductName = "Pho Bo PRT " + fx.Tag, SizeName = "M", Price = 30000m, ProductExists = true, IsAvailable = true };
            var cupWithTop = new MilkTeaCupChoice
            {
                Size = cupSize,
                CupCount = 1m,
                SugarOption = new MilkTeaOption { Id = "KR-DUONG", Group = MilkTeaOptionGroupKind.Sugar, Name = "50% đường" },
                IceOption = new MilkTeaOption { Id = "KR-DA", Group = MilkTeaOptionGroupKind.Ice, Name = "Đá thường" },
                Toppings = new List<MilkTeaToppingChoice> { new MilkTeaToppingChoice { Topping = topProd, Quantity = 1 } }
            };
            mtSvc.AddCup(openTop.Bill.Id, fx.Table1Id, cupWithTop);
            mtSvc.AddItem(openTop.Bill.Id, fx.Table1Id, fx.ProdFoodId, 1m, 30000m, null, null, "Ít đá");
            string topSig = MilkTeaLineRules.ToppingSignature(cupWithTop.Toppings);

            var recTop = new ServicePrintOutputRecorder();
            bool toppingOk = false;
            using (var form = new TouchOrderForm(admin, mtSvc, tbl1, mtSvc.LoadBill(openTop.Bill.Id)))
            {
                form.SuppressPopup = true;
                form.MilkTeaEnabledOverrideForTest = true;
                form.KitchenPrinterStoreForTest = store;
                form.PrintOutputHandlerForTest = recTop;
                ShowFormOffscreen(form, new Size(1366, 768));
                try
                {
                    form.KitchenButtonForTest.PerformClick();
                    Application.DoEvents();
                    recTop.PrintCalls.Clear();

                    ExecuteTouchCheckReturn(form, fx.ProdFoodId, 1m, topSig);
                    List<KdsItem> kdsAfterTop = kdsRepo.LoadByOrder(openTop.Bill.Id, KdsSource.Table);
                    toppingOk = recTop.PrintCalls.Count == 1
                        && PageTextsContain(recTop.PrintCalls[0].PageTexts, "50% đường")
                        && !PageTextsContain(recTop.PrintCalls[0].PageTexts, "Ít đá")
                        && !PageTextsContain(recTop.PrintCalls[0].PageTexts, ReturnItemRules.ReturnNote)
                        && kdsAfterTop.Count == 1
                        && kdsAfterTop[0].Note == "Ít đá"
                        && kdsAfterTop[0].Quantity == 1m;
                }
                finally { if (!form.IsDisposed) form.Close(); }
            }
            mtSvc.CancelBill(new CancelBillRequest { BillId = openTop.Bill.Id, TableId = fx.Table1Id, Reason = "Dọn N9 Topping" });

            // 3. Đơn tại quầy: gọi 2 -> gửi bếp -> trả 1 bằng Kiểm đồ -> báo hủy ngay, KDS còn 1, thanh toán không gửi lại
            bool counterAreaExisted = BookingCount(db, "SELECT COUNT(*) FROM DKHUVUC WHERE ID = @I", "@I", MilkTeaConstants.CounterAreaId) > 0;
            string oldCounterWh = counterAreaExisted
                ? DbHelper.Read(db, conn => DbHelper.Str(DbHelper.Scalar(conn, null, "SELECT DKHOHANGID FROM DKHUVUC WHERE ID = @I", "@I", MilkTeaConstants.CounterAreaId)))
                : null;
            string tempCounterTableId = null;
            bool counterOk = false;
            try
            {
                if (!counterAreaExisted)
                {
                    BookingExec(db,
                        "INSERT INTO DKHUVUC (ID, NAME, DKHOHANGID, DGIAMATHANGID, CACHTINHGIO, TABHIENTHI, STATUS, PARENTID, PARENTDIR, SORTORDER, USERCREATEDID, TIMECREATED) " +
                        "VALUES (@I, 'Tại quầy', @W, '1', 1, 0, 30, '', '', 'ZZQ', 'selftest', CURRENT_TIMESTAMP)",
                        "@I", MilkTeaConstants.CounterAreaId, "@W", fx.WarehouseId);
                }
                else
                {
                    BookingExec(db, "UPDATE DKHUVUC SET STATUS = 30, DKHOHANGID = @W WHERE ID = @I",
                        "@W", fx.WarehouseId, "@I", MilkTeaConstants.CounterAreaId);
                }
                int seatCount = BookingCount(db, "SELECT COUNT(*) FROM DBAN WHERE DKHUVUCID = @A AND STATUS = 30 AND TDONHANGID IS NULL", "@A", MilkTeaConstants.CounterAreaId);
                if (seatCount == 0)
                {
                    tempCounterTableId = DbHelper.NewId();
                    BookingExec(db,
                        "INSERT INTO DBAN (ID, NAME, DKHUVUCID, STATUS, USERCREATEDID, TIMECREATED) VALUES (@I, 'Quầy KR', @A, 30, 'selftest', CURRENT_TIMESTAMP)",
                        "@I", tempCounterTableId, "@A", MilkTeaConstants.CounterAreaId);
                }

                ServiceOpResult openCtr = mtSvc.OpenCounterOrderWithItem(fx.ProdFoodId, 2m, 100000m);
                if (openCtr.Ok && openCtr.Bill != null)
                {
                    fx.CreatedBillIds.Add(openCtr.Bill.Id);
                    ServiceTableInfo ctrTbl = mtSvc.LoadCounterTable(openCtr.Bill.TableId);
                    var recCtr = new ServicePrintOutputRecorder();
                    using (var form = new TouchOrderForm(admin, mtSvc, ctrTbl, openCtr.Bill))
                    {
                        form.SuppressPopup = true;
                        form.MilkTeaEnabledOverrideForTest = true;
                        form.KitchenPrinterStoreForTest = store;
                        form.PrintOutputHandlerForTest = recCtr;
                        form.PaymentDialogOverrideForTest = (ctx, d) => mtSvc.ExecutePayment(new PaymentRequest
                        {
                            PrimaryBillId = openCtr.Bill.Id, PrimaryTableId = openCtr.Bill.TableId, CashTendered = ctx.TotalBills
                        });
                        ShowFormOffscreen(form, new Size(1366, 768));
                        try
                        {
                            form.KitchenButtonForTest.PerformClick();
                            Application.DoEvents();
                            recCtr.PrintCalls.Clear();

                            ExecuteTouchCheckReturn(form, fx.ProdFoodId, 1m);
                            int callsRet = recCtr.PrintCalls.Count;
                            form.PayButtonForTest.PerformClick();
                            Application.DoEvents();
                            List<KdsItem> kdsCtr = kdsRepo.LoadByOrder(openCtr.Bill.Id, KdsSource.Table);
                            counterOk = callsRet == 1
                                && recCtr.PrintCalls.Count == 1
                                && PageTextsContain(recCtr.PrintCalls[0].PageTexts, "-1")
                                && kdsCtr.Count == 1 && kdsCtr[0].Quantity == 1m
                                && mtSvc.LoadBill(openCtr.Bill.Id).PaidFlag == 30;
                        }
                        finally { if (!form.IsDisposed) form.Close(); }
                    }
                }
            }
            finally
            {
                if (!string.IsNullOrEmpty(tempCounterTableId))
                    try { BookingExec(db, "DELETE FROM DBAN WHERE ID = @I", "@I", tempCounterTableId); } catch { }
                if (!counterAreaExisted)
                    try { BookingExec(db, "DELETE FROM DKHUVUC WHERE ID = @I", "@I", MilkTeaConstants.CounterAreaId); } catch { }
                else if (oldCounterWh != null)
                    try { BookingExec(db, "UPDATE DKHUVUC SET DKHOHANGID = @W WHERE ID = @I", "@W", oldCounterWh, "@I", MilkTeaConstants.CounterAreaId); } catch { }
            }

            Check("Trả món báo bếp [N9]: Combo, ly có topping (bản Trà Sữa) và đơn tại quầy trả 1 thì bếp và TR_KDS_MON bớt đúng 1",
                comboOk && toppingOk && counterOk,
                SingleLine("combo=" + comboOk + ", top=" + toppingOk + ", ctr=" + counterOk));
        }

        private static void RunRemoteServerForTest(
            string db,
            string accessKey,
            RemoteKitchenPrintHandler cancelHandler,
            Action<string, CookieContainer> work)
        {
            int port = ReserveFreeLoopbackPort();
            using (var server = new RemoteOrderServer())
            {
                string err;
                if (!server.StartLoopbackForTest(db, "Quan KR", port, accessKey, null, null, cancelHandler, out err))
                    throw new InvalidOperationException("Không khởi động được RemoteOrderServer loopback: " + err);
                var cookies = new CookieContainer();
                work("http://127.0.0.1:" + port, cookies);
            }
        }

        private static int ReserveFreeLoopbackPort()
        {
            var listener = new TcpListener(IPAddress.Loopback, 0);
            listener.Start();
            int port = ((IPEndPoint)listener.LocalEndpoint).Port;
            listener.Stop();
            return port;
        }

        private static JObject RemotePostJson(string url, CookieContainer cookies, object body)
        {
            var req = (HttpWebRequest)WebRequest.Create(url);
            req.Method = "POST";
            req.ContentType = "application/json; charset=utf-8";
            req.CookieContainer = cookies;
            req.Timeout = 10000;
            byte[] bytes = Encoding.UTF8.GetBytes(Newtonsoft.Json.JsonConvert.SerializeObject(body));
            req.ContentLength = bytes.Length;
            using (Stream s = req.GetRequestStream())
                s.Write(bytes, 0, bytes.Length);
            using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
            using (var reader = new StreamReader(resp.GetResponseStream(), Encoding.UTF8))
                return JObject.Parse(reader.ReadToEnd());
        }

        private static string RemoteGetText(string url, CookieContainer cookies)
        {
            var req = (HttpWebRequest)WebRequest.Create(url);
            req.Method = "GET";
            req.CookieContainer = cookies;
            req.Timeout = 10000;
            using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
            using (var reader = new StreamReader(resp.GetResponseStream(), Encoding.UTF8))
                return reader.ReadToEnd();
        }
    }
}
