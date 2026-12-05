using System;
using System.Collections.Generic;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Services
{
    /// <summary>
    /// Quy ước chung cho lớp nhà cung cấp thật (docs/specs/hoa-don-dien-tu/nha-cung-cap.md §5, sửa đổi 3):
    /// máy chủ thử theo cờ <see cref="EInvoiceProviderRegistry.TestServerFlag"/>, ô "URL máy thử", tiền bằng chữ.
    /// </summary>
    public static class EInvoiceProviderCommon
    {
        public const string KeyTestUrl = "testUrl";
        public const string TestWarning = "MÁY THỬ – không gửi cơ quan thuế";
        public const string ProductionWarning = "Hóa đơn phát hành thật, gửi cơ quan thuế";

        /// <summary>Hàm đọc tiền thành chữ; UI gán bằng No1Lib.Sys.DocSo.ToVndWords lúc khởi động (§5.6).</summary>
        public static Func<decimal, string> AmountWords { get; set; }

        /// <summary>Thêm ô "URL máy thử" vào cuối danh sách khi đang chạy với cờ máy thử (§5.2).</summary>
        public static IList<EInvoiceProviderField> WithTestUrl(IList<EInvoiceProviderField> fields, string defaultTestUrl)
        {
            if (!EInvoiceProviderRegistry.TestServer)
                return fields;
            var list = new List<EInvoiceProviderField>(fields);
            list.Add(UnsupportedEInvoiceProvider.Field(KeyTestUrl, "URL máy thử", false, false, defaultTestUrl));
            return list;
        }

        /// <summary>Địa chỉ gốc: máy thật, hoặc máy thử (ô "URL máy thử" nếu có) khi bật cờ. Không có dấu / cuối.</summary>
        public static string BaseUrl(EInvoiceConnection cfg, string productionUrl, string defaultTestUrl)
        {
            string url = productionUrl;
            if (EInvoiceProviderRegistry.TestServer)
            {
                string custom = cfg == null ? null : cfg.Get(KeyTestUrl);
                url = string.IsNullOrWhiteSpace(custom) ? defaultTestUrl : custom.Trim();
            }
            return (url ?? "").TrimEnd('/');
        }

        /// <summary>Tên máy chủ để ghi nhật ký (không có đường dẫn, tham số).</summary>
        public static string HostOf(string url)
        {
            Uri u;
            return Uri.TryCreate(url, UriKind.Absolute, out u) ? u.Host : "";
        }

        /// <summary>Thêm "[máy thử host]" vào thông báo khi đang dùng máy thử, để nhật ký ghi rõ máy chủ.</summary>
        public static EInvoiceCallResult Tag(EInvoiceCallResult r, string baseUrl)
        {
            if (r != null && EInvoiceProviderRegistry.TestServer)
                r.Message = "[máy thử " + HostOf(baseUrl) + "] " + (r.Message ?? "");
            return r;
        }

        public static string Words(decimal amount)
        {
            Func<decimal, string> f = AmountWords;
            string s = f == null ? null : f(amount);
            return string.IsNullOrWhiteSpace(s) ? null : s.Trim();
        }
    }
}
