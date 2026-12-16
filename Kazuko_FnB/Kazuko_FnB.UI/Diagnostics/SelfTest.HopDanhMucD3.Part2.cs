using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Controls;
using Kazuko_FnB.UI.Dialogs;

namespace Kazuko_FnB.UI.Diagnostics
{
    /// <summary>
    /// Phần 2 selftest Đợt 3 (docs/specs/danh-muc-hop-thoai/index.md):
    /// cây cha-con thụt cấp + menu chuột phải "Thêm mục con" + luật chặn xóa của Phương thức đặt (DPHUONGTHUCDAT),
    /// phân quyền 6 danh mục (chỉ Xem mở chỉ đọc ở Loại phòng, không kiểm quyền ở Tỉnh thành &amp; Mục đích đặt),
    /// cột ảnh SIMAGEID (trống ở bảng không có ảnh) và đổi bảng màu trực tiếp trên cả 6 hộp thoại.
    /// </summary>
    public static partial class SelfTest
    {
        private static void HopDanhMucD3_BookingMethodHierarchyAndActions(string db, UserSession admin)
        {
            string tag = DbHelper.NewId().Substring(0, 8);
            var repo = new BookingMethodRepository(db);
            string rootA = null, rootB = null, childA1 = null, childA2 = null, grandA1a = null;
            string recycledParent = null, orphanChild = null, bookedMethod = null;
            string bookingId = DbHelper.NewId();

            try
            {
                string err;
                rootA = repo.Save(new BookingMethodRow { Name = "PTD Cha A " + tag }, admin.UserId, out err, null);
                rootB = repo.Save(new BookingMethodRow { Name = "PTD Cha B " + tag }, admin.UserId, out err, null);
                childA1 = repo.Save(new BookingMethodRow { Name = "PTD Con A1 " + tag, ParentId = rootA }, admin.UserId, out err, null);
                childA2 = repo.Save(new BookingMethodRow { Name = "PTD Con A2 " + tag, ParentId = rootA }, admin.UserId, out err, null);
                grandA1a = repo.Save(new BookingMethodRow { Name = "PTD Chau A1a " + tag, ParentId = childA1 }, admin.UserId, out err, null);

                // Tạo nút mồ côi: cha đã chuyển vào thùng rác (STATUS = -30), con vẫn đang dùng (STATUS = 30) -> hiện ở cấp gốc.
                recycledParent = repo.Save(new BookingMethodRow { Name = "PTD Cha Rac " + tag }, admin.UserId, out err, null);
                orphanChild = repo.Save(new BookingMethodRow { Name = "PTD Mo Coi " + tag, ParentId = recycledParent }, admin.UserId, out err, null);
                BookingExec(db, "UPDATE DPHUONGTHUCDAT SET STATUS = -30 WHERE ID = @I", "@I", recycledParent);

                // Ép SORTORDER rõ ràng để kiểm thứ tự cùng cấp: A < B, A1 < A2.
                BookingExec(db, "UPDATE DPHUONGTHUCDAT SET SORTORDER = '0001' WHERE ID = @I", "@I", rootA);
                BookingExec(db, "UPDATE DPHUONGTHUCDAT SET SORTORDER = '0002' WHERE ID = @I", "@I", rootB);
                BookingExec(db, "UPDATE DPHUONGTHUCDAT SET SORTORDER = '0003' WHERE ID = @I", "@I", childA1);
                BookingExec(db, "UPDATE DPHUONGTHUCDAT SET SORTORDER = '0004' WHERE ID = @I", "@I", childA2);
                BookingExec(db, "UPDATE DPHUONGTHUCDAT SET SORTORDER = '0005' WHERE ID = @I", "@I", grandA1a);
                BookingExec(db, "UPDATE DPHUONGTHUCDAT SET SORTORDER = '0006' WHERE ID = @I", "@I", orphanChild);

                bookedMethod = repo.Save(new BookingMethodRow { Name = "PTD Co Phieu " + tag }, admin.UserId, out err, null);
                BookingExec(db,
                    "INSERT INTO TDATHANG (ID, GUID, NAME, NGAY, TENKHACH, DPHUONGTHUCDATID, STATUS, USERCREATEDID) " +
                    "VALUES (@I, @I, @N, @D, @K, @M, 30, 'selftest_hdmd3')",
                    "@I", bookingId, "@N", "DH-D3-" + tag, "@D", DateTime.Today, "@K", "Khách Đ3", "@M", bookedMethod);

                bool orderOk = false, indentOk = false, defaultUnindentedOk = false;
                bool rootAddSubOk = false, childAddMenuOk = false, childAddSubOk = false;
                bool blockRecycleParentOk = false, permDeleteBlockedOk = false, permDeleteAfterUnlinkOk = false;

                using (CatalogHostDialog host = BookingMethodCatalogView.CreateHostDialog(admin, null))
                {
                    var view = (BookingMethodCatalogView)host.ContentViewForTest;
                    view.SuppressPopupForTest = true;
                    ShowDialogOffscreen(host);
                    try
                    {
                        DataGridView g = view.GridForTest;
                        int idxA = RowIndexById(g, rootA);
                        int idxA1 = RowIndexById(g, childA1);
                        int idxA1a = RowIndexById(g, grandA1a);
                        int idxA2 = RowIndexById(g, childA2);
                        int idxB = RowIndexById(g, rootB);
                        int idxOrphan = RowIndexById(g, orphanChild);
                        orderOk = idxA >= 0 && idxA < idxA1 && idxA1 < idxA1a && idxA1a < idxA2 && idxA2 < idxB && idxOrphan >= 0;

                        string txtA = idxA >= 0 ? Convert.ToString(g.Rows[idxA].Cells[1].Value) : "";
                        string txtA1 = idxA1 >= 0 ? Convert.ToString(g.Rows[idxA1].Cells[1].Value) : "";
                        string txtA1a = idxA1a >= 0 ? Convert.ToString(g.Rows[idxA1a].Cells[1].Value) : "";
                        string txtOrphan = idxOrphan >= 0 ? Convert.ToString(g.Rows[idxOrphan].Cells[1].Value) : "";
                        indentOk = txtA == "PTD Cha A " + tag
                            && txtA1 == "    PTD Con A1 " + tag
                            && txtA1a == "        PTD Chau A1a " + tag
                            && txtOrphan == "PTD Mo Coi " + tag;

                        string defA1Name = FindDefaultComboItemText(view.DefaultComboForTest, childA1);
                        string defA1aName = FindDefaultComboItemText(view.DefaultComboForTest, grandA1a);
                        defaultUnindentedOk = defA1Name == "PTD Con A1 " + tag && defA1aName == "PTD Chau A1a " + tag;

                        // Bấm "Thêm mới" -> mở hộp thêm ở gốc.
                        string lastSub = null;
                        view.EditDialogOpenerForTest = dlg =>
                        {
                            lastSub = dlg.SubtitleDisplayForTest;
                            return DialogResult.Cancel;
                        };
                        view.AddButtonForTest.PerformClick();
                        Application.DoEvents();
                        rootAddSubOk = lastSub == "Phương thức đặt (thư mục gốc)";

                        // Chọn A1, mở menu chuột phải -> "Thêm mục con" bật và truyền A1 làm cha; bỏ chọn dòng -> tắt.
                        view.SelectRowByIdForTest(childA1);
                        ToolStripMenuItem addChildItem = view.AddChildMenuItemForTest;
                        bool menuHasItem = addChildItem != null && addChildItem.Text == "Thêm mục con";
                        bool noSelDisabledOk = false;
                        if (menuHasItem)
                        {
                            view.ContextMenuForTest.Show(view.GridForTest, new Point(10, 10));
                            Application.DoEvents();
                            childAddMenuOk = addChildItem.Enabled;
                            lastSub = null;
                            addChildItem.PerformClick();
                            Application.DoEvents();
                            view.ContextMenuForTest.Close();
                            childAddSubOk = lastSub == "Thư mục con của: PTD Con A1 " + tag;

                            view.GridForTest.CurrentCell = null;
                            view.ContextMenuForTest.Show(view.GridForTest, new Point(10, 10));
                            Application.DoEvents();
                            noSelDisabledOk = !addChildItem.Enabled;
                            view.ContextMenuForTest.Close();
                        }
                        childAddMenuOk = childAddMenuOk && noSelDisabledOk;
                        view.EditDialogOpenerForTest = null;

                        // Xóa cha còn con đang dùng -> bị chặn (MoveToRecycle), STATUS giữ 30.
                        view.SelectRowByIdForTest(rootA);
                        view.RemoveButtonForTest.PerformClick();
                        Application.DoEvents();
                        blockRecycleParentOk = ReadRowStatus(db, CatalogKeys.BookingMethod, rootA) == RecycleBin.ActiveStatus
                            && !string.IsNullOrEmpty(view.LastMessageForTest);

                        // Phương thức còn phiếu đặt: MoveToRecycle cho vào thùng rác, xóa vĩnh viễn trong thùng rác bị chặn.
                        view.SelectRowByIdForTest(bookedMethod);
                        view.RemoveButtonForTest.PerformClick();
                        Application.DoEvents();
                        bool movedBooked = ReadRowStatus(db, CatalogKeys.BookingMethod, bookedMethod) == RecycleBin.RecycledStatus;
                        string blkErr = RunTrashPermanentDelete(view, bookedMethod);
                        permDeleteBlockedOk = movedBooked && !string.IsNullOrEmpty(blkErr) && repo.Load(bookedMethod) != null;

                        // Gỡ phiếu đặt rồi xóa vĩnh viễn thành công.
                        SafeDeleteById(db, "TDATHANG", bookingId);
                        string okErr = RunTrashPermanentDelete(view, bookedMethod);
                        permDeleteAfterUnlinkOk = string.IsNullOrEmpty(okErr) && repo.Load(bookedMethod) == null;
                    }
                    finally { host.Close(); }
                }

                // Kiểm tra user không có quyền Thêm không có mục "Thêm mục con".
                var noAddPerms = new FunctionPermissions(false);
                noAddPerms.Add("", BookingText.FunctionName, RoleModes.View);
                var noAddSess = new UserSession { UserId = "u_d3_bm_ro", IsAdmin = false, DatabasePath = db, Permissions = noAddPerms };
                bool noAddNoChildMenu;
                using (var vNoAdd = new BookingMethodCatalogView(noAddSess))
                    noAddNoChildMenu = vNoAdd.AddChildMenuItemForTest == null;

                Check("Hộp danh mục Đ3 (Phương thức đặt - cây cha con & Thêm mục con): thứ tự cha-con, thụt lề IndentLevel, mồ côi ở gốc, mặc định không thụt, menu Thêm mục con",
                    orderOk && indentOk && defaultUnindentedOk && rootAddSubOk && childAddMenuOk && childAddSubOk && noAddNoChildMenu,
                    SingleLine("ord=" + orderOk + ", ind=" + indentOk + ", def=" + defaultUnindentedOk
                        + ", rootAdd=" + rootAddSubOk + ", menu=" + childAddMenuOk + ", childAdd=" + childAddSubOk + ", noAdd=" + noAddNoChildMenu));

                Check("Hộp danh mục Đ3 (Phương thức đặt - luật chặn xóa): chặn chuyển thùng rác khi còn con; chặn xóa vĩnh viễn khi còn phiếu đặt",
                    blockRecycleParentOk && permDeleteBlockedOk && permDeleteAfterUnlinkOk,
                    SingleLine("blkChild=" + blockRecycleParentOk + ", blkBook=" + permDeleteBlockedOk + ", delOk=" + permDeleteAfterUnlinkOk));
            }
            finally
            {
                SafeDeleteById(db, "TDATHANG", bookingId);
                CleanupRecycleRows(db, CatalogKeys.BookingMethod, grandA1a, childA1, childA2, orphanChild, rootA, rootB, recycledParent, bookedMethod);
            }
        }

