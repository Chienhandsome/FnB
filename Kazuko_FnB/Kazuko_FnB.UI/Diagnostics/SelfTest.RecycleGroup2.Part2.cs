using System;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;

namespace Kazuko_FnB.UI.Diagnostics
{
    public static partial class SelfTest
    {
        private static void RecycleStoreTests(string db, UserSession admin)
        {
            var svc = new StoreService(admin);
            var repo = new StoreRepository(db);
            var formRepo = new FormRepository(db);
            string tag = DbHelper.NewId().Substring(0, 8);
            string storeKeepId = null, storeAId = null, storeDupId = null, storeUiId = null;
            string oldDefaultId = ReadTableDefaultId(db, StoreText.TableName);

            try
            {
                storeKeepId = svc.Save(new StoreRow { Code = "CHKP" + tag, Name = "CH Giữ TR " + tag }).SavedId;
                var sA = new StoreRow { Code = "CHTRA" + tag, Name = "CH Thùng Rác A " + tag };
                storeAId = svc.Save(sA).SavedId;
                if (string.IsNullOrEmpty(storeAId))
                {
                    Check("Thùng rác CH: tạo dữ liệu mẫu", false, "không lưu được cửa hàng mẫu");
                    return;
                }

                SetTableDefaultId(db, StoreText.TableName, storeAId);

                // (a) Move -> STATUS = -30, xóa STABLEDESC.DEFAULTID.
                StoreDeleteResult moved = svc.MoveToRecycle(storeAId);
                StoreRow afterMove = repo.LoadById(storeAId);
                string defAfterMove = ReadTableDefaultId(db, StoreText.TableName);
                bool inActive = repo.LoadAll().Exists(x => x.Id == storeAId);
                bool inCombo = formRepo.LoadAll("DCUAHANG").Exists(x => x.Id == storeAId);
                bool inTrash = repo.LoadRecycledStores().Exists(x => x.Id == storeAId);
                Check("Thùng rác CH §5 (a): Move → STATUS=-30, xóa STABLEDESC.DEFAULTID, ẩn nạp thường/combo, hiện LoadRecycledStores",
                    moved.Ok && afterMove != null && afterMove.Status == RecycleBin.RecycledStatus
                    && string.IsNullOrEmpty(defAfterMove)
                    && !inActive && !inCombo && inTrash,
                    SingleLine(moved.ErrorMessage ?? ("st=" + (afterMove == null ? 0 : afterMove.Status) + ", def=" + (defAfterMove ?? "null"))));

                // (d) Thêm mới trùng tên/mã với bản trong thùng rác KHÔNG bị chặn.
                StoreSaveResult saveDup = svc.Save(new StoreRow { Code = sA.Code, Name = sA.Name });
                storeDupId = saveDup.SavedId;
                Check("Thùng rác CH §5 (d): thêm mới trùng tên/mã với bản trong thùng rác KHÔNG bị chặn",
                    saveDup.Ok && !string.IsNullOrEmpty(storeDupId), SingleLine(saveDup.ErrorMessage));

                // (c) Restore bị chặn khi đã có cửa hàng đang dùng trùng tên/mã.
                StoreDeleteResult resBlk = svc.Restore(storeAId);
                StoreRow stillTrash = repo.LoadById(storeAId);
                Check("Thùng rác CH §5 (c): Restore bị chặn khi đã có cửa hàng đang dùng trùng tên/mã",
                    !resBlk.Ok && resBlk.ErrorMessage == RecycleText.RestoreDuplicate("cửa hàng", sA.Name)
                    && stillTrash != null && stillTrash.Status == RecycleBin.RecycledStatus,
                    SingleLine(resBlk.ErrorMessage));

                // (b) Xóa bản trùng rồi Restore -> STATUS = 30.
                svc.Delete(storeDupId);
                storeDupId = null;
                StoreDeleteResult restored = svc.Restore(storeAId);
                StoreRow afterRestore = repo.LoadById(storeAId);
                bool backActive = repo.LoadAll().Exists(x => x.Id == storeAId);
                bool goneTrash = !repo.LoadRecycledStores().Exists(x => x.Id == storeAId);
                Check("Thùng rác CH §5 (b): Restore → STATUS=30, hiện lại LoadAll, hết trong thùng rác",
                    restored.Ok && afterRestore != null && afterRestore.Status == RecycleBin.ActiveStatus && backActive && goneTrash,
                    SingleLine(restored.ErrorMessage ?? ("st=" + (afterRestore == null ? 0 : afterRestore.Status))));

                // (e) UI StoreCatalogView + RecycleBinDialog.
                var sUi = new StoreRow { Code = "CHTRU" + tag, Name = "CH UI Thùng Rác " + tag };
                storeUiId = svc.Save(sUi).SavedId;
                VerifySimpleCatalogTrashUi(db, admin, s => new StoreCatalogView(s),
                    StoreText.FunctionId, StoreText.FunctionName, storeUiId, storeAId,
                    id => { StoreRow r = repo.LoadById(id); return r == null ? (int?)null : r.Status; },
                    "Thùng rác CH §5 (e)");
            }
            finally
            {
                SetTableDefaultId(db, StoreText.TableName, oldDefaultId);
                foreach (string sid in new[] { storeDupId, storeUiId, storeAId, storeKeepId })
                {
                    if (string.IsNullOrEmpty(sid)) continue;
                    BookingExec(db, "DELETE FROM TLUUVET WHERE SODONHANG = @I", "@I", sid);
                    SafeDeleteById(db, "DCUAHANG", sid);
                }
                svc.RefreshSessionStores();
            }
        }

