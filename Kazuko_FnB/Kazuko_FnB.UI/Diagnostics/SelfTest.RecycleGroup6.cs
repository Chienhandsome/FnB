using System;
using System.Collections.Generic;
using System.Windows.Forms;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.UI.Dialogs;

namespace Kazuko_FnB.UI.Diagnostics
{
    public static partial class SelfTest
    {
        private static void RecycleGroup6Tests(string db)
        {
            UserSession saved = AppSession.Current;
            var cfgRepo = new ConfigRepository(db);
            bool oldAudit = SystemConfig.KichHoatLuuVetHoatDong;
            try
            {
                cfgRepo.Save(new[]
                {
                    new ConfigChange { Name = "KichHoatLuuVetHoatDong", DataType = 3, IntValue = 30 }
                }, "selftest_tr6");
                SystemConfig.Reload(db);

                var admin = new UserSession
                {
                    UserId = "selftest_tr6",
                    UserName = "selftest_tr6",
                    DisplayName = "Selftest Trash G6",
                    IsAdmin = true,
                    DatabasePath = db,
                    Permissions = new FunctionPermissions(true)
                };
                AppSession.Current = admin;

                RecycleGroup6ProductGroupRepoTests(db, admin);
                RecycleGroup6AreaRepoAndVisibilityTests(db, admin);
                RecycleGroup6CustomerGroupRepoTests(db, admin);
                RecycleGroup6ServiceGroupReposTests(db, admin);
                RecycleGroup6AllCatalogUiTests(db, admin);
                RecycleGroup6PickerMenuAndAreaDialogTests(db, admin);
            }
            finally
            {
                AppSession.Current = saved;
                cfgRepo.Save(new[]
                {
                    new ConfigChange { Name = "KichHoatLuuVetHoatDong", DataType = 3, IntValue = oldAudit ? 30 : 0 }
                }, "selftest_tr6");
                SystemConfig.Reload(db);
            }
        }

        // ------------------------------------------------------------------ DNHOMMATHANG (ProductGroupRepository)

