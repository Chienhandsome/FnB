using System;
using System.Collections.Generic;
using System.Reflection;
using System.Windows.Forms;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Controls;
using Kazuko_FnB.UI.Dialogs;

namespace Kazuko_FnB.UI.Diagnostics
{
    public static partial class SelfTest
    {
        private static void WarehouseUiTests(string db)
        {
            var repo = new WarehouseRepository(db);
            string tag = DbHelper.NewId().Substring(0, 8);
            string storeId = DbHelper.NewId();
            string areaRefId = DbHelper.NewId();
            string wNeg30Id = DbHelper.NewId();
            string wNeg0Id = DbHelper.NewId();
            string dlgSavedId = null;
            ThemeTokens savedTheme = ThemeManager.Current;
            string savedDefaultId = repo.LoadDefaultId();

            try
            {
                BookingExec(db, "INSERT INTO DCUAHANG (ID, NAME, STATUS, USERCREATEDID) VALUES (@I, @N, 30, 'selftest_kho')",
                    "@I", storeId, "@N", "Cửa Hàng UI " + tag);
                BookingExec(db,
                    "INSERT INTO DKHOHANG (ID, NAME, DCUAHANGID, CHOPHEPAMKHO, NOTE, STATUS, USERCREATEDID, TIMECREATED) " +
                    "VALUES (@I, @N, @S, 30, @NT, 30, 'selftest_kho', @T)",
                    "@I", wNeg30Id, "@N", "Kho Đặng Ánh " + tag, "@S", storeId, "@NT", "Ghi chú 30 " + tag, "@T", DbHelper.Now());
                BookingExec(db,
                    "INSERT INTO DKHOHANG (ID, NAME, DCUAHANGID, CHOPHEPAMKHO, NOTE, STATUS, USERCREATEDID, TIMECREATED) " +
                    "VALUES (@I, @N, @S, 0, @NT, 30, 'selftest_kho', @T)",
                    "@I", wNeg0Id, "@N", "Kho Bình Minh " + tag, "@S", storeId, "@NT", "Ghi chú 0 " + tag, "@T", DbHelper.Now());
                BookingExec(db,
                    "INSERT INTO DKHUVUC (ID, NAME, DKHOHANGID, STATUS, USERCREATEDID) VALUES (@I, @N, @W, 30, 'selftest_kho')",
                    "@I", areaRefId, "@N", "KV Ref UI " + tag, "@W", wNeg0Id);

                string khoTableId = new CatalogRepository(db).FindIdByTable("DKHOHANG");

                TestWarehouseDialogLayoutAndEntryPoints();
                TestWarehouseDefaultAndDeleteBlock(repo, wNeg30Id, wNeg0Id);
                TestWarehouseFolderSeparatorExcluded(db, repo, khoTableId, storeId, tag);
                dlgSavedId = TestWarehouseEditDialogUi(db, repo, storeId, wNeg30Id, tag);
                TestWarehousePermissionsMenuAndReadOnly(db, wNeg30Id);
                TestWarehouseLiveThemeSwitch();
            }
            finally
            {
                repo.SaveDefaultId(savedDefaultId);
                ThemeManager.Apply(savedTheme);
                SafeDeleteById(db, "DKHUVUC", areaRefId);
                if (dlgSavedId != null)
                {
                    BookingExec(db, "DELETE FROM TLUUVET WHERE SODONHANG = @I", "@I", dlgSavedId);
                    SafeDeleteById(db, "DKHOHANG", dlgSavedId);
                }
                BookingExec(db, "DELETE FROM TLUUVET WHERE SODONHANG = @I", "@I", wNeg30Id);
                BookingExec(db, "DELETE FROM TLUUVET WHERE SODONHANG = @I", "@I", wNeg0Id);
                SafeDeleteById(db, "DKHOHANG", wNeg30Id);
                SafeDeleteById(db, "DKHOHANG", wNeg0Id);
                SafeDeleteById(db, "DCUAHANG", storeId);
            }
        }

