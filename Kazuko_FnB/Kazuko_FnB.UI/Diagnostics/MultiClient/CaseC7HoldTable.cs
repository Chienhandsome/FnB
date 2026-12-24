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
    /// <summary>C7: nhiều máy cùng tài khoản chọn một bàn đang có bill. Đúng một máy được, máy sau thấy tên máy giữ.</summary>
    internal static class CaseC7HoldTable
    {
        public static string MachineName(int workerIndex)
        {
            return "MAY-" + (workerIndex + 1).ToString("00", CultureInfo.InvariantCulture);
        }

        public static void Run(MultiTestOptions options, string workDir, Stopwatch overallTimer, MultiTestReport report)
        {
            string db = options.DatabasePath;
            MultiTestSeeder.ApplyCaseConfig(db, InvoiceCycleMode.ByMonth, false, false, false);
            SeededTables seed = SeededTables.Create(db, "C7", options.Rounds, 1m);
            // Bật nhiều máy trạm sau khi gieo, để tiến trình điều phối không giữ bàn.
            MultiTestSeeder.SetConfigInt(db, "HeThongChayNhieuMayTram", 30);

            var tasksByWorker = new List<List<WorkerRoundTask>>(options.Workers);
            for (int w = 0; w < options.Workers; w++)
            {
                var tasks = new List<WorkerRoundTask>(options.Rounds);
                for (int r = 0; r < options.Rounds; r++)
                    tasks.Add(new WorkerRoundTask
                    {
                        RoundIndex = r,
                        OpKind = MultiTestOpKinds.SelectTable,
                        Tag = "C7",
                        TableId = seed.Bills[r].TableId,
                        PreviousTableId = r > 0 ? seed.Bills[r - 1].TableId : null
                    });
                tasksByWorker.Add(tasks);
            }

            PhaseExecutionSummary phase = seed.RunPhase("C7-ChonBan", options, workDir, overallTimer, tasksByWorker);
            report.RecordPhase(phase);

            var winners = new Dictionary<int, int>();
            var okPerRound = new int[options.Rounds];
            foreach (WorkerRoundResult res in phase.Results)
            {
                if (!res.Ok || string.IsNullOrEmpty(res.CreatedId))
                    continue;
                okPerRound[res.RoundIndex]++;
                winners[res.RoundIndex] = res.WorkerIndex;
            }
            int roundsNot1 = 0;
            foreach (int count in okPerRound)
                if (count != 1)
                    roundsNot1++;

            int blocked = 0;
            int wrongMessage = 0;
            foreach (WorkerRoundResult res in phase.Results)
            {
                if (res.Ok)
                    continue;
                blocked++;
                int winner;
                string expected = winners.TryGetValue(res.RoundIndex, out winner)
                    ? "đang được thao tác bởi multitest (máy " + MachineName(winner) + ")"
                    : null;
                if (expected == null || (res.ErrorMessage ?? "").IndexOf(expected, StringComparison.Ordinal) < 0)
                    wrongMessage++;
            }

            report.AddIntCheck("Số vòng có số máy chọn được khác 1", 0, roundsNot1);
            report.AddIntCheck("Số lần bị chặn", options.Rounds * (options.Workers - 1), blocked);
            report.AddIntCheck("Số lần bị chặn mà câu báo không nêu đúng máy đang giữ", 0, wrongMessage);
        }
    }

    /// <summary>Bàn có sẵn bill, mỗi bill một món nước, dùng chung cho C7 và C8.</summary>
    internal sealed class SeededTables
    {
        public readonly List<SeededBillInfo> Bills = new List<SeededBillInfo>();
        private string _db;
        private string _storeId = "";
        private string _storeName = "";
        private string _warehouseId = "";

        public static SeededTables Create(string db, string caseName, int count, decimal quantity)
        {
            var seed = new SeededTables { _db = db };
            DateTime now = new InvoiceNumberRepository(db).GetServerTimestamp();
            string tag = caseName + " " + Guid.NewGuid().ToString("N").Substring(0, 6);
            string productId = "";
            var tableIds = new List<string>(count);
            DbHelper.InTransaction(db, (conn, tx) =>
            {
                string unitId, unitName;
                MultiTestSeeder.ResolveOrCreateStore(conn, tx, now, out seed._storeId, out seed._storeName);
                MultiTestSeeder.ResolveOrCreateUnit(conn, tx, now, out unitId, out unitName);
                seed._warehouseId = MultiTestSeeder.InsertWarehouse(conn, tx, "KHO MT " + tag, seed._storeId, true, now);
                string areaId = MultiTestSeeder.InsertArea(conn, tx, "KV MT " + tag, seed._warehouseId, now);
                string groupId = MultiTestSeeder.InsertProductGroup(conn, tx, "Nhom MT " + tag, now);
                productId = MultiTestSeeder.InsertProduct(conn, tx, "MT Tra " + tag, groupId, unitId, "1", 50000m, 10000m, now);
                for (int i = 0; i < count; i++)
                    tableIds.Add(MultiTestSeeder.InsertTable(
                        conn, tx, tag + "-" + (i + 1).ToString("0000", CultureInfo.InvariantCulture), areaId, now));
            });

            UserSession session = MultiTestSessionFactory.Create(
                db, "mt-seed", "multitest", seed._storeId, seed._storeName, seed._warehouseId);
            AppSession.Current = session;
            var svc = new TableService(session);
            foreach (string tableId in tableIds)
                seed.Bills.Add(MultiTestSeeder.OpenAndAddItemSequential(svc, tableId, productId, quantity));
            return seed;
        }

        public PhaseExecutionSummary RunPhase(
            string name,
            MultiTestOptions options,
            string workDir,
            Stopwatch overallTimer,
            List<List<WorkerRoundTask>> tasksByWorker)
        {
            return MultiTestCoordinator.RunPhase(new PhaseRunRequest
            {
                PhaseName = name,
                DatabasePath = _db,
                WorkDirectory = workDir,
                StoreId = _storeId,
                StoreName = _storeName,
                WarehouseId = _warehouseId,
                RoundCount = options.Rounds,
                TasksByWorker = tasksByWorker,
                OverallTimer = overallTimer,
                OverallLimit = MultiTestCoordinator.DefaultOverallLimit,
                RoundTimeout = MultiTestCoordinator.DefaultRoundTimeout
            });
        }
    }
}
#endif
