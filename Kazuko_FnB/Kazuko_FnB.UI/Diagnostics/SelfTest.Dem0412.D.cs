using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Windows.Forms;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.UI.Controls;
using Kazuko_FnB.UI.Dialogs;

namespace Kazuko_FnB.UI.Diagnostics
{
    /// <summary>
    /// Selftest tiêu chí D1–D4 của docs/specs/ghi-chu-va-nut.md:
    /// D1: quản trị cây DGHICHUPHACHE trong LineNoteDialog (admin vs user thường);
    /// D2: bỏ mục In (Ctrl+P) ở hộp Mặt hàng, Khu vực, Bàn;
    /// D3: nút Xuất excel tab Định lượng (có/không quyền Xem giá nhập);
    /// D4: DetailGridMenu (tắt Tìm kiếm, mở hộp Thuộc tính đúng bản ghi).
    /// </summary>
    public static partial class SelfTest
    {
        private static void Dem0412GhiChuVaNutTests(string db)
        {
            string tag = Guid.NewGuid().ToString("N").Substring(0, 6).ToUpperInvariant();
            string dbDir = Path.GetDirectoryName(Path.GetFullPath(db)) ?? ".";
            string tempRoot = Path.Combine(dbDir, "st-dem0412-d-" + tag);

            try
            {
                Directory.CreateDirectory(tempRoot);
                Dem0412_TestD1_LineNoteTreeCrud(db, tag);
                Dem0412_TestD2_NoPrintInEditDialogs(db);
                Dem0412_TestD3_ExportRecipeExcel(db, tag, tempRoot);
                Dem0412_TestD4_DetailGridMenuProperties(db, tag);
            }
            catch (Exception ex)
            {
                Check("Đêm 04/12 D1–D4: ngoại lệ không mong đợi", false, SingleLine(ex.GetType().Name + ": " + ex.Message));
            }
            finally
            {
                TryDeleteDirectoryRecursive(tempRoot);
            }
        }

