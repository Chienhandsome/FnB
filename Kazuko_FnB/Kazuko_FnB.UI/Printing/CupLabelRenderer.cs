using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Text;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Theme;

namespace Kazuko_FnB.UI.Printing
{
    /// <summary>Vai trò từng dòng đã sắp chữ trên tem ly.</summary>
    internal enum CupLabelLineRole
    {
        Header = 0,
        Title = 1,
        Options = 2,
        Toppings = 3,
        Note = 4,
        Footer = 5
    }

    /// <summary>Một dòng chữ đã đặt vị trí (tọa độ mm) trên tem ly.</summary>
    internal sealed class CupLabelPlacedLine
    {
        public CupLabelLineRole Role { get; set; }
        public string LeftText { get; set; }
        public string RightText { get; set; }
        public float FontSizePt { get; set; }
        public bool Bold { get; set; }
        public float YMm { get; set; }
        public float HeightMm { get; set; }
    }

    /// <summary>Kết quả sắp chữ một tem ly: danh sách dòng đã đặt, cỡ chữ, trạng thái cắt/bỏ ghi chú.</summary>
    internal sealed class CupLabelLayout
    {
        public float WidthMm { get; set; }
        public float HeightMm { get; set; }
        public float MarginMm { get; set; }
        public float BodyFontSizePt { get; set; }
        public bool NoteTruncated { get; set; }
        public bool NoteDropped { get; set; }
        public bool FitsHeight { get; set; }
        public List<CupLabelPlacedLine> Lines { get; set; }

        public CupLabelLayout()
        {
            Lines = new List<CupLabelPlacedLine>();
        }
    }

    /// <summary>
    /// Sắp chữ và vẽ tem ly bằng GDI+ theo khổ 50×30 mm hoặc 40×30 mm, lề 1.5 mm, đen trắng
    /// (docs/specs/kivaro-tra-sua/giao-dien.md §3).
    /// Chữ dài: xuống dòng, thu nhỏ tới tối thiểu 5.5 pt; vẫn không đủ thì chỉ cắt GHI CHÚ (thêm "…"),
    /// rồi mới bỏ dòng ghi chú; KHÔNG cắt size, đường, đá, topping.
    /// </summary>
    internal static class CupLabelRenderer
    {
        public const float MarginMm = 1.5f;
        public const float MinFontSizePt = 5.5f;
        private const float MaxBodyPt50 = 8.0f;
        private const float MaxBodyPt40 = 7.5f;
        private const float StepPt = 0.5f;
        private const float SectionGapMm = 0.35f;
        private const string FontFamilyName = "Arial";

        public static void GetPaperSizeMm(CupLabelSize size, out float widthMm, out float heightMm)
        {
            widthMm = size == CupLabelSize.Size40x30 ? 40f : 50f;
            heightMm = 30f;
        }

        /// <summary>Tính bố cục chữ (tọa độ mm) trên đối tượng Graphics bất kỳ (máy in hoặc Bitmap).</summary>
        public static CupLabelLayout ComputeLayout(Graphics g, CupLabelData data)
        {
            if (g == null)
                throw new ArgumentNullException("g");
            if (data == null)
                throw new ArgumentNullException("data");

            GraphicsUnit prevUnit = g.PageUnit;
            g.PageUnit = GraphicsUnit.Millimeter;
            try
            {
                float widthMm;
                float heightMm;
                GetPaperSizeMm(data.LabelSize, out widthMm, out heightMm);
                float contentW = widthMm - MarginMm * 2f;
                float contentH = heightMm - MarginMm * 2f;
                float startPt = data.LabelSize == CupLabelSize.Size40x30 ? MaxBodyPt40 : MaxBodyPt50;

                // Bước 1: xuống dòng rồi thu nhỏ dần từ cỡ chuẩn xuống 5.5 pt cho tới khi vừa cả ghi chú.
                CupLabelLayout minCandidate = null;
                for (float pt = startPt; pt >= MinFontSizePt - 0.01f; pt -= StepPt)
                {
                    float bodyPt = Math.Max(MinFontSizePt, (float)Math.Round(pt, 1));
                    CupLabelLayout candidate = BuildCandidate(g, data, widthMm, heightMm, contentW, contentH, bodyPt, allowNoteTruncate: false);
                    minCandidate = candidate;
                    if (candidate.FitsHeight)
                        return candidate;
                }

                // Bước 2 & 3: tại 5.5 pt vẫn tràn → chỉ cắt ghi chú (thêm "…"), không đủ 1 dòng thì bỏ ghi chú; giữ nguyên tên/size/đường/đá/topping.
                if (!string.IsNullOrWhiteSpace(data.NoteLine))
                    return BuildCandidate(g, data, widthMm, heightMm, contentW, contentH, MinFontSizePt, allowNoteTruncate: true);

                return minCandidate;
            }
            finally
            {
                g.PageUnit = prevUnit;
            }
        }

