#if DEBUG
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.UI.Diagnostics.MultiClient
{
    internal static class CaseC1InvoiceNumber
    {
        public static void Run(MultiTestOptions options, string workDir, Stopwatch overallTimer, MultiTestReport report)
        {
            string db = options.DatabasePath;
            int workers = options.Workers;
            int roundsDay = options.Rounds >= 2 ? options.Rounds / 2 : options.Rounds;
            int roundsMonth = options.Rounds - roundsDay;

            MultiTestSeeder.ApplyCaseConfig(db, InvoiceCycleMode.ByDay, false, false, false);

            DateTime serverNow = new InvoiceNumberRepository(db).GetServerTimestamp();
            DateTime serverDate = serverNow.Date;
            string tag = Guid.NewGuid().ToString("N").Substring(0, 6);

            string storeId = "";
            string storeName = "";
            string warehouseId = "";
            string areaDayId = "";
            string areaMonthId = "";
            var dayTables = new List<string>(workers * roundsDay);
            var monthTables = new List<string>(workers * roundsMonth);

            DbHelper.InTransaction(db, (conn, tx) =>
            {
                MultiTestSeeder.ResolveOrCreateStore(conn, tx, serverNow, out storeId, out storeName);
                warehouseId = MultiTestSeeder.InsertWarehouse(conn, tx, "KHO MT C1 " + tag, storeId, false, serverNow);
                areaDayId = MultiTestSeeder.InsertArea(conn, tx, "KV MT C1 Ngay " + tag, warehouseId, serverNow);
                areaMonthId = MultiTestSeeder.InsertArea(conn, tx, "KV MT C1 Thang " + tag, warehouseId, serverNow);

                for (int i = 0; i < workers * roundsDay; i++)
                    dayTables.Add(MultiTestSeeder.InsertTable(conn, tx, "C1D-" + tag + "-" + (i + 1).ToString("0000", CultureInfo.InvariantCulture), areaDayId, serverNow));
                for (int i = 0; i < workers * roundsMonth; i++)
                    monthTables.Add(MultiTestSeeder.InsertTable(conn, tx, "C1M-" + tag + "-" + (i + 1).ToString("0000", CultureInfo.InvariantCulture), areaMonthId, serverNow));
            });

            int totalBillsDb = 0;
            int totalDistinctSohd = 0;

            // Nửa đầu: quay vòng theo ngày (SoHoaDonQuayVongTheo = 0).
            if (roundsDay > 0)
            {
                DateTime dayKey = InvoiceNumberFormat.PeriodKey(InvoiceCycleMode.ByDay, serverDate);
                DateTime dayEnd = InvoiceNumberFormat.PeriodEndExclusive(InvoiceCycleMode.ByDay, dayKey).Value;
                ClearPeriod(db, dayKey, dayEnd);
                MultiTestSeeder.SetConfigInt(db, "SoHoaDonQuayVongTheo", (int)InvoiceCycleMode.ByDay);

                PhaseExecutionSummary phaseDay = MultiTestCoordinator.RunPhase(new PhaseRunRequest
                {
                    PhaseName = "C1-Ngay",
                    DatabasePath = db,
                    WorkDirectory = workDir,
                    StoreId = storeId,
                    StoreName = storeName,
                    WarehouseId = warehouseId,
                    RoundCount = roundsDay,
                    TasksByWorker = BuildTasks(workers, roundsDay, dayTables, "C1-DAY"),
                    OverallTimer = overallTimer,
                    OverallLimit = MultiTestCoordinator.DefaultOverallLimit,
                    RoundTimeout = MultiTestCoordinator.DefaultRoundTimeout
                });
                report.RecordPhase(phaseDay);

                int expectedDay = workers * roundsDay;
                int billsDbDay, distinctSohdDay, distinctNameDay, counterRowsDay;
                CountPeriodInDb(db, areaDayId, dayKey, out billsDbDay, out distinctSohdDay, out distinctNameDay, out counterRowsDay);
                int svcOkDay = CountOk(phaseDay.Results);
                int dupSohdDay = Math.Max(0, billsDbDay - distinctSohdDay);
                int dupNameDay = Math.Max(0, billsDbDay - distinctNameDay);

                totalBillsDb += billsDbDay;
                totalDistinctSohd += distinctSohdDay;

                report.AddIntCheck("Kỳ ngày - Số bill trong CSDL", expectedDay, billsDbDay);
                report.AddIntCheck("Kỳ ngày - Số SOHD khác nhau", expectedDay, distinctSohdDay);
                report.AddIntCheck("Kỳ ngày - Số SOHD bị trùng", 0, dupSohdDay);
                report.AddIntCheck("Kỳ ngày - Số dòng TSOHOADON của kỳ", 1, counterRowsDay);
                report.AddIntCheck("Kỳ ngày - Số lần Services trả Ok", expectedDay, svcOkDay);
                if (dupNameDay > 0)
                    report.AddNote("Kỳ ngày có " + dupNameDay + " hóa đơn trùng NAME.");
                if (svcOkDay != billsDbDay)
                    report.AddNote("Lệch kỳ ngày: Services trả Ok = " + svcOkDay + ", CSDL ghi = " + billsDbDay + ".");
            }

            // Nửa sau: quay vòng theo tháng (SoHoaDonQuayVongTheo = 1).
            if (roundsMonth > 0 && !report.Incomplete)
            {
                DateTime monthKey = InvoiceNumberFormat.PeriodKey(InvoiceCycleMode.ByMonth, serverDate);
                DateTime monthEnd = InvoiceNumberFormat.PeriodEndExclusive(InvoiceCycleMode.ByMonth, monthKey).Value;
                ClearPeriod(db, monthKey, monthEnd);
                MultiTestSeeder.SetConfigInt(db, "SoHoaDonQuayVongTheo", (int)InvoiceCycleMode.ByMonth);

                PhaseExecutionSummary phaseMonth = MultiTestCoordinator.RunPhase(new PhaseRunRequest
                {
                    PhaseName = "C1-Thang",
                    DatabasePath = db,
                    WorkDirectory = workDir,
                    StoreId = storeId,
                    StoreName = storeName,
                    WarehouseId = warehouseId,
                    RoundCount = roundsMonth,
                    TasksByWorker = BuildTasks(workers, roundsMonth, monthTables, "C1-MONTH"),
                    OverallTimer = overallTimer,
                    OverallLimit = MultiTestCoordinator.DefaultOverallLimit,
                    RoundTimeout = MultiTestCoordinator.DefaultRoundTimeout
                });
                report.RecordPhase(phaseMonth);

                int expectedMonth = workers * roundsMonth;
                int billsDbMonth, distinctSohdMonth, distinctNameMonth, counterRowsMonth;
                CountPeriodInDb(db, areaMonthId, monthKey, out billsDbMonth, out distinctSohdMonth, out distinctNameMonth, out counterRowsMonth);
                int svcOkMonth = CountOk(phaseMonth.Results);
                int dupSohdMonth = Math.Max(0, billsDbMonth - distinctSohdMonth);
                int dupNameMonth = Math.Max(0, billsDbMonth - distinctNameMonth);

                totalBillsDb += billsDbMonth;
                totalDistinctSohd += distinctSohdMonth;

                report.AddIntCheck("Kỳ tháng - Số bill trong CSDL", expectedMonth, billsDbMonth);
                report.AddIntCheck("Kỳ tháng - Số SOHD khác nhau", expectedMonth, distinctSohdMonth);
                report.AddIntCheck("Kỳ tháng - Số SOHD bị trùng", 0, dupSohdMonth);
                report.AddIntCheck("Kỳ tháng - Số dòng TSOHOADON của kỳ", 1, counterRowsMonth);
                report.AddIntCheck("Kỳ tháng - Số lần Services trả Ok", expectedMonth, svcOkMonth);
                if (dupNameMonth > 0)
                    report.AddNote("Kỳ tháng có " + dupNameMonth + " hóa đơn trùng NAME.");
                if (svcOkMonth != billsDbMonth)
                    report.AddNote("Lệch kỳ tháng: Services trả Ok = " + svcOkMonth + ", CSDL ghi = " + billsDbMonth + ".");
            }

            report.AddIntCheck("Tổng số bill cả 2 kỳ (CSDL)", workers * options.Rounds, totalBillsDb);
            report.AddIntCheck("Tổng số SOHD không trùng cả 2 kỳ", workers * options.Rounds, totalDistinctSohd);
        }

        private static void ClearPeriod(string db, DateTime periodKey, DateTime periodEnd)
        {
            DateTime prevYear = periodKey.AddYears(-1);
            DbHelper.InTransaction(db, (conn, tx) =>
            {
                DbHelper.Exec(conn, tx, "DELETE FROM TSOHOADON WHERE NGAY = @K", "@K", periodKey);
                DbHelper.Exec(conn, tx,
                    "UPDATE TDONHANG SET NGAY = @Prev WHERE COALESCE(LOAI, 0) = 0 AND NGAY >= @S AND NGAY < @E",
                    "@Prev", prevYear, "@S", periodKey, "@E", periodEnd);
            });
        }

        private static List<List<WorkerRoundTask>> BuildTasks(int workers, int rounds, List<string> tableIds, string tag)
        {
            var list = new List<List<WorkerRoundTask>>(workers);
            for (int w = 0; w < workers; w++)
            {
                var wTasks = new List<WorkerRoundTask>(rounds);
                for (int r = 0; r < rounds; r++)
                {
                    wTasks.Add(new WorkerRoundTask
                    {
                        RoundIndex = r,
                        OpKind = MultiTestOpKinds.OpenTable,
                        Tag = tag,
                        TableId = tableIds[w * rounds + r]
                    });
                }
                list.Add(wTasks);
            }
            return list;
        }

        private static void CountPeriodInDb(
            string db,
            string areaId,
            DateTime periodKey,
            out int billCount,
            out int distinctSohd,
            out int distinctName,
            out int counterRows)
        {
            int bills = 0;
            int distSohd = 0;
            int distName = 0;
            int counters = 0;

            DbHelper.Read(db, conn =>
            {
                bills = DbHelper.Int(DbHelper.Scalar(conn, null,
                    "SELECT COUNT(*) FROM TDONHANG H INNER JOIN DBAN B ON B.ID = H.DBANID " +
                    "WHERE B.DKHUVUCID = @A AND COALESCE(H.LOAI, 0) = 0 AND COALESCE(H.STATUS, 0) <> -30",
                    "@A", areaId));

                distSohd = DbHelper.Int(DbHelper.Scalar(conn, null,
                    "SELECT COUNT(DISTINCT H.SOHD) FROM TDONHANG H INNER JOIN DBAN B ON B.ID = H.DBANID " +
                    "WHERE B.DKHUVUCID = @A AND COALESCE(H.LOAI, 0) = 0 AND COALESCE(H.STATUS, 0) <> -30",
                    "@A", areaId));

                distName = DbHelper.Int(DbHelper.Scalar(conn, null,
                    "SELECT COUNT(DISTINCT H.NAME) FROM TDONHANG H INNER JOIN DBAN B ON B.ID = H.DBANID " +
                    "WHERE B.DKHUVUCID = @A AND COALESCE(H.LOAI, 0) = 0 AND COALESCE(H.STATUS, 0) <> -30",
                    "@A", areaId));

                counters = DbHelper.Int(DbHelper.Scalar(conn, null,
                    "SELECT COUNT(*) FROM TSOHOADON WHERE NGAY = @K",
                    "@K", periodKey));

                return 0;
            });

            billCount = bills;
            distinctSohd = distSohd;
            distinctName = distName;
            counterRows = counters;
        }

        private static int CountOk(List<WorkerRoundResult> results)
        {
            int count = 0;
            for (int i = 0; i < results.Count; i++)
                if (results[i] != null && results[i].Ok)
                    count++;
            return count;
        }
    }
}
#endif