        private static void Dem0412_TestD1_LineNoteTreeCrud(string db, string tag)
        {
            var repo = new LineNoteRepository(db);
            var adminSession = new UserSession
            {
                UserId = "selftest_d1",
                UserName = "admin_d1",
                DisplayName = "Admin D1",
                IsAdmin = true,
                DatabasePath = db,
                Permissions = new FunctionPermissions(true)
            };
            var staffSession = new UserSession
            {
                UserId = "selftest_d1_staff",
                UserName = "staff_d1",
                DisplayName = "Nhân viên D1",
                IsAdmin = false,
                DatabasePath = db,
                Permissions = new FunctionPermissions(false)
            };

            string rootName = "ST_D1_ROOT_" + tag;
            string child1Name = "ST_D1_C1_" + tag;
            string child2Name = "ST_D1_C2_" + tag;
            string child1Renamed = "ST_D1_C1_REN_" + tag;
            string keepRootName = "ST_D1_KEEP_" + tag;
            string keepChildName = "ST_D1_KEEP_SUB_" + tag;

            try
            {
                bool adminUiOk = false;
                bool crudOk = false;
                bool deleteConfirmHas2 = false;
                bool reloadOrderOk = false;
                string detail = "";

                using (var dlg = new LineNoteDialog(db, true, adminSession, "Trà đào", "", repo.LoadAll()))
                {
                    dlg.StartPosition = FormStartPosition.Manual;
                    dlg.ShowInTaskbar = false;
                    dlg.Location = new Point(-20000, -20000);
                    dlg.Show();
                    Application.DoEvents();
                    try
                    {
                        ThemedContextMenu menu = dlg.TreeMenuForTest;
                        adminUiOk = dlg.TreeHintLabelForTest != null
                            && dlg.TreeHintLabelForTest.Text == LineNoteDialog.AdminTreeHintText
                            && menu != null
                            && FindMenuItem(menu, "Thêm mới") != null
                            && FindMenuItem(menu, "Thêm con") != null
                            && FindMenuItem(menu, "Đổi tên") != null
                            && FindMenuItem(menu, "Xóa") != null
                            && FindMenuItem(menu, "Làm mới") != null;

                        // Thêm nút gốc
                        dlg.PromptNameOverrideForTest = (t, p, i) => rootName;
                        FindMenuItem(menu, "Thêm mới").PerformClick();
                        TreeNode rootNode = FindTreeNodeByText(dlg.NoteTree.Nodes, rootName);

                        // Thêm 2 nút con dưới nút gốc
                        dlg.NoteTree.SelectedNode = rootNode;
                        dlg.PromptNameOverrideForTest = (t, p, i) => child1Name;
                        FindMenuItem(menu, "Thêm con").PerformClick();
                        rootNode = FindTreeNodeByText(dlg.NoteTree.Nodes, rootName);
                        dlg.NoteTree.SelectedNode = rootNode;
                        dlg.PromptNameOverrideForTest = (t, p, i) => child2Name;
                        FindMenuItem(menu, "Thêm con").PerformClick();

                        // Đổi tên con 1
                        TreeNode c1Node = FindTreeNodeByText(dlg.NoteTree.Nodes, child1Name);
                        dlg.NoteTree.SelectedNode = c1Node;
                        dlg.PromptNameOverrideForTest = (t, p, i) => child1Renamed;
                        FindMenuItem(menu, "Đổi tên").PerformClick();
                        bool renamedInTree = FindTreeNodeByText(dlg.NoteTree.Nodes, child1Renamed) != null;

                        // Xóa nhánh gốc có 2 con -> chuyển cả 3 nút vào thùng rác (STATUS = -30) và hỏi đúng số lượng (3)
                        rootNode = FindTreeNodeByText(dlg.NoteTree.Nodes, rootName);
                        string rootId = rootNode == null ? "" : ((LineNoteNode)rootNode.Tag).Id;
                        dlg.NoteTree.SelectedNode = rootNode;
                        dlg.ConfirmDeleteOverrideForTest = msg => true;
                        FindMenuItem(menu, "Xóa").PerformClick();

                        deleteConfirmHas2 = dlg.LastConfirmMessageForTest == RecycleText.MoveConfirm(3);
                        int remainAfterDelete = BookingCount(db,
                            "SELECT COUNT(*) FROM DGHICHUPHACHE WHERE STATUS = 30 AND (NAME IN (@A, @B, @C, @D) OR ID = @R)",
                            "@A", rootName, "@B", child1Name, "@C", child2Name, "@D", child1Renamed, "@R", rootId);
                        int recycledCount = BookingCount(db,
                            "SELECT COUNT(*) FROM DGHICHUPHACHE WHERE STATUS = -30 AND (NAME IN (@A, @B, @C, @D) OR ID = @R)",
                            "@A", rootName, "@B", child1Name, "@C", child2Name, "@D", child1Renamed, "@R", rootId);

                        // Thêm lại 1 gốc + 1 con để kiểm nạp lại DB đúng cha-con và thứ tự
                        dlg.PromptNameOverrideForTest = (t, p, i) => keepRootName;
                        FindMenuItem(menu, "Thêm mới").PerformClick();
                        TreeNode keepRoot = FindTreeNodeByText(dlg.NoteTree.Nodes, keepRootName);
                        dlg.NoteTree.SelectedNode = keepRoot;
                        dlg.PromptNameOverrideForTest = (t, p, i) => keepChildName;
                        FindMenuItem(menu, "Thêm con").PerformClick();

                        List<LineNoteNode> dbNodes = repo.LoadAll();
                        LineNoteNode kr = dbNodes.Find(x => x.Name == keepRootName);
                        LineNoteNode kc = dbNodes.Find(x => x.Name == keepChildName);
                        reloadOrderOk = kr != null && kc != null && kc.ParentId == kr.Id;
                        crudOk = renamedInTree && remainAfterDelete == 0 && recycledCount == 3;
                        detail = "adminUi=" + adminUiOk + ", renamed=" + renamedInTree + ", remain=" + remainAfterDelete
                            + ", recycled=" + recycledCount + ", confirm=" + deleteConfirmHas2 + ", reload=" + reloadOrderOk;
                    }
                    finally { dlg.Close(); }
                }

                // Tài khoản thường: không có menu quản trị, vẫn nạp cây và chọn ghi chú điền vào ô bình thường.
                bool staffOk = false;
                List<LineNoteNode> currentNodes = repo.LoadAll();
                using (var staffDlg = new LineNoteDialog(db, false, staffSession, "Trà đào", "", currentNodes))
                {
                    staffDlg.StartPosition = FormStartPosition.Manual;
                    staffDlg.ShowInTaskbar = false;
                    staffDlg.Location = new Point(-20000, -20000);
                    staffDlg.Show();
                    Application.DoEvents();
                    try
                    {
                        bool noMenu = staffDlg.TreeMenuForTest == null && staffDlg.NoteTree.ContextMenuStrip == null;
                        TreeNode target = FindTreeNodeByText(staffDlg.NoteTree.Nodes, keepChildName);
                        if (target != null)
                        {
                            staffDlg.NoteBox.Text = target.Text;
                        }
                        staffOk = noMenu && target != null && staffDlg.Result == keepChildName;
                        detail += ", staff=" + staffOk;
                    }
                    finally { staffDlg.Close(); }
                }

                Check("D1 Ghi chú dòng (DGHICHUPHACHE): admin thêm gốc/con/đổi tên/xóa nhánh nêu đúng số con & đọc lại DB; user thường không có menu quản trị",
                    adminUiOk && crudOk && deleteConfirmHas2 && reloadOrderOk && staffOk, SingleLine(detail));
            }
            finally
            {
                BookingExec(db, "DELETE FROM DGHICHUPHACHE WHERE USERCREATEDID = 'selftest_d1'");
            }
        }