        private static void RecycleGroup6ProductGroupRepoTests(string db, UserSession admin)
        {
            var groupRepo = new ProductGroupRepository(db);
            var prodRepo = new ProductRepository(db);
            List<LookupItem> units = new FormRepository(db).LoadAll("DDONVITINH");
            if (units.Count == 0)
            {
                Check("Thùng rác Nhóm 6 (Nhóm mặt hàng): có đơn vị tính để chạy test", false, "DDONVITINH rỗng");
                return;
            }
            string unitId = units[0].Id;
            string tag = DbHelper.NewId().Substring(0, 8);
            string parentId = null, childId = null, dupId = null, prodId = null;

            try
            {
                string err;
                parentId = groupRepo.Save(new ProductGroupRow { Name = "NMH Cha G6 " + tag }, "selftest_tr6", out err);
                childId = groupRepo.Save(new ProductGroupRow { Name = "NMH Con G6 " + tag, ParentId = parentId }, "selftest_tr6", out err);
                var opts = new ProductSaveOptions { CodeRequired = false, AllowDuplicateName = false };
                prodId = SaveSampleSaleProduct(prodRepo, "Món G6 " + tag, "MHG6" + tag, childId, unitId, opts);
                if (string.IsNullOrEmpty(parentId) || string.IsNullOrEmpty(childId) || string.IsNullOrEmpty(prodId))
                {
                    Check("Thùng rác Nhóm 6 (Nhóm mặt hàng): tạo dữ liệu mẫu", false, SingleLine(err));
                    return;
                }

                // AC2: chặn khi còn nhóm con hoặc còn mặt hàng đang dùng (STATUS = 30).
                string blkParent = groupRepo.MoveToRecycle(parentId, "selftest_tr6");
                string blkChild = groupRepo.MoveToRecycle(childId, "selftest_tr6");
                int? stParentBlk = ReadRowStatus(db, "DNHOMMATHANG", parentId);
                int? stChildBlk = ReadRowStatus(db, "DNHOMMATHANG", childId);
                Check("Thùng rác Nhóm 6 AC2 (Nhóm mặt hàng): chặn chuyển thùng rác khi còn nhóm con hoặc mặt hàng STATUS=30, giữ STATUS=30",
                    blkParent != null && blkChild != null
                    && stParentBlk == RecycleBin.ActiveStatus && stChildBlk == RecycleBin.ActiveStatus,
                    SingleLine((blkParent ?? "ok") + " | " + (blkChild ?? "ok")));

                // Đưa mặt hàng vào thùng rác (-30) -> nhóm con không còn mặt hàng đang dùng nên chuyển thùng rác được.
                prodRepo.MoveProductToRecycle(prodId, "selftest_tr6");
                string moveChild = groupRepo.MoveToRecycle(
                    childId,
                    "selftest_tr6",
                    n => AuditText.ProductGroupRecycledEntries(db, admin, childId, n));
                string moveParent = groupRepo.MoveToRecycle(
                    parentId,
                    "selftest_tr6",
                    n => AuditText.ProductGroupRecycledEntries(db, admin, parentId, n));
                string childAudit = ReadLatestAuditNote(db, childId);

                // AC4: thêm mới trùng tên với nhóm -30 được phép; Restore bị chặn trùng tên; xóa trùng -> Restore con khi cha đang ở thùng rác -> con về gốc.
                dupId = groupRepo.Save(new ProductGroupRow { Name = "NMH Con G6 " + tag }, "selftest_tr6", out err);
                bool dupCreated = !string.IsNullOrEmpty(dupId) && err == null;
                string resDup = groupRepo.Restore(childId, "selftest_tr6");
                int? stStillTrash = ReadRowStatus(db, "DNHOMMATHANG", childId);
                groupRepo.Delete(dupId);
                dupId = null;

                string resChild = groupRepo.Restore(childId, "selftest_tr6");
                ProductGroupRow childBack = groupRepo.Load(childId);
                Check("Thùng rác Nhóm 6 AC4 (Nhóm mặt hàng): lưu vết thùng rác, chặn khôi phục trùng tên, cha trong thùng rác → con về gốc",
                    moveChild == null && moveParent == null
                    && childAudit == "Chuyển nhóm mặt hàng vào thùng rác: NMH Con G6 " + tag
                    && dupCreated
                    && resDup == RecycleText.RestoreDuplicate("nhóm mặt hàng", "NMH Con G6 " + tag)
                    && stStillTrash == RecycleBin.RecycledStatus
                    && resChild == null && childBack != null && childBack.Status == RecycleBin.ActiveStatus
                    && string.IsNullOrEmpty(childBack.ParentId) && string.IsNullOrEmpty(childBack.ParentDir),
                    SingleLine(moveChild ?? moveParent ?? resDup ?? resChild ?? ("pid=" + (childBack == null ? "null" : childBack.ParentId))));
            }
            finally
            {
                CleanupRecycleRows(db, "DMATHANG", prodId);
                CleanupRecycleRows(db, "DNHOMMATHANG", dupId, childId, parentId);
            }
        }

        // ------------------------------------------------------------------ DKHUVUC (AreaRepository + AC5)

