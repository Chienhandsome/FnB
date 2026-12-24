using System;
using FastReport;
using FastReport.Utils;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.UI.Printing
{
    /// <summary>
    /// Thêm dòng chân "Powered by KIVARO" ngay dưới phần tổng kết của hóa đơn khi dựng trang (KV §9).
    /// Chỉ sửa đối tượng trong bộ nhớ, không đụng mẫu trong CSDL.
    /// </summary>
    internal static class InvoiceBrandFooter
    {
        private const float LineHeight = 17f;

        public static void Apply(Report report, PrintJobData job)
        {
            if (report == null || job == null || string.IsNullOrEmpty(job.BrandFooter))
                return;
            ReportSummaryBand summary = null;
            float right = 0f;
            foreach (Base obj in report.AllObjects)
            {
                var text = obj as TextObject;
                if (text != null && (text.Text ?? "").IndexOf(job.BrandFooter, StringComparison.OrdinalIgnoreCase) >= 0)
                    return;
                if (summary == null)
                    summary = obj as ReportSummaryBand;
                // Mẫu giấy cuộn khai trang rộng hơn giấy thật: canh giữa theo vùng có nội dung.
                var part = obj as ReportComponentBase;
                if (part != null && part.Parent is BandBase && !(part is BandBase))
                    right = Math.Max(right, part.Right);
            }
            if (summary == null || right <= 0f)
                return;

            BandBase last = summary;
            while (last.Child != null)
                last = last.Child;
            var band = new ChildBand { Height = LineHeight };
            last.Child = band;
            band.CreateUniqueName();
            var line = new TextObject
            {
                Parent = band,
                Bounds = new System.Drawing.RectangleF(0f, 0f, right, LineHeight),
                Text = job.BrandFooter,
                HorzAlign = HorzAlign.Center,
                VertAlign = VertAlign.Center,
                Font = new System.Drawing.Font("Arial", 8f, System.Drawing.FontStyle.Italic)
            };
            line.CreateUniqueName();
        }
    }
}
