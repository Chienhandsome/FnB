using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using FastReport;
using FastReport.Data;
using FastReport.Table;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.UI.Printing
{
    /// <summary>
    /// Điều chỉnh đối tượng mẫu FastReport TRONG BỘ NHỚ (không ghi STEMPLATE, không ảnh hưởng Báo giá / Đặt hàng):
    /// - Q2 (HideMoneyFields): gỡ Total/biểu thức giá, tiền và ToVndWords khi người dùng thiếu quyền Xem giá nhập
    ///   để FastReport không đổi null/DBNull thành 0 hay "Không đồng chẵn" và không lỗi biên dịch.
    /// - Q3 (DeduplicateVndWordsSuffix): bỏ chữ "đồng chẵn" thừa liền sau [ToVndWords(...)] để bản in chỉ có một lần "đồng chẵn".
    /// </summary>
    internal static class DocumentPrintTemplateFix
    {
        private static readonly string[] BlockedMoneyTokens =
        {
            "DONGIA",
            "THANHTIEN",
            "TILEGIAMGIA",
            "TIENHANG",
            "TIENGIAMGIA",
            "TILETHUE",
            "TIENTHUE",
            "PHIVANCHUYEN",
            "TONGCONG",
            "TOVNDWORDS"
        };

        private static readonly Regex TrailingDongChanRegex = new Regex(
            @"^\s*đồng(\s+chẵn)?(?=$|[\s\.\)\]\,;:])",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private static readonly Regex InlineConcatDongChanRegex = new Regex(
            @"\s*\+\s*""\s*đồng(\s+chẵn)?\s*""",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        public static void ApplyIfNeeded(Report report, PrintJobData job)
        {
            if (report == null || job == null)
                return;
            if (!job.HideMoneyFields && !job.DeduplicateVndWordsSuffix)
                return;

            HashSet<string> blockedTokens = null;
            if (job.HideMoneyFields)
            {
                blockedTokens = new HashSet<string>(BlockedMoneyTokens, StringComparer.OrdinalIgnoreCase);
                RemoveMoneyTotals(report, blockedTokens);
            }

            foreach (Base obj in report.AllObjects)
            {
                if (job.HideMoneyFields)
                {
                    var band = obj as BandBase;
                    if (band != null && !string.IsNullOrEmpty(band.VisibleExpression)
                        && ContainsAnyToken(band.VisibleExpression, blockedTokens))
                    {
                        band.VisibleExpression = "";
                    }
                }

                var table = obj as TableObject;
                if (table != null)
                {
                    for (int r = 0; r < table.RowCount; r++)
                    {
                        for (int c = 0; c < table.ColumnCount; c++)
                        {
                            TableCell cell = table[c, r];
                            if (cell != null)
                                ProcessTextObject(cell, job.HideMoneyFields, job.DeduplicateVndWordsSuffix, blockedTokens);
                        }
                    }
                    continue;
                }

                var textObj = obj as TextObject;
                if (textObj != null && !(textObj is TableCell))
                    ProcessTextObject(textObj, job.HideMoneyFields, job.DeduplicateVndWordsSuffix, blockedTokens);
            }
        }

        private static void RemoveMoneyTotals(Report report, HashSet<string> blockedTokens)
        {
            if (report.Dictionary == null || report.Dictionary.Totals == null)
                return;

            var toRemove = new List<Total>();
            for (int i = 0; i < report.Dictionary.Totals.Count; i++)
            {
                Total total = report.Dictionary.Totals[i];
                if (total == null)
                    continue;
                if (ContainsAnyToken(total.Expression ?? "", blockedTokens))
                {
                    toRemove.Add(total);
                    if (!string.IsNullOrWhiteSpace(total.Name))
                        blockedTokens.Add(total.Name.Trim());
                }
            }
            for (int i = 0; i < toRemove.Count; i++)
                report.Dictionary.Totals.Remove(toRemove[i]);
        }

        private static void ProcessTextObject(
            TextObject textObj,
            bool hideMoney,
            bool deduplicateVndWords,
            HashSet<string> blockedTokens)
        {
            if (hideMoney && !string.IsNullOrEmpty(textObj.VisibleExpression)
                && ContainsAnyToken(textObj.VisibleExpression, blockedTokens))
            {
                textObj.VisibleExpression = "";
            }

            string original = textObj.Text;
            if (string.IsNullOrEmpty(original))
                return;

            string updated = original;
            if (hideMoney)
                updated = StripBlockedExpressions(updated, blockedTokens);
            else if (deduplicateVndWords)
                updated = DeduplicateVndWordsInText(updated);

            if (!string.Equals(updated, original, StringComparison.Ordinal))
                textObj.Text = updated;
        }

        internal static string StripBlockedExpressions(string text, HashSet<string> blockedTokens)
        {
            if (string.IsNullOrEmpty(text) || text.IndexOf('[') < 0)
                return text;

            var sb = new StringBuilder(text.Length);
            int i = 0;
            while (i < text.Length)
            {
                if (text[i] == '[')
                {
                    int end = FindMatchingBracket(text, i);
                    if (end > i)
                    {
                        string expr = text.Substring(i, end - i + 1);
                        if (ContainsAnyToken(expr, blockedTokens))
                        {
                            int next = end + 1;
                            if (expr.IndexOf("ToVndWords", StringComparison.OrdinalIgnoreCase) >= 0)
                            {
                                Match m = TrailingDongChanRegex.Match(text.Substring(next));
                                if (m.Success)
                                    next += m.Length;
                            }
                            i = next;
                            continue;
                        }
                        sb.Append(expr);
                        i = end + 1;
                        continue;
                    }
                }
                sb.Append(text[i]);
                i++;
            }
            return sb.ToString();
        }

        internal static string DeduplicateVndWordsInText(string text)
        {
            if (string.IsNullOrEmpty(text)
                || text.IndexOf("ToVndWords", StringComparison.OrdinalIgnoreCase) < 0)
            {
                return text;
            }

            var sb = new StringBuilder(text.Length);
            int i = 0;
            while (i < text.Length)
            {
                if (text[i] == '[')
                {
                    int end = FindMatchingBracket(text, i);
                    if (end > i)
                    {
                        string expr = text.Substring(i, end - i + 1);
                        if (expr.IndexOf("ToVndWords", StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            string cleanedExpr = InlineConcatDongChanRegex.Replace(expr, "");
                            sb.Append(cleanedExpr);
                            int next = end + 1;
                            Match m = TrailingDongChanRegex.Match(text.Substring(next));
                            if (m.Success)
                                next += m.Length;
                            i = next;
                            continue;
                        }
                        sb.Append(expr);
                        i = end + 1;
                        continue;
                    }
                }
                sb.Append(text[i]);
                i++;
            }
            return sb.ToString();
        }

        private static int FindMatchingBracket(string text, int openIndex)
        {
            int depth = 0;
            bool inQuote = false;
            for (int i = openIndex; i < text.Length; i++)
            {
                char ch = text[i];
                if (ch == '"' && (i == openIndex || text[i - 1] != '\\'))
                {
                    inQuote = !inQuote;
                    continue;
                }
                if (inQuote)
                    continue;
                if (ch == '[')
                    depth++;
                else if (ch == ']')
                {
                    depth--;
                    if (depth == 0)
                        return i;
                }
            }
            return -1;
        }

        private static bool ContainsAnyToken(string text, HashSet<string> tokens)
        {
            if (string.IsNullOrEmpty(text) || tokens == null || tokens.Count == 0)
                return false;

            int i = 0;
            while (i < text.Length)
            {
                if (IsIdentifierChar(text[i]))
                {
                    int start = i;
                    while (i < text.Length && IsIdentifierChar(text[i]))
                        i++;
                    string word = text.Substring(start, i - start);
                    if (tokens.Contains(word))
                        return true;
                }
                else
                {
                    i++;
                }
            }
            return false;
        }

        private static bool IsIdentifierChar(char ch)
        {
            return (ch >= 'A' && ch <= 'Z')
                || (ch >= 'a' && ch <= 'z')
                || (ch >= '0' && ch <= '9')
                || ch == '_';
        }
    }
}