        private static void RecycleGroup6AreaRepoAndVisibilityTests(string db, UserSession admin)
        {
            var areaRepo = new AreaRepository(db);
            var roomRepo = new RoomRepository(db);
            var formRepo = new FormRepository(db);
            var soRepo = new ServiceOrderRepository(db);
            string tag = DbHelper.NewId().Substring(0, 8);
            string areaId = null, dupId = null, roomId = null;

            try
            {
                string areaName = "KV G6 " + tag;
                AreaSaveResult aSave = areaRepo.Save(
                    new AreaRow { Name = areaName }, null, null, null, "selftest_tr6");
                areaId = aSave.SavedId;
                RoomSaveResult rSave = roomRepo.SaveRoom(
                    new RoomRow { Name = "Bàn G6 " + tag, AreaId = areaId }, null, "selftest_tr6");
                roomId = rSave.SavedId;
                if (!aSave.Ok || !rSave.Ok)
                {
                    Check("Thùng rác Nhóm 6 (Khu vực): tạo dữ liệu mẫu", false, SingleLine(aSave.ErrorMessage ?? rSave.ErrorMessage));
                    return;
                }

                // AC2: chặn chuyển thùng rác khi còn bàn STATUS=30.
                string blkArea = areaRepo.MoveToRecycle(areaId, "selftest_tr6");
                int? stBlk = ReadRowStatus(db, "DKHUVUC", areaId);
                Check("Thùng rác Nhóm 6 AC2 (Khu vực): còn bàn STATUS=30 bị chặn chuyển thùng rác, STATUS giữ 30",
                    blkArea != null && stBlk == RecycleBin.ActiveStatus, SingleLine(blkArea ?? ("st=" + stBlk)));

                // Đưa bàn vào thùng rác (-30) -> chuyển khu vực vào thùng rác (-30).
                roomRepo.MoveRoomToRecycle(roomId, "selftest_tr6");
                string moveErr = areaRepo.MoveToRecycle(
                    areaId,
                    "selftest_tr6",
                    n => AuditText.AreaRecycledEntries(db, admin, areaId, n));
                string audit = ReadLatestAuditNote(db, areaId);

                // AC5: khu vực -30 không còn ở combo khu vực hộp bàn, sơ đồ bàn SDDV, Thêm nhanh bàn, AreaPicker, FormRepository.
                bool inRoomEditCombo = false;
                using (var dlg = new RoomEditDialog(admin, null, null, null) { SuppressPopup = true })
                {
                    ShowDialogOffscreen(dlg);
                    try
                    {
                        foreach (LookupItem it in dlg.AreaComboForTest.Items)
                            if (it.Id == areaId) { inRoomEditCombo = true; break; }
                    }
                    finally { if (!dlg.IsDisposed) dlg.Close(); }
                }
                bool inQuickAdd = false;
                using (var qdlg = new QuickAddRoomDialog(admin))
                {
                    ShowDialogOffscreen(qdlg);
                    try
                    {
                        foreach (QuickAddRoomDialog.AreaInputRow row in qdlg.RowsForTest)
                            if (string.Equals(row.AreaId, areaId, StringComparison.Ordinal)) { inQuickAdd = true; break; }
                    }
                    finally { if (!qdlg.IsDisposed) qdlg.Close(); }
                }
                bool inSddv = soRepo.LoadAreas(admin.UserId, true, false).Exists(x => x.Id == areaId);
                bool inForm = formRepo.LoadAll(CatalogKeys.Area).Exists(x => x.Id == areaId);
                bool inActive = areaRepo.LoadAll().Exists(x => x.Id == areaId);
                bool inTrash = areaRepo.LoadRecycled().Exists(x => x.Id == areaId);

                Check("Thùng rác Nhóm 6 AC5 (Khu vực -30): ẩn khỏi combo hộp bàn, sơ đồ bàn SDDV, Thêm nhanh bàn, LoadAll; có trong thùng rác & lưu vết",
                    moveErr == null && !inRoomEditCombo && !inQuickAdd && !inSddv && !inForm && !inActive && inTrash
                    && audit == "Chuyển khu vực vào thùng rác: " + areaName,
                    SingleLine("cmb=" + inRoomEditCombo + ", qa=" + inQuickAdd + ", sddv=" + inSddv + ", form=" + inForm + ", tr=" + inTrash + ", note=" + (audit ?? "null")));

                // AC4: thêm mới trùng tên được phép; Restore trùng tên bị chặn; xóa trùng -> Restore về 30 và hiện lại ở SDDV.
                AreaSaveResult dSave = areaRepo.Save(new AreaRow { Name = areaName }, null, null, null, "selftest_tr6");
                dupId = dSave.SavedId;
                string resDup = areaRepo.Restore(areaId, "selftest_tr6");
                areaRepo.Delete(dupId);
                dupId = null;
                string resOk = areaRepo.Restore(areaId, "selftest_tr6");
                bool backSddv = soRepo.LoadAreas(admin.UserId, true, false).Exists(x => x.Id == areaId);
                Check("Thùng rác Nhóm 6 AC4 (Khu vực): chặn khôi phục trùng tên, xóa trùng thì khôi phục về 30 và hiện lại SDDV",
                    dSave.Ok && resDup == RecycleText.RestoreDuplicate("khu vực", areaName)
                    && resOk == null && ReadRowStatus(db, "DKHUVUC", areaId) == RecycleBin.ActiveStatus && backSddv,
                    SingleLine(resDup ?? resOk ?? ("back=" + backSddv)));
            }
            finally
            {
                CleanupRecycleRows(db, "DBAN", roomId);
                CleanupRecycleRows(db, "DKHUVUC", dupId, areaId);
            }
        }

