using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.UI.Controls;
using Kazuko_FnB.UI.Dialogs;

namespace Kazuko_FnB.UI.Diagnostics
{
    public static partial class SelfTest
    {
        // ------------------------------------------------------------------ AC1 + AC3: UI 7 màn CatalogView

        private static void RecycleGroup6AllCatalogUiTests(string db, UserSession admin)
        {
            string tag = DbHelper.NewId().Substring(0, 8);
            var catRepo = new CatalogRepository(db);

            // 1. Danh mục mặt hàng (DNHOMMATHANG)
            var pgRepo = new ProductGroupRepository(db);
            string pgErr;
            VerifyCatalogGroupTrashUi(db, admin,
                catRepo.FindIdByTable("DMATHANG"), "Danh mục mặt hàng", ProductText.FunctionName,
                "DNHOMMATHANG", "Nhóm mặt hàng", "Chuyển nhóm mặt hàng vào thùng rác: ",
                () => pgRepo.Save(new ProductGroupRow { Name = "NMH UI " + tag + " " + DbHelper.NewId().Substring(0, 4) }, "selftest_tr6", out pgErr),
                id => pgRepo.Restore(id, "selftest_tr6"));

            // 2. Danh mục bàn khu vực (DKHUVUC)
            var areaRepo = new AreaRepository(db);
            VerifyCatalogGroupTrashUi(db, admin,
                catRepo.FindIdByTable("DBAN"), "Danh mục bàn khu vực", RoomRules.FunctionName,
                "DKHUVUC", "Khu vực", "Chuyển khu vực vào thùng rác: ",
                () => areaRepo.Save(new AreaRow { Name = "KV UI " + tag + " " + DbHelper.NewId().Substring(0, 4) }, null, null, null, "selftest_tr6").SavedId,
                id => areaRepo.Restore(id, "selftest_tr6"));

            // 3. Khách hàng (DNHOMKHACHHANG)
            var cgRepo = new CustomerGroupRepository(db);
            VerifyCatalogGroupTrashUi(db, admin,
                catRepo.FindIdByTable("DKHACHHANG"), "Danh mục khách hàng", CustomerText.FunctionName,
                "DNHOMKHACHHANG", "Nhóm khách hàng", "Chuyển nhóm khách hàng vào thùng rác: ",
                () => cgRepo.Save(new CustomerGroupRow { Name = "NKH UI " + tag + " " + DbHelper.NewId().Substring(0, 4) }, "selftest_tr6").SavedId,
                id => cgRepo.Restore(id, "selftest_tr6"));

            // 4. Nhà cung cấp (DNHOMNHACUNGCAP)
            var sgSvc = new SupplierGroupService(admin);
            VerifyCatalogGroupTrashUi(db, admin,
                catRepo.FindIdByTable("DNHACUNGCAP"), "Danh mục nhà cung cấp", SupplierText.FunctionName,
                "DNHOMNHACUNGCAP", "Nhóm nhà cung cấp", "Chuyển nhóm nhà cung cấp vào thùng rác: ",
                () => sgSvc.Save(new SupplierGroupRow { Name = "NNCC UI " + tag + " " + DbHelper.NewId().Substring(0, 4) }).SavedId,
                id => sgSvc.Restore(id));

            // 5. Voucher (DNHOMVOUCHER)
            var vgSvc = new GiftVoucherGroupService(admin);
            VerifyCatalogGroupTrashUi(db, admin,
                catRepo.FindIdByTable("DVOUCHER"), "Danh mục voucher", GiftVoucherText.FunctionName,
                "DNHOMVOUCHER", "Nhóm voucher", "Chuyển nhóm voucher vào thùng rác: ",
                () => vgSvc.Save(new GiftVoucherGroupRow { Name = "NVC UI " + tag + " " + DbHelper.NewId().Substring(0, 4) }).SavedId,
                id => vgSvc.Restore(id));

            // 6. Thẻ trả trước (DNHOMTHETRATRUOC)
            var pcgSvc = new PrepaidCardGroupService(admin);
            VerifyCatalogGroupTrashUi(db, admin,
                catRepo.FindIdByTable("DTHETRATRUOC"), "Danh mục thẻ trả trước", PrepaidCardText.FunctionName,
                "DNHOMTHETRATRUOC", "Nhóm thẻ trả trước", "Chuyển nhóm thẻ trả trước vào thùng rác: ",
                () => pcgSvc.Save(new PrepaidCardGroupRow { Name = "NTTT UI " + tag + " " + DbHelper.NewId().Substring(0, 4) }).SavedId,
                id => pcgSvc.Restore(id));

            // 7. Mật khẩu wifi (DNHOMWIFI)
            var wgSvc = new WifiGroupService(admin);
            VerifyCatalogGroupTrashUi(db, admin,
                catRepo.FindIdByTable("DMATKHAUWIFI"), "Danh mục mật khẩu wifi", WifiPasswordText.FunctionName,
                "DNHOMWIFI", "Nhóm wifi", "Chuyển nhóm wifi vào thùng rác: ",
                () => wgSvc.Save(new WifiGroupRow { Name = "NWF UI " + tag + " " + DbHelper.NewId().Substring(0, 4) }).SavedId,
                id => wgSvc.Restore(id));
        }

