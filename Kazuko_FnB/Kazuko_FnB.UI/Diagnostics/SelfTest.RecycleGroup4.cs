using System;
using System.Collections.Generic;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;

namespace Kazuko_FnB.UI.Diagnostics
{
    public static partial class SelfTest
    {
        private static void RecycleGroup4Tests(string db)
        {
            UserSession saved = AppSession.Current;
            try
            {
                var admin = new UserSession
                {
                    UserId = "selftest_tr4",
                    UserName = "selftest_tr4",
                    DisplayName = "Selftest Trash G4",
                    IsAdmin = true,
                    DatabasePath = db,
                    Permissions = new FunctionPermissions(true)
                };
                AppSession.Current = admin;

                RecyclePromotionTests(db, admin);
                RecycleGiftVoucherTests(db, admin);
                RecyclePrepaidCardTests(db, admin);
                RecycleWifiPasswordTests(db, admin);
                RecycleLineNoteTests(db, admin);
            }
            finally
            {
                AppSession.Current = saved;
            }
        }

        private static void RecyclePromotionTests(string db, UserSession admin)
        {
            var svc = new PromotionService(admin);
            var repo = new PromotionRepository(db);
            string tag = DbHelper.NewId().Substring(0, 8);
            var seededTypes = new List<string>();
            string pAId = null, pDupId = null, pUiId = null;

            try
            {
                Dictionary<PromotionKind, string> types = EnsureAllPromotionTypesForTest(db, seededTypes);
                string orderValTypeId;
                if (!types.TryGetValue(PromotionKind.OrderValuePercent, out orderValTypeId))
                {
                    Check("Thùng rác KM: tìm loại hình khuyến mại mẫu", false, "thiếu OrderValuePercent");
                    return;
                }

                DateTime saleDay = new DateTime(2095, 1, 10);
                var pA = new PromotionRow
                {
                    Name = "KM Thùng Rác A " + tag,
                    TypeId = orderValTypeId,
                    FromDate = new DateTime(2095, 1, 1),
                    ToDate = new DateTime(2095, 1, 20),
                    StoppedFlag = PromotionText.FlagOff
                };
                var detailsA = new List<PromotionDetailRow>
                {
                    new PromotionDetailRow { OrderValue = 100000m, DiscountPercent = 10m, Note = "Chi tiết mẫu G4" }
                };
                PromotionSaveResult sA = svc.Save(pA, detailsA);
                pAId = sA.SavedId;
                if (string.IsNullOrEmpty(pAId))
                {
                    Check("Thùng rác KM: tạo dữ liệu mẫu", false, SingleLine(sA.ErrorMessage));
                    return;
                }

                // (a) MoveToRecycle -> STATUS = -30, ẩn nạp thường & bán hàng, hiện LoadRecycled, giữ nguyên DDOTKHUYENMAICHITIET.
                PromotionDeleteResult moved = svc.MoveToRecycle(pAId);
                PromotionRow afterMove = repo.LoadById(pAId);
                bool inActive = svc.LoadAll().Exists(x => x.Id == pAId);
                bool inTrash = svc.LoadRecycled().Exists(x => x.Id == pAId);
                bool inSales = DbHelper.Read(db, conn =>
                    PromotionRepository.LoadActiveBundlesIn(conn, null, saleDay).Exists(b => b.Header.Id == pAId));
                int detailsAfterMove = repo.LoadDetails(pAId).Count;
                Check("Thùng rác KM §5 (a): MoveToRecycle → STATUS=-30, ẩn nạp thường/bán hàng, hiện LoadRecycled, giữ nguyên DDOTKHUYENMAICHITIET",
                    moved.Ok && afterMove != null && afterMove.Status == RecycleBin.RecycledStatus
                    && afterMove.ModifiedById == "selftest_tr4" && afterMove.ModifiedAt.HasValue
                    && !inActive && !inSales && inTrash && detailsAfterMove == 1,
                    SingleLine(moved.ErrorMessage ?? ("st=" + (afterMove == null ? 0 : afterMove.Status) + ", det=" + detailsAfterMove + ", sales=" + inSales)));

                // (d) Thêm mới trùng tên với bản trong thùng rác KHÔNG bị chặn.
                var pDup = new PromotionRow
                {
                    Name = pA.Name,
                    TypeId = orderValTypeId,
                    FromDate = new DateTime(2095, 2, 1),
                    ToDate = new DateTime(2095, 2, 15),
                    StoppedFlag = PromotionText.FlagOff
                };
                PromotionSaveResult sDup = svc.Save(pDup, detailsA);
                pDupId = sDup.SavedId;
                Check("Thùng rác KM §5 (d): thêm mới trùng tên với bản trong thùng rác KHÔNG bị chặn",
                    sDup.Ok && !string.IsNullOrEmpty(pDupId), SingleLine(sDup.ErrorMessage));

                // (c) Restore bị chặn khi đã có đợt đang dùng trùng tên.
                PromotionDeleteResult resBlk = svc.Restore(pAId);
                PromotionRow stillTrash = repo.LoadById(pAId);
                Check("Thùng rác KM §5 (c): Restore bị chặn khi đã có đợt đang dùng trùng tên",
                    !resBlk.Ok && resBlk.ErrorMessage == RecycleText.RestoreDuplicate("đợt khuyến mại", pA.Name)
                    && stillTrash != null && stillTrash.Status == RecycleBin.RecycledStatus,
                    SingleLine(resBlk.ErrorMessage));

                // (b) Xóa bản trùng rồi Restore -> STATUS = 30, giữ nguyên chi tiết.
                svc.Delete(pDupId);
                pDupId = null;
                PromotionDeleteResult restored = svc.Restore(pAId);
                PromotionRow afterRestore = repo.LoadById(pAId);
                bool backActive = svc.LoadAll().Exists(x => x.Id == pAId);
                bool goneTrash = !svc.LoadRecycled().Exists(x => x.Id == pAId);
                int detailsAfterRestore = repo.LoadDetails(pAId).Count;
                Check("Thùng rác KM §5 (b): Restore → STATUS=30, hiện lại LoadAll, hết trong LoadRecycled, giữ nguyên chi tiết",
                    restored.Ok && afterRestore != null && afterRestore.Status == RecycleBin.ActiveStatus
                    && backActive && goneTrash && detailsAfterRestore == 1,
                    SingleLine(restored.ErrorMessage ?? ("st=" + (afterRestore == null ? 0 : afterRestore.Status) + ", det=" + detailsAfterRestore)));

                // (e) UI CatalogView: Xóa -> -30 & ẩn khỏi lưới thường, chọn TrashTag thấy, quyền nút Admin/Staff, xóa vĩnh viễn.
                var pUi = new PromotionRow
                {
                    Name = "KM UI Thùng Rác " + tag,
                    TypeId = orderValTypeId,
                    FromDate = new DateTime(2095, 3, 1),
                    ToDate = new DateTime(2095, 3, 10),
                    StoppedFlag = PromotionText.FlagOff
                };
                pUiId = svc.Save(pUi, detailsA).SavedId;
                VerifyCatalogTrashUi(db, PromotionText.TableName, PromotionText.FunctionName, PromotionText.FunctionName,
                    pUiId, pAId, pUi.Name,
                    id => { PromotionRow r = repo.LoadById(id); return r == null ? (int?)null : r.Status; },
                    "Thùng rác KM §5 (e)");
            }
            finally
            {
                foreach (string pid in new[] { pDupId, pUiId, pAId })
                {
                    if (string.IsNullOrEmpty(pid)) continue;
                    BookingExec(db, "DELETE FROM DDOTKHUYENMAICHITIET WHERE DDOTKHUYENMAIID = @P", "@P", pid);
                    BookingExec(db, "DELETE FROM TLUUVET WHERE SODONHANG = @I", "@I", pid);
                    SafeDeleteById(db, "DDOTKHUYENMAI", pid);
                }
                foreach (string tid in seededTypes)
                    SafeDeleteById(db, "DLOAIHINHKHUYENMAI", tid);
            }
        }