        // ------------------------------------------------------------------ DNHOMKHACHHANG (CustomerGroupRepository)

        private static void RecycleGroup6CustomerGroupRepoTests(string db, UserSession admin)
        {
            var grpRepo = new CustomerGroupRepository(db);
            var custRepo = new CustomerRepository(db);
            string tag = DbHelper.NewId().Substring(0, 8);
            string parentId = null, childId = null, dupId = null, custId = null;

            try
            {
                CustomerGroupSaveResult pRes = grpRepo.Save(new CustomerGroupRow { Name = "NKH Cha G6 " + tag }, "selftest_tr6");
                parentId = pRes.SavedId;
                CustomerGroupSaveResult cRes = grpRepo.Save(new CustomerGroupRow { Name = "NKH Con G6 " + tag, ParentId = parentId }, "selftest_tr6");
                childId = cRes.SavedId;
                CustomerSaveResult mRes = custRepo.SaveCustomer(
                    new CustomerRow { Code = "KHG6" + tag, Name = "Khách G6 " + tag, GroupId = childId },
                    "selftest_tr6",
                    new CustomerSaveOptions());
                custId = mRes.SavedId;
                if (!pRes.Ok || !cRes.Ok || !mRes.Ok)
                {
                    Check("Thùng rác Nhóm 6 (Nhóm khách hàng): tạo dữ liệu mẫu", false, SingleLine(pRes.ErrorMessage ?? cRes.ErrorMessage ?? mRes.ErrorMessage));
                    return;
                }

                string blkParent = grpRepo.MoveToRecycle(parentId, "selftest_tr6");
                string blkChild = grpRepo.MoveToRecycle(childId, "selftest_tr6");
                custRepo.MoveCustomerToRecycle(custId, "selftest_tr6", null);
                string moveChild = grpRepo.MoveToRecycle(childId, "selftest_tr6",
                    n => AuditText.CustomerGroupRecycledEntries(db, admin, childId, n));
                string moveParent = grpRepo.MoveToRecycle(parentId, "selftest_tr6",
                    n => AuditText.CustomerGroupRecycledEntries(db, admin, parentId, n));
                string audit = ReadLatestAuditNote(db, childId);

                CustomerGroupSaveResult dRes = grpRepo.Save(new CustomerGroupRow { Name = "NKH Con G6 " + tag }, "selftest_tr6");
                dupId = dRes.SavedId;
                string resDup = grpRepo.Restore(childId, "selftest_tr6");
                grpRepo.Delete(dupId);
                dupId = null;
                string resChild = grpRepo.Restore(childId, "selftest_tr6");
                CustomerGroupRow back = grpRepo.Load(childId);

                Check("Thùng rác Nhóm 6 AC2+AC4 (Nhóm khách hàng): chặn còn con/khách, lưu vết, chặn khôi phục trùng tên, cha trong thùng rác → con về gốc",
                    blkParent != null && blkChild != null && moveChild == null && moveParent == null
                    && audit == "Chuyển nhóm khách hàng vào thùng rác: NKH Con G6 " + tag
                    && dRes.Ok && resDup == RecycleText.RestoreDuplicate("nhóm khách hàng", "NKH Con G6 " + tag)
                    && resChild == null && back != null && back.Status == RecycleBin.ActiveStatus
                    && string.IsNullOrEmpty(back.ParentId) && string.IsNullOrEmpty(back.ParentDir),
                    SingleLine(moveChild ?? moveParent ?? resDup ?? resChild ?? ("pid=" + (back == null ? "null" : back.ParentId))));
            }
            finally
            {
                CleanupRecycleRows(db, "DKHACHHANG", custId);
                CleanupRecycleRows(db, "DNHOMKHACHHANG", dupId, childId, parentId);
            }
        }