        private static void Dem0412_TestD2_NoPrintInEditDialogs(string db)
        {
            UserSession saved = AppSession.Current;
            try
            {
                AppSession.Current = new UserSession
                {
                    UserId = "selftest", UserName = "selftest", DisplayName = "selftest",
                    IsAdmin = true, DatabasePath = db, Permissions = new FunctionPermissions(true)
                };

                bool prodOk = false, areaOk = false, roomOk = false;
                using (var dlg = new ProductEditDialog(AppSession.Current, null, null, null))
                {
                    prodOk = !MenuHasPrintShortcut(dlg.ShortcutsMenuForTest)
                        && (dlg.SubtitleTextForTest ?? "").IndexOf("Ctrl+P", StringComparison.OrdinalIgnoreCase) < 0;
                }
                using (var dlg = new AreaEditDialog(AppSession.Current, null, null))
                {
                    areaOk = !MenuHasPrintShortcut(dlg.ShortcutsMenuForTest)
                        && (dlg.SubtitleTextForTest ?? "").IndexOf("Ctrl+P", StringComparison.OrdinalIgnoreCase) < 0;
                }
                using (var dlg = new RoomEditDialog(AppSession.Current, null, null, null))
                {
                    roomOk = !MenuHasPrintShortcut(dlg.ShortcutsMenuForTest)
                        && (dlg.SubtitleTextForTest ?? "").IndexOf("Ctrl+P", StringComparison.OrdinalIgnoreCase) < 0;
                }

                Check("D2 Bỏ nút In (Ctrl+P) trong menu Phím tắt và phụ đề của hộp Mặt hàng, Khu vực, Bàn",
                    prodOk && areaOk && roomOk,
                    "prod=" + prodOk + ", area=" + areaOk + ", room=" + roomOk);
            }
            finally
            {
                AppSession.Current = saved;
            }
        }