        // Nghiệm thu #1: Menu và nút "Danh mục" mở cùng hộp gọn WarehouseCatalogView (ảnh + tên, 5 nút, phụ đề, nút Đóng, không cuộn dọc 1366×768).
        private static void TestWarehouseDialogLayoutAndEntryPoints()
        {
            UserSession admin = AppSession.Current;
            MenuNode menuNode = FindMenuLeafByTitle(MainMenuBuilder.Build(admin).Roots, WarehouseText.FunctionName);
            bool menuSameHost = false, linkSameHost = false, layoutOk = false;
            string detail = "";
            Func<IWin32Window, Form, DialogResult> prevModal = ScreenFactory.ModalDialogOpenerForTest;
            Func<IWin32Window, CatalogHostDialog, DialogResult> prevHost = WarehouseCatalogView.HostDialogOpenerForTest;
            try
            {
                ScreenFactory.ModalDialogOpenerForTest = (owner, dlg) =>
                {
                    var host = dlg as CatalogHostDialog;
                    if (host == null) return DialogResult.Cancel;
                    ShowDialogOffscreen(host);
                    try { menuSameHost = InspectWarehouseHost(host, host.ContentViewForTest as WarehouseCatalogView, out layoutOk, out detail); }
                    finally { host.Close(); }
                    return DialogResult.Cancel;
                };
                menuSameHost = menuNode != null && ScreenFactory.TryOpen(null, menuNode, admin) && menuSameHost;

                WarehouseCatalogView.HostDialogOpenerForTest = (owner, host) =>
                {
                    ShowDialogOffscreen(host);
                    try { bool lOk; string d; linkSameHost = InspectWarehouseHost(host, host.ContentViewForTest as WarehouseCatalogView, out lOk, out d); }
                    finally { host.Close(); }
                    return DialogResult.Cancel;
                };
                LookupCatalogLink link = CatalogLinks.Warehouses(admin, () => new List<LookupItem>());
                if (link.OpenCatalog != null) link.OpenCatalog(null);
            }
            finally
            {
                ScreenFactory.ModalDialogOpenerForTest = prevModal;
                WarehouseCatalogView.HostDialogOpenerForTest = prevHost;
            }
            Check("Kho giao-dien (Nghiệm thu 1): Menu và nút Danh mục mở cùng hộp gọn WarehouseCatalogView (ảnh+tên, 5 nút, Đóng, không cuộn dọc 1366×768)",
                menuSameHost && linkSameHost && layoutOk,
                "menu=" + menuSameHost + ", link=" + linkSameHost + ", layout=" + layoutOk + " " + detail);
        }

        private static bool InspectWarehouseHost(CatalogHostDialog host, WarehouseCatalogView view, out bool layoutOk, out string detail)
        {
            layoutOk = false;
            detail = "";
            if (host == null || view == null) return false;
            DataGridView g = view.GridForTest;
            bool colsOk = g.Columns.Count == 2 && g.Columns[0] is DataGridViewImageColumn && g.Columns[1] is DataGridViewTextBoxColumn;
            bool btnsOk = view.AddButtonForTest.Visible && view.RemoveButtonForTest.Visible && view.EditButtonForTest.Visible
                && view.ReloadButtonForTest.Visible && view.TrashButtonForTest.Visible;
            bool chromeOk = host.HeaderDisplayTitleForTest == "KHO HÀNG" && host.SubtitleDisplayForTest == WarehouseText.CatalogSubtitle
                && host.ExitButtonForTest != null && host.ExitButtonForTest.Text == "Đóng";
            bool noScroll = !host.VerticalScroll.Visible && !host.AutoScroll && !view.VerticalScroll.Visible
                && host.Height <= 728 && host.Width <= 1366;
            bool noBtnOverflow = view.TrashButtonForTest.Right <= view.ClientSize.Width + 2;
            layoutOk = colsOk && btnsOk && chromeOk && noScroll && noBtnOverflow;
            detail = "cols=" + g.Columns.Count + ", sz=" + host.Width + "x" + host.Height + ", trashR=" + view.TrashButtonForTest.Right + "/" + view.ClientSize.Width;
            return colsOk && chromeOk;
        }

