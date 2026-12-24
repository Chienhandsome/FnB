#if DEBUG
using System;
using System.Collections.Generic;
using System.Data;
using System.Diagnostics;
using System.Globalization;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;

namespace Kazuko_FnB.UI.Diagnostics.MultiClient
{
    internal static class CaseC3PaymentDuplicate
    {
        private const decimal BrewPrice = 50000m;
        private const decimal RawQtyPerBrew = 2m;

        public static void Run(MultiTestOptions options, string workDir, Stopwatch overallTimer, MultiTestReport report)
        {
            string db = options.DatabasePath;
            int workers = options.Workers;
            int rounds = options.Rounds;

            MultiTestSeeder.ApplyCaseConfig(db, InvoiceCycleMode.ByMonth, false, false, false);

            DateTime serverNow = new InvoiceNumberRepository(db).GetServerTimestamp();
            string tag = Guid.NewGuid().ToString("N").Substring(0, 6);

            string storeId = "";
            string storeName = "";
            string unitId = "";
            string unitName = "";
            string warehouseId = "";
            string areaId = "";
            string prodRawMatId = "";
            string prodBrewId = "";
            decimal openingStock = (rounds * RawQtyPerBrew) + 1000m;
            var tableIds = new List<string>(rounds);

            DbHelper.InTransaction(db, (conn, tx) =>
            {
                MultiTestSeeder.EnsureStockProductTypes(conn, tx);
                MultiTestSeeder.ResolveOrCreateStore(conn, tx, serverNow, out storeId, out storeName);
                MultiTestSeeder.ResolveOrCreateUnit(conn, tx, serverNow, out unitId, out unitName);
                warehouseId = MultiTestSeeder.InsertWarehouse(conn, tx, "KHO MT C3 " + tag, storeId, false, serverNow);
                areaId = MultiTestSeeder.InsertArea(conn, tx, "KV MT C3 " + tag, warehouseId, serverNow);
                string groupId = MultiTestSeeder.InsertProductGroup(conn, tx, "Nhom MT C3 " + tag, serverNow);

                prodRawMatId = MultiTestSeeder.InsertProduct(conn, tx, "MT C3 Bot Tra " + tag, groupId, unitId, "2", 0m, 5000m, serverNow);
                prodBrewId = MultiTestSeeder.InsertProduct(conn, tx, "MT C3 Tra Dao " + tag, groupId, unitId, "1", BrewPrice, 10000m, serverNow);
                MultiTestSeeder.InsertRecipe(conn, tx, prodBrewId, prodRawMatId, RawQtyPerBrew, serverNow);
                MultiTestSeeder.InsertOpeningStock(conn, tx, "TONDAU-C3-" + tag, warehouseId, storeId, prodRawMatId, unitId, openingStock, serverNow);

                for (int r = 0; r < rounds; r++)
                    tableIds.Add(MultiTestSeeder.InsertTable(conn, tx, "C3-" + tag + "-" + (r + 1).ToString("0000", CultureInfo.InvariantCulture), areaId, serverNow));
            });

            // Điều phối mở bill và thêm món TUẦN TỰ, không tính giờ.
            UserSession seedSession = MultiTestSessionFactory.Create(db, "mt-seed-c3", "multitest", storeId, storeName, warehouseId);
            AppSession.Current = seedSession;
            var seedSvc = new TableService(seedSession);
            var bills = new List<SeededBillInfo>(rounds);
            decimal expectedMoney = 0m;
            for (int r = 0; r < rounds; r++)
            {
                SeededBillInfo info = MultiTestSeeder.OpenAndAddItemSequential(seedSvc, tableIds[r], prodBrewId, 1m);
                bills.Add(info);
                expectedMoney += info.TongCong;
            }

            var tasksByWorker = new List<List<WorkerRoundTask>>(workers);
            for (int w = 0; w < workers; w++)
            {
                var wTasks = new List<WorkerRoundTask>(rounds);
                for (int r = 0; r < rounds; r++)
                {
                    wTasks.Add(new WorkerRoundTask
                    {
                        RoundIndex = r,
                        OpKind = MultiTestOpKinds.PayBill,
                        Tag = "C3",
                        TableId = bills[r].TableId,
                        BillId = bills[r].BillId,
                        CashTendered = bills[r].TongCong
                    });
                }
                tasksByWorker.Add(wTasks);
            }

            PhaseExecutionSummary phase = MultiTestCoordinator.RunPhase(new PhaseRunRequest
            {
                PhaseName = "C3-ThanhToan",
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

            // Đếm kết quả Services trả về theo từng bill.
            var okByBill = new Dictionary<string, int>(StringComparer.Ordinal);
            var billIdSet = new HashSet<string>(StringComparer.Ordinal);
            for (int r = 0; r < rounds; r++)
            {
                okByBill[bills[r].BillId] = 0;
                billIdSet.Add(bills[r].BillId);
            }
            int svcOkTotal = 0;
            for (int i = 0; i < phase.Results.Count; i++)
            {
                WorkerRoundResult res = phase.Results[i];
                if (res != null && res.Ok)
                {
                    svcOkTotal++;
                    if (!string.IsNullOrEmpty(res.TargetId) && okByBill.ContainsKey(res.TargetId))
                        okByBill[res.TargetId]++;
                }
            }
            int billsOk0 = 0, billsOk1 = 0, billsOkGt1 = 0;
            foreach (int cnt in okByBill.Values)
            {
                if (cnt == 0) billsOk0++;
                else if (cnt == 1) billsOk1++;
                else billsOkGt1++;
            }

            // Đếm trực tiếp trong CSDL bằng kết nối mới.
            int paidBillsDb = 0;
            int exp0 = 0, exp1 = 0, expGt1 = 0;
            decimal materialExportedSql = 0m;
            decimal moneyPaidDb = 0m;
            decimal cashDb = 0m;
            decimal stockByRepo = 0m;
            decimal stockBySql = 0m;
            int dupSottExtra = 0;
            int dupSottGroups = 0;

            DbHelper.Read(db, conn =>
            {
                DataTable dtBills = DbHelper.Table(conn, null,
                    "SELECT H.ID, COALESCE(H.DATHANHTOAN, 0) AS PAID, H.NGAY, COALESCE(H.SOTT, 0) AS SOTT, " +
                    "COALESCE(H.TIENTHANHTOAN, 0) AS TIENTHANHTOAN, COALESCE(H.TIENMAT, 0) AS TIENMAT, " +
                    "(SELECT COUNT(*) FROM TDONHANGCHITIET C WHERE C.TDONHANGID = H.ID AND COALESCE(C.XUATVATTU, 0) = 30 AND COALESCE(C.STATUS, 0) <> -30) AS EXPCNT " +
                    "FROM TDONHANG H INNER JOIN DBAN B ON B.ID = H.DBANID " +
                    "WHERE B.DKHUVUCID = @A AND COALESCE(H.LOAI, 0) = 0 AND COALESCE(H.STATUS, 0) <> -30",
                    "@A", areaId);

                var dates = new HashSet<DateTime>();
                foreach (DataRow row in dtBills.Rows)
                {
                    if (DbHelper.Int(row["PAID"]) == 30)
                    {
                        paidBillsDb++;
                        moneyPaidDb += DbHelper.Dec(row["TIENTHANHTOAN"]);
                        cashDb += DbHelper.Dec(row["TIENMAT"]);
                        if (!(row["NGAY"] is DBNull))
                            dates.Add(Convert.ToDateTime(row["NGAY"]).Date);
                    }
                    int ec = DbHelper.Int(row["EXPCNT"]);
                    if (ec == 0) exp0++;
                    else if (ec == 1) exp1++;
                    else expGt1++;
                }

                materialExportedSql = DbHelper.Dec(DbHelper.Scalar(conn, null,
                    "SELECT COALESCE(SUM(COALESCE(C.SLXUAT, 0)), 0) " +
                    "FROM TDONHANGCHITIET C INNER JOIN TDONHANG H ON H.ID = C.TDONHANGID " +
                    "INNER JOIN DBAN B ON B.ID = H.DBANID " +
                    "WHERE B.DKHUVUCID = @A AND COALESCE(C.XUATVATTU, 0) = 30 AND COALESCE(C.STATUS, 0) <> -30 AND COALESCE(H.STATUS, 0) <> -30",
                    "@A", areaId));

                stockByRepo = ServicePaymentRepository.GetStockBalanceExcludingBillsIn(conn, null, prodRawMatId, warehouseId, null);
                stockBySql = DbHelper.Dec(DbHelper.Scalar(conn, null,
                    "SELECT COALESCE(SUM(COALESCE(C.SLNHAP, 0) - COALESCE(C.SLXUAT, 0)), 0) " +
                    "FROM TDONHANGCHITIET C INNER JOIN TDONHANG H ON H.ID = C.TDONHANGID " +
                    "WHERE C.DMATHANGID = @P AND C.DKHOHANGID = @W AND COALESCE(H.STATUS, 0) <> -30 " +
                    "AND (COALESCE(H.LOAI, 0) <> 0 OR (COALESCE(H.LOAI, 0) = 0 AND COALESCE(H.DATHANHTOAN, 0) = 30))",
                    "@P", prodRawMatId, "@W", warehouseId));

                // Đếm SOTT trùng trong cùng ngày có liên quan tới các bill của ca thử.
                foreach (DateTime d in dates)
                {
                    DataTable dtDay = DbHelper.Table(conn, null,
                        "SELECT H.ID, COALESCE(H.SOTT, 0) AS SOTT FROM TDONHANG H " +
                        "WHERE COALESCE(H.LOAI, 0) = 0 AND COALESCE(H.DATHANHTOAN, 0) = 30 " +
                        "AND COALESCE(H.STATUS, 0) <> -30 AND H.NGAY = @D",
                        "@D", d);
                    var bySott = new Dictionary<int, List<string>>();
                    foreach (DataRow r in dtDay.Rows)
                    {
                        int sott = DbHelper.Int(r["SOTT"]);
                        string id = DbHelper.Str(r["ID"]) ?? "";
                        List<string> ids;
                        if (!bySott.TryGetValue(sott, out ids))
                            bySott[sott] = ids = new List<string>();
                        ids.Add(id);
                    }
                    foreach (KeyValuePair<int, List<string>> kv in bySott)
                    {
                        if (kv.Value.Count <= 1)
                            continue;
                        bool touchesOurs = kv.Value.Exists(id => billIdSet.Contains(id));
                        if (touchesOurs)
                        {
                            dupSottGroups++;
                            dupSottExtra += kv.Value.Count - 1;
                        }
                    }
                }
                return 0;
            });

            decimal expectedMaterial = rounds * RawQtyPerBrew;
            decimal expectedStockLeft = openingStock - expectedMaterial;

            report.AddIntCheck("Số bill đã thanh toán (CSDL)", rounds, paidBillsDb);
            report.AddIntCheck("Tổng số lần Services ExecutePayment trả Ok", rounds, svcOkTotal);
            report.AddIntCheck("Số bill có đúng 1 lần Ok", rounds, billsOk1);
            report.AddIntCheck("Số bill có > 1 lần Ok", 0, billsOkGt1);
            report.AddIntCheck("Số bill có 0 lần Ok", 0, billsOk0);
            report.AddIntCheck("Số bill có đúng 1 dòng xuất vật tư (CSDL)", rounds, exp1);
            report.AddIntCheck("Số bill bị xuất vật tư > 1 lần (CSDL)", 0, expGt1);
            report.AddIntCheck("Số bill không có dòng xuất vật tư (CSDL)", 0, exp0);
            report.AddDecimalCheck("Lượng vật tư đã trừ (SQL XUATVATTU)", expectedMaterial, materialExportedSql);
            report.AddDecimalCheck("Tồn vật tư cuối (ServicePaymentRepository)", expectedStockLeft, stockByRepo);
            report.AddDecimalCheck("Tồn vật tư cuối (SQL độc lập)", expectedStockLeft, stockBySql);
            if (stockByRepo != stockBySql)
            {
                report.AddCheck("Đối chiếu tồn vật tư (Repository = SQL độc lập)",
                    MultiTestReport.FormatDec(stockByRepo), MultiTestReport.FormatDec(stockBySql), false);
            }
            report.AddDecimalCheck("Tổng tiền đã ghi TIENTHANHTOAN (CSDL)", expectedMoney, moneyPaidDb);
            report.AddDecimalCheck("Tổng tiền mặt đã ghi TIENMAT (CSDL)", expectedMoney, cashDb);
            report.AddIntCheck("Số bill trùng SOTT trong cùng ngày", 0, dupSottExtra);

            if (dupSottGroups > 0)
                report.AddNote("Phát hiện " + dupSottGroups + " nhóm SOTT trùng trong cùng ngày (dư " + dupSottExtra + " bill).");
            if (svcOkTotal != paidBillsDb)
                report.AddNote("Lệch C3: Services trả Ok = " + svcOkTotal + ", CSDL có DATHANHTOAN=30 = " + paidBillsDb + ".");
        }
    }
}
#endif
