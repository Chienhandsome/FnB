#if DEBUG
using System;
using System.Collections.Generic;
using System.Data;
using System.Diagnostics;
using System.Globalization;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.UI.Diagnostics.MultiClient
{
    internal static class CaseC2OpenTable
    {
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
            string warehouseId = "";
            string areaId = "";
            var tableIds = new List<string>(rounds);

            DbHelper.InTransaction(db, (conn, tx) =>
            {
                MultiTestSeeder.ResolveOrCreateStore(conn, tx, serverNow, out storeId, out storeName);
                warehouseId = MultiTestSeeder.InsertWarehouse(conn, tx, "KHO MT C2 " + tag, storeId, false, serverNow);
                areaId = MultiTestSeeder.InsertArea(conn, tx, "KV MT C2 " + tag, warehouseId, serverNow);

                for (int r = 0; r < rounds; r++)
                    tableIds.Add(MultiTestSeeder.InsertTable(conn, tx, "C2-" + tag + "-" + (r + 1).ToString("0000", CultureInfo.InvariantCulture), areaId, serverNow));
            });

            var tasksByWorker = new List<List<WorkerRoundTask>>(workers);
            for (int w = 0; w < workers; w++)
            {
                var wTasks = new List<WorkerRoundTask>(rounds);
                for (int r = 0; r < rounds; r++)
                {
                    wTasks.Add(new WorkerRoundTask
                    {
                        RoundIndex = r,
                        OpKind = MultiTestOpKinds.OpenTable,
                        Tag = "C2",
                        TableId = tableIds[r]
                    });
                }
                tasksByWorker.Add(wTasks);
            }

            PhaseExecutionSummary phase = MultiTestCoordinator.RunPhase(new PhaseRunRequest
            {
                PhaseName = "C2-MoBan",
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

            int tablesWith0 = 0;
            int tablesWith1 = 0;
            int tablesWithGt1 = 0;
            int totalUnpaidBillsDb = 0;

            DbHelper.Read(db, conn =>
            {
                DataTable dt = DbHelper.Table(conn, null,
                    "SELECT B.ID, " +
                    "(SELECT COUNT(*) FROM TDONHANG H WHERE H.DBANID = B.ID AND COALESCE(H.LOAI, 0) = 0 " +
                    "AND COALESCE(H.DATHANHTOAN, 0) = 0 AND COALESCE(H.STATUS, 0) <> -30) AS CNT " +
                    "FROM DBAN B WHERE B.DKHUVUCID = @A",
                    "@A", areaId);

                foreach (DataRow row in dt.Rows)
                {
                    int cnt = DbHelper.Int(row["CNT"]);
                    totalUnpaidBillsDb += cnt;
                    if (cnt == 0) tablesWith0++;
                    else if (cnt == 1) tablesWith1++;
                    else tablesWithGt1++;
                }
                return 0;
            });

            var okPerRound = new int[rounds];
            int svcOkTotal = 0;
            for (int i = 0; i < phase.Results.Count; i++)
            {
                WorkerRoundResult res = phase.Results[i];
                if (res != null && res.Ok)
                {
                    svcOkTotal++;
                    if (res.RoundIndex >= 0 && res.RoundIndex < rounds)
                        okPerRound[res.RoundIndex]++;
                }
            }
            int roundsOkNot1 = 0;
            for (int r = 0; r < rounds; r++)
                if (okPerRound[r] != 1)
                    roundsOkNot1++;

            report.AddIntCheck("Số bàn có 0 bill chưa thanh toán (CSDL)", 0, tablesWith0);
            report.AddIntCheck("Số bàn có đúng 1 bill chưa thanh toán (CSDL)", rounds, tablesWith1);
            report.AddIntCheck("Số bàn có hơn 1 bill chưa thanh toán (CSDL)", 0, tablesWithGt1);
            report.AddIntCheck("Tổng số bill chưa thanh toán trong CSDL", rounds, totalUnpaidBillsDb);
            report.AddIntCheck("Số lần Services OpenTable trả Ok", rounds, svcOkTotal);
            report.AddIntCheck("Số vòng có số lần Ok khác 1", 0, roundsOkNot1);

            if (svcOkTotal != totalUnpaidBillsDb)
                report.AddNote("Lệch C2: Services trả Ok = " + svcOkTotal + ", số bill ghi trong CSDL = " + totalUnpaidBillsDb + ".");
        }
    }
}
#endif
