using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Forms;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;

namespace Kazuko_FnB.UI.Diagnostics
{
    /// <summary>
    /// Selftest chức năng "Sao lưu tự động khi đăng nhập" (docs/specs/sao-luu-tu-dong.md, A1–A5):
    /// mọi thư mục gốc và tệp sao lưu đều đặt trong thư mục tạm cạnh DB selftest và xóa sạch sau khi chạy,
    /// tuyệt đối không đụng thư mục Data\Backup của người dùng.
    /// </summary>
    public static partial class SelfTest
    {
        private static void AutoBackupTests(string db)
        {
            string tag = DbHelper.NewId().Substring(0, 8);
            string dbDir = Path.GetDirectoryName(Path.GetFullPath(db)) ?? ".";
            string tempRoot = Path.Combine(dbDir, "st-autobak-" + tag);

            try
            {
                Directory.CreateDirectory(tempRoot);
                DateTime today = new DateTime(2026, 12, 4);

                AutoBackup_TestA1_DisabledOrZeroDays(db, tempRoot, today);
                AutoBackup_TestA2_DueBackupRestoreAndSecondRunSkipped(db, tempRoot, today);
                AutoBackup_TestA3_IntervalBoundaryN3(db, tempRoot, today);
                AutoBackup_TestA4_CustomPathTrailingSlashAndInvalidDrive(db, tempRoot, today);
                AutoBackup_TestA5_CleanupDefaultOnlyAndKeepOtherFiles(db, tempRoot, today);
                AutoBackup_TestMainFormBackgroundAndGuard(db, tempRoot, today);
            }
            catch (Exception ex)
            {
                Check("Sao lưu tự động: ngoại lệ không mong đợi", false, SingleLine(ex.GetType().Name + ": " + ex.Message));
            }
            finally
            {
                TryDeleteDirectoryRecursive(tempRoot);
            }
        }

        private static void AutoBackup_TestA1_DisabledOrZeroDays(string db, string tempRoot, DateTime today)
        {
            string appBase = Path.Combine(tempRoot, "a1-app");
            string defaultBackupDir = Path.Combine(appBase, "Data", "Backup");
            var svc = new AutoBackupService(new DatabaseMaintenanceService(), appBase);

            AutoBackupRunResult rOff = svc.RunIfDue(db, new AutoBackupConfig { Enabled = false, IntervalDays = 1 }, today);
            AutoBackupRunResult rZero = svc.RunIfDue(db, new AutoBackupConfig { Enabled = true, IntervalDays = 0 }, today);
            AutoBackupRunResult rNeg = svc.RunIfDue(db, new AutoBackupConfig { Enabled = true, IntervalDays = -3 }, today);
            AutoBackupRunResult rRemote = svc.RunIfDue(db, new AutoBackupConfig { Enabled = true, IntervalDays = 1, IsLocalDatabase = false }, today);

            bool noDirCreated = !Directory.Exists(defaultBackupDir);
            Check("Sao lưu tự động A1: tắt cấu hình, SoNgaySaoLuu <= 0 hoặc CSDL từ xa không tạo tệp và không tạo thư mục",
                rOff.Status == AutoBackupRunStatus.Skipped
                && rZero.Status == AutoBackupRunStatus.Skipped
                && rNeg.Status == AutoBackupRunStatus.Skipped
                && rRemote.Status == AutoBackupRunStatus.Skipped
                && noDirCreated,
                SingleLine("off=" + rOff.Status + ", zero=" + rZero.Status + ", neg=" + rNeg.Status + ", remote=" + rRemote.Status + ", noDir=" + noDirCreated));
        }

