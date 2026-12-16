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
        private static void RecycleGroup2Tests(string db)
        {
            UserSession saved = AppSession.Current;
            try
            {
                var admin = new UserSession
                {
                    UserId = "selftest_tr2",
                    UserName = "selftest_tr2",
                    DisplayName = "Selftest Trash G2",
                    IsAdmin = true,
                    DatabasePath = db,
                    Permissions = new FunctionPermissions(true)
                };
                AppSession.Current = admin;

                RecycleEmployeeTests(db, admin);
                RecycleSupplierTests(db, admin);
                RecycleWarehouseTests(db, admin);
                RecycleStoreTests(db, admin);
                RecycleShiftTests(db, admin);
                RecycleCashReasonTests(db);
                RecycleBankAccountTests(db);
                RecycleEditDialogDeleteTests(db, admin);
            }
            finally
            {
                AppSession.Current = saved;
            }
        }

        private static void RecycleEmployeeTests(string db, UserSession admin)
        {
            var cfgRepo = new ConfigRepository(db);
            var cfgBackups = BackupOpeningConfigs(db, new[] { EmployeeText.ConfigUseTimekeeperKey });
            var svc = new EmployeeService(admin);
            var repo = new EmployeeRepository(db);
            var formRepo = new FormRepository(db);
            string tag = DbHelper.NewId().Substring(0, 8);
            string folderId = null, empAId = null, empDupId = null, empUiId = null, empLegacy0Id = null;
            string refVoucherId = DbHelper.NewId();
            bool createdRef = false;

            try
            {
                SetOpeningConfigInt(db, cfgRepo, cfgBackups, EmployeeText.ConfigUseTimekeeperKey, 0);
                EmployeeRow folder = EmployeeRow.NewFolder(null);
                folder.Name = "TM TR NV " + tag;
                folderId = svc.SaveFolder(folder).SavedId;

                EmployeeRow eA = EmployeeRow.NewDefault();
                eA.Name = "NV Thùng Rác A " + tag;
                eA.Code = "NVTRA" + tag;
                eA.ParentId = folderId;
                empAId = svc.Save(eA).SavedId;
                if (string.IsNullOrEmpty(empAId))
                {
                    Check("Thùng rác NV: tạo dữ liệu mẫu", false, "không lưu được NV mẫu");
                    return;
                }

                // Gắn phiếu thu chi để kiểm: NV đang dùng vẫn đưa vào thùng rác được, xóa vĩnh viễn bị chặn.
                InsertWarehouseRefRow(db, "TTHUCHI", "DNHANVIENID", refVoucherId, empAId, "TC-TRNV-" + tag);
                createdRef = true;

                // Dòng STATUS = 0 cũ không được hiện trong thùng rác.
                EmployeeRow eLeg = EmployeeRow.NewDefault();
                eLeg.Name = "NV Cũ Status 0 " + tag;
                empLegacy0Id = svc.Save(eLeg).SavedId;
                BookingExec(db, "UPDATE DNHANVIEN SET STATUS = 0 WHERE ID = @I", "@I", empLegacy0Id);

                // (a) Move -> STATUS = -30, ẩn khỏi nạp thường & combo, hiện ở LoadRecycledEmployees, không hiện STATUS = 0.
                EmployeeDeleteResult moved = svc.MoveToRecycle(empAId);
                EmployeeRow afterMove = repo.LoadById(empAId);
                bool inActive = repo.LoadAll().Exists(x => x.Id == empAId);
                bool inCombo = formRepo.LoadAll("DNHANVIEN").Exists(x => x.Id == empAId);
                List<EmployeeRow> recycled = repo.LoadRecycledEmployees();
                bool inTrash = recycled.Exists(x => x.Id == empAId);
                bool legacyHidden = !recycled.Exists(x => x.Id == empLegacy0Id);
                EmployeeDeleteResult delFolderWithRecycled = svc.Delete(folderId);
                EmployeeDeleteResult permBlocked = svc.Delete(empAId);
                Check("Thùng rác NV §5 (a): Move NV đang dùng → STATUS=-30, ẩn nạp thường/combo, hiện thùng rác, bỏ STATUS=0, chặn xóa thư mục còn NV trong thùng rác",
                    moved.Ok && afterMove != null && afterMove.Status == RecycleBin.RecycledStatus
                    && afterMove.ModifiedById == "selftest_tr2" && afterMove.ModifiedAt.HasValue
                    && !inActive && !inCombo && inTrash && legacyHidden
                    && !delFolderWithRecycled.Ok && !permBlocked.Ok,
                    SingleLine(moved.ErrorMessage ?? ("st=" + (afterMove == null ? 0 : afterMove.Status) + ", leg=" + legacyHidden + ", fBlk=" + !delFolderWithRecycled.Ok)));

                // (d) Thêm mới trùng tên với bản trong thùng rác KHÔNG bị chặn.
                EmployeeRow eDup = EmployeeRow.NewDefault();
                eDup.Name = eA.Name;
                eDup.ParentId = folderId;
                EmployeeSaveResult sDup = svc.Save(eDup);
                empDupId = sDup.SavedId;
                Check("Thùng rác NV §5 (d): thêm mới trùng tên với bản trong thùng rác KHÔNG bị chặn",
                    sDup.Ok && !string.IsNullOrEmpty(empDupId), SingleLine(sDup.ErrorMessage));

                // (c) Restore bị chặn khi đã có NV đang dùng trùng tên.
                EmployeeDeleteResult resBlk = svc.Restore(empAId);
                EmployeeRow stillTrash = repo.LoadById(empAId);
                Check("Thùng rác NV §5 (c): Restore bị chặn khi đã có nhân viên đang dùng trùng tên",
                    !resBlk.Ok && resBlk.ErrorMessage == RecycleText.RestoreDuplicate("nhân viên", eA.Name)
                    && stillTrash != null && stillTrash.Status == RecycleBin.RecycledStatus,
                    SingleLine(resBlk.ErrorMessage));

                // (b) Xóa bản trùng rồi Restore -> STATUS = 30, về đúng thư mục cũ.
                svc.Delete(empDupId);
                empDupId = null;
                EmployeeDeleteResult restored = svc.Restore(empAId);
                EmployeeRow afterRestore = repo.LoadById(empAId);
                bool backActive = repo.LoadAll().Exists(x => x.Id == empAId);
                bool goneTrash = !repo.LoadRecycledEmployees().Exists(x => x.Id == empAId);
                Check("Thùng rác NV §5 (b): Restore → STATUS=30, về đúng thư mục cũ, hết trong thùng rác",
                    restored.Ok && afterRestore != null && afterRestore.Status == RecycleBin.ActiveStatus
                    && afterRestore.ParentId == folderId && backActive && goneTrash,
                    SingleLine(restored.ErrorMessage ?? ("st=" + (afterRestore == null ? 0 : afterRestore.Status))));

                // (e) UI EmployeeCatalogView + RecycleBinDialog.
                EmployeeRow eUi = EmployeeRow.NewDefault();
                eUi.Name = "NV UI Thùng Rác " + tag;
                eUi.ParentId = folderId;
                empUiId = svc.Save(eUi).SavedId;
                VerifySimpleCatalogTrashUi(db, admin, s => new EmployeeCatalogView(s),
                    "", EmployeeText.FunctionName, empUiId, empAId,
                    id => { EmployeeRow r = repo.LoadById(id); return r == null ? (int?)null : r.Status; },
                    "Thùng rác NV §5 (e)");
            }
            finally
            {
                if (createdRef) SafeDeleteById(db, "TTHUCHI", refVoucherId);
                foreach (string eid in new[] { empDupId, empUiId, empAId, empLegacy0Id, folderId })
                {
                    if (string.IsNullOrEmpty(eid)) continue;
                    BookingExec(db, "DELETE FROM TLUUVET WHERE SODONHANG = @I", "@I", eid);
                    SafeDeleteById(db, "DNHANVIEN", eid);
                }
                RestoreOpeningConfigs(db, cfgRepo, cfgBackups);
            }
        }

        private static void RecycleSupplierTests(string db, UserSession admin)
        {
            var svc = new SupplierService(admin);
            var grpSvc = new SupplierGroupService(admin);
            var repo = new SupplierRepository(db);
            var formRepo = new FormRepository(db);
            string tag = DbHelper.NewId().Substring(0, 8);
            string grpId = null, supAId = null, supDupId = null, supUiId = null;

            try
            {
                var grp = new SupplierGroupRow { Name = "NHÓM NCC TR " + tag };
                grpId = grpSvc.Save(grp).SavedId;

                var sA = new SupplierRow { Code = "NCCTRA" + tag, Name = "NCC Thùng Rác A " + tag, GroupId = grpId };
                supAId = svc.Save(sA).SavedId;
                if (string.IsNullOrEmpty(supAId))
                {
                    Check("Thùng rác NCC: tạo dữ liệu mẫu", false, "không lưu được NCC mẫu");
                    return;
                }

                // (a) Move -> STATUS = -30.
                SupplierDeleteResult moved = svc.MoveToRecycle(supAId);
                SupplierRow afterMove = repo.LoadById(supAId);
                bool inActive = repo.LoadAll().Exists(x => x.Id == supAId);
                bool inCombo = formRepo.LoadAll("DNHACUNGCAP").Exists(x => x.Id == supAId)
                    || repo.LoadLookup().Exists(x => x.Id == supAId);
                bool inTrash = repo.LoadRecycledSuppliers().Exists(x => x.Id == supAId);
                Check("Thùng rác NCC §5 (a): Move → STATUS=-30, ẩn khỏi nạp thường/combo, hiện ở LoadRecycledSuppliers",
                    moved.Ok && afterMove != null && afterMove.Status == RecycleBin.RecycledStatus
                    && afterMove.ModifiedById == "selftest_tr2" && afterMove.ModifiedAt.HasValue
                    && !inActive && !inCombo && inTrash,
                    SingleLine(moved.ErrorMessage ?? ("st=" + (afterMove == null ? 0 : afterMove.Status))));

                // (d) Thêm mới trùng tên & mã với bản trong thùng rác KHÔNG bị chặn.
                var sDup = new SupplierRow { Code = sA.Code, Name = sA.Name, GroupId = grpId };
                SupplierSaveResult saveDup = svc.Save(sDup);
                supDupId = saveDup.SavedId;
                Check("Thùng rác NCC §5 (d): thêm mới trùng tên/mã với bản trong thùng rác KHÔNG bị chặn",
                    saveDup.Ok && !string.IsNullOrEmpty(supDupId), SingleLine(saveDup.ErrorMessage));

                // (c) Restore bị chặn khi trùng tên/mã đang dùng.
                SupplierDeleteResult resBlk = svc.Restore(supAId);
                SupplierRow stillTrash = repo.LoadById(supAId);
                Check("Thùng rác NCC §5 (c): Restore bị chặn khi đã có NCC đang dùng trùng tên/mã",
                    !resBlk.Ok && resBlk.ErrorMessage == RecycleText.RestoreDuplicate("nhà cung cấp", sA.Name)
                    && stillTrash != null && stillTrash.Status == RecycleBin.RecycledStatus,
                    SingleLine(resBlk.ErrorMessage));

                // (b) Xóa bản trùng rồi Restore -> STATUS = 30, giữ đúng nhóm cũ.
                svc.Delete(supDupId);
                supDupId = null;
                SupplierDeleteResult restored = svc.Restore(supAId);
                SupplierRow afterRestore = repo.LoadById(supAId);
                bool backActive = repo.LoadAll().Exists(x => x.Id == supAId);
                bool goneTrash = !repo.LoadRecycledSuppliers().Exists(x => x.Id == supAId);
                Check("Thùng rác NCC §5 (b): Restore → STATUS=30, về đúng nhóm cũ, hết trong thùng rác",
                    restored.Ok && afterRestore != null && afterRestore.Status == RecycleBin.ActiveStatus
                    && afterRestore.GroupId == grpId && backActive && goneTrash,
                    SingleLine(restored.ErrorMessage ?? ("st=" + (afterRestore == null ? 0 : afterRestore.Status))));

                // (e) UI CatalogView.
                var sUi = new SupplierRow { Code = "NCCTRU" + tag, Name = "NCC UI Thùng Rác " + tag, GroupId = grpId };
                supUiId = svc.Save(sUi).SavedId;
                VerifyCatalogTrashUi(db, "DNHACUNGCAP", SupplierText.FunctionName, SupplierText.FunctionName,
                    supUiId, supAId, sUi.Name,
                    id => { SupplierRow r = repo.LoadById(id); return r == null ? (int?)null : r.Status; },
                    "Thùng rác NCC §5 (e)");
            }
            finally
            {
                foreach (string sid in new[] { supDupId, supUiId, supAId })
                {
                    if (string.IsNullOrEmpty(sid)) continue;
                    BookingExec(db, "DELETE FROM TLUUVET WHERE SODONHANG = @I", "@I", sid);
                    SafeDeleteById(db, "DNHACUNGCAP", sid);
                }
                if (!string.IsNullOrEmpty(grpId))
                {
                    BookingExec(db, "DELETE FROM TLUUVET WHERE SODONHANG = @I", "@I", grpId);
                    SafeDeleteById(db, "DNHOMNHACUNGCAP", grpId);
                }
            }
        }

        private static void RecycleWarehouseTests(string db, UserSession admin)
        {
            var svc = new WarehouseService(admin);
            var repo = new WarehouseRepository(db);
            var formRepo = new FormRepository(db);
            string tag = DbHelper.NewId().Substring(0, 8);
            string storeId = null, whAId = null, whKeepId = null, whDupId = null, whUiId = null;
            string oldDefaultId = ReadTableDefaultId(db, WarehouseText.TableName);

            try
            {
                storeId = DbHelper.NewId();
                BookingExec(db, "INSERT INTO DCUAHANG (ID, CODE, NAME, STATUS, USERCREATEDID) VALUES (@I, @C, @N, 30, 'selftest_tr2')",
                    "@I", storeId, "@C", "CHWH" + tag, "@N", "CH Kho TR " + tag);

                whKeepId = svc.Save(new WarehouseRow { Name = "Kho Giữ TR " + tag, StoreId = storeId }).SavedId;
                var wA = new WarehouseRow { Name = "Kho Thùng Rác A " + tag, StoreId = storeId };
                whAId = svc.Save(wA).SavedId;
                if (string.IsNullOrEmpty(whAId))
                {
                    Check("Thùng rác Kho: tạo dữ liệu mẫu", false, "không lưu được kho mẫu");
                    return;
                }

                // Đặt làm kho mặc định trong STABLEDESC để kiểm xóa mặc định khi chuyển thùng rác.
                SetTableDefaultId(db, WarehouseText.TableName, whAId);

                // (a) Move -> STATUS = -30, xóa mặc định STABLEDESC.DEFAULTID.
                WarehouseDeleteResult moved = svc.MoveToRecycle(whAId);
                WarehouseRow afterMove = repo.LoadById(whAId);
                string defAfterMove = ReadTableDefaultId(db, WarehouseText.TableName);
                bool inActive = repo.LoadAll().Exists(x => x.Id == whAId);
                bool inCombo = formRepo.LoadAll("DKHOHANG").Exists(x => x.Id == whAId);
                bool inTrash = repo.LoadRecycledWarehouses().Exists(x => x.Id == whAId);
                Check("Thùng rác Kho §5 (a): Move → STATUS=-30, xóa STABLEDESC.DEFAULTID, ẩn nạp thường/combo, hiện LoadRecycledWarehouses",
                    moved.Ok && afterMove != null && afterMove.Status == RecycleBin.RecycledStatus
                    && string.IsNullOrEmpty(defAfterMove)
                    && !inActive && !inCombo && inTrash,
                    SingleLine(moved.ErrorMessage ?? ("st=" + (afterMove == null ? 0 : afterMove.Status) + ", def=" + (defAfterMove ?? "null"))));

                // (d) Thêm mới trùng tên với bản trong thùng rác KHÔNG bị chặn.
                WarehouseSaveResult saveDup = svc.Save(new WarehouseRow { Name = wA.Name, StoreId = storeId });
                whDupId = saveDup.SavedId;
                Check("Thùng rác Kho §5 (d): thêm mới trùng tên với bản trong thùng rác KHÔNG bị chặn",
                    saveDup.Ok && !string.IsNullOrEmpty(whDupId), SingleLine(saveDup.ErrorMessage));

                // (c) Restore bị chặn khi đã có kho đang dùng trùng tên.
                WarehouseDeleteResult resBlk = svc.Restore(whAId);
                WarehouseRow stillTrash = repo.LoadById(whAId);
                Check("Thùng rác Kho §5 (c): Restore bị chặn khi đã có kho đang dùng trùng tên",
                    !resBlk.Ok && resBlk.ErrorMessage == RecycleText.RestoreDuplicate("kho hàng", wA.Name)
                    && stillTrash != null && stillTrash.Status == RecycleBin.RecycledStatus,
                    SingleLine(resBlk.ErrorMessage));

                // (b) Xóa bản trùng rồi Restore -> STATUS = 30.
                svc.Delete(whDupId);
                whDupId = null;
                WarehouseDeleteResult restored = svc.Restore(whAId);
                WarehouseRow afterRestore = repo.LoadById(whAId);
                bool backActive = repo.LoadAll().Exists(x => x.Id == whAId);
                bool goneTrash = !repo.LoadRecycledWarehouses().Exists(x => x.Id == whAId);
                Check("Thùng rác Kho §5 (b): Restore → STATUS=30, hiện lại LoadAll, hết trong thùng rác",
                    restored.Ok && afterRestore != null && afterRestore.Status == RecycleBin.ActiveStatus && backActive && goneTrash,
                    SingleLine(restored.ErrorMessage ?? ("st=" + (afterRestore == null ? 0 : afterRestore.Status))));

                // (e) UI WarehouseCatalogView + RecycleBinDialog.
                var wUi = new WarehouseRow { Name = "Kho UI Thùng Rác " + tag, StoreId = storeId };
                whUiId = svc.Save(wUi).SavedId;
                VerifySimpleCatalogTrashUi(db, admin, s => new WarehouseCatalogView(s),
                    WarehouseText.FunctionId, WarehouseText.FunctionName, whUiId, whAId,
                    id => { WarehouseRow r = repo.LoadById(id); return r == null ? (int?)null : r.Status; },
                    "Thùng rác Kho §5 (e)");
            }
            finally
            {
                SetTableDefaultId(db, WarehouseText.TableName, oldDefaultId);
                foreach (string wid in new[] { whDupId, whUiId, whAId, whKeepId })
                {
                    if (string.IsNullOrEmpty(wid)) continue;
                    BookingExec(db, "DELETE FROM TLUUVET WHERE SODONHANG = @I", "@I", wid);
                    SafeDeleteById(db, "DKHOHANG", wid);
                }
                if (!string.IsNullOrEmpty(storeId)) SafeDeleteById(db, "DCUAHANG", storeId);
            }
        }

        private static void VerifySimpleCatalogTrashUi(
            string db, UserSession admin, Func<UserSession, SimpleCatalogView> createView,
            string functionId, string functionName,
            string targetId, string activeId, Func<string, int?> loadStatus, string prefix)
        {
            using (var host = MakeOffscreenHost())
            {
                SimpleCatalogView view = createView(admin);
                view.Dock = DockStyle.Fill;
                view.SuppressPopupForTest = true;
                host.Controls.Add(view);
                host.Show();
                Application.DoEvents();
                try
                {
                    bool selNormal = view.SelectRowByIdForTest(targetId);
                    view.RemoveButtonForTest.PerformClick();
                    Application.DoEvents();
                    int? stMove = loadStatus(targetId);
                    Check(prefix + " (Xóa trên danh sách): đưa vào thùng rác STATUS=-30",
                        selNormal && stMove == RecycleBin.RecycledStatus,
                        "sel=" + selNormal + ", status=" + stMove);

                    bool foundTarget = false, foundActive = false, adminDelVisible = false;
                    using (RecycleBinDialog trash = view.CreateTrashDialogForTest())
                    {
                        trash.SuppressConfirmForTest = true;
                        ShowDialogOffscreen(trash);
                        try
                        {
                            foreach (DataGridViewRow r in trash.GridForTest.Rows)
                            {
                                string rid = r.Tag as string;
                                if (rid == targetId) { foundTarget = true; trash.GridForTest.CurrentCell = r.Cells[0]; }
                                if (rid == activeId) foundActive = true;
                            }
                            adminDelVisible = trash.DeleteButtonForTest.Visible && trash.DeleteButtonForTest.Enabled;
                            trash.DeleteButtonForTest.PerformClick();
                            Application.DoEvents();
                        }
                        finally { trash.Close(); }
                    }
                    Check(prefix + " (Thùng rác Admin): chỉ hiện mục -30 và xóa vĩnh viễn hẳn khỏi DB",
                        foundTarget && !foundActive && adminDelVisible && loadStatus(targetId) == null,
                        "target=" + foundTarget + ", active=" + foundActive + ", after=" + loadStatus(targetId));
                }
                finally { host.Close(); }
            }
            var staffPerms = new FunctionPermissions(false);
            staffPerms.Add(functionId, functionName, RoleModes.View | RoleModes.Add | RoleModes.Edit | RoleModes.Remove);
            var staff = new UserSession { UserId = "u_staff_sc", IsAdmin = false, DatabasePath = db, Permissions = staffPerms };
            using (SimpleCatalogView viewStaff = createView(staff))
            using (RecycleBinDialog trashStaff = viewStaff.CreateTrashDialogForTest())
            {
                ShowDialogOffscreen(trashStaff);
                try
                {
                    Check(prefix + " (quyền không phải quản trị ở thùng rác): ẩn nút Xóa vĩnh viễn",
                        !trashStaff.DeleteButtonForTest.Visible);
                }
                finally { trashStaff.Close(); }
            }
        }

        private static void RecycleEditDialogDeleteTests(string db, UserSession admin)
        {
            var prodRepo = new ProductRepository(db);
            var grpRepo = new ProductGroupRepository(db);
            var areaRepo = new AreaRepository(db);
            var roomRepo = new RoomRepository(db);
            List<LookupItem> units = new FormRepository(db).LoadAll("DDONVITINH");
            if (units.Count == 0)
            {
                Check("Thùng rác Hộp sửa (ProductEditDialog/RoomEditDialog): có ĐVT mẫu", false, "DDONVITINH rỗng");
                return;
            }
            string tag = DbHelper.NewId().Substring(0, 8);
            string groupId = null, prodId = null, areaId = null, roomId = null;

            try
            {
                string gerr;
                groupId = grpRepo.Save(new ProductGroupRow { Name = "NHÓM DLG TR " + tag }, "selftest_tr2", out gerr);
                var p = ProductRow.NewDefault();
                p.Name = "Món Xóa Hộp Sửa " + tag;
                p.Code = "MHDLG" + tag;
                p.TypeId = "0";
                p.UnitId = units[0].Id;
                p.GroupId = groupId;
                prodId = prodRepo.SaveProduct(p, new List<RecipeLine>(), "selftest_tr2",
                    new ProductSaveOptions { CodeRequired = false, AllowDuplicateName = false }).SavedId;

                bool prodDlgDeleted = false;
                using (var dlg = new ProductEditDialog(admin, prodId, groupId, new List<string> { prodId }))
                {
                    dlg.SuppressPopup = true;
                    ShowDialogOffscreen(dlg);
                    try
                    {
                        dlg.DeleteButtonForTest.PerformClick();
                        Application.DoEvents();
                        prodDlgDeleted = dlg.Deleted;
                    }
                    finally { if (!dlg.IsDisposed) dlg.Close(); }
                }
                ProductRow prodAfter = prodRepo.LoadProduct(prodId);
                Check("Thùng rác §5 (nút Xóa trong ProductEditDialog): đưa mặt hàng vào thùng rác STATUS=-30 (không xóa hẳn)",
                    prodDlgDeleted && prodAfter != null && prodAfter.Status == RecycleBin.RecycledStatus,
                    "deleted=" + prodDlgDeleted + ", status=" + (prodAfter == null ? 0 : prodAfter.Status));

                var area = AreaRow.NewDefault();
                area.Name = "KV DLG TR " + tag;
                areaId = areaRepo.Save(area, new List<PriceAssignment>(), new List<string>(), new List<AreaDefaultItem>(), "selftest_tr2").SavedId;
                var rm = RoomRow.NewDefault();
                rm.Name = "Bàn Xóa Hộp Sửa " + tag;
                rm.AreaId = areaId;
                roomId = roomRepo.SaveRoom(rm, new List<PriceAssignment>(), "selftest_tr2").SavedId;

                bool roomDlgDeleted = false;
                using (var dlg = new RoomEditDialog(admin, roomId, areaId, new List<string> { roomId }))
                {
                    dlg.SuppressPopup = true;
                    ShowDialogOffscreen(dlg);
                    try
                    {
                        dlg.DeleteButtonForTest.PerformClick();
                        Application.DoEvents();
                        roomDlgDeleted = dlg.Deleted;
                    }
                    finally { if (!dlg.IsDisposed) dlg.Close(); }
                }
                RoomRow roomAfter = roomRepo.LoadRoom(roomId);
                Check("Thùng rác §5 (nút Xóa trong RoomEditDialog): đưa phòng/bàn vào thùng rác STATUS=-30 (không xóa hẳn)",
                    roomDlgDeleted && roomAfter != null && roomAfter.Status == RecycleBin.RecycledStatus,
                    "deleted=" + roomDlgDeleted + ", status=" + (roomAfter == null ? 0 : roomAfter.Status));
            }
            finally
            {
                if (prodId != null)
                {
                    BookingExec(db, "DELETE FROM TLUUVET WHERE SODONHANG = @I", "@I", prodId);
                    SafeDeleteById(db, "DMATHANG", prodId);
                }
                if (groupId != null) SafeDeleteById(db, "DNHOMMATHANG", groupId);
                if (roomId != null)
                {
                    BookingExec(db, "DELETE FROM TLUUVET WHERE SODONHANG = @I", "@I", roomId);
                    SafeDeleteById(db, "DBAN", roomId);
                }
                if (areaId != null) SafeDeleteById(db, "DKHUVUC", areaId);
            }
        }

        private static string ReadTableDefaultId(string db, string tableName)
        {
            return DbHelper.Read(db, conn => DbHelper.Str(DbHelper.Scalar(conn, null,
                "SELECT FIRST 1 DEFAULTID FROM STABLEDESC WHERE NAME = @T", "@T", tableName)));
        }

        private static void SetTableDefaultId(string db, string tableName, string defaultId)
        {
            BookingExec(db, "UPDATE STABLEDESC SET DEFAULTID = @D WHERE NAME = @T",
                "@D", string.IsNullOrEmpty(defaultId) ? null : defaultId, "@T", tableName);
        }
    }
}
