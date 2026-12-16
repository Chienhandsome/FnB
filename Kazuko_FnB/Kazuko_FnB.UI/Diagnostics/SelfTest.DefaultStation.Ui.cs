using System;
using System.Collections.Generic;
using System.IO;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Dialogs;
using Kazuko_FnB.UI.Printing;
using Kazuko_FnB.UI.Touch;

namespace Kazuko_FnB.UI.Diagnostics
{
    public static partial class SelfTest
    {
        private static void DefaultStationAlertUiTests(string db, string tempDir)
        {
            const string expectedMsg = "Chưa có trạm chế biến để in. Vui lòng tạo trạm in.";
            bool msgExact = ServicePrintConstants.KitchenNoStationItems == expectedMsg;

            var adminSession = new UserSession
            {
                UserId = "selftest-ds-admin",
                UserName = "ds_admin",
                DisplayName = "Admin",
                IsAdmin = true,
                DatabasePath = db,
                Permissions = new FunctionPermissions(true)
            };

            var allowedPerms = new FunctionPermissions(false);
            allowedPerms.Add("fn-sys-cfg", RemoteOrderUi.SysConfigFunctionName, RoleModes.View);
            var staffAllowedSession = new UserSession
            {
                UserId = "selftest-ds-allow",
                UserName = "ds_allow",
                DisplayName = "Quan ly",
                IsAdmin = false,
                DatabasePath = db,
                Permissions = allowedPerms
            };

            var staffDeniedSession = new UserSession
            {
                UserId = "selftest-ds-deny",
                UserName = "ds_deny",
                DisplayName = "Phuc vu",
                IsAdmin = false,
                DatabasePath = db,
                Permissions = new FunctionPermissions(false)
            };

            ThemeTokens t = ThemeManager.Current;

            // 1. Máy bàn (ThemedMessageDialog): Admin & nhân viên có quyền -> 2 nút "Mở cấu hình" + "Đóng"; không quyền -> 1 nút "Đóng".
            bool desktopAdminOk = false;
            bool desktopAllowedOk = false;
            bool desktopDeniedOk = false;
            using (var dlg = (ThemedMessageDialog)KitchenNoStationAlert.CreateDialog(adminSession, expectedMsg, false))
            {
                ShowFormOffscreen(dlg, dlg.Size);
                try
                {
                    desktopAdminOk = dlg.Choices.Count == 2
                        && dlg.Choices[0].Text == KitchenNoStationAlert.OpenConfigButtonText
                        && dlg.Choices[1].Text == KitchenNoStationAlert.CloseButtonText
                        && dlg.BackColor == t.Background;
                }
                finally { if (!dlg.IsDisposed) dlg.Close(); }
            }
            using (var dlg = (ThemedMessageDialog)KitchenNoStationAlert.CreateDialog(staffAllowedSession, expectedMsg, false))
            {
                ShowFormOffscreen(dlg, dlg.Size);
                try
                {
                    desktopAllowedOk = dlg.Choices.Count == 2
                        && dlg.Choices[0].Text == KitchenNoStationAlert.OpenConfigButtonText
                        && dlg.Choices[1].Text == KitchenNoStationAlert.CloseButtonText;
                }
                finally { if (!dlg.IsDisposed) dlg.Close(); }
            }
            using (var dlg = (ThemedMessageDialog)KitchenNoStationAlert.CreateDialog(staffDeniedSession, expectedMsg, false))
            {
                ShowFormOffscreen(dlg, dlg.Size);
                try
                {
                    desktopDeniedOk = dlg.Choices.Count == 1
                        && dlg.Choices[0].Text == KitchenNoStationAlert.CloseButtonText;
                }
                finally { if (!dlg.IsDisposed) dlg.Close(); }
            }

            // 2. Cảm ứng (TouchMessageBox): có quyền -> 2 nút "Mở cấu hình" + "Đóng"; không quyền -> 1 nút "Đóng".
            bool touchAdminOk = false;
            bool touchDeniedOk = false;
            using (var dlg = (TouchMessageBox)KitchenNoStationAlert.CreateDialog(adminSession, expectedMsg, true))
            {
                ShowFormOffscreen(dlg, dlg.Size);
                try
                {
                    touchAdminOk = dlg.ChoicesForTest.Count == 2
                        && dlg.ChoicesForTest[0].Text == KitchenNoStationAlert.OpenConfigButtonText
                        && dlg.ChoicesForTest[1].Text == KitchenNoStationAlert.CloseButtonText
                        && dlg.ChoicesForTest[0].FillColor == t.Primary;
                }
                finally { if (!dlg.IsDisposed) dlg.Close(); }
            }
            using (var dlg = (TouchMessageBox)KitchenNoStationAlert.CreateDialog(staffDeniedSession, expectedMsg, true))
            {
                ShowFormOffscreen(dlg, dlg.Size);
                try
                {
                    touchDeniedOk = dlg.ChoicesForTest.Count == 1
                        && dlg.ChoicesForTest[0].Text == KitchenNoStationAlert.CloseButtonText;
                }
                finally { if (!dlg.IsDisposed) dlg.Close(); }
            }

            // 3. Bấm "Mở cấu hình" mở Cấu hình máy in ngay tab theo trạm; bấm "Đóng" không mở; đóng hộp cấu hình không tự in lại.
            var savedShowOverride = KitchenNoStationAlert.ShowDialogOverrideForTest;
            var savedSetupOverride = KitchenNoStationAlert.OpenPrinterSetupOverrideForTest;
            bool openConfigTabOk = false;
            bool closeDoesNotOpenOk = false;
            try
            {
                int setupOpenCount = 0;
                PrinterSetupTab openedTab = PrinterSetupTab.InvoiceByArea;
                bool setupDialogSelectedStationTab = false;

                KitchenNoStationAlert.ShowDialogOverrideForTest = delegate (Form dlg)
                {
                    var themed = dlg as ThemedMessageDialog;
                    ShowFormOffscreen(dlg, dlg.Size);
                    try
                    {
                        if (themed != null && themed.Choices.Count >= 1)
                        {
                            themed.Choices[0].PerformClick();
                            Application.DoEvents();
                        }
                        return dlg.DialogResult;
                    }
                    finally { if (!dlg.IsDisposed) dlg.Close(); }
                };
                KitchenNoStationAlert.OpenPrinterSetupOverrideForTest = delegate (UserSession sess, PrinterSetupTab tab)
                {
                    setupOpenCount++;
                    openedTab = tab;
                    string tabDb = Path.Combine(tempDir, "TABOPEN.FDB");
                    var tabSession = new UserSession
                    {
                        UserId = sess.UserId,
                        UserName = sess.UserName,
                        IsAdmin = sess.IsAdmin,
                        DatabasePath = tabDb,
                        Permissions = sess.Permissions
                    };
                    using (var setupDlg = new PrinterSetupDialog(tabSession, tab, new MemoryKitchenPrinterStore(), new List<AreaRow>()))
                    {
                        ShowFormOffscreen(setupDlg, setupDlg.Size);
                        try
                        {
                            setupDialogSelectedStationTab = setupDlg.TabsForTest.SelectedIndex == (int)PrinterSetupTab.KitchenStations
                                && setupDlg.TabsForTest.SelectedTab != null
                                && setupDlg.TabsForTest.SelectedTab.Text == "Phiếu chế biến — theo trạm";
                        }
                        finally { if (!setupDlg.IsDisposed) setupDlg.Close(); }
                    }
                };

                bool opened = KitchenNoStationAlert.Show(null, adminSession, expectedMsg, false, false);
                openConfigTabOk = opened && setupOpenCount == 1
                    && openedTab == PrinterSetupTab.KitchenStations
                    && setupDialogSelectedStationTab;

                // Bấm "Đóng" trên hộp không quyền -> không mở hộp cấu hình.
                setupOpenCount = 0;
                bool openedByDenied = KitchenNoStationAlert.Show(null, staffDeniedSession, expectedMsg, false, false);
                closeDoesNotOpenOk = !openedByDenied && setupOpenCount == 0;
            }
            finally
            {
                KitchenNoStationAlert.ShowDialogOverrideForTest = savedShowOverride;
                KitchenNoStationAlert.OpenPrinterSetupOverrideForTest = savedSetupOverride;
            }

            Check("Trạm mặc định [Nghiệm thu 6]: hộp cảnh báo theo theme đúng câu chuẩn, có quyền thấy Mở cấu hình + Đóng (mở ngay tab trạm), không quyền chỉ Đóng, cả máy bàn và cảm ứng",
                msgExact && desktopAdminOk && desktopAllowedOk && desktopDeniedOk
                && touchAdminOk && touchDeniedOk && openConfigTabOk && closeDoesNotOpenOk,
                SingleLine("msg=" + msgExact + ", desk=" + desktopAdminOk + "/" + desktopAllowedOk + "/" + desktopDeniedOk
                    + ", touch=" + touchAdminOk + "/" + touchDeniedOk + ", openTab=" + openConfigTabOk + ", close=" + closeDoesNotOpenOk));
        }
    }
}