        private static void RecycleGiftVoucherTests(string db, UserSession admin)
        {
            var svc = new GiftVoucherService(admin);
            var grpSvc = new GiftVoucherGroupService(admin);
            var repo = new GiftVoucherRepository(db);
            var payRepo = new ServicePaymentRepository(db);
            string tag = DbHelper.NewId().Substring(0, 8);
            string grpId = null, orphanGrpId = null, vAId = null, vDupId = null, vUsedId = null, vOrphanId = null, vUiId = null;
            string billId = null;

            try
            {
                DateTime today = svc.GetServerDate();
                grpId = grpSvc.Save(new GiftVoucherGroupRow { Name = "NHÓM VC TR " + tag }).SavedId;
                orphanGrpId = grpSvc.Save(new GiftVoucherGroupRow { Name = "NHÓM VC XÓA " + tag }).SavedId;

                var vA = new GiftVoucherRow
                {
                    Code = "VCTRA-" + tag,
                    Value = 150000m,
                    IssueDate = today,
                    ExpiryDate = today.AddDays(30),
                    GroupId = grpId
                };
                vAId = svc.Save(vA).SavedId;
                if (string.IsNullOrEmpty(vAId))
                {
                    Check("Thùng rác Voucher: tạo dữ liệu mẫu", false, "không lưu được voucher mẫu");
                    return;
                }

                var vUsed = new GiftVoucherRow
                {
                    Code = "VCTRU-" + tag,
                    Value = 200000m,
                    IssueDate = today,
                    ExpiryDate = today.AddDays(30),
                    GroupId = grpId
                };
                vUsedId = svc.Save(vUsed).SavedId;
                billId = DbHelper.NewId();
                BookingExec(db,
                    "INSERT INTO TDONHANG (ID, NAME, LOAI, STATUS, DATHANHTOAN, NGAY, DVOUCHERID, VOUCHER, USERCREATEDID) " +
                    "VALUES (@I, @N, 0, 30, 30, @D, @V, 200000, 'selftest_tr4')",
                    "@I", billId, "@N", "HDVC-" + tag, "@D", today, "@V", vUsedId);

                // (a) MoveToRecycle -> STATUS = -30, ẩn nạp thường & bán hàng, hiện LoadRecycled; voucher đã dùng vẫn đưa vào thùng rác được nhưng chặn xóa vĩnh viễn.
                GiftVoucherDeleteResult moved = svc.MoveToRecycle(vAId);
                GiftVoucherDeleteResult movedUsed = svc.MoveToRecycle(vUsedId);
                GiftVoucherRow afterMove = repo.LoadById(vAId);
                GiftVoucherRow usedAfterMove = repo.LoadById(vUsedId);
                bool inActive = svc.LoadAll().Exists(x => x.Id == vAId);
                bool inTrash = svc.LoadRecycled().Exists(x => x.Id == vAId);
                bool inAvail = payRepo.LoadAvailableVouchers().Exists(x => x.Id == vAId);
                VoucherInfo lookup = DbHelper.Read(db, conn =>
                    ServicePaymentRepository.ValidateVoucherByCodeIn(conn, null, vA.Code, today, null));
                GiftVoucherDeleteResult permBlocked = svc.Delete(vUsedId);
                Check("Thùng rác Voucher §5 (a): MoveToRecycle → STATUS=-30, ẩn nạp thường/bán hàng, hiện LoadRecycled, voucher đã dùng vào thùng rác được và chặn xóa vĩnh viễn",
                    moved.Ok && movedUsed.Ok && afterMove != null && afterMove.Status == RecycleBin.RecycledStatus
                    && afterMove.ModifiedById == "selftest_tr4" && afterMove.ModifiedAt.HasValue
                    && !inActive && !inAvail && lookup != null && !lookup.IsValid && inTrash
                    && usedAfterMove != null && usedAfterMove.Status == RecycleBin.RecycledStatus && !permBlocked.Ok,
                    SingleLine(moved.ErrorMessage ?? ("st=" + (afterMove == null ? 0 : afterMove.Status) + ", avail=" + inAvail + ", permBlk=" + !permBlocked.Ok)));

                // (d) Thêm mới trùng mã với bản trong thùng rác KHÔNG bị chặn.
                var vDup = new GiftVoucherRow
                {
                    Code = vA.Code,
                    Value = 50000m,
                    IssueDate = today,
                    ExpiryDate = today.AddDays(30),
                    GroupId = grpId
                };
                GiftVoucherSaveResult sDup = svc.Save(vDup);
                vDupId = sDup.SavedId;
                Check("Thùng rác Voucher §5 (d): thêm mới trùng mã với bản trong thùng rác KHÔNG bị chặn",
                    sDup.Ok && !string.IsNullOrEmpty(vDupId), SingleLine(sDup.ErrorMessage));

                // (c) Restore bị chặn khi đã có voucher đang dùng trùng mã.
                GiftVoucherDeleteResult resBlk = svc.Restore(vAId);
                GiftVoucherRow stillTrash = repo.LoadById(vAId);
                Check("Thùng rác Voucher §5 (c): Restore bị chặn khi đã có voucher đang dùng trùng mã",
                    !resBlk.Ok && resBlk.ErrorMessage == RecycleText.RestoreDuplicate("voucher", vA.Code)
                    && stillTrash != null && stillTrash.Status == RecycleBin.RecycledStatus,
                    SingleLine(resBlk.ErrorMessage));

                // (b) + (f) Xóa bản trùng rồi Restore -> STATUS = 30, giữ đúng nhóm cũ, mệnh giá GIATRI không đổi; nhóm đã xóa vẫn khôi phục được.
                svc.Delete(vDupId);
                vDupId = null;
                GiftVoucherDeleteResult restored = svc.Restore(vAId);
                GiftVoucherRow afterRestore = repo.LoadById(vAId);
                bool backActive = svc.LoadAll().Exists(x => x.Id == vAId);
                bool goneTrash = !svc.LoadRecycled().Exists(x => x.Id == vAId);

                vOrphanId = svc.Save(new GiftVoucherRow
                {
                    Code = "VCTRO-" + tag, Value = 80000m, IssueDate = today, ExpiryDate = today.AddDays(10), GroupId = orphanGrpId
                }).SavedId;
                svc.MoveToRecycle(vOrphanId);
                SafeDeleteById(db, "DNHOMVOUCHER", orphanGrpId);
                orphanGrpId = null;
                GiftVoucherDeleteResult resOrphan = svc.Restore(vOrphanId);
                bool orphanBack = svc.LoadAll().Exists(x => x.Id == vOrphanId);

                Check("Thùng rác Voucher §5 (b,f): Restore → STATUS=30, đúng nhóm cũ, mệnh giá trước/sau bằng nhau, nhóm đã xóa vẫn khôi phục",
                    restored.Ok && afterRestore != null && afterRestore.Status == RecycleBin.ActiveStatus
                    && afterRestore.GroupId == grpId && afterMove.Value == 150000m && afterRestore.Value == 150000m
                    && usedAfterMove != null && usedAfterMove.Value == 200000m
                    && backActive && goneTrash && resOrphan.Ok && orphanBack,
                    SingleLine(restored.ErrorMessage ?? ("val=" + (afterRestore == null ? 0m : afterRestore.Value) + ", grp=" + (afterRestore == null ? "" : afterRestore.GroupId) + ", orph=" + resOrphan.Ok)));

                // (e) UI CatalogView.
                var vUi = new GiftVoucherRow
                {
                    Code = "VCTRUI-" + tag,
                    Value = 100000m,
                    IssueDate = today,
                    ExpiryDate = today.AddDays(30),
                    GroupId = grpId
                };
                vUiId = svc.Save(vUi).SavedId;
                VerifyCatalogTrashUi(db, GiftVoucherText.TableName, GiftVoucherText.FunctionName, GiftVoucherText.FunctionName,
                    vUiId, vAId, vUi.Code,
                    id => { GiftVoucherRow r = repo.LoadById(id); return r == null ? (int?)null : r.Status; },
                    "Thùng rác Voucher §5 (e)");
            }
            finally
            {
                if (billId != null) SafeDeleteById(db, "TDONHANG", billId);
                CleanupRecycleRows(db, "DVOUCHER", vDupId, vUiId, vUsedId, vOrphanId, vAId);
                CleanupRecycleRows(db, "DNHOMVOUCHER", orphanGrpId, grpId);
            }
        }
    }
}
