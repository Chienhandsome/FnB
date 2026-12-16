using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Windows.Forms;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Dialogs;

namespace Kazuko_FnB.UI.Diagnostics
{
    /// <summary>
    /// Selftest Đợt 2 của spec docs/specs/danh-muc-hop-thoai/index.md:
    /// Nhân viên (DNHANVIEN — hiện phẳng, bỏ cây thư mục/phân cách, giữ PARENTID/PARENTDIR/SORTORDER khi sửa)
    /// và Cửa hàng (DCUAHANG) dùng nền SimpleCatalogView, mở cùng hộp thoại gọn từ Menu / nút Danh mục / --render-screen,
    /// Giá trị mặc định (STABLEDESC.DEFAULTID), cột ảnh (SIMAGEID), lọc ITEMTYPE 1 &amp; 2, quyền và đổi theme.
    /// </summary>
    public static partial class SelfTest
    {
        private static void HopDanhMucD2Tests(string db)
        {
            UserSession savedSession = AppSession.Current;
            ThemeTokens savedTheme = ThemeManager.Current;
            try
            {
                var admin = new UserSession
                {
                    UserId = "selftest_hdmd2",
                    UserName = "selftest_hdmd2",
                    DisplayName = "Selftest HopDanhMuc D2",
                    IsAdmin = true,
                    DatabasePath = db,
                    Permissions = new FunctionPermissions(true)
                };
                AppSession.Current = admin;

                HopDanhMucD2_EntryPointsAndLayout(db, admin);
                HopDanhMucD2_DefaultValueAndPermissions(db, admin);
                HopDanhMucD2_EmployeeFlatAndPreserveHierarchy(db, admin);
                HopDanhMucD2_StoreItemTypeThumbAndTheme(db, admin);
            }
            finally
            {
                ThemeManager.Apply(savedTheme);
                AppSession.Current = savedSession;
            }
        }

        // Spec §5 #1, #2, #3, #8: Menu, CatalogLinks và --render-screen (catalog:DNHANVIEN / catalog:DCUAHANG) mở cùng hộp thoại gọn.
        private static void HopDanhMucD2_EntryPointsAndLayout(string db, UserSession admin)
        {
            VerifySimpleCatalogEntryPoints<EmployeeCatalogView>(
                admin,
                EmployeeText.FunctionName,
                EmployeeText.TableName,
                "NHÂN VIÊN",
                EmployeeText.CatalogSubtitle,
                "Tên nhân viên",
                () => CatalogLinks.Employees(admin, () => new List<LookupItem>()),
                h => EmployeeCatalogView.HostDialogOpenerForTest = h,
                () => EmployeeCatalogView.HostDialogOpenerForTest,
                "Hộp danh mục Đ2 (Nhân viên)");

            var cfgRepo = new ConfigRepository(db);
            var cfgBackups = BackupOpeningConfigs(db, new[] { StoreText.ConfigMultiStoreKey });
            try
            {
                SetOpeningConfigInt(db, cfgRepo, cfgBackups, StoreText.ConfigMultiStoreKey, 30);
                SystemConfig.Reload(db);
                VerifySimpleCatalogEntryPoints<StoreCatalogView>(
                    admin,
                    StoreText.FunctionName,
                    StoreText.TableName,
                    "CỬA HÀNG",
                    StoreText.CatalogSubtitle,
                    "Tên cửa hàng",
                    () => CatalogLinks.Stores(admin, () => new List<LookupItem>()),
                    h => StoreCatalogView.HostDialogOpenerForTest = h,
                    () => StoreCatalogView.HostDialogOpenerForTest,
                    "Hộp danh mục Đ2 (Cửa hàng)");
            }
            finally
            {
                RestoreOpeningConfigs(db, cfgRepo, cfgBackups);
                SystemConfig.Reload(db);
            }
        }

