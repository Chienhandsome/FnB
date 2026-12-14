using System;
using System.Diagnostics;
using System.IO;
using System.Windows.Forms;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.UI.Printing
{
    /// <summary>
    /// Hàm dùng chung hỏi và mở file Excel sau khi xuất thành công (docs/specs/fb1412-sua-nho.md mục S3):
    /// không hỏi nếu file không tồn tại; hỏi bằng <see cref="PrintConstants.ConfirmOpenExportedFileMessage"/>;
    /// mở bằng <see cref="ProcessStartInfo.UseShellExecute"/>; mở lỗi thì cảnh báo một câu và không văng ngoại lệ.
    /// </summary>
    internal static class ExportedFileOpener
    {
        public static bool AskAndOpen(IWin32Window owner, string filePath)
        {
            return AskAndOpen(owner, filePath, null);
        }

        internal static bool AskAndOpen(IWin32Window owner, string filePath, Action<string> onError)
        {
            if (!ConfirmOpen(owner, filePath))
                return false;

            try
            {
                StartShellOpen(filePath);
                return true;
            }
            catch (Exception)
            {
                string message = FormatOpenError(filePath);
                if (onError != null)
                    onError(message);
                Msg.Warning(owner, message);
                return false;
            }
        }

        internal static bool ConfirmOpen(IWin32Window owner, string filePath)
        {
            if (!FileExists(filePath))
                return false;
            return Msg.Confirm(owner, PrintConstants.ConfirmOpenExportedFileMessage);
        }

        internal static void StartShellOpen(string filePath)
        {
            if (!FileExists(filePath))
                return;
            Process.Start(new ProcessStartInfo(filePath) { UseShellExecute = true });
        }

        internal static string FormatOpenError(string filePath)
        {
            return "Không mở được file: " + (filePath ?? "");
        }

        private static bool FileExists(string filePath)
        {
            return !string.IsNullOrWhiteSpace(filePath) && File.Exists(filePath);
        }
    }
}
