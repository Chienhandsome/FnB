using System;
using System.IO;
using System.Security.AccessControl;
using System.Security.Principal;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Services
{
    /// <summary>
    /// Thư mục dữ liệu mặc định: %ProgramData%\Kivaro FnB\Data (spec theo-kivaro/bo-cai.md §1).
    /// DATA.FDB và các tệp phụ (_HDDT, _TRAM, _APPFOOD) nằm cạnh nhau; sao lưu mặc định vào Data\Backup.
    /// </summary>
    public static class AppPaths
    {
        public const string DefaultDatabaseFileName = "DATA.FDB";

        /// <summary>%ProgramData%\Kivaro FnB. Thư mục "Data" nằm trong đây (quy ước chung của sao lưu: &lt;gốc&gt;\Data\Backup).</summary>
        public static string DefaultRoot
        {
            get
            {
                return Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), AppBrand.FolderName);
            }
        }

        public static string DefaultDataDirectory
        {
            get { return Path.Combine(DefaultRoot, "Data"); }
        }

        public static string DefaultDatabasePath
        {
            get { return Path.Combine(DefaultDataDirectory, DefaultDatabaseFileName); }
        }

        /// <summary>
        /// Thư mục cho các tệp cấu hình riêng của PC này đặt cạnh CSDL (màn hình phụ, TV, VietQR). Dữ liệu ở máy chủ khác
        /// thì dùng thư mục data mặc định của PC này; không có đường dẫn thì trả null.
        /// </summary>
        public static string SideFileDirectory(string databasePath)
        {
            if (string.IsNullOrWhiteSpace(databasePath))
                return null;
            if (Data.DataLocation.IsRemotePath(databasePath))
                return DefaultDataDirectory;
            return Path.GetDirectoryName(databasePath.Trim());
        }

        /// <summary>Đường dẫn có nằm trong thư mục data mặc định (không phân biệt hoa thường).</summary>
        public static bool IsInDefaultDataDirectory(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
                return false;
            try
            {
                string dir = Path.GetFullPath(path.Trim());
                string root = Path.GetFullPath(DefaultDataDirectory).TrimEnd('\\') + "\\";
                return dir.StartsWith(root, StringComparison.OrdinalIgnoreCase);
            }
            catch (ArgumentException)
            {
                return false;
            }
            catch (NotSupportedException)
            {
                return false;
            }
        }

        /// <summary>Đường dẫn có trùng với thư mục gốc mặc định (%ProgramData%\Kivaro FnB).</summary>
        public static bool IsDefaultRoot(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
                return false;
            try
            {
                string dir = Path.GetFullPath(path.Trim()).TrimEnd('\\');
                string root = Path.GetFullPath(DefaultRoot).TrimEnd('\\');
                return string.Equals(dir, root, StringComparison.OrdinalIgnoreCase);
            }
            catch (ArgumentException)
            {
                return false;
            }
            catch (NotSupportedException)
            {
                return false;
            }
        }

        /// <summary>
        /// Tạo thư mục gốc mặc định (%ProgramData%\Kivaro FnB) và cấp nhóm Users quyền Modify (kế thừa)
        /// trước khi ghi key hoặc mốc dùng thử. Trả null nếu xong; trả lời cảnh báo nếu chưa cấp được quyền.
        /// </summary>
        public static string EnsureDefaultRootDirectory()
        {
            string root = DefaultRoot;
            return EnsureUsersModify(root, new[] { root });
        }

        /// <summary>
        /// Tạo thư mục data mặc định và cấp nhóm Users quyền Modify (kế thừa) để tài khoản Windows khác ghi được.
        /// Trả null nếu xong; trả lời cảnh báo ngắn nếu thư mục đã tạo nhưng chưa cấp được quyền.
        /// Ném <see cref="IOException"/>/<see cref="UnauthorizedAccessException"/> nếu không tạo được thư mục.
        /// </summary>
        public static string EnsureDefaultDataDirectory()
        {
            string dir = DefaultDataDirectory;
            return EnsureUsersModify(dir, new[] { DefaultRoot, dir });
        }

        private static string EnsureUsersModify(string targetDir, string[] grantDirs)
        {
            Directory.CreateDirectory(targetDir);
            try
            {
                // Thư mục có thể do chỗ khác tạo trước (ví dụ sao lưu tự động): chỉ bỏ qua khi Users đã đủ quyền.
                if (UsersCanModify(new DirectoryInfo(targetDir)))
                    return null;

                var users = new SecurityIdentifier(WellKnownSidType.BuiltinUsersSid, null);
                foreach (string d in grantDirs)
                {
                    var info = new DirectoryInfo(d);
                    DirectorySecurity sec = info.GetAccessControl();
                    sec.AddAccessRule(new FileSystemAccessRule(
                        users,
                        FileSystemRights.Modify,
                        InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit,
                        PropagationFlags.None,
                        AccessControlType.Allow));
                    info.SetAccessControl(sec);
                }
                return null;
            }
            catch (UnauthorizedAccessException)
            {
                return CannotGrantMessage;
            }
            catch (InvalidOperationException)
            {
                return CannotGrantMessage;
            }
            catch (IOException)
            {
                return CannotGrantMessage;
            }
        }

        /// <summary>
        /// Tạo thư mục (và thư mục cha). Nếu nằm trong thư mục data mặc định thì đi qua
        /// <see cref="EnsureDefaultDataDirectory"/> để luôn cấp quyền cho Users; cảnh báo cấp quyền bỏ qua ở đây.
        /// </summary>
        public static void EnsureDirectory(string dir)
        {
            if (string.IsNullOrWhiteSpace(dir))
                return;
            if (IsInDefaultDataDirectory(dir.TrimEnd('\\') + "\\"))
                EnsureDefaultDataDirectory();
            Directory.CreateDirectory(dir);
        }

        private static bool UsersCanModify(DirectoryInfo info)
        {
            var users = new SecurityIdentifier(WellKnownSidType.BuiltinUsersSid, null);
            const FileSystemRights need = FileSystemRights.Modify & ~FileSystemRights.Synchronize;
            AuthorizationRuleCollection rules = info.GetAccessControl().GetAccessRules(true, true, typeof(SecurityIdentifier));
            FileSystemRights allowed = 0;
            foreach (FileSystemAccessRule r in rules)
            {
                if (r.AccessControlType == AccessControlType.Allow && r.IdentityReference.Equals(users)
                    && (r.InheritanceFlags & (InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit))
                        == (InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit))
                    allowed |= r.FileSystemRights;
            }
            return (allowed & need) == need;
        }

        public const string CannotGrantMessage =
            "Thư mục data đã tạo nhưng chưa cấp quyền cho các tài khoản Windows khác.";
    }
}