        /// <summary>Vẽ một tem đen trắng lên Graphics theo bố cục đã tính; trả lại kết quả bố cục.</summary>
        public static CupLabelLayout Render(Graphics g, CupLabelData data, bool fillWhiteBackground = false)
        {
            CupLabelLayout layout = ComputeLayout(g, data);
            GraphicsUnit prevUnit = g.PageUnit;
            TextRenderingHint prevHint = g.TextRenderingHint;
            g.PageUnit = GraphicsUnit.Millimeter;
            g.TextRenderingHint = TextRenderingHint.SingleBitPerPixelGridFit;
            try
            {
                if (fillWhiteBackground)
                    g.Clear(PrintPalette.Paper);

                float contentW = layout.WidthMm - layout.MarginMm * 2f;
                using (var sfLeft = CreateMeasureFormat(StringAlignment.Near))
                using (var sfRight = CreateMeasureFormat(StringAlignment.Far))
                {
                    for (int i = 0; i < layout.Lines.Count; i++)
                    {
                        CupLabelPlacedLine line = layout.Lines[i];
                        FontStyle style = line.Bold ? FontStyle.Bold : FontStyle.Regular;
                        using (Font font = CreateFont(line.FontSizePt, style))
                        {
                            if (!string.IsNullOrEmpty(line.LeftText))
                            {
                                var rect = new RectangleF(layout.MarginMm, line.YMm, contentW, line.HeightMm + 0.6f);
                                g.DrawString(line.LeftText, font, Brushes.Black, rect, sfLeft);
                            }
                            if (!string.IsNullOrEmpty(line.RightText))
                            {
                                // Footer thời gian vẽ regular khi có giá bên trái, header i/N giữ bold.
                                Font rightFont = (line.Role == CupLabelLineRole.Footer && line.Bold)
                                    ? CreateFont(Math.Max(MinFontSizePt, line.FontSizePt - 0.5f), FontStyle.Regular)
                                    : null;
                                try
                                {
                                    var rect = new RectangleF(layout.MarginMm, line.YMm, contentW, line.HeightMm + 0.6f);
                                    g.DrawString(line.RightText, rightFont ?? font, Brushes.Black, rect, sfRight);
                                }
                                finally
                                {
                                    if (rightFont != null)
                                        rightFont.Dispose();
                                }
                            }
                        }
                    }
                }
            }
            finally
            {
                g.PageUnit = prevUnit;
                g.TextRenderingHint = prevHint;
            }
            return layout;
        }

        /// <summary>Kết xuất tem ra Bitmap đen trắng ở độ phân giải máy in nhiệt (mặc định 203 DPI) để kiểm thử.</summary>
        public static Bitmap RenderToBitmap(CupLabelData data, out CupLabelLayout layout, float dpi = 203f)
        {
            float widthMm;
            float heightMm;
            GetPaperSizeMm(data.LabelSize, out widthMm, out heightMm);
            int pxW = Math.Max(1, (int)Math.Round(widthMm / 25.4f * dpi));
            int pxH = Math.Max(1, (int)Math.Round(heightMm / 25.4f * dpi));
            var bmp = new Bitmap(pxW, pxH);
            bmp.SetResolution(dpi, dpi);
            using (Graphics g = Graphics.FromImage(bmp))
                layout = Render(g, data, fillWhiteBackground: true);
            return bmp;
        }

        // ------------------------------------------------------------------ Sắp chữ nội bộ

