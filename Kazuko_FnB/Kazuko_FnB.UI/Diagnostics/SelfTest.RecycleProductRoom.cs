using System;
using System.Collections.Generic;
using System.Data;
using System.Windows.Forms;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;

namespace Kazuko_FnB.UI.Diagnostics
{
    public static partial class SelfTest
    {
        private static void RecycleProductRoomTests(string db)
        {
            UserSession saved = AppSession.Current;
            try
            {
                AppSession.Current = new UserSession
                {
                    UserId = "selftest_tr",
                    UserName = "selftest_tr",
                    DisplayName = "Selftest Trash",
                    IsAdmin = true,
                    DatabasePath = db,
                    Permissions = new FunctionPermissions(true)
                };

                RecycleProductRepoAndUiTests(db);
                RecycleRoomRepoAndUiTests(db);
            }
            finally
            {
                AppSession.Current = saved;
            }
        }

        private static void RecycleProductRepoAndUiTests(string db)
        {
            var repo = new ProductRepository(db);
            var groupRepo = new ProductGroupRepository(db);
            var menuRepo = new ServiceOrderRepository(db);
            List<LookupItem> units = new FormRepository(db).LoadAll("DDONVITINH");
            if (units.Count == 0)
            {
                Check("Thùng rác MH: có đơn vị tính để chạy test", false, "DDONVITINH rỗng");
                return;
            }
            string unitId = units[0].Id;
            string tag = DbHelper.NewId().Substring(0, 8);
            string groupId = null, prodAId = null, prodDupId = null, prodUiId = null;
            string billId = null, billLineId = null;

            try
            {
                string gerr;
                var grp = new ProductGroupRow { Name = "NHÓM THÙNG RÁC " + tag };
                groupId = groupRepo.Save(grp, "selftest_tr", out gerr);
                if (string.IsNullOrEmpty(groupId))
                {
                    Check("Thùng rác MH: tạo nhóm mẫu", false, SingleLine(gerr));
                    return;
                }

                var opts = new ProductSaveOptions { CodeRequired = false, AllowDuplicateName = false };
                var pA = ProductRow.NewDefault();
                pA.Name = "Món thùng rác A " + tag;
                pA.Code = "MHTRA" + tag;
                pA.Barcode = "BC" + tag;
                pA.TypeId = "0";
                pA.UnitId = unitId;
                pA.GroupId = groupId;
                pA.SellPrice = 25000m;
                ProductSaveResult sA = repo.SaveProduct(pA, new List<RecipeLine>(), "selftest_tr", opts);
                prodAId = sA.SavedId;
                if (string.IsNullOrEmpty(prodAId))
                {
                    Check("Thùng rác MH: tạo mặt hàng mẫu", false, SingleLine(sA.ErrorMessage));
                    return;
                }

                // Gắn 1 hóa đơn bán cho prodA để kiểm spec §5: món đã bán vẫn đưa vào thùng rác được, xóa vĩnh viễn bị chặn.
                billId = DbHelper.NewId();
                billLineId = DbHelper.NewId();
                BookingExec(db,
                    "INSERT INTO TDONHANG (ID, NAME, LOAI, STATUS, DATHANHTOAN, NGAY, USERCREATEDID) " +
                    "VALUES (@I, @N, 0, 30, 30, @D, 'selftest_tr')",
                    "@I", billId, "@N", "HDTR-" + tag, "@D", DateTime.Today);
                BookingExec(db,
                    "INSERT INTO TDONHANGCHITIET (ID, TDONHANGID, DMATHANGID, TENHANG, DDONVITINHID, SLXUAT, SLNHAP, DONGIA, THANHTIEN, STATUS, USERCREATEDID) " +
                    "VALUES (@I, @H, @M, @T, @U, 1, 0, 25000, 25000, 30, 'selftest_tr')",
                    "@I", billLineId, "@H", billId, "@M", prodAId, "@T", pA.Name, "@U", unitId);

                // (a) Move vào thùng rác -> STATUS = -30, không còn trong LoadProducts/LoadMenu, có trong LoadRecycledProducts.
                ProductDeleteResult moved = repo.MoveProductToRecycle(prodAId, "selftest_tr");
                ProductRow afterMove = repo.LoadProduct(prodAId);
                bool inActive = repo.LoadProducts().Exists(x => x.Id == prodAId);
                bool inMenu = menuRepo.LoadMenuItems(false).Exists(x => x.Id == prodAId);
                bool inTrash = repo.LoadRecycledProducts().Exists(x => x.Id == prodAId);
                Check("Thùng rác MH §5 (a): Move mặt hàng đã bán → STATUS=-30, ẩn khỏi LoadProducts và màn bán hàng, hiện ở LoadRecycledProducts",
                    moved.Ok && afterMove != null && afterMove.Status == RecycleBin.RecycledStatus
                    && afterMove.ModifiedById == "selftest_tr" && afterMove.ModifiedAt.HasValue
                    && !inActive && !inMenu && inTrash,
                    SingleLine(moved.ErrorMessage ?? ("status=" + (afterMove == null ? 0 : afterMove.Status) + ", active=" + inActive + ", menu=" + inMenu + ", trash=" + inTrash)));

                // Xóa vĩnh viễn mặt hàng đã bán phải bị chặn và nêu số liên kết; mặt hàng hệ thống 'KM' cũng không đưa vào thùng rác được.
                ProductDeleteResult permBlocked = repo.DeleteProduct(prodAId);
                ProductDeleteResult moveKm = repo.MoveProductToRecycle(ProductRepository.SystemProductId, "selftest_tr");
                Check("Thùng rác MH §5 (xóa vĩnh viễn có tham chiếu & KM): bị chặn khi còn hóa đơn, chặn đưa KM vào thùng rác",
                    !permBlocked.Ok && HasBlock(permBlocked.Blocks, "TDONHANGCHITIET") && !moveKm.Ok,
                    SingleLine(permBlocked.ErrorMessage));

                // (d) Thêm mới trùng tên/mã/mã vạch với bản trong thùng rác → KHÔNG bị chặn.
                var pDup = ProductRow.NewDefault();
                pDup.Name = pA.Name;
                pDup.Code = pA.Code;
                pDup.Barcode = pA.Barcode;
                pDup.TypeId = "0";
                pDup.UnitId = unitId;
                pDup.GroupId = groupId;
                ProductSaveResult sDup = repo.SaveProduct(pDup, new List<RecipeLine>(), "selftest_tr", opts);
                prodDupId = sDup.SavedId;
                Check("Thùng rác MH §5 (d): thêm mới trùng tên/mã với bản trong thùng rác KHÔNG bị chặn",
                    sDup.Ok && !string.IsNullOrEmpty(prodDupId), SingleLine(sDup.ErrorMessage));

                // (c) Khôi phục khi đã có bản đang dùng trùng tên → bị chặn, vẫn ở STATUS = -30.
                ProductDeleteResult resBlocked = repo.RestoreProduct(prodAId, "selftest_tr");
                ProductRow stillTrash = repo.LoadProduct(prodAId);
                Check("Thùng rác MH §5 (c): Restore bị chặn khi đã có mặt hàng đang dùng trùng tên",
                    !resBlocked.Ok && resBlocked.ErrorMessage == RecycleText.RestoreDuplicate("mặt hàng", pA.Name)
                    && stillTrash != null && stillTrash.Status == RecycleBin.RecycledStatus,
                    SingleLine(resBlocked.ErrorMessage));

                // Xóa bản trùng rồi (b) Restore → STATUS = 30, về đúng nhóm cũ.
                repo.DeleteProduct(prodDupId);
                prodDupId = null;
                ProductDeleteResult restored = repo.RestoreProduct(prodAId, "selftest_tr");
                ProductRow afterRestore = repo.LoadProduct(prodAId);
                bool backInActive = repo.LoadProducts().Exists(x => x.Id == prodAId);
                bool goneFromTrash = !repo.LoadRecycledProducts().Exists(x => x.Id == prodAId);
                Check("Thùng rác MH §5 (b): Restore → STATUS=30, về đúng nhóm cũ, hết trong thùng rác",
                    restored.Ok && afterRestore != null && afterRestore.Status == RecycleBin.ActiveStatus
                    && afterRestore.GroupId == groupId && backInActive && goneFromTrash,
                    SingleLine(restored.ErrorMessage ?? ("status=" + (afterRestore == null ? 0 : afterRestore.Status))));

                // Tạo mặt hàng riêng chưa tham chiếu để kiểm UI (e): nút Xóa chuyển thùng rác, chọn TrashTag, quyền nút, xóa vĩnh viễn.
                var pUi = ProductRow.NewDefault();
                pUi.Name = "Món UI thùng rác " + tag;
                pUi.Code = "MHTRUI" + tag;
                pUi.TypeId = "0";
                pUi.UnitId = unitId;
                pUi.GroupId = groupId;
                prodUiId = repo.SaveProduct(pUi, new List<RecipeLine>(), "selftest_tr", opts).SavedId;

                VerifyCatalogTrashUi(db, "DMATHANG", "Danh mục mặt hàng", ProductText.FunctionName,
                    prodUiId, prodAId, pUi.Name,
                    id => { ProductRow r = repo.LoadProduct(id); return r == null ? (int?)null : r.Status; },
                    "Thùng rác MH §5 (e)");
            }
            finally
            {
                if (billLineId != null) SafeDeleteById(db, "TDONHANGCHITIET", billLineId);
                if (billId != null) SafeDeleteById(db, "TDONHANG", billId);
                if (prodDupId != null) SafeDeleteById(db, "DMATHANG", prodDupId);
                if (prodUiId != null) SafeDeleteById(db, "DMATHANG", prodUiId);
                if (prodAId != null) SafeDeleteById(db, "DMATHANG", prodAId);
                if (groupId != null) SafeDeleteById(db, "DNHOMMATHANG", groupId);
            }
        }

