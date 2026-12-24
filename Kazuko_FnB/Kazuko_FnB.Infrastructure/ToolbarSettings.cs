using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace Kazuko_FnB.Infrastructure
{
    /// <summary>
    /// Thanh công cụ do người dùng chọn: một file trong %APPDATA%\Kivaro FnB cho mỗi cặp (CSDL, tài khoản).
    /// Dòng đầu là phiên bản, mỗi dòng sau là ID mục menu hoặc <see cref="Separator"/>.
    /// </summary>
    public static class ToolbarSettings
    {
        public const string Separator = "|";
        private const string Header = "v1";

        /// <summary>null = chưa lưu hoặc file hỏng (dùng bộ mặc định); danh sách rỗng = người dùng bỏ hết nút.</summary>
        public static List<string> Load(string databasePath, string userId)
        {
            try
            {
                string path = PathFor(databasePath, userId);
                if (!File.Exists(path))
                    return null;
                string[] lines = File.ReadAllLines(path, Encoding.UTF8);
                if (lines.Length == 0 || lines[0] != Header)
                    return null;
                var keys = new List<string>();
                for (int i = 1; i < lines.Length; i++)
                    if (lines[i].Trim().Length > 0)
                        keys.Add(lines[i].Trim());
                return keys;
            }
            catch (IOException)
            {
                return null;
            }
            catch (UnauthorizedAccessException)
            {
                return null;
            }
        }

        public static void Save(string databasePath, string userId, IEnumerable<string> keys)
        {
            var lines = new List<string> { Header };
            lines.AddRange(keys);
            Directory.CreateDirectory(AppSettings.SettingsDirectory);
            File.WriteAllLines(PathFor(databasePath, userId), lines, new UTF8Encoding(false));
        }

        private static string PathFor(string databasePath, string userId)
        {
            string key = (databasePath ?? "").Trim().ToUpperInvariant() + "\n" + (userId ?? "").Trim();
            using (SHA1 sha = SHA1.Create())
            {
                string hash = BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(key))).Replace("-", "");
                return Path.Combine(AppSettings.SettingsDirectory, "toolbar-" + hash.Substring(0, 16) + ".txt");
            }
        }
    }
}