        // Nghiệm thu #2: Đặt/xóa trống Giá trị mặc định ghi STABLEDESC.DEFAULTID; xóa kho mặc định về trống; xóa vĩnh viễn kho đang dùng bị chặn.
        private static void TestWarehouseDefaultAndDeleteBlock(WarehouseRepository repo, string wNeg30Id, string wNeg0Id)
        {
            using (CatalogHostDialog host = WarehouseCatalogView.CreateHostDialog(AppSession.Current, null))
            {
                var view = (WarehouseCatalogView)host.ContentViewForTest;
                view.SuppressPopupForTest = true;
                ShowDialogOffscreen(host);
                try
                {
                    SelectDefaultComboAndCommit(view.DefaultComboForTest, wNeg30Id);
                    string defSet = repo.LoadDefaultId();

                    SelectDefaultComboAndCommit(view.DefaultComboForTest, null);
                    string defCleared = repo.LoadDefaultId();

                    SelectDefaultComboAndCommit(view.DefaultComboForTest, wNeg0Id);
                    string defBeforeDelete = repo.LoadDefaultId();

                    bool selRef = view.SelectRowByIdForTest(wNeg0Id);
                    view.RemoveButtonForTest.PerformClick();
                    Application.DoEvents();
                    string defAfterDelete = repo.LoadDefaultId();
                    bool comboReset = view.DefaultComboForTest.SelectedIndex == 0;

                    Check("Kho giao-dien (Nghiệm thu 2): đặt và xóa trống Giá trị mặc định cập nhật STABLEDESC.DEFAULTID; xóa kho mặc định về trống",
                        defSet == wNeg30Id && string.IsNullOrEmpty(defCleared)
                        && defBeforeDelete == wNeg0Id && string.IsNullOrEmpty(defAfterDelete) && comboReset,
                        "set=" + (defSet == wNeg30Id) + ", clr=" + string.IsNullOrEmpty(defCleared) + ", afterDel=" + (defAfterDelete ?? "null"));

                    // Xóa vĩnh viễn dòng đang bị DKHUVUC tham chiếu -> chặn, báo (1).
                    string warn = null;
                    using (RecycleBinDialog trash = view.CreateTrashDialogForTest())
                    {
                        trash.SuppressConfirmForTest = true;
                        ShowDialogOffscreen(trash);
                        try
                        {
                            foreach (DataGridViewRow r in trash.GridForTest.Rows)
                                if (string.Equals(r.Tag as string, wNeg0Id, StringComparison.Ordinal))
                                {
                                    trash.GridForTest.CurrentCell = r.Cells[0];
                                    break;
                                }
                            trash.DeleteButtonForTest.PerformClick();
                            Application.DoEvents();
                            warn = trash.LastErrorForTest ?? view.LastMessageForTest;
                        }
                        finally { trash.Close(); }
                    }
                    bool stillThere = repo.LoadById(wNeg0Id) != null;
                    Check("Kho §7/Q1 (AC4 UI thùng rác chặn xóa vĩnh viễn kho có tham chiếu): hiện cảnh báo có số tham chiếu và giữ nguyên dòng",
                        selRef && stillThere && !string.IsNullOrEmpty(warn) && warn.IndexOf("(1)", StringComparison.Ordinal) >= 0,
                        SingleLine(warn));
                }
                finally { host.Close(); }
            }
        }