        // ------------------------------------------------------------------ NCC, Voucher, Thẻ trả trước, Wifi (4 Service+Repo)

        private static void RecycleGroup6ServiceGroupReposTests(string db, UserSession admin)
        {
            VerifySupplierGroupRecycleRepo(db, admin);
            VerifyGiftVoucherGroupRecycleRepo(db, admin);
            VerifyPrepaidCardGroupRecycleRepo(db, admin);
            VerifyWifiGroupRecycleRepo(db, admin);
        }

        private static void VerifySupplierGroupRecycleRepo(string db, UserSession admin)
        {
            var grpSvc = new SupplierGroupService(admin);
            var supSvc = new SupplierService(admin);
            var grpRepo = new SupplierGroupRepository(db);
            string tag = DbHelper.NewId().Substring(0, 8);
            string pId = null, cId = null, dId = null, sId = null;
            try
            {
                pId = grpSvc.Save(new SupplierGroupRow { Name = "NNCC Cha G6 " + tag }).SavedId;
                cId = grpSvc.Save(new SupplierGroupRow { Name = "NNCC Con G6 " + tag, ParentId = pId }).SavedId;
                sId = supSvc.Save(new SupplierRow { Code = "NCCG6" + tag, Name = "NCC G6 " + tag, GroupId = cId }).SavedId;

                string blkP = grpSvc.MoveToRecycle(pId);
                string blkC = grpSvc.MoveToRecycle(cId);
                supSvc.MoveToRecycle(sId);
                string mvC = grpSvc.MoveToRecycle(cId);
                string mvP = grpSvc.MoveToRecycle(pId);
                string audit = ReadLatestAuditNote(db, cId);

                dId = grpSvc.Save(new SupplierGroupRow { Name = "NNCC Con G6 " + tag }).SavedId;
                string resDup = grpSvc.Restore(cId);
                grpSvc.Delete(dId);
                dId = null;
                string resC = grpSvc.Restore(cId);
                SupplierGroupRow back = grpRepo.LoadById(cId);

                Check("Thùng rác Nhóm 6 AC2+AC4 (Nhóm nhà cung cấp): chặn còn con/NCC, lưu vết, chặn khôi phục trùng tên, cha trong thùng rác → con về gốc",
                    blkP != null && blkC != null && mvC == null && mvP == null
                    && audit == "Chuyển nhóm nhà cung cấp vào thùng rác: NNCC Con G6 " + tag
                    && resDup == RecycleText.RestoreDuplicate("nhóm nhà cung cấp", "NNCC Con G6 " + tag)
                    && resC == null && back != null && back.Status == RecycleBin.ActiveStatus
                    && string.IsNullOrEmpty(back.ParentId) && string.IsNullOrEmpty(back.ParentDir),
                    SingleLine(mvC ?? mvP ?? resDup ?? resC ?? ("pid=" + (back == null ? "null" : back.ParentId))));
            }
            finally
            {
                CleanupRecycleRows(db, "DNHACUNGCAP", sId);
                CleanupRecycleRows(db, "DNHOMNHACUNGCAP", dId, cId, pId);
            }
        }

