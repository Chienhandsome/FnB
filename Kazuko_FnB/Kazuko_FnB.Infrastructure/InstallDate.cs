using System;
using System.Globalization;
using System.IO;
using System.Security;
using System.Text;
using Microsoft.Win32;

namespace Kazuko_FnB.Infrastructure
{
    /// <summary>
    /// Ngày cài app = ngày chạy app lần đầu, lưu ở %PROGRAMDATA%\KazukoFnB và ở HKCU\Software\KazukoFnB;
    /// lấy ngày sớm hơn và ghi bù nơi thiếu. Cũng giữ ngày dùng gần nhất để lùi giờ máy không thêm ngày thử.
    /// </summary>
    public static class InstallDate
    {
        private const string Format = "yyyy-MM-dd";
        private const string RegistryPath = @"Software\KazukoFnB";
        private const string InstallName = "InstallDate";
        private const string LastUsedName = "LastUsed";

        /// <summary>Chưa ghi ở đâu (hoặc hỏng cả hai) thì ghi hôm nay.</summary>
        public static DateTime GetOrCreate()
        {
            DateTime? file = ReadFile("install-date.txt");
            DateTime? registry = ReadRegistry(InstallName);
            DateTime date = Earlier(file, registry) ?? DateTime.Today;
            if (file != date)
                WriteFile("install-date.txt", date);
            if (registry != date)
                WriteRegistry(InstallName, date);
            return date;
        }

        /// <summary>Hôm nay, nhưng không sớm hơn ngày dùng gần nhất đã ghi.</summary>
        public static DateTime Today()
        {
            DateTime? file = ReadFile("last-used.txt");
            DateTime? registry = ReadRegistry(LastUsedName);
            DateTime today = DateTime.Today;
            if (file > today)
                today = file.Value;
            if (registry > today)
                today = registry.Value;
            if (file != today)
                WriteFile("last-used.txt", today);
            if (registry != today)
                WriteRegistry(LastUsedName, today);
            return today;
        }

        private static DateTime? Earlier(DateTime? a, DateTime? b)
        {
            if (a == null)
                return b;
            return b == null || a <= b ? a : b;
        }

        private static string PathOf(string name)
        {
            return Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
                "KazukoFnB", name);
        }

        private static DateTime? Parse(string text)
        {
            DateTime date;
            return DateTime.TryParseExact((text ?? "").Trim(), Format, CultureInfo.InvariantCulture,
                DateTimeStyles.None, out date) ? date : (DateTime?)null;
        }

        private static DateTime? ReadFile(string name)
        {
            try
            {
                return File.Exists(PathOf(name)) ? Parse(File.ReadAllText(PathOf(name), Encoding.UTF8)) : null;
            }
            catch (IOException)
            {
            }
            catch (UnauthorizedAccessException)
            {
            }
            return null;
        }

        private static void WriteFile(string name, DateTime date)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(PathOf(name)));
                File.WriteAllText(PathOf(name), date.ToString(Format, CultureInfo.InvariantCulture), new UTF8Encoding(false));
            }
            catch (IOException)
            {
            }
            catch (UnauthorizedAccessException)
            {
            }
        }

        private static DateTime? ReadRegistry(string name)
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RegistryPath))
                    return key == null ? null : Parse(key.GetValue(name) as string);
            }
            catch (SecurityException)
            {
            }
            catch (UnauthorizedAccessException)
            {
            }
            catch (IOException)
            {
            }
            return null;
        }

        private static void WriteRegistry(string name, DateTime date)
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.CreateSubKey(RegistryPath))
                {
                    if (key != null)
                        key.SetValue(name, date.ToString(Format, CultureInfo.InvariantCulture));
                }
            }
            catch (SecurityException)
            {
            }
            catch (UnauthorizedAccessException)
            {
            }
            catch (IOException)
            {
            }
        }
    }
}