        // Nghiệm thu #3: CSDL có thư mục (ITEMTYPE=1) và phân cách (ITEMTYPE=2): bỏ qua ở hộp kho và mọi ô chọn/lọc; kho con trong thư mục vẫn hiện.
        private static void TestWarehouseFolderSeparatorExcluded(string db, WarehouseRepository repo, string khoTableId, string storeId, string tag)
        {
            string folderId = DbHelper.NewId();
            string sepId = DbHelper.NewId();
            string childId = DbHelper.NewId();
            int countBefore = DbHelper.Read(db, conn => WarehouseRepository.CountActiveIn(conn, null));
            try
            {
                BookingExec(db,
                    "INSERT INTO DKHOHANG (ID, NAME, STATUS, ITEMTYPE, USERCREATEDID, TIMECREATED) " +
                    "VALUES (@I, @N, 30, 1, 'selftest_kho', @T)",
                    "@I", folderId, "@N", "000 Thư mục kho " + tag, "@T", DbHelper.Now());
                BookingExec(db,
                    "INSERT INTO DKHOHANG (ID, NAME, STATUS, ITEMTYPE, USERCREATEDID, TIMECREATED) " +
                    "VALUES (@I, @N, 30, 2, 'selftest_kho', @T)",
                    "@I", sepId, "@N", "000 --- Phân cách " + tag, "@T", DbHelper.Now());
                BookingExec(db,
                    "INSERT INTO DKHOHANG (ID, NAME, DCUAHANGID, PARENTID, STATUS, ITEMTYPE, USERCREATEDID, TIMECREATED) " +
                    "VALUES (@I, @N, @S, @P, 30, 0, 'selftest_kho', @T)",
                    "@I", childId, "@N", "Kho trong thư mục " + tag, "@S", storeId, "@P", folderId, "@T", DbHelper.Now());

                bool repoOk = !repo.LoadAll().Exists(w => w.Id == folderId || w.Id == sepId)
                    && repo.LoadAll().Exists(w => w.Id == childId);
                List<LookupItem> storeWh = new StoreRepository(db).LoadActiveWarehouses();
                bool storeOk = !storeWh.Exists(w => w.Id == folderId || w.Id == sepId) && storeWh.Exists(w => w.Id == childId);
                List<WarehouseRow> purWh = new PurchaseRepository(db).LoadAllowedWarehouses("selftest_kho", true, null);
                bool purOk = !purWh.Exists(w => w.Id == folderId || w.Id == sepId) && purWh.Exists(w => w.Id == childId);
                List<SqlReportLookupItem> repWh = new SqlReportRepository(db).LoadLookupItems(WarehouseText.TableName);
                bool repOk = !repWh.Exists(w => w.Id == folderId || w.Id == sepId) && repWh.Exists(w => w.Id == childId);
                List<LookupItem> formWh = new FormRepository(db).LoadAll(WarehouseText.TableName);
                bool formOk = !formWh.Exists(w => w.Id == folderId || w.Id == sepId) && formWh.Exists(w => w.Id == childId);
                List<KeyValuePair<string, string>> cfgWh = new ConfigRepository(db).LoadLookup(khoTableId, null);
                bool cfgOk = !cfgWh.Exists(w => w.Key == folderId || w.Key == sepId) && cfgWh.Exists(w => w.Key == childId);

                string firstWh = DbHelper.Read(db, conn => ServiceOrderRepository.ResolveWarehouseIdIn(conn, null, null));
                bool firstOk = firstWh != folderId && firstWh != sepId;
                int countAfter = DbHelper.Read(db, conn => WarehouseRepository.CountActiveIn(conn, null));
                bool countOk = countAfter == countBefore + 1;

                bool uiOk = false;
                using (var host = MakeOffscreenHost())
                {
                    var view = new WarehouseCatalogView(AppSession.Current) { Dock = DockStyle.Fill };
                    host.Controls.Add(view);
                    host.Show();
                    Application.DoEvents();
                    try
                    {
                        bool hasBadGrid = false, hasChildGrid = false;
                        foreach (DataGridViewRow r in view.GridForTest.Rows)
                        {
                            string rid = r.Tag as string;
                            if (rid == folderId || rid == sepId) hasBadGrid = true;
                            if (rid == childId) hasChildGrid = true;
                        }
                        bool hasBadDef = false, hasChildDef = false;
                        foreach (object obj in view.DefaultComboForTest.Items)
                        {
                            var li = obj as LookupItem;
                            if (li == null) continue;
                            if (li.Id == folderId || li.Id == sepId) hasBadDef = true;
                            if (li.Id == childId) hasChildDef = true;
                        }
                        uiOk = !hasBadGrid && hasChildGrid && !hasBadDef && hasChildDef;
                    }
                    finally { host.Close(); }
                }

                Check("Kho giao-dien (Nghiệm thu 3): bỏ qua dòng thư mục/phân cách (ITEMTYPE 1,2) ở hộp kho, mọi ô chọn/bộ lọc, CountActiveIn và ResolveWarehouseIdIn; kho trong thư mục vẫn hiện",
                    repoOk && storeOk && purOk && repOk && formOk && cfgOk && firstOk && countOk && uiOk,
                    "repo=" + repoOk + ", store=" + storeOk + ", pur=" + purOk + ", rep=" + repOk + ", form=" + formOk + ", cfg=" + cfgOk + ", first=" + firstOk + ", cnt=" + countOk + ", ui=" + uiOk);
            }
            finally
            {
                SafeDeleteById(db, "DKHOHANG", childId);
                SafeDeleteById(db, "DKHOHANG", sepId);
                SafeDeleteById(db, "DKHOHANG", folderId);
            }
        }

