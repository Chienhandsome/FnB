using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Services.ServerMode
{
    /// <summary>Kết quả bật hoặc tắt máy chủ. Cancelled = người dùng từ chối quyền quản trị, máy còn nguyên như cũ.</summary>
    public sealed class ServerModeResult
    {
        public bool Success { get; private set; }
        public bool Cancelled { get; private set; }
        public string Message { get; private set; }

        internal static ServerModeResult Ok(string message)
        {
            return new ServerModeResult { Success = true, Message = message };
        }

        internal static ServerModeResult Fail(string message, bool cancelled = false)
        {
            return new ServerModeResult { Message = message, Cancelled = cancelled };
        }
    }

    /// <summary>
    /// "Dùng máy này làm máy chủ" và "Thôi làm máy chủ" (may-chu-may-con/ket-noi.md §2). Phần này chạy bằng quyền thường;
    /// phần cần quyền quản trị là <see cref="ServerInstaller"/>, chạy trong tiến trình riêng và chỉ hỏi quyền một lần.
    /// </summary>
    public sealed class ServerModeService
    {
        public const string InstallFlag = "--bat-may-chu";
        public const string UninstallFlag = "--tat-may-chu";
        public const string BackupReason = "truoc-khi-bat-may-chu";
        private const int ErrorCancelled = 1223;
        private const int ElevatedTimeoutMs = 180000;

        private readonly Func<string, int> _runElevated;

        public ServerModeService()
            : this(RunElevated)
        {
        }

        /// <summary><paramref name="runElevated"/>: nhận tham số dòng lệnh, trả mã <see cref="ServerSetupStep"/>.</summary>
        internal ServerModeService(Func<string, int> runElevated)
        {
            _runElevated = runElevated;
        }

        /// <summary>null = bật được; ngược lại là câu nói cần làm gì.</summary>
        public static string CheckDatabase(string databasePath)
        {
            if (DataLocation.IsRemotePath(databasePath))
                return "Máy này đang dùng dữ liệu của máy khác nên không làm máy chủ được.";
            if (string.IsNullOrWhiteSpace(databasePath) || !File.Exists(databasePath))
                return "Không tìm thấy tệp dữ liệu.";
            string full = Path.GetFullPath(databasePath);
            string folder = Path.GetDirectoryName(full);
            string root = Path.GetPathRoot(full);
            if (full.StartsWith(@"\\", StringComparison.Ordinal) || new DriveInfo(root).DriveType != DriveType.Fixed)
                return "Dữ liệu phải nằm trên ổ cứng của chính máy này, không để ở USB hay ổ mạng.";
            if (string.Equals(folder.TrimEnd('\\'), root.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase))
                return "Dữ liệu đang nằm ngay ngoài ổ đĩa. Hãy chuyển vào một thư mục riêng rồi thử lại.";
            if (full.Any(c => c > 126 || c == ';' || c == '#'))
                return "Đường dẫn dữ liệu có dấu hoặc ký tự đặc biệt. Hãy chuyển dữ liệu vào thư mục tên không dấu, ví dụ "
                    + AppPaths.DefaultDataDirectory + ".";
            return null;
        }

        public ServerModeResult TurnOn(UserSession session, Action<string> progress)
        {
            if (session == null || !session.IsAdmin)
                return ServerModeResult.Fail("Chỉ quản trị viên được bật máy chủ.");
            string error = CheckDatabase(session.DatabasePath);
            if (error != null)
                return ServerModeResult.Fail(error);

            progress("Đang sao lưu dữ liệu...");
            DatabaseOperationResult backup = SafetyBackup.Run(session.DatabasePath, BackupReason);
            if (!backup.Success)
                return ServerModeResult.Fail("Chưa bật máy chủ vì không sao lưu được. " + backup.Message);

            progress("Đang cài dịch vụ dữ liệu. Hãy bấm Có khi Windows hỏi quyền.");
            KazukoConnection.ReleaseIdle();
            ServerModeResult run = Elevate(InstallFlag + " " + Encode(session.DatabasePath), "Chưa bật máy chủ. ");
            if (!run.Success)
                return run;

            progress("Đang kiểm tra...");
            ServerModeStore.Apply();
            string open = new DatabaseService().TestConnection(session.DatabasePath);
            if (open != null)
                return ServerModeResult.Fail("Đã cài dịch vụ nhưng chưa mở được dữ liệu. " + open
                    + " Hãy bấm Thôi làm máy chủ để về như cũ.");
            return ServerModeResult.Ok("Máy này đã là máy chủ." + Environment.NewLine
                + "Hãy đặt máy không tự ngủ và nên cắm dây mạng, để các máy con luôn kết nối được.");
        }

        public ServerModeResult TurnOff(UserSession session, Action<string> progress)
        {
            if (session == null || !session.IsAdmin)
                return ServerModeResult.Fail("Chỉ quản trị viên được tắt máy chủ.");
            ServerModeResult run = Remove(progress);
            if (!run.Success)
                return run;
            string open = new DatabaseService().TestConnection(session.DatabasePath);
            return open == null
                ? ServerModeResult.Ok("Máy này không còn là máy chủ. Dữ liệu vẫn còn nguyên.")
                : ServerModeResult.Fail("Đã gỡ dịch vụ nhưng chưa mở lại được dữ liệu. " + open);
        }

        /// <summary>Gỡ dịch vụ khi gỡ phần mềm. Máy không làm máy chủ thì không hỏi quyền.</summary>
        public ServerModeResult RemoveForUninstall()
        {
            return IsPresent() ? Remove(delegate { }) : ServerModeResult.Ok("");
        }

        /// <summary>Đang là máy chủ, hoặc còn sót dịch vụ của lần cài dở.</summary>
        public static bool IsPresent()
        {
            return ServerModeStore.IsOn || ServerInstaller.IsServiceInstalled();
        }

        private ServerModeResult Remove(Action<string> progress)
        {
            progress("Đang gỡ dịch vụ dữ liệu. Hãy bấm Có khi Windows hỏi quyền.");
            KazukoConnection.ReleaseIdle();
            ServerModeResult run = Elevate(UninstallFlag, "Máy này vẫn là máy chủ. ");
            if (run.Success)
                ServerModeStore.Apply();
            return run;
        }

        private ServerModeResult Elevate(string arguments, string prefix)
        {
            try
            {
                int code = _runElevated(arguments);
                return code == (int)ServerSetupStep.Done
                    ? ServerModeResult.Ok("")
                    : ServerModeResult.Fail(prefix + ServerSetupText.Failed((ServerSetupStep)code));
            }
            catch (Win32Exception ex)
            {
                if (ex.NativeErrorCode == ErrorCancelled)
                    return ServerModeResult.Fail(prefix + "Bạn đã từ chối cấp quyền quản trị.", true);
                return ServerModeResult.Fail(prefix + UserError.Text(ex));
            }
            catch (TimeoutException ex)
            {
                return ServerModeResult.Fail(prefix + UserError.Text(ex));
            }
        }

        private static int RunElevated(string arguments)
        {
            var psi = new ProcessStartInfo
            {
                FileName = Process.GetCurrentProcess().MainModule.FileName,
                Arguments = arguments,
                Verb = "runas",
                UseShellExecute = true
            };
            using (Process p = Process.Start(psi))
            {
                if (!p.WaitForExit(ElevatedTimeoutMs))
                    throw new TimeoutException("Bước cài đặt chạy quá 3 phút. Hãy khởi động lại máy rồi mở lại phần mềm.");
                return p.ExitCode;
            }
        }

        /// <summary>Mã hóa đường dẫn thành một từ, khỏi lo dấu nháy và khoảng trắng trên dòng lệnh.</summary>
        private static string Encode(string text)
        {
            return Convert.ToBase64String(Encoding.UTF8.GetBytes(text));
        }

        /// <summary>Tiến trình quyền quản trị; trả null nếu dòng lệnh không phải của phần này.</summary>
        public static int? RunCommand(string[] args)
        {
            if (args.Length == 2 && args[0] == InstallFlag)
                return (int)ServerInstaller.Install(Encoding.UTF8.GetString(Convert.FromBase64String(args[1])));
            if (args.Length == 1 && args[0] == UninstallFlag)
                return (int)ServerInstaller.Uninstall(null);
            return null;
        }
    }
}