        private static void AutoBackup_TestA2_DueBackupRestoreAndSecondRunSkipped(string db, string tempRoot, DateTime today)
        {
            string appBase = Path.Combine(tempRoot, "a2-app");
            string defaultDir = Path.Combine(appBase, "Data", "Backup");
            var maint = new DatabaseMaintenanceService();
            var svc = new AutoBackupService(maint, appBase);
            var cfg = new AutoBackupConfig { Enabled = true, IntervalDays = 1, CustomDirectory = "" };

            AutoBackupRunResult first = svc.RunIfDue(db, cfg, today);
            string expectedName = AutoBackupService.FormatBackupFileName(today);
            string expectedPath = Path.Combine(defaultDir, expectedName);
            string[] filesAfterFirst = AutoBackupMainFiles(defaultDir);

            // Khôi phục thử tệp vừa tạo ra một .fdb tạm để chứng minh bản sao lưu nguyên vẹn.
            string restoreDir = Path.Combine(tempRoot, "a2-restore");
            Directory.CreateDirectory(restoreDir);
            string restoredFdb = Path.Combine(restoreDir, "restored.fdb");
            DatabaseOperationResult restoreRes = first.Status == AutoBackupRunStatus.Succeeded
                ? maint.Restore(first.BackupPath, restoredFdb, db, false)
                : DatabaseOperationResult.Fail("Backup failed");

            bool restoreOk = restoreRes.Success
                && new DatabaseService().TestConnection(restoredFdb) == null
                && BookingCount(db, "SELECT COUNT(*) FROM SCONFIG") == BookingCount(restoredFdb, "SELECT COUNT(*) FROM SCONFIG");

            // Gọi lần hai cùng ngày -> không tạo thêm.
            AutoBackupRunResult second = svc.RunIfDue(db, cfg, today);
            string[] filesAfterSecond = AutoBackupMainFiles(defaultDir);

            Check("Sao lưu tự động A2: đến hạn tạo đúng 1 tệp bak_MM_dd_yyyy.gbk khôi phục được; gọi lần hai cùng ngày không tạo thêm",
                first.Status == AutoBackupRunStatus.Succeeded
                && string.Equals(first.BackupPath, expectedPath, StringComparison.OrdinalIgnoreCase)
                && File.Exists(expectedPath)
                && filesAfterFirst.Length == 1
                && restoreOk
                && second.Status == AutoBackupRunStatus.Skipped
                && filesAfterSecond.Length == 1,
                SingleLine("first=" + first.Status + ", f1=" + filesAfterFirst.Length + ", restore=" + restoreOk + ", second=" + second.Status + ", f2=" + filesAfterSecond.Length));
        }

        private static void AutoBackup_TestA3_IntervalBoundaryN3(string db, string tempRoot, DateTime today)
        {
            string appBase = Path.Combine(tempRoot, "a3-app");
            var cfg = new AutoBackupConfig { Enabled = true, IntervalDays = 3, CustomDirectory = "" };

            // Phần thuần: N=3 -> có tệp today-2 chưa đến hạn; chỉ có tệp today-3 thì đến hạn; clamp > 30 về 30.
            AutoBackupPlan planWithMinus2 = AutoBackupService.Plan(cfg, new[] { AutoBackupService.FormatBackupFileName(today.AddDays(-2)) }, today, appBase);
            AutoBackupPlan planWithMinus3 = AutoBackupService.Plan(cfg, new[] { AutoBackupService.FormatBackupFileName(today.AddDays(-3)) }, today, appBase);
            bool clampOk = AutoBackupService.ClampIntervalDays(99) == 30 && AutoBackupService.ClampIntervalDays(-1) == 0;

            // Kiểm thực tế trên thư mục tạm.
            string dirNotDue = Path.Combine(tempRoot, "a3-notdue");
            Directory.CreateDirectory(dirNotDue);
            File.WriteAllText(Path.Combine(dirNotDue, AutoBackupService.FormatBackupFileName(today.AddDays(-2))), "stub");
            var svc = new AutoBackupService(new DatabaseMaintenanceService(), appBase);
            AutoBackupRunResult runNotDue = svc.RunIfDue(db, new AutoBackupConfig { Enabled = true, IntervalDays = 3, CustomDirectory = dirNotDue }, today);

            string dirDue = Path.Combine(tempRoot, "a3-due");
            Directory.CreateDirectory(dirDue);
            File.WriteAllText(Path.Combine(dirDue, AutoBackupService.FormatBackupFileName(today.AddDays(-3))), "stub");
            AutoBackupRunResult runDue = svc.RunIfDue(db, new AutoBackupConfig { Enabled = true, IntervalDays = 3, CustomDirectory = dirDue }, today);

            Check("Sao lưu tự động A3: N=3 có tệp hôm nay-2 chưa đến hạn; chỉ có tệp hôm nay-3 thì đến hạn",
                !planWithMinus2.ShouldRun && planWithMinus3.ShouldRun && clampOk
                && runNotDue.Status == AutoBackupRunStatus.Skipped
                && runDue.Status == AutoBackupRunStatus.Succeeded
                && File.Exists(Path.Combine(dirDue, AutoBackupService.FormatBackupFileName(today))),
                SingleLine("p2=" + planWithMinus2.ShouldRun + ", p3=" + planWithMinus3.ShouldRun + ", r2=" + runNotDue.Status + ", r3=" + runDue.Status));
        }

