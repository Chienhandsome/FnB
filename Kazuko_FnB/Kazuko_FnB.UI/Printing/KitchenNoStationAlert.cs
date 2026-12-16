using System;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.UI.Dialogs;
using Kazuko_FnB.UI.Touch;

namespace Kazuko_FnB.UI.Printing
{
    /// <summary>
    /// Hộp cảnh báo theo theme khi không có trạm chế biến để in (docs/specs/tram-mac-dinh.md §4):
    /// - Người có quyền "Cấu hình toàn hệ thống" (admin luôn có): hai nút "Mở cấu hình" và "Đóng".
    /// - Người không có quyền: chỉ có nút "Đóng".
    /// - Bấm "Mở cấu hình" mở Cấu hình máy in ngay tab "Phiếu chế biến — theo trạm"; đóng xong không tự in lại.
    /// </summary>
    internal static class KitchenNoStationAlert
    {
        public const string OpenConfigButtonText = "Mở cấu hình";
        public const string CloseButtonText = "Đóng";

        internal static Func<Form, DialogResult> ShowDialogOverrideForTest;
        internal static Action<UserSession, PrinterSetupTab> OpenPrinterSetupOverrideForTest;
        internal static int AlertShowCountForTest;
        internal static string LastAlertMessageForTest;

        public static bool CanOpenPrinterSetup(UserSession session)
        {
            return RemoteOrderUi.CanManage(session);
        }

        public static Form CreateDialog(UserSession session, string message, bool touchMode)
        {
            string text = string.IsNullOrWhiteSpace(message)
                ? ServicePrintConstants.KitchenNoStationItems
                : message;
            string primary = CanOpenPrinterSetup(session) ? OpenConfigButtonText : null;
            if (touchMode)
                return new TouchMessageBox(text, "Cảnh báo", MessageBoxIcon.Warning, primary, CloseButtonText);
            return new ThemedMessageDialog(text, "Cảnh báo", MessageBoxIcon.Warning, primary, CloseButtonText);
        }

        /// <summary>
        /// Hiện hộp cảnh báo không có trạm chế biến. Trả true nếu người dùng bấm "Mở cấu hình" (đã mở xong hộp cấu hình).
        /// </summary>
        public static bool Show(
            IWin32Window owner,
            UserSession session,
            string message,
            bool touchMode,
            bool suppressPopup = false)
        {
            string text = string.IsNullOrWhiteSpace(message)
                ? ServicePrintConstants.KitchenNoStationItems
                : message;

            AlertShowCountForTest++;
            LastAlertMessageForTest = text;
            Msg.CallsForTest++;
            Msg.LastTextForTest = text;

            if (ShowDialogOverrideForTest == null && (suppressPopup || Msg.SilentForTest))
                return false;

            DialogResult result;
            using (Form dlg = CreateDialog(session, text, touchMode))
            {
                if (ShowDialogOverrideForTest != null)
                {
                    result = ShowDialogOverrideForTest(dlg);
                }
                else
                {
                    IWin32Window validOwner = ResolveValidOwner(owner);
                    if (validOwner == null && Form.ActiveForm == null)
                    {
                        dlg.StartPosition = FormStartPosition.CenterScreen;
                        dlg.ShowInTaskbar = true;
                    }
                    result = validOwner == null ? dlg.ShowDialog() : dlg.ShowDialog(validOwner);
                }
            }

            if (result == DialogResult.OK && CanOpenPrinterSetup(session))
            {
                if (OpenPrinterSetupOverrideForTest != null)
                {
                    OpenPrinterSetupOverrideForTest(session, PrinterSetupTab.KitchenStations);
                }
                else if (session != null)
                {
                    IWin32Window validOwner = ResolveValidOwner(owner);
                    using (var setup = new PrinterSetupDialog(session, PrinterSetupTab.KitchenStations))
                    {
                        if (validOwner == null)
                            setup.ShowDialog();
                        else
                            setup.ShowDialog(validOwner);
                    }
                }
                return true;
            }

            return false;
        }

        private static IWin32Window ResolveValidOwner(IWin32Window owner)
        {
            var ctrl = owner as Control;
            if (ctrl != null && (ctrl.IsDisposed || ctrl.Disposing || !ctrl.IsHandleCreated || !ctrl.Visible))
                return null;
            return owner;
        }
    }
}