        private static void RecycleShiftTests(string db, UserSession admin)
        {
            var svc = new ShiftService(admin);
            var repo = new ShiftRepository(db);
            var empRepo = new EmployeeRepository(db);
            string tag = DbHelper.NewId().Substring(0, 8);
            string shAId = null, shDupId = null, shUiId = null;

            try
            {
                var shA = new ShiftRow
                {
                    Name = "Ca Thùng Rác A " + tag,
                    FromTime = new DateTime(2000, 1, 1, 7, 0, 0),
                    ToTime = new DateTime(2000, 1, 1, 12, 0, 0),
                    SalaryRate = 100m
                };
                shAId = svc.Save(shA).SavedId;
                if (string.IsNullOrEmpty(shAId))
                {
                    Check("Thùng rác Ca: tạo dữ liệu mẫu", false, "không lưu được ca mẫu");
                    return;
                }

                // (a) Move -> STATUS = -30.
                ShiftDeleteResult moved = svc.MoveToRecycle(shAId);
                ShiftRow afterMove = repo.LoadById(shAId);
                bool inActive = repo.LoadAll().Exists(x => x.Id == shAId);
                bool inCombo = empRepo.LoadActiveShifts().Exists(x => x.Id == shAId);
                bool inTrash = repo.LoadRecycledShifts().Exists(x => x.Id == shAId);
                Check("Thùng rác Ca §5 (a): Move → STATUS=-30, ẩn nạp thường/combo, hiện ở LoadRecycledShifts",
                    moved.Ok && afterMove != null && afterMove.Status == RecycleBin.RecycledStatus
                    && afterMove.ModifiedById == "selftest_tr2" && afterMove.ModifiedAt.HasValue
                    && !inActive && !inCombo && inTrash,
                    SingleLine(moved.ErrorMessage ?? ("st=" + (afterMove == null ? 0 : afterMove.Status))));

                // (d) Thêm mới trùng tên với bản trong thùng rác KHÔNG bị chặn.
                var shDup = new ShiftRow
                {
                    Name = shA.Name,
                    FromTime = new DateTime(2000, 1, 1, 8, 0, 0),
                    ToTime = new DateTime(2000, 1, 1, 13, 0, 0),
                    SalaryRate = 100m
                };
                ShiftSaveResult saveDup = svc.Save(shDup);
                shDupId = saveDup.SavedId;
                Check("Thùng rác Ca §5 (d): thêm mới trùng tên với bản trong thùng rác KHÔNG bị chặn",
                    saveDup.Ok && !string.IsNullOrEmpty(shDupId), SingleLine(saveDup.ErrorMessage));

                // (c) Restore bị chặn khi trùng tên đang dùng.
                ShiftDeleteResult resBlk = svc.Restore(shAId);
                ShiftRow stillTrash = repo.LoadById(shAId);
                Check("Thùng rác Ca §5 (c): Restore bị chặn khi đã có ca đang dùng trùng tên",
                    !resBlk.Ok && resBlk.ErrorMessage == RecycleText.RestoreDuplicate("ca làm việc", shA.Name)
                    && stillTrash != null && stillTrash.Status == RecycleBin.RecycledStatus,
                    SingleLine(resBlk.ErrorMessage));

                // (b) Xóa bản trùng rồi Restore -> STATUS = 30.
                svc.Delete(shDupId);
                shDupId = null;
                ShiftDeleteResult restored = svc.Restore(shAId);
                ShiftRow afterRestore = repo.LoadById(shAId);
                bool backActive = repo.LoadAll().Exists(x => x.Id == shAId);
                bool goneTrash = !repo.LoadRecycledShifts().Exists(x => x.Id == shAId);
                Check("Thùng rác Ca §5 (b): Restore → STATUS=30, hiện lại LoadAll, hết trong thùng rác",
                    restored.Ok && afterRestore != null && afterRestore.Status == RecycleBin.ActiveStatus && backActive && goneTrash,
                    SingleLine(restored.ErrorMessage ?? ("st=" + (afterRestore == null ? 0 : afterRestore.Status))));

                // (e) UI ShiftCatalogView + RecycleBinDialog.
                var shUi = new ShiftRow
                {
                    Name = "Ca UI Thùng Rác " + tag,
                    FromTime = new DateTime(2000, 1, 1, 14, 0, 0),
                    ToTime = new DateTime(2000, 1, 1, 18, 0, 0),
                    SalaryRate = 100m
                };
                shUiId = svc.Save(shUi).SavedId;
                VerifySimpleCatalogTrashUi(db, admin, s => new ShiftCatalogView(s),
                    "", ShiftText.FunctionName, shUiId, shAId,
                    id => { ShiftRow r = repo.LoadById(id); return r == null ? (int?)null : r.Status; },
                    "Thùng rác Ca §5 (e)");
            }
            finally
            {
                foreach (string id in new[] { shDupId, shUiId, shAId })
                {
                    if (string.IsNullOrEmpty(id)) continue;
                    BookingExec(db, "DELETE FROM TLUUVET WHERE SODONHANG = @I", "@I", id);
                    SafeDeleteById(db, "DCALAMVIEC", id);
                }
            }
        }