        private static void AutoBackup_TestA4_CustomPathTrailingSlashAndInvalidDrive(string db, string tempRoot, DateTime today)
        {
            string appBase = Path.Combine(tempRoot, "a4-app");
            var svc = new AutoBackupService(new DatabaseMaintenanceService(), appBase);

            // Không có '\' cuối.
            string customNoSlash = Path.Combine(tempRoot, "a4-noslash");
            AutoBackupRunResult rNoSlash = svc.RunIfDue(db, new AutoBackupConfig { Enabled = true, IntervalDays = 1, CustomDirectory = customNoSlash }, today);

            // Có '\' cuối.
            string customWithSlash = Path.Combine(tempRoot, "a4-withslash") + "\\";
            AutoBackupRunResult rWithSlash = svc.RunIfDue(db, new AutoBackupConfig { Enabled = true, IntervalDays = 1, CustomDirectory = customWithSlash }, today);

            // Ổ đĩa không tồn tại -> báo lỗi ngắn, không ném ngoại lệ, không tạo tệp tạm.
            string missingDrive = FindUnusedDriveLetter();
            string badPath = missingDrive + ":\\KazukoMissingAutoBackup\\Sub";
            AutoBackupRunResult rBad = svc.RunIfDue(db, new AutoBackupConfig { Enabled = true, IntervalDays = 1, CustomDirectory = badPath }, today);

            // Lỗi giữa chừng khi nguồn DB sai -> không còn tệp tạm trong thư mục đích.
            string failDir = Path.Combine(tempRoot, "a4-failsrc");
            AutoBackupRunResult rFailSrc = svc.RunIfDue(Path.Combine(tempRoot, "no-such-db.fdb"),
                new AutoBackupConfig { Enabled = true, IntervalDays = 1, CustomDirectory = failDir }, today);
            string[] leftoverFail = Directory.Exists(failDir) ? Directory.GetFiles(failDir) : new string[0];

            string expectedFile = AutoBackupService.FormatBackupFileName(today);
            Check("Sao lưu tự động A4: thư mục tự chọn có/không có dấu \\ cuối đều tạo đúng; đường dẫn sai/lỗi sao lưu chỉ báo lỗi, app chạy tiếp, không còn tệp tạm",
                rNoSlash.Status == AutoBackupRunStatus.Succeeded && File.Exists(Path.Combine(customNoSlash, expectedFile))
                && rWithSlash.Status == AutoBackupRunStatus.Succeeded && File.Exists(Path.Combine(customWithSlash, expectedFile))
                && rBad.Status == AutoBackupRunStatus.Failed && !string.IsNullOrWhiteSpace(rBad.Message)
                && rFailSrc.Status == AutoBackupRunStatus.Failed && leftoverFail.Length == 0,
                SingleLine("noSlash=" + rNoSlash.Status + ", withSlash=" + rWithSlash.Status + ", bad=" + rBad.Status + ", failLeft=" + leftoverFail.Length));
        }