        private static void HopDanhMucD3_PermissionsThumbsAndTheme(string db, UserSession admin)
        {
            string tag = DbHelper.NewId().Substring(0, 8);
            string imgId = DbHelper.NewId();
            string uImg = null, ptImg = null, prRow = null, rtImg = null, bpRow = null, bmImg = null;
            var unitRepo = new UnitRepository(db);
            var ptRepo = new ProductTypeRepository(db);
            var provRepo = new ProvinceRepository(db);
            var rtRepo = new RoomTypeRepository(db);
            var purpRepo = new BookingPurposeRepository(db);
            var methRepo = new BookingMethodRepository(db);

            try
            {
                BookingExec(db,
                    "INSERT INTO SIMAGE (ID, NAME, IMAGE, STATUS, USERCREATEDID) VALUES (@I, @N, @D, 30, 'selftest_hdmd3')",
                    "@I", imgId, "@N", "Ảnh Đ3 " + tag, "@D", MakeTinyPngBytes());

                string err;
                uImg = unitRepo.Save(new UnitRow { Name = "DVT Anh D3 " + tag, ImageId = imgId }, admin.UserId, out err, null);
                ptImg = ptRepo.Save(new ProductTypeRow { Name = "LMH Anh D3 " + tag, ImageId = imgId }, admin.UserId, out err, null);
                prRow = provRepo.Save(new ProvinceRow { Name = "TT D3 " + tag }, admin.UserId, out err, null);
                rtImg = rtRepo.Save(new RoomTypeRow { Name = "LP Anh D3 " + tag, ImageId = imgId }, admin.UserId, out err, null);
                bpRow = purpRepo.Save(new BookingPurposeRow { Name = "MDD D3 " + tag }, admin.UserId, out err, null);
                bmImg = methRepo.Save(new BookingMethodRow { Name = "PTD Anh D3 " + tag }, admin.UserId, out err, null);
                BookingExec(db, "UPDATE DPHUONGTHUCDAT SET SIMAGEID = @IMG WHERE ID = @I", "@IMG", imgId, "@I", bmImg);

                // 1. Loại phòng chỉ có quyền Xem: ẩn CRUD, khóa mặc định, nhấp đôi mở RoomTypeEditDialog chỉ đọc.
                var rtRoPerms = new FunctionPermissions(false);
                rtRoPerms.Add("", RoomRules.FunctionName, RoleModes.View);
                var rtRoSess = new UserSession { UserId = "u_d3_rt_ro", IsAdmin = false, DatabasePath = db, Permissions = rtRoPerms };
                bool rtRoUiOk = false, rtRoDialogOk = false;
                using (var host = MakeOffscreenHost())
                {
                    var view = new RoomTypeCatalogView(rtRoSess) { Dock = DockStyle.Fill };
                    host.Controls.Add(view);
                    host.Show();
                    Application.DoEvents();
                    try
                    {
                        rtRoUiOk = !view.AddButtonForTest.Visible && !view.EditButtonForTest.Visible
                            && !view.RemoveButtonForTest.Visible && !view.TrashButtonForTest.Visible
                            && !view.DefaultComboForTest.Enabled;
                        view.EditDialogOpenerForTest = dlg =>
                        {
                            ShowDialogOffscreen(dlg);
                            try
                            {
                                Control saveBtn = dlg.AcceptButton as Control;
                                rtRoDialogOk = dlg.HeaderDisplayTitleForTest == "LOẠI PHÒNG - XEM"
                                    && !dlg.NameBoxForTest.Enabled
                                    && (saveBtn == null || !saveBtn.Visible);
                            }
                            finally { dlg.Close(); }
                            return DialogResult.Cancel;
                        };
                        if (view.SelectRowByIdForTest(rtImg) && view.GridForTest.CurrentRow != null)
                            InvokeGridDoubleClick(view.GridForTest, 1, view.GridForTest.CurrentRow.Index);
                    }
                    finally { host.Close(); }
                }

                // 2. ĐVT, LMH, PTĐ chỉ có quyền Xem: ẩn CRUD, nhấp đôi KHÔNG mở hộp sửa (hộp sửa không có chế độ chỉ đọc).
                var prodBookRoPerms = new FunctionPermissions(false);
                prodBookRoPerms.Add("", ProductText.FunctionName, RoleModes.View);
                prodBookRoPerms.Add("", BookingText.FunctionName, RoleModes.View);
                var prodBookRoSess = new UserSession { UserId = "u_d3_pb_ro", IsAdmin = false, DatabasePath = db, Permissions = prodBookRoPerms };
                bool uNoOpen = VerifyViewOnlyDoesNotOpenEdit(new UnitCatalogView(prodBookRoSess), uImg, (v, mark) => { v.EditDialogOpenerForTest = d => { mark(); return DialogResult.Cancel; }; });
                bool ptNoOpen = VerifyViewOnlyDoesNotOpenEdit(new ProductTypeCatalogView(prodBookRoSess), ptImg, (v, mark) => { v.EditDialogOpenerForTest = d => { mark(); return DialogResult.Cancel; }; });
                bool bmNoOpen = VerifyViewOnlyDoesNotOpenEdit(new BookingMethodCatalogView(prodBookRoSess), bmImg, (v, mark) => { v.EditDialogOpenerForTest = d => { mark(); return DialogResult.Cancel; }; });

                // 3. Tỉnh thành & Mục đích đặt KHÔNG kiểm quyền (user không có quyền nào vẫn dùng đủ 5 nút + mặc định).
                var emptySess = new UserSession
                {
                    UserId = "u_d3_noperms",
                    IsAdmin = false,
                    DatabasePath = db,
                    Permissions = new FunctionPermissions(false)
                };
                bool provOpenOk = VerifyNoPermissionCheck(new ProvinceCatalogView(emptySess));
                bool purpOpenOk = VerifyNoPermissionCheck(new BookingPurposeCatalogView(emptySess));

                Check("Hộp danh mục Đ3 - phân quyền: Loại phòng chỉ Xem mở chỉ đọc; ĐVT/LMH/PTĐ chỉ Xem khóa sửa; Tỉnh thành & Mục đích đặt không kiểm quyền",
                    rtRoUiOk && rtRoDialogOk && uNoOpen && ptNoOpen && bmNoOpen && provOpenOk && purpOpenOk,
                    SingleLine("rtRo=" + rtRoUiOk + "/" + rtRoDialogOk + ", noOpen=" + uNoOpen + "/" + ptNoOpen + "/" + bmNoOpen
                        + ", noPerm=" + provOpenOk + "/" + purpOpenOk));

                // 4. Cột ảnh (có ảnh với 4 bảng có SIMAGEID, ô ảnh trống với Tỉnh thành & Mục đích đặt) và đổi bảng màu trực tiếp trên cả 6 hộp.
                var themes = new List<ThemeTokens>(BuiltInThemes.All());
                ThemeTokens tA = themes[0];
                ThemeTokens tB = themes.Count > 1 ? themes[1] : themes[0];
                ThemeManager.Apply(tA);
                using (CatalogHostDialog hU = UnitCatalogView.CreateHostDialog(admin, null))
                using (CatalogHostDialog hPt = ProductTypeCatalogView.CreateHostDialog(admin, null))
                using (CatalogHostDialog hPr = ProvinceCatalogView.CreateHostDialog(admin, null))
                using (CatalogHostDialog hRt = RoomTypeCatalogView.CreateHostDialog(admin, null))
                using (CatalogHostDialog hBp = BookingPurposeCatalogView.CreateHostDialog(admin, null))
                using (CatalogHostDialog hBm = BookingMethodCatalogView.CreateHostDialog(admin, null))
                {
                    CatalogHostDialog[] hosts = { hU, hPt, hPr, hRt, hBp, hBm };
                    foreach (CatalogHostDialog h in hosts)
                        ShowDialogOffscreen(h);
                    try
                    {
                        bool uThumb = GridRowHasThumbnail(((SimpleCatalogView)hU.ContentViewForTest).GridForTest, uImg);
                        bool ptThumb = GridRowHasThumbnail(((SimpleCatalogView)hPt.ContentViewForTest).GridForTest, ptImg);
                        bool rtThumb = GridRowHasThumbnail(((SimpleCatalogView)hRt.ContentViewForTest).GridForTest, rtImg);
                        bool bmThumb = GridRowHasThumbnail(((SimpleCatalogView)hBm.ContentViewForTest).GridForTest, bmImg);
                        bool prEmpty = !GridRowHasThumbnail(((SimpleCatalogView)hPr.ContentViewForTest).GridForTest, prRow);
                        bool bpEmpty = !GridRowHasThumbnail(((SimpleCatalogView)hBp.ContentViewForTest).GridForTest, bpRow);

                        ThemeManager.Apply(tB);
                        Application.DoEvents();
                        bool themeAllOk = true;
                        var failedThemes = new List<string>();
                        string[] names = { "DVT", "LMH", "TT", "LP", "MDD", "PTD" };
                        for (int i = 0; i < hosts.Length; i++)
                        {
                            if (!CheckSimpleCatalogHostTheme(hosts[i], tB))
                            {
                                themeAllOk = false;
                                failedThemes.Add(names[i]);
                            }
                        }

                        Check("Hộp danh mục Đ3 - cột ảnh SIMAGEID & đổi bảng màu trực tiếp: 4 bảng có ảnh hiện thumbnail, 2 bảng không ảnh ô trống, cả 6 đổi đúng ThemeTokens",
                            uThumb && ptThumb && rtThumb && bmThumb && prEmpty && bpEmpty && themeAllOk,
                            SingleLine("img=" + uThumb + "/" + ptThumb + "/" + rtThumb + "/" + bmThumb
                                + ", empty=" + prEmpty + "/" + bpEmpty + ", theme=" + themeAllOk
                                + (failedThemes.Count > 0 ? " fail=" + string.Join(",", failedThemes.ToArray()) : "")));
                    }
                    finally
                    {
                        foreach (CatalogHostDialog h in hosts)
                            h.Close();
                    }
                }
            }
            finally
            {
                CleanupRecycleRows(db, UnitText.TableName, uImg);
                CleanupRecycleRows(db, ProductTypeText.TableName, ptImg);
                CleanupRecycleRows(db, CatalogKeys.Province, prRow);
                CleanupRecycleRows(db, CatalogKeys.RoomType, rtImg);
                CleanupRecycleRows(db, CatalogKeys.BookingPurpose, bpRow);
                CleanupRecycleRows(db, CatalogKeys.BookingMethod, bmImg);
                SafeDeleteById(db, "SIMAGE", imgId);
            }
        }

