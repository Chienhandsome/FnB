#if DEBUG
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace Kazuko_FnB.UI.Diagnostics.MultiClient
{
    internal sealed class MetricRow
    {
        public string Name { get; set; }
        public string Expected { get; set; }
        public string Actual { get; set; }
        public bool Passed { get; set; }
    }

    internal sealed class MultiTestReport
    {
        private readonly List<MetricRow> _rows = new List<MetricRow>();
        private readonly List<double> _latenciesMs = new List<double>();
        private readonly Dictionary<string, int> _errorCounts = new Dictionary<string, int>(StringComparer.Ordinal);
        private readonly List<string> _notes = new List<string>();

        public string CaseName { get; set; }
        public int Workers { get; set; }
        public int Rounds { get; set; }
        public long DatabaseSizeBytes { get; set; }
        public double TotalSeconds { get; set; }
        public int HangCount { get; set; }
        public int UnexpectedWorkerExits { get; set; }
        public bool Incomplete { get; set; }
        public string ToolError { get; set; }

        public void AddCheck(string name, string expected, string actual, bool passed)
        {
            _rows.Add(new MetricRow
            {
                Name = name ?? "",
                Expected = expected ?? "",
                Actual = actual ?? "",
                Passed = passed
            });
        }

        public void AddIntCheck(string name, int expected, int actual)
        {
            AddCheck(
                name,
                expected.ToString(CultureInfo.InvariantCulture),
                actual.ToString(CultureInfo.InvariantCulture),
                expected == actual);
        }

        public void AddDecimalCheck(string name, decimal expected, decimal actual)
        {
            AddCheck(name, FormatDec(expected), FormatDec(actual), expected == actual);
        }

        public void AddNote(string note)
        {
            if (!string.IsNullOrWhiteSpace(note))
                _notes.Add(SanitizeOneLine(note));
        }

        public void RecordPhase(PhaseExecutionSummary phase)
        {
            if (phase == null)
                return;
            HangCount += phase.HangCount;
            UnexpectedWorkerExits += phase.UnexpectedWorkerExits;
            if (phase.TimedOutOverall)
                Incomplete = true;

            for (int i = 0; i < phase.Notes.Count; i++)
                AddNote(phase.Notes[i]);

            for (int i = 0; i < phase.Results.Count; i++)
            {
                WorkerRoundResult r = phase.Results[i];
                if (r == null)
                    continue;
                if (r.ElapsedMs >= 0d)
                    _latenciesMs.Add(r.ElapsedMs);

                if (!string.IsNullOrEmpty(r.ExceptionType))
                {
                    string key = "[Exception: " + r.ExceptionType + "] " + SanitizeOneLine(r.ErrorMessage);
                    IncrementError(key);
                }
                else if (!r.Ok)
                {
                    string msg = string.IsNullOrWhiteSpace(r.ErrorMessage) ? "(Không có câu lỗi)" : SanitizeOneLine(r.ErrorMessage);
                    IncrementError("[Service] " + msg);
                }
            }
        }

        public void IncrementError(string key)
        {
            if (string.IsNullOrEmpty(key))
                return;
            int cur;
            _errorCounts.TryGetValue(key, out cur);
            _errorCounts[key] = cur + 1;
        }

        public int ResolveExitCode()
        {
            if (!string.IsNullOrEmpty(ToolError) || Incomplete || UnexpectedWorkerExits > 0)
                return 2;
            if (HangCount > 0)
                return 1;
            for (int i = 0; i < _rows.Count; i++)
            {
                if (!_rows[i].Passed)
                    return 1;
            }
            return 0;
        }

        public string Render()
        {
            var sb = new StringBuilder();
            sb.Append("Ca: ").Append(CaseName ?? "").Append("\r\n");
            sb.Append("Số tiến trình: ").Append(Workers.ToString(CultureInfo.InvariantCulture)).Append("\r\n");
            sb.Append("Số vòng: ").Append(Rounds.ToString(CultureInfo.InvariantCulture)).Append("\r\n");
            sb.Append("Cỡ CSDL: ").Append(FormatSize(DatabaseSizeBytes)).Append("\r\n");
            sb.Append("Trạng thái: ").Append(ResolveStatusLabel()).Append("\r\n");
            sb.Append("Tổng thời gian chạy: ").Append(TotalSeconds.ToString("0.00", CultureInfo.InvariantCulture)).Append(" s\r\n");

            if (!string.IsNullOrEmpty(ToolError))
            {
                sb.Append("Lỗi công cụ: ").Append(SanitizeOneLine(ToolError)).Append("\r\n");
            }

            sb.Append("\r\n");
            sb.Append("tên số đo | mong đợi | đo được | ĐẠT/KHÔNG ĐẠT\r\n");
            sb.Append("--- | --- | --- | ---\r\n");
            for (int i = 0; i < _rows.Count; i++)
            {
                MetricRow r = _rows[i];
                sb.Append(SanitizeCell(r.Name)).Append(" | ")
                    .Append(SanitizeCell(r.Expected)).Append(" | ")
                    .Append(SanitizeCell(r.Actual)).Append(" | ")
                    .Append(r.Passed ? "ĐẠT" : "KHÔNG ĐẠT").Append("\r\n");
            }
            sb.Append("Số lần treo (>30s) | 0 | ")
                .Append(HangCount.ToString(CultureInfo.InvariantCulture))
                .Append(" | ").Append(HangCount == 0 ? "ĐẠT" : "KHÔNG ĐẠT").Append("\r\n");
            sb.Append("Tiến trình con thoát bất thường | 0 | ")
                .Append(UnexpectedWorkerExits.ToString(CultureInfo.InvariantCulture))
                .Append(" | ").Append(UnexpectedWorkerExits == 0 ? "ĐẠT" : "KHÔNG ĐẠT").Append("\r\n");

            double p50, p95, maxMs;
            ComputePercentiles(_latenciesMs, out p50, out p95, out maxMs);
            sb.Append("\r\n");
            sb.Append("Thời gian thao tác Services (ms):\r\n");
            sb.Append("- Số mẫu đo: ").Append(_latenciesMs.Count.ToString(CultureInfo.InvariantCulture)).Append("\r\n");
            sb.Append("- Giữa (p50): ").Append(p50.ToString("0.00", CultureInfo.InvariantCulture)).Append(" ms\r\n");
            sb.Append("- 95% (p95): ").Append(p95.ToString("0.00", CultureInfo.InvariantCulture)).Append(" ms\r\n");
            sb.Append("- Lâu nhất (max): ").Append(maxMs.ToString("0.00", CultureInfo.InvariantCulture)).Append(" ms\r\n");
            sb.Append("- Số lần treo: ").Append(HangCount.ToString(CultureInfo.InvariantCulture)).Append("\r\n");

            sb.Append("\r\n");
            sb.Append("Các loại câu lỗi và số lần:\r\n");
            if (_errorCounts.Count == 0)
            {
                sb.Append("- (Không có)\r\n");
            }
            else
            {
                var sorted = new List<KeyValuePair<string, int>>(_errorCounts);
                sorted.Sort((a, b) =>
                {
                    int cmp = b.Value.CompareTo(a.Value);
                    return cmp != 0 ? cmp : string.CompareOrdinal(a.Key, b.Key);
                });
                for (int i = 0; i < sorted.Count; i++)
                {
                    sb.Append("- ").Append(sorted[i].Key)
                        .Append(" : ").Append(sorted[i].Value.ToString(CultureInfo.InvariantCulture))
                        .Append("\r\n");
                }
            }

            if (_notes.Count > 0)
            {
                sb.Append("\r\n");
                sb.Append("Ghi chú đối chiếu:\r\n");
                for (int i = 0; i < _notes.Count; i++)
                    sb.Append("- ").Append(_notes[i]).Append("\r\n");
            }

            int code = ResolveExitCode();
            string conclusion = code == 0 ? "ĐẠT" : (code == 1 ? "KHÔNG ĐẠT" : "CHƯA XONG / LỖI CÔNG CỤ");
            sb.Append("\r\n");
            sb.Append("Kết luận: ").Append(conclusion)
                .Append(" (mã thoát ").Append(code.ToString(CultureInfo.InvariantCulture)).Append(")\r\n");

            return sb.ToString();
        }

        public void WriteToFile(string outFile)
        {
            if (string.IsNullOrWhiteSpace(outFile))
                return;
            string dir = Path.GetDirectoryName(outFile);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                Directory.CreateDirectory(dir);
            File.WriteAllText(outFile, Render(), new UTF8Encoding(false));
        }

        public static void ComputePercentiles(List<double> samples, out double p50, out double p95, out double maxVal)
        {
            p50 = 0d;
            p95 = 0d;
            maxVal = 0d;
            if (samples == null || samples.Count == 0)
                return;

            var sorted = new List<double>(samples);
            sorted.Sort();
            int n = sorted.Count;
            p50 = (n % 2 == 1) ? sorted[n / 2] : (sorted[n / 2 - 1] + sorted[n / 2]) / 2.0;
            int idx95 = (int)Math.Ceiling(0.95 * n) - 1;
            if (idx95 < 0) idx95 = 0;
            if (idx95 >= n) idx95 = n - 1;
            p95 = sorted[idx95];
            maxVal = sorted[n - 1];
        }

        public static string FormatDec(decimal value)
        {
            return value == Math.Truncate(value)
                ? value.ToString("0", CultureInfo.InvariantCulture)
                : value.ToString("0.####", CultureInfo.InvariantCulture);
        }

        private string ResolveStatusLabel()
        {
            if (!string.IsNullOrEmpty(ToolError))
                return "LỖI CÔNG CỤ";
            if (Incomplete)
                return "CHƯA XONG";
            return "HOÀN THÀNH";
        }

        private static string FormatSize(long bytes)
        {
            double mb = bytes / (1024.0 * 1024.0);
            return mb.ToString("0.00", CultureInfo.InvariantCulture) + " MB (" + bytes.ToString(CultureInfo.InvariantCulture) + " byte)";
        }

        private static string SanitizeOneLine(string text)
        {
            if (string.IsNullOrEmpty(text))
                return "";
            return text.Replace("\r", " ").Replace("\n", " ").Trim();
        }

        private static string SanitizeCell(string text)
        {
            return SanitizeOneLine(text).Replace("|", "/");
        }
    }
}
#endif