        private static void AutoBackup_TestA5_CleanupDefaultOnlyAndKeepOtherFiles(string db, string tempRoot, DateTime today)
        {
            string appBase = Path.Combine(tempRoot, "a5-app");
            string defaultDir = Path.Combine(appBase, "Data", "Backup");
            Directory.CreateDirectory(defaultDir);

            // Tạo 35 tệp đúng mẫu cũ hơn 30 ngày + 1 tệp .gbk tên khác trong thư mục mặc định.
            DateTime baseWriteUtc = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            for (int i = 0; i < 35; i++)
            {
                DateTime fileDay = new DateTime(2026, 1, 1).AddDays(i);
                string p = Path.Combine(defaultDir, AutoBackupService.FormatBackupFileName(fileDay));
                File.WriteAllText(p, "old-" + i);
                File.SetLastWriteTimeUtc(p, baseWriteUtc.AddHours(i));
            }
            string otherInDefault = Path.Combine(defaultDir, "manual_keep.gbk");
            File.WriteAllText(otherInDefault, "keep-me");
            File.SetLastWriteTimeUtc(otherInDefault, baseWriteUtc.AddYears(-1));

            var svc = new AutoBackupService(new DatabaseMaintenanceService(), appBase);
            AutoBackupRunResult defRun = svc.RunIfDue(db, new AutoBackupConfig { Enabled = true, IntervalDays = 1, CustomDirectory = "" }, today);

            string[] remainingDefault = Directory.GetFiles(defaultDir);
            int remainingMatched = 0;
            bool otherPreserved = File.Exists(otherInDefault);
            bool todayPresent = File.Exists(Path.Combine(defaultDir, AutoBackupService.FormatBackupFileName(today)));
            bool oldestDeleted = !File.Exists(Path.Combine(defaultDir, AutoBackupService.FormatBackupFileName(new DateTime(2026, 1, 1))));
            for (int i = 0; i < remainingDefault.Length; i++)
            {
                if (AutoBackupService.IsAutoBackupFileName(Path.GetFileName(remainingDefault[i])))
                    remainingMatched++;
            }

            // Thư mục tự chọn: 35 tệp mẫu + 1 tệp khác -> sau khi tạo bản mới không xóa bất kỳ tệp nào (36 tệp mẫu + 1 tệp khác = 37).
            string customDir = Path.Combine(tempRoot, "a5-custom");
            Directory.CreateDirectory(customDir);
            for (int i = 0; i < 35; i++)
            {
                DateTime fileDay = new DateTime(2026, 1, 1).AddDays(i);
                string p = Path.Combine(customDir, AutoBackupService.FormatBackupFileName(fileDay));
                File.WriteAllText(p, "custom-old-" + i);
                File.SetLastWriteTimeUtc(p, baseWriteUtc.AddHours(i));
            }
            string otherInCustom = Path.Combine(customDir, "custom_keep.gbk");
            File.WriteAllText(otherInCustom, "keep-custom");

            AutoBackupRunResult customRun = svc.RunIfDue(db, new AutoBackupConfig { Enabled = true, IntervalDays = 1, CustomDirectory = customDir }, today);
            int customCountAfter = AutoBackupMainFiles(customDir).Length;

            Check("Sao lưu tự động A5: thư mục mặc định dọn còn đúng 29 tệp mẫu mới nhất & giữ tệp .gbk tên khác; thư mục tự chọn không xóa tệp nào",
                defRun.Status == AutoBackupRunStatus.Succeeded && remainingMatched == 29 && otherPreserved && todayPresent && oldestDeleted
                && customRun.Status == AutoBackupRunStatus.Succeeded && customRun.DeletedOldCount == 0 && customCountAfter == 37 && File.Exists(otherInCustom),
                SingleLine("defMatch=" + remainingMatched + ", other=" + otherPreserved + ", today=" + todayPresent + ", oldDel=" + oldestDeleted + ", customCnt=" + customCountAfter));
        }

