using System;
using System.Drawing;
using System.IO;
using System.Threading;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Dialogs;

namespace Kazuko_FnB.UI.Diagnostics
{
    /// <summary>
    /// Selftest giao diện hộp Sao lưu CSDL và Khôi phục CSDL đi qua sự kiện thật của control
    /// (Show ngoài màn hình, PerformClick nút "...", PerformClick "Thực hiện", đổi ThemeManager, kích thước 150% DPI).
    /// </summary>
    public static partial class SelfTest
    {
        private static void HeThongBackupAndRestoreUiTests(string db, string tempDir)
        {
            ThemeTokens savedTheme = ThemeManager.Current;
            var session = new UserSession
            {
                UserId = "selftest_ht_ui",
                UserName = "admin",
                DisplayName = "Quản trị",
                IsAdmin = true,
                DatabasePath = db,
                Permissions = new FunctionPermissions(true)
            };

            string uiBackupRaw = Path.Combine(tempDir, "ui_backup");
            string uiBackupGbk = uiBackupRaw + ".gbk";

            try
            {
                HeThongBackupDialogUiTest(session, savedTheme, tempDir, uiBackupRaw, uiBackupGbk);
                HeThongRestoreDialogUiTest(db, session, savedTheme, tempDir, uiBackupGbk);
            }
            finally
            {
                ThemeManager.Apply(savedTheme);
            }
        }

        private static void HeThongBackupDialogUiTest(
            UserSession session,
            ThemeTokens savedTheme,
            string tempDir,
            string uiBackupRaw,
            string uiBackupGbk)
        {
            bool factoryOk = ScreenFactory.Has("sys.db.backup");
            bool initDisabled = false;
            bool afterPickEnabled = false;
            bool warningAndThemeOk = false;
            bool layoutOk = false;
            bool execOk = false;
            bool errOk = false;
            string detail = "";

            using (Form rawForm = ScreenFactory.Create("sys.db.backup", session))
            {
                var dlg = rawForm as BackupDatabaseDialog;
                if (dlg != null)
                {
                    dlg.SuppressPopup = true;
                    ShowDialogOffscreen(dlg);
                    try
                    {
                        initDisabled = !dlg.ExecuteButtonForTest.Enabled
                            && dlg.TargetBoxForTest.ReadOnly
                            && dlg.Text == "Sao lưu CSDL";

                        ThemeTokens altTheme = CloneWithDistinctDanger(BuiltInThemes.Ocean, savedTheme.Danger);
                        bool warningTextOk = dlg.WarningLabelForTest.Text == DatabaseMaintenanceService.BackupWarningText;
                        bool initDangerOk = dlg.WarningLabelForTest.ForeColor == savedTheme.Danger;
                        ThemeManager.Apply(altTheme);
                        Application.DoEvents();
                        bool switchedDangerOk = dlg.WarningLabelForTest.ForeColor == altTheme.Danger
                            && dlg.WarningLabelForTest.ForeColor != savedTheme.Danger;
                        ThemeManager.Apply(savedTheme);
                        Application.DoEvents();
                        bool restoredDangerOk = dlg.WarningLabelForTest.ForeColor == savedTheme.Danger;
                        warningAndThemeOk = warningTextOk && initDangerOk && switchedDangerOk && restoredDangerOk;

                        float scale = dlg.DeviceDpi / 96f;
                        layoutOk = !dlg.AutoScroll
                            && !dlg.VerticalScroll.Visible
                            && (dlg.ClientSize.Height / scale) * 1.5f <= 740f
                            && (dlg.ClientSize.Width / scale) * 1.5f <= 1320f;

                        // Chọn file qua nút "..." thật (PerformClick).
                        dlg.PickBackupFileForTest = delegate { return uiBackupRaw; };
                        dlg.BrowseButtonForTest.PerformClick();
                        Application.DoEvents();
                        afterPickEnabled = dlg.ExecuteButtonForTest.Enabled
                            && string.Equals(dlg.TargetBoxForTest.Text, uiBackupGbk, StringComparison.OrdinalIgnoreCase);

                        // Bấm "Thực hiện" thật -> chờ chạy nền xong -> kiểm hộp thông báo & tệp .gbk.
                        dlg.ExecuteButtonForTest.PerformClick();
                        WaitUntilDialogNotBusy(delegate { return dlg.IsBusy; }, 30000);
                        long gbkLen = File.Exists(uiBackupGbk) ? new FileInfo(uiBackupGbk).Length : 0;
                        execOk = dlg.LastPopupSucceededForTest == true
                            && dlg.LastPopupTitleForTest == "Thông báo"
                            && HeThongIsSuccessMessage(dlg.LastPopupMessageForTest, DatabaseMaintenanceService.BackupSuccessMessage)
                            && gbkLen > 0;

                        // Chọn đường dẫn không tồn tại -> bấm Thực hiện -> báo lỗi, không báo hoàn tất.
                        string badPath = Path.Combine(tempDir, "khong_co_dir_" + Guid.NewGuid().ToString("N"), "x.gbk");
                        dlg.PickBackupFileForTest = delegate { return badPath; };
                        dlg.BrowseButtonForTest.PerformClick();
                        Application.DoEvents();
                        dlg.ExecuteButtonForTest.PerformClick();
                        WaitUntilDialogNotBusy(delegate { return dlg.IsBusy; }, 15000);
                        errOk = dlg.LastPopupSucceededForTest == false
                            && !string.IsNullOrWhiteSpace(dlg.LastPopupMessageForTest)
                            && !HeThongIsSuccessMessage(dlg.LastPopupMessageForTest, DatabaseMaintenanceService.BackupSuccessMessage);

                        detail = "init=" + initDisabled + ", pick=" + afterPickEnabled + ", theme=" + warningAndThemeOk
                            + ", layout=" + layoutOk + ", exec=" + execOk + ", err=" + errOk + ", bytes=" + gbkLen;
                    }
                    finally
                    {
                        if (!dlg.IsDisposed)
                            dlg.Close();
                    }
                }
            }

            Check("Hệ thống menu §5: UI hộp Sao lưu CSDL (PerformClick ... & Thực hiện, màu Danger đổi theo theme, gọn 150% DPI)",
                factoryOk && initDisabled && afterPickEnabled && warningAndThemeOk && layoutOk && execOk && errOk,
                SingleLine(detail));
        }

