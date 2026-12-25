using System;
using System.Globalization;
using System.IO;
using System.Security;
using Kazuko_FnB.Domain;
using Microsoft.Win32;

namespace Kazuko_FnB.UI
{
    /// <summary>Nhớ ngày đã nhắc gần nhất (HKCU\Software\Kivaro FnB) để mỗi ngày chỉ nhắc một lần.</summary>
    internal static class LicenseReminders
    {
        public const string Register = "NhacKhaiBao";
        public const string Expiry = "NhacHetHan";
        private const string KeyPath = "Software\\" + AppBrand.FolderName;

        /// <summary>true nếu hôm nay chưa nhắc; đồng thời ghi là đã nhắc.</summary>
        public static bool TakeToday(string name)
        {
            string today = DateTime.Today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            try
            {
                using (RegistryKey k = Registry.CurrentUser.CreateSubKey(KeyPath))
                {
                    if (k == null)
                        return true;
                    if (string.Equals(k.GetValue(name) as string, today, StringComparison.Ordinal))
                        return false;
                    k.SetValue(name, today);
                }
            }
            catch (UnauthorizedAccessException) { }
            catch (SecurityException) { }
            catch (IOException) { }
            return true;
        }

        public static void Reset(string name)
        {
            try
            {
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(KeyPath, true))
                {
                    if (k != null)
                        k.DeleteValue(name, false);
                }
            }
            catch (UnauthorizedAccessException) { }
            catch (SecurityException) { }
            catch (IOException) { }
        }
    }
}
