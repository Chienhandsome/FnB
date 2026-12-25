#if DEBUG
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Threading;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Newtonsoft.Json;

namespace Kazuko_FnB.UI.Diagnostics.MultiClient
{
    /// <summary>
    /// C9: mỗi máy tự bán, lập phiếu, có nghỉ như người thật, trong số giây ở tham số rounds. Cuối ca đối chiếu tiền, tồn, công nợ
    /// với số từng máy tự cộng, và đo thời gian từng thao tác.
    /// </summary>
    internal static class CaseC9MixedSales
    {
        private const decimal BrewPrice = 50000m;
        private const decimal RawPerBrew = 2m;
        private const decimal OpeningStock = 1000000m;
        private const decimal VoucherAmount = 10000m;
        private const double SlowMs = 1000d;
        private const double StuckMs = 10000d;

        /// <summary>Số liệu một máy tự cộng, gửi về qua CreatedNumber.</summary>
        internal sealed class Tally
        {
            public int Bills, Incomes, Purchases, Exports, Failed;
            public decimal Money, Cash, Brews;
            public string FirstError;
            public List<double> Ms = new List<double>();
        }

        public static void Run(MultiTestOptions options, string workDir, Stopwatch overallTimer, MultiTestReport report)
        {
            string db = options.DatabasePath;
            MultiTestSeeder.ApplyCaseConfig(db, InvoiceCycleMode.ByMonth, false, false, false);
            MultiTestSeeder.SetConfigInt(db, "ChoPhepKhachNo", 30);
            SystemConfig.Reload(db);
            DateTime now = new InvoiceNumberRepository(db).GetServerTimestamp();
            string tag = Guid.NewGuid().ToString("N").Substring(0, 6);
            string storeId = "", storeName = "", unitId = "", unitName = "", warehouseId = "", raw = "", brew = "", customer = "", reason = "";
            const int tablesPerWorker = 5;
            var tasks = new List<List<WorkerRoundTask>>();
            DbHelper.InTransaction(db, (conn, tx) =>
            {
                MultiTestSeeder.EnsureStockProductTypes(conn, tx);
                MultiTestSeeder.ResolveOrCreateStore(conn, tx, now, out storeId, out storeName);
                MultiTestSeeder.ResolveOrCreateUnit(conn, tx, now, out unitId, out unitName);
                warehouseId = MultiTestSeeder.InsertWarehouse(conn, tx, "KHO MT C9 " + tag, storeId, false, now);
                string area = MultiTestSeeder.InsertArea(conn, tx, "KV MT C9 " + tag, warehouseId, now);
                string group = MultiTestSeeder.InsertProductGroup(conn, tx, "Nhom MT C9 " + tag, now);
                raw = MultiTestSeeder.InsertProduct(conn, tx, "MT C9 Bot " + tag, group, unitId, "2", 0m, 5000m, now);
                brew = MultiTestSeeder.InsertProduct(conn, tx, "MT C9 Tra " + tag, group, unitId, "1", BrewPrice, 10000m, now);
                MultiTestSeeder.InsertRecipe(conn, tx, brew, raw, RawPerBrew, now);
                MultiTestSeeder.InsertOpeningStock(conn, tx, "TONDAU-C9-" + tag, warehouseId, storeId, raw, unitId, OpeningStock, now);
                customer = MultiTestSeeder.InsertCustomer(conn, tx, "C9" + tag, "Khach MT C9 " + tag, 0, now);
                reason = MultiTestSeeder.InsertCashReason(conn, tx, "Ly do thu C9 " + tag, true, now);
                for (int w = 0; w < options.Workers; w++)
                {
                    var ids = new List<string>();
                    for (int t = 0; t < tablesPerWorker; t++)
                        ids.Add(MultiTestSeeder.InsertTable(conn, tx, "C9-" + tag + "-" + w + "-" + t, area, now));
                    tasks.Add(new List<WorkerRoundTask>
                    {
                        new WorkerRoundTask
                        {
                            OpKind = MultiTestOpKinds.MixedLoop, Tag = "MT-C9-" + tag, DelayMs = options.Rounds * 1000,
                            TableId = string.Join(",", ids.ToArray()), CustomerId = customer, ReasonId = reason,
                            ProductId = brew, ProductName = raw, UnitId = unitId, UnitName = unitName, WarehouseId = warehouseId,
                            DocDate = now.Date
                        }
                    });
                }
            });

            PhaseExecutionSummary phase = MultiTestCoordinator.RunPhase(new PhaseRunRequest
            {
                PhaseName = "C9-BanHonHop", DatabasePath = db, WorkDirectory = workDir,
                StoreId = storeId, StoreName = storeName, WarehouseId = warehouseId, RoundCount = 1, TasksByWorker = tasks,
                OverallTimer = overallTimer,
                OverallLimit = TimeSpan.FromSeconds(options.Rounds + 300),
                RoundTimeout = TimeSpan.FromSeconds(options.Rounds + 120)
            });
            report.RecordPhase(phase);

            var all = new Tally();
            int reported = 0;
            foreach (WorkerRoundResult r in phase.Results)
            {
                if (r == null || !r.Ok)
                    continue;
                var t = JsonConvert.DeserializeObject<Tally>(r.CreatedNumber);
                reported++;
                all.Bills += t.Bills;
                all.Incomes += t.Incomes;
                all.Purchases += t.Purchases;
                all.Exports += t.Exports;
                all.Failed += t.Failed;
                all.Money += t.Money;
                all.Cash += t.Cash;
                all.Brews += t.Brews;
                all.Ms.AddRange(t.Ms);
                if (t.FirstError != null)
                    report.AddNote("Máy " + r.WorkerIndex + ": " + t.FirstError);
            }
            report.AddIntCheck("Số máy chạy trọn ca", options.Workers, reported);
            report.AddIntCheck("Số thao tác bị lỗi", 0, all.Failed);
            Compare(db, warehouseId, raw, customer, "MT-C9-" + tag, all, report);

            all.Ms.Sort();
            double max = all.Ms.Count == 0 ? 0 : all.Ms[all.Ms.Count - 1];
            double p95 = all.Ms.Count == 0 ? 0 : all.Ms[(int)Math.Ceiling(all.Ms.Count * 0.95) - 1];
            report.AddCheck("95% thao tác dưới (ms)", SlowMs.ToString("0"), p95.ToString("0"), all.Ms.Count > 0 && p95 < SlowMs);
            report.AddCheck("Thao tác lâu nhất dưới (ms)", StuckMs.ToString("0"), max.ToString("0"), max < StuckMs);
            report.AddNote("Tổng " + all.Ms.Count + " thao tác, " + all.Bills + " bill, trong " + options.Rounds + " giây.");
        }