        private static void HeThongRestoreDialogUiTest(
            string db,
            UserSession session,
            ThemeTokens savedTheme,
            string tempDir,
            string validGbk)
        {
            bool factoryOk = ScreenFactory.Has("sys.db.restore");
            bool btnEnableFlowOk = false;
            bool warningAndThemeOk = false;
            bool layoutOk = false;
            bool sameBlockedOk = false;
            bool overwriteNoOk = false;
            bool overwriteYesOk = false;
            bool badGbkUiOk = false;
            string detail = "";

            string existingTarget = Path.Combine(tempDir, "ui_ghi_de.fdb");
            File.Copy(new DatabaseService().TemplatePath, existingTarget, true);
            File.SetAttributes(existingTarget, FileAttributes.Normal);
            File.SetLastWriteTimeUtc(existingTarget, DateTime.UtcNow.AddSeconds(-30));
            long oldLen = new FileInfo(existingTarget).Length;
            DateTime oldTime = File.GetLastWriteTimeUtc(existingTarget);

            string badGbkFile = Path.Combine(tempDir, "ui_fake.gbk");
            File.WriteAllText(badGbkFile, "NOT A VALID GBK BACKUP");
            string badNewTarget = Path.Combine(tempDir, "ui_bad_target.fdb");

            using (Form rawForm = ScreenFactory.Create("sys.db.restore", session))
            {
                var dlg = rawForm as RestoreDatabaseDialog;
                if (dlg != null)
                {
                    dlg.SuppressPopup = true;
                    ShowDialogOffscreen(dlg);
                    try
                    {
                        bool initDisabled = !dlg.ExecuteButtonForTest.Enabled
                            && dlg.SourceBoxForTest.ReadOnly
                            && dlg.TargetBoxForTest.ReadOnly
                            && dlg.Text == "Khôi phục CSDL";

                        ThemeTokens altTheme = CloneWithDistinctDanger(BuiltInThemes.Ocean, savedTheme.Danger);
                        bool warningTextOk = dlg.WarningLabelForTest.Text == DatabaseMaintenanceService.RestoreWarningText;
                        bool initDangerOk = dlg.WarningLabelForTest.ForeColor == savedTheme.Danger;
                        ThemeManager.Apply(altTheme);
                        Application.DoEvents();
                        bool switchedDangerOk = dlg.WarningLabelForTest.ForeColor == altTheme.Danger
                            && dlg.WarningLabelForTest.ForeColor != savedTheme.Danger;
                        ThemeManager.Apply(savedTheme);
                        Application.DoEvents();
                        bool restoredDangerOk = dlg.WarningLabelForTest.ForeColor == savedTheme.Danger;
                        warningAndThemeOk = warningTextOk && initDangerOk && switchedDangerOk && restoredDangerOk;

                        float scale = dlg.DeviceDpi / 96f;
                        layoutOk = !dlg.AutoScroll
                            && !dlg.VerticalScroll.Visible
                            && (dlg.ClientSize.Height / scale) * 1.5f <= 740f
                            && (dlg.ClientSize.Width / scale) * 1.5f <= 1320f;

                        // Chọn 1 ô (File sao lưu) -> nút Thực hiện vẫn mờ.
                        dlg.PickSourceBackupForTest = delegate { return validGbk; };
                        dlg.PickSourceButtonForTest.PerformClick();
                        Application.DoEvents();
                        bool stillDisabledAfterOne = !dlg.ExecuteButtonForTest.Enabled;

                        // Chọn ô 2 (đích trùng CSDL đang mở, khác hoa thường) -> nút Thực hiện sáng -> bấm Thực hiện bị chặn.
                        string sameActive = ToggleCaseForTest(Path.GetFullPath(db));
                        dlg.PickTargetDatabaseForTest = delegate { return sameActive; };
                        dlg.PickTargetButtonForTest.PerformClick();
                        Application.DoEvents();
                        bool enabledAfterTwo = dlg.ExecuteButtonForTest.Enabled;
                        btnEnableFlowOk = initDisabled && stillDisabledAfterOne && enabledAfterTwo;

                        dlg.ExecuteButtonForTest.PerformClick();
                        Application.DoEvents();
                        sameBlockedOk = !dlg.IsBusy
                            && dlg.LastPopupSucceededForTest == false
                            && dlg.LastPopupMessageForTest == DatabaseMaintenanceService.RestoreSameAsActiveError;

                        // Chọn đích đã có file -> hỏi ghi đè: chọn Không -> tệp đích không đổi.
                        dlg.PickTargetDatabaseForTest = delegate { return existingTarget; };
                        dlg.PickTargetButtonForTest.PerformClick();
                        Application.DoEvents();
                        dlg.ConfirmOverwriteForTest = delegate { return false; };
                        dlg.ExecuteButtonForTest.PerformClick();
                        Application.DoEvents();
                        overwriteNoOk = !dlg.IsBusy
                            && dlg.LastConfirmMessageForTest == DatabaseMaintenanceService.RestoreOverwriteConfirmMessage
                            && dlg.LastPopupMessageForTest == null
                            && new FileInfo(existingTarget).Length == oldLen
                            && File.GetLastWriteTimeUtc(existingTarget) == oldTime;

                        // Chọn Có ghi đè -> phục hồi thành công & khớp số dòng SUSER, DMATHANG, SCONFIG.
                        dlg.ConfirmOverwriteForTest = delegate { return true; };
                        dlg.ExecuteButtonForTest.PerformClick();
                        WaitUntilDialogNotBusy(delegate { return dlg.IsBusy; }, 30000);
                        bool overwriteCountsOk = dlg.LastPopupSucceededForTest == true
                            && HeThongIsSuccessMessage(dlg.LastPopupMessageForTest, DatabaseMaintenanceService.RestoreSuccessMessage)
                            && new DatabaseService().TestConnection(existingTarget) == null;
                        if (overwriteCountsOk)
                        {
                            foreach (string tbl in HeThongRestoreVerifyTables)
                            {
                                if (BookingCount(db, "SELECT COUNT(*) FROM " + tbl) != BookingCount(existingTarget, "SELECT COUNT(*) FROM " + tbl))
                                    overwriteCountsOk = false;
                            }
                        }
                        overwriteYesOk = overwriteCountsOk;

                        // Nguồn không phải .gbk + đích mới -> báo lỗi ngắn, không để lại tệp đích hỏng.
                        dlg.PickSourceBackupForTest = delegate { return badGbkFile; };
                        dlg.PickSourceButtonForTest.PerformClick();
                        dlg.PickTargetDatabaseForTest = delegate { return badNewTarget; };
                        dlg.PickTargetButtonForTest.PerformClick();
                        Application.DoEvents();
                        dlg.ConfirmOverwriteForTest = null;
                        dlg.ExecuteButtonForTest.PerformClick();
                        WaitUntilDialogNotBusy(delegate { return dlg.IsBusy; }, 15000);
                        badGbkUiOk = dlg.LastPopupSucceededForTest == false
                            && !string.IsNullOrWhiteSpace(dlg.LastPopupMessageForTest)
                            && !HeThongIsSuccessMessage(dlg.LastPopupMessageForTest, DatabaseMaintenanceService.RestoreSuccessMessage)
                            && !File.Exists(badNewTarget);

                        detail = "en=" + btnEnableFlowOk + ", theme=" + warningAndThemeOk + ", layout=" + layoutOk
                            + ", same=" + sameBlockedOk + ", ovNo=" + overwriteNoOk + ", ovYes=" + overwriteYesOk
                            + ", badGbk=" + badGbkUiOk;
                    }
                    finally
                    {
                        if (!dlg.IsDisposed)
                            dlg.Close();
                    }
                }
            }

            Check("Hệ thống menu §5: UI hộp Khôi phục CSDL (mờ/sáng nút Thực hiện, màu Danger theo theme, gọn 150% DPI, chặn trùng, hỏi ghi đè Có/Không, lỗi .gbk)",
                factoryOk && btnEnableFlowOk && warningAndThemeOk && layoutOk
                && sameBlockedOk && overwriteNoOk && overwriteYesOk && badGbkUiOk,
                SingleLine(detail));
        }

        private static ThemeTokens CloneWithDistinctDanger(ThemeTokens source, Color currentDanger)
        {
            Color distinct = currentDanger.R == 201 && currentDanger.G == 24 && currentDanger.B == 74
                ? Color.FromArgb(145, 18, 62)
                : Color.FromArgb(201, 24, 74);
            return new ThemeTokens
            {
                Name = source.Name + " (Test)",
                Tag = source.Tag,
                Audience = source.Audience,
                Description = source.Description,
                Background = source.Background,
                Surface = source.Surface,
                Text = source.Text,
                TextMuted = source.TextMuted,
                Primary = source.Primary,
                OnPrimary = source.OnPrimary,
                Accent = source.Accent,
                Border = source.Border,
                Danger = distinct,
                Success = source.Success,
                Info = source.Info
            };
        }

        private static void WaitUntilDialogNotBusy(Func<bool> isBusy, int timeoutMs)
        {
            DateTime deadline = DateTime.UtcNow.AddMilliseconds(timeoutMs);
            while (isBusy() && DateTime.UtcNow < deadline)
            {
                Application.DoEvents();
                Thread.Sleep(25);
            }
            Application.DoEvents();
        }
    }
}