        private static void RecycleRoomRepoAndUiTests(string db)
        {
            var areaRepo = new AreaRepository(db);
            var repo = new RoomRepository(db);
            string tag = DbHelper.NewId().Substring(0, 8);
            string areaId = null, roomAId = null, roomDupId = null, roomUiId = null;

            try
            {
                var area = AreaRow.NewDefault();
                area.Name = "KV THÙNG RÁC " + tag;
                AreaSaveResult sArea = areaRepo.Save(area, new List<PriceAssignment>(), new List<string>(), new List<AreaDefaultItem>(), "selftest_tr");
                areaId = sArea.SavedId;
                if (string.IsNullOrEmpty(areaId))
                {
                    Check("Thùng rác Phòng/bàn: tạo khu vực mẫu", false, SingleLine(sArea.ErrorMessage));
                    return;
                }

                var rA = RoomRow.NewDefault();
                rA.Name = "Bàn TR A " + tag;
                rA.AreaId = areaId;
                RoomSaveResult sRoom = repo.SaveRoom(rA, new List<PriceAssignment>(), "selftest_tr");
                roomAId = sRoom.SavedId;
                if (string.IsNullOrEmpty(roomAId))
                {
                    Check("Thùng rác Phòng/bàn: tạo bàn mẫu", false, SingleLine(sRoom.ErrorMessage));
                    return;
                }

                // (a) Move vào thùng rác -> STATUS = -30, không còn trong LoadRooms, có trong LoadRecycledRooms.
                RoomDeleteResult moved = repo.MoveRoomToRecycle(roomAId, "selftest_tr");
                RoomRow afterMove = repo.LoadRoom(roomAId);
                bool inActive = repo.LoadRooms().Exists(x => x.Id == roomAId);
                bool inTrash = repo.LoadRecycledRooms().Exists(x => x.Id == roomAId);
                Check("Thùng rác Phòng/bàn §5 (a): Move → STATUS=-30, ẩn khỏi LoadRooms, hiện ở LoadRecycledRooms",
                    moved.Ok && afterMove != null && afterMove.Status == RecycleBin.RecycledStatus
                    && afterMove.ModifiedById == "selftest_tr" && afterMove.ModifiedAt.HasValue
                    && !inActive && inTrash,
                    SingleLine(moved.ErrorMessage ?? ("status=" + (afterMove == null ? 0 : afterMove.Status))));

                // (d) Thêm mới trùng tên cùng khu vực với bản trong thùng rác → KHÔNG bị chặn.
                var rDup = RoomRow.NewDefault();
                rDup.Name = rA.Name;
                rDup.AreaId = areaId;
                RoomSaveResult sDup = repo.SaveRoom(rDup, new List<PriceAssignment>(), "selftest_tr");
                roomDupId = sDup.SavedId;
                Check("Thùng rác Phòng/bàn §5 (d): thêm mới trùng tên với bản trong thùng rác KHÔNG bị chặn",
                    sDup.Ok && !string.IsNullOrEmpty(roomDupId), SingleLine(sDup.ErrorMessage));

                // (c) Restore bị chặn khi đã có bàn đang dùng trùng tên cùng khu vực.
                RoomDeleteResult resBlocked = repo.RestoreRoom(roomAId, "selftest_tr");
                RoomRow stillTrash = repo.LoadRoom(roomAId);
                Check("Thùng rác Phòng/bàn §5 (c): Restore bị chặn khi đã có bàn đang dùng trùng tên",
                    !resBlocked.Ok && resBlocked.ErrorMessage == RecycleText.RestoreDuplicate("bàn", rA.Name)
                    && stillTrash != null && stillTrash.Status == RecycleBin.RecycledStatus,
                    SingleLine(resBlocked.ErrorMessage));

                // Xóa bản trùng rồi (b) Restore → STATUS = 30, về đúng khu vực cũ.
                repo.DeleteRoom(roomDupId);
                roomDupId = null;
                RoomDeleteResult restored = repo.RestoreRoom(roomAId, "selftest_tr");
                RoomRow afterRestore = repo.LoadRoom(roomAId);
                bool backInActive = repo.LoadRooms().Exists(x => x.Id == roomAId);
                bool goneFromTrash = !repo.LoadRecycledRooms().Exists(x => x.Id == roomAId);
                Check("Thùng rác Phòng/bàn §5 (b): Restore → STATUS=30, về đúng khu vực cũ, hết trong thùng rác",
                    restored.Ok && afterRestore != null && afterRestore.Status == RecycleBin.ActiveStatus
                    && afterRestore.AreaId == areaId && backInActive && goneFromTrash,
                    SingleLine(restored.ErrorMessage ?? ("status=" + (afterRestore == null ? 0 : afterRestore.Status))));

                var rUi = RoomRow.NewDefault();
                rUi.Name = "Bàn UI TR " + tag;
                rUi.AreaId = areaId;
                roomUiId = repo.SaveRoom(rUi, new List<PriceAssignment>(), "selftest_tr").SavedId;

                VerifyCatalogTrashUi(db, "DBAN", "Danh mục bàn khu vực", RoomRules.FunctionName,
                    roomUiId, roomAId, rUi.Name,
                    id => { RoomRow r = repo.LoadRoom(id); return r == null ? (int?)null : r.Status; },
                    "Thùng rác Phòng/bàn §5 (e)");
            }
            finally
            {
                if (roomDupId != null) SafeDeleteById(db, "DBAN", roomDupId);
                if (roomUiId != null) SafeDeleteById(db, "DBAN", roomUiId);
                if (roomAId != null) SafeDeleteById(db, "DBAN", roomAId);
                if (areaId != null) SafeDeleteById(db, "DKHUVUC", areaId);
            }
        }

