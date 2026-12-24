using System;
using System.Collections.Generic;
using FirebirdSql.Data.FirebirdClient;

namespace Kazuko_FnB.Data
{
    /// <summary>
    /// Nhớ số phiếu app vừa gợi ý trên màn hình. Lúc lưu mà số đó đã bị máy khác dùng thì cấp số mới;
    /// số do người dùng tự gõ thì vẫn báo trùng (may-chu-may-con/nghiep-vu.md §2).
    /// </summary>
    internal static class SuggestedNumbers
    {
        private static readonly object Sync = new object();
        private static readonly Dictionary<string, HashSet<string>> ByTemplate =
            new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);

        /// <summary>Gợi ý mới trên màn thay gợi ý cũ; số cấp lại lúc lưu thì thêm vào, để lưu hỏng rồi bấm lại vẫn nhận ra.</summary>
        public static void Remember(FbTransaction tx, string table, string template, string number)
        {
            string key = table + "|" + template;
            lock (Sync)
            {
                HashSet<string> known;
                if (!ByTemplate.TryGetValue(key, out known))
                    ByTemplate[key] = known = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                if (tx == null)
                    known.Clear();
                known.Add(number);
            }
        }

        public static bool Contains(string table, string number)
        {
            string target = (number ?? "").Trim();
            lock (Sync)
            {
                foreach (KeyValuePair<string, HashSet<string>> pair in ByTemplate)
                    if (pair.Key.StartsWith(table + "|", StringComparison.Ordinal) && pair.Value.Contains(target))
                        return true;
            }
            return false;
        }
    }
}
