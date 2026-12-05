using System.Collections.Generic;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Services
{
    /// <summary>
    /// Nhà cung cấp mới có tên và ô cấu hình (theo tài liệu, docs/specs/hoa-don-dien-tu/nha-cung-cap.md §3),
    /// chưa có lớp kết nối thật. Mỗi bên sẽ được thay bằng lớp riêng theo spec riêng.
    /// </summary>
    public sealed class UnsupportedEInvoiceProvider : IEInvoiceProvider
    {
        public const string KeyUrl = "url";
        public const string KeyUser = "user";
        public const string KeyPassword = "password";
        public const string KeyTaxCode = "taxCode";
        public const string KeyClientId = "clientId";
        public const string KeyPartnerGuid = "partnerGuid";
        public const string KeyPartnerToken = "partnerToken";

        private const string NotYet = "Nhà cung cấp này chưa được hỗ trợ trong bản hiện tại.";

        private readonly List<EInvoiceProviderField> _fields;

        private UnsupportedEInvoiceProvider(string code, string name, string guide, List<EInvoiceProviderField> fields)
        {
            Code = code;
            DisplayName = name;
            Guide = guide;
            _fields = fields;
        }

        public string Code { get; private set; }
        public string DisplayName { get; private set; }
        public bool Supported { get { return false; } }
        public string Guide { get; private set; }
        public IList<EInvoiceProviderField> Fields { get { return _fields; } }

        public static UnsupportedEInvoiceProvider MobiFone()
        {
            return new UnsupportedEInvoiceProvider("mobifone", "MobiFone",
                "URL riêng của đơn vị dạng https://<mã số thuế>.mobifoneinvoice.vn (không qua gateway).",
                new List<EInvoiceProviderField>
                {
                    Field(KeyUrl, "Địa chỉ API", true, false, "https://0123456789.mobifoneinvoice.vn"),
                    Field(KeyUser, "Tên đăng nhập", true, false, null),
                    Field(KeyPassword, "Mật khẩu", true, true, null),
                    Field(KeyTaxCode, "Mã số thuế bên bán", true, false, null)
                });
        }

        public static UnsupportedEInvoiceProvider Vnpt()
        {
            return new UnsupportedEInvoiceProvider("vnpt", "VNPT",
                "Client-Id do VNPT cấp kèm tài khoản API.",
                new List<EInvoiceProviderField>
                {
                    Field(KeyUser, "Tên đăng nhập", true, false, null),
                    Field(KeyPassword, "Mật khẩu", true, true, null),
                    Field(KeyClientId, "Client-Id", true, true, null),
                    Field(KeyTaxCode, "Mã số thuế bên bán", true, false, null)
                });
        }

        public static UnsupportedEInvoiceProvider Viettel()
        {
            return new UnsupportedEInvoiceProvider("viettel", "Viettel",
                "Bật cho phép gọi API cho tài khoản trên trang Viettel trước.",
                new List<EInvoiceProviderField>
                {
                    Field(KeyUser, "Tên đăng nhập", true, false, null),
                    Field(KeyPassword, "Mật khẩu", true, true, null),
                    Field(KeyTaxCode, "Mã số thuế bên bán", true, false, null)
                });
        }

        public static UnsupportedEInvoiceProvider Bkav()
        {
            return new UnsupportedEInvoiceProvider("bkav", "Bkav",
                "PartnerGUID và PartnerToken do bộ phận hỗ trợ Bkav cấp.",
                new List<EInvoiceProviderField>
                {
                    Field(KeyPartnerGuid, "PartnerGUID", true, true, null),
                    Field(KeyPartnerToken, "PartnerToken", true, true, null),
                    Field(KeyTaxCode, "Mã số thuế bên bán", true, false, null)
                });
        }

        public static UnsupportedEInvoiceProvider EasyInvoice()
        {
            return new UnsupportedEInvoiceProvider("easyinvoice", "EasyInvoice",
                "Tài khoản tích hợp do EasyInvoice cấp.",
                new List<EInvoiceProviderField>
                {
                    Field(KeyUser, "Tên đăng nhập", true, false, null),
                    Field(KeyPassword, "Mật khẩu", true, true, null),
                    Field(KeyTaxCode, "Mã số thuế bên bán", true, false, null)
                });
        }

        /// <summary>MISA (sửa đổi 1): chưa có tài liệu API, chỉ ô chung.</summary>
        public static UnsupportedEInvoiceProvider Misa()
        {
            return Generic("misa", "MISA");
        }

        /// <summary>FPT (sửa đổi 1): chưa có tài liệu API, chỉ ô chung.</summary>
        public static UnsupportedEInvoiceProvider Fpt()
        {
            return Generic("fpt", "FPT");
        }

        private static UnsupportedEInvoiceProvider Generic(string code, string name)
        {
            return new UnsupportedEInvoiceProvider(code, name,
                "Chưa có tài liệu API của " + name + "; sẽ làm khi có tài liệu.",
                new List<EInvoiceProviderField>
                {
                    Field(KeyUser, "Tên đăng nhập", true, false, null),
                    Field(KeyPassword, "Mật khẩu", true, true, null),
                    Field(KeyTaxCode, "Mã số thuế bên bán", true, false, null)
                });
        }

        internal static EInvoiceProviderField Field(string key, string label, bool required, bool secret, string placeholder)
        {
            return new EInvoiceProviderField { Key = key, Label = label, Required = required, Secret = secret, Placeholder = placeholder };
        }

        public EInvoiceCallResult TestConnection(EInvoiceConnection cfg) { return EInvoiceCallResult.Fail(NotYet); }
        public EInvoiceCallResult GetSymbols(EInvoiceConnection cfg) { return EInvoiceCallResult.Fail(NotYet); }
        public EInvoiceCallResult Issue(EInvoiceConnection cfg, EInvoiceDocument doc) { return EInvoiceCallResult.Fail(NotYet); }
        public EInvoiceCallResult SendPending(EInvoiceConnection cfg, EInvoiceRecord rec) { return EInvoiceCallResult.Fail(NotYet); }
        public EInvoiceCallResult Lookup(EInvoiceConnection cfg, EInvoiceRecord rec) { return EInvoiceCallResult.Fail(NotYet); }
        public EInvoiceCallResult DownloadPdf(EInvoiceConnection cfg, EInvoiceRecord rec) { return EInvoiceCallResult.Fail(NotYet); }
        public EInvoiceCallResult Replace(EInvoiceConnection cfg, EInvoiceRecord original, EInvoiceDocument doc, string reason) { return EInvoiceCallResult.Fail(NotYet); }
    }
}