        private static void Compare(string db, string warehouseId, string raw, string customer, string note, Tally all, MultiTestReport report)
        {
            DbHelper.Read(db, conn =>
            {
                const string bills = " FROM TDONHANG H WHERE H.LOAI = 0 AND H.DATHANHTOAN = 30 AND H.STATUS <> -30 AND EXISTS "
                    + "(SELECT 1 FROM DBAN B INNER JOIN DKHUVUC K ON K.ID = B.DKHUVUCID WHERE B.ID = H.DBANID AND K.DKHOHANGID = @W)";
                report.AddIntCheck("Số bill đã thanh toán", all.Bills, DbHelper.Int(DbHelper.Scalar(conn, null, "SELECT COUNT(*)" + bills, "@W", warehouseId)));
                report.AddDecimalCheck("Tổng tiền hàng", all.Money, DbHelper.Dec(DbHelper.Scalar(conn, null, "SELECT SUM(H.TONGCONG)" + bills, "@W", warehouseId)));
                report.AddDecimalCheck("Tổng tiền mặt thu", all.Cash, DbHelper.Dec(DbHelper.Scalar(conn, null, "SELECT SUM(H.TIENMAT)" + bills, "@W", warehouseId)));
                report.AddIntCheck("Số phiếu thu", all.Incomes, DbHelper.Int(DbHelper.Scalar(conn, null,
                    "SELECT COUNT(*) FROM TTHUCHI WHERE NOTE = @N AND STATUS <> -30", "@N", note)));
                report.AddIntCheck("Số hóa đơn trùng số", 0, DbHelper.Int(DbHelper.Scalar(conn, null,
                    "SELECT COUNT(*) - COUNT(DISTINCT H.NAME)" + bills, "@W", warehouseId)));
                report.AddDecimalCheck("Tồn kho cuối", OpeningStock + all.Purchases - all.Exports - all.Brews * RawPerBrew,
                    ServicePaymentRepository.GetStockBalanceExcludingBillsIn(conn, null, raw, warehouseId, null));
                return 0;
            });
            report.AddDecimalCheck("Công nợ của khách", all.Money - all.Cash, new DebtRepository(db).GetCustomerDebt(customer));
        }

        /// <summary>Chạy trong tiến trình con.</summary>
        internal static void SellUntilDone(int workerIndex, WorkerRoundTask task, TableService tables, VoucherService vouchers,
            PurchaseService purchases, StockDocumentService exports, UserSession session, WorkerRoundResult result)
        {
            var sum = new Tally();
            var random = new Random(workerIndex * 7919 + 17);
            string[] tableIds = task.TableId.Split(',');
            Stopwatch run = Stopwatch.StartNew();
            string previous = null;
            for (int i = 0; run.ElapsedMilliseconds < task.DelayMs; i++)
            {
                int kind = random.Next(100);
                try
                {
                    if (kind < 70)
                    {
                        string table = tableIds[i % tableIds.Length];
                        Sell(task, tables, table, previous, kind < 10, random, sum);
                        previous = table;
                    }
                    else
                        SaveDocument(kind, task, vouchers, purchases, exports, session, sum);
                }
                catch (Exception ex)
                {
                    sum.Failed++;
                    if (sum.FirstError == null)
                        sum.FirstError = ex.GetType().Name + ": " + ex.Message;
                }
                Thread.Sleep(random.Next(300, 1500));
            }
            result.Ok = true;
            result.CreatedNumber = JsonConvert.SerializeObject(sum);
        }

