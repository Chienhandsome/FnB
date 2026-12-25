using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Security.Principal;
using System.ServiceProcess;
using System.Text;
using System.Threading;
using FirebirdSql.Data.FirebirdClient;
using FirebirdSql.Data.Services;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Microsoft.Win32;

namespace Kazuko_FnB.Services.ServerMode
{
    /// <summary>
    /// Phần cần quyền quản trị Windows (may-chu-may-con/ket-noi.md §2): chép tệp, tạo dịch vụ, mở tường lửa, và làm ngược lại.
    /// Chạy trong tiến trình riêng; bước nào hỏng thì gỡ hết phần đã làm rồi trả mã bước đó.
    /// </summary>
    public static class ServerInstaller
    {
        public const string ServiceName = AppBrand.ObjectPrefix + "Server";
        public const string FirewallRuleName = AppBrand.FolderName + " - May chu du lieu";
        public const string ServiceInstanceName = AppBrand.ObjectPrefix;
        public const string ServiceDisplayName = AppBrand.FolderName + " - Du lieu";
        public const string ServiceDescription = "Phuc vu du lieu " + AppBrand.FolderName + " cho cac may trong quan.";
        public static string IpcName { get { return AppBrand.ObjectPrefix.ToUpperInvariant(); } }
        public static string RemotePipeName { get { return AppBrand.ObjectPrefix.ToLowerInvariant(); } }
        public const int FirstPort = 3055;
        public const int LastPort = 3064;
        private const string ServiceAccount = @"NT SERVICE\" + ServiceName;
        private const string FactoryPassword = "masterkey"; // mật khẩu có sẵn của Firebird, thay ngay trước khi mở mạng
        private const int OpenDataAttempts = 15;
        private const int StepLimitMs = 40000;
        private const string RestrictSetting = "DatabaseAccess = Restrict ";

        /// <summary>Tệp dịch vụ đi kèm bộ cài, nằm cạnh app.</summary>
        public static string SourceDirectory
        {
            get { return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "may-chu"); }
        }