        private static string TestWarehouseEditDialogUi(
            string db, WarehouseRepository repo, string storeId, string existingNeg30Id, string tag)
        {
            string savedId = null;
            var sess = new UserSession
            {
                UserId = "selftest_kho",
                UserName = "selftest_kho",
                DisplayName = "Selftest Kho",
                IsAdmin = true,
                DatabasePath = db,
                Permissions = new FunctionPermissions(true),
                CurrentStore = new StoreRecord { Id = storeId, Name = "Cửa Hàng UI " + tag }
            };

            using (var dlg = new WarehouseEditDialog(sess, null, false))
            {
                dlg.SuppressPopup = true;
                ShowDialogOffscreen(dlg);
                try
                {
                    bool hasAllowNegOff = dlg.AllowNegBoxForTest.Visible && !dlg.AllowNegBoxForTest.Checked;
                    bool storePreset = dlg.StoreComboForTest.SelectedId == storeId;
                    bool labelsOk = dlg.FieldLabelsForTest.Count == 4;
                    foreach (Label lbl in dlg.FieldLabelsForTest)
                        if (TextRenderer.MeasureText(lbl.Text, lbl.Font).Width > lbl.Width)
                            labelsOk = false;
                    bool noScroll = !dlg.VerticalScroll.Visible && !dlg.AutoScroll && dlg.Height <= 728 && dlg.Width <= 1366;
                    float scale = dlg.DeviceDpi / 96f;
                    bool fits150 = (dlg.ClientSize.Height / scale) * 1.5f <= 700f && (dlg.ClientSize.Width / scale) * 1.5f <= 1300f;

                    dlg.NameBoxForTest.Text = "Kho Dialog Mới " + tag;
                    dlg.NoteBoxForTest.Text = "Tạo qua nút Lưu";
                    Application.DoEvents();
                    dlg.SaveCloseButtonForTest.PerformClick();
                    Application.DoEvents();
                    savedId = dlg.SavedId;

                    WarehouseRow back = savedId == null ? null : repo.LoadById(savedId);
                    Check("Kho §7 (AC1/AC3/AC6 WarehouseEditDialog thêm mới): ô âm kho mặc định tắt, Cửa hàng chọn sẵn, không cắt nhãn/cuộn dọc 1366×768, bấm Lưu ghi CHOPHEPAMKHO=0",
                        hasAllowNegOff && storePreset && labelsOk && noScroll && fits150
                        && back != null && back.Status == 30 && back.StoreId == storeId && back.AllowNegativeStock == 0,
                        SingleLine(dlg.LastErrorForTest ?? ("allowNegOff=" + hasAllowNegOff + ", preset=" + storePreset + ", lbl=" + labelsOk + ", fits150=" + fits150)));
                }
                finally { dlg.Close(); }
            }

            using (var dlgEdit = new WarehouseEditDialog(sess, existingNeg30Id, false))
            {
                dlgEdit.SuppressPopup = true;
                ShowDialogOffscreen(dlgEdit);
                try
                {
                    dlgEdit.NoteBoxForTest.Text = "Đã sửa qua dialog " + tag;
                    Application.DoEvents();
                    dlgEdit.SaveCloseButtonForTest.PerformClick();
                    Application.DoEvents();

                    WarehouseRow back30 = repo.LoadById(existingNeg30Id);
                    Check("Kho §7/Q2 (AC3 WarehouseEditDialog sửa kho cũ): bấm Lưu giữ nguyên CHOPHEPAMKHO=30 và cập nhật ghi chú",
                        back30 != null && back30.AllowNegativeStock == 30 && back30.Note == "Đã sửa qua dialog " + tag,
                        SingleLine(dlgEdit.LastErrorForTest ?? ("neg=" + (back30 == null ? -1 : back30.AllowNegativeStock))));
                }
                finally { dlgEdit.Close(); }
            }

            return savedId;
        }