        private static void Sell(WorkerRoundTask task, TableService tables, string table, string previous, bool onCredit, Random random, Tally sum)
        {
            Must(Timed(sum, () => tables.SelectTable(table, previous)).ErrorMessage);
            ServiceOpResult open = Timed(sum, () => tables.OpenTable(table, true));
            Must(open.Ok ? null : open.ErrorMessage);
            ServiceOrderHeader bill = open.Bill;
            int cups = random.Next(1, 4);
            for (int c = 0; c < cups; c++)
            {
                Thread.Sleep(random.Next(100, 500));
                ServiceOpResult add = Timed(sum, () => tables.AddItem(bill.Id, table, task.ProductId, 1m));
                Must(add.Ok ? null : add.ErrorMessage);
                bill = add.Bill;
            }
            Timed(sum, () => tables.LoadTables());
            decimal cash = onCredit ? BrewPrice / 2 : bill.TongCong;
            PaymentExecutionResult pay = Timed(sum, () => tables.ExecutePayment(new PaymentRequest
            {
                PrimaryBillId = bill.Id, PrimaryTableId = table, CustomerId = onCredit ? task.CustomerId : null,
                CashTendered = cash, ConfirmDateTransfer = true, ConfirmDebt = onCredit
            }));
            Must(pay.Ok ? null : pay.ErrorMessage);
            sum.Bills++;
            sum.Brews += cups;
            sum.Money += bill.TongCong;
            sum.Cash += cash;
        }

        private static void SaveDocument(int kind, WorkerRoundTask task, VoucherService vouchers, PurchaseService purchases,
            StockDocumentService exports, UserSession session, Tally sum)
        {
            if (kind < 80)
            {
                VoucherRow v = VoucherRow.NewDefault(VoucherKind.Income);
                v.Name = vouchers.GenerateNumber(VoucherKind.Income, task.DocDate);
                v.Date = task.DocDate;
                v.ObjectName = "Doi tuong MT";
                v.StoreId = session.CurrentStore.Id;
                v.ReasonId = task.ReasonId;
                v.Amount = VoucherAmount;
                v.Description = "Thu C9";
                v.Note = task.Tag;
                v.NoDebtChange = true;
                VoucherSaveResult saved = Timed(sum, () => vouchers.Save(v));
                Must(saved.Ok ? null : saved.ErrorMessage);
                sum.Incomes++;
            }
            else if (kind < 90)
            {
                PurchaseRow p = PurchaseRow.NewDefault();
                p.Name = purchases.GenerateNumber(task.DocDate);
                p.Date = task.DocDate;
                p.WarehouseId = task.WarehouseId;
                p.Description = "Nhap C9";
                p.Lines = new List<PurchaseLine>
                {
                    new PurchaseLine
                    {
                        ProductId = task.ProductName, ProductName = "Bot C9", UnitId = task.UnitId, UnitName = task.UnitName,
                        BaseUnitId = task.UnitId, BaseUnitName = task.UnitName, RawQuantity = 1m, UnitPrice = 5000m, Note = ""
                    }
                };
                PurchaseSaveResult saved = Timed(sum, () => purchases.Save(p));
                Must(saved.Ok ? null : saved.ErrorMessage);
                sum.Purchases++;
            }
            else
            {
                StockDocumentRow e = StockDocumentRow.NewDefault(StockDocumentKind.Export);
                e.Name = exports.GenerateNumber(task.DocDate);
                e.Date = task.DocDate;
                e.SourceWarehouseId = task.WarehouseId;
                e.Description = "Xuat C9";
                e.Lines = new List<StockDocumentLine>
                {
                    new StockDocumentLine
                    {
                        ProductId = task.ProductName, ProductName = "Bot C9", UnitId = task.UnitId, UnitName = task.UnitName,
                        BaseUnitId = task.UnitId, BaseUnitName = task.UnitName, RawQuantity = 1m, UnitPrice = 5000m, Note = ""
                    }
                };
                StockDocumentSaveResult saved = Timed(sum, () => exports.Save(e));
                Must(saved.Ok ? null : saved.ErrorMessage);
                sum.Exports++;
            }
        }

        private static T Timed<T>(Tally sum, Func<T> work)
        {
            Stopwatch sw = Stopwatch.StartNew();
            try
            {
                return work();
            }
            finally
            {
                sum.Ms.Add(Math.Round(sw.Elapsed.TotalMilliseconds, 1));
            }
        }

        private static void Must(string error)
        {
            if (!string.IsNullOrEmpty(error))
                throw new InvalidOperationException(error);
        }
    }
}
#endif