        // Spec §5 #4 & #6: Đặt/xóa trống STABLEDESC.DEFAULTID, chuyển thùng rác & xóa vĩnh viễn tự xóa mặc định, chỉ xem không đổi được mặc định.
        private static void HopDanhMucD2_DefaultValueAndPermissions(string db, UserSession admin)
        {
            string tag = DbHelper.NewId().Substring(0, 8);
            var cfgRepo = new ConfigRepository(db);
            var cfgBackups = BackupOpeningConfigs(db, new[] { EmployeeText.ConfigUseTimekeeperKey });
            var empSvc = new EmployeeService(admin);
            var storeSvc = new StoreService(admin);

            string e1 = null, e2 = null, sKeep = null, s1 = null, s2 = null;
            string oldEmpDef = ReadTableDefaultId(db, EmployeeText.TableName);
            string oldStoreDef = ReadTableDefaultId(db, StoreText.TableName);

            try
            {
                SetOpeningConfigInt(db, cfgRepo, cfgBackups, EmployeeText.ConfigUseTimekeeperKey, 0);

                EmployeeRow rE1 = EmployeeRow.NewDefault();
                rE1.Name = "NV Def A " + tag;
                e1 = empSvc.Save(rE1).SavedId;
                EmployeeRow rE2 = EmployeeRow.NewDefault();
                rE2.Name = "NV Def B " + tag;
                e2 = empSvc.Save(rE2).SavedId;

                sKeep = storeSvc.Save(new StoreRow { Code = "CHDK" + tag, Name = "CH Def Giữ " + tag }).SavedId;
                s1 = storeSvc.Save(new StoreRow { Code = "CHD1" + tag, Name = "CH Def A " + tag }).SavedId;
                s2 = storeSvc.Save(new StoreRow { Code = "CHD2" + tag, Name = "CH Def B " + tag }).SavedId;

                // Kiểm tra user chỉ xem bị chặn đổi mặc định ở tầng dịch vụ.
                var roPerms = new FunctionPermissions(false);
                roPerms.Add("", EmployeeText.FunctionName, RoleModes.View);
                roPerms.Add(StoreText.FunctionId, StoreText.FunctionName, RoleModes.View);
                var roSess = new UserSession { UserId = "u_d2_ro", IsAdmin = false, DatabasePath = db, Permissions = roPerms };
                SetTableDefaultId(db, EmployeeText.TableName, null);
                SetTableDefaultId(db, StoreText.TableName, null);
                new EmployeeService(roSess).SaveDefaultId(e1);
                new StoreService(roSess).SaveDefaultId(s1);
                bool roBlockedSvc = string.IsNullOrEmpty(ReadTableDefaultId(db, EmployeeText.TableName))
                    && string.IsNullOrEmpty(ReadTableDefaultId(db, StoreText.TableName));

                Check("Hộp danh mục Đ2 - quyền Giá trị mặc định: user chỉ Xem không ghi được STABLEDESC.DEFAULTID cho Nhân viên và Cửa hàng",
                    roBlockedSvc,
                    SingleLine("empDef=" + (ReadTableDefaultId(db, EmployeeText.TableName) ?? "null")
                        + ", storeDef=" + (ReadTableDefaultId(db, StoreText.TableName) ?? "null")));

                VerifyDefaultCycle(db, EmployeeText.TableName, () => EmployeeCatalogView.CreateHostDialog(admin, null), e1, e2, "Hộp danh mục Đ2 (Nhân viên)");
                VerifyDefaultCycle(db, StoreText.TableName, () => StoreCatalogView.CreateHostDialog(admin, null), s1, s2, "Hộp danh mục Đ2 (Cửa hàng)");
            }
            finally
            {
                SetTableDefaultId(db, EmployeeText.TableName, oldEmpDef);
                SetTableDefaultId(db, StoreText.TableName, oldStoreDef);
                CleanupRecycleRows(db, EmployeeText.TableName, e1, e2);
                CleanupRecycleRows(db, StoreText.TableName, s1, s2, sKeep);
                storeSvc.RefreshSessionStores();
                RestoreOpeningConfigs(db, cfgRepo, cfgBackups);
            }
        }

