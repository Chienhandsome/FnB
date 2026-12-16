using System;
using System.Collections.Generic;
using System.Data;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;

namespace Kazuko_FnB.UI.Diagnostics
{
    /// <summary>
    /// Selftest chức năng Thùng rác phiếu thu, phiếu chi (docs/specs/thung-rac-phieu-thu-chi.md §1–§5):
    /// - Chuyển thùng rác (STATUS=-30), mất khỏi lưới, có trong thùng rác, lưu vết TLUUVET;
    /// - Tồn quỹ, công nợ KH/NCC và cả 4 nhóm báo cáo §3 không còn tính phiếu -30; khôi phục thì số trở lại;
    /// - Bộ cấp số đếm cả -30, khôi phục trùng số bị chặn, phiếu liên kết bị chặn, chỉ quản trị được xóa vĩnh viễn.
    /// Phần kiểm giao diện thật nằm ở <c>SelfTest.VoucherTrash.Ui.cs</c>.
    /// </summary>
    public static partial class SelfTest
    {
        private static void VoucherTrashTests(string db)
        {
            UserSession saved = AppSession.Current;
            try
            {
                var admin = new UserSession
                {
                    UserId = "selftest_vtr",
                    UserName = "selftest_vtr",
                    DisplayName = "Selftest VoucherTrash",
                    IsAdmin = true,
                    DatabasePath = db,
                    Permissions = new FunctionPermissions(true)
                };
                AppSession.Current = admin;

                VoucherTrashServiceAndReportsTests(db, admin);
                VoucherTrashUiTests(db, admin);
            }
            finally
            {
                AppSession.Current = saved;
            }
        }