        /// <summary>Trong Program Files: người dùng thường không thay được tệp của dịch vụ.</summary>
        public static string InstallDirectory
        {
            get
            {
                string root = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);
                if (string.IsNullOrEmpty(root))
                    root = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
                return Path.Combine(root, AppBrand.FolderName + " Server");
            }
        }

        private static string RunDirectory
        {
            get { return Path.Combine(InstallDirectory, "run"); }
        }

        /// <summary>
        /// Thư mục khóa chung của mọi bản Firebird 2.5 trên máy (kể cả bản nhúng). Không đặt riêng: các bản dùng chung tên
        /// vùng nhớ, khác thư mục thì bản mở sau treo mãi khi máy có sẵn một dịch vụ Firebird khác.
        /// </summary>
        private static string SharedLockDirectory
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "firebird"); }
        }

        public static bool IsServiceInstalled()
        {
            return ServiceController.GetServices().Any(s => string.Equals(s.ServiceName, ServiceName, StringComparison.OrdinalIgnoreCase));
        }

        public static ServerSetupStep Install(string databasePath)
        {
            ServerSetupStep step = ServerSetupStep.Prepare;
            string folder = null;
            try
            {
                string fullPath = Path.GetFullPath(databasePath);
                folder = Path.GetDirectoryName(fullPath);
                if (!File.Exists(fullPath) || !File.Exists(Path.Combine(SourceDirectory, @"bin\fbserver.exe")))
                    return step;
                if (Uninstall(null) != ServerSetupStep.Done) // còn sót từ lần trước
                    return ServerSetupStep.RemoveService;
                int port = FreePort();

                step = ServerSetupStep.CopyFiles;
                CopyFiles();
                WriteConfig(folder, port, true);

                step = ServerSetupStep.CreateService;
                CreateService();

                step = ServerSetupStep.Permissions;
                Grant(folder, true);
                Grant(RunDirectory, true);
                Directory.CreateDirectory(SharedLockDirectory);
                Grant(SharedLockDirectory, true);
                Grant(Path.Combine(InstallDirectory, "security2.fdb"), false);
                Grant(Path.Combine(InstallDirectory, "firebird.log"), false);

                step = ServerSetupStep.StartService;
                Start(port);

                step = ServerSetupStep.Password;
                string password = NewPassword();
                Within(StepLimitMs, () => SetPassword(port, password));

                // Lúc này dịch vụ mới chỉ nghe trong máy. Đổi mật khẩu xong mới cho máy khác nối.
                step = ServerSetupStep.StartService;
                Stop();
                WriteConfig(folder, port, false);
                Start(port);

                step = ServerSetupStep.OpenData;
                var served = new ServedData(folder, port, password);
                Within(StepLimitMs, () => CheckData(served, fullPath));

                step = ServerSetupStep.Firewall;
                WindowsCommands.Require("netsh.exe", "advfirewall firewall add rule name=\"" + FirewallRuleName
                    + "\" dir=in action=allow protocol=TCP localport=" + port + " profile=any remoteip=localsubnet program=\""
                    + Path.Combine(InstallDirectory, @"bin\fbserver.exe") + "\"");
                // Cổng ghép máy: chỉ app này, và app chỉ nghe trong lúc hộp Thêm máy con đang mở.
                WindowsCommands.Require("netsh.exe", "advfirewall firewall add rule name=\"" + FirewallRuleName
                    + "\" dir=in action=allow protocol=TCP localport=" + PairingWire.Port + " profile=any remoteip=localsubnet program=\""
                    + Process.GetCurrentProcess().MainModule.FileName + "\"");

                step = ServerSetupStep.SaveSettings;
                ServerModeStore.Save(served);
                return ServerSetupStep.Done;
            }
            catch (Exception ex)
            {
                UserError.WriteLog(ex);
                Uninstall(folder);
                return step;
            }
        }

        /// <summary>Gỡ dịch vụ, tường lửa, tệp chương trình và thiết lập. Không đụng tệp dữ liệu.</summary>
        public static ServerSetupStep Uninstall(string dataFolder)
        {
            try
            {
                if (dataFolder == null)
                    dataFolder = ConfiguredFolder();
                WindowsCommands.Run("netsh.exe", "advfirewall firewall delete rule name=\"" + FirewallRuleName + "\"");
                if (IsServiceInstalled())
                {
                    if (dataFolder != null && Directory.Exists(dataFolder))
                        TryRevoke(dataFolder);
                    if (Directory.Exists(SharedLockDirectory))
                        TryRevoke(SharedLockDirectory);
                    Stop();
                    WindowsCommands.Require("sc.exe", "delete " + ServiceName);
                    WaitUntil(() => !IsServiceInstalled(), 15000, "Dịch vụ chưa gỡ xong.");
                }
                if (Directory.Exists(InstallDirectory))
                    DeleteInstallDirectory();
                ServerModeStore.Delete();
                return ServerSetupStep.Done;
            }
            catch (Exception ex)
            {
                UserError.WriteLog(ex);
                return ServerSetupStep.RemoveService;
            }
        }

        /// <summary>Thư mục đang cấp cho dịch vụ, đọc từ firebird.conf vì lần cài dở chưa kịp ghi thiết lập.</summary>
        private static string ConfiguredFolder()
        {
            string conf = Path.Combine(InstallDirectory, "firebird.conf");
            if (!File.Exists(conf))
                return null;
            string line = File.ReadAllLines(conf).FirstOrDefault(l => l.StartsWith(RestrictSetting, StringComparison.Ordinal));
            return line == null ? null : line.Substring(RestrictSetting.Length).Trim();
        }

        private static int FreePort()
        {
            var busy = IPGlobalProperties.GetIPGlobalProperties().GetActiveTcpListeners().Select(e => e.Port).ToList();
            for (int p = FirstPort; p <= LastPort; p++)
                if (!busy.Contains(p))
                    return p;
            throw new InvalidOperationException("Các cổng 3055 đến 3064 đều bận.");
        }

        private static void CopyFiles()
        {
            foreach (string source in Directory.GetFiles(SourceDirectory, "*", SearchOption.AllDirectories))
            {
                string target = Path.Combine(InstallDirectory, source.Substring(SourceDirectory.Length + 1));
                Directory.CreateDirectory(Path.GetDirectoryName(target));
                File.Copy(source, target, true);
            }
            // Tệp tài khoản trắng của Firebird mang đuôi .goc trong bộ cài, để không lẫn với tệp dữ liệu.
            string blank = Path.Combine(InstallDirectory, "security2.goc");
            File.Copy(blank, Path.Combine(InstallDirectory, "security2.fdb"), true);
            File.Delete(blank);
            File.WriteAllText(Path.Combine(InstallDirectory, "firebird.log"), "");
            Directory.CreateDirectory(RunDirectory);
        }

        private static void WriteConfig(string dataFolder, int port, bool thisPcOnly)
        {
            var sb = new StringBuilder();
            sb.AppendLine("RemoteServicePort = " + port);
            if (thisPcOnly)
                sb.AppendLine("RemoteBindAddress = " + ServedData.LocalAddress);
            sb.AppendLine("IpcName = " + IpcName);
            sb.AppendLine("RemotePipeName = " + RemotePipeName);
            sb.AppendLine(RestrictSetting + dataFolder);
            sb.AppendLine("ExternalFileAccess = None");
            sb.AppendLine("DefaultDbCachePages = 8192");
            sb.AppendLine("DummyPacketInterval = 15"); // giây; để nhận ra máy con đã tắt
            File.WriteAllText(Path.Combine(InstallDirectory, "firebird.conf"), sb.ToString(), Encoding.ASCII);
        }

        private static void CreateService()
        {
            string exe = Path.Combine(InstallDirectory, @"bin\fbserver.exe");
            WindowsCommands.Require("sc.exe", "create " + ServiceName + " binPath= \"\\\"" + exe + "\\\" -s " + ServiceInstanceName + "\" start= auto obj= \""
                + ServiceAccount + "\" DisplayName= \"" + ServiceDisplayName + "\"");
            WindowsCommands.Run("sc.exe", "description " + ServiceName + " \"" + ServiceDescription + "\"");
            WindowsCommands.Run("sc.exe", "failure " + ServiceName + " reset= 86400 actions= restart/5000/restart/5000/restart/30000");
            // Thư mục gốc riêng: không có thì Firebird tìm trong registry và lấy nhầm cấu hình của bản Firebird khác trên máy.
            using (RegistryKey key = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Services\" + ServiceName, true))
                key.SetValue("Environment", new[]
                {
                    "FIREBIRD=" + InstallDirectory,
                    "FIREBIRD_TMP=" + RunDirectory
                }, RegistryValueKind.MultiString);
        }

        // Dùng icacls: thư mục có danh sách quyền không theo thứ tự chuẩn thì lớp quyền của .NET từ chối sửa.
        private static void Grant(string path, bool folder)
        {
            WindowsCommands.Require("icacls.exe", "\"" + path + "\" /grant \"*" + ServiceSid() + ":" + (folder ? "(OI)(CI)" : "") + "(M)\"");
        }

        private static void Revoke(string folder)
        {
            WindowsCommands.Require("icacls.exe", "\"" + folder + "\" /remove:g \"*" + ServiceSid() + "\"");
        }

        /// <summary>Còn sót quyền của dịch vụ đã gỡ thì vô hại, nên không để nó chặn việc gỡ dịch vụ.</summary>
        private static void TryRevoke(string folder)
        {
            try
            {
                Revoke(folder);
            }
            catch (Exception ex)
            {
                UserError.WriteLog(ex);
            }
        }

        private static string ServiceSid()
        {
            return new NTAccount(ServiceAccount).Translate(typeof(SecurityIdentifier)).Value;
        }

        private static void Start(int port)
        {
            using (var sc = new ServiceController(ServiceName))
            {
                sc.Start();
                sc.WaitForStatus(ServiceControllerStatus.Running, TimeSpan.FromSeconds(20));
            }
            WaitUntil(() => IsListening(port), 15000, "Dịch vụ chưa nhận kết nối.");
        }

        private static void Stop()
        {
            using (var sc = new ServiceController(ServiceName))
            {
                if (sc.Status == ServiceControllerStatus.Stopped)
                    return;
                if (sc.Status != ServiceControllerStatus.StopPending)
                    sc.Stop();
                try
                {
                    sc.WaitForStatus(ServiceControllerStatus.Stopped, TimeSpan.FromSeconds(15));
                }
                catch (System.ServiceProcess.TimeoutException)
                {
                    KillServiceProcess(); // dịch vụ bị treo thì không nhận lệnh dừng
                    sc.WaitForStatus(ServiceControllerStatus.Stopped, TimeSpan.FromSeconds(15));
                }
            }
        }

        /// <summary>Chỉ kết thúc fbserver.exe chạy từ thư mục cài của mình, không đụng bản Firebird khác trên máy.</summary>
        private static void KillServiceProcess()
        {
            string exe = Path.Combine(InstallDirectory, @"bin\fbserver.exe");
            foreach (Process p in Process.GetProcessesByName("fbserver"))
                using (p)
                {
                    if (!string.Equals(ProcessPath(p), exe, StringComparison.OrdinalIgnoreCase))
                        continue;
                    p.Kill();
                    p.WaitForExit(10000);
                }
        }

        private static string ProcessPath(Process p)
        {
            try
            {
                return p.MainModule.FileName;
            }
            catch (Exception ex) when (ex is Win32Exception || ex is InvalidOperationException)
            {
                return null; // bản 64-bit hoặc vừa thoát: không phải của mình
            }
        }

        private static bool IsListening(int port)
        {
            try
            {
                using (var c = new TcpClient())
                    c.Connect(ServedData.LocalAddress, port);
                return true;
            }
            catch (SocketException)
            {
                return false;
            }
        }

        /// <summary>Thư viện Firebird có thể chờ mãi khi dịch vụ không trả lời; quá giờ thì báo hỏng để còn gỡ lại.</summary>
        private static void Within(int limitMs, Action work)
        {
            Exception error = null;
            var thread = new Thread(() =>
            {
                try
                {
                    work();
                }
                catch (Exception ex)
                {
                    error = ex;
                }
            }) { IsBackground = true };
            thread.Start();
            if (!thread.Join(limitMs))
                throw new System.TimeoutException("Dịch vụ dữ liệu không trả lời.");
            if (error != null)
                throw new InvalidOperationException(error.Message, error);
        }

        private static void WaitUntil(Func<bool> done, int timeoutMs, string error)
        {
            DateTime end = DateTime.UtcNow.AddMilliseconds(timeoutMs);
            while (!done())
            {
                if (DateTime.UtcNow > end)
                    throw new System.TimeoutException(error);
                Thread.Sleep(200);
            }
        }

        /// <summary>Firebird 2.5 chỉ tính 8 ký tự đầu, nên sinh đúng 8 ký tự ngẫu nhiên.</summary>
        private static string NewPassword()
        {
            const string letters = "ABCDEFGHJKLMNPQRSTUVWXYZabcdefghijkmnopqrstuvwxyz0123456789+-_=";
            var sb = new StringBuilder();
            using (var rng = new RNGCryptoServiceProvider())
            {
                var one = new byte[1];
                while (sb.Length < 8)
                {
                    rng.GetBytes(one);
                    if (one[0] < letters.Length * (256 / letters.Length)) // bỏ phần dư để các ký tự đều nhau
                        sb.Append(letters[one[0] % letters.Length]);
                }
            }
            return sb.ToString();
        }

        private static void SetPassword(int port, string password)
        {
            var csb = new FbConnectionStringBuilder
            {
                ServerType = FbServerType.Default,
                DataSource = ServedData.LocalAddress,
                Port = port,
                UserID = ServedData.ServiceUser,
                Password = FactoryPassword,
                Pooling = false
            };
            var security = new FbSecurity { ConnectionString = csb.ToString() };
            security.ModifyUser(new FbUserData { UserName = ServedData.ServiceUser, UserPassword = password });
        }

        private static void CheckData(ServedData served, string databasePath)
        {
            KazukoConnection.Serve(served);
            try
            {
                for (int i = 1; ; i++)
                {
                    try
                    {
                        using (FbConnection conn = KazukoConnection.OpenOnce(databasePath))
                            DbHelper.Scalar(conn, null, "SELECT COUNT(*) FROM SUSER");
                        return;
                    }
                    catch (Exception)
                    {
                        // App có thể đang đọc dở bằng bản nhúng: chờ rồi thử lại.
                        if (i >= OpenDataAttempts)
                            throw;
                        Thread.Sleep(1000);
                    }
                }
            }
            finally
            {
                KazukoConnection.Serve(null);
            }
        }

        private static void DeleteInstallDirectory()
        {
            for (int i = 0; ; i++)
            {
                try
                {
                    Directory.Delete(InstallDirectory, true);
                    return;
                }
                catch (Exception ex)
                {
                    if (i >= 20 || !(ex is IOException || ex is UnauthorizedAccessException))
                        throw;
                    Thread.Sleep(500); // tiến trình dịch vụ vừa dừng, Windows chưa nhả tệp
                }
            }
        }
    }
}