        private static void RecycleCashReasonTests(string db)
        {
            var repo = new CashReasonRepository(db);
            var formRepo = new FormRepository(db);
            string tag = DbHelper.NewId().Substring(0, 8);
            string rAId = null, rDupId = null, rUiId = null, rSysId = null;

            try
            {
                var rA = new CashReasonRow { Name = "Lý Do TR A " + tag, IsIncome = true };
                rAId = repo.Save(rA, "selftest_tr2").SavedId;
                if (string.IsNullOrEmpty(rAId))
                {
                    Check("Thùng rác Lý do thu chi: tạo dữ liệu mẫu", false, "không lưu được lý do mẫu");
                    return;
                }

                // Lý do hệ thống (LOAILYDO = 0) bị chặn chuyển thùng rác.
                rSysId = DbHelper.NewId();
                BookingExec(db,
                    "INSERT INTO DLYDOTHUCHI (ID, NAME, LALYDOTHU, LOAILYDO, STATUS, USERCREATEDID) VALUES (@I, @N, 0, 0, 30, 'selftest_tr2')",
                    "@I", rSysId, "@N", "Lý Do HT TR " + tag);
                SimpleCatalogDeleteResult sysBlocked = repo.MoveCashReasonToRecycle(rSysId, "selftest_tr2");

                // (a) Move -> STATUS = -30.
                SimpleCatalogDeleteResult moved = repo.MoveCashReasonToRecycle(rAId, "selftest_tr2");
                CashReasonRow afterMove = repo.LoadById(rAId);
                bool inActive = repo.LoadAll().Exists(x => x.Id == rAId);
                bool inCombo = formRepo.LoadIncomeReasons().Exists(x => x.Id == rAId);
                bool inTrash = repo.LoadRecycledCashReasons().Exists(x => x.Id == rAId);
                Check("Thùng rác Lý do §5 (a): Move → STATUS=-30, ẩn nạp thường/combo, hiện LoadRecycledCashReasons, chặn lý do hệ thống",
                    moved.Ok && afterMove != null && afterMove.Status == RecycleBin.RecycledStatus
                    && afterMove.ModifiedById == "selftest_tr2" && afterMove.ModifiedAt.HasValue
                    && !inActive && !inCombo && inTrash && !sysBlocked.Ok,
                    SingleLine(moved.ErrorMessage ?? ("st=" + (afterMove == null ? 0 : afterMove.Status) + ", sysBlk=" + !sysBlocked.Ok)));

                // (d) Thêm mới trùng tên với bản trong thùng rác KHÔNG bị chặn.
                SimpleCatalogSaveResult saveDup = repo.Save(new CashReasonRow { Name = rA.Name, IsIncome = true }, "selftest_tr2");
                rDupId = saveDup.SavedId;
                Check("Thùng rác Lý do §5 (d): thêm mới trùng tên với bản trong thùng rác KHÔNG bị chặn",
                    saveDup.Ok && !string.IsNullOrEmpty(rDupId), SingleLine(saveDup.ErrorMessage));

                // (c) Restore bị chặn khi đã có lý do đang dùng trùng tên.
                SimpleCatalogDeleteResult resBlk = repo.RestoreCashReason(rAId, "selftest_tr2");
                CashReasonRow stillTrash = repo.LoadById(rAId);
                Check("Thùng rác Lý do §5 (c): Restore bị chặn khi đã có lý do đang dùng trùng tên",
                    !resBlk.Ok && resBlk.ErrorMessage == RecycleText.RestoreDuplicate("lý do thu chi", rA.Name)
                    && stillTrash != null && stillTrash.Status == RecycleBin.RecycledStatus,
                    SingleLine(resBlk.ErrorMessage));

                // (b) Xóa bản trùng rồi Restore -> STATUS = 30.
                repo.Delete(rDupId);
                rDupId = null;
                SimpleCatalogDeleteResult restored = repo.RestoreCashReason(rAId, "selftest_tr2");
                CashReasonRow afterRestore = repo.LoadById(rAId);
                bool backActive = repo.LoadAll().Exists(x => x.Id == rAId);
                bool goneTrash = !repo.LoadRecycledCashReasons().Exists(x => x.Id == rAId);
                Check("Thùng rác Lý do §5 (b): Restore → STATUS=30, hiện lại LoadAll, hết trong thùng rác",
                    restored.Ok && afterRestore != null && afterRestore.Status == RecycleBin.ActiveStatus && backActive && goneTrash,
                    SingleLine(restored.ErrorMessage ?? ("st=" + (afterRestore == null ? 0 : afterRestore.Status))));

                // (e) UI CashReasonCatalogView + RecycleBinDialog.
                var rUi = new CashReasonRow { Name = "Lý Do UI TR " + tag, IsIncome = false };
                rUiId = repo.Save(rUi, "selftest_tr2").SavedId;
                VerifySimpleCatalogTrashUi(db, AppSession.Current, s => new CashReasonCatalogView(s),
                    "", VoucherConstants.FunctionReasonCatalog, rUiId, rAId,
                    id => { CashReasonRow r = repo.LoadById(id); return r == null ? (int?)null : r.Status; },
                    "Thùng rác Lý do §5 (e)");
            }
            finally
            {
                foreach (string id in new[] { rDupId, rUiId, rAId, rSysId })
                {
                    if (string.IsNullOrEmpty(id)) continue;
                    BookingExec(db, "DELETE FROM TLUUVET WHERE SODONHANG = @I", "@I", id);
                    SafeDeleteById(db, "DLYDOTHUCHI", id);
                }
            }
        }