        internal static void VerifyCatalogTrashUi(
            string db,
            string tableName,
            string title,
            string functionName,
            string targetId,
            string activeId,
            string targetName,
            Func<string, int?> loadStatus,
            string prefix)
        {
            string tableId = new CatalogRepository(db).FindIdByTable(tableName);
            UserSession prev = AppSession.Current;
            try
            {
                using (var host = MakeOffscreenHost())
                {
                    var view = new CatalogView(db, tableId, title)
                    {
                        Dock = DockStyle.Fill,
                        SuppressTrashConfirmForTest = true
                    };
                    host.Controls.Add(view);
                    host.Show();
                    Application.DoEvents();
                    try
                    {
                        // Bấm Xóa trên danh sách thường -> chuyển vào thùng rác (STATUS = -30).
                        view.SetSearch(targetName);
                        Application.DoEvents();
                        bool selectedNormal = SelectGridRowById(view.GridForTest, targetId);
                        Application.DoEvents();
                        view.RemoveButtonForTest.PerformClick();
                        Application.DoEvents();
                        int? statusAfterUiMove = loadStatus(targetId);
                        Check(prefix + " (Xóa trên lưới thường): đưa vào thùng rác STATUS=-30",
                            selectedNormal && statusAfterUiMove == RecycleBin.RecycledStatus,
                            "sel=" + selectedNormal + ", status=" + statusAfterUiMove);

                        // Chọn nút TrashTag trên cây -> TrashShownForTest=true, lưới chỉ có bản ghi -30.
                        view.SetSearch("");
                        Application.DoEvents();
                        TreeNode trashNode = FindTreeNodeByTag(view.TreeForTest.Nodes, CatalogView.TrashTag);
                        if (trashNode != null)
                            view.TreeForTest.SelectedNode = trashNode;
                        Application.DoEvents();

                        bool allRecycled = view.GridForTest.Rows.Count > 0;
                        bool foundTarget = false;
                        bool foundActive = false;
                        foreach (DataGridViewRow gr in view.GridForTest.Rows)
                        {
                            var drv = gr.DataBoundItem as DataRowView;
                            string rid = drv == null ? null : drv["_id"] as string;
                            int? st = loadStatus(rid);
                            if (st != RecycleBin.RecycledStatus)
                                allRecycled = false;
                            if (rid == targetId) foundTarget = true;
                            if (rid == activeId) foundActive = true;
                        }
                        Check(prefix + " (chọn nút TrashTag): TrashShownForTest=true và lưới chỉ chứa bản ghi STATUS=-30",
                            trashNode != null && view.TrashShownForTest && allRecycled && foundTarget && !foundActive,
                            "shown=" + view.TrashShownForTest + ", rows=" + view.GridForTest.Rows.Count + ", target=" + foundTarget + ", active=" + foundActive);

                        // Trạng thái nút ở thùng rác với Admin.
                        SelectGridRowById(view.GridForTest, targetId);
                        Application.DoEvents();
                        bool adminBtnsOk = !view.AddButtonForTest.Enabled
                            && !view.EditButtonForTest.Enabled
                            && !view.GroupAddButtonForTest.Enabled
                            && !view.GroupEditButtonForTest.Enabled
                            && !view.GroupDeleteButtonForTest.Enabled
                            && view.RemoveButtonForTest.Enabled;
                        Check(prefix + " (trạng thái nút ở thùng rác - Admin): tắt Thêm/Sửa/Thêm nhóm, bật Xóa vĩnh viễn",
                            adminBtnsOk,
                            "add=" + view.AddButtonForTest.Enabled + ", edit=" + view.EditButtonForTest.Enabled + ", grpAdd=" + view.GroupAddButtonForTest.Enabled + ", del=" + view.RemoveButtonForTest.Enabled);
                    }
                    finally { host.Close(); }
                }

                // Kiểm quyền không phải quản trị (có đủ quyền danh mục nhưng IsAdmin=false): nút Xóa ở thùng rác bị tắt.
                var nonAdminPerms = new FunctionPermissions(false);
                nonAdminPerms.Add("", functionName, RoleModes.View | RoleModes.Add | RoleModes.Edit | RoleModes.Remove);
                AppSession.Current = new UserSession
                {
                    UserId = "u_staff_tr",
                    UserName = "staff",
                    DisplayName = "Staff",
                    IsAdmin = false,
                    DatabasePath = db,
                    Permissions = nonAdminPerms
                };
                using (var host = MakeOffscreenHost())
                {
                    var view = new CatalogView(db, tableId, title)
                    {
                        Dock = DockStyle.Fill,
                        SuppressTrashConfirmForTest = true
                    };
                    host.Controls.Add(view);
                    host.Show();
                    Application.DoEvents();
                    try
                    {
                        TreeNode trashNode = FindTreeNodeByTag(view.TreeForTest.Nodes, CatalogView.TrashTag);
                        if (trashNode != null)
                            view.TreeForTest.SelectedNode = trashNode;
                        Application.DoEvents();
                        SelectGridRowById(view.GridForTest, targetId);
                        Application.DoEvents();
                        Check(prefix + " (quyền không phải quản trị ở thùng rác): nút Xóa vĩnh viễn bị tắt",
                            view.TrashShownForTest && !view.RemoveButtonForTest.Enabled,
                            "shown=" + view.TrashShownForTest + ", delEnabled=" + view.RemoveButtonForTest.Enabled);
                    }
                    finally { host.Close(); }
                }

                // Trở lại Admin: bấm Xóa trong thùng rác -> xóa vĩnh viễn khỏi DB.
                AppSession.Current = prev;
                using (var host = MakeOffscreenHost())
                {
                    var view = new CatalogView(db, tableId, title)
                    {
                        Dock = DockStyle.Fill,
                        SuppressTrashConfirmForTest = true
                    };
                    host.Controls.Add(view);
                    host.Show();
                    Application.DoEvents();
                    try
                    {
                        TreeNode trashNode = FindTreeNodeByTag(view.TreeForTest.Nodes, CatalogView.TrashTag);
                        if (trashNode != null)
                            view.TreeForTest.SelectedNode = trashNode;
                        Application.DoEvents();
                        SelectGridRowById(view.GridForTest, targetId);
                        Application.DoEvents();
                        view.RemoveButtonForTest.PerformClick();
                        Application.DoEvents();
                        Check(prefix + " (Admin xóa vĩnh viễn từ thùng rác): bản ghi bị xóa hẳn khỏi DB",
                            loadStatus(targetId) == null,
                            "statusAfter=" + loadStatus(targetId));
                    }
                    finally { host.Close(); }
                }
            }
            finally
            {
                AppSession.Current = prev;
            }
        }

        internal static TreeNode FindTreeNodeByTag(TreeNodeCollection nodes, string tag)
        {
            foreach (TreeNode n in nodes)
            {
                if ((n.Tag as string) == tag)
                    return n;
                TreeNode found = FindTreeNodeByTag(n.Nodes, tag);
                if (found != null)
                    return found;
            }
            return null;
        }

        internal static bool SelectGridRowById(DataGridView grid, string id)
        {
            if (grid == null || string.IsNullOrEmpty(id))
                return false;
            for (int i = 0; i < grid.Rows.Count; i++)
            {
                var drv = grid.Rows[i].DataBoundItem as DataRowView;
                if (drv != null && string.Equals(drv["_id"] as string, id, StringComparison.Ordinal))
                {
                    grid.ClearSelection();
                    grid.CurrentCell = grid.Rows[i].Cells[0];
                    grid.Rows[i].Selected = true;
                    return true;
                }
            }
            return false;
        }
    }
}