        private static void TestWarehousePermissionsMenuAndReadOnly(string db, string sampleWarehouseId)
        {
            UserSession prev = AppSession.Current;
            try
            {
                // Mức 112 (Thủ kho): Thêm/Sửa hiện, Xóa/Thùng rác ẩn.
                var perms112 = new FunctionPermissions(false);
                perms112.Add(WarehouseText.FunctionId, WarehouseText.FunctionName, RoleModes.View | RoleModes.Edit | RoleModes.Add);
                var sess112 = new UserSession { UserId = "u_112", IsAdmin = false, DatabasePath = db, Permissions = perms112 };
                AppSession.Current = sess112;
                using (var host = MakeOffscreenHost())
                {
                    var view = new WarehouseCatalogView(sess112) { Dock = DockStyle.Fill };
                    host.Controls.Add(view);
                    host.Show();
                    Application.DoEvents();
                    Check("Kho §7 (AC5 quyền mức 112 Thủ kho trên UI): hiện nút Thêm và Sửa, ẩn nút Xóa và Thùng rác",
                        view.AddButtonForTest.Visible && view.EditButtonForTest.Visible
                        && !view.RemoveButtonForTest.Visible && !view.TrashButtonForTest.Visible,
                        "add=" + view.AddButtonForTest.Visible + ", edit=" + view.EditButtonForTest.Visible + ", del=" + view.RemoveButtonForTest.Visible);
                    host.Close();
                }

                // Mức 16 (Chỉ Xem): ẩn Thêm/Sửa/Xóa/Thùng rác, khóa Giá trị mặc định; nhấp đôi mở hộp thoại chỉ đọc (Q4).
                var permsView = new FunctionPermissions(false);
                permsView.Add(WarehouseText.FunctionId, WarehouseText.FunctionName, RoleModes.View);
                var sessView = new UserSession { UserId = "u_view", IsAdmin = false, DatabasePath = db, Permissions = permsView };
                AppSession.Current = sessView;
                using (var host = MakeOffscreenHost())
                {
                    var view = new WarehouseCatalogView(sessView) { Dock = DockStyle.Fill };
                    host.Controls.Add(view);
                    host.Show();
                    Application.DoEvents();

                    bool hiddenCrud = !view.AddButtonForTest.Visible && !view.EditButtonForTest.Visible
                        && !view.RemoveButtonForTest.Visible && !view.TrashButtonForTest.Visible
                        && !view.DefaultComboForTest.Enabled;
                    bool roOpened = false, roLocked = false, roNoSave = false;
                    view.EditDialogOpenerForTest = dlg =>
                    {
                        dlg.SuppressPopup = true;
                        ShowDialogOffscreen(dlg);
                        try
                        {
                            roOpened = dlg.IsReadOnlyForTest;
                            roLocked = dlg.NameBoxForTest.ReadOnly && !dlg.ImageComboForTest.Enabled
                                && !dlg.StoreComboForTest.Enabled && dlg.NoteBoxForTest.ReadOnly;
                            roNoSave = !dlg.SaveButtonForTest.Visible && !dlg.SaveNewButtonForTest.Visible
                                && !dlg.SaveCloseButtonForTest.Visible && dlg.CloseButtonForTest.Visible;
                        }
                        finally { dlg.Close(); }
                        return DialogResult.Cancel;
                    };
                    if (view.SelectRowByIdForTest(sampleWarehouseId) && view.GridForTest.CurrentRow != null)
                        InvokeGridDoubleClick(view.GridForTest, 1, view.GridForTest.CurrentRow.Index);

                    Check("Kho §7/Q4 (AC5 chỉ có quyền Xem): ẩn Thêm/Sửa/Xóa/Thùng rác, khóa Mặc định và nhấp đôi mở hộp thoại chỉ đọc",
                        hiddenCrud && roOpened && roLocked && roNoSave,
                        "hidden=" + hiddenCrud + ", ro=" + roOpened + ", locked=" + roLocked + ", noSave=" + roNoSave);
                    host.Close();
                }

                // Mức 0: ẩn menu; Admin: thấy menu KHO HÀNG > Danh mục kho hàng và CreateView trả WarehouseCatalogView.
                var sess0 = new UserSession { UserId = "u_0", IsAdmin = false, DatabasePath = db, Permissions = new FunctionPermissions(false) };
                MenuNode deniedNode = FindMenuLeafByTitle(MainMenuBuilder.Build(sess0).Roots, WarehouseText.FunctionName);

                var adminSess = new UserSession { UserId = "u_adm", IsAdmin = true, DatabasePath = db, Permissions = new FunctionPermissions(true) };
                AppSession.Current = adminSess;
                MenuNode adminNode = FindMenuLeafByTitle(MainMenuBuilder.Build(adminSess).Roots, WarehouseText.FunctionName);
                bool openedWarehouseView = false;
                if (adminNode != null)
                {
                    using (Control created = ScreenFactory.CreateView(adminNode, adminSess))
                        openedWarehouseView = created is WarehouseCatalogView;
                }
                Check("Kho §7 (AC5 menu KHO HÀNG > Danh mục kho hàng): mức 0 không thấy menu; Admin CreateView trả WarehouseCatalogView",
                    deniedNode == null && adminNode != null && openedWarehouseView,
                    "deniedNull=" + (deniedNode == null) + ", adminNode=" + (adminNode != null) + ", view=" + openedWarehouseView);
            }
            finally
            {
                AppSession.Current = prev;
            }
        }

