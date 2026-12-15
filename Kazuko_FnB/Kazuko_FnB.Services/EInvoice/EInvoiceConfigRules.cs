using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Services
{
    /// <summary>
    /// Luật thuần cho màn Cấu hình HĐĐT theo flow KZPOS (docs/specs/hddt-appfood-kzpos §2.1–§2.4, §3.1):
    /// ba lớp an toàn, băm thông tin đã kiểm, trạng thái 5 mức, nhà cung cấp có API ký hiệu / Bkav / MobiFone / cổng chờ.
    /// </summary>
    public static class EInvoiceConfigRules
    {
        public const string SecretSavedPlaceholder = "Đã lưu — để trống nếu không đổi";
        public const string SecretEmptyPlaceholder = "Nhập khi đối tác cấp";
        public const string SymbolNotConnectedPlaceholder = "Tự đọc sau khi kiểm tra kết nối";
        public const string BkavAutoSymbolText = "Mẫu số, ký hiệu: Bkav tự cấp";
        public const string MobifoneInvoiceTypeText = "Hóa đơn có mã khởi tạo từ máy tính tiền";
        public const string AutoDisableLogReason = "Tắt do đổi thông tin";
        public const string PlaceholderTagText = "Cổng chờ sẵn";

        public static string ProviderOptionText(IEInvoiceProvider p)
        {
            if (p == null)
                return "";
            return p.Supported ? p.DisplayName : p.DisplayName + " — " + PlaceholderTagText;
        }

        public static string PlaceholderNotice(string providerDisplayName)
        {
            return "Đã dành chỗ cho " + (providerDisplayName ?? "") + ", chưa có kết nối phát hành. Không ảnh hưởng các nhà khác.";
        }

        /// <summary>Nhà cung cấp có API lấy danh sách dải ký hiệu sau khi kiểm tra kết nối (§2.2).</summary>
        public static bool HasSymbolApi(IEInvoiceProvider p)
        {
            if (p == null || !p.Supported)
                return false;
            return string.Equals(p.Code, MobifoneEInvoiceProvider.ProviderCode, StringComparison.OrdinalIgnoreCase)
                || string.Equals(p.Code, VnptEInvoiceProvider.ProviderCode, StringComparison.OrdinalIgnoreCase)
                || string.Equals(p.Code, SimulatedEInvoiceProvider.ProviderCode, StringComparison.OrdinalIgnoreCase);
        }

        public static bool IsBkav(IEInvoiceProvider p)
        {
            return p != null && string.Equals(p.Code, BkavEInvoiceProvider.ProviderCode, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>Bkav: autoSign="có" = Tạo hóa đơn (đẩy sang Bkav ký); "không"/trống = Tạo &amp; ký HSM.</summary>
        public static bool IsBkavCreateOnly(EInvoiceConnection c)
        {
            return c != null && EInvoiceProviderShared.IsYes(c.Get(BkavEInvoiceProvider.KeyAutoSign));
        }

        public static bool IsMobifone(IEInvoiceProvider p)
        {
            return p != null && string.Equals(p.Code, MobifoneEInvoiceProvider.ProviderCode, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>Bkav tự cấp mẫu số, ký hiệu nên không bắt buộc chọn dải ký hiệu trước khi Bật phát hành.</summary>
        public static bool RequiresSymbol(IEInvoiceProvider p)
        {
            return p != null && p.Supported && !IsBkav(p);
        }

        /// <summary>Ô thông tin kết nối/xác thực (đổi giá trị làm hết hiệu lực kiểm tra kết nối).</summary>
        public static bool IsCredentialField(string key)
        {
            if (string.IsNullOrEmpty(key))
                return false;
            return !string.Equals(key, EInvoiceProviderShared.KeyTemplateCode, StringComparison.Ordinal)
                && !string.Equals(key, EInvoiceProviderShared.KeySymbol, StringComparison.Ordinal)
                && !string.Equals(key, BkavEInvoiceProvider.KeyAutoSign, StringComparison.Ordinal);
        }

        /// <summary>Ô hiển thị riêng (Mẫu số, Ký hiệu, chế độ ký Bkav) không dựng thành dòng TextBox chung.</summary>
        public static bool IsDedicatedUiField(IEInvoiceProvider p, string key)
        {
            if (string.Equals(key, EInvoiceProviderShared.KeyTemplateCode, StringComparison.Ordinal)
                || string.Equals(key, EInvoiceProviderShared.KeySymbol, StringComparison.Ordinal))
                return true;
            return IsBkav(p) && string.Equals(key, BkavEInvoiceProvider.KeyAutoSign, StringComparison.Ordinal);
        }

        /// <summary>Băm SHA-256 (hex 64 ký tự) của nhà cung cấp và các ô tài khoản/mật khẩu/MST/token hiện tại.</summary>
        public static string ComputeCredentialsHash(EInvoiceConnection c, IEInvoiceProvider p)
        {
            if (c == null)
                return "";
            var sb = new StringBuilder();
            sb.Append((c.ProviderCode ?? "").Trim().ToLowerInvariant()).Append('\n');
            IEnumerable<string> keys = p != null && p.Fields != null
                ? p.Fields.Select(f => f.Key).Where(IsCredentialField)
                : c.Settings.Keys.Where(IsCredentialField);
            foreach (string key in keys.Distinct(StringComparer.Ordinal).OrderBy(k => k, StringComparer.Ordinal))
            {
                string val = (c.Get(key) ?? "").Trim();
                sb.Append(key).Append('=').Append(val).Append('\n');
            }
            using (SHA256 sha = SHA256.Create())
            {
                byte[] bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(sb.ToString()));
                var hex = new StringBuilder(bytes.Length * 2);
                for (int i = 0; i < bytes.Length; i++)
                    hex.Append(bytes[i].ToString("x2"));
                return hex.ToString();
            }
        }

        /// <summary>True khi kết nối đã kiểm tra thành công cho ĐÚNG thông tin đang có (hoặc bản v3 cũ đang phát hành chưa đổi thông tin).</summary>
        public static bool IsTestValidFor(EInvoiceConnection c, IEInvoiceProvider p, bool? sessionTestOk, string sessionTestedHash)
        {
            if (c == null || p == null || !p.Supported)
                return false;
            string hash = ComputeCredentialsHash(c, p);
            if (sessionTestOk == true && string.Equals(sessionTestedHash, hash, StringComparison.Ordinal))
                return true;
            if (c.LastTestOk == true && string.Equals(c.TestedHash, hash, StringComparison.Ordinal))
                return true;
            return c.IsActive && c.LastTestOk == null && string.IsNullOrEmpty(c.TestedHash);
        }

        public static bool HasSymbolSelected(EInvoiceConnection c, IEInvoiceProvider p)
        {
            if (!RequiresSymbol(p))
                return true;
            if (c == null)
                return false;
            if (!string.IsNullOrWhiteSpace(c.SymbolId))
                return true;
            return !string.IsNullOrWhiteSpace(c.TemplateCode) && !string.IsNullOrWhiteSpace(c.Symbol);
        }

        public static bool CanEnablePublishing(EInvoiceConnection c, IEInvoiceProvider p, bool testValidForCurrent)
        {
            return p != null && p.Supported && testValidForCurrent && HasSymbolSelected(c, p);
        }

        public static bool HasCredentialsChanged(EInvoiceConnection existing, EInvoiceConnection incoming)
        {
            if (existing == null || incoming == null)
                return false;
            IEInvoiceProvider oldP = EInvoiceProviderRegistry.Find(existing.ProviderCode);
            IEInvoiceProvider newP = EInvoiceProviderRegistry.Find(incoming.ProviderCode);
            return !string.Equals(
                ComputeCredentialsHash(existing, oldP),
                ComputeCredentialsHash(incoming, newP),
                StringComparison.Ordinal);
        }

        /// <summary>Trạng thái 5 mức cho danh sách cửa hàng bên trái (§2.1).</summary>
        public static EInvoiceConfigState GetState(EInvoiceConnection c)
        {
            if (c == null)
                return EInvoiceConfigState.Pending;
            if (c.IsActive)
                return EInvoiceConfigState.Active;
            IEInvoiceProvider p = EInvoiceProviderRegistry.Find(c.ProviderCode);
            if (p == null || !p.Supported)
                return EInvoiceConfigState.Pending;
            string hash = ComputeCredentialsHash(c, p);
            if (!string.IsNullOrEmpty(c.TestedHash) && string.Equals(c.TestedHash, hash, StringComparison.Ordinal))
            {
                if (c.LastTestOk == true)
                    return EInvoiceConfigState.TestedNotActive;
                if (c.LastTestOk == false)
                    return EInvoiceConfigState.TestError;
            }
            return EInvoiceConfigState.SavedUntested;
        }

        public static string GetStateText(EInvoiceConnection c, EInvoiceConfigState state)
        {
            switch (state)
            {
                case EInvoiceConfigState.Pending:
                    return "Chờ cấu hình";
                case EInvoiceConfigState.SavedUntested:
                    return "Đã lưu, chưa kiểm";
                case EInvoiceConfigState.TestedNotActive:
                    return "Kết nối được, chưa bật phát hành";
                case EInvoiceConfigState.Active:
                    return c != null && c.Mode == EInvoiceIssueMode.Auto
                        ? "Đang phát hành · Tự động"
                        : "Đang phát hành · Thủ công";
                case EInvoiceConfigState.TestError:
                    return "Lỗi kết nối";
                default:
                    return "Chờ cấu hình";
            }
        }
    }
}