        private static bool VerifyViewOnlyDoesNotOpenEdit<TView>(TView view, string targetId, Action<TView, Action> wireOpener)
            where TView : SimpleCatalogView
        {
            using (var host = MakeOffscreenHost())
            {
                view.Dock = DockStyle.Fill;
                host.Controls.Add(view);
                host.Show();
                Application.DoEvents();
                try
                {
                    bool hidden = !view.AddButtonForTest.Visible && !view.EditButtonForTest.Visible
                        && !view.RemoveButtonForTest.Visible && !view.TrashButtonForTest.Visible
                        && !view.DefaultComboForTest.Enabled;
                    bool hasViewDetailMenu = false;
                    foreach (ToolStripItem mi in view.ContextMenuForTest.Items)
                        if (mi.Text == "Xem chi tiết")
                            hasViewDetailMenu = true;
                    bool opened = false;
                    if (wireOpener != null)
                        wireOpener(view, delegate { opened = true; });
                    if (view.SelectRowByIdForTest(targetId) && view.GridForTest.CurrentRow != null)
                        InvokeGridDoubleClick(view.GridForTest, 1, view.GridForTest.CurrentRow.Index);
                    return hidden && !hasViewDetailMenu && !opened;
                }
                finally { host.Close(); }
            }
        }