        private static void TestWarehouseLiveThemeSwitch()
        {
            var themes = new List<ThemeTokens>(BuiltInThemes.All());
            ThemeTokens tA = themes[0];
            ThemeTokens tB = themes.Count > 1 ? themes[1] : themes[0];
            ThemeManager.Apply(tA);
            using (CatalogHostDialog host = WarehouseCatalogView.CreateHostDialog(AppSession.Current, null))
            using (var dlg = new WarehouseEditDialog(AppSession.Current, null, false))
            {
                var view = (WarehouseCatalogView)host.ContentViewForTest;
                ShowDialogOffscreen(host);
                dlg.SuppressPopup = true;
                ShowDialogOffscreen(dlg);
                try
                {
                    ThemeManager.Apply(tB);
                    Application.DoEvents();
                    DataGridView g = view.GridForTest;
                    bool cellColorOk = g.Rows.Count == 0
                        || (g.Rows[0].Cells[1].InheritedStyle.BackColor == ThemeApplier.GridRowBack(tB)
                            && g.Rows[0].Cells[1].InheritedStyle.SelectionBackColor == ThemeApplier.GridSelectionBack(tB));
                    bool hostColorOk = host.BackColor == tB.Background && g.BackgroundColor == tB.Surface
                        && g.DefaultCellStyle.SelectionBackColor == ThemeApplier.GridSelectionBack(tB) && cellColorOk;
                    bool dlgColorOk = dlg.BackColor == tB.Background && dlg.ErrorLabelForTest.ForeColor == tB.Danger
                        && dlg.StoreComboForTest.BackColor == tB.Surface;
                    Check("Kho §7 (AC6 đổi bảng màu trực tiếp): hộp danh mục, ô lưới và WarehouseEditDialog đổi đúng màu thực theo ThemeTokens",
                        hostColorOk && dlgColorOk, "host=" + hostColorOk + ", cell=" + cellColorOk + ", dlg=" + dlgColorOk);
                }
                finally { dlg.Close(); host.Close(); }
            }
        }

        private static void SelectDefaultComboAndCommit(ComboBox combo, string id)
        {
            for (int i = 0; i < combo.Items.Count; i++)
            {
                var item = combo.Items[i] as LookupItem;
                if (item != null && string.Equals(item.Id ?? "", id ?? "", StringComparison.Ordinal))
                {
                    combo.SelectedIndex = i;
                    MethodInfo mi = typeof(ComboBox).GetMethod("OnSelectionChangeCommitted", BindingFlags.Instance | BindingFlags.NonPublic);
                    if (mi != null) mi.Invoke(combo, new object[] { EventArgs.Empty });
                    Application.DoEvents();
                    return;
                }
            }
        }

        private static bool HasControlOfType<T>(Control root) where T : Control
        {
            foreach (Control c in root.Controls)
            {
                if (c is T || HasControlOfType<T>(c))
                    return true;
            }
            return false;
        }
    }
}
