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
    /// Selftest Đợt 3 của spec docs/specs/danh-muc-hop-thoai/index.md:
    /// 6 danh mục (Đơn vị tính, Loại mặt hàng, Tỉnh thành, Loại phòng, Mục đích đặt, Phương thức đặt)
    /// dùng nền SimpleCatalogView: điểm vào (CatalogLinks, menu Danh mục loại phòng mở hộp thoại, catalog:&lt;BẢNG&gt;),
    /// bố cục gọn ảnh + tên và Giá trị mặc định (STABLEDESC.DEFAULTID).
    /// Phần cây cha-con Phương thức đặt, phân quyền, ảnh và đổi theme đặt tại <c>SelfTest.HopDanhMucD3.Part2.cs</c>.
    /// </summary>
    public static partial class SelfTest
    {
        private static void HopDanhMucD3Tests(string db)
        {
            UserSession savedSession = AppSession.Current;
            ThemeTokens savedTheme = ThemeManager.Current;
            try
            {
                var admin = new UserSession
                {
                    UserId = "selftest_hdmd3",
                    UserName = "selftest_hdmd3",
                    DisplayName = "Selftest HopDanhMuc D3",
                    IsAdmin = true,
                    DatabasePath = db,
                    Permissions = new FunctionPermissions(true)
                };
                AppSession.Current = admin;

                HopDanhMucD3_EntryPointsAndLayout(db, admin);
                HopDanhMucD3_DefaultValuesAndPermissions(db, admin);
                HopDanhMucD3_BookingMethodHierarchyAndActions(db, admin);
                HopDanhMucD3_PermissionsThumbsAndTheme(db, admin);
            }
            finally
            {
                ThemeManager.Apply(savedTheme);
                AppSession.Current = savedSession;
            }
        }

        // Spec §5: CatalogLinks, --render-screen catalog:<BẢNG> cho cả 6 danh mục và menu Danh mục loại phòng mở hộp thoại gọn
        // (nút Danh mục của Phương thức đặt mở BookingMethodCatalogView, KHÔNG mở BookingListView).
        private static void HopDanhMucD3_EntryPointsAndLayout(string db, UserSession admin)
        {
            VerifyLinkAndPreviewEntryPoints<UnitCatalogView>(
                admin,
                UnitText.TableName,
                "ĐƠN VỊ TÍNH",
                UnitCatalogView.CatalogSubtitle,
                "Tên đơn vị tính",
                () => CatalogLinks.Units(admin, () => new List<LookupItem>()),
                h => UnitCatalogView.HostDialogOpenerForTest = h,
                () => UnitCatalogView.HostDialogOpenerForTest,
                "Hộp danh mục Đ3 (Đơn vị tính)");

            VerifyLinkAndPreviewEntryPoints<ProductTypeCatalogView>(
                admin,
                ProductTypeText.TableName,
                "LOẠI MẶT HÀNG",
                ProductTypeText.CatalogSubtitle,
                "Tên loại mặt hàng",
                () => CatalogLinks.ProductTypes(admin, () => new List<LookupItem>()),
                h => ProductTypeCatalogView.HostDialogOpenerForTest = h,
                () => ProductTypeCatalogView.HostDialogOpenerForTest,
                "Hộp danh mục Đ3 (Loại mặt hàng)");

            VerifyLinkAndPreviewEntryPoints<ProvinceCatalogView>(
                admin,
                CatalogKeys.Province,
                "TỈNH THÀNH",
                ProvinceCatalogView.CatalogSubtitle,
                "Tên tỉnh thành",
                () => CatalogLinks.Provinces(admin, () => new List<LookupItem>()),
                h => ProvinceCatalogView.HostDialogOpenerForTest = h,
                () => ProvinceCatalogView.HostDialogOpenerForTest,
                "Hộp danh mục Đ3 (Tỉnh thành)");

            VerifyLinkAndPreviewEntryPoints<BookingPurposeCatalogView>(
                admin,
                CatalogKeys.BookingPurpose,
                "MỤC ĐÍCH ĐẶT",
                BookingPurposeCatalogView.CatalogSubtitle,
                "Tên mục đích đặt",
                () => CatalogLinks.BookingPurposes(admin, () => new List<LookupItem>()),
                h => BookingPurposeCatalogView.HostDialogOpenerForTest = h,
                () => BookingPurposeCatalogView.HostDialogOpenerForTest,
                "Hộp danh mục Đ3 (Mục đích đặt)");

            VerifyLinkAndPreviewEntryPoints<BookingMethodCatalogView>(
                admin,
                CatalogKeys.BookingMethod,
                "PHƯƠNG THỨC ĐẶT",
                BookingMethodCatalogView.CatalogSubtitle,
                "Tên phương thức đặt",
                () => CatalogLinks.BookingMethods(admin, () => new List<LookupItem>()),
                h => BookingMethodCatalogView.HostDialogOpenerForTest = h,
                () => BookingMethodCatalogView.HostDialogOpenerForTest,
                "Hộp danh mục Đ3 (Phương thức đặt)");

            // Loại phòng: kiểm cả menu "Danh mục loại phòng" mở hộp thoại modal (TryOpen) + nút Danh mục + catalog:DLOAIPHONG.
            VerifyRoomTypeMenuAndEntryPoints(db, admin);
        }

        private static void VerifyLinkAndPreviewEntryPoints<TView>(
            UserSession admin,
            string tableName,
            string expectedUpperTitle,
            string expectedSubtitle,
            string expectedNameHeader,
            Func<LookupCatalogLink> buildLink,
            Action<Func<IWin32Window, CatalogHostDialog, DialogResult>> setHostOpener,
            Func<Func<IWin32Window, CatalogHostDialog, DialogResult>> getHostOpener,
            string label)
            where TView : SimpleCatalogView
        {
            bool linkOk = false, linkLayoutOk = false, previewOk = false, previewLayoutOk = false;
            string linkDetail = "", prevDetail = "";

            Func<IWin32Window, CatalogHostDialog, DialogResult> prevHost = getHostOpener();
            try
            {
                setHostOpener((owner, host) =>
                {
                    ShowDialogOffscreen(host);
                    try
                    {
                        linkOk = InspectSimpleCatalogHost<TView>(
                            host, expectedUpperTitle, expectedSubtitle, expectedNameHeader, out linkLayoutOk, out linkDetail);
                    }
                    finally { host.Close(); }
                    return DialogResult.Cancel;
                });
                LookupCatalogLink link = buildLink();
                if (link.OpenCatalog != null)
                    link.OpenCatalog(null);

                using (Form prevForm = ScreenFactory.Create("catalog:" + tableName, admin))
                {
                    var host = prevForm as CatalogHostDialog;
                    if (host != null)
                    {
                        ShowDialogOffscreen(host);
                        try
                        {
                            previewOk = InspectSimpleCatalogHost<TView>(
                                host, expectedUpperTitle, expectedSubtitle, expectedNameHeader, out previewLayoutOk, out prevDetail);
                        }
                        finally { host.Close(); }
                    }
                }
            }
            finally
            {
                setHostOpener(prevHost);
            }

            Check(label + " - điểm vào & bố cục gọn: nút Danh mục và catalog:" + tableName + " mở đúng hộp ảnh+tên, 5 nút, Đóng, không cuộn dọc",
                linkOk && linkLayoutOk && previewOk && previewLayoutOk,
                SingleLine("link=" + linkOk + "/" + linkLayoutOk + " (" + linkDetail + "), prev=" + previewOk + "/" + previewLayoutOk + " (" + prevDetail + ")"));
        }

        private static void VerifyRoomTypeMenuAndEntryPoints(string db, UserSession admin)
        {
            MenuNode menuNode = FindMenuLeafByTitle(MainMenuBuilder.Build(admin).Roots, "Danh mục loại phòng");
            if (menuNode == null)
            {
                menuNode = new MenuNode
                {
                    Title = "Danh mục loại phòng",
                    StableDescId = new CatalogRepository(db).FindIdByTable(CatalogKeys.RoomType)
                };
            }

            bool menuOk = false, menuLayoutOk = false, linkOk = false, linkLayoutOk = false, previewOk = false, previewLayoutOk = false;
            string detail = "";

            Func<IWin32Window, Form, DialogResult> prevModal = ScreenFactory.ModalDialogOpenerForTest;
            Func<IWin32Window, CatalogHostDialog, DialogResult> prevHost = RoomTypeCatalogView.HostDialogOpenerForTest;
            try
            {
                ScreenFactory.ModalDialogOpenerForTest = (owner, dlg) =>
                {
                    var host = dlg as CatalogHostDialog;
                    if (host == null)
                        return DialogResult.Cancel;
                    ShowDialogOffscreen(host);
                    try
                    {
                        menuOk = InspectSimpleCatalogHost<RoomTypeCatalogView>(
                            host, "LOẠI PHÒNG", RoomTypeCatalogView.CatalogSubtitle, "Tên loại phòng", out menuLayoutOk, out detail);
                    }
                    finally { host.Close(); }
                    return DialogResult.Cancel;
                };
                bool openedByMenu = ScreenFactory.TryOpen(null, menuNode, admin);
                menuOk = openedByMenu && menuOk;

                RoomTypeCatalogView.HostDialogOpenerForTest = (owner, host) =>
                {
                    ShowDialogOffscreen(host);
                    try
                    {
                        string d;
                        linkOk = InspectSimpleCatalogHost<RoomTypeCatalogView>(
                            host, "LOẠI PHÒNG", RoomTypeCatalogView.CatalogSubtitle, "Tên loại phòng", out linkLayoutOk, out d);
                    }
                    finally { host.Close(); }
                    return DialogResult.Cancel;
                };
                LookupCatalogLink link = CatalogLinks.RoomTypes(admin, () => new List<LookupItem>());
                if (link.OpenCatalog != null)
                    link.OpenCatalog(null);

                using (Form prevForm = ScreenFactory.Create("catalog:" + CatalogKeys.RoomType, admin))
                {
                    var host = prevForm as CatalogHostDialog;
                    if (host != null)
                    {
                        ShowDialogOffscreen(host);
                        try
                        {
                            string d;
                            previewOk = InspectSimpleCatalogHost<RoomTypeCatalogView>(
                                host, "LOẠI PHÒNG", RoomTypeCatalogView.CatalogSubtitle, "Tên loại phòng", out previewLayoutOk, out d);
                        }
                        finally { host.Close(); }
                    }
                }
            }
            finally
            {
                ScreenFactory.ModalDialogOpenerForTest = prevModal;
                RoomTypeCatalogView.HostDialogOpenerForTest = prevHost;
            }

            Check("Hộp danh mục Đ3 (Loại phòng) - điểm vào & bố cục gọn: menu mở hộp thoại, nút Danh mục và catalog:DLOAIPHONG mở cùng hộp gọn",
                menuOk && menuLayoutOk && linkOk && linkLayoutOk && previewOk && previewLayoutOk,
                SingleLine("menu=" + menuOk + "/" + menuLayoutOk + ", link=" + linkOk + "/" + linkLayoutOk
                    + ", prev=" + previewOk + "/" + previewLayoutOk + " " + detail));
        }

        // Spec §5: Đặt/xóa trống STABLEDESC.DEFAULTID cho cả 6 bảng, tự xóa NULL trong cùng transaction khi chuyển thùng rác
        // hoặc xóa vĩnh viễn; người không có quyền Sửa không đổi được giá trị mặc định.
        private static void HopDanhMucD3_DefaultValuesAndPermissions(string db, UserSession admin)
        {
            string tag = DbHelper.NewId().Substring(0, 8);
            var unitRepo = new UnitRepository(db);
            var ptRepo = new ProductTypeRepository(db);
            var provRepo = new ProvinceRepository(db);
            var rtRepo = new RoomTypeRepository(db);
            var purpRepo = new BookingPurposeRepository(db);
            var methRepo = new BookingMethodRepository(db);

            string u1 = null, u2 = null, pt1 = null, pt2 = null, pr1 = null, pr2 = null;
            string rt1 = null, rt2 = null, bp1 = null, bp2 = null, bm1 = null, bm2 = null;

            string oldU = ReadTableDefaultId(db, UnitText.TableName);
            string oldPt = ReadTableDefaultId(db, ProductTypeText.TableName);
            string oldPr = ReadTableDefaultId(db, CatalogKeys.Province);
            string oldRt = ReadTableDefaultId(db, CatalogKeys.RoomType);
            string oldBp = ReadTableDefaultId(db, CatalogKeys.BookingPurpose);
            string oldBm = ReadTableDefaultId(db, CatalogKeys.BookingMethod);

            try
            {
                string err;
                u1 = unitRepo.Save(new UnitRow { Name = "DVT D3 A " + tag }, admin.UserId, out err, null);
                u2 = unitRepo.Save(new UnitRow { Name = "DVT D3 B " + tag }, admin.UserId, out err, null);
                pt1 = ptRepo.Save(new ProductTypeRow { Name = "LMH D3 A " + tag }, admin.UserId, out err, null);
                pt2 = ptRepo.Save(new ProductTypeRow { Name = "LMH D3 B " + tag }, admin.UserId, out err, null);
                pr1 = provRepo.Save(new ProvinceRow { Name = "TT D3 A " + tag }, admin.UserId, out err, null);
                pr2 = provRepo.Save(new ProvinceRow { Name = "TT D3 B " + tag }, admin.UserId, out err, null);
                rt1 = rtRepo.Save(new RoomTypeRow { Name = "LP D3 A " + tag }, admin.UserId, out err, null);
                rt2 = rtRepo.Save(new RoomTypeRow { Name = "LP D3 B " + tag }, admin.UserId, out err, null);
                bp1 = purpRepo.Save(new BookingPurposeRow { Name = "MDD D3 A " + tag }, admin.UserId, out err, null);
                bp2 = purpRepo.Save(new BookingPurposeRow { Name = "MDD D3 B " + tag }, admin.UserId, out err, null);
                bm1 = methRepo.Save(new BookingMethodRow { Name = "PTD D3 A " + tag }, admin.UserId, out err, null);
                bm2 = methRepo.Save(new BookingMethodRow { Name = "PTD D3 B " + tag }, admin.UserId, out err, null);

                VerifyDefaultCycle(db, UnitText.TableName, () => UnitCatalogView.CreateHostDialog(admin, null), u1, u2, "Hộp danh mục Đ3 (Đơn vị tính)");
                VerifyDefaultCycle(db, ProductTypeText.TableName, () => ProductTypeCatalogView.CreateHostDialog(admin, null), pt1, pt2, "Hộp danh mục Đ3 (Loại mặt hàng)");
                VerifyDefaultCycle(db, CatalogKeys.Province, () => ProvinceCatalogView.CreateHostDialog(admin, null), pr1, pr2, "Hộp danh mục Đ3 (Tỉnh thành)");
                VerifyDefaultCycle(db, CatalogKeys.RoomType, () => RoomTypeCatalogView.CreateHostDialog(admin, null), rt1, rt2, "Hộp danh mục Đ3 (Loại phòng)");
                VerifyDefaultCycle(db, CatalogKeys.BookingPurpose, () => BookingPurposeCatalogView.CreateHostDialog(admin, null), bp1, bp2, "Hộp danh mục Đ3 (Mục đích đặt)");
                VerifyDefaultCycle(db, CatalogKeys.BookingMethod, () => BookingMethodCatalogView.CreateHostDialog(admin, null), bm1, bm2, "Hộp danh mục Đ3 (Phương thức đặt)");

                // Khôi phục mục 1 để kiểm tra người chỉ có quyền Xem không đổi được mặc định.
                unitRepo.Restore(u1, admin.UserId);
                ptRepo.Restore(pt1, admin.UserId);
                rtRepo.Restore(rt1, admin.UserId);
                methRepo.Restore(bm1, admin.UserId);

                var roPerms = new FunctionPermissions(false);
                roPerms.Add("", ProductText.FunctionName, RoleModes.View);
                roPerms.Add("", RoomRules.FunctionName, RoleModes.View);
                roPerms.Add("", BookingText.FunctionName, RoleModes.View);
                var roSess = new UserSession { UserId = "u_d3_ro", IsAdmin = false, DatabasePath = db, Permissions = roPerms };

                bool uRo = VerifyReadOnlyCannotChangeDefault(db, UnitText.TableName, () => UnitCatalogView.CreateHostDialog(roSess, null), u1);
                bool ptRo = VerifyReadOnlyCannotChangeDefault(db, ProductTypeText.TableName, () => ProductTypeCatalogView.CreateHostDialog(roSess, null), pt1);
                bool rtRo = VerifyReadOnlyCannotChangeDefault(db, CatalogKeys.RoomType, () => RoomTypeCatalogView.CreateHostDialog(roSess, null), rt1);
                bool bmRo = VerifyReadOnlyCannotChangeDefault(db, CatalogKeys.BookingMethod, () => BookingMethodCatalogView.CreateHostDialog(roSess, null), bm1);

                Check("Hộp danh mục Đ3 - quyền Giá trị mặc định: user chỉ Xem bị khóa ô mặc định và không ghi được STABLEDESC.DEFAULTID (ĐVT, LMH, LP, PTĐ)",
                    uRo && ptRo && rtRo && bmRo,
                    SingleLine("unit=" + uRo + ", pt=" + ptRo + ", rt=" + rtRo + ", bm=" + bmRo));
            }
            finally
            {
                SetTableDefaultId(db, UnitText.TableName, oldU);
                SetTableDefaultId(db, ProductTypeText.TableName, oldPt);
                SetTableDefaultId(db, CatalogKeys.Province, oldPr);
                SetTableDefaultId(db, CatalogKeys.RoomType, oldRt);
                SetTableDefaultId(db, CatalogKeys.BookingPurpose, oldBp);
                SetTableDefaultId(db, CatalogKeys.BookingMethod, oldBm);
                CleanupRecycleRows(db, UnitText.TableName, u1, u2);
                CleanupRecycleRows(db, ProductTypeText.TableName, pt1, pt2);
                CleanupRecycleRows(db, CatalogKeys.Province, pr1, pr2);
                CleanupRecycleRows(db, CatalogKeys.RoomType, rt1, rt2);
                CleanupRecycleRows(db, CatalogKeys.BookingPurpose, bp1, bp2);
                CleanupRecycleRows(db, CatalogKeys.BookingMethod, bm1, bm2);
            }
        }

        private static bool VerifyReadOnlyCannotChangeDefault(
            string db, string tableName, Func<CatalogHostDialog> createHost, string targetId)
        {
            SetTableDefaultId(db, tableName, null);
            using (CatalogHostDialog host = createHost())
            {
                var view = (SimpleCatalogView)host.ContentViewForTest;
                ShowDialogOffscreen(host);
                try
                {
                    bool disabled = !view.DefaultComboForTest.Enabled;
                    SelectDefaultComboAndCommit(view.DefaultComboForTest, targetId);
                    bool stillEmpty = string.IsNullOrEmpty(ReadTableDefaultId(db, tableName));
                    return disabled && stillEmpty;
                }
                finally { host.Close(); }
            }
        }
    }
}
