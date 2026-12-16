using System;
using System.Collections.Generic;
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
    /// Selftest Đợt 4 của spec docs/specs/danh-muc-hop-thoai/index.md:
    /// 7 danh mục (Khu vực, Nhóm khách hàng, Nhóm mặt hàng, Nhóm nhà cung cấp, Nhóm voucher,
    /// Nhóm thẻ trả trước, Nhóm wifi) dùng nền SimpleCatalogView / HierarchicalCatalogView:
    /// điểm vào (CatalogLinks.OpenCatalog, catalog:&lt;BẢNG&gt;), bố cục gọn ảnh + tên,
    /// Giá trị mặc định (STABLEDESC.DEFAULTID) và xóa mặc định trong cùng transaction (kể cả AreaEditDialog).
    /// Phần cây cha-con, sự kiện Saved, phân quyền, luật chặn xóa, ảnh SIMAGEID và đổi bảng màu
    /// đặt tại <c>SelfTest.HopDanhMucD4.Part2.cs</c>.
    /// </summary>
    public static partial class SelfTest
    {
        private static void HopDanhMucD4Tests(string db)
        {
            UserSession savedSession = AppSession.Current;
            ThemeTokens savedTheme = ThemeManager.Current;
            try
            {
                var admin = new UserSession
                {
                    UserId = "selftest_hdmd4",
                    UserName = "selftest_hdmd4",
                    DisplayName = "Selftest HopDanhMuc D4",
                    IsAdmin = true,
                    DatabasePath = db,
                    Permissions = new FunctionPermissions(true)
                };
                AppSession.Current = admin;

                HopDanhMucD4_EntryPointsAndLayout(admin);
                HopDanhMucD4_DefaultValuesAndPermissions(db, admin);
                HopDanhMucD4_HierarchyAndSaveEvents(db, admin);
                HopDanhMucD4_PermissionsRulesThumbsAndTheme(db, admin);
            }
            finally
            {
                ThemeManager.Apply(savedTheme);
                AppSession.Current = savedSession;
            }
        }

        // Spec §5 + Đợt 4: OpenCatalog của cả 7 CatalogLinks và --render-screen catalog:<BẢNG> mở đúng hộp gọn;
        // giữ nguyên preview.nhommathang (ProductGroupEditDialog) và Khu vực không có "Thêm mục con".
        private static void HopDanhMucD4_EntryPointsAndLayout(UserSession admin)
        {
            VerifyLinkAndPreviewEntryPoints<AreaCatalogView>(
                admin,
                CatalogKeys.Area,
                "KHU VỰC",
                AreaCatalogView.CatalogSubtitle,
                "Tên khu vực",
                () => CatalogLinks.Areas(admin, () => new List<LookupItem>()),
                h => AreaCatalogView.HostDialogOpenerForTest = h,
                () => AreaCatalogView.HostDialogOpenerForTest,
                "Hộp danh mục Đ4 (Khu vực)");

            VerifyLinkAndPreviewEntryPoints<CustomerGroupCatalogView>(
                admin,
                CatalogKeys.CustomerGroup,
                "NHÓM KHÁCH HÀNG",
                CustomerGroupCatalogView.CatalogSubtitle,
                "Tên nhóm khách hàng",
                () => CatalogLinks.CustomerGroups(admin, () => new List<LookupItem>()),
                h => CustomerGroupCatalogView.HostDialogOpenerForTest = h,
                () => CustomerGroupCatalogView.HostDialogOpenerForTest,
                "Hộp danh mục Đ4 (Nhóm khách hàng)");

            VerifyLinkAndPreviewEntryPoints<ProductGroupCatalogView>(
                admin,
                CatalogKeys.ProductGroup,
                "NHÓM MẶT HÀNG",
                ProductGroupCatalogView.CatalogSubtitle,
                "Tên nhóm mặt hàng",
                () => CatalogLinks.ProductGroups(admin, () => new List<LookupItem>()),
                h => ProductGroupCatalogView.HostDialogOpenerForTest = h,
                () => ProductGroupCatalogView.HostDialogOpenerForTest,
                "Hộp danh mục Đ4 (Nhóm mặt hàng)");

            VerifyLinkAndPreviewEntryPoints<SupplierGroupCatalogView>(
                admin,
                CatalogKeys.SupplierGroup,
                "NHÓM NHÀ CUNG CẤP",
                SupplierGroupCatalogView.CatalogSubtitle,
                "Tên nhóm nhà cung cấp",
                () => CatalogLinks.SupplierGroups(admin, () => new List<LookupItem>()),
                h => SupplierGroupCatalogView.HostDialogOpenerForTest = h,
                () => SupplierGroupCatalogView.HostDialogOpenerForTest,
                "Hộp danh mục Đ4 (Nhóm nhà cung cấp)");

            VerifyLinkAndPreviewEntryPoints<GiftVoucherGroupCatalogView>(
                admin,
                CatalogKeys.GiftVoucherGroup,
                "NHÓM VOUCHER",
                GiftVoucherGroupCatalogView.CatalogSubtitle,
                "Tên nhóm voucher",
                () => CatalogLinks.GiftVoucherGroups(admin, () => new List<LookupItem>()),
                h => GiftVoucherGroupCatalogView.HostDialogOpenerForTest = h,
                () => GiftVoucherGroupCatalogView.HostDialogOpenerForTest,
                "Hộp danh mục Đ4 (Nhóm voucher)");

            VerifyLinkAndPreviewEntryPoints<PrepaidCardGroupCatalogView>(
                admin,
                CatalogKeys.PrepaidCardGroup,
                "NHÓM THẺ TRẢ TRƯỚC",
                PrepaidCardGroupCatalogView.CatalogSubtitle,
                "Tên nhóm thẻ trả trước",
                () => CatalogLinks.PrepaidCardGroups(admin, () => new List<LookupItem>()),
                h => PrepaidCardGroupCatalogView.HostDialogOpenerForTest = h,
                () => PrepaidCardGroupCatalogView.HostDialogOpenerForTest,
                "Hộp danh mục Đ4 (Nhóm thẻ trả trước)");

            VerifyLinkAndPreviewEntryPoints<WifiGroupCatalogView>(
                admin,
                CatalogKeys.WifiGroup,
                "NHÓM WIFI",
                WifiGroupCatalogView.CatalogSubtitle,
                "Tên nhóm wifi",
                () => CatalogLinks.WifiGroups(admin, () => new List<LookupItem>()),
                h => WifiGroupCatalogView.HostDialogOpenerForTest = h,
                () => WifiGroupCatalogView.HostDialogOpenerForTest,
                "Hộp danh mục Đ4 (Nhóm wifi)");

            bool keepPreviewNhom = false;
            using (Form pf = ScreenFactory.Create("preview.nhommathang", admin))
                keepPreviewNhom = pf is ProductGroupEditDialog;

            bool areaNoAddChild = true;
            using (var av = new AreaCatalogView(admin))
            {
                foreach (ToolStripItem mi in av.ContextMenuForTest.Items)
                    if (mi.Text == "Thêm mục con")
                        areaNoAddChild = false;
            }

            Check("Hộp danh mục Đ4 - giữ nguyên preview.nhommathang & Khu vực phẳng không có Thêm mục con",
                keepPreviewNhom && areaNoAddChild,
                SingleLine("previewNhom=" + keepPreviewNhom + ", areaNoChild=" + areaNoAddChild));
        }

        // Spec §5: Đặt/xóa trống STABLEDESC.DEFAULTID cho cả 7 bảng; chuyển thùng rác hoặc xóa vĩnh viễn tự đặt NULL
        // trong cùng transaction (gồm cả xóa qua AreaEditDialog và các service); user chỉ Xem không đổi được mặc định.
        private static void HopDanhMucD4_DefaultValuesAndPermissions(string db, UserSession admin)
        {
            string tag = DbHelper.NewId().Substring(0, 8);
            var areaRepo = new AreaRepository(db);
            var cgRepo = new CustomerGroupRepository(db);
            var pgRepo = new ProductGroupRepository(db);
            var sgSvc = new SupplierGroupService(admin);
            var vgSvc = new GiftVoucherGroupService(admin);
            var pcgSvc = new PrepaidCardGroupService(admin);
            var wgSvc = new WifiGroupService(admin);

            string a1 = null, a2 = null, a3 = null;
            string cg1 = null, cg2 = null, pg1 = null, pg2 = null;
            string sg1 = null, sg2 = null, vg1 = null, vg2 = null;
            string pcg1 = null, pcg2 = null, wg1 = null, wg2 = null;

            string oldA = ReadTableDefaultId(db, CatalogKeys.Area);
            string oldCg = ReadTableDefaultId(db, CatalogKeys.CustomerGroup);
            string oldPg = ReadTableDefaultId(db, CatalogKeys.ProductGroup);
            string oldSg = ReadTableDefaultId(db, CatalogKeys.SupplierGroup);
            string oldVg = ReadTableDefaultId(db, CatalogKeys.GiftVoucherGroup);
            string oldPcg = ReadTableDefaultId(db, CatalogKeys.PrepaidCardGroup);
            string oldWg = ReadTableDefaultId(db, CatalogKeys.WifiGroup);

            try
            {
                string err;
                a1 = areaRepo.Save(new AreaRow { Name = "KV D4 A " + tag }, null, null, null, admin.UserId).SavedId;
                a2 = areaRepo.Save(new AreaRow { Name = "KV D4 B " + tag }, null, null, null, admin.UserId).SavedId;
                a3 = areaRepo.Save(new AreaRow { Name = "KV D4 DelDlg " + tag }, null, null, null, admin.UserId).SavedId;

                cg1 = cgRepo.Save(new CustomerGroupRow { Name = "NKH D4 A " + tag }, admin.UserId).SavedId;
                cg2 = cgRepo.Save(new CustomerGroupRow { Name = "NKH D4 B " + tag }, admin.UserId).SavedId;

                pg1 = pgRepo.Save(new ProductGroupRow { Name = "NMH D4 A " + tag }, admin.UserId, out err);
                pg2 = pgRepo.Save(new ProductGroupRow { Name = "NMH D4 B " + tag }, admin.UserId, out err);

                sg1 = sgSvc.Save(new SupplierGroupRow { Name = "NNCC D4 A " + tag }).SavedId;
                sg2 = sgSvc.Save(new SupplierGroupRow { Name = "NNCC D4 B " + tag }).SavedId;

                vg1 = vgSvc.Save(new GiftVoucherGroupRow { Name = "NV D4 A " + tag }).SavedId;
                vg2 = vgSvc.Save(new GiftVoucherGroupRow { Name = "NV D4 B " + tag }).SavedId;

                pcg1 = pcgSvc.Save(new PrepaidCardGroupRow { Name = "NTT D4 A " + tag }).SavedId;
                pcg2 = pcgSvc.Save(new PrepaidCardGroupRow { Name = "NTT D4 B " + tag }).SavedId;

                wg1 = wgSvc.Save(new WifiGroupRow { Name = "NWF D4 A " + tag }).SavedId;
                wg2 = wgSvc.Save(new WifiGroupRow { Name = "NWF D4 B " + tag }).SavedId;

                VerifyDefaultCycle(db, CatalogKeys.Area, () => AreaCatalogView.CreateHostDialog(admin, null), a1, a2, "Hộp danh mục Đ4 (Khu vực)");
                VerifyDefaultCycle(db, CatalogKeys.CustomerGroup, () => CustomerGroupCatalogView.CreateHostDialog(admin, null), cg1, cg2, "Hộp danh mục Đ4 (Nhóm khách hàng)");
                VerifyDefaultCycle(db, CatalogKeys.ProductGroup, () => ProductGroupCatalogView.CreateHostDialog(admin, null), pg1, pg2, "Hộp danh mục Đ4 (Nhóm mặt hàng)");
                VerifyDefaultCycle(db, CatalogKeys.SupplierGroup, () => SupplierGroupCatalogView.CreateHostDialog(admin, null), sg1, sg2, "Hộp danh mục Đ4 (Nhóm nhà cung cấp)");
                VerifyDefaultCycle(db, CatalogKeys.GiftVoucherGroup, () => GiftVoucherGroupCatalogView.CreateHostDialog(admin, null), vg1, vg2, "Hộp danh mục Đ4 (Nhóm voucher)");
                VerifyDefaultCycle(db, CatalogKeys.PrepaidCardGroup, () => PrepaidCardGroupCatalogView.CreateHostDialog(admin, null), pcg1, pcg2, "Hộp danh mục Đ4 (Nhóm thẻ trả trước)");
                VerifyDefaultCycle(db, CatalogKeys.WifiGroup, () => WifiGroupCatalogView.CreateHostDialog(admin, null), wg1, wg2, "Hộp danh mục Đ4 (Nhóm wifi)");

                // Nút Xóa ngay trong AreaEditDialog: tự xóa DEFAULTID về NULL và AreaCatalogView làm mới sau khi xóa.
                bool areaDlgDeleteOk = false;
                using (CatalogHostDialog host = AreaCatalogView.CreateHostDialog(admin, null))
                {
                    var view = (AreaCatalogView)host.ContentViewForTest;
                    view.SuppressPopupForTest = true;
                    ShowDialogOffscreen(host);
                    try
                    {
                        SelectDefaultComboAndCommit(view.DefaultComboForTest, a3);
                        bool setOk = ReadTableDefaultId(db, CatalogKeys.Area) == a3;
                        bool navOk = false;
                        view.EditDialogOpenerForTest = dlg =>
                        {
                            dlg.SuppressPopup = true;
                            ShowDialogOffscreen(dlg);
                            try
                            {
                                FlatButton prevBtn = FindFlatButtonByText(dlg, "Trước (F10)");
                                FlatButton nextBtn = FindFlatButtonByText(dlg, "Sau (F11)");
                                navOk = (prevBtn != null && prevBtn.Enabled) || (nextBtn != null && nextBtn.Enabled)
                                    || view.GridForTest.Rows.Count <= 1;
                                FlatButton delBtn = FindFlatButtonByText(dlg, "Xóa");
                                if (delBtn != null)
                                    delBtn.PerformClick();
                                Application.DoEvents();
                            }
                            finally { dlg.Close(); }
                            return dlg.DialogResult;
                        };
                        bool sel3 = view.SelectRowByIdForTest(a3);
                        view.EditButtonForTest.PerformClick();
                        Application.DoEvents();
                        bool clearedDb = string.IsNullOrEmpty(ReadTableDefaultId(db, CatalogKeys.Area));
                        bool goneGrid = RowIndexById(view.GridForTest, a3) < 0;
                        bool comboReset = view.DefaultComboForTest.SelectedIndex == 0;
                        areaDlgDeleteOk = setOk && sel3 && navOk && clearedDb && goneGrid && comboReset;
                    }
                    finally { host.Close(); }
                }
                Check("Hộp danh mục Đ4 (Khu vực) - nút Xóa trong AreaEditDialog xóa STABLEDESC.DEFAULTID và làm mới lưới, hỗ trợ lùi/tới",
                    areaDlgDeleteOk,
                    SingleLine("ok=" + areaDlgDeleteOk));

                // Khôi phục mục 1 để kiểm tra user chỉ Xem bị khóa ô mặc định ở cả 7 bảng.
                areaRepo.Restore(a1, admin.UserId);
                cgRepo.Restore(cg1, admin.UserId);
                pgRepo.Restore(pg1, admin.UserId);
                sgSvc.Restore(sg1);
                vgSvc.Restore(vg1);
                pcgSvc.Restore(pcg1);
                wgSvc.Restore(wg1);

                UserSession roSess = MakeD4ViewOnlySession(db);
                bool aRo = VerifyReadOnlyCannotChangeDefault(db, CatalogKeys.Area, () => AreaCatalogView.CreateHostDialog(roSess, null), a1);
                bool cgRo = VerifyReadOnlyCannotChangeDefault(db, CatalogKeys.CustomerGroup, () => CustomerGroupCatalogView.CreateHostDialog(roSess, null), cg1);
                bool pgRo = VerifyReadOnlyCannotChangeDefault(db, CatalogKeys.ProductGroup, () => ProductGroupCatalogView.CreateHostDialog(roSess, null), pg1);
                bool sgRo = VerifyReadOnlyCannotChangeDefault(db, CatalogKeys.SupplierGroup, () => SupplierGroupCatalogView.CreateHostDialog(roSess, null), sg1);
                bool vgRo = VerifyReadOnlyCannotChangeDefault(db, CatalogKeys.GiftVoucherGroup, () => GiftVoucherGroupCatalogView.CreateHostDialog(roSess, null), vg1);
                bool pcgRo = VerifyReadOnlyCannotChangeDefault(db, CatalogKeys.PrepaidCardGroup, () => PrepaidCardGroupCatalogView.CreateHostDialog(roSess, null), pcg1);
                bool wgRo = VerifyReadOnlyCannotChangeDefault(db, CatalogKeys.WifiGroup, () => WifiGroupCatalogView.CreateHostDialog(roSess, null), wg1);

                Check("Hộp danh mục Đ4 - quyền Giá trị mặc định: user chỉ Xem bị khóa ô mặc định và không ghi được STABLEDESC.DEFAULTID cho cả 7 bảng",
                    aRo && cgRo && pgRo && sgRo && vgRo && pcgRo && wgRo,
                    SingleLine("a=" + aRo + ", cg=" + cgRo + ", pg=" + pgRo + ", sg=" + sgRo + ", vg=" + vgRo + ", pcg=" + pcgRo + ", wg=" + wgRo));
            }
            finally
            {
                SetTableDefaultId(db, CatalogKeys.Area, oldA);
                SetTableDefaultId(db, CatalogKeys.CustomerGroup, oldCg);
                SetTableDefaultId(db, CatalogKeys.ProductGroup, oldPg);
                SetTableDefaultId(db, CatalogKeys.SupplierGroup, oldSg);
                SetTableDefaultId(db, CatalogKeys.GiftVoucherGroup, oldVg);
                SetTableDefaultId(db, CatalogKeys.PrepaidCardGroup, oldPcg);
                SetTableDefaultId(db, CatalogKeys.WifiGroup, oldWg);
                CleanupRecycleRows(db, CatalogKeys.Area, a1, a2, a3);
                CleanupRecycleRows(db, CatalogKeys.CustomerGroup, cg1, cg2);
                CleanupRecycleRows(db, CatalogKeys.ProductGroup, pg1, pg2);
                CleanupRecycleRows(db, CatalogKeys.SupplierGroup, sg1, sg2);
                CleanupRecycleRows(db, CatalogKeys.GiftVoucherGroup, vg1, vg2);
                CleanupRecycleRows(db, CatalogKeys.PrepaidCardGroup, pcg1, pcg2);
                CleanupRecycleRows(db, CatalogKeys.WifiGroup, wg1, wg2);
            }
        }

        private static UserSession MakeD4ViewOnlySession(string db)
        {
            var perms = new FunctionPermissions(false);
            perms.Add("", RoomRules.FunctionName, RoleModes.View);
            perms.Add(CustomerText.FunctionId, CustomerText.FunctionName, RoleModes.View);
            perms.Add("", ProductText.FunctionName, RoleModes.View);
            perms.Add("", SupplierText.FunctionName, RoleModes.View);
            perms.Add("", GiftVoucherText.FunctionName, RoleModes.View);
            perms.Add("", PrepaidCardText.FunctionName, RoleModes.View);
            perms.Add("", WifiPasswordText.FunctionName, RoleModes.View);
            return new UserSession
            {
                UserId = "u_d4_ro",
                IsAdmin = false,
                DatabasePath = db,
                Permissions = perms
            };
        }
    }
}
