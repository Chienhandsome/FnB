using System;
using System.Globalization;
using System.IO;
using System.Management;
using System.Runtime.InteropServices;
using System.Security;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Win32;

namespace Kazuko_FnB.Infrastructure
{
    /// <summary>
    /// Mã máy hiện ở hộp Đăng ký bản quyền: SHA-256 của (MachineGuid của Windows + serial BIOS),
    /// đổi thành 5 nhóm 5 chữ số. Không trùng mã máy của app gốc.
    /// </summary>
    public static class MachineCode
    {
        private const int Groups = 5;

        /// <summary>Mã của máy này; rỗng nếu không đọc được cả MachineGuid lẫn serial BIOS.</summary>
        public static string Get()
        {
            string guid = ReadMachineGuid();
            string serial = ReadBiosSerial();
            return guid.Length == 0 && serial.Length == 0 ? "" : Format(guid, serial);
        }

        public static string Format(string machineGuid, string biosSerial)
        {
            string source = (machineGuid ?? "").Trim() + "|" + (biosSerial ?? "").Trim();
            byte[] hash;
            using (SHA256 sha = SHA256.Create())
                hash = sha.ComputeHash(Encoding.UTF8.GetBytes(source));

            var code = new StringBuilder();
            for (int i = 0; i < Groups; i++)
            {
                uint n = BitConverter.ToUInt32(hash, i * 4);
                if (i > 0)
                    code.Append('-');
                code.Append((n % 100000).ToString("D5", CultureInfo.InvariantCulture));
            }
            return code.ToString();
        }

        private static string ReadMachineGuid()
        {
            try
            {
                // App chạy 32-bit: phải đọc nhánh 64-bit, nhánh WOW6432Node không có MachineGuid.
                RegistryView view = Environment.Is64BitOperatingSystem ? RegistryView.Registry64 : RegistryView.Registry32;
                using (RegistryKey root = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, view))
                using (RegistryKey key = root.OpenSubKey(@"SOFTWARE\Microsoft\Cryptography"))
                    return key == null ? "" : Convert.ToString(key.GetValue("MachineGuid"), CultureInfo.InvariantCulture).Trim();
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
            return "";
        }

        private static string ReadBiosSerial()
        {
            try
            {
                using (var searcher = new ManagementObjectSearcher("SELECT SerialNumber FROM Win32_BIOS"))
                using (ManagementObjectCollection found = searcher.Get())
                {
                    foreach (ManagementBaseObject item in found)
                        return Convert.ToString(item["SerialNumber"], CultureInfo.InvariantCulture).Trim();
                }
            }
            catch (ManagementException)
            {
            }
            catch (COMException)
            {
            }
            catch (UnauthorizedAccessException)
            {
            }
            return "";
        }
    }
}