        private static void VerifyCatalogGroupTrashUi(
            string db,
            UserSession admin,
            string tableDescId,
            string title,
            string functionName,
            string groupTable,
            string catalogName,
            string expectedAuditPrefix,
            Func<string> createGroup,
            Func<string, string> restoreGroup)
        {
            string moveId = null, permId = null;
            UserSession prev = AppSession.Current;
            try
            {
                AppSession.Current = admin;
                moveId = createGroup();
                permId = createGroup();
                if (string.IsNullOrEmpty(tableDescId) || string.IsNullOrEmpty(moveId) || string.IsNullOrEmpty(permId))
                {
                    Check("Thùng rác Nhóm 6 AC1 (" + catalogName + "): tạo dữ liệu mẫu UI", false, "tableDescId=" + tableDescId);
                    return;
                }

                // (1) Admin UI: menu cây có "Thùng rác" bật kể cả khi chọn nút TrashTag; xóa nhóm -> -30, mất khỏi cây;
                //     mở RecycleBinDialog đúng mô tả và thấy nhóm; khôi phục về 30.
                using (var host = MakeOffscreenHost())
                {
                    var view = new CatalogView(db, tableDescId, title)
                    {
                        Dock = DockStyle.Fill,
                        SuppressTrashConfirmForTest = true
                    };
                    host.Controls.Add(view);
                    host.Show();
                    Application.DoEvents();
                    try
                    {
                        TreeView tree = view.TreeForTest;
                        TreeNode trashNode = FindTreeNodeByTag(tree.Nodes, CatalogView.TrashTag);
                        if (trashNode != null)
                            tree.SelectedNode = trashNode;
                        Application.DoEvents();

                        ThemedContextMenu menu = view.ActiveGroupTreeMenuForTest;
                        menu.Show(tree, new Point(10, 10));
                        Application.DoEvents();
                        ToolStripMenuItem miTrash = FindMenuItem(menu, RecycleText.TrashNodeTitle);
                        bool trashMenuOnTrashNode = miTrash != null && miTrash.Enabled;
                        menu.Close();
                        Application.DoEvents();

                        // Chọn nhóm trống rồi bấm nút Xóa thanh cây -> STATUS = -30, mất khỏi cây.
                        TreeNode moveNode = FindTreeNodeByTag(tree.Nodes, moveId);
                        if (moveNode != null)
                            tree.SelectedNode = moveNode;
                        Application.DoEvents();
                        view.GroupDeleteButtonForTest.PerformClick();
                        Application.DoEvents();

                        int? stMoved = ReadRowStatus(db, groupTable, moveId);
                        bool goneFromTree = FindTreeNodeByTag(tree.Nodes, moveId) == null;
                        string audit = ReadLatestAuditNote(db, moveId);

                        string expectedSub = "Dữ liệu " + catalogName + " bị xóa hoặc không dùng tới.";
                        bool admSub, admRow, admRes, admDel;
                        InspectGroupRecycleDialog(view.CreateGroupTrashDialogForTest(), moveId, expectedSub,
                            out admSub, out admRow, out admRes, out admDel);

                        string resErr = restoreGroup(moveId);
                        int? stRestored = ReadRowStatus(db, groupTable, moveId);

                        Check("Thùng rác Nhóm 6 AC1 (" + catalogName + "): menu cây có 'Thùng rác' (bật ở TrashTag), xóa → -30 & mất cây, hộp đúng tên, khôi phục → 30",
                            trashMenuOnTrashNode && moveNode != null && stMoved == RecycleBin.RecycledStatus && goneFromTree
                            && audit != null && audit.StartsWith(expectedAuditPrefix, StringComparison.Ordinal)
                            && admSub && admRow && admRes && admDel
                            && resErr == null && stRestored == RecycleBin.ActiveStatus,
                            SingleLine("menu=" + trashMenuOnTrashNode + ", st=" + stMoved + ", gone=" + goneFromTree
                                + ", dlg=" + admSub + "/" + admRow + "/" + admRes + "/" + admDel + ", res=" + stRestored));

                        // AC3 Admin: Shift+Delete trên cây -> xóa vĩnh viễn.
                        TreeNode permNode = FindTreeNodeByTag(tree.Nodes, permId);
                        if (permNode != null)
                            tree.SelectedNode = permNode;
                        FocusControlReal(host, tree);
                        Application.DoEvents();
                        bool shiftHandled = view.ProcessTreeKeyForTest(Keys.Shift | Keys.Delete);
                        Application.DoEvents();
                        int? stAfterAdminShift = ReadRowStatus(db, groupTable, permId);
                        if (stAfterAdminShift == null)
                            permId = null;

                        Check("Thùng rác Nhóm 6 AC3 Admin (" + catalogName + "): Shift+Delete trên cây xóa vĩnh viễn",
                            permNode != null && shiftHandled && stAfterAdminShift == null,
                            "handled=" + shiftHandled + ", st=" + stAfterAdminShift);
                    }
                    finally { host.Close(); }
                }

                // (2) Không phải quản trị (có quyền Remove): Shift+Delete bị chặn; RecycleBinDialog ẩn Xóa vĩnh viễn;
                //     user không có quyền Remove thì mục "Thùng rác" trên menu cây bị tắt.
                var staffPerms = new FunctionPermissions(false);
                staffPerms.Add("", functionName, RoleModes.View | RoleModes.Remove);
                AppSession.Current = new UserSession
                {
                    UserId = "u_staff_g6",
                    UserName = "u_staff_g6",
                    DisplayName = "Staff G6",
                    IsAdmin = false,
                    DatabasePath = db,
                    Permissions = staffPerms
                };
                using (var host = MakeOffscreenHost())
                {
                    var view = new CatalogView(db, tableDescId, title)
                    {
                        Dock = DockStyle.Fill,
                        SuppressTrashConfirmForTest = true
                    };
                    host.Controls.Add(view);
                    host.Show();
                    Application.DoEvents();
                    try
                    {
                        TreeView tree = view.TreeForTest;
                        TreeNode node = FindTreeNodeByTag(tree.Nodes, moveId);
                        if (node != null)
                            tree.SelectedNode = node;
                        FocusControlReal(host, tree);
                        Application.DoEvents();
                        view.ProcessTreeKeyForTest(Keys.Shift | Keys.Delete);
                        Application.DoEvents();
                        int? stStaff = ReadRowStatus(db, groupTable, moveId);
                        bool staffBlocked = stStaff == RecycleBin.ActiveStatus
                            && view.LastGroupTrashMessageForTest == RecycleText.PermanentDeleteAdminOnly;

                        bool stfSub, stfRow, stfRes, stfDel;
                        InspectGroupRecycleDialog(view.CreateGroupTrashDialogForTest(), moveId,
                            "Dữ liệu " + catalogName + " bị xóa hoặc không dùng tới.",
                            out stfSub, out stfRow, out stfRes, out stfDel);

                        Check("Thùng rác Nhóm 6 AC3 không phải quản trị (" + catalogName + "): Shift+Delete bị chặn (giữ 30), hộp Thùng rác ẩn Xóa vĩnh viễn",
                            node != null && staffBlocked && stfSub && stfRes && !stfDel,
                            SingleLine("st=" + stStaff + ", msg=" + (view.LastGroupTrashMessageForTest ?? "null") + ", stf=" + stfRes + "/" + stfDel));
                    }
                    finally { host.Close(); }
                }

                // Không có quyền Xóa -> mục "Thùng rác" trên menu cây bị tắt.
                var viewOnlyPerms = new FunctionPermissions(false);
                viewOnlyPerms.Add("", functionName, RoleModes.View);
                AppSession.Current = new UserSession
                {
                    UserId = "u_view_g6",
                    UserName = "u_view_g6",
                    DisplayName = "Viewer G6",
                    IsAdmin = false,
                    DatabasePath = db,
                    Permissions = viewOnlyPerms
                };
                using (var host = MakeOffscreenHost())
                {
                    var view = new CatalogView(db, tableDescId, title) { Dock = DockStyle.Fill };
                    host.Controls.Add(view);
                    host.Show();
                    Application.DoEvents();
                    try
                    {
                        ThemedContextMenu menu = view.ActiveGroupTreeMenuForTest;
                        menu.Show(view.TreeForTest, new Point(10, 10));
                        Application.DoEvents();
                        ToolStripMenuItem miTrash = FindMenuItem(menu, RecycleText.TrashNodeTitle);
                        bool disabledNoRemove = miTrash != null && !miTrash.Enabled;
                        menu.Close();
                        Application.DoEvents();
                        Check("Thùng rác Nhóm 6 §3 quyền (" + catalogName + "): không có quyền Xóa thì mục 'Thùng rác' trên menu cây bị mờ",
                            disabledNoRemove, "found=" + (miTrash != null) + ", enabled=" + (miTrash != null && miTrash.Enabled));
                    }
                    finally { host.Close(); }
                }
            }
            finally
            {
                AppSession.Current = prev;
                CleanupRecycleRows(db, groupTable, permId, moveId);
            }
        }