        private static bool VerifyNoPermissionCheck(SimpleCatalogView view)
        {
            using (var host = MakeOffscreenHost())
            {
                view.Dock = DockStyle.Fill;
                host.Controls.Add(view);
                host.Show();
                Application.DoEvents();
                try
                {
                    return view.AddButtonForTest.Visible && view.EditButtonForTest.Visible
                        && view.RemoveButtonForTest.Visible && view.TrashButtonForTest.Visible
                        && view.DefaultComboForTest.Enabled;
                }
                finally { host.Close(); }
            }
        }

        private static int RowIndexById(DataGridView grid, string id)
        {
            if (grid == null || string.IsNullOrEmpty(id))
                return -1;
            for (int i = 0; i < grid.Rows.Count; i++)
                if (string.Equals(grid.Rows[i].Tag as string, id, StringComparison.Ordinal))
                    return i;
            return -1;
        }

        private static string FindDefaultComboItemText(ComboBox combo, string id)
        {
            foreach (object obj in combo.Items)
            {
                var li = obj as LookupItem;
                if (li != null && string.Equals(li.Id, id, StringComparison.Ordinal))
                    return li.Name;
            }
            return null;
        }

        private static string RunTrashPermanentDelete(SimpleCatalogView view, string targetId)
        {
            using (RecycleBinDialog trash = view.CreateTrashDialogForTest())
            {
                trash.SuppressConfirmForTest = true;
                ShowDialogOffscreen(trash);
                try
                {
                    foreach (DataGridViewRow r in trash.GridForTest.Rows)
                    {
                        if (string.Equals(r.Tag as string, targetId, StringComparison.Ordinal))
                        {
                            trash.GridForTest.CurrentCell = r.Cells[0];
                            break;
                        }
                    }
                    trash.DeleteButtonForTest.PerformClick();
                    Application.DoEvents();
                    return trash.LastErrorForTest;
                }
                finally { trash.Close(); }
            }
        }
    }
}
