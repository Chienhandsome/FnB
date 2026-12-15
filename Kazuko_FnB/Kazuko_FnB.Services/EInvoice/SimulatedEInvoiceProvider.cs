using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Threading;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Services
{
    /// <summary>
    /// Bộ giả lập (docs/specs/hoa-don-dien-tu/nha-cung-cap.md §2): không gọi mạng, chọn tình huống theo mã số thuế người mua.
    /// Hóa đơn giả lập chỉ sống trong phiên chạy app.
    /// </summary>
    public sealed class SimulatedEInvoiceProvider : IEInvoiceProvider
    {
        public const string ProviderCode = "gialap";
        public const string TaxFail = "0000000001";
        public const string TaxUnknownExists = "0000000002";
        public const string TaxUnknownMissing = "0000000003";
        public const string TaxCreatedOnly = "0000000004";
        public const string TaxSlow = "0000000005";
        public const string SimSymbol = "1C26MGL";

        private sealed class SimInvoice
        {
            public string Id;
            public string Number;
            public string TaxAuthorityCode;
            public EInvoiceStatus Status;
            public decimal Total;
            public string ReplacesNumber;
        }

        private static readonly ConcurrentDictionary<string, SimInvoice> Store =
            new ConcurrentDictionary<string, SimInvoice>(StringComparer.Ordinal);
        private static int _lastNumber;

        private readonly List<EInvoiceProviderField> _fields = new List<EInvoiceProviderField>
        {
            UnsupportedEInvoiceProvider.Field(UnsupportedEInvoiceProvider.KeyUser, "Tên đăng nhập", false, false, "tùy ý"),
            UnsupportedEInvoiceProvider.Field(UnsupportedEInvoiceProvider.KeyPassword, "Mật khẩu", false, true, null),
            UnsupportedEInvoiceProvider.Field(UnsupportedEInvoiceProvider.KeyTaxCode, "Mã số thuế bên bán", true, false, "0123456789")
        };

        public string Code { get { return ProviderCode; } }
        public string DisplayName { get { return "Giả lập (kiểm thử)"; } }
        public bool Supported { get { return true; } }
        public string Guide { get { return "Không gọi mạng. MST người mua 0000000001 lỗi, …02/…03 chưa rõ, …04 chờ ký, …05 chậm 15 giây."; } }
        public IList<EInvoiceProviderField> Fields { get { return _fields; } }

        public EInvoiceCallResult TestConnection(EInvoiceConnection cfg)
        {
            string taxCode = (cfg.Get(UnsupportedEInvoiceProvider.KeyTaxCode) ?? "").Trim();
            if (taxCode.Length == 0)
                return EInvoiceCallResult.Fail("Thiếu mã số thuế bên bán.");
            if (string.Equals(taxCode, TaxFail, StringComparison.Ordinal))
                return EInvoiceCallResult.Fail("Sai thông tin kết nối giả lập (MST " + taxCode + ").");
            return new EInvoiceCallResult { Kind = EInvoiceCallKind.Success, Message = "Kết nối giả lập thành công (MST " + taxCode + ").", HttpStatus = 200 };
        }

        public EInvoiceCallResult GetSymbols(EInvoiceConnection cfg)
        {
            return new EInvoiceCallResult
            {
                Kind = EInvoiceCallKind.Success,
                HttpStatus = 200,
                Symbols = new List<EInvoiceSymbol> { new EInvoiceSymbol { Id = "sim-1", Symbol = SimSymbol, TemplateCode = "1" } }
            };
        }

        public EInvoiceCallResult Issue(EInvoiceConnection cfg, EInvoiceDocument doc)
        {
            string tax = doc.Buyer == null ? null : doc.Buyer.TaxCode;
            switch (tax)
            {
                case TaxFail:
                    return EInvoiceCallResult.Fail("Mã số thuế người mua không hợp lệ (giả lập).");
                case TaxUnknownExists:
                    Create(doc, EInvoiceStatus.Succeeded);
                    return EInvoiceCallResult.Unclear("Hết thời gian chờ nhà cung cấp trả lời (giả lập).");
                case TaxUnknownMissing:
                    return EInvoiceCallResult.Unclear("Mất kết nối khi đang gửi (giả lập).");
                case TaxCreatedOnly:
                    return ToResult(Create(doc, EInvoiceStatus.Created), "Đã tạo, chờ ký.");
                case TaxSlow:
                    Thread.Sleep(15000);
                    break;
            }
            return ToResult(Create(doc, EInvoiceStatus.Succeeded), "Đã cấp mã.");
        }

        /// <summary>Theo cùng mã số thuế người mua như <see cref="Issue"/>; hóa đơn mới ghi "thay thế cho số …".</summary>
        public EInvoiceCallResult Replace(EInvoiceConnection cfg, EInvoiceRecord original, EInvoiceDocument doc, string reason)
        {
            if (original == null || string.IsNullOrEmpty(original.InvoiceNumber))
                return EInvoiceCallResult.Fail("Thiếu hóa đơn bị thay thế (giả lập).");
            if (string.IsNullOrWhiteSpace(reason))
                return EInvoiceCallResult.Fail("Thiếu lý do thay thế (giả lập).");
            EInvoiceCallResult r = Issue(cfg, doc);
            SimInvoice inv;
            if (Store.TryGetValue(doc.DedupKey ?? "", out inv))
                inv.ReplacesNumber = original.InvoiceNumber;
            return r;
        }

        public EInvoiceCallResult SendPending(EInvoiceConnection cfg, EInvoiceRecord rec)
        {
            SimInvoice inv;
            if (!Store.TryGetValue(rec.DedupKey ?? "", out inv))
                return EInvoiceCallResult.Fail("Không có hóa đơn (giả lập).");
            inv.Status = EInvoiceStatus.Succeeded;
            return ToResult(inv, "Đã ký và gửi cơ quan thuế.");
        }

        public EInvoiceCallResult Lookup(EInvoiceConnection cfg, EInvoiceRecord rec)
        {
            SimInvoice inv;
            if (!Store.TryGetValue(rec.DedupKey ?? "", out inv))
                return new EInvoiceCallResult { Kind = EInvoiceCallKind.NotFound, Message = "Nhà cung cấp không có hóa đơn này.", HttpStatus = 200 };
            return ToResult(inv, "Đã tra cứu.");
        }

        public EInvoiceCallResult DownloadPdf(EInvoiceConnection cfg, EInvoiceRecord rec)
        {
            SimInvoice inv;
            if (!Store.TryGetValue(rec.DedupKey ?? "", out inv))
                return EInvoiceCallResult.Fail("Không có hóa đơn (giả lập).");
            return new EInvoiceCallResult
            {
                Kind = EInvoiceCallKind.Success,
                HttpStatus = 200,
                Pdf = MiniPdf(new[]
                {
                    "HOA DON DIEN TU - GIA LAP",
                    "Ky hieu: " + SimSymbol + "   So: " + inv.Number,
                    "Ma CQT: " + inv.TaxAuthorityCode,
                    "Tong thanh toan: " + inv.Total.ToString("N0", CultureInfo.InvariantCulture),
                    string.IsNullOrEmpty(inv.ReplacesNumber) ? "" : "Thay the cho so: " + inv.ReplacesNumber,
                    "Khoa: " + rec.DedupKey
                })
            };
        }

        private static SimInvoice Create(EInvoiceDocument doc, EInvoiceStatus status)
        {
            return Store.GetOrAdd(doc.DedupKey ?? Guid.NewGuid().ToString(), k =>
            {
                int n = Interlocked.Increment(ref _lastNumber);
                return new SimInvoice
                {
                    Id = Guid.NewGuid().ToString(),
                    Number = n.ToString(CultureInfo.InvariantCulture),
                    TaxAuthorityCode = "M1-26-GLAP" + n.ToString("D4", CultureInfo.InvariantCulture),
                    Status = status,
                    Total = doc.Total
                };
            });
        }

        private static EInvoiceCallResult ToResult(SimInvoice inv, string message)
        {
            return new EInvoiceCallResult
            {
                Kind = EInvoiceCallKind.Success,
                HttpStatus = 200,
                Message = message,
                Status = inv.Status,
                ProviderStatus = inv.Status == EInvoiceStatus.Created ? "Chờ ký" : "Đã cấp mã",
                ProviderInvoiceId = inv.Id,
                Symbol = SimSymbol,
                TemplateCode = "1",
                InvoiceNumber = inv.Number,
                TaxAuthorityCode = inv.Status == EInvoiceStatus.Succeeded ? inv.TaxAuthorityCode : null
            };
        }

        /// <summary>PDF một trang, chữ ASCII (đủ cho bộ giả lập).</summary>
        internal static byte[] MiniPdf(IList<string> lines)
        {
            var content = new StringBuilder("BT /F1 14 Tf 60 780 Td 20 TL\n");
            foreach (string l in lines)
                content.Append('(').Append(l.Replace("\\", "\\\\").Replace("(", "\\(").Replace(")", "\\)")).Append(") Tj T*\n");
            content.Append("ET");
            string stream = content.ToString();
            string[] objs =
            {
                "<< /Type /Catalog /Pages 2 0 R >>",
                "<< /Type /Pages /Kids [3 0 R] /Count 1 >>",
                "<< /Type /Page /Parent 2 0 R /MediaBox [0 0 595 842] /Contents 4 0 R /Resources << /Font << /F1 5 0 R >> >> >>",
                "<< /Length " + Encoding.ASCII.GetByteCount(stream) + " >>\nstream\n" + stream + "\nendstream",
                "<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica >>"
            };
            var pdf = new StringBuilder("%PDF-1.4\n");
            var offsets = new int[objs.Length];
            for (int i = 0; i < objs.Length; i++)
            {
                offsets[i] = Encoding.ASCII.GetByteCount(pdf.ToString());
                pdf.Append(i + 1).Append(" 0 obj\n").Append(objs[i]).Append("\nendobj\n");
            }
            int xref = Encoding.ASCII.GetByteCount(pdf.ToString());
            pdf.Append("xref\n0 ").Append(objs.Length + 1).Append("\n0000000000 65535 f \n");
            foreach (int o in offsets)
                pdf.Append(o.ToString("D10", CultureInfo.InvariantCulture)).Append(" 00000 n \n");
            pdf.Append("trailer\n<< /Size ").Append(objs.Length + 1).Append(" /Root 1 0 R >>\nstartxref\n")
               .Append(xref).Append("\n%%EOF\n");
            return Encoding.ASCII.GetBytes(pdf.ToString());
        }
    }
}