        // Spec §4 Q1 & §5 #5: Nhân viên hiện phẳng (loại ITEMTYPE 1,2; hiện NV trong thư mục & gốc),
        // thêm mới để trống PARENTID/PARENTDIR, sửa NV cũ trong thư mục giữ nguyên PARENTID/PARENTDIR/SORTORDER.
        private static void HopDanhMucD2_EmployeeFlatAndPreserveHierarchy(string db, UserSession admin)
        {
            string tag = DbHelper.NewId().Substring(0, 8);
            var cfgRepo = new ConfigRepository(db);
            var cfgBackups = BackupOpeningConfigs(db, new[] { EmployeeText.ConfigUseTimekeeperKey });
            var empSvc = new EmployeeService(admin);
            var empRepo = new EmployeeRepository(db);

            string folderId = null, sepId = null, empInFolderId = null, empRootId = null, newEmpId = null;

            try
            {
                SetOpeningConfigInt(db, cfgRepo, cfgBackups, EmployeeText.ConfigUseTimekeeperKey, 0);

                EmployeeRow folder = EmployeeRow.NewFolder(null);
                folder.Name = "000 TM NV Đ2 " + tag;
                folderId = empSvc.SaveFolder(folder).SavedId;
                sepId = empSvc.AddSeparator(folderId).SavedId;

                EmployeeRow inFolder = EmployeeRow.NewDefault();
                inFolder.Name = "NV Trong Thư Mục Đ2 " + tag;
                inFolder.ParentId = folderId;
                empInFolderId = empSvc.Save(inFolder).SavedId;
                BookingExec(db, "UPDATE DNHANVIEN SET ITEMTYPE = 0 WHERE ID = @I", "@I", empInFolderId);

                EmployeeRow rootEmp = EmployeeRow.NewDefault();
                rootEmp.Name = "NV Gốc Null Đ2 " + tag;
                empRootId = empSvc.Save(rootEmp).SavedId;

                EmployeeRow beforeEdit = empRepo.LoadById(empInFolderId);
                string origParentId = beforeEdit == null ? "" : (beforeEdit.ParentId ?? "");
                string origParentDir = beforeEdit == null ? "" : (beforeEdit.ParentDir ?? "");
                string origSortOrder = beforeEdit == null ? "" : (beforeEdit.SortOrder ?? "");

                List<EmployeeRow> all = empRepo.LoadAll();
                bool repoFlatOk = !all.Exists(x => x.Id == folderId || x.Id == sepId)
                    && all.Exists(x => x.Id == empInFolderId)
                    && all.Exists(x => x.Id == empRootId);
                bool uiFlatOk = VerifySimpleCatalogItemTypeUi(new EmployeeCatalogView(admin), folderId, sepId, empInFolderId, empRootId);

                // Thêm mới từ EmployeeEditDialog (giống nút Thêm của EmployeeCatalogView): PARENTID và PARENTDIR để trống.
                using (var dlgNew = new EmployeeEditDialog(admin, null, false))
                {
                    dlgNew.SuppressPopup = true;
                    ShowDialogOffscreen(dlgNew);
                    try
                    {
                        dlgNew.NameBoxForTest.Text = "NV Mới Phẳng Đ2 " + tag;
                        dlgNew.SaveCloseButtonForTest.PerformClick();
                        Application.DoEvents();
                        newEmpId = dlgNew.SavedId;
                    }
                    finally { dlgNew.Close(); }
                }
                EmployeeRow savedNew = string.IsNullOrEmpty(newEmpId) ? null : empRepo.LoadById(newEmpId);
                bool newEmptyParent = savedNew != null
                    && string.IsNullOrEmpty(savedNew.ParentId)
                    && string.IsNullOrEmpty(savedNew.ParentDir);

                // Sửa NV cũ nằm trong thư mục từ EmployeeEditDialog: giữ nguyên PARENTID, PARENTDIR, SORTORDER.
                using (var dlgEdit = new EmployeeEditDialog(admin, empInFolderId, false))
                {
                    dlgEdit.SuppressPopup = true;
                    ShowDialogOffscreen(dlgEdit);
                    try
                    {
                        dlgEdit.NoteBoxForTest.Text = "Đã sửa trên danh sách phẳng " + tag;
                        dlgEdit.SaveCloseButtonForTest.PerformClick();
                        Application.DoEvents();
                    }
                    finally { dlgEdit.Close(); }
                }
                EmployeeRow afterEdit = empRepo.LoadById(empInFolderId);
                bool preservedTreeCols = afterEdit != null
                    && afterEdit.Note == "Đã sửa trên danh sách phẳng " + tag
                    && afterEdit.ParentId == origParentId && origParentId == folderId
                    && afterEdit.ParentDir == origParentDir && !string.IsNullOrEmpty(origParentDir)
                    && afterEdit.SortOrder == origSortOrder && !string.IsNullOrEmpty(origSortOrder);

                Check("Hộp danh mục Đ2 (Nhân viên phẳng Q1): loại thư mục/phân cách, hiện NV trong thư mục & gốc, thêm mới để trống cha, sửa giữ nguyên PARENTID/PARENTDIR/SORTORDER",
                    repoFlatOk && uiFlatOk && newEmptyParent && preservedTreeCols,
                    SingleLine("repo=" + repoFlatOk + ", ui=" + uiFlatOk + ", newEmpty=" + newEmptyParent + ", keep=" + preservedTreeCols));
            }
            finally
            {
                CleanupRecycleRows(db, EmployeeText.TableName, newEmpId, empInFolderId, empRootId, sepId, folderId);
                RestoreOpeningConfigs(db, cfgRepo, cfgBackups);
            }
        }

