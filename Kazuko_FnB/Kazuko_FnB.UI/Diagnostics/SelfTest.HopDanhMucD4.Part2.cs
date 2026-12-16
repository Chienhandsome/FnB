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
    /// Phần 2 selftest Đợt 4 (docs/specs/danh-muc-hop-thoai/index.md):
    /// cây cha-con thụt cấp + mồ côi + mặc định không thụt + menu "Thêm mục con" + lắng nghe Saved khi đóng Cancel,
    /// phân quyền chỉ Xem (5 bảng mở chỉ đọc, 2 bảng không mở), luật chặn xóa, cột ảnh SIMAGEID và đổi bảng màu trực tiếp.
    /// </summary>
    public static partial class SelfTest
    {
        private static void HopDanhMucD4_HierarchyAndSaveEvents(string db, UserSession admin)
        {
            string tag = DbHelper.NewId().Substring(0, 8);
            var cgRepo = new CustomerGroupRepository(db);
            var sgSvc = new SupplierGroupService(admin);
            string rootA = null, rootB = null, childA1 = null, childA2 = null, grandA1a = null;
            string recParent = null, orphanChild = null, addedChildId = null, savedCancelId = null;

            try
            {
                rootA = cgRepo.Save(new CustomerGroupRow { Name = "NKH Cha A " + tag }, admin.UserId).SavedId;
                rootB = cgRepo.Save(new CustomerGroupRow { Name = "NKH Cha B " + tag }, admin.UserId).SavedId;
                childA1 = cgRepo.Save(new CustomerGroupRow { Name = "NKH Con A1 " + tag, ParentId = rootA }, admin.UserId).SavedId;
                childA2 = cgRepo.Save(new CustomerGroupRow { Name = "NKH Con A2 " + tag, ParentId = rootA }, admin.UserId).SavedId;
                grandA1a = cgRepo.Save(new CustomerGroupRow { Name = "NKH Chau A1a " + tag, ParentId = childA1 }, admin.UserId).SavedId;
                recParent = cgRepo.Save(new CustomerGroupRow { Name = "NKH Cha Rac " + tag }, admin.UserId).SavedId;
                orphanChild = cgRepo.Save(new CustomerGroupRow { Name = "NKH Mo Coi " + tag, ParentId = recParent }, admin.UserId).SavedId;
                BookingExec(db, "UPDATE DNHOMKHACHHANG SET STATUS = -30 WHERE ID = @I", "@I", recParent);

                BookingExec(db, "UPDATE DNHOMKHACHHANG SET SORTORDER = '0001' WHERE ID = @I", "@I", rootA);
                BookingExec(db, "UPDATE DNHOMKHACHHANG SET SORTORDER = '0002' WHERE ID = @I", "@I", rootB);
                BookingExec(db, "UPDATE DNHOMKHACHHANG SET SORTORDER = '0003' WHERE ID = @I", "@I", childA1);
                BookingExec(db, "UPDATE DNHOMKHACHHANG SET SORTORDER = '0004' WHERE ID = @I", "@I", childA2);
                BookingExec(db, "UPDATE DNHOMKHACHHANG SET SORTORDER = '0005' WHERE ID = @I", "@I", grandA1a);
                BookingExec(db, "UPDATE DNHOMKHACHHANG SET SORTORDER = '0006' WHERE ID = @I", "@I", orphanChild);

                bool orderOk = false, indentOk = false, defUnindentedOk = false;
                bool addChildMenuOk = false, addChildSavedCancelOk = false, savedCancelRefreshOk = false;

                using (CatalogHostDialog host = CustomerGroupCatalogView.CreateHostDialog(admin, null))
                {
                    var view = (CustomerGroupCatalogView)host.ContentViewForTest;
                    view.SuppressPopupForTest = true;
                    ShowDialogOffscreen(host);
                    try
                    {
                        DataGridView g = view.GridForTest;
                        int iA = RowIndexById(g, rootA);
                        int iA1 = RowIndexById(g, childA1);
                        int iA1a = RowIndexById(g, grandA1a);
                        int iA2 = RowIndexById(g, childA2);
                        int iB = RowIndexById(g, rootB);
                        int iOrph = RowIndexById(g, orphanChild);
                        orderOk = iA >= 0 && iA < iA1 && iA1 < iA1a && iA1a < iA2 && iA2 < iB && iOrph >= 0;

                        indentOk = Convert.ToString(g.Rows[iA].Cells[1].Value) == "NKH Cha A " + tag
                            && Convert.ToString(g.Rows[iA1].Cells[1].Value) == "    NKH Con A1 " + tag
                            && Convert.ToString(g.Rows[iA1a].Cells[1].Value) == "        NKH Chau A1a " + tag
                            && Convert.ToString(g.Rows[iOrph].Cells[1].Value) == "NKH Mo Coi " + tag;

                        defUnindentedOk = FindDefaultComboItemText(view.DefaultComboForTest, childA1) == "NKH Con A1 " + tag
                            && FindDefaultComboItemText(view.DefaultComboForTest, grandA1a) == "NKH Chau A1a " + tag;

                        // Menu chuột phải "Thêm mục con": bật khi chọn dòng, tắt khi bỏ chọn; bấm Lưu (Saved) rồi đóng Cancel vẫn làm mới lưới và tạo con đúng PARENTID.
                        view.SelectRowByIdForTest(childA1);
                        ToolStripMenuItem addChildItem = view.AddChildMenuItemForTest;
                        bool hasItem = addChildItem != null && addChildItem.Text == "Thêm mục con";
                        bool enabledOnSel = false, disabledOnNone = false;
                        if (hasItem)
                        {
                            view.EditDialogOpenerForTest = dlg =>
                            {
                                dlg.SuppressPopup = true;
                                dlg.NameBoxForTest.Text = "NKH Con Moi " + tag;
                                dlg.DoSave();
                                addedChildId = dlg.SavedId;
                                return DialogResult.Cancel;
                            };
                            view.ContextMenuForTest.Show(view.GridForTest, new Point(10, 10));
                            Application.DoEvents();
                            enabledOnSel = addChildItem.Enabled;
                            addChildItem.PerformClick();
                            Application.DoEvents();
                            view.ContextMenuForTest.Close();

                            CustomerGroupRow createdChild = string.IsNullOrEmpty(addedChildId) ? null : cgRepo.Load(addedChildId);
                            int iNewChild = RowIndexById(view.GridForTest, addedChildId);
                            addChildSavedCancelOk = createdChild != null
                                && createdChild.ParentId == childA1
                                && iNewChild >= 0
                                && Convert.ToString(view.GridForTest.Rows[iNewChild].Cells[1].Value) == "        NKH Con Moi " + tag;

                            view.GridForTest.CurrentCell = null;
                            view.ContextMenuForTest.Show(view.GridForTest, new Point(10, 10));
                            Application.DoEvents();
                            disabledOnNone = !addChildItem.Enabled;
                            view.ContextMenuForTest.Close();
                        }
                        addChildMenuOk = hasItem && enabledOnSel && disabledOnNone;
                        view.EditDialogOpenerForTest = null;
                    }
                    finally { host.Close(); }
                }

                // Kiểm tra nút Thêm mới (gốc) qua sự kiện Saved rồi đóng Cancel trên SupplierGroupCatalogView (dùng Service).
                using (CatalogHostDialog host = SupplierGroupCatalogView.CreateHostDialog(admin, null))
                {
                    var view = (SupplierGroupCatalogView)host.ContentViewForTest;
                    view.SuppressPopupForTest = true;
                    ShowDialogOffscreen(host);
                    try
                    {
                        view.EditDialogOpenerForTest = dlg =>
                        {
                            dlg.SuppressPopup = true;
                            dlg.NameBoxForTest.Text = "NNCC Luu Cancel " + tag;
                            dlg.DoSave();
                            savedCancelId = dlg.SavedId;
                            return DialogResult.Cancel;
                        };
                        view.AddButtonForTest.PerformClick();
                        Application.DoEvents();
                        SupplierGroupRow savedRow = string.IsNullOrEmpty(savedCancelId) ? null : sgSvc.LoadById(savedCancelId);
                        savedCancelRefreshOk = savedRow != null && string.IsNullOrEmpty(savedRow.ParentId)
                            && RowIndexById(view.GridForTest, savedCancelId) >= 0;
                    }
                    finally { host.Close(); }
                }

                // User chỉ Xem không có mục "Thêm mục con" trên cả 6 view cây.
                UserSession roSess = MakeD4ViewOnlySession(db);
                bool noChildForRo = true;
                HierarchicalCatalogView[] treeViews =
                {
                    new CustomerGroupCatalogView(roSess),
                    new ProductGroupCatalogView(roSess),
                    new SupplierGroupCatalogView(roSess),
                    new GiftVoucherGroupCatalogView(roSess),
                    new PrepaidCardGroupCatalogView(roSess),
                    new WifiGroupCatalogView(roSess)
                };
                foreach (HierarchicalCatalogView tv in treeViews)
                {
                    if (tv.AddChildMenuItemForTest != null)
                        noChildForRo = false;
                    tv.Dispose();
                }

                Check("Hộp danh mục Đ4 - cây có cấp, Thêm mục con & lắng nghe Saved: thứ tự cha-con, thụt lề, mồ côi ở gốc, mặc định không thụt, Lưu+Đóng(Cancel) tự làm mới",
                    orderOk && indentOk && defUnindentedOk && addChildMenuOk && addChildSavedCancelOk && savedCancelRefreshOk && noChildForRo,
                    SingleLine("ord=" + orderOk + ", ind=" + indentOk + ", def=" + defUnindentedOk
                        + ", menu=" + addChildMenuOk + ", childSave=" + addChildSavedCancelOk
                        + ", rootSave=" + savedCancelRefreshOk + ", roNoChild=" + noChildForRo));
            }
            finally
            {
                CleanupRecycleRows(db, CatalogKeys.CustomerGroup, addedChildId, grandA1a, childA1, childA2, orphanChild, rootA, rootB, recParent);
                CleanupRecycleRows(db, CatalogKeys.SupplierGroup, savedCancelId);
            }
        }

        private static void HopDanhMucD4_PermissionsRulesThumbsAndTheme(string db, UserSession admin)
        {
            string tag = DbHelper.NewId().Substring(0, 8);
            string imgId = DbHelper.NewId();
            string areaId = null, roomId = DbHelper.NewId();
            string cgId = null, pgParent = null, pgChild = null, sgId = null, vgId = null, pcgId = null, wgId = null;

            var areaRepo = new AreaRepository(db);
            var cgRepo = new CustomerGroupRepository(db);
            var pgRepo = new ProductGroupRepository(db);
            var sgSvc = new SupplierGroupService(admin);
            var vgSvc = new GiftVoucherGroupService(admin);
            var pcgSvc = new PrepaidCardGroupService(admin);
            var wgSvc = new WifiGroupService(admin);

            try
            {
                BookingExec(db,
                    "INSERT INTO SIMAGE (ID, NAME, IMAGE, STATUS, USERCREATEDID) VALUES (@I, @N, @D, 30, 'selftest_hdmd4')",
                    "@I", imgId, "@N", "Ảnh Đ4 " + tag, "@D", MakeTinyPngBytes());

                string err;
                areaId = areaRepo.Save(new AreaRow { Name = "KV Rule D4 " + tag, ImageId = imgId }, null, null, null, admin.UserId).SavedId;
                BookingExec(db,
                    "INSERT INTO DBAN (ID, NAME, DKHUVUCID, STATUS, USERCREATEDID) VALUES (@I, @N, @A, 30, 'selftest_hdmd4')",
                    "@I", roomId, "@N", "Ban D4 " + tag, "@A", areaId);

                cgId = cgRepo.Save(new CustomerGroupRow { Name = "NKH Img D4 " + tag, ImageId = imgId }, admin.UserId).SavedId;
                pgParent = pgRepo.Save(new ProductGroupRow { Name = "NMH Cha D4 " + tag, ImageId = imgId }, admin.UserId, out err);
                pgChild = pgRepo.Save(new ProductGroupRow { Name = "NMH Con D4 " + tag, ParentId = pgParent }, admin.UserId, out err);
                sgId = sgSvc.Save(new SupplierGroupRow { Name = "NNCC Img D4 " + tag, ImageId = imgId }).SavedId;
                vgId = vgSvc.Save(new GiftVoucherGroupRow { Name = "NV Img D4 " + tag }).SavedId;
                pcgId = pcgSvc.Save(new PrepaidCardGroupRow { Name = "NTT Img D4 " + tag, ImageId = imgId }).SavedId;
                wgId = wgSvc.Save(new WifiGroupRow { Name = "NWF Img D4 " + tag }).SavedId;

                bool vgHasImg = DbHelper.Read(db, c => EmployeeRepository.ColumnExistsIn(c, null, CatalogKeys.GiftVoucherGroup, "SIMAGEID"));
                bool wgHasImg = DbHelper.Read(db, c => EmployeeRepository.ColumnExistsIn(c, null, CatalogKeys.WifiGroup, "SIMAGEID"));
                if (vgHasImg)
                    BookingExec(db, "UPDATE DNHOMVOUCHER SET SIMAGEID = @IMG WHERE ID = @I", "@IMG", imgId, "@I", vgId);
                if (wgHasImg)
                    BookingExec(db, "UPDATE DNHOMWIFI SET SIMAGEID = @IMG WHERE ID = @I", "@IMG", imgId, "@I", wgId);

                // 1. Luật chặn xóa: khu vực còn bàn bị chặn; nhóm mặt hàng còn con bị chặn; xóa vĩnh viễn chỉ admin.
                bool areaBlocked = false, pgBlocked = false, nonAdminPermBlocked = false;
                using (CatalogHostDialog host = AreaCatalogView.CreateHostDialog(admin, null))
                {
                    var view = (AreaCatalogView)host.ContentViewForTest;
                    view.SuppressPopupForTest = true;
                    ShowDialogOffscreen(host);
                    try
                    {
                        view.SelectRowByIdForTest(areaId);
                        view.RemoveButtonForTest.PerformClick();
                        Application.DoEvents();
                        areaBlocked = ReadRowStatus(db, CatalogKeys.Area, areaId) == RecycleBin.ActiveStatus
                            && !string.IsNullOrEmpty(view.LastMessageForTest);
                    }
                    finally { host.Close(); }
                }

                using (CatalogHostDialog host = ProductGroupCatalogView.CreateHostDialog(admin, null))
                {
                    var view = (ProductGroupCatalogView)host.ContentViewForTest;
                    view.SuppressPopupForTest = true;
                    ShowDialogOffscreen(host);
                    try
                    {
                        view.SelectRowByIdForTest(pgParent);
                        view.RemoveButtonForTest.PerformClick();
                        Application.DoEvents();
                        pgBlocked = ReadRowStatus(db, CatalogKeys.ProductGroup, pgParent) == RecycleBin.ActiveStatus
                            && !string.IsNullOrEmpty(view.LastMessageForTest);
                    }
                    finally { host.Close(); }
                }

                var nonAdminPerms = new FunctionPermissions(false);
                nonAdminPerms.Add("", SupplierText.FunctionName, RoleModes.View | RoleModes.Remove);
                var nonAdminSess = new UserSession { UserId = "u_d4_rem", IsAdmin = false, DatabasePath = db, Permissions = nonAdminPerms };
                using (CatalogHostDialog host = SupplierGroupCatalogView.CreateHostDialog(nonAdminSess, null))
                {
                    var view = (SupplierGroupCatalogView)host.ContentViewForTest;
                    view.SuppressPopupForTest = true;
                    ShowDialogOffscreen(host);
                    try
                    {
                        view.SelectRowByIdForTest(sgId);
                        view.RemoveButtonForTest.PerformClick();
                        Application.DoEvents();
                        using (RecycleBinDialog trash = view.CreateTrashDialogForTest())
                            nonAdminPermBlocked = !trash.DeleteButtonForTest.Visible && ReadRowStatus(db, CatalogKeys.SupplierGroup, sgId) == RecycleBin.RecycledStatus;
                    }
                    finally { host.Close(); }
                }
                sgSvc.Restore(sgId);

                Check("Hộp danh mục Đ4 - luật chặn xóa & phân quyền xóa vĩnh viễn: chặn xóa khu vực còn bàn, chặn xóa nhóm còn con, ẩn xóa vĩnh viễn với user thường",
                    areaBlocked && pgBlocked && nonAdminPermBlocked,
                    SingleLine("areaBlk=" + areaBlocked + ", pgBlk=" + pgBlocked + ", nonAdmin=" + nonAdminPermBlocked));

                // 2. Chỉ Xem: 5 bảng mở chỉ đọc, 2 bảng (Khu vực, Nhóm mặt hàng) không mở hộp sửa.
                UserSession roSess = MakeD4ViewOnlySession(db);
                bool areaNoOpen = VerifyViewOnlyDoesNotOpenEdit(new AreaCatalogView(roSess), areaId, (v, mark) => { v.EditDialogOpenerForTest = d => { mark(); return DialogResult.Cancel; }; });
                bool pgNoOpen = VerifyViewOnlyDoesNotOpenEdit(new ProductGroupCatalogView(roSess), pgParent, (v, mark) => { v.EditDialogOpenerForTest = d => { mark(); return DialogResult.Cancel; }; });

                bool cgRoOpen = VerifyViewOnlyOpensReadOnly(new CustomerGroupCatalogView(roSess), cgId,
                    (v, check) => { v.EditDialogOpenerForTest = d => { check(d.IsReadOnlyForTest && !d.SaveButtonForTest.Visible); return DialogResult.Cancel; }; });
                bool sgRoOpen = VerifyViewOnlyOpensReadOnly(new SupplierGroupCatalogView(roSess), sgId,
                    (v, check) => { v.EditDialogOpenerForTest = d => { check(d.IsReadOnlyForTest && !d.SaveButtonForTest.Visible); return DialogResult.Cancel; }; });
                bool vgRoOpen = VerifyViewOnlyOpensReadOnly(new GiftVoucherGroupCatalogView(roSess), vgId,
                    (v, check) => { v.EditDialogOpenerForTest = d => { check(d.IsReadOnlyForTest && !d.SaveButtonForTest.Visible); return DialogResult.Cancel; }; });
                bool pcgRoOpen = VerifyViewOnlyOpensReadOnly(new PrepaidCardGroupCatalogView(roSess), pcgId,
                    (v, check) => { v.EditDialogOpenerForTest = d => { check(d.IsReadOnlyForTest && !d.SaveButtonForTest.Visible); return DialogResult.Cancel; }; });
                bool wgRoOpen = VerifyViewOnlyOpensReadOnly(new WifiGroupCatalogView(roSess), wgId,
                    (v, check) => { v.EditDialogOpenerForTest = d => { check(d.IsReadOnlyForTest && !d.SaveButtonForTest.Visible); return DialogResult.Cancel; }; });

                Check("Hộp danh mục Đ4 - chỉ Xem: 5 danh mục nhóm mở chỉ đọc (ẩn Lưu), Khu vực & Nhóm mặt hàng không mở hộp sửa",
                    areaNoOpen && pgNoOpen && cgRoOpen && sgRoOpen && vgRoOpen && pcgRoOpen && wgRoOpen,
                    SingleLine("noOpen=" + areaNoOpen + "/" + pgNoOpen + ", roOpen=" + cgRoOpen + "/" + sgRoOpen + "/" + vgRoOpen + "/" + pcgRoOpen + "/" + wgRoOpen));

                // 3. Cột ảnh SIMAGEID & đổi bảng màu trực tiếp trên cả 7 hộp.
                var themes = new List<ThemeTokens>(BuiltInThemes.All());
                ThemeTokens tA = themes[0];
                ThemeTokens tB = themes.Count > 1 ? themes[1] : themes[0];
                ThemeManager.Apply(tA);

                using (CatalogHostDialog hA = AreaCatalogView.CreateHostDialog(admin, null))
                using (CatalogHostDialog hCg = CustomerGroupCatalogView.CreateHostDialog(admin, null))
                using (CatalogHostDialog hPg = ProductGroupCatalogView.CreateHostDialog(admin, null))
                using (CatalogHostDialog hSg = SupplierGroupCatalogView.CreateHostDialog(admin, null))
                using (CatalogHostDialog hVg = GiftVoucherGroupCatalogView.CreateHostDialog(admin, null))
                using (CatalogHostDialog hPcg = PrepaidCardGroupCatalogView.CreateHostDialog(admin, null))
                using (CatalogHostDialog hWg = WifiGroupCatalogView.CreateHostDialog(admin, null))
                {
                    CatalogHostDialog[] hosts = { hA, hCg, hPg, hSg, hVg, hPcg, hWg };
                    foreach (CatalogHostDialog h in hosts)
                        ShowDialogOffscreen(h);
                    try
                    {
                        bool tAImg = GridRowHasThumbnail(((SimpleCatalogView)hA.ContentViewForTest).GridForTest, areaId);
                        bool tCgImg = GridRowHasThumbnail(((SimpleCatalogView)hCg.ContentViewForTest).GridForTest, cgId);
                        bool tPgImg = GridRowHasThumbnail(((SimpleCatalogView)hPg.ContentViewForTest).GridForTest, pgParent);
                        bool tSgImg = GridRowHasThumbnail(((SimpleCatalogView)hSg.ContentViewForTest).GridForTest, sgId);
                        bool tVgImg = !vgHasImg || GridRowHasThumbnail(((SimpleCatalogView)hVg.ContentViewForTest).GridForTest, vgId);
                        bool tPcgImg = GridRowHasThumbnail(((SimpleCatalogView)hPcg.ContentViewForTest).GridForTest, pcgId);
                        bool tWgImg = !wgHasImg || GridRowHasThumbnail(((SimpleCatalogView)hWg.ContentViewForTest).GridForTest, wgId);

                        ThemeManager.Apply(tB);
                        Application.DoEvents();
                        bool themeAllOk = true;
                        var failed = new List<string>();
                        string[] names = { "KV", "NKH", "NMH", "NNCC", "NV", "NTT", "NWF" };
                        for (int i = 0; i < hosts.Length; i++)
                        {
                            if (!CheckSimpleCatalogHostTheme(hosts[i], tB))
                            {
                                themeAllOk = false;
                                failed.Add(names[i]);
                            }
                        }

                        Check("Hộp danh mục Đ4 - cột ảnh SIMAGEID & đổi bảng màu trực tiếp: cả 7 hộp hiện ảnh thumbnail đúng và đổi màu thật theo ThemeTokens",
                            tAImg && tCgImg && tPgImg && tSgImg && tVgImg && tPcgImg && tWgImg && themeAllOk,
                            SingleLine("img=" + tAImg + "/" + tCgImg + "/" + tPgImg + "/" + tSgImg + "/" + tVgImg + "/" + tPcgImg + "/" + tWgImg
                                + ", theme=" + themeAllOk
                                + (failed.Count > 0 ? " fail=" + string.Join(",", failed.ToArray()) : "")));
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
                SafeDeleteById(db, "DBAN", roomId);
                CleanupRecycleRows(db, CatalogKeys.Area, areaId);
                CleanupRecycleRows(db, CatalogKeys.CustomerGroup, cgId);
                CleanupRecycleRows(db, CatalogKeys.ProductGroup, pgChild, pgParent);
                CleanupRecycleRows(db, CatalogKeys.SupplierGroup, sgId);
                CleanupRecycleRows(db, CatalogKeys.GiftVoucherGroup, vgId);
                CleanupRecycleRows(db, CatalogKeys.PrepaidCardGroup, pcgId);
                CleanupRecycleRows(db, CatalogKeys.WifiGroup, wgId);
                SafeDeleteById(db, "SIMAGE", imgId);
            }
        }

        private static bool VerifyViewOnlyOpensReadOnly<TView>(
            TView view, string targetId, Action<TView, Action<bool>> wireOpener)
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
                    bool opened = false, readOnlyOk = false;
                    wireOpener(view, ok => { opened = true; readOnlyOk = ok; });
                    if (view.SelectRowByIdForTest(targetId) && view.GridForTest.CurrentRow != null)
                        InvokeGridDoubleClick(view.GridForTest, 1, view.GridForTest.CurrentRow.Index);
                    return hidden && hasViewDetailMenu && opened && readOnlyOk;
                }
                finally { host.Close(); }
            }
        }
    }
}