        private static void VerifyGiftVoucherGroupRecycleRepo(string db, UserSession admin)
        {
            var grpSvc = new GiftVoucherGroupService(admin);
            var itemSvc = new GiftVoucherService(admin);
            var grpRepo = new GiftVoucherGroupRepository(db);
            string tag = DbHelper.NewId().Substring(0, 8);
            string pId = null, cId = null, dId = null, vId = null;
            try
            {
                pId = grpSvc.Save(new GiftVoucherGroupRow { Name = "NVC Cha G6 " + tag }).SavedId;
                cId = grpSvc.Save(new GiftVoucherGroupRow { Name = "NVC Con G6 " + tag, ParentId = pId }).SavedId;
                vId = itemSvc.Save(new GiftVoucherRow { Code = "VCG6" + tag, GroupId = cId, Value = 50000m }).SavedId;

                string blkP = grpSvc.MoveToRecycle(pId);
                string blkC = grpSvc.MoveToRecycle(cId);
                itemSvc.MoveToRecycle(vId);
                string mvC = grpSvc.MoveToRecycle(cId);
                string mvP = grpSvc.MoveToRecycle(pId);
                string audit = ReadLatestAuditNote(db, cId);

                // Tạo nhóm trùng tên ở GỐC: con về gốc sẽ đụng trùng tên ở gốc và bị chặn!
                dId = grpSvc.Save(new GiftVoucherGroupRow { Name = "NVC Con G6 " + tag }).SavedId;
                string resDup = grpSvc.Restore(cId);
                grpSvc.Delete(dId);
                dId = null;
                string resC = grpSvc.Restore(cId);
                GiftVoucherGroupRow back = grpRepo.LoadById(cId);

                Check("Thùng rác Nhóm 6 AC2+AC4 (Nhóm voucher): chặn còn con/voucher, lưu vết, chặn khôi phục trùng tên tại cha đích (gốc), cha trong thùng rác → con về gốc",
                    blkP != null && blkC != null && mvC == null && mvP == null
                    && audit == "Chuyển nhóm voucher vào thùng rác: NVC Con G6 " + tag
                    && resDup == RecycleText.RestoreDuplicate("nhóm voucher", "NVC Con G6 " + tag)
                    && resC == null && back != null && back.Status == RecycleBin.ActiveStatus
                    && string.IsNullOrEmpty(back.ParentId) && string.IsNullOrEmpty(back.ParentDir),
                    SingleLine(mvC ?? mvP ?? resDup ?? resC ?? ("pid=" + (back == null ? "null" : back.ParentId))));
            }
            finally
            {
                CleanupRecycleRows(db, "DVOUCHER", vId);
                CleanupRecycleRows(db, "DNHOMVOUCHER", dId, cId, pId);
            }
        }