        private static CupLabelLayout BuildCandidate(
            Graphics g,
            CupLabelData data,
            float widthMm,
            float heightMm,
            float contentW,
            float contentH,
            float bodyPt,
            bool allowNoteTruncate)
        {
            var layout = new CupLabelLayout
            {
                WidthMm = widthMm,
                HeightMm = heightMm,
                MarginMm = MarginMm,
                BodyFontSizePt = bodyPt
            };

            string headerLeft = (data.HeaderLeft ?? "").Trim();
            string headerRight = data.CounterText;
            float headerPt = ResolvePairFontPt(g, headerLeft, headerRight, contentW, bodyPt + 1.0f, bodyPt, bold: true);
            float titlePt = Math.Max(MinFontSizePt, bodyPt + 0.3f);
            float footerPt = Math.Max(MinFontSizePt, bodyPt);

            List<string> titleLines;
            List<string> optionLines;
            List<string> toppingLines;
            List<string> noteLines;

            float headerH;
            float titleLineH;
            float bodyLineH;
            float footerH;

            using (Font fHeader = CreateFont(headerPt, FontStyle.Bold))
            using (Font fTitle = CreateFont(titlePt, FontStyle.Bold))
            using (Font fBody = CreateFont(bodyPt, FontStyle.Regular))
            using (Font fFooter = CreateFont(footerPt, FontStyle.Bold))
            {
                headerH = LineHeightMm(g, fHeader);
                titleLineH = LineHeightMm(g, fTitle);
                bodyLineH = LineHeightMm(g, fBody);
                footerH = LineHeightMm(g, fFooter);

                titleLines = WrapText(g, data.ProductTitle, fTitle, contentW);
                optionLines = WrapText(g, data.OptionsLine, fBody, contentW);
                toppingLines = WrapText(g, data.ToppingsLine, fBody, contentW);
                noteLines = WrapText(g, data.NoteLine, fBody, contentW);

                float fixedH = headerH
                    + (titleLines.Count > 0 ? SectionGapMm + titleLines.Count * titleLineH : 0f)
                    + (optionLines.Count > 0 ? SectionGapMm + optionLines.Count * bodyLineH : 0f)
                    + (toppingLines.Count > 0 ? SectionGapMm + toppingLines.Count * bodyLineH : 0f)
                    + SectionGapMm + footerH;

                float noteBlockH = noteLines.Count > 0 ? SectionGapMm + noteLines.Count * bodyLineH : 0f;
                float totalH = fixedH + noteBlockH;

                if (allowNoteTruncate && noteLines.Count > 0 && totalH > contentH)
                {
                    float availNoteH = contentH - fixedH - SectionGapMm;
                    int maxNoteLines = availNoteH >= bodyLineH - 0.05f
                        ? (int)Math.Floor((availNoteH + 0.05f) / bodyLineH)
                        : 0;
                    if (maxNoteLines <= 0)
                    {
                        noteLines.Clear();
                        layout.NoteTruncated = true;
                        layout.NoteDropped = true;
                    }
                    else if (noteLines.Count > maxNoteLines)
                    {
                        noteLines = TruncateWrappedLines(g, noteLines, maxNoteLines, fBody, contentW);
                        layout.NoteTruncated = true;
                    }
                    noteBlockH = noteLines.Count > 0 ? SectionGapMm + noteLines.Count * bodyLineH : 0f;
                    totalH = fixedH + noteBlockH;
                }

                layout.FitsHeight = totalH <= contentH + 0.05f;
            }

            float y = MarginMm;
            layout.Lines.Add(new CupLabelPlacedLine
            {
                Role = CupLabelLineRole.Header,
                LeftText = headerLeft,
                RightText = headerRight,
                FontSizePt = headerPt,
                Bold = true,
                YMm = y,
                HeightMm = headerH
            });
            y += headerH;

            y = AppendLines(layout.Lines, CupLabelLineRole.Title, titleLines, titlePt, true, y, titleLineH);
            y = AppendLines(layout.Lines, CupLabelLineRole.Options, optionLines, bodyPt, false, y, bodyLineH);
            y = AppendLines(layout.Lines, CupLabelLineRole.Toppings, toppingLines, bodyPt, false, y, bodyLineH);
            y = AppendLines(layout.Lines, CupLabelLineRole.Note, noteLines, bodyPt, false, y, bodyLineH);

            float footerY = Math.Max(y + SectionGapMm, heightMm - MarginMm - footerH);
            string priceLeft = data.ShowPrice ? (data.PriceText ?? "").Trim() : "";
            layout.Lines.Add(new CupLabelPlacedLine
            {
                Role = CupLabelLineRole.Footer,
                LeftText = priceLeft,
                RightText = (data.TimeText ?? "").Trim(),
                FontSizePt = footerPt,
                Bold = priceLeft.Length > 0,
                YMm = footerY,
                HeightMm = footerH
            });

            return layout;
        }

        private static float AppendLines(
            List<CupLabelPlacedLine> target,
            CupLabelLineRole role,
            List<string> lines,
            float fontPt,
            bool bold,
            float y,
            float lineH)
        {
            if (lines == null || lines.Count == 0)
                return y;
            y += SectionGapMm;
            for (int i = 0; i < lines.Count; i++)
            {
                target.Add(new CupLabelPlacedLine
                {
                    Role = role,
                    LeftText = lines[i],
                    RightText = "",
                    FontSizePt = fontPt,
                    Bold = bold,
                    YMm = y,
                    HeightMm = lineH
                });
                y += lineH;
            }
            return y;
        }

