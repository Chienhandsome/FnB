using System;
using System.Collections.Generic;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Services
{
    /// <summary>
    /// Đổ thông tin đã khai báo với Kivaro vào Cấu hình (docs/specs/theo-kivaro/nghiep-vu.md §7): chỉ điền ô trống
    /// hoặc đang là chữ mẫu của dữ liệu trắng. Mã số thuế nằm ở dòng ẩn, không in lên hóa đơn giấy và đầu báo cáo.
    /// </summary>
    public static class ShopInfoFiller
    {
        /// <summary>Chữ mẫu đọc từ TEMPLATE.FDB thật (24/12/2026).</summary>
        private static readonly Dictionary<string, string> SampleTexts = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            { "CompanyName", "(TÊN CÔNG TY)" },
            { "CompanyAddress", "(ĐỊA CHỈ)" },
            { "CompanyPhone", "(ĐIỆN THOẠI)" },
            { "CompanyEmail", "(EMAIL)" }
        };

        public static bool CanFill(UserSession session)
        {
            return AppSession.Can(session, ActivityFunctionName, RoleModes.Edit);
        }

        private const string ActivityFunctionName = "Cấu hình toàn hệ thống";

        /// <summary>Được đè ô cấu hình này không: đang trống hoặc còn nguyên chữ mẫu.</summary>
        public static bool IsReplaceable(string configName, string current)
        {
            string v = (current ?? "").Trim();
            string sample;
            return v.Length == 0
                || (SampleTexts.TryGetValue(configName, out sample) && string.Equals(v, sample, StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>
        /// Điền vào CSDL của phiên. <paramref name="justSent"/> = vừa gửi khai báo; ngược lại (lúc đăng nhập) chỉ điền
        /// khi CSDL này chưa từng được điền, để chữ cửa hàng tự xóa sau đó không bị điền lại.
        /// Trả false nếu chưa khai báo, không đủ quyền hoặc không có gì phải làm.
        /// </summary>
        public static bool Apply(UserSession session, Func<string, string> sent, bool justSent)
        {
            string tax = sent(RegistrationRules.Tax);
            if (string.IsNullOrEmpty(tax) || !CanFill(session) || string.IsNullOrEmpty(session.DatabasePath))
                return false;
            var repo = new ConfigRepository(session.DatabasePath);
            string filledTax = repo.LoadHiddenText(ConfigRepository.CompanyTaxCodeConfigName);
            if (!justSent && !string.IsNullOrEmpty(filledTax))
                return false;

            string province = sent(RegistrationRules.Province);
            string address = sent(RegistrationRules.Address);
            var config = new ConfigViewModel(session.DatabasePath);
            Fill(config, "CompanyName", sent(RegistrationRules.Shop));
            Fill(config, "CompanyAddress", string.IsNullOrEmpty(province) ? address : address + ", " + province);
            Fill(config, "CompanyPhone", sent(RegistrationRules.Phone));
            Fill(config, "CompanyEmail", sent(RegistrationRules.Email));
            if (config.IsDirty)
                config.Save(session.UserId);
            // Ghi sau cùng: dòng ẩn này cũng là dấu "đã điền".
            if (!string.Equals(filledTax, tax, StringComparison.Ordinal))
                repo.SaveHiddenText(ConfigRepository.CompanyTaxCodeConfigName, tax, session.UserId);
            return true;
        }

        private static void Fill(ConfigViewModel config, string name, string value)
        {
            if (!string.IsNullOrWhiteSpace(value) && IsReplaceable(name, config.Get(name) as string))
                config.Set(name, value.Trim());
        }

        /// <summary>Mã số thuế cửa hàng đã khai báo, chỉ để điền sẵn khi tạo cấu hình hóa đơn điện tử; chưa có thì rỗng.</summary>
        public static string ShopTaxCode(string databasePath)
        {
            return string.IsNullOrEmpty(databasePath)
                ? ""
                : new ConfigRepository(databasePath).LoadHiddenText(ConfigRepository.CompanyTaxCodeConfigName) ?? "";
        }
    }
}