        private static void RecycleBankAccountTests(string db)
        {
            var repo = new BankAccountRepository(db);
            var formRepo = new FormRepository(db);
            string tag = DbHelper.NewId().Substring(0, 8);
            string bAId = null, bDupId = null, bUiId = null;

            try
            {
                var bA = new BankAccountRow { Name = "TK NH Thùng Rác A " + tag };
                bAId = repo.Save(bA, "selftest_tr2").SavedId;
                if (string.IsNullOrEmpty(bAId))
                {
                    Check("Thùng rác TKNH: tạo dữ liệu mẫu", false, "không lưu được tài khoản mẫu");
                    return;
                }

                // (a) Move -> STATUS = -30.
                SimpleCatalogDeleteResult moved = repo.MoveBankAccountToRecycle(bAId, "selftest_tr2");
                BankAccountRow afterMove = repo.LoadById(bAId);
                bool inActive = repo.LoadAll().Exists(x => x.Id == bAId);
                bool inCombo = formRepo.LoadAll("DTAIKHOANNGANHANG").Exists(x => x.Id == bAId);
                bool inTrash = repo.LoadRecycledBankAccounts().Exists(x => x.Id == bAId);
                Check("Thùng rác TKNH §5 (a): Move → STATUS=-30, ẩn nạp thường/combo, hiện ở LoadRecycledBankAccounts",
                    moved.Ok && afterMove != null && afterMove.Status == RecycleBin.RecycledStatus
                    && afterMove.ModifiedById == "selftest_tr2" && afterMove.ModifiedAt.HasValue
                    && !inActive && !inCombo && inTrash,
                    SingleLine(moved.ErrorMessage ?? ("st=" + (afterMove == null ? 0 : afterMove.Status))));

                // (d) Thêm mới trùng tên với bản trong thùng rác KHÔNG bị chặn.
                SimpleCatalogSaveResult saveDup = repo.Save(new BankAccountRow { Name = bA.Name }, "selftest_tr2");
                bDupId = saveDup.SavedId;
                Check("Thùng rác TKNH §5 (d): thêm mới trùng tên với bản trong thùng rác KHÔNG bị chặn",
                    saveDup.Ok && !string.IsNullOrEmpty(bDupId), SingleLine(saveDup.ErrorMessage));

                // (c) Restore bị chặn khi đã có TK đang dùng trùng tên.
                SimpleCatalogDeleteResult resBlk = repo.RestoreBankAccount(bAId, "selftest_tr2");
                BankAccountRow stillTrash = repo.LoadById(bAId);
                Check("Thùng rác TKNH §5 (c): Restore bị chặn khi đã có TK đang dùng trùng tên",
                    !resBlk.Ok && resBlk.ErrorMessage == RecycleText.RestoreDuplicate("tài khoản ngân hàng", bA.Name)
                    && stillTrash != null && stillTrash.Status == RecycleBin.RecycledStatus,
                    SingleLine(resBlk.ErrorMessage));

                // (b) Xóa bản trùng rồi Restore -> STATUS = 30.
                repo.Delete(bDupId);
                bDupId = null;
                SimpleCatalogDeleteResult restored = repo.RestoreBankAccount(bAId, "selftest_tr2");
                BankAccountRow afterRestore = repo.LoadById(bAId);
                bool backActive = repo.LoadAll().Exists(x => x.Id == bAId);
                bool goneTrash = !repo.LoadRecycledBankAccounts().Exists(x => x.Id == bAId);
                Check("Thùng rác TKNH §5 (b): Restore → STATUS=30, hiện lại LoadAll, hết trong thùng rác",
                    restored.Ok && afterRestore != null && afterRestore.Status == RecycleBin.ActiveStatus && backActive && goneTrash,
                    SingleLine(restored.ErrorMessage ?? ("st=" + (afterRestore == null ? 0 : afterRestore.Status))));

                // (e) UI BankAccountCatalogView + RecycleBinDialog.
                var bUi = new BankAccountRow { Name = "TK NH UI TR " + tag };
                bUiId = repo.Save(bUi, "selftest_tr2").SavedId;
                VerifySimpleCatalogTrashUi(db, AppSession.Current, s => new BankAccountCatalogView(s),
                    "", VoucherConstants.FunctionBankAccountCatalog, bUiId, bAId,
                    id => { BankAccountRow r = repo.LoadById(id); return r == null ? (int?)null : r.Status; },
                    "Thùng rác TKNH §5 (e)");
            }
            finally
            {
                foreach (string id in new[] { bDupId, bUiId, bAId })
                {
                    if (string.IsNullOrEmpty(id)) continue;
                    BookingExec(db, "DELETE FROM TLUUVET WHERE SODONHANG = @I", "@I", id);
                    SafeDeleteById(db, "DTAIKHOANNGANHANG", id);
                }
            }
        }
    }
}