        private static void VerifyPrepaidCardGroupRecycleRepo(string db, UserSession admin)
        {
            var grpSvc = new PrepaidCardGroupService(admin);
            var itemSvc = new PrepaidCardService(admin);
            var grpRepo = new PrepaidCardGroupRepository(db);
            string tag = DbHelper.NewId().Substring(0, 8);
            string pId = null, cId = null, dId = null, cardId = null;
            try
            {
                pId = grpSvc.Save(new PrepaidCardGroupRow { Name = "NTTT Cha G6 " + tag }).SavedId;
                cId = grpSvc.Save(new PrepaidCardGroupRow { Name = "NTTT Con G6 " + tag, ParentId = pId }).SavedId;
                cardId = itemSvc.Save(new PrepaidCardRow { Code = "TTTG6" + tag, GroupId = cId }).SavedId;

                string blkP = grpSvc.MoveToRecycle(pId);
                string blkC = grpSvc.MoveToRecycle(cId);
                itemSvc.MoveToRecycle(cardId);
                string mvC = grpSvc.MoveToRecycle(cId);
                string mvP = grpSvc.MoveToRecycle(pId);
                string audit = ReadLatestAuditNote(db, cId);

                dId = grpSvc.Save(new PrepaidCardGroupRow { Name = "NTTT Con G6 " + tag }).SavedId;
                string resDup = grpSvc.Restore(cId);
                grpSvc.Delete(dId);
                dId = null;
                string resC = grpSvc.Restore(cId);
                PrepaidCardGroupRow back = grpRepo.LoadById(cId);

                Check("Thùng rác Nhóm 6 AC2+AC4 (Nhóm thẻ trả trước): chặn còn con/thẻ, lưu vết, chặn khôi phục trùng tên tại gốc, cha trong thùng rác → con về gốc",
                    blkP != null && blkC != null && mvC == null && mvP == null
                    && audit == "Chuyển nhóm thẻ trả trước vào thùng rác: NTTT Con G6 " + tag
                    && resDup == RecycleText.RestoreDuplicate("nhóm thẻ trả trước", "NTTT Con G6 " + tag)
                    && resC == null && back != null && back.Status == RecycleBin.ActiveStatus
                    && string.IsNullOrEmpty(back.ParentId) && string.IsNullOrEmpty(back.ParentDir),
                    SingleLine(mvC ?? mvP ?? resDup ?? resC ?? ("pid=" + (back == null ? "null" : back.ParentId))));
            }
            finally
            {
                CleanupRecycleRows(db, "DTHETRATRUOC", cardId);
                CleanupRecycleRows(db, "DNHOMTHETRATRUOC", dId, cId, pId);
            }
        }

        private static void VerifyWifiGroupRecycleRepo(string db, UserSession admin)
        {
            var grpSvc = new WifiGroupService(admin);
            var itemSvc = new WifiPasswordService(admin);
            var grpRepo = new WifiGroupRepository(db);
            string tag = DbHelper.NewId().Substring(0, 8);
            string pId = null, cId = null, dId = null, wId = null;
            try
            {
                pId = grpSvc.Save(new WifiGroupRow { Name = "NWF Cha G6 " + tag }).SavedId;
                cId = grpSvc.Save(new WifiGroupRow { Name = "NWF Con G6 " + tag, ParentId = pId }).SavedId;
                wId = itemSvc.Save(new WifiPasswordRow { Name = "WFG6" + tag, GroupId = cId }).SavedId;

                string blkP = grpSvc.MoveToRecycle(pId);
                string blkC = grpSvc.MoveToRecycle(cId);
                itemSvc.MoveToRecycle(wId);
                string mvC = grpSvc.MoveToRecycle(cId);
                string mvP = grpSvc.MoveToRecycle(pId);
                string audit = ReadLatestAuditNote(db, cId);

                dId = grpSvc.Save(new WifiGroupRow { Name = "NWF Con G6 " + tag }).SavedId;
                string resDup = grpSvc.Restore(cId);
                grpSvc.Delete(dId);
                dId = null;
                string resC = grpSvc.Restore(cId);
                WifiGroupRow back = grpRepo.LoadById(cId);

                Check("Thùng rác Nhóm 6 AC2+AC4 (Nhóm wifi): chặn còn con/mật khẩu, lưu vết, chặn khôi phục trùng tên tại gốc, cha trong thùng rác → con về gốc",
                    blkP != null && blkC != null && mvC == null && mvP == null
                    && audit == "Chuyển nhóm wifi vào thùng rác: NWF Con G6 " + tag
                    && resDup == RecycleText.RestoreDuplicate("nhóm wifi", "NWF Con G6 " + tag)
                    && resC == null && back != null && back.Status == RecycleBin.ActiveStatus
                    && string.IsNullOrEmpty(back.ParentId) && string.IsNullOrEmpty(back.ParentDir),
                    SingleLine(mvC ?? mvP ?? resDup ?? resC ?? ("pid=" + (back == null ? "null" : back.ParentId))));
            }
            finally
            {
                CleanupRecycleRows(db, "DMATKHAUWIFI", wId);
                CleanupRecycleRows(db, "DNHOMWIFI", dId, cId, pId);
            }
        }
    }
}
