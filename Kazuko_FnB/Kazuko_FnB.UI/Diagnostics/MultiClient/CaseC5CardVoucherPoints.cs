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
    internal static class CaseC5CardVoucherPoints
    {
        private const decimal CardInitialBalance = 100000m;
        private const decimal CardDeductPerBill = 30000m;
        private const decimal CardBillPrice = 50000m;

        private const decimal VoucherValue = 50000m;
        private const decimal VoucherBillPrice = 80000m;

        private const int CustomerInitialPoints = 100;
        private const decimal PointsPerBill = 30m;
        private const decimal PointRate = 1000m;
        private const decimal PointsMoneyPerBill = 30000m;
        private const decimal PointsBillPrice = 50000m;

        public static void Run(MultiTestOptions options, string workDir, Stopwatch overallTimer, MultiTestReport report)
        {
            string db = options.DatabasePath;
            int workers = options.Workers;
            int rounds = options.Rounds;

            MultiTestSeeder.ApplyCaseConfig(db, InvoiceCycleMode.ByMonth, true, true, true, PointRate);

            DateTime serverNow = new InvoiceNumberRepository(db).GetServerTimestamp();
            string tag = Guid.NewGuid().ToString("N").Substring(0, 6);

            string storeId = "";
            string storeName = "";
            string unitId = "";
            string unitName = "";
            string warehouseId = "";
            string areaCardId = "";
            string areaVoucherId = "";
            string areaPointsId = "";
            string prodCardId = "";
            string prodVoucherId = "";
            string prodPointsId = "";

            var cardIds = new List<string>(rounds);
            var voucherIds = new List<string>(rounds);
            var customerIds = new List<string>(rounds);
            var cardTables = new List<string>(rounds * workers);
            var voucherTables = new List<string>(rounds * workers);
            var pointsTables = new List<string>(rounds * workers);

            DbHelper.InTransaction(db, (conn, tx) =>
            {
                MultiTestSeeder.ResolveOrCreateStore(conn, tx, serverNow, out storeId, out storeName);
                MultiTestSeeder.ResolveOrCreateUnit(conn, tx, serverNow, out unitId, out unitName);
                warehouseId = MultiTestSeeder.InsertWarehouse(conn, tx, "KHO MT C5 " + tag, storeId, true, serverNow);
                areaCardId = MultiTestSeeder.InsertArea(conn, tx, "KV MT C5 The " + tag, warehouseId, serverNow);
                areaVoucherId = MultiTestSeeder.InsertArea(conn, tx, "KV MT C5 Voucher " + tag, warehouseId, serverNow);
                areaPointsId = MultiTestSeeder.InsertArea(conn, tx, "KV MT C5 Diem " + tag, warehouseId, serverNow);

                string groupId = MultiTestSeeder.InsertProductGroup(conn, tx, "Nhom MT C5 " + tag, serverNow);
                prodCardId = MultiTestSeeder.InsertProduct(conn, tx, "MT C5 Mon The " + tag, groupId, unitId, "0", CardBillPrice, 10000m, serverNow);
                prodVoucherId = MultiTestSeeder.InsertProduct(conn, tx, "MT C5 Mon Voucher " + tag, groupId, unitId, "0", VoucherBillPrice, 10000m, serverNow);
                prodPointsId = MultiTestSeeder.InsertProduct(conn, tx, "MT C5 Mon Diem " + tag, groupId, unitId, "0", PointsBillPrice, 10000m, serverNow);

                DateTime expiry = serverNow.Date.AddDays(30);
                for (int r = 0; r < rounds; r++)
                {
                    string rs = (r + 1).ToString("000", CultureInfo.InvariantCulture);
                    cardIds.Add(MultiTestSeeder.InsertPrepaidCardWithBalance(conn, tx, "TTT-C5-" + tag + "-" + rs, CardInitialBalance, storeId, expiry, serverNow));
                    voucherIds.Add(MultiTestSeeder.InsertVoucher(conn, tx, "VOU-C5-" + tag + "-" + rs, VoucherValue, expiry, serverNow));
                    customerIds.Add(MultiTestSeeder.InsertCustomer(conn, tx, "KH-C5-" + tag + "-" + rs, "Khach C5 " + tag + " " + rs, CustomerInitialPoints, serverNow));

                    for (int w = 0; w < workers; w++)
                    {
                        string ws = (w + 1).ToString("00", CultureInfo.InvariantCulture);
                        cardTables.Add(MultiTestSeeder.InsertTable(conn, tx, "C5T-" + tag + "-" + rs + "-" + ws, areaCardId, serverNow));
                        voucherTables.Add(MultiTestSeeder.InsertTable(conn, tx, "C5V-" + tag + "-" + rs + "-" + ws, areaVoucherId, serverNow));
                        pointsTables.Add(MultiTestSeeder.InsertTable(conn, tx, "C5D-" + tag + "-" + rs + "-" + ws, areaPointsId, serverNow));
                    }
                }
            });

            // Mở sẵn mọi bill (chưa gắn thẻ / voucher / khách) TUẦN TỰ, không tính giờ.
            UserSession seedSession = MultiTestSessionFactory.Create(db, "mt-seed-c5", "multitest", storeId, storeName, warehouseId);
            AppSession.Current = seedSession;
            var seedSvc = new TableService(seedSession);

            var cardBills = OpenBillsSequential(seedSvc, cardTables, prodCardId, CardDeductPerBill);
            var voucherBills = OpenBillsSequential(seedSvc, voucherTables, prodVoucherId, VoucherValue);
            var pointsBills = OpenBillsSequential(seedSvc, pointsTables, prodPointsId, PointsMoneyPerBill);

            RunPrepaidCardPart(options, workDir, overallTimer, report, storeId, storeName, warehouseId, areaCardId, cardIds, cardBills);
            if (!report.Incomplete)
                RunVoucherPart(options, workDir, overallTimer, report, storeId, storeName, warehouseId, areaVoucherId, voucherIds, voucherBills, serverNow.Date);
            if (!report.Incomplete)
                RunPointsPart(options, workDir, overallTimer, report, storeId, storeName, warehouseId, areaPointsId, customerIds, pointsBills);
        }

        private static List<SeededBillInfo> OpenBillsSequential(TableService svc, List<string> tableIds, string prodId, decimal minBillTotal)
        {
            var list = new List<SeededBillInfo>(tableIds.Count);
            for (int i = 0; i < tableIds.Count; i++)
            {
                SeededBillInfo info = MultiTestSeeder.OpenAndAddItemSequential(svc, tableIds[i], prodId, 1m);
                if (info.TongCong < minBillTotal)
                    throw new InvalidOperationException("Tổng bill mẫu (" + info.TongCong + ") nhỏ hơn giá trị cần trừ (" + minBillTotal + ").");
                list.Add(info);
            }
            return list;
        }

        private static void RunPrepaidCardPart(
            MultiTestOptions options,
            string workDir,
            Stopwatch overallTimer,
            MultiTestReport report,
            string storeId,
            string storeName,
            string warehouseId,
            string areaCardId,
            List<string> cardIds,
            List<SeededBillInfo> bills)
        {
            int workers = options.Workers;
            int rounds = options.Rounds;

            var tasksByWorker = new List<List<WorkerRoundTask>>(workers);
            for (int w = 0; w < workers; w++)
            {
                var wTasks = new List<WorkerRoundTask>(rounds);
                for (int r = 0; r < rounds; r++)
                {
                    SeededBillInfo b = bills[r * workers + w];
                    wTasks.Add(new WorkerRoundTask
                    {
                        RoundIndex = r,
                        OpKind = MultiTestOpKinds.PayBill,
                        Tag = "C5-CARD",
                        TableId = b.TableId,
                        BillId = b.BillId,
                        PrepaidCardId = cardIds[r],
                        PrepaidCardAmount = CardDeductPerBill,
                        CashTendered = b.TongCong - CardDeductPerBill
                    });
                }
                tasksByWorker.Add(wTasks);
            }

            PhaseExecutionSummary phase = MultiTestCoordinator.RunPhase(new PhaseRunRequest
            {
                PhaseName = "C5-TheTraTruoc",
                DatabasePath = options.DatabasePath,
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

            int perRoundExpectedPaid = Math.Min(workers, (int)(CardInitialBalance / CardDeductPerBill));
            int expectedPaid = rounds * perRoundExpectedPaid;
            int expectedBlocked = (rounds * workers) - expectedPaid;
            decimal expectedTotalBalance = rounds * (CardInitialBalance - perRoundExpectedPaid * CardDeductPerBill);

            int paidDb = 0;
            decimal sumRepoBal = 0m;
            decimal sumSqlBal = 0m;
            int negCards = 0;
            bool anyRepoSqlDiff = false;

            DbHelper.Read(options.DatabasePath, conn =>
            {
                paidDb = CountPaidInArea(conn, areaCardId);
                for (int r = 0; r < rounds; r++)
                {
                    decimal balRepo = ServicePaymentRepository.GetPrepaidCardBalanceIn(conn, null, cardIds[r], null);
                    decimal loadedSql = DbHelper.Dec(DbHelper.Scalar(conn, null,
                        "SELECT COALESCE(SUM(COALESCE(THU, 0) - COALESCE(CHI, 0)), 0) FROM TTHUCHI " +
                        "WHERE DTHETRATRUOCID = @C AND COALESCE(STATUS, 0) <> -30",
                        "@C", cardIds[r]));
                    decimal usedSql = DbHelper.Dec(DbHelper.Scalar(conn, null,
                        "SELECT COALESCE(SUM(COALESCE(THETRATRUOC, 0)), 0) FROM TDONHANG " +
                        "WHERE DTHETRATRUOCID = @C AND COALESCE(STATUS, 0) <> -30",
                        "@C", cardIds[r]));
                    decimal balSql = loadedSql - usedSql;

                    sumRepoBal += balRepo;
                    sumSqlBal += balSql;
                    if (balRepo < 0m || balSql < 0m)
                        negCards++;
                    if (balRepo != balSql)
                        anyRepoSqlDiff = true;
                }
                return 0;
            });

            int svcOk = CountOk(phase.Results);
            report.AddIntCheck("Phần 1 (Thẻ) - Số bill xong (CSDL)", expectedPaid, paidDb);
            report.AddIntCheck("Phần 1 (Thẻ) - Số bill bị chặn (CSDL)", expectedBlocked, (rounds * workers) - paidDb);
            report.AddIntCheck("Phần 1 (Thẻ) - Số lần Services trả Ok", expectedPaid, svcOk);
            report.AddDecimalCheck("Phần 1 (Thẻ) - Tổng số dư cuối (ServicePaymentRepository)", expectedTotalBalance, sumRepoBal);
            report.AddDecimalCheck("Phần 1 (Thẻ) - Tổng số dư cuối (SQL độc lập)", expectedTotalBalance, sumSqlBal);
            report.AddIntCheck("Phần 1 (Thẻ) - Số thẻ bị âm số dư", 0, negCards);
            if (anyRepoSqlDiff)
                report.AddCheck("Phần 1 (Thẻ) - Đối chiếu Repository = SQL độc lập",
                    MultiTestReport.FormatDec(sumRepoBal), MultiTestReport.FormatDec(sumSqlBal), false);
            if (svcOk != paidDb)
                report.AddNote("Lệch C5 Phần 1 (Thẻ): Services Ok = " + svcOk + ", CSDL paid = " + paidDb + ".");
        }

        private static void RunVoucherPart(
            MultiTestOptions options,
            string workDir,
            Stopwatch overallTimer,
            MultiTestReport report,
            string storeId,
            string storeName,
            string warehouseId,
            string areaVoucherId,
            List<string> voucherIds,
            List<SeededBillInfo> bills,
            DateTime serverDate)
        {
            int workers = options.Workers;
            int rounds = options.Rounds;

            var tasksByWorker = new List<List<WorkerRoundTask>>(workers);
            for (int w = 0; w < workers; w++)
            {
                var wTasks = new List<WorkerRoundTask>(rounds);
                for (int r = 0; r < rounds; r++)
                {
                    SeededBillInfo b = bills[r * workers + w];
                    wTasks.Add(new WorkerRoundTask
                    {
                        RoundIndex = r,
                        OpKind = MultiTestOpKinds.PayBill,
                        Tag = "C5-VOUCHER",
                        TableId = b.TableId,
                        BillId = b.BillId,
                        VoucherId = voucherIds[r],
                        VoucherAmount = VoucherValue,
                        CashTendered = b.TongCong - VoucherValue
                    });
                }
                tasksByWorker.Add(wTasks);
            }

            PhaseExecutionSummary phase = MultiTestCoordinator.RunPhase(new PhaseRunRequest
            {
                PhaseName = "C5-Voucher",
                DatabasePath = options.DatabasePath,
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

            int expectedPaid = rounds;
            int expectedBlocked = (rounds * workers) - expectedPaid;

            int paidDb = 0;
            int totalUsesSql = 0;
            int vouchersUsedGt1 = 0;
            int vouchersMarkedUsedByRepo = 0;

            DbHelper.Read(options.DatabasePath, conn =>
            {
                paidDb = CountPaidInArea(conn, areaVoucherId);
                for (int r = 0; r < rounds; r++)
                {
                    VoucherInfo vi = ServicePaymentRepository.ValidateVoucherByIdIn(conn, null, voucherIds[r], serverDate, null);
                    if (!vi.IsValid && vi.Error == ServicePaymentConstants.VoucherAlreadyUsed)
                        vouchersMarkedUsedByRepo++;

                    int uses = DbHelper.Int(DbHelper.Scalar(conn, null,
                        "SELECT COUNT(*) FROM TDONHANG WHERE DVOUCHERID = @V AND COALESCE(STATUS, 0) <> -30",
                        "@V", voucherIds[r]));
                    totalUsesSql += uses;
                    if (uses > 1)
                        vouchersUsedGt1++;
                }
                return 0;
            });

            int svcOk = CountOk(phase.Results);
            report.AddIntCheck("Phần 2 (Voucher) - Số bill xong (CSDL)", expectedPaid, paidDb);
            report.AddIntCheck("Phần 2 (Voucher) - Số bill bị chặn (CSDL)", expectedBlocked, (rounds * workers) - paidDb);
            report.AddIntCheck("Phần 2 (Voucher) - Số lần Services trả Ok", expectedPaid, svcOk);
            report.AddIntCheck("Phần 2 (Voucher) - Số lượt gắn voucher (SQL độc lập)", expectedPaid, totalUsesSql);
            report.AddIntCheck("Phần 2 (Voucher) - Số voucher bị dùng > 1 lần", 0, vouchersUsedGt1);
            report.AddIntCheck("Phần 2 (Voucher) - Số voucher báo đã dùng (ServicePaymentRepository)", rounds, vouchersMarkedUsedByRepo);
            if (svcOk != paidDb)
                report.AddNote("Lệch C5 Phần 2 (Voucher): Services Ok = " + svcOk + ", CSDL paid = " + paidDb + ".");
        }

        private static void RunPointsPart(
            MultiTestOptions options,
            string workDir,
            Stopwatch overallTimer,
            MultiTestReport report,
            string storeId,
            string storeName,
            string warehouseId,
            string areaPointsId,
            List<string> customerIds,
            List<SeededBillInfo> bills)
        {
            int workers = options.Workers;
            int rounds = options.Rounds;

            var tasksByWorker = new List<List<WorkerRoundTask>>(workers);
            for (int w = 0; w < workers; w++)
            {
                var wTasks = new List<WorkerRoundTask>(rounds);
                for (int r = 0; r < rounds; r++)
                {
                    SeededBillInfo b = bills[r * workers + w];
                    wTasks.Add(new WorkerRoundTask
                    {
                        RoundIndex = r,
                        OpKind = MultiTestOpKinds.PayBill,
                        Tag = "C5-POINTS",
                        TableId = b.TableId,
                        BillId = b.BillId,
                        CustomerId = customerIds[r],
                        PointsMoney = PointsMoneyPerBill,
                        CashTendered = b.TongCong - PointsMoneyPerBill
                    });
                }
                tasksByWorker.Add(wTasks);
            }

            PhaseExecutionSummary phase = MultiTestCoordinator.RunPhase(new PhaseRunRequest
            {
                PhaseName = "C5-Diem",
                DatabasePath = options.DatabasePath,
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

            int perRoundExpectedPaid = Math.Min(workers, (int)(CustomerInitialPoints / PointsPerBill));
            int expectedPaid = rounds * perRoundExpectedPaid;
            int expectedBlocked = (rounds * workers) - expectedPaid;
            decimal expectedTotalPoints = rounds * (CustomerInitialPoints - perRoundExpectedPaid * PointsPerBill);

            int paidDb = 0;
            decimal sumRepoPts = 0m;
            decimal sumSqlPts = 0m;
            int negCustomers = 0;
            bool anyRepoSqlDiff = false;

            DbHelper.Read(options.DatabasePath, conn =>
            {
                paidDb = CountPaidInArea(conn, areaPointsId);
                for (int r = 0; r < rounds; r++)
                {
                    decimal ptsRepo = ServicePaymentRepository.GetCustomerPointsIn(conn, null, customerIds[r], 1, 0, null);
                    decimal initSql = DbHelper.Dec(DbHelper.Scalar(conn, null,
                        "SELECT COALESCE(DIEMTICHLUYBANDAU, 0) FROM DKHACHHANG WHERE ID = @C",
                        "@C", customerIds[r]));
                    decimal billsSql = DbHelper.Dec(DbHelper.Scalar(conn, null,
                        "SELECT COALESCE(SUM(COALESCE(DIEM, 0) - COALESCE(DIEMGIAM, 0)), 0) FROM TDONHANG " +
                        "WHERE DKHACHHANGID = @C AND COALESCE(LOAI, 0) = 0 AND COALESCE(DATHANHTOAN, 0) = 30 AND COALESCE(STATUS, 0) <> -30",
                        "@C", customerIds[r]));
                    decimal manualSql = DbHelper.Dec(DbHelper.Scalar(conn, null,
                        "SELECT COALESCE(SUM(COALESCE(DIEMTANG, 0) - COALESCE(DIEMGIAM, 0)), 0) FROM TTANGGIAMDIEM " +
                        "WHERE DKHACHHANGID = @C AND COALESCE(STATUS, 0) <> -30",
                        "@C", customerIds[r]));
                    decimal ptsSql = initSql + billsSql + manualSql;

                    sumRepoPts += ptsRepo;
                    sumSqlPts += ptsSql;
                    if (ptsRepo < 0m || ptsSql < 0m)
                        negCustomers++;
                    if (ptsRepo != ptsSql)
                        anyRepoSqlDiff = true;
                }
                return 0;
            });

            int svcOk = CountOk(phase.Results);
            report.AddIntCheck("Phần 3 (Điểm) - Số bill xong (CSDL)", expectedPaid, paidDb);
            report.AddIntCheck("Phần 3 (Điểm) - Số bill bị chặn (CSDL)", expectedBlocked, (rounds * workers) - paidDb);
            report.AddIntCheck("Phần 3 (Điểm) - Số lần Services trả Ok", expectedPaid, svcOk);
            report.AddDecimalCheck("Phần 3 (Điểm) - Tổng điểm cuối (ServicePaymentRepository)", expectedTotalPoints, sumRepoPts);
            report.AddDecimalCheck("Phần 3 (Điểm) - Tổng điểm cuối (SQL độc lập)", expectedTotalPoints, sumSqlPts);
            report.AddIntCheck("Phần 3 (Điểm) - Số khách bị âm điểm", 0, negCustomers);
            if (anyRepoSqlDiff)
                report.AddCheck("Phần 3 (Điểm) - Đối chiếu Repository = SQL độc lập",
                    MultiTestReport.FormatDec(sumRepoPts), MultiTestReport.FormatDec(sumSqlPts), false);
            if (svcOk != paidDb)
                report.AddNote("Lệch C5 Phần 3 (Điểm): Services Ok = " + svcOk + ", CSDL paid = " + paidDb + ".");
        }

        private static int CountPaidInArea(FirebirdSql.Data.FirebirdClient.FbConnection conn, string areaId)
        {
            return DbHelper.Int(DbHelper.Scalar(conn, null,
                "SELECT COUNT(*) FROM TDONHANG H INNER JOIN DBAN B ON B.ID = H.DBANID " +
                "WHERE B.DKHUVUCID = @A AND COALESCE(H.LOAI, 0) = 0 AND COALESCE(H.DATHANHTOAN, 0) = 30 AND COALESCE(H.STATUS, 0) <> -30",
                "@A", areaId));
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