        private static void Dem0412_TestD3_ExportRecipeExcel(string db, string tag, string tempRoot)
        {
            UserSession saved = AppSession.Current;
            string groupId = DbHelper.NewId();
            string unitId = DbHelper.NewId();
            string mat1Id = DbHelper.NewId();
            string mat2Id = DbHelper.NewId();
            string prodId = DbHelper.NewId();
            string rec1Id = DbHelper.NewId();
            string rec2Id = DbHelper.NewId();
            string xlsAdmin = Path.Combine(tempRoot, "recipe-admin.xls");
            string xlsNoPrice = Path.Combine(tempRoot, "recipe-noprice.xls");

            try
            {
                BookingExec(db, "INSERT INTO DNHOMMATHANG (ID, NAME, STATUS, USERCREATEDID, SORTORDER, PARENTID, PARENTDIR, ITEMTYPE) VALUES (@I, @N, 30, 'selftest', 'ZZZZ', '', '', 0)",
                    "@I", groupId, "@N", "Nhom D3 " + tag);
                BookingExec(db, "INSERT INTO DDONVITINH (ID, NAME, STATUS, USERCREATEDID, SORTORDER, PARENTID, PARENTDIR, ITEMTYPE) VALUES (@I, @N, 30, 'selftest', 'ZZZZ', '', '', 0)",
                    "@I", unitId, "@N", "LyD3_" + tag);
                BookingExec(db,
                    "INSERT INTO DMATHANG (ID, CODE, NAME, DNHOMMATHANGID, DDONVITINHID, DLOAIMATHANGID, GIABAN, GIANHAP, GIAVON, STATUS, USERCREATEDID) " +
                    "VALUES (@I, @C, @N, @G, @U, '2', 0, 12345, 11111, 30, 'selftest')",
                    "@I", mat1Id, "@C", "M1D3" + tag, "@N", "Cà phê hạt D3 " + tag, "@G", groupId, "@U", unitId);
                BookingExec(db,
                    "INSERT INTO DMATHANG (ID, CODE, NAME, DNHOMMATHANGID, DDONVITINHID, DLOAIMATHANGID, GIABAN, GIANHAP, GIAVON, STATUS, USERCREATEDID) " +
                    "VALUES (@I, @C, @N, @G, @U, '2', 0, 6789, 5555, 30, 'selftest')",
                    "@I", mat2Id, "@C", "M2D3" + tag, "@N", "Sữa đặc D3 " + tag, "@G", groupId, "@U", unitId);
                BookingExec(db,
                    "INSERT INTO DMATHANG (ID, CODE, NAME, DNHOMMATHANGID, DDONVITINHID, DLOAIMATHANGID, GIABAN, GIANHAP, GIAVON, STATUS, USERCREATEDID) " +
                    "VALUES (@I, @C, @N, @G, @U, '1', 35000, 0, 0, 30, 'selftest')",
                    "@I", prodId, "@C", "PD3" + tag, "@N", "Cà phê sữa D3 " + tag, "@G", groupId, "@U", unitId);
                BookingExec(db,
                    "INSERT INTO DDINHLUONG (ID, STATUS, USERCREATEDID, TIMECREATED, DMATHANGID, SOLUONG, DVATTUID) VALUES (@I, 30, 'selftest', @T, @P, 2, @M)",
                    "@I", rec1Id, "@T", DbHelper.Now(), "@P", prodId, "@M", mat1Id);
                BookingExec(db,
                    "INSERT INTO DDINHLUONG (ID, STATUS, USERCREATEDID, TIMECREATED, DMATHANGID, SOLUONG, DVATTUID) VALUES (@I, 30, 'selftest', @T, @P, 0.5, @M)",
                    "@I", rec2Id, "@T", DbHelper.Now(), "@P", prodId, "@M", mat2Id);

                // 1. Có quyền Xem giá nhập -> xuất đủ 7 cột + tên vật tư thật (không phải GUID).
                var adminSession = new UserSession
                {
                    UserId = "selftest", UserName = "selftest", DisplayName = "selftest",
                    IsAdmin = true, DatabasePath = db, Permissions = new FunctionPermissions(true)
                };
                AppSession.Current = adminSession;
                bool adminOk = false;
                using (var dlg = new ProductEditDialog(adminSession, prodId, groupId, null))
                {
                    dlg.StartPosition = FormStartPosition.Manual;
                    dlg.ShowInTaskbar = false;
                    dlg.Location = new Point(-20000, -20000);
                    dlg.Show();
                    dlg.TabsForTest.SelectedTab = dlg.RecipeTabForTest;
                    Application.DoEvents();
                    try
                    {
                        var rec = new GridExportOutputRecorder { NextSavePath = xlsAdmin, ConfirmOpenResult = false };
                        dlg.GridExportOutputForTest = rec;
                        dlg.ExportRecipeButtonForTest.PerformClick();
                        if (File.Exists(xlsAdmin))
                        {
                            XlsSheetSnapshot snap = ReadFirstXlsSheet(xlsAdmin);
                            adminOk = snap.ColCount == 7
                                && snap.RowCount == 3
                                && XlsSheetContainsSubstring(snap, "Cà phê hạt D3 " + tag)
                                && XlsSheetContainsSubstring(snap, "Sữa đặc D3 " + tag)
                                && !XlsSheetContainsSubstring(snap, mat1Id)
                                && XlsSheetContainsSubstring(snap, "Giá nhập")
                                && XlsSheetContainsSubstring(snap, "Giá vốn");
                        }
                    }
                    finally { dlg.Close(); }
                }

                // 2. Thiếu quyền Xem giá nhập -> chỉ còn 3 cột (Vật tư, Số lượng, ĐVT), không lộ cột/giá trị giá nhập & giá vốn.
                var permsNoPrice = new FunctionPermissions(false);
                permsNoPrice.Add("f_prod", ProductText.FunctionName, RoleModes.View | RoleModes.Edit);
                var noPriceSession = new UserSession
                {
                    UserId = "staff_noprice", UserName = "staff_noprice", DisplayName = "NV Không Giá",
                    IsAdmin = false, DatabasePath = db, Permissions = permsNoPrice
                };
                AppSession.Current = noPriceSession;
                bool noPriceOk = false;
                using (var dlg = new ProductEditDialog(noPriceSession, prodId, groupId, null))
                {
                    dlg.StartPosition = FormStartPosition.Manual;
                    dlg.ShowInTaskbar = false;
                    dlg.Location = new Point(-20000, -20000);
                    dlg.Show();
                    dlg.TabsForTest.SelectedTab = dlg.RecipeTabForTest;
                    Application.DoEvents();
                    try
                    {
                        var rec = new GridExportOutputRecorder { NextSavePath = xlsNoPrice, ConfirmOpenResult = false };
                        dlg.GridExportOutputForTest = rec;
                        dlg.ExportRecipeButtonForTest.PerformClick();
                        if (File.Exists(xlsNoPrice))
                        {
                            XlsSheetSnapshot snap = ReadFirstXlsSheet(xlsNoPrice);
                            noPriceOk = snap.ColCount == 3
                                && snap.RowCount == 3
                                && XlsSheetContainsSubstring(snap, "Cà phê hạt D3 " + tag)
                                && !XlsSheetContainsSubstring(snap, "Giá nhập")
                                && !XlsSheetContainsSubstring(snap, "Giá vốn")
                                && !XlsSheetContainsSubstring(snap, "12345")
                                && !XlsSheetContainsSubstring(snap, "11111");
                        }
                    }
                    finally { dlg.Close(); }
                }

                Check("D3 Xuất Excel tab Định lượng: đúng tên vật tư + dòng + tôn trọng quyền Xem giá nhập (có quyền 7 cột, thiếu quyền 3 cột không lộ giá)",
                    adminOk && noPriceOk, "adminOk=" + adminOk + ", noPriceOk=" + noPriceOk);
            }
            finally
            {
                AppSession.Current = saved;
                BookingExec(db, "DELETE FROM DDINHLUONG WHERE ID IN (@A, @B)", "@A", rec1Id, "@B", rec2Id);
                BookingExec(db, "DELETE FROM DMATHANG WHERE ID IN (@A, @B, @C)", "@A", prodId, "@B", mat1Id, "@C", mat2Id);
                BookingExec(db, "DELETE FROM DDONVITINH WHERE ID = @I", "@I", unitId);
                BookingExec(db, "DELETE FROM DNHOMMATHANG WHERE ID = @I", "@I", groupId);
            }
        }
    }
}
