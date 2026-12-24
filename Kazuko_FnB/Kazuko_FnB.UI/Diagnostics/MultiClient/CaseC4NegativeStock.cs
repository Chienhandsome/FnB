#if DEBUG
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;

namespace Kazuko_FnB.UI.Diagnostics.MultiClient
{
    internal static class CaseC4NegativeStock
    {
        private const decimal ItemPrice = 30000m;

        public static void Run(MultiTestOptions options, string workDir, Stopwatch overallTimer, MultiTestReport report)
        {
            string db = options.DatabasePath;
            int workers = options.Workers;
            int rounds = options.Rounds;
            int totalBills = workers * rounds;
            int initialStockInt = totalBills >= 2 ? (totalBills / 2) : 1;
            decimal initialStock = initialStockInt;
            int expectedPaid = initialStockInt;
            int expectedBlocked = totalBills - expectedPaid;

            MultiTestSeeder.ApplyCaseConfig(db, InvoiceCycleMode.ByMonth, false, false, false);

            DateTime serverNow = new InvoiceNumberRepository(db).GetServerTimestamp();
            string tag = Guid.NewGuid().ToString("N").Substring(0, 6);

            string storeId = "";
            string storeName = "";
            string unitId = "";
            string unitName = "";
            string warehouseId = "";
            string areaId = "";
            string prodId = "";
            var tableIds = new List<string>(totalBills);

            DbHelper.InTransaction(db, (conn, tx) =>
            {
                MultiTestSeeder.EnsureStockProductTypes(conn, tx);
                MultiTestSeeder.ResolveOrCreateStore(conn, tx, serverNow, out storeId, out storeName);
                MultiTestSeeder.ResolveOrCreateUnit(conn, tx, serverNow, out unitId, out unitName);

                // Kho riêng của ca, bật chặn âm kho (CHOPHEPAMKHO = 0).
                warehouseId = MultiTestSeeder.InsertWarehouse(conn, tx, "KHO MT C4 " + tag, storeId, false, serverNow);
                areaId = MultiTestSeeder.InsertArea(conn, tx, "KV MT C4 " + tag, warehouseId, serverNow);
                string groupId = MultiTestSeeder.InsertProductGroup(conn, tx, "Nhom MT C4 " + tag, serverNow);

                // Mặt hàng tính tồn trực tiếp (loại '0'), không định lượng.
                prodId = MultiTestSeeder.InsertProduct(conn, tx, "MT C4 Lon Nuoc " + tag, groupId, unitId, "0", ItemPrice, 15000m, serverNow);
                MultiTestSeeder.InsertOpeningStock(conn, tx, "TONDAU-C4-" + tag, warehouseId, storeId, prodId, unitId, initialStock, serverNow);

                for (int i = 0; i < totalBills; i++)
                    tableIds.Add(MultiTestSeeder.InsertTable(conn, tx, "C4-" + tag + "-" + (i + 1).ToString("0000", CultureInfo.InvariantCulture), areaId, serverNow));
            });

            // Điều phối mở bill và thêm món TUẦN TỰ, không tính giờ.
            UserSession seedSession = MultiTestSessionFactory.Create(db, "mt-seed-c4", "multitest", storeId, storeName, warehouseId);
            AppSession.Current = seedSession;
            var seedSvc = new TableService(seedSession);
            var bills = new List<SeededBillInfo>(totalBills);
            for (int i = 0; i < totalBills; i++)
                bills.Add(MultiTestSeeder.OpenAndAddItemSequential(seedSvc, tableIds[i], prodId, 1m));

            var tasksByWorker = new List<List<WorkerRoundTask>>(workers);
            for (int w = 0; w < workers; w++)
            {
                var wTasks = new List<WorkerRoundTask>(rounds);
                for (int r = 0; r < rounds; r++)
                {
                    SeededBillInfo bill = bills[w * rounds + r];
                    wTasks.Add(new WorkerRoundTask
                    {
                        RoundIndex = r,
                        OpKind = MultiTestOpKinds.PayBill,
                        Tag = "C4",
                        TableId = bill.TableId,
                        BillId = bill.BillId,
                        CashTendered = bill.TongCong
                    });
                }
                tasksByWorker.Add(wTasks);
            }

            PhaseExecutionSummary phase = MultiTestCoordinator.RunPhase(new PhaseRunRequest
            {
                PhaseName = "C4-AmKho",
                DatabasePath = db,
                WorkDirectory = workDir,
                StoreId = storeId,
                StoreName = storeName,
                WarehouseId = warehouseId,
                RoundCount = rounds,
                TasksByWorker = tasksByWorker,
                OverallTimer = overallTimer,
                OverallLimit = MultiTestCoordinator.DefaultOverallLimit,
                RoundTimeout = MultiTestCoordinator.DefaultRoundTimeout
            });
            report.RecordPhase(phase);

            int paidDb = 0;
            int blockedDb = 0;
            decimal stockByRepo = 0m;
            decimal stockBySql = 0m;

            DbHelper.Read(db, conn =>
            {
                paidDb = DbHelper.Int(DbHelper.Scalar(conn, null,
                    "SELECT COUNT(*) FROM TDONHANG H INNER JOIN DBAN B ON B.ID = H.DBANID " +
                    "WHERE B.DKHUVUCID = @A AND COALESCE(H.LOAI, 0) = 0 AND COALESCE(H.DATHANHTOAN, 0) = 30 AND COALESCE(H.STATUS, 0) <> -30",
                    "@A", areaId));

                blockedDb = DbHelper.Int(DbHelper.Scalar(conn, null,
                    "SELECT COUNT(*) FROM TDONHANG H INNER JOIN DBAN B ON B.ID = H.DBANID " +
                    "WHERE B.DKHUVUCID = @A AND COALESCE(H.LOAI, 0) = 0 AND COALESCE(H.DATHANHTOAN, 0) = 0 AND COALESCE(H.STATUS, 0) <> -30",
                    "@A", areaId));

                // Tính tồn cuối bằng đúng hàm ExecutePayment dùng để kiểm và đối chiếu bằng SQL độc lập.
                stockByRepo = ServicePaymentRepository.GetStockBalanceExcludingBillsIn(conn, null, prodId, warehouseId, null);
                stockBySql = DbHelper.Dec(DbHelper.Scalar(conn, null,
                    "SELECT COALESCE(SUM(COALESCE(C.SLNHAP, 0) - COALESCE(C.SLXUAT, 0)), 0) " +
                    "FROM TDONHANGCHITIET C INNER JOIN TDONHANG H ON H.ID = C.TDONHANGID " +
                    "WHERE C.DMATHANGID = @P AND C.DKHOHANGID = @W AND COALESCE(H.STATUS, 0) <> -30 " +
                    "AND (COALESCE(H.LOAI, 0) <> 0 OR (COALESCE(H.LOAI, 0) = 0 AND COALESCE(H.DATHANHTOAN, 0) = 30))",
                    "@P", prodId, "@W", warehouseId));
                return 0;
            });

            int svcOk = 0;
            int svcFail = 0;
            for (int i = 0; i < phase.Results.Count; i++)
            {
                WorkerRoundResult res = phase.Results[i];
                if (res == null) continue;
                if (res.Ok) svcOk++;
                else svcFail++;
            }

            report.AddIntCheck("Số bill xong (CSDL)", expectedPaid, paidDb);
            report.AddIntCheck("Số bill bị chặn / chưa thanh toán (CSDL)", expectedBlocked, blockedDb);
            report.AddIntCheck("Số lần Services trả Ok", expectedPaid, svcOk);
            report.AddIntCheck("Số lần Services bị chặn / lỗi", expectedBlocked, svcFail);
            report.AddDecimalCheck("Tồn cuối (ServicePaymentRepository)", 0m, stockByRepo);
            report.AddDecimalCheck("Tồn cuối (SQL độc lập)", 0m, stockBySql);

            if (stockByRepo != stockBySql)
            {
                report.AddCheck("Đối chiếu tồn cuối (Repository = SQL độc lập)",
                    MultiTestReport.FormatDec(stockByRepo), MultiTestReport.FormatDec(stockBySql), false);
            }
            if (svcOk != paidDb)
                report.AddNote("Lệch C4: Services trả Ok = " + svcOk + ", CSDL có DATHANHTOAN=30 = " + paidDb + ".");
        }
    }
}
#endif
