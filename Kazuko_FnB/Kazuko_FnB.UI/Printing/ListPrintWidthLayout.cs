using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.UI.Printing
{
    /// <summary>Kết quả tính bề rộng cột và cỡ chữ ô dữ liệu cho chức năng "In danh sách".</summary>
    internal sealed class ListPrintWidthLayoutResult
    {
        public float[] Widths { get; set; }
        public float DataFontSizePt { get; set; }
        public bool HasOverflow { get; set; }
    }

    /// <summary>
    /// Hàm thuần tính bề rộng cột bảo vệ cột số (cột căn phải và cột STT) khỏi bị xuống dòng giữa chữ số:
    /// chia tỉ lệ như cũ, nâng cột số dưới tối thiểu và trừ vào cột chữ theo tỉ lệ (giữ sàn cột chữ),
    /// hạ cỡ chữ ô dữ liệu từng bậc 0,5pt tới 6pt khi tổng tối thiểu vượt bề rộng bảng.
    /// Cột STT cố định <see cref="RowNumberRawWidth"/> (≈ 10,6 mm) như app gốc; các cột còn lại chia phần bề rộng còn lại.
    /// Cỡ chữ khởi đầu và phông đo chữ lấy từ STEMPLATE.STYLE (<see cref="ListPrintStyle"/>).
    /// </summary>
    internal static class ListPrintWidthLayout
    {
        public const float NarrowTableThresholdPx = 400f;
        public const float NormalDataFontSizePt = 8.5f;
        public const float NarrowDataFontSizePt = 7.5f;
        public const float MinDataFontSizePt = 6.0f;
        public const float FontStepPt = 0.5f;

        // Lề ngang mặc định của TextObject trong FastReport (Left=2, Right=2) cộng khoảng dư nhỏ tránh gãy chữ số.
        public const float FastReportCellHorizontalPaddingPx = 4f;
        public const float NumericSafetyMarginPx = 4f;
        public const float RowNumberRawWidth = 40f;

        public static bool IsNumericColumn(string horzAlign, string headerText)
        {
            if (string.Equals(horzAlign, "Right", StringComparison.OrdinalIgnoreCase))
                return true;
            return string.Equals((headerText ?? "").Trim(), ListPrintConstants.RowNumberColumnHeader, StringComparison.OrdinalIgnoreCase);
        }

        public static float DefaultDataFontSizePt(float tableWidth)
        {
            return tableWidth < NarrowTableThresholdPx ? NarrowDataFontSizePt : NormalDataFontSizePt;
        }

        public static float ComputeTextColumnFloorPx(float fontSizePt)
        {
            return Math.Max(18f, (float)Math.Ceiling(fontSizePt * 3.0f));
        }

        /// <summary>Đo bề rộng chữ (pixel 96 DPI khớp hệ tọa độ FastReport) theo phông Arial cỡ <paramref name="fontSizePt"/>.</summary>
        public static float MeasureTextWidthPx(string text, float fontSizePt)
        {
            return MeasureTextWidthPx(text, "Arial", fontSizePt, FontStyle.Regular);
        }

        /// <summary>Đo bề rộng chữ (pixel 96 DPI khớp hệ tọa độ FastReport) theo đúng phông của ô.</summary>
        public static float MeasureTextWidthPx(string text, string fontName, float fontSizePt, FontStyle fontStyle)
        {
            if (string.IsNullOrEmpty(text))
                return 0f;
            using (var bmp = new Bitmap(1, 1))
            {
                bmp.SetResolution(96f, 96f);
                using (Graphics g = Graphics.FromImage(bmp))
                using (var font = new Font(string.IsNullOrWhiteSpace(fontName) ? "Arial" : fontName, fontSizePt, fontStyle))
                {
                    return MeasureSingle(g, font, text);
                }
            }
        }

        /// <summary>
        /// Hàm thuần chia bề rộng cột từ các tham số số để kiểm thử độc lập:
        /// trả bề rộng có tổng bằng <paramref name="targetTotalWidth"/>; nếu không cột số nào thiếu thì giữ nguyên tỉ lệ cũ;
        /// nếu tổng tối thiểu vượt bề rộng bảng thì đặt <paramref name="overflow"/> = true và co đều theo tỉ lệ.
        /// </summary>
        public static float[] ComputeNumericSafeWidths(
            float[] rawWidths,
            bool[] isNumeric,
            float[] minNumericWidths,
            float textFloor,
            float targetTotalWidth,
            out bool overflow)
        {
            overflow = false;
            if (rawWidths == null || rawWidths.Length == 0)
                return new float[0];

            int n = rawWidths.Length;
            if (targetTotalWidth <= 0f)
                return new float[n];

            float[] prop = ListPrintBuilder.ComputeProportionalWidths(rawWidths, targetTotalWidth);
            if (isNumeric == null || minNumericWidths == null || isNumeric.Length != n || minNumericWidths.Length != n)
                return prop;

            double floor = Math.Max(1d, textFloor);
            var numMins = new double[n];
            bool anyBelowMin = false;
            double requiredTotal = 0d;

            for (int i = 0; i < n; i++)
            {
                if (isNumeric[i])
                {
                    double m = Math.Ceiling(Math.Max(0d, minNumericWidths[i]) * 100d) / 100d;
                    numMins[i] = m;
                    requiredTotal += m;
                    if (m > prop[i] + 0.001d)
                        anyBelowMin = true;
                }
                else
                {
                    requiredTotal += floor;
                }
            }

            if (!anyBelowMin)
                return prop;

            if (requiredTotal > targetTotalWidth + 0.001d)
            {
                overflow = true;
                var reqRaw = new float[n];
                for (int i = 0; i < n; i++)
                    reqRaw[i] = (float)Math.Max(1d, isNumeric[i] ? numMins[i] : floor);
                return ListPrintBuilder.ComputeProportionalWidths(reqRaw, targetTotalWidth);
            }

            var w = new double[n];
            double deficit = 0d;
            for (int i = 0; i < n; i++)
            {
                w[i] = prop[i];
                if (isNumeric[i] && numMins[i] > w[i])
                {
                    deficit += numMins[i] - w[i];
                    w[i] = numMins[i];
                }
            }

            // 1. Trừ phần thiếu vào các cột chữ theo tỉ lệ (giữ sàn cột chữ).
            deficit = DeductProportionally(w, rawWidths, isNumeric, null, floor, false, deficit);

            // 2. Nếu mọi cột chữ đã chạm sàn mà vẫn còn thiếu, trừ phần dư của các cột số rộng hơn tối thiểu.
            if (deficit > 0.0001d)
                DeductProportionally(w, rawWidths, isNumeric, numMins, floor, true, deficit);

            return FinalizeRoundedWidths(w, prop, isNumeric, numMins, floor, targetTotalWidth);
        }

        /// <summary>Tính bề rộng cột và cỡ chữ với kiểu mặc định của app gốc (Tahoma 9).</summary>
        public static ListPrintWidthLayoutResult ComputeLayout(
            ListPrintConfig config,
            DataTable table0,
            float tableWidth)
        {
            return ComputeLayout(config, table0, tableWidth, null);
        }

        /// <summary>
        /// Tính bề rộng cột và cỡ chữ tối ưu (bắt đầu từ cỡ chữ dữ liệu của STYLE, hạ từng bậc 0,5pt tới 6pt).
        /// Có STT: STT cố định <see cref="RowNumberRawWidth"/>, các cột lưới chia <paramref name="tableWidth"/> − STT.
        /// </summary>
        public static ListPrintWidthLayoutResult ComputeLayout(
            ListPrintConfig config,
            DataTable table0,
            float tableWidth,
            ListPrintStyle style)
        {
            ListPrintRowStyle dataStyle = (style ?? ListPrintStyle.CreateDefault()).Data;
            bool hasRowNumber = config != null && config.IncludeRowNumber;
            float rowNumberWidth = hasRowNumber ? Math.Min(RowNumberRawWidth, Math.Max(0f, tableWidth)) : 0f;
            int colCount = (config != null && config.IncludeRowNumber ? 1 : 0)
                + (config != null && config.SelectedColumns != null ? config.SelectedColumns.Count : 0);
            if (colCount == 0)
            {
                return new ListPrintWidthLayoutResult
                {
                    Widths = new float[0],
                    DataFontSizePt = dataStyle.FontSizePt,
                    HasOverflow = false
                };
            }

            // Chỉ các cột lưới tham gia chia tỉ lệ; cột STT (nếu có) đứng đầu Table0 với bề rộng cố định.
            int gridCount = config.SelectedColumns != null ? config.SelectedColumns.Count : 0;
            int firstGridIdx = hasRowNumber ? 1 : 0;
            var rawWidths = new float[gridCount];
            var isNumeric = new bool[gridCount];
            for (int i = 0; i < gridCount; i++)
            {
                ListPrintColumnSpec spec = config.SelectedColumns[i];
                rawWidths[i] = Math.Max(1f, spec.GridWidth);
                isNumeric[i] = IsNumericColumn(spec.HorzAlign, spec.HeaderText);
            }
            float gridWidth = Math.Max(0f, tableWidth - rowNumberWidth);

            List<string>[] distinctValues = CollectNumericColumnValues(table0, isNumeric, firstGridIdx);
            float startFontPt = Math.Max(MinDataFontSizePt, dataStyle.FontSizePt);
            float[] lastWidths = null;
            float lastFontPt = startFontPt;

            using (var bmp = new Bitmap(1, 1))
            {
                bmp.SetResolution(96f, 96f);
                using (Graphics g = Graphics.FromImage(bmp))
                {
                    int steps = (int)Math.Round((startFontPt - MinDataFontSizePt) / FontStepPt);
                    for (int step = 0; step <= steps; step++)
                    {
                        float fontPt = (float)Math.Round(startFontPt - step * FontStepPt, 1);
                        if (fontPt < MinDataFontSizePt)
                            fontPt = MinDataFontSizePt;

                        float[] minWidths = MeasureMinNumericWidths(g, dataStyle, fontPt, isNumeric, distinctValues);
                        float textFloor = ComputeTextColumnFloorPx(fontPt);
                        bool overflow;
                        float[] widths = ComputeNumericSafeWidths(rawWidths, isNumeric, minWidths, textFloor, gridWidth, out overflow);
                        lastWidths = widths;
                        lastFontPt = fontPt;
                        if (!overflow)
                        {
                            return new ListPrintWidthLayoutResult
                            {
                                Widths = PrependRowNumber(widths, hasRowNumber, rowNumberWidth),
                                DataFontSizePt = fontPt,
                                HasOverflow = false
                            };
                        }
                    }
                }
            }

            return new ListPrintWidthLayoutResult
            {
                Widths = PrependRowNumber(
                    lastWidths ?? ListPrintBuilder.ComputeProportionalWidths(rawWidths, gridWidth),
                    hasRowNumber,
                    rowNumberWidth),
                DataFontSizePt = lastFontPt,
                HasOverflow = true
            };
        }

        private static float[] PrependRowNumber(float[] gridWidths, bool hasRowNumber, float rowNumberWidth)
        {
            if (!hasRowNumber)
                return gridWidths;
            var all = new float[gridWidths.Length + 1];
            all[0] = rowNumberWidth;
            Array.Copy(gridWidths, 0, all, 1, gridWidths.Length);
            return all;
        }

        private static List<string>[] CollectNumericColumnValues(DataTable table0, bool[] isNumeric, int tableColumnOffset)
        {
            var result = new List<string>[isNumeric.Length];
            for (int i = 0; i < isNumeric.Length; i++)
            {
                int c = i + tableColumnOffset;
                if (!isNumeric[i] || table0 == null || c >= table0.Columns.Count)
                    continue;
                var seen = new HashSet<string>(StringComparer.Ordinal);
                var values = new List<string>();
                for (int r = 0; r < table0.Rows.Count; r++)
                {
                    object val = table0.Rows[r][c];
                    string s = val == null || val is DBNull ? "" : Convert.ToString(val) ?? "";
                    if (s.Length > 0 && seen.Add(s))
                        values.Add(s);
                }
                result[i] = values;
            }
            return result;
        }

        private static float[] MeasureMinNumericWidths(
            Graphics g,
            ListPrintRowStyle dataStyle,
            float fontSizePt,
            bool[] isNumeric,
            List<string>[] distinctValues)
        {
            var mins = new float[isNumeric.Length];
            using (var font = new Font(dataStyle.FontName, fontSizePt, dataStyle.FontStyle))
            {
                for (int c = 0; c < isNumeric.Length; c++)
                {
                    if (!isNumeric[c] || distinctValues[c] == null || distinctValues[c].Count == 0)
                        continue;
                    float maxPx = 0f;
                    List<string> vals = distinctValues[c];
                    for (int i = 0; i < vals.Count; i++)
                    {
                        float px = MeasureSingle(g, font, vals[i]);
                        if (px > maxPx)
                            maxPx = px;
                    }
                    if (maxPx > 0f)
                        mins[c] = maxPx + FastReportCellHorizontalPaddingPx + NumericSafetyMarginPx;
                }
            }
            return mins;
        }

        private static float MeasureSingle(Graphics g, Font font, string text)
        {
            return g.MeasureString(text, font, int.MaxValue, StringFormat.GenericDefault).Width;
        }

        private static double DeductProportionally(
            double[] w,
            float[] rawWidths,
            bool[] isNumeric,
            double[] numMins,
            double textFloor,
            bool targetNumeric,
            double deficit)
        {
            int n = w.Length;
            for (int iter = 0; iter < n + 2 && deficit > 0.0001d; iter++)
            {
                double weightSum = 0d;
                double totalSlack = 0d;
                for (int i = 0; i < n; i++)
                {
                    if (isNumeric[i] != targetNumeric)
                        continue;
                    double minAllowed = targetNumeric ? numMins[i] : textFloor;
                    double slack = w[i] - minAllowed;
                    if (slack > 0.0001d)
                    {
                        totalSlack += slack;
                        weightSum += targetNumeric ? slack : (rawWidths[i] > 0f ? rawWidths[i] : 1d);
                    }
                }
                if (totalSlack <= 0.0001d || weightSum <= 0.0001d)
                    break;

                double deducted = 0d;
                for (int i = 0; i < n; i++)
                {
                    if (isNumeric[i] != targetNumeric)
                        continue;
                    double minAllowed = targetNumeric ? numMins[i] : textFloor;
                    double slack = w[i] - minAllowed;
                    if (slack <= 0.0001d)
                        continue;
                    double weight = targetNumeric ? slack : (rawWidths[i] > 0f ? rawWidths[i] : 1d);
                    double take = deficit * (weight / weightSum);
                    if (take > slack)
                        take = slack;
                    w[i] -= take;
                    deducted += take;
                }
                deficit -= deducted;
                if (deducted <= 0.00001d)
                    break;
            }
            return deficit;
        }

        private static float[] FinalizeRoundedWidths(
            double[] w,
            float[] prop,
            bool[] isNumeric,
            double[] numMins,
            double textFloor,
            float targetTotalWidth)
        {
            int n = w.Length;
            var rounded = new double[n];
            double sum = 0d;
            for (int i = 0; i < n; i++)
            {
                double r = Math.Round(w[i], 2);
                if (isNumeric[i] && r < numMins[i])
                    r = numMins[i];
                rounded[i] = r;
                sum += r;
            }

            double target = Math.Round((double)targetTotalWidth, 2);
            double diff = Math.Round(target - sum, 2);
            if (Math.Abs(diff) >= 0.005d)
            {
                int absorbIdx = PickAbsorbColumn(rounded, prop, isNumeric, numMins, textFloor, diff);
                if (absorbIdx >= 0)
                    rounded[absorbIdx] = Math.Round(rounded[absorbIdx] + diff, 2);
            }

            var result = new float[n];
            for (int i = 0; i < n; i++)
                result[i] = (float)rounded[i];
            return result;
        }

        private static int PickAbsorbColumn(
            double[] rounded,
            float[] prop,
            bool[] isNumeric,
            double[] numMins,
            double textFloor,
            double diff)
        {
            int bestText = -1;
            int bestNumeric = -1;
            int widest = 0;
            for (int i = 0; i < rounded.Length; i++)
            {
                if (rounded[i] > rounded[widest])
                    widest = i;
                if (!isNumeric[i])
                {
                    double minAllowed = Math.Min(textFloor, prop[i]);
                    if (rounded[i] + diff >= minAllowed - 0.001d && (bestText < 0 || rounded[i] > rounded[bestText]))
                        bestText = i;
                }
                else
                {
                    if (rounded[i] + diff >= numMins[i] - 0.001d && (bestNumeric < 0 || rounded[i] > rounded[bestNumeric]))
                        bestNumeric = i;
                }
            }
            if (bestText >= 0)
                return bestText;
            if (bestNumeric >= 0)
                return bestNumeric;
            return widest;
        }
    }
}