        private static void VoucherTrashServiceAndReportsTests(string db, UserSession admin)
        {
            string tag = DbHelper.NewId().Substring(0, 8).ToUpperInvariant();
            DateTime docDate = new DateTime(2002, 6, 15);
            DateTime fromDate = new DateTime(2002, 6, 1);
            DateTime toDate = new DateTime(2002, 6, 30);
            DateTime nextFrom = new DateTime(2002, 7, 1);
            DateTime nextTo = new DateTime(2002, 7, 31);

            string storeId = DbHelper.NewId();
            string incReasonId = DbHelper.NewId();
            string expReasonId = DbHelper.NewId();
            string custGroupId = DbHelper.NewId();
            string custId = DbHelper.NewId();
            string supGroupId = DbHelper.NewId();
            string supId = DbHelper.NewId();
            string bookingId = DbHelper.NewId();
            string linkedId = DbHelper.NewId();
            var voucherIds = new List<string>();
            var cfgRepo = new ConfigRepository(db);
            int origLogFlag = SystemConfig.GetInt(ActivityConstants.ConfigKey);

            try
            {
                cfgRepo.Save(new[] { new ConfigChange { Name = ActivityConstants.ConfigKey, DataType = 3, IntValue = 30 } }, admin.UserId);
                SystemConfig.Reload(db);

                DateTime now = DbHelper.Now();
                BookingExec(db, "INSERT INTO DCUAHANG (ID, NAME, STATUS, USERCREATEDID) VALUES (@I, @N, 30, 'selftest_vtr')",
                    "@I", storeId, "@N", "CH VTR " + tag);
                BookingExec(db, "INSERT INTO DLYDOTHUCHI (ID, NAME, LALYDOTHU, LOAILYDO, STATUS, USERCREATEDID) VALUES (@I, @N, 30, -1, 30, 'selftest_vtr')",
                    "@I", incReasonId, "@N", "LD Thu VTR " + tag);
                BookingExec(db, "INSERT INTO DLYDOTHUCHI (ID, NAME, LALYDOTHU, LOAILYDO, STATUS, USERCREATEDID) VALUES (@I, @N, 0, 1, 30, 'selftest_vtr')",
                    "@I", expReasonId, "@N", "LD Chi VTR " + tag);
                BookingExec(db, "INSERT INTO DNHOMKHACHHANG (ID, NAME, STATUS, USERCREATEDID, TIMECREATED) VALUES (@I, @N, 30, 'selftest_vtr', @T)",
                    "@I", custGroupId, "@N", "Nhóm KH VTR " + tag, "@T", now);
                BookingExec(db, "INSERT INTO DKHACHHANG (ID, MAKHACH, NAME, DNHOMKHACHHANGID, STATUS, USERCREATEDID, TIMECREATED) VALUES (@I, @C, @N, @G, 30, 'selftest_vtr', @T)",
                    "@I", custId, "@C", "KHVTR_" + tag, "@N", "Khách VTR " + tag, "@G", custGroupId, "@T", now);
                BookingExec(db, "INSERT INTO DNHOMNHACUNGCAP (ID, NAME, STATUS, USERCREATEDID, TIMECREATED) VALUES (@I, @N, 30, 'selftest_vtr', @T)",
                    "@I", supGroupId, "@N", "Nhóm NCC VTR " + tag, "@T", now);
                BookingExec(db, "INSERT INTO DNHACUNGCAP (ID, MANHACUNGCAP, NAME, DNHOMNHACUNGCAPID, STATUS, USERCREATEDID, TIMECREATED) VALUES (@I, @C, @N, @G, 30, 'selftest_vtr', @T)",
                    "@I", supId, "@C", "NCCVTR_" + tag, "@N", "NCC VTR " + tag, "@G", supGroupId, "@T", now);

                var svc = new VoucherService(admin);
                var debtRepo = new DebtRepository(db);
                var sqlSvc = new SqlReportService(db);

                decimal baseCash = ReadStoreCashBalance(db, storeId);
                decimal baseSqlFundClose = ReadCashFundClosing(sqlSvc, fromDate, toDate);
                decimal baseSqlFundNextOpen = ReadCashFundOpening(sqlSvc, nextFrom, nextTo);

                string ptNum = svc.GenerateNumber(VoucherKind.Income, docDate);
                var ptRow = new VoucherRow
                {
                    Name = ptNum, Date = docDate, Kind = VoucherKind.Income,
                    ObjectType = PhieuThuRules.Customer, CustomerId = custId, ObjectName = "Khách VTR " + tag,
                    StoreId = storeId, ReasonId = incReasonId, Amount = 100000m,
                    Transfer = false, NoDebtChange = false, Description = "Thu công nợ VTR " + tag
                };
                VoucherSaveResult rPt = svc.Save(ptRow);
                if (rPt.Ok) voucherIds.Add(rPt.SavedId);

                string pcNum = svc.GenerateNumber(VoucherKind.Expense, docDate);
                var pcRow = new VoucherRow
                {
                    Name = pcNum, Date = docDate, Kind = VoucherKind.Expense,
                    ObjectType = PhieuThuRules.Supplier, SupplierId = supId, ObjectName = "NCC VTR " + tag,
                    StoreId = storeId, ReasonId = expReasonId, Amount = 40000m,
                    Transfer = false, NoDebtChange = false, Description = "Chi NCC VTR " + tag
                };
                VoucherSaveResult rPc = svc.Save(pcRow);
                if (rPc.Ok) voucherIds.Add(rPc.SavedId);

                if (!rPt.Ok || !rPc.Ok)
                {
                    Check("Thùng rác phiếu §5: tạo phiếu mẫu thu/chi", false,
                        SingleLine("pt=" + rPt.ErrorMessage + ", pc=" + rPc.ErrorMessage));
                    return;
                }

                // Đo số liệu khi cả hai phiếu đang hoạt động (STATUS = 30).
                VoucherMoneySnapshot activeSnap = ReadVoucherMoneySnapshot(
                    db, sqlSvc, debtRepo, storeId, expReasonId, custGroupId, custId, "KHVTR_" + tag,
                    supGroupId, supId, "NCCVTR_" + tag, fromDate, toDate, nextFrom, nextTo);

                bool activeOk = activeSnap.StoreCash - baseCash == 60000m
                    && activeSnap.CustDebt == -100000m
                    && activeSnap.SupDebt == -40000m
                    && activeSnap.BusinessResultFixed == 40000m
                    && activeSnap.DailyCashIn == 100000m && activeSnap.DailyCashOut == 40000m && activeSnap.DailyCount == 2
                    && activeSnap.RevenueOtherIn == 100000m && activeSnap.RevenueOtherOut == 40000m
                    && activeSnap.B1CustPeriodPaid == 100000m && activeSnap.B1CustSummary == -100000m && activeSnap.B1CustReconcileClosing == -100000m
                    && activeSnap.B1SupPeriodPaid == 40000m && activeSnap.B1SupSummary == -40000m && activeSnap.B1SupReconcileClosing == -40000m
                    && activeSnap.B1FundClose - baseSqlFundClose == 60000m
                    && activeSnap.B1FundNextOpen - baseSqlFundNextOpen == 60000m;

                // §5 tiêu chí 1: chuyển thùng rác -> STATUS=-30, mất khỏi lưới, có trong thùng rác, có lưu vết, mọi số tiền & 4 báo cáo §3 không còn tính.
                VoucherDeleteResult movePt = svc.MoveToRecycle(ptRow.Id);
                VoucherDeleteResult movePc = svc.MoveToRecycle(pcRow.Id);
                VoucherRow ptAfterMove = svc.LoadById(ptRow.Id);
                VoucherRow pcAfterMove = svc.LoadById(pcRow.Id);
                string movePtNote = ReadLatestAuditNote(db, ptRow.Id);
                string movePcNote = ReadLatestAuditNote(db, pcRow.Id);

                var activeIncFilter = new VoucherFilter { Kind = VoucherKind.Income, FromDate = fromDate, ToDate = toDate, StoreId = storeId };
                var activeExpFilter = new VoucherFilter { Kind = VoucherKind.Expense, FromDate = fromDate, ToDate = toDate, StoreId = storeId };
                bool goneFromActive = !svc.LoadList(activeIncFilter).Exists(x => x.Id == ptRow.Id)
                    && !svc.LoadList(activeExpFilter).Exists(x => x.Id == pcRow.Id);
                bool presentInTrash = svc.LoadRecycled(VoucherKind.Income).Exists(x => x.Id == ptRow.Id)
                    && svc.LoadRecycled(VoucherKind.Expense).Exists(x => x.Id == pcRow.Id);

                VoucherMoneySnapshot trashSnap = ReadVoucherMoneySnapshot(
                    db, sqlSvc, debtRepo, storeId, expReasonId, custGroupId, custId, "KHVTR_" + tag,
                    supGroupId, supId, "NCCVTR_" + tag, fromDate, toDate, nextFrom, nextTo);

                bool excludedEverywhere = trashSnap.StoreCash == baseCash
                    && trashSnap.CustDebt == 0m
                    && trashSnap.SupDebt == 0m
                    && trashSnap.BusinessResultFixed == 0m
                    && trashSnap.DailyCashIn == 0m && trashSnap.DailyCashOut == 0m && trashSnap.DailyCount == 0
                    && trashSnap.RevenueOtherIn == 0m && trashSnap.RevenueOtherOut == 0m
                    && trashSnap.B1CustPeriodPaid == 0m && trashSnap.B1CustSummary == 0m && trashSnap.B1CustReconcileClosing == 0m
                    && trashSnap.B1SupPeriodPaid == 0m && trashSnap.B1SupSummary == 0m && trashSnap.B1SupReconcileClosing == 0m
                    && trashSnap.B1FundClose == baseSqlFundClose
                    && trashSnap.B1FundNextOpen == baseSqlFundNextOpen;

                Check("Thùng rác phiếu §5 #1 (chuyển thùng rác & 4 nhóm báo cáo §3): STATUS=-30, ẩn lưới, có thùng rác, lưu vết, tồn quỹ/công nợ/KQKD/HĐ ngày/Doanh thu/SQL B1 không còn tính",
                    activeOk && movePt.Ok && movePc.Ok
                    && ptAfterMove != null && ptAfterMove.Status == VoucherRepository.DeletedStatus
                    && ptAfterMove.ModifiedById == admin.UserId && ptAfterMove.ModifiedAt.HasValue
                    && pcAfterMove != null && pcAfterMove.Status == VoucherRepository.DeletedStatus
                    && movePtNote != null && movePtNote.StartsWith("Chuyển phiếu thu vào thùng rác:", StringComparison.Ordinal)
                    && movePcNote != null && movePcNote.StartsWith("Chuyển phiếu chi vào thùng rác:", StringComparison.Ordinal)
                    && goneFromActive && presentInTrash && excludedEverywhere,
                    SingleLine("act=" + activeOk + ", excl=" + excludedEverywhere
                        + ", cash=" + (trashSnap.StoreCash - baseCash) + ", kqkd=" + trashSnap.BusinessResultFixed
                        + ", daily=" + trashSnap.DailyCount + ", rev=" + trashSnap.RevenueOtherIn + "/" + trashSnap.RevenueOtherOut
                        + ", b1Fund=" + (trashSnap.B1FundClose - baseSqlFundClose) + "/" + (trashSnap.B1FundNextOpen - baseSqlFundNextOpen)));

                // §2 Bộ cấp số đếm cả -30 & khôi phục trùng số bị chặn.
                string nextPtNum = svc.GenerateNumber(VoucherKind.Income, docDate);
                var dupActivePt = new VoucherRow
                {
                    Name = ptNum, Date = docDate, Kind = VoucherKind.Income,
                    ObjectName = "Khách trùng số " + tag, StoreId = storeId, ReasonId = incReasonId,
                    Amount = 10000m, Description = "Phiếu trùng số " + tag
                };
                VoucherSaveResult rDupSave = svc.Save(dupActivePt);
                if (rDupSave.Ok) voucherIds.Add(rDupSave.SavedId);
                VoucherDeleteResult rRestoreBlocked = svc.Restore(ptRow.Id);
                VoucherRow ptStillTrash = svc.LoadById(ptRow.Id);
                if (rDupSave.Ok) svc.Delete(rDupSave.SavedId);

                Check("Thùng rác phiếu §2 (cấp số đếm -30 & khôi phục trùng số bị chặn): số mới không trùng phiếu -30; khôi phục trùng số đang dùng bị chặn và giữ STATUS=-30",
                    nextPtNum != ptNum && rDupSave.Ok && !rRestoreBlocked.Ok
                    && ptStillTrash != null && ptStillTrash.Status == VoucherRepository.DeletedStatus,
                    SingleLine("next=" + nextPtNum + ", pt=" + ptNum + ", err=" + rRestoreBlocked.ErrorMessage));

                // §5 tiêu chí 2: khôi phục -> STATUS=30, lưu vết, về lưới, toàn bộ số tiền & 4 báo cáo trở lại đúng như cũ.
                VoucherDeleteResult resPt = svc.Restore(ptRow.Id);
                VoucherDeleteResult resPc = svc.Restore(pcRow.Id);
                VoucherRow ptRestored = svc.LoadById(ptRow.Id);
                string restorePtNote = ReadLatestAuditNote(db, ptRow.Id);
                bool backInActive = svc.LoadList(activeIncFilter).Exists(x => x.Id == ptRow.Id)
                    && svc.LoadList(activeExpFilter).Exists(x => x.Id == pcRow.Id);
                bool goneFromTrash = !svc.LoadRecycled(VoucherKind.Income).Exists(x => x.Id == ptRow.Id)
                    && !svc.LoadRecycled(VoucherKind.Expense).Exists(x => x.Id == pcRow.Id);

                VoucherMoneySnapshot restoredSnap = ReadVoucherMoneySnapshot(
                    db, sqlSvc, debtRepo, storeId, expReasonId, custGroupId, custId, "KHVTR_" + tag,
                    supGroupId, supId, "NCCVTR_" + tag, fromDate, toDate, nextFrom, nextTo);

                bool numbersRestored = restoredSnap.StoreCash == activeSnap.StoreCash
                    && restoredSnap.CustDebt == activeSnap.CustDebt
                    && restoredSnap.SupDebt == activeSnap.SupDebt
                    && restoredSnap.BusinessResultFixed == activeSnap.BusinessResultFixed
                    && restoredSnap.DailyCashIn == activeSnap.DailyCashIn
                    && restoredSnap.DailyCashOut == activeSnap.DailyCashOut
                    && restoredSnap.DailyCount == activeSnap.DailyCount
                    && restoredSnap.RevenueOtherIn == activeSnap.RevenueOtherIn
                    && restoredSnap.RevenueOtherOut == activeSnap.RevenueOtherOut
                    && restoredSnap.B1CustPeriodPaid == activeSnap.B1CustPeriodPaid
                    && restoredSnap.B1CustSummary == activeSnap.B1CustSummary
                    && restoredSnap.B1CustReconcileClosing == activeSnap.B1CustReconcileClosing
                    && restoredSnap.B1SupPeriodPaid == activeSnap.B1SupPeriodPaid
                    && restoredSnap.B1SupSummary == activeSnap.B1SupSummary
                    && restoredSnap.B1SupReconcileClosing == activeSnap.B1SupReconcileClosing
                    && restoredSnap.B1FundClose == activeSnap.B1FundClose
                    && restoredSnap.B1FundNextOpen == activeSnap.B1FundNextOpen;

                Check("Thùng rác phiếu §5 #2 (khôi phục): STATUS=30, lưu vết, về lưới, tồn quỹ/công nợ và 4 nhóm báo cáo §3 trở lại đúng như cũ",
                    resPt.Ok && resPc.Ok
                    && ptRestored != null && ptRestored.Status == VoucherRepository.ActiveStatus
                    && restorePtNote != null && restorePtNote.StartsWith("Khôi phục phiếu thu từ thùng rác:", StringComparison.Ordinal)
                    && backInActive && goneFromTrash && numbersRestored,
                    SingleLine("res=" + resPt.Ok + "/" + resPc.Ok + ", back=" + backInActive + ", nums=" + numbersRestored));

                // §5 tiêu chí 3: phiếu liên kết (TDATHANGID) vẫn bị chặn chuyển thùng rác và xóa vĩnh viễn.
                voucherIds.Add(linkedId);
                BookingExec(db,
                    "INSERT INTO TTHUCHI (ID, NAME, NGAY, LOAI, THU, CHI, DCUAHANGID, TDATHANGID, STATUS, USERCREATEDID, TIMECREATED) " +
                    "VALUES (@I, @N, @D, 0, 50000, 0, @S, @B, 30, 'selftest_vtr', @T)",
                    "@I", linkedId, "@N", "PT-LK-VTR-" + tag, "@D", docDate, "@S", storeId, "@B", bookingId, "@T", now);

                VoucherDeleteResult blkMove = svc.MoveToRecycle(linkedId);
                VoucherDeleteResult blkPerm = svc.Delete(linkedId);
                VoucherRow linkedIntact = svc.LoadById(linkedId);
                Check("Thùng rác phiếu §5 #3 (phiếu liên kết): bị chặn ở cả chuyển thùng rác và xóa vĩnh viễn, STATUS giữ 30",
                    !blkMove.Ok && !blkPerm.Ok && linkedIntact != null && linkedIntact.Status == VoucherRepository.ActiveStatus,
                    SingleLine(blkMove.ErrorMessage));

                // §5 tiêu chí 4: không phải quản trị có quyền Xóa -> chuyển thùng rác và khôi phục được, NHƯNG không xóa vĩnh viễn được; quản trị xóa hẳn được.
                var staffPerms = new FunctionPermissions(false);
                staffPerms.Add("fn_vtr", VoucherConstants.FunctionListVoucher, RoleModes.View | RoleModes.Add | RoleModes.Edit | RoleModes.Remove);
                var staffSess = new UserSession
                {
                    UserId = "u_vtr_staff", UserName = "u_vtr_staff", DisplayName = "Staff VTR",
                    IsAdmin = false, DatabasePath = db, Permissions = staffPerms
                };
                var staffSvc = new VoucherService(staffSess);
                VoucherDeleteResult staffMove = staffSvc.MoveToRecycle(pcRow.Id);
                VoucherDeleteResult staffPerm = staffSvc.Delete(pcRow.Id);
                VoucherRow pcAfterStaffPerm = svc.LoadById(pcRow.Id);
                VoucherDeleteResult staffRestore = staffSvc.Restore(pcRow.Id);
                VoucherDeleteResult adminPerm = svc.Delete(pcRow.Id);
                VoucherRow pcAfterAdminPerm = svc.LoadById(pcRow.Id);

                Check("Thùng rác phiếu §5 #4 (quyền xóa vĩnh viễn trong VoucherService): không phải quản trị bị chặn đúng RecycleText.PermanentDeleteAdminOnly, quản trị xóa hẳn thành công",
                    staffMove.Ok && !staffPerm.Ok && staffPerm.ErrorMessage == RecycleText.PermanentDeleteAdminOnly
                    && pcAfterStaffPerm != null && pcAfterStaffPerm.Status == VoucherRepository.DeletedStatus
                    && staffRestore.Ok && adminPerm.Ok && pcAfterAdminPerm == null,
                    SingleLine("staffPerm=" + staffPerm.ErrorMessage + ", adminPerm=" + adminPerm.Ok));
            }
            finally
            {
                cfgRepo.Save(new[] { new ConfigChange { Name = ActivityConstants.ConfigKey, DataType = 3, IntValue = origLogFlag } }, admin.UserId);
                SystemConfig.Reload(db);
                foreach (string vid in voucherIds)
                {
                    BookingExec(db, "DELETE FROM TLUUVET WHERE SODONHANG = @I", "@I", vid);
                    SafeDeleteById(db, "TTHUCHI", vid);
                }
                SafeDeleteById(db, "DKHACHHANG", custId);
                SafeDeleteById(db, "DNHOMKHACHHANG", custGroupId);
                SafeDeleteById(db, "DNHACUNGCAP", supId);
                SafeDeleteById(db, "DNHOMNHACUNGCAP", supGroupId);
                SafeDeleteById(db, "DLYDOTHUCHI", incReasonId);
                SafeDeleteById(db, "DLYDOTHUCHI", expReasonId);
                SafeDeleteById(db, "DCUAHANG", storeId);
            }
        }