        private static float ResolvePairFontPt(
            Graphics g,
            string left,
            string right,
            float maxWidthMm,
            float preferredPt,
            float minPt,
            bool bold)
        {
            float floorPt = Math.Max(MinFontSizePt, minPt);
            for (float pt = preferredPt; pt >= floorPt - 0.01f; pt -= StepPt)
            {
                float cur = Math.Max(floorPt, (float)Math.Round(pt, 1));
                using (Font f = CreateFont(cur, bold ? FontStyle.Bold : FontStyle.Regular))
                {
                    float wL = MeasureWidthMm(g, left, f);
                    float wR = MeasureWidthMm(g, right, f);
                    if (wL + wR + 1.5f <= maxWidthMm)
                        return cur;
                }
            }
            return floorPt;
        }

        private static List<string> WrapText(Graphics g, string text, Font font, float maxWidthMm)
        {
            var result = new List<string>();
            string raw = (text ?? "").Trim();
            if (raw.Length == 0)
                return result;

            string[] words = raw.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            string current = "";
            for (int i = 0; i < words.Length; i++)
            {
                string word = words[i];
                string candidate = current.Length == 0 ? word : current + " " + word;
                if (MeasureWidthMm(g, candidate, font) <= maxWidthMm)
                {
                    current = candidate;
                    continue;
                }

                if (current.Length > 0)
                {
                    result.Add(current);
                    current = "";
                }

                if (MeasureWidthMm(g, word, font) <= maxWidthMm)
                {
                    current = word;
                }
                else
                {
                    // Từ đơn quá dài: ngắt theo ký tự, không làm mất chữ.
                    SplitLongWord(g, word, font, maxWidthMm, result, out current);
                }
            }

            if (current.Length > 0)
                result.Add(current);
            return result;
        }

        private static void SplitLongWord(
            Graphics g,
            string word,
            Font font,
            float maxWidthMm,
            List<string> lines,
            out string remainder)
        {
            remainder = "";
            string chunk = "";
            for (int i = 0; i < word.Length; i++)
            {
                string next = chunk + word[i];
                if (chunk.Length > 0 && MeasureWidthMm(g, next, font) > maxWidthMm)
                {
                    lines.Add(chunk);
                    chunk = word[i].ToString();
                }
                else
                {
                    chunk = next;
                }
            }
            remainder = chunk;
        }

        private static List<string> TruncateWrappedLines(
            Graphics g,
            List<string> wrapped,
            int maxLines,
            Font font,
            float maxWidthMm)
        {
            var cut = new List<string>(maxLines);
            for (int i = 0; i < maxLines - 1 && i < wrapped.Count; i++)
                cut.Add(wrapped[i]);

            string last = wrapped[maxLines - 1];
            const string ellipsis = "…";
            while (last.Length > 0 && MeasureWidthMm(g, last.TrimEnd() + ellipsis, font) > maxWidthMm)
                last = last.Substring(0, last.Length - 1);
            cut.Add(last.TrimEnd() + ellipsis);
            return cut;
        }

        private static float LineHeightMm(Graphics g, Font font)
        {
            float h = font.GetHeight(g);
            return h > 0f ? h * 1.05f : (font.SizeInPoints * 25.4f / 72f * 1.15f);
        }

        private static float MeasureWidthMm(Graphics g, string text, Font font)
        {
            if (string.IsNullOrEmpty(text))
                return 0f;
            using (StringFormat sf = CreateMeasureFormat(StringAlignment.Near))
                return g.MeasureString(text, font, new SizeF(1000f, 1000f), sf).Width;
        }

        private static StringFormat CreateMeasureFormat(StringAlignment alignment)
        {
            var sf = (StringFormat)StringFormat.GenericTypographic.Clone();
            sf.Alignment = alignment;
            sf.LineAlignment = StringAlignment.Near;
            sf.Trimming = StringTrimming.None;
            sf.FormatFlags |= StringFormatFlags.NoWrap;
            return sf;
        }

        private static Font CreateFont(float sizePt, FontStyle style)
        {
            float pt = Math.Max(MinFontSizePt, sizePt);
            try
            {
                return new Font(FontFamilyName, pt, style, GraphicsUnit.Point);
            }
            catch
            {
                return new Font(FontFamily.GenericSansSerif, pt, style, GraphicsUnit.Point);
            }
        }
    }
}