        // ------------------------------------------------------------------ Cây nhóm SDDV (PickerMenu) & AreaEditDialog

        private static void RecycleGroup6PickerMenuAndAreaDialogTests(string db, UserSession admin)
        {
            var pgRepo = new ProductGroupRepository(db);
            var prodRepo = new ProductRepository(db);
            var areaRepo = new AreaRepository(db);
            List<LookupItem> units = new FormRepository(db).LoadAll("DDONVITINH");
            string tag = DbHelper.NewId().Substring(0, 8);
            string emptyGrpId = null, busyGrpId = null, prodId = null, areaId = null;

            try
            {
                string err;
                emptyGrpId = pgRepo.Save(new ProductGroupRow { Name = "NMH Picker Trống " + tag }, "selftest_tr6", out err);
                busyGrpId = pgRepo.Save(new ProductGroupRow { Name = "NMH Picker Có Món " + tag }, "selftest_tr6", out err);
                if (units.Count > 0)
                {
                    prodId = SaveSampleSaleProduct(
                        prodRepo, "Món Picker G6 " + tag, "PKG6" + tag, busyGrpId, units[0].Id,
                        new ProductSaveOptions { CodeRequired = false, AllowDuplicateName = false });
                }

                // Cây nhóm SDDV: "Xóa" chuyển thùng rác (-30), menu có "Thùng rác", nhóm còn món bị chặn.
                using (var host = MakeOffscreenHost())
                {
                    var view = new ServiceOrderView(admin) { Dock = DockStyle.Fill, SuppressPopup = true };
                    host.Controls.Add(view);
                    host.Show();
                    Application.DoEvents();
                    try
                    {
                        view.MenuPickerForTest.SelectGroup(emptyGrpId);
                        Application.DoEvents();
                        ContextMenuStrip menu = view.GroupMenuForTest;
                        menu.Show(view.MenuPickerForTest.GroupTree, new Point(10, 10));
                        Application.DoEvents();
                        ToolStripMenuItem miDel = FindMenuItem(menu, "Xóa");
                        ToolStripMenuItem miTrash = FindMenuItem(menu, RecycleText.TrashNodeTitle);
                        bool hasItems = miDel != null && miDel.Enabled && miTrash != null && miTrash.Enabled;
                        menu.Close();
                        Application.DoEvents();

                        if (miDel != null)
                            miDel.PerformClick();
                        Application.DoEvents();

                        int? stEmpty = ReadRowStatus(db, "DNHOMMATHANG", emptyGrpId);
                        bool gonePicker = FindTreeNodeByTag(view.MenuPickerForTest.GroupTree.Nodes, emptyGrpId) == null;
                        string audit = ReadLatestAuditNote(db, emptyGrpId);
                        bool subOk, rowOk, resOk, delOk;
                        InspectGroupRecycleDialog(view.CreatePickerGroupTrashDialogForTest(), emptyGrpId,
                            "Dữ liệu Nhóm mặt hàng bị xóa hoặc không dùng tới.",
                            out subOk, out rowOk, out resOk, out delOk);

                        // Nhóm còn món -> bị chặn, giữ STATUS=30.
                        view.MenuPickerForTest.SelectGroup(busyGrpId);
                        Application.DoEvents();
                        if (miDel != null)
                            miDel.PerformClick();
                        Application.DoEvents();
                        int? stBusy = ReadRowStatus(db, "DNHOMMATHANG", busyGrpId);

                        Check("Thùng rác Nhóm 6 §3 (cây nhóm menu chọn món SDDV): 'Xóa' chuyển -30 & lưu vết, có 'Thùng rác' đúng tên, nhóm còn món bị chặn",
                            hasItems && stEmpty == RecycleBin.RecycledStatus && gonePicker
                            && audit == "Chuyển nhóm mặt hàng vào thùng rác: NMH Picker Trống " + tag
                            && subOk && rowOk && resOk && delOk
                            && stBusy == RecycleBin.ActiveStatus && !string.IsNullOrEmpty(view.LastWarningForTest),
                            SingleLine("st=" + stEmpty + ", gone=" + gonePicker + ", busy=" + stBusy + ", warn=" + (view.LastWarningForTest ?? "null")));
                    }
                    finally { host.Close(); }
                }

                // AreaEditDialog: nút Xóa chuyển khu vực vào thùng rác (-30, không xóa cứng).
                areaId = areaRepo.Save(new AreaRow { Name = "KV Dialog G6 " + tag }, null, null, null, "selftest_tr6").SavedId;
                using (var dlg = new AreaEditDialog(admin, areaId, new List<string> { areaId }) { SuppressPopup = true })
                {
                    ShowDialogOffscreen(dlg);
                    try
                    {
                        FlatButton btnDel = FindButtonByText(dlg, "Xóa");
                        if (btnDel != null)
                            btnDel.PerformClick();
                        Application.DoEvents();
                    }
                    finally { if (!dlg.IsDisposed) dlg.Close(); }
                }
                int? stAreaDlg = ReadRowStatus(db, "DKHUVUC", areaId);
                string areaDlgAudit = ReadLatestAuditNote(db, areaId);
                Check("Thùng rác Nhóm 6 (AreaEditDialog nút Xóa): chuyển khu vực sang STATUS=-30 và ghi lưu vết thùng rác",
                    stAreaDlg == RecycleBin.RecycledStatus
                    && areaDlgAudit == "Chuyển khu vực vào thùng rác: KV Dialog G6 " + tag,
                    SingleLine("st=" + stAreaDlg + ", note=" + (areaDlgAudit ?? "null")));
            }
            finally
            {
                CleanupRecycleRows(db, "DMATHANG", prodId);
                CleanupRecycleRows(db, "DNHOMMATHANG", emptyGrpId, busyGrpId);
                CleanupRecycleRows(db, "DKHUVUC", areaId);
            }
        }

