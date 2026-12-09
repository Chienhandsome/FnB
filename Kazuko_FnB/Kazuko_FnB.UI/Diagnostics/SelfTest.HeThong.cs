using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Threading;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.UI.Dialogs;

namespace Kazuko_FnB.UI.Diagnostics
{
    /// <summary>
    /// Selftest chức năng Menu Hệ thống &amp; bỏ Công cụ nhà phát triển (docs/specs/menu-he-thong.md §2, §4, §5, Q4).
    /// Phần kiểm UI hộp Sao lưu / Khôi phục qua sự kiện thật nằm ở <c>SelfTest.HeThong.Ui.cs</c>.
    /// </summary>
    public static partial class SelfTest
    {
        private static readonly string[] HeThongRestoreVerifyTables =
        {
            "SUSER", "DMATHANG", "TDONHANG", "TDONHANGCHITIET", "SCONFIG"
        };

        private static void HeThongMenuTests(string db)
        {
            string tempDir = Path.Combine(Path.GetTempPath(), "kazuko_selftest_hethong_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tempDir);
            try
            {
                HeThongAdminMenuAndShortcutsTests(db);
                HeThongDbMenuPermissionsTests(db);
                HeThongLogoutConfirmTests(db);
                HeThongCreateNewDatabaseTests(db, tempDir);
                HeThongBackupAndRestoreServiceTests(db, tempDir);
                HeThongRestoreOverwriteTests(db, tempDir);
                HeThongBackupAndRestoreUiTests(db, tempDir);
            }
            finally
            {
                TryDeleteDirectory(tempDir);
            }
        }

        private static void HeThongAdminMenuAndShortcutsTests(string db)
        {
            var adminSess = new UserSession
            {
                UserId = "selftest_ht_admin",
                UserName = "admin",
                DisplayName = "Quản trị",
                IsAdmin = true,
                DatabasePath = db,
                Permissions = new FunctionPermissions(true)
            };

            var fullGroupPerms = new FunctionPermissions(false);
            Kazuko_FnB.Data.DbHelper.Read(db, conn =>
            {
                System.Data.DataTable dt = Kazuko_FnB.Data.DbHelper.Table(conn, null,
                    "SELECT ID, NAME FROM SFUNCTION WHERE STATUS = 30");
                foreach (System.Data.DataRow r in dt.Rows)
                {
                    fullGroupPerms.Add(
                        Kazuko_FnB.Data.DbHelper.Str(r[0]),
                        Kazuko_FnB.Data.DbHelper.Str(r[1]),
                        FunctionPermissions.AllBits);
                }
                return 0;
            });
            string[] adminFuncs =
            {
                "Thư viện ảnh", "Xóa dữ liệu", "Công cụ nhà phát triển",
                "Lịch sử tương tác hệ thống", "Quản lý người dùng", "Cấu hình toàn hệ thống"
            };
            foreach (string fn in adminFuncs)
                fullGroupPerms.Add(fn, fn, FunctionPermissions.AllBits);

            var groupSess = new UserSession
            {
                UserId = "selftest_ht_mgr",
                UserName = "quanly",
                DisplayName = "Quản lý",
                IsAdmin = false,
                DatabasePath = db,
                Permissions = fullGroupPerms
            };

            MenuModel adminModel = MainMenuBuilder.Build(adminSess);
            MenuModel groupModel = MainMenuBuilder.Build(groupSess);

            MenuNode adminRoot = FindMenuNodeByTitle(adminModel.Roots, "Quản trị");
            MenuNode groupAdminRoot = FindMenuNodeByTitle(groupModel.Roots, "Quản trị");

            bool noDevToolsAdmin = adminRoot != null
                && FindMenuNodeById(adminModel.Roots, "admin.devtools") == null
                && FindMenuLeafByTitle(adminModel.Roots, "Công cụ nhà phát triển") == null;
            bool noDevToolsGroup = groupAdminRoot != null
                && FindMenuNodeById(groupModel.Roots, "admin.devtools") == null
                && FindMenuLeafByTitle(groupModel.Roots, "Công cụ nhà phát triển") == null;

            string[] requiredAdminIds =
            {
                "admin.images", "admin.wipe", "admin.users", "admin.config", "admin.themes"
            };
            bool allKeptAdmin = adminRoot != null;
            bool allKeptGroup = groupAdminRoot != null;
            foreach (string id in requiredAdminIds)
            {
                if (FindMenuNodeById(adminModel.Roots, id) == null)
                    allKeptAdmin = false;
                if (FindMenuNodeById(groupModel.Roots, id) == null)
                    allKeptGroup = false;
            }

            bool noDropped = FindMenuNodeById(adminModel.Roots, "admin.audit") == null
                && FindMenuLeafByTitle(adminModel.Roots, "Thiết kế giao diện màn cảm ứng") == null;

            Check("Hệ thống menu §5: menu Quản trị (Admin và nhóm đủ quyền) bỏ mục đã bỏ hẳn và giữ đủ 5 mục còn lại",
                noDevToolsAdmin && noDevToolsGroup && noDropped && allKeptAdmin && allKeptGroup,
                SingleLine("noDevAdmin=" + noDevToolsAdmin + ", noDevGroup=" + noDevToolsGroup
                    + ", keptAdmin=" + allKeptAdmin + ", keptGroup=" + allKeptGroup));

            MenuNode salesManage = FindMenuLeafByTitle(adminModel.Roots, "Quản lý bán hàng");
            MenuNode exitNode = FindMenuNodeById(adminModel.Roots, "sys.exit");
            int ctrlQ = (int)(Keys.Control | Keys.Q);
            bool shortcutOk = salesManage != null && salesManage.Shortcut == ctrlQ
                && exitNode != null && exitNode.Shortcut == 0;
            Check("Hệ thống menu §5: Quản lý bán hàng giữ Ctrl+Q và Thoát không gắn Ctrl+Q",
                shortcutOk,
                SingleLine("salesShortcut=" + (salesManage != null ? salesManage.Shortcut.ToString() : "null")
                    + ", exitShortcut=" + (exitNode != null ? exitNode.Shortcut.ToString() : "null")));
        }

        private static void HeThongDbMenuPermissionsTests(string db)
        {
            var adminModel = MainMenuBuilder.Build(new UserSession
            {
                UserId = "selftest_ht_p1",
                UserName = "admin",
                IsAdmin = true,
                DatabasePath = db,
                Permissions = new FunctionPermissions(true)
            });

            var noDbPerms = new FunctionPermissions(false);
            var noDbModel = MainMenuBuilder.Build(new UserSession
            {
                UserId = "selftest_ht_p2",
                UserName = "thungan",
                IsAdmin = false,
                DatabasePath = db,
                Permissions = noDbPerms
            });

            var onlyBackupPerms = new FunctionPermissions(false);
            onlyBackupPerms.Add("fn_backup", "Sao lưu cơ sở dữ liệu", RoleModes.View);
            var onlyBackupModel = MainMenuBuilder.Build(new UserSession
            {
                UserId = "selftest_ht_p3",
                UserName = "nhanvien",
                IsAdmin = false,
                DatabasePath = db,
                Permissions = onlyBackupPerms
            });

            bool adminHasAll = FindMenuNodeById(adminModel.Roots, "sys.db.new") != null
                && FindMenuNodeById(adminModel.Roots, "sys.db.backup") != null
                && FindMenuNodeById(adminModel.Roots, "sys.db.restore") != null;
            bool deniedHidesAll = FindMenuNodeById(noDbModel.Roots, "sys.db") == null
                && FindMenuNodeById(noDbModel.Roots, "sys.db.new") == null
                && FindMenuNodeById(noDbModel.Roots, "sys.db.backup") == null
                && FindMenuNodeById(noDbModel.Roots, "sys.db.restore") == null;
            bool partialOnlyBackup = FindMenuNodeById(onlyBackupModel.Roots, "sys.db") != null
                && FindMenuNodeById(onlyBackupModel.Roots, "sys.db.backup") != null
                && FindMenuNodeById(onlyBackupModel.Roots, "sys.db.new") == null
                && FindMenuNodeById(onlyBackupModel.Roots, "sys.db.restore") == null;

            Check("Hệ thống menu §5: phân quyền 3 mục Cơ sở dữ liệu ẩn/hiện đúng theo MainMenuBuilder",
                adminHasAll && deniedHidesAll && partialOnlyBackup,
                SingleLine("admin=" + adminHasAll + ", denied=" + deniedHidesAll + ", partial=" + partialOnlyBackup));
        }

        private static void HeThongLogoutConfirmTests(string db)
        {
            MainForm.ConfirmPromptSpec logoutSpec = MainForm.BuildLogoutConfirmSpec();
            MainForm.ConfirmPromptSpec exitSpec = MainForm.BuildExitConfirmSpec();

            bool specOk = logoutSpec.Message == "Bạn có muốn thoát khỏi hệ thống không?"
                && logoutSpec.Caption == "Xác nhận"
                && logoutSpec.Buttons == MessageBoxButtons.YesNo
                && logoutSpec.DefaultButton == MessageBoxDefaultButton.Button1
                && exitSpec.Message == "Bạn có muốn thoát khỏi hệ thống không?"
                && exitSpec.Caption == "Thoát"
                && exitSpec.DefaultButton == MessageBoxDefaultButton.Button2;

            UserSession savedAppSession = AppSession.Current;
            bool noFlowOk = false;
            bool yesFlowOk = false;
            MainForm.ConfirmPromptSpec captured = null;
            var sess = new UserSession
            {
                UserId = "selftest_ht_logout",
                UserName = "admin",
                DisplayName = "Quản trị",
                RoleText = "Quản trị viên",
                IsAdmin = true,
                DatabasePath = db,
                Permissions = new FunctionPermissions(true)
            };

            try
            {
                using (var form = new MainForm(sess))
                {
                    form.WindowState = FormWindowState.Normal;
                    form.StartPosition = FormStartPosition.Manual;
                    form.ShowInTaskbar = false;
                    form.Location = new Point(-20000, -20000);
                    form.Size = new Size(1024, 640);
                    form.Show();
                    Application.DoEvents();
                    try
                    {
                        form.ConfirmPromptForTest = delegate (MainForm.ConfirmPromptSpec s)
                        {
                            captured = s;
                            return DialogResult.No;
                        };
                        form.TriggerLogoutForTest();
                        Application.DoEvents();
                        noFlowOk = captured != null
                            && captured.Message == "Bạn có muốn thoát khỏi hệ thống không?"
                            && captured.Caption == "Xác nhận"
                            && captured.DefaultButton == MessageBoxDefaultButton.Button1
                            && !form.LogoutRequested
                            && !form.IsDisposed;

                        form.ConfirmPromptForTest = delegate (MainForm.ConfirmPromptSpec s)
                        {
                            captured = s;
                            return DialogResult.Yes;
                        };
                        form.TriggerLogoutForTest();
                        Application.DoEvents();
                        yesFlowOk = form.LogoutRequested;
                    }
                    finally
                    {
                        form.SkipConfirm = true;
                        if (!form.IsDisposed)
                            form.Close();
                    }
                }
            }
            finally
            {
                AppSession.Current = savedAppSession;
            }

            Check("Hệ thống menu §5: Đăng xuất (Q4) đúng chữ, tiêu đề Xác nhận, nút mặc định Yes, giữ nguyên DoExit",
                specOk && noFlowOk && yesFlowOk,
                SingleLine("spec=" + specOk + ", noFlow=" + noFlowOk + ", yesFlow=" + yesFlowOk));
        }

        private static void HeThongCreateNewDatabaseTests(string db, string tempDir)
        {
            var dbSvc = new DatabaseService();
            bool saveDlgConfigOk = false;
            using (SaveFileDialog dlg = NewDatabaseAction.CreateSaveDialog())
            {
                bool dirOk = !Directory.Exists(DatabaseMaintenanceService.NewDatabaseInitialDirectory)
                    || string.Equals(dlg.InitialDirectory, DatabaseMaintenanceService.NewDatabaseInitialDirectory, StringComparison.OrdinalIgnoreCase);
                saveDlgConfigOk = dlg.Filter == "Database file (*.fdb)|*.fdb"
                    && string.Equals(dlg.DefaultExt, "fdb", StringComparison.OrdinalIgnoreCase)
                    && dlg.AddExtension
                    && dirOk;
            }

            string rawNoExt = Path.Combine(tempDir, "tao_moi_khong_duoi");
            string expectedNewPath = rawNoExt + ".fdb";
            string existingPath = Path.Combine(tempDir, "da_ton_tai.fdb");
            File.WriteAllText(existingPath, "EXISTING-DB-PLACEHOLDER");
            File.SetLastWriteTimeUtc(existingPath, DateTime.UtcNow.AddSeconds(-30));
            long existingLenBefore = new FileInfo(existingPath).Length;
            DateTime existingTimeBefore = File.GetLastWriteTimeUtc(existingPath);

            var session = new UserSession
            {
                UserId = "selftest_ht_new",
                UserName = "admin",
                IsAdmin = true,
                DatabasePath = db,
                Permissions = new FunctionPermissions(true)
            };
            var newNode = new MenuNode { Id = "sys.db.new", Title = "Tạo mới cơ sở dữ liệu", Action = MenuAction.OpenTab };

            bool createdOk = false;
            bool existingBlockedOk = false;
            string createDetail = "";
            string existDetail = "";

            try
            {
                NewDatabaseAction.SuppressPopupForTest = true;

                // 1. Tạo mới thành công (không gõ đuôi .fdb -> tự thêm đuôi .fdb).
                NewDatabaseAction.PickSavePathForTest = delegate { return rawNoExt; };
                bool handledCreate = ScreenFactory.TryOpen(null, newNode, session);
                DatabasePopupInfo okPopup = NewDatabaseAction.LastPopupForTest;

                bool fileExists = File.Exists(expectedNewPath);
                string connErr = fileExists ? dbSvc.TestConnection(expectedNewPath) : "file-missing";
                string templateCopy = Path.Combine(tempDir, "template_ref.fdb");
                File.Copy(dbSvc.TemplatePath, templateCopy, true);
                File.SetAttributes(templateCopy, FileAttributes.Normal);
                int templateTables = CountUserTables(templateCopy);
                int newTables = fileExists && connErr == null ? CountUserTables(expectedNewPath) : -1;
                string expected3Lines =
                    "Cơ sở dữ liệu đã được tạo thành công, bạn có chuyển kết nối sang cơ sở dữ liệu mới để sử dụng"
                    + Environment.NewLine
                    + "Hệ thống chưa đặt mật khẩu cho tài khoản Admin (mật khẩu để trống)."
                    + Environment.NewLine
                    + "Để đảm bảo an toàn, sau khi đăng nhập bạn cần thay đổi mật khẩu cho tài khoản Admin.";

                bool popupExact = okPopup != null
                    && !okPopup.IsError
                    && okPopup.Title == "Thông báo"
                    && okPopup.Buttons == MessageBoxButtons.OK
                    && okPopup.Message == expected3Lines;
                bool activeUnchanged = string.Equals(session.DatabasePath, db, StringComparison.OrdinalIgnoreCase);

                createdOk = saveDlgConfigOk && handledCreate && fileExists && connErr == null
                    && templateTables > 0 && newTables == templateTables && popupExact && activeUnchanged;
                createDetail = "dlg=" + saveDlgConfigOk + ", handled=" + handledCreate + ", exists=" + fileExists
                    + ", connErr=" + (connErr ?? "ok") + ", tables=" + newTables + "/" + templateTables
                    + ", popup=" + popupExact + ", activeSame=" + activeUnchanged;

                // 2. Tên đã có -> không ghi đè, báo đúng chuỗi lỗi của CreateFromTemplate.
                NewDatabaseAction.PickSavePathForTest = delegate { return existingPath; };
                bool handledExist = ScreenFactory.TryOpen(null, newNode, session);
                DatabasePopupInfo errPopup = NewDatabaseAction.LastPopupForTest;
                long existingLenAfter = new FileInfo(existingPath).Length;
                DateTime existingTimeAfter = File.GetLastWriteTimeUtc(existingPath);

                string expectedErr = "Tệp đã tồn tại. Chọn tên khác để không ghi đè dữ liệu cũ.";
                existingBlockedOk = handledExist
                    && errPopup != null
                    && errPopup.IsError
                    && errPopup.Message == expectedErr
                    && existingLenAfter == existingLenBefore
                    && existingTimeAfter == existingTimeBefore;
                existDetail = "handled=" + handledExist + ", err=" + (errPopup != null ? errPopup.Message : "null")
                    + ", lenSame=" + (existingLenAfter == existingLenBefore)
                    + ", timeSame=" + (existingTimeAfter == existingTimeBefore);
            }
            finally
            {
                NewDatabaseAction.PickSavePathForTest = null;
                NewDatabaseAction.SuppressPopupForTest = false;
            }

            Check("Hệ thống menu §5: Tạo mới CSDL tự thêm .fdb, mở được, số bảng bằng TEMPLATE.FDB, thông báo đúng 3 dòng và không đổi kết nối",
                createdOk, SingleLine(createDetail));
            Check("Hệ thống menu §5: Tạo mới CSDL trùng tệp đã có không ghi đè và báo đúng lỗi CreateFromTemplate",
                existingBlockedOk, SingleLine(existDetail));
        }

        private static void HeThongBackupAndRestoreServiceTests(string db, string tempDir)
        {
            var svc = new DatabaseMaintenanceService();
            var dbSvc = new DatabaseService();

            // 1. Sao lưu thành công (gõ thiếu đuôi .gbk -> tự thêm .gbk).
            string backupRaw = Path.Combine(tempDir, "sao_luu_svc");
            string backupPath = backupRaw + ".gbk";
            DatabaseOperationResult bakOk = svc.Backup(db, backupRaw);
            long bakSize = File.Exists(backupPath) ? new FileInfo(backupPath).Length : 0;

            // 2. Sao lưu vào thư mục không tồn tại -> báo lỗi, không báo hoàn tất, DB nguồn không hỏng.
            string badBackupPath = Path.Combine(tempDir, "thu_muc_khong_ton_tai_" + Guid.NewGuid().ToString("N"), "fail.gbk");
            DatabaseOperationResult bakFail = svc.Backup(db, badBackupPath);
            string sourceAfterErr = dbSvc.TestConnection(db);

            Check("Hệ thống menu §5: Sao lưu CSDL tạo tệp .gbk > 0 byte và báo hoàn tất; thư mục không ghi được báo lỗi, DB không hỏng",
                bakOk.Success && HeThongIsSuccessMessage(bakOk.Message, DatabaseMaintenanceService.BackupSuccessMessage) && bakSize > 0
                && !bakFail.Success && !string.IsNullOrWhiteSpace(bakFail.Message)
                && !HeThongIsSuccessMessage(bakFail.Message, DatabaseMaintenanceService.BackupSuccessMessage)
                && sourceAfterErr == null,
                SingleLine("ok=" + bakOk.Success + ", bytes=" + bakSize + ", failOk=" + !bakFail.Success
                    + ", failMsg=" + bakFail.Message + ", dbIntact=" + (sourceAfterErr == null)));

            // 3. Phục hồi tệp .gbk vừa sao lưu ra tệp .fdb mới -> COUNT(*) 5 bảng chính bằng nguồn.
            string restoredRaw = Path.Combine(tempDir, "phuc_hoi_moi");
            string restoredPath = restoredRaw + ".fdb";
            DatabaseOperationResult resOk = svc.Restore(backupPath, restoredRaw, db, false);
            bool countsMatch = resOk.Success && File.Exists(restoredPath) && dbSvc.TestConnection(restoredPath) == null;
            string countInfo = "";
            if (countsMatch)
            {
                var parts = new List<string>();
                foreach (string tbl in HeThongRestoreVerifyTables)
                {
                    int srcCnt = BookingCount(db, "SELECT COUNT(*) FROM " + tbl);
                    int dstCnt = BookingCount(restoredPath, "SELECT COUNT(*) FROM " + tbl);
                    parts.Add(tbl + "=" + dstCnt + "/" + srcCnt);
                    if (srcCnt != dstCnt)
                        countsMatch = false;
                }
                countInfo = string.Join(", ", parts.ToArray());
            }

            Check("Hệ thống menu §5: Phục hồi từ tệp .gbk ra CSDL mới khớp COUNT(*) 5 bảng SUSER, DMATHANG, TDONHANG, TDONHANGCHITIET, SCONFIG",
                resOk.Success && HeThongIsSuccessMessage(resOk.Message, DatabaseMaintenanceService.RestoreSuccessMessage) && countsMatch,
                SingleLine("ok=" + resOk.Success + ", msg=" + resOk.Message + ", " + countInfo));

            // 4. Phục hồi đích trùng CSDL đang mở (khác hoa thường) -> bị chặn đúng chữ.
            string activeDiffCase = ToggleCaseForTest(Path.GetFullPath(db));
            DatabaseOperationResult sameBlocked = svc.Restore(backupPath, activeDiffCase, db, true);

            // 5. Tệp không phải .gbk (văn bản) -> báo lỗi ngắn, không báo hoàn tất, không để lại tệp đích hỏng.
            string notGbk = Path.Combine(tempDir, "khong_phai_gbk.gbk");
            File.WriteAllText(notGbk, "DAY KHONG PHAI BAN SAO LUU FIREBIRD");
            string corruptTarget = Path.Combine(tempDir, "dich_loi_khong_duoc_con.fdb");
            DatabaseOperationResult badGbkRes = svc.Restore(notGbk, corruptTarget, db, false);
            bool noCorruptLeft = !File.Exists(corruptTarget);

            Check("Hệ thống menu §5: Phục hồi chặn đích trùng CSDL đang mở (khác hoa thường) và báo lỗi/xóa tệp dở khi nguồn không phải .gbk",
                !sameBlocked.Success && sameBlocked.Message == DatabaseMaintenanceService.RestoreSameAsActiveError
                && !badGbkRes.Success && !string.IsNullOrWhiteSpace(badGbkRes.Message)
                && !HeThongIsSuccessMessage(badGbkRes.Message, DatabaseMaintenanceService.RestoreSuccessMessage)
                && badGbkRes.Message.IndexOf('\n') < 0 && noCorruptLeft,
                SingleLine("sameMsg=" + sameBlocked.Message + ", badMsg=" + badGbkRes.Message + ", cleaned=" + noCorruptLeft));
        }

        private static int CountUserTables(string dbPath)
        {
            return BookingCount(dbPath, "SELECT COUNT(*) FROM RDB$RELATIONS WHERE RDB$SYSTEM_FLAG = 0");
        }

        private static MenuNode FindMenuNodeById(List<MenuNode> nodes, string id)
        {
            if (nodes == null)
                return null;
            foreach (MenuNode n in nodes)
            {
                if (string.Equals(n.Id, id, StringComparison.Ordinal))
                    return n;
                MenuNode hit = FindMenuNodeById(n.Children, id);
                if (hit != null)
                    return hit;
            }
            return null;
        }

        private static MenuNode FindMenuNodeByTitle(List<MenuNode> nodes, string title)
        {
            if (nodes == null)
                return null;
            foreach (MenuNode n in nodes)
            {
                if (!n.IsSeparator && string.Equals((n.Title ?? "").Trim(), title, StringComparison.OrdinalIgnoreCase))
                    return n;
                MenuNode hit = FindMenuNodeByTitle(n.Children, title);
                if (hit != null)
                    return hit;
            }
            return null;
        }

        private static string ToggleCaseForTest(string path)
        {
            if (string.IsNullOrEmpty(path))
                return path;
            string upper = path.ToUpperInvariant();
            return string.Equals(upper, path, StringComparison.Ordinal) ? path.ToLowerInvariant() : upper;
        }

        private static void TryDeleteDirectory(string dir)
        {
            if (string.IsNullOrEmpty(dir) || !Directory.Exists(dir))
                return;
            for (int i = 0; i < 6; i++)
            {
                try
                {
                    if (!Directory.Exists(dir))
                        return;
                    Directory.Delete(dir, true);
                    return;
                }
                catch (IOException)
                {
                    Thread.Sleep(150);
                }
                catch (UnauthorizedAccessException)
                {
                    return;
                }
            }
        }
    }
}