        /// <summary>Tệp sao lưu chính trong thư mục, bỏ tệp đi kèm X_TRAM/X_HDDT/X_APPFOOD.gbk (selftest có file trạm cạnh DB).</summary>
        private static string[] AutoBackupMainFiles(string dir)
        {
            if (!Directory.Exists(dir))
                return new string[0];
            var main = new List<string>();
            foreach (string f in Directory.GetFiles(dir))
            {
                string stem = Path.GetFileNameWithoutExtension(f);
                if (stem.EndsWith(KitchenStationStore.Suffix, StringComparison.OrdinalIgnoreCase)
                    || stem.EndsWith(EInvoiceStore.Suffix, StringComparison.OrdinalIgnoreCase)
                    || stem.EndsWith(AppFoodStore.Suffix, StringComparison.OrdinalIgnoreCase))
                    continue;
                main.Add(f);
            }
            return main.ToArray();
        }

        private static void AutoBackup_TestMainFormBackgroundAndGuard(string db, string tempRoot, DateTime today)
        {
            UserSession savedSession = AppSession.Current;
            var sess = new UserSession
            {
                UserId = "selftest_ab",
                UserName = "selftest_ab",
                DisplayName = "Selftest AutoBackup",
                IsAdmin = true,
                DatabasePath = db,
                Permissions = new FunctionPermissions(true)
            };

            string uiBase = Path.Combine(tempRoot, "ui-app");
            bool skippedOnTestForm = false;
            bool backgroundCompletedOnClose = false;
            string expectedFile = Path.Combine(uiBase, "Data", "Backup", AutoBackupService.FormatBackupFileName(today));

            try
            {
                using (var main = new MainForm(sess))
                {
                    main.SkipConfirm = true;
                    main.WindowState = FormWindowState.Normal;
                    main.ShowInTaskbar = false;
                    main.StartPosition = FormStartPosition.Manual;
                    main.Location = new Point(-20000, -20000);
                    main.Show();
                    Application.DoEvents();

                    // MainForm do test dựng (SkipConfirm = true / EnableAutoBackupOnShown = false) không tự chạy sao lưu.
                    skippedOnTestForm = main.AutoBackupTaskForTest == null;

                    // Kích hoạt chạy nền vào thư mục tạm riêng rồi gọi Close() -> phải chờ luồng xong an toàn, không lỗi cross-thread.
                    var svc = new AutoBackupService(new DatabaseMaintenanceService(), uiBase);
                    Task<AutoBackupRunResult> task = main.StartAutoBackupForTest(
                        svc,
                        new AutoBackupConfig { Enabled = true, IntervalDays = 1, CustomDirectory = "" },
                        today);
                    main.Close();
                    Application.DoEvents();

                    backgroundCompletedOnClose = task != null && task.IsCompleted
                        && task.Result.Status == AutoBackupRunStatus.Succeeded
                        && File.Exists(expectedFile);
                }
            }
            finally
            {
                AppSession.Current = savedSession;
            }

            Check("Sao lưu tự động UI: MainForm do test dựng không tự chạy; chạy nền cập nhật BeginInvoke an toàn & đóng form chờ luồng sao lưu xong",
                skippedOnTestForm && backgroundCompletedOnClose,
                SingleLine("skip=" + skippedOnTestForm + ", bgClose=" + backgroundCompletedOnClose));
        }

        private static string FindUnusedDriveLetter()
        {
            var used = new HashSet<char>();
            try
            {
                foreach (DriveInfo d in DriveInfo.GetDrives())
                {
                    if (!string.IsNullOrEmpty(d.Name))
                        used.Add(char.ToUpperInvariant(d.Name[0]));
                }
            }
            catch { }
            for (char c = 'Z'; c >= 'D'; c--)
            {
                if (!used.Contains(c))
                    return c.ToString();
            }
            return "Z";
        }
    }
}
