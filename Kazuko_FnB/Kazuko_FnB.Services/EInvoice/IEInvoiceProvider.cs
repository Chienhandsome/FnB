using System;
using System.Collections.Generic;
using System.Linq;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Services
{
    /// <summary>Kết quả một lần gọi nhà cung cấp (docs/specs/hoa-don-dien-tu/nha-cung-cap.md §1).</summary>
    public enum EInvoiceCallKind
    {
        /// <summary>Thành công; <see cref="EInvoiceCallResult.Status"/> cho biết trạng thái hóa đơn.</summary>
        Success,
        /// <summary>Lỗi chắc chắn: nhà cung cấp trả lỗi nghiệp vụ, hóa đơn chưa được tạo.</summary>
        Failed,
        /// <summary>Không rõ: hết giờ, mất mạng, lỗi máy chủ sau khi đã gửi.</summary>
        Unknown,
        /// <summary>Tra cứu: nhà cung cấp không có hóa đơn theo khóa.</summary>
        NotFound
    }

    public sealed class EInvoiceCallResult
    {
        public EInvoiceCallKind Kind { get; set; }
        public string Message { get; set; }
        public int HttpStatus { get; set; }
        public EInvoiceStatus Status { get; set; }
        public string ProviderStatus { get; set; }
        public string ProviderInvoiceId { get; set; }
        public string Symbol { get; set; }
        public string TemplateCode { get; set; }
        public string InvoiceNumber { get; set; }
        public string TaxAuthorityCode { get; set; }
        public string LookupCode { get; set; }
        public List<EInvoiceSymbol> Symbols { get; set; }
        public byte[] Pdf { get; set; }

        public static EInvoiceCallResult Fail(string message)
        {
            return new EInvoiceCallResult { Kind = EInvoiceCallKind.Failed, Message = message };
        }

        public static EInvoiceCallResult Unclear(string message)
        {
            return new EInvoiceCallResult { Kind = EInvoiceCallKind.Unknown, Message = message };
        }
    }

    /// <summary>Một ô cấu hình riêng của nhà cung cấp; màn cấu hình tự dựng theo danh sách này.</summary>
    public sealed class EInvoiceProviderField
    {
        public string Key { get; set; }
        public string Label { get; set; }
        public bool Required { get; set; }
        /// <summary>Ô bí mật: mã hóa khi lưu, hiện ●●●.</summary>
        public bool Secret { get; set; }
        public string Placeholder { get; set; }
    }

    public sealed class EInvoiceSymbol
    {
        public string Id { get; set; }
        public string Symbol { get; set; }
        public string TemplateCode { get; set; }

        public override string ToString()
        {
            return string.IsNullOrEmpty(TemplateCode) ? Symbol : TemplateCode + " — " + Symbol;
        }
    }

    /// <summary>
    /// Lớp kết nối một nhà cung cấp HĐĐT. Mỗi hàm trả <see cref="EInvoiceCallResult"/>, không ném lỗi mạng ra ngoài.
    /// Message không được chứa mật khẩu, token.
    /// </summary>
    public interface IEInvoiceProvider
    {
        string Code { get; }
        string DisplayName { get; }
        /// <summary>false = mới có tên và ô cấu hình, chưa có lớp kết nối thật.</summary>
        bool Supported { get; }
        /// <summary>Một dòng hướng dẫn ở màn cấu hình.</summary>
        string Guide { get; }
        IList<EInvoiceProviderField> Fields { get; }

        EInvoiceCallResult TestConnection(EInvoiceConnection cfg);
        EInvoiceCallResult GetSymbols(EInvoiceConnection cfg);
        /// <summary>Tạo hóa đơn máy tính tiền kèm khóa chống trùng; ký và gửi nếu tài khoản ký trên máy chủ.</summary>
        EInvoiceCallResult Issue(EInvoiceConnection cfg, EInvoiceDocument doc);
        EInvoiceCallResult SendPending(EInvoiceConnection cfg, EInvoiceRecord rec);
        /// <summary>Tra theo khóa chống trùng hoặc ID nhà cung cấp; không có → <see cref="EInvoiceCallKind.NotFound"/>.</summary>
        EInvoiceCallResult Lookup(EInvoiceConnection cfg, EInvoiceRecord rec);
        EInvoiceCallResult DownloadPdf(EInvoiceConnection cfg, EInvoiceRecord rec);
        /// <summary>
        /// Lập hóa đơn thay thế cho <paramref name="original"/> (nghiep-vu §6.1, sửa đổi 1); <paramref name="doc"/> mang khóa
        /// chống trùng mới. Kết quả và cách phân loại lỗi như <see cref="Issue"/>.
        /// </summary>
        EInvoiceCallResult Replace(EInvoiceConnection cfg, EInvoiceRecord original, EInvoiceDocument doc, string reason);
    }

    /// <summary>Danh sách nhà cung cấp. Bộ giả lập chỉ có khi chạy app với --hddt-gia-lap.</summary>
    public static class EInvoiceProviderRegistry
    {
        public const string SimulatorFlag = "--hddt-gia-lap";
        /// <summary>Gọi máy chủ thử của nhà cung cấp (nha-cung-cap.md §5.2, sửa đổi 3).</summary>
        public const string TestServerFlag = "--hddt-may-thu";

        private static readonly List<IEInvoiceProvider> Real = new List<IEInvoiceProvider>
        {
            UnsupportedEInvoiceProvider.MobiFone(),
            new VnptEInvoiceProvider(),
            UnsupportedEInvoiceProvider.Viettel(),
            UnsupportedEInvoiceProvider.Bkav(),
            UnsupportedEInvoiceProvider.EasyInvoice(),
            UnsupportedEInvoiceProvider.Misa(),
            UnsupportedEInvoiceProvider.Fpt()
        };

        private static readonly IEInvoiceProvider Simulator = new SimulatedEInvoiceProvider();

        public static bool SimulatorEnabled { get; set; }

        /// <summary>true khi chạy app với <see cref="TestServerFlag"/>: mọi lớp thật gọi máy chủ thử.</summary>
        public static bool TestServer { get; set; }

        public static IList<IEInvoiceProvider> All()
        {
            var list = new List<IEInvoiceProvider>(Real);
            if (SimulatorEnabled)
                list.Add(Simulator);
            return list;
        }

        /// <summary>Tìm theo mã; bộ giả lập luôn tìm được (để đọc lại dòng cũ), nhưng chỉ chọn được khi bật cờ.</summary>
        public static IEInvoiceProvider Find(string code)
        {
            if (string.Equals(code, Simulator.Code, StringComparison.Ordinal))
                return Simulator;
            return Real.FirstOrDefault(p => string.Equals(p.Code, code, StringComparison.Ordinal));
        }

        public static string NameOf(string code)
        {
            IEInvoiceProvider p = Find(code);
            return p == null ? (code ?? "") : p.DisplayName;
        }
    }
}
