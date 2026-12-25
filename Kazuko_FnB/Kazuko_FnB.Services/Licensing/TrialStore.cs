using System;
using System.IO;
using System.Security;
using System.Text;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Microsoft.Win32;

namespace Kazuko_FnB.Services
{
    /// <summary>Một nơi lưu mốc dùng thử (đọc/ghi chuỗi yyyy-MM-dd|yyyy-MM-dd).</summary>
    public sealed class TrialStoreSlot
    {
        public Func<string> Read { get; private set; }
        public Action<string> Write { get; private set; }

        public TrialStoreSlot(Func<string> read, Action<string> write)
        {
            Read = read;
            Write = write;
        }
    }

    /// <summary>
    /// Lưu và hợp nhất mốc dùng thử 7 ngày ở 3 nơi:
    /// tệp trong thư mục chung (%ProgramData%\Kivaro FnB), HKCU\Software\Kivaro FnB, và dòng ẩn SCONFIG (KivaroTrial).
    /// Nơi hỏng, không đọc hoặc không ghi được thì bỏ qua nơi đó, không văng lỗi.
    /// </summary>
    public static class TrialStore
    {
        public const string DefaultFileName = "kivaro-trial.dat";
        public const string DefaultRegistryPath = "Software\\" + AppBrand.FolderName;
        public const string RegistryValueName = "Trial";

        public static TrialStoreSlot FileSlot(string directory)
        {
            if (string.IsNullOrWhiteSpace(directory))
                return null;
            string filePath = Path.Combine(directory, DefaultFileName);
            return new TrialStoreSlot(
                delegate
                {
                    return File.Exists(filePath) ? File.ReadAllText(filePath, Encoding.UTF8) : null;
                },
                delegate (string value)
                {
                    if (AppPaths.IsDefaultRoot(directory))
                        AppPaths.EnsureDefaultRootDirectory();
                    else
                        Directory.CreateDirectory(directory);
                    WriteTextAtomic(filePath, value);
                });
        }

        public static TrialStoreSlot RegistrySlot(string subKey = DefaultRegistryPath)
        {
            if (string.IsNullOrWhiteSpace(subKey))
                return null;
            return new TrialStoreSlot(
                delegate
                {
                    using (RegistryKey key = Registry.CurrentUser.OpenSubKey(subKey))
                        return key == null ? null : key.GetValue(RegistryValueName) as string;
                },
                delegate (string value)
                {
                    using (RegistryKey key = Registry.CurrentUser.CreateSubKey(subKey))
                    {
                        if (key != null)
                            key.SetValue(RegistryValueName, value ?? "");
                    }
                });
        }

        public static TrialStoreSlot DatabaseSlot(string databasePath, string userId)
        {
            if (string.IsNullOrWhiteSpace(databasePath))
                return null;
            return new TrialStoreSlot(
                delegate { return new ConfigRepository(databasePath).LoadTrialMarker(); },
                delegate (string value) { new ConfigRepository(databasePath).SaveTrialMarker(value, userId); });
        }

        /// <summary>Đọc và hợp nhất mốc từ các nơi hiện có mà KHÔNG ghi bất kỳ nơi nào (dùng trước lần đăng nhập đầu).</summary>
        public static TrialStamp ReadOnly(DateTime machineToday, params TrialStoreSlot[] slots)
        {
            TrialStamp[] parsed = ReadAll(slots);
            return TrialRules.Merge(machineToday, false, parsed);
        }

        /// <summary>Đọc, hợp nhất (tạo mới nếu <paramref name="createIfMissing"/> = true và chưa có ở đâu), rồi ghi bù nơi thiếu hoặc khác.</summary>
        public static TrialStamp Sync(DateTime machineToday, bool createIfMissing, params TrialStoreSlot[] slots)
        {
            TrialStamp[] parsed = ReadAll(slots);
            TrialStamp merged = TrialRules.Merge(machineToday, createIfMissing, parsed);
            if (merged == null || slots == null)
                return merged;

            string formatted = TrialRules.FormatStamp(merged);
            for (int i = 0; i < slots.Length; i++)
            {
                TrialStoreSlot slot = slots[i];
                if (slot == null || slot.Write == null)
                    continue;
                if (TrialRules.SameStamp(parsed[i], merged))
                    continue;
                try
                {
                    slot.Write(formatted);
                }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
                catch (SecurityException) { }
                catch (DataAccessException) { }
                catch (InvalidOperationException) { }
                catch (ArgumentException) { }
                catch (NotSupportedException) { }
            }
            return merged;
        }

        private static TrialStamp[] ReadAll(TrialStoreSlot[] slots)
        {
            if (slots == null || slots.Length == 0)
                return new TrialStamp[0];
            var parsed = new TrialStamp[slots.Length];
            for (int i = 0; i < slots.Length; i++)
            {
                TrialStoreSlot slot = slots[i];
                if (slot == null || slot.Read == null)
                    continue;
                try
                {
                    parsed[i] = TrialRules.ParseStamp(slot.Read());
                }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
                catch (SecurityException) { }
                catch (DataAccessException) { }
                catch (InvalidOperationException) { }
                catch (ArgumentException) { }
                catch (NotSupportedException) { }
            }
            return parsed;
        }

        private static void WriteTextAtomic(string targetPath, string content)
        {
            string tmp = targetPath + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                File.WriteAllText(tmp, content ?? "", new UTF8Encoding(false));
                if (File.Exists(targetPath))
                {
                    File.Replace(tmp, targetPath, null, true);
                }
                else
                {
                    try
                    {
                        File.Move(tmp, targetPath);
                    }
                    catch (IOException)
                    {
                        if (File.Exists(targetPath))
                            File.Replace(tmp, targetPath, null, true);
                        else
                            throw;
                    }
                }
            }
            finally
            {
                try { if (File.Exists(tmp)) File.Delete(tmp); } catch { }
            }
        }
    }
}