        private sealed class VoucherMoneySnapshot
        {
            public decimal StoreCash;
            public decimal CustDebt;
            public decimal SupDebt;
            public decimal BusinessResultFixed;
            public decimal DailyCashIn;
            public decimal DailyCashOut;
            public int DailyCount;
            public decimal RevenueOtherIn;
            public decimal RevenueOtherOut;
            public decimal B1CustPeriodPaid;
            public decimal B1CustSummary;
            public decimal B1CustReconcileClosing;
            public decimal B1SupPeriodPaid;
            public decimal B1SupSummary;
            public decimal B1SupReconcileClosing;
            public decimal B1FundClose;
            public decimal B1FundNextOpen;
        }

        private static VoucherMoneySnapshot ReadVoucherMoneySnapshot(
            string db,
            SqlReportService sqlSvc,
            DebtRepository debtRepo,
            string storeId,
            string expReasonId,
            string custGroupId,
            string custId,
            string custCode,
            string supGroupId,
            string supId,
            string supCode,
            DateTime fromDate,
            DateTime toDate,
            DateTime nextFrom,
            DateTime nextTo)
        {
            var snap = new VoucherMoneySnapshot();
            snap.StoreCash = ReadStoreCashBalance(db, storeId);
            snap.CustDebt = debtRepo.GetCustomerDebt(custId);
            snap.SupDebt = debtRepo.GetSupplierDebt(supId);

            // 1) KQKD (BusinessResultRepository)
            var brRepo = new BusinessResultRepository(db);
            BusinessResultPeriodRange prev = BusinessResultCalculator.CalculatePreviousPeriod(fromDate, toDate);
            BusinessResultRawData brRaw = brRepo.LoadRawData(new BusinessResultFilter
            {
                FromDate = fromDate, ToDate = toDate, StoreId = storeId, UserId = "selftest_vtr", IsAdmin = true
            }, prev);
            BusinessResultNamedAmount fixedItem = brRaw.FixedCostReasons.Find(x => x.Id == expReasonId);
            snap.BusinessResultFixed = fixedItem == null ? 0m : fixedItem.CurrentAmount;

            // 2) Hoạt động trong ngày (DailyActivityRepository)
            DailyActivityReportData daily = new DailyActivityRepository(db).LoadReport(new DailyActivityFilter
            {
                FromDate = fromDate, ToDate = toDate, StoreId = storeId, CashierId = "", UserId = "selftest_vtr", IsAdmin = true
            });
            snap.DailyCount = daily.CashFlows.Count;
            foreach (DailyCashFlowRow r in daily.CashFlows)
            {
                snap.DailyCashIn += r.CashIn + r.TransferIn;
                snap.DailyCashOut += r.CashOut + r.TransferOut;
            }

            // 3) Báo cáo doanh thu (RevenueReportRepository)
            RevenueCashFlowTotals revCf = new RevenueReportRepository(db).LoadOtherCashFlow(new BillReportScope
            {
                FromDate = fromDate, ToDate = toDate, StoreId = storeId, UserId = "selftest_vtr", IsAdmin = true
            });
            snap.RevenueOtherIn = revCf.OtherIncome;
            snap.RevenueOtherOut = revCf.OtherExpense;

            // 4) Báo cáo SQL B1 (Công nợ KH/NCC & Tồn quỹ)
            using (SqlReportResult r1 = ExecB1(sqlSvc, SqlReportCode.CustomerDebtPeriod, fromDate, toDate, "@DNHOMKHACHID", custGroupId))
            {
                DataRow row = FindRowByString(r1.Table, "ID", custId);
                snap.B1CustPeriodPaid = row == null ? 0m : DbHelper.Dec(row["THANHTOAN"]);
            }
            using (SqlReportResult r2 = ExecB1(sqlSvc, SqlReportCode.CustomerDebtSummary, fromDate, toDate, "@DNHOMKHACHID", custGroupId))
            {
                DataRow row = FindRowByString(r2.Table, "MAKHACH", custCode);
                snap.B1CustSummary = row == null ? 0m : DbHelper.Dec(row["TONGNO"]);
            }
            using (SqlReportResult r3 = ExecB1(sqlSvc, SqlReportCode.CustomerDebtReconcile, fromDate, toDate, "@DKHACHHANGID", custId))
            {
                decimal val = ReadSummaryRowVal(r3.Table, SqlReportPostProcessor.RowClosingDebt);
                snap.B1CustReconcileClosing = val == decimal.MinValue ? 0m : val;
            }
            using (SqlReportResult r4 = ExecB1(sqlSvc, SqlReportCode.SupplierDebtPeriod, fromDate, toDate, "@DNHOMKHACHID", supGroupId))
            {
                DataRow row = FindRowByString(r4.Table, "ID", supId);
                snap.B1SupPeriodPaid = row == null ? 0m : DbHelper.Dec(row["THANHTOAN"]);
            }
            using (SqlReportResult r5 = ExecB1(sqlSvc, SqlReportCode.SupplierDebtSummary, fromDate, toDate, "@DNHOMNHACUNGCAPID", supGroupId))
            {
                DataRow row = FindRowByString(r5.Table, "MAKHACH", supCode);
                snap.B1SupSummary = row == null ? 0m : DbHelper.Dec(row["TONGNO"]);
            }
            using (SqlReportResult r6 = ExecB1(sqlSvc, SqlReportCode.SupplierDebtReconcile, fromDate, toDate, "@DNHACUNGCAPID", supId))
            {
                decimal val = ReadSummaryRowVal(r6.Table, SqlReportPostProcessor.RowClosingDebt);
                snap.B1SupReconcileClosing = val == decimal.MinValue ? 0m : val;
            }
            snap.B1FundClose = ReadCashFundClosing(sqlSvc, fromDate, toDate);
            snap.B1FundNextOpen = ReadCashFundOpening(sqlSvc, nextFrom, nextTo);

            return snap;
        }

        private static decimal ReadCashFundClosing(SqlReportService svc, DateTime from, DateTime to)
        {
            using (SqlReportResult r = ExecCashFund(svc, from, to, "", ""))
            {
                return r.Table.Rows.Count > 0 ? DbHelper.Dec(r.Table.Rows[r.Table.Rows.Count - 1]["TON"]) : 0m;
            }
        }
    }
}