        // Lọc ITEMTYPE 1,2 cho Cửa hàng, cột ảnh SIMAGEID cho cả Nhân viên & Cửa hàng, RefreshSessionStores và đổi theme trực tiếp.
        private static void HopDanhMucD2_StoreItemTypeThumbAndTheme(string db, UserSession admin)
        {
            string tag = DbHelper.NewId().Substring(0, 8);
            var catRepo = new CatalogRepository(db);
            var formRepo = new FormRepository(db);
            var cfgRepo = new ConfigRepository(db);
            var storeRepo = new StoreRepository(db);
            var storeSvc = new StoreService(admin);

            string imgId = DbHelper.NewId();
            string sFolder = DbHelper.NewId(), sSep = DbHelper.NewId(), sChild0 = DbHelper.NewId(), sNull = DbHelper.NewId();
            string empImgId = DbHelper.NewId();

            try
            {
                DateTime now = DbHelper.Now();
                byte[] pngBytes = MakeTinyPngBytes();
                BookingExec(db,
                    "INSERT INTO SIMAGE (ID, NAME, IMAGE, STATUS, USERCREATEDID) VALUES (@I, @N, @D, 30, 'selftest_hdmd2')",
                    "@I", imgId, "@N", "Ảnh Đ2 " + tag, "@D", pngBytes);

                BookingExec(db,
                    "INSERT INTO DCUAHANG (ID, CODE, NAME, STATUS, ITEMTYPE, USERCREATEDID, TIMECREATED) VALUES (@I, @C, @N, 30, 1, 'selftest_hdmd2', @T)",
                    "@I", sFolder, "@C", "CHFM" + tag, "@N", "000 TM CH " + tag, "@T", now);
                BookingExec(db,
                    "INSERT INTO DCUAHANG (ID, CODE, NAME, STATUS, ITEMTYPE, USERCREATEDID, TIMECREATED) VALUES (@I, @C, @N, 30, 2, 'selftest_hdmd2', @T)",
                    "@I", sSep, "@C", "CHSP" + tag, "@N", "000 --- CH " + tag, "@T", now);
                BookingExec(db,
                    "INSERT INTO DCUAHANG (ID, CODE, NAME, SIMAGEID, STATUS, ITEMTYPE, USERCREATEDID, TIMECREATED) VALUES (@I, @C, @N, @IMG, 30, 0, 'selftest_hdmd2', @T)",
                    "@I", sChild0, "@C", "CHC0" + tag, "@N", "CH Con0 " + tag, "@IMG", imgId, "@T", now);
                BookingExec(db,
                    "INSERT INTO DCUAHANG (ID, CODE, NAME, STATUS, ITEMTYPE, USERCREATEDID, TIMECREATED) VALUES (@I, @C, @N, 30, NULL, 'selftest_hdmd2', @T)",
                    "@I", sNull, "@C", "CHNL" + tag, "@N", "CH Null " + tag, "@T", now);
                BookingExec(db,
                    "INSERT INTO DNHANVIEN (ID, NAME, SIMAGEID, STATUS, USERCREATEDID, TIMECREATED) VALUES (@I, @N, @IMG, 30, 'selftest_hdmd2', @T)",
                    "@I", empImgId, "@N", "NV Có Ảnh Đ2 " + tag, "@IMG", imgId, "@T", now);

                List<StoreRow> sAll = storeRepo.LoadAll();
                bool sRepoOk = !sAll.Exists(x => x.Id == sFolder || x.Id == sSep) && sAll.Exists(x => x.Id == sChild0) && sAll.Exists(x => x.Id == sNull);
                List<LookupItem> sForm = formRepo.LoadAll(StoreText.TableName);
                bool sFormOk = !sForm.Exists(x => x.Id == sFolder || x.Id == sSep) && sForm.Exists(x => x.Id == sChild0) && sForm.Exists(x => x.Id == sNull);
                string sTid = catRepo.FindIdByTable(StoreText.TableName);
                List<KeyValuePair<string, string>> sCfg = cfgRepo.LoadLookup(sTid, null);
                bool sCfgOk = !sCfg.Exists(x => x.Key == sFolder || x.Key == sSep) && sCfg.Exists(x => x.Key == sChild0) && sCfg.Exists(x => x.Key == sNull);
                bool sUiOk = VerifySimpleCatalogItemTypeUi(new StoreCatalogView(admin), sFolder, sSep, sChild0, sNull);

                Check("Hộp danh mục Đ2 (Cửa hàng) - lọc ITEMTYPE 1,2: loại thư mục/phân cách ở hộp, repo, FormRepository, ConfigRepository; giữ ITEMTYPE 0 và NULL",
                    sRepoOk && sFormOk && sCfgOk && sUiOk,
                    "repo=" + sRepoOk + ", form=" + sFormOk + ", cfg=" + sCfgOk + ", ui=" + sUiOk);

                // Kiểm tra cột ảnh hiển thị thumbnail thật theo SIMAGEID và đổi bảng màu trực tiếp cho cả 2 hộp.
                var themes = new List<ThemeTokens>(BuiltInThemes.All());
                ThemeTokens tA = themes[0];
                ThemeTokens tB = themes.Count > 1 ? themes[1] : themes[0];
                ThemeManager.Apply(tA);
                using (CatalogHostDialog hEmp = EmployeeCatalogView.CreateHostDialog(admin, null))
                using (CatalogHostDialog hStore = StoreCatalogView.CreateHostDialog(admin, null))
                {
                    ShowDialogOffscreen(hEmp);
                    ShowDialogOffscreen(hStore);
                    try
                    {
                        var vEmp = (EmployeeCatalogView)hEmp.ContentViewForTest;
                        var vStore = (StoreCatalogView)hStore.ContentViewForTest;
                        bool empThumbOk = GridRowHasThumbnail(vEmp.GridForTest, empImgId);
                        bool storeThumbOk = GridRowHasThumbnail(vStore.GridForTest, sChild0);

                        ThemeManager.Apply(tB);
                        Application.DoEvents();
                        bool okE = CheckSimpleCatalogHostTheme(hEmp, tB);
                        bool okS = CheckSimpleCatalogHostTheme(hStore, tB);

                        Check("Hộp danh mục Đ2 - cột ảnh SIMAGEID & đổi bảng màu trực tiếp: cả 2 hộp Nhân viên và Cửa hàng hiện ảnh thu nhỏ và đổi đúng màu ThemeTokens",
                            empThumbOk && storeThumbOk && okE && okS,
                            "empImg=" + empThumbOk + ", storeImg=" + storeThumbOk + ", empTheme=" + okE + ", storeTheme=" + okS);
                    }
                    finally { hStore.Close(); hEmp.Close(); }
                }
            }
            finally
            {
                CleanupRecycleRows(db, EmployeeText.TableName, empImgId);
                CleanupRecycleRows(db, StoreText.TableName, sChild0, sNull, sSep, sFolder);
                SafeDeleteById(db, "SIMAGE", imgId);
                storeSvc.RefreshSessionStores();
            }
        }

        private static byte[] MakeTinyPngBytes()
        {
            using (var bmp = new Bitmap(8, 8))
            using (var ms = new MemoryStream())
            {
                bmp.SetPixel(0, 0, Color.Orange);
                bmp.Save(ms, ImageFormat.Png);
                return ms.ToArray();
            }
        }

        private static bool GridRowHasThumbnail(DataGridView grid, string id)
        {
            if (grid == null || string.IsNullOrEmpty(id))
                return false;
            foreach (DataGridViewRow row in grid.Rows)
            {
                if (string.Equals(row.Tag as string, id, StringComparison.Ordinal))
                    return row.Cells[0].Value is Image;
            }
            return false;
        }
    }
}