        private static void InspectGroupRecycleDialog(
            RecycleBinDialog dlg,
            string targetId,
            string expectedSubtitle,
            out bool subtitleMatches,
            out bool hasTarget,
            out bool restoreVisible,
            out bool deleteVisible)
        {
            subtitleMatches = hasTarget = restoreVisible = deleteVisible = false;
            using (dlg)
            {
                ShowDialogOffscreen(dlg);
                try
                {
                    subtitleMatches = HasLabelWithText(dlg, expectedSubtitle);
                    hasTarget = HasTaggedRow(dlg.GridForTest, targetId);
                    FlatButton btnRestore = FindButtonByText(dlg, RecycleText.RestoreMenu);
                    FlatButton btnDelete = FindButtonByText(dlg, RecycleText.PermanentDeleteMenu);
                    restoreVisible = btnRestore != null && btnRestore.Visible;
                    deleteVisible = btnDelete != null && btnDelete.Visible;
                }
                finally { if (!dlg.IsDisposed) dlg.Close(); }
            }
        }

        private static bool HasLabelWithText(Control root, string text)
        {
            foreach (Control c in root.Controls)
            {
                var lbl = c as Label;
                if (lbl != null && lbl.Text == text)
                    return true;
                if (HasLabelWithText(c, text))
                    return true;
            }
            return false;
        }
    }
}
