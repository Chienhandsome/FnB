#if DEBUG
using System;
using System.Collections.Generic;
using System.Data;
using System.Diagnostics;
using FirebirdSql.Data.FirebirdClient;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.UI.Diagnostics.MultiClient
{
    internal static class CaseC6Documents
    {
        private const decimal VoucherAmount = 10000m;
        private const decimal StockUnitPrice = 10000m;

        public static void Run(MultiTestOptions options, string workDir, Stopwatch overallTimer, MultiTestReport report)
        {
            string db = options.DatabasePath;
            int workers = options.Workers;
            int rounds = options.Rounds;

            int rIncome = (rounds / 4) + (rounds % 4 > 0 ? 1 : 0);
            int rExpense = (rounds / 4) + (rounds % 4 > 1 ? 1 : 0);
            int rPurchase = (rounds / 4) + (rounds % 4 > 2 ? 1 : 0);
            int rExport = rounds / 4;

            MultiTestSeeder.ApplyCaseConfig(db, InvoiceCycleMode.ByMonth, false, false, false);

            DateTime serverNow = new InvoiceNumberRepository(db).GetServerTimestamp();
            DateTime docDate = serverNow.Date;
            string tag = Guid.NewGuid().ToString("N").Substring(0, 8);
            string runTag = "MT-C6-" + tag;

            string storeId = "";
            string storeName = "";
            string unitId = "";
            string unitName = "";
            string warehouseId = "";
            string prodId = "";
            string prodName = "MT C6 Hang Kho " + tag;
            string incomeReasonId = "";
            string expenseReasonId = "";

            DbHelper.InTransaction(db, (conn, tx) =>
            {
                MultiTestSeeder.EnsureStockProductTypes(conn, tx);
                MultiTestSeeder.ResolveOrCreateStore(conn, tx, serverNow, out storeId, out storeName);
                MultiTestSeeder.ResolveOrCreateUnit(conn, tx, serverNow, out unitId, out unitName);
                warehouseId = MultiTestSeeder.InsertWarehouse(conn, tx, "KHO MT C6 " + tag, storeId, false, serverNow);
                string groupId = MultiTestSeeder.InsertProductGroup(conn, tx, "Nhom MT C6 " + tag, serverNow);
                prodId = MultiTestSeeder.InsertProduct(conn, tx, prodName, groupId, unitId, "0", 20000m, StockUnitPrice, serverNow);

                decimal openingStock = (workers * rExport) + 1000m;
                MultiTestSeeder.InsertOpeningStock(conn, tx, "TONDAU-C6-" + tag, warehouseId, storeId, prodId, unitId, openingStock, serverNow);

                incomeReasonId = MultiTestSeeder.InsertCashReason(conn, tx, "Ly do thu MT " + tag, true, serverNow);
                expenseReasonId = MultiTestSeeder.InsertCashReason(conn, tx, "Ly do chi MT " + tag, false, serverNow);
            });

            // Bảo đảm quỹ tiền mặt cửa hàng đủ cho toàn bộ phiếu chi (không bị chặn vượt quỹ).
            decimal neededCash = (workers * rExpense * VoucherAmount) + 1000000m;
            MultiTestSeeder.EnsureStoreCashBalance(db, storeId, neededCash, serverNow);

            var tasksByWorker = new List<List<WorkerRoundTask>>(workers);
            for (int w = 0; w < workers; w++)
            {
                var wTasks = new List<WorkerRoundTask>(rounds);
                int rIdx = 0;
                for (int i = 0; i < rIncome; i++)
                {
                    wTasks.Add(new WorkerRoundTask
                    {
                        RoundIndex = rIdx++,
                        OpKind = MultiTestOpKinds.VoucherIncome,
                        Tag = runTag,
                        ReasonId = incomeReasonId,
                        Amount = VoucherAmount,
                        DocDate = docDate
                    });
                }
                for (int i = 0; i < rExpense; i++)
                {
                    wTasks.Add(new WorkerRoundTask
                    {
                        RoundIndex = rIdx++,
                        OpKind = MultiTestOpKinds.VoucherExpense,
                        Tag = runTag,
                        ReasonId = expenseReasonId,
                        Amount = VoucherAmount,
                        DocDate = docDate
                    });
                }
                for (int i = 0; i < rPurchase; i++)
                {
                    wTasks.Add(new WorkerRoundTask
                    {
                        RoundIndex = rIdx++,
                        OpKind = MultiTestOpKinds.PurchaseDoc,
                        Tag = runTag,
                        WarehouseId = warehouseId,
                        ProductId = prodId,
                        ProductName = prodName,
                        UnitId = unitId,
                        UnitName = unitName,
                        Quantity = 1m,
                        UnitPrice = StockUnitPrice,
                        DocDate = docDate
                    });
                }
                for (int i = 0; i < rExport; i++)
                {
                    wTasks.Add(new WorkerRoundTask
                    {
                        RoundIndex = rIdx++,
                        OpKind = MultiTestOpKinds.StockExportDoc,
                        Tag = runTag,
                        WarehouseId = warehouseId,
                        ProductId = prodId,
                        ProductName = prodName,
                        UnitId = unitId,
                        UnitName = unitName,
                        Quantity = 1m,
                        UnitPrice = StockUnitPrice,
                        DocDate = docDate
                    });
                }
                tasksByWorker.Add(wTasks);
            }

            PhaseExecutionSummary phase = MultiTestCoordinator.RunPhase(new PhaseRunRequest
            {
                PhaseName = "C6-Phieu",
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

            int expInc = workers * rIncome;
            int expExp = workers * rExpense;
            int expPur = workers * rPurchase;
            int expOut = workers * rExport;

            int dbInc = 0, dupInc = 0;
            int dbExp = 0, dupExp = 0;
            int dbPur = 0, dupPur = 0;
            int dbOut = 0, dupOut = 0;

            DbHelper.Read(db, conn =>
            {
                CountDocsAndDupes(conn, "TTHUCHI", 0, runTag, out dbInc, out dupInc);
                CountDocsAndDupes(conn, "TTHUCHI", 1, runTag, out dbExp, out dupExp);
                CountDocsAndDupes(conn, "TDONHANG", 1, runTag, out dbPur, out dupPur);
                CountDocsAndDupes(conn, "TDONHANG", 2, runTag, out dbOut, out dupOut);
                return 0;
            });

            int svcInc = CountOkByOp(phase.Results, MultiTestOpKinds.VoucherIncome);
            int svcExp = CountOkByOp(phase.Results, MultiTestOpKinds.VoucherExpense);
            int svcPur = CountOkByOp(phase.Results, MultiTestOpKinds.PurchaseDoc);
            int svcOut = CountOkByOp(phase.Results, MultiTestOpKinds.StockExportDoc);

            AddDocChecks(report, "Phiếu thu", expInc, dbInc, svcInc, dupInc);
            AddDocChecks(report, "Phiếu chi", expExp, dbExp, svcExp, dupExp);
            AddDocChecks(report, "Phiếu nhập kho", expPur, dbPur, svcPur, dupPur);
            AddDocChecks(report, "Phiếu xuất kho", expOut, dbOut, svcOut, dupOut);

            report.AddIntCheck("Tổng số phiếu lưu được (CSDL)", workers * rounds, dbInc + dbExp + dbPur + dbOut);
            report.AddIntCheck("Tổng số phiếu bị trùng số (CSDL)", 0, dupInc + dupExp + dupPur + dupOut);
        }

        private static void AddDocChecks(MultiTestReport report, string label, int expected, int savedDb, int svcOk, int dupDb)
        {
            report.AddIntCheck(label + " - Số phiếu lưu được (CSDL)", expected, savedDb);
            report.AddIntCheck(label + " - Số lần Services trả Ok", expected, svcOk);
            report.AddIntCheck(label + " - Số bị trùng số phiếu (CSDL)", 0, dupDb);
            if (svcOk != savedDb)
                report.AddNote("Lệch C6 (" + label + "): Services trả Ok = " + svcOk + ", CSDL lưu = " + savedDb + ".");
        }

        private static void CountDocsAndDupes(
            FbConnection conn,
            string tableName,
            int loai,
            string runTag,
            out int savedCount,
            out int duplicateCount)
        {
            DataTable dtOurs = DbHelper.Table(conn, null,
                "SELECT NAME FROM " + tableName + " " +
                "WHERE COALESCE(LOAI, 0) = @L AND COALESCE(STATUS, 0) <> -30 AND NOTE = @Tag",
                "@L", loai, "@Tag", runTag);

            savedCount = dtOurs.Rows.Count;
            var distinctOurNames = new HashSet<string>(StringComparer.Ordinal);
            foreach (DataRow r in dtOurs.Rows)
            {
                string name = (DbHelper.Str(r["NAME"]) ?? "").Trim();
                if (name.Length > 0)
                    distinctOurNames.Add(name);
            }

            // Đếm tổng số trùng trên toàn bảng (không xóa) cho mọi số phiếu mà ca thử này đã ghi.
            int dupes = 0;
            foreach (string name in distinctOurNames)
            {
                int totalWithName = DbHelper.Int(DbHelper.Scalar(conn, null,
                    "SELECT COUNT(*) FROM " + tableName + " WHERE NAME = @N AND COALESCE(STATUS, 0) <> -30",
                    "@N", name));
                if (totalWithName > 1)
                    dupes += totalWithName - 1;
            }
            duplicateCount = dupes;
        }

        private static int CountOkByOp(List<WorkerRoundResult> results, string opKind)
        {
            int count = 0;
            for (int i = 0; i < results.Count; i++)
            {
                WorkerRoundResult r = results[i];
                if (r != null && r.Ok && string.Equals(r.OpKind, opKind, StringComparison.Ordinal))
                    count++;
            }
            return count;
        }
    }
}
#endif
