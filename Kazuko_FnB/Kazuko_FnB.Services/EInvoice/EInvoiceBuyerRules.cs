using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Services
{
    /// <summary>Người mua mặc định và kiểm dữ liệu người mua (docs/specs/hoa-don-dien-tu/nghiep-vu.md §4.2).</summary>
    public static class EInvoiceBuyerRules
    {
        private static readonly Regex TaxCodePattern = new Regex(@"^\d{10}(-\d{3})?$", RegexOptions.Compiled);
        private static readonly Regex EmailPattern = new Regex(@"^[^@\s;,]+@[^@\s;,]+\.[^@\s;,]+$", RegexOptions.Compiled);
        private static readonly Regex CitizenIdPattern = new Regex(@"^\d{9}(\d{3})?$", RegexOptions.Compiled);

        /// <summary>Bill không có khách → Khách lẻ; có khách → điền sẵn từ DKHACHHANG.</summary>
        public static EInvoiceBuyer DefaultFor(EInvoiceBillInfo bill)
        {
            if (bill == null || string.IsNullOrEmpty(bill.CustomerId))
                return new EInvoiceBuyer { IsWalkIn = true };
            return new EInvoiceBuyer
            {
                IsWalkIn = false,
                CustomerCode = Clean(bill.CustomerCode),
                BuyerName = Clean(bill.CustomerName),
                TaxCode = Clean(bill.CustomerTaxCode),
                Address = Clean(bill.CustomerAddress),
                Email = Clean(bill.CustomerEmail),
                Phone = Clean(bill.CustomerPhone)
            };
        }

        /// <summary>Trả thông báo lỗi đầu tiên, null nếu hợp lệ. Khách lẻ luôn hợp lệ.</summary>
        public static string Validate(EInvoiceBuyer b)
        {
            if (b == null || b.IsWalkIn)
                return null;
            string tax = Clean(b.TaxCode);
            if (tax != null)
            {
                if (!TaxCodePattern.IsMatch(tax))
                    return "Mã số thuế phải gồm 10 số, hoặc 10 số kèm \"-\" và 3 số (ví dụ 0123456789-001).";
                if (Clean(b.CompanyName) == null)
                    return "Có mã số thuế thì phải nhập Tên đơn vị.";
                if (Clean(b.Address) == null)
                    return "Có mã số thuế thì phải nhập Địa chỉ.";
            }
            else if (Clean(b.BuyerName) == null && Clean(b.CompanyName) == null)
            {
                return "Nhập tên người mua hoặc chọn Khách lẻ.";
            }
            string email = Clean(b.Email);
            if (email != null && !EmailPattern.IsMatch(email))
                return "Email không đúng dạng.";
            string cccd = Clean(b.CitizenId);
            if (cccd != null && !CitizenIdPattern.IsMatch(cccd))
                return "Căn cước công dân phải gồm 12 số (hoặc CMND 9 số).";
            return null;
        }

        /// <summary>Bỏ khoảng trắng hai đầu; chuỗi rỗng thành null.</summary>
        public static EInvoiceBuyer Normalize(EInvoiceBuyer b)
        {
            if (b == null || b.IsWalkIn)
                return new EInvoiceBuyer { IsWalkIn = true };
            return new EInvoiceBuyer
            {
                IsWalkIn = false,
                CustomerCode = Clean(b.CustomerCode),
                BuyerName = Clean(b.BuyerName),
                CompanyName = Clean(b.CompanyName),
                TaxCode = Clean(b.TaxCode),
                CitizenId = Clean(b.CitizenId),
                Address = Clean(b.Address),
                Email = Clean(b.Email),
                Phone = Clean(b.Phone),
                BudgetUnitCode = Clean(b.BudgetUnitCode)
            };
        }

        /// <summary>Tạo người mua mặc định trực tiếp từ hồ sơ khách hàng DKHACHHANG (cùng luật với DefaultFor theo bill).</summary>
        public static EInvoiceBuyer DefaultForCustomer(CustomerRow customer)
        {
            if (customer == null || string.IsNullOrEmpty(customer.Id))
                return new EInvoiceBuyer { IsWalkIn = true };
            return DefaultFor(new EInvoiceBillInfo
            {
                CustomerId = customer.Id,
                CustomerCode = customer.Code,
                CustomerName = customer.Name,
                CustomerTaxCode = customer.TaxCode,
                CustomerAddress = customer.Address,
                CustomerEmail = customer.Email,
                CustomerPhone = customer.Phone
            });
        }

        /// <summary>Mã hóa EInvoiceBuyer thành chuỗi gọn (dùng cho cột HDDT_TUDONG.NGUOIMUA). Trả null nếu b == null.</summary>
        public static string Encode(EInvoiceBuyer b)
        {
            if (b == null)
                return null;
            EInvoiceBuyer n = Normalize(b);
            var d = new Dictionary<string, string>(StringComparer.Ordinal)
            {
                { "walkin", n.IsWalkIn ? "1" : "0" }
            };
            if (!n.IsWalkIn)
            {
                PutIfNotEmpty(d, "code", n.CustomerCode);
                PutIfNotEmpty(d, "name", n.BuyerName);
                PutIfNotEmpty(d, "company", n.CompanyName);
                PutIfNotEmpty(d, "tax", n.TaxCode);
                PutIfNotEmpty(d, "cccd", n.CitizenId);
                PutIfNotEmpty(d, "address", n.Address);
                PutIfNotEmpty(d, "email", n.Email);
                PutIfNotEmpty(d, "phone", n.Phone);
                PutIfNotEmpty(d, "budget", n.BudgetUnitCode);
            }
            return EInvoiceSettingsCodec.Encode(d);
        }

        /// <summary>Giải mã chuỗi người mua lưu trong HDDT_TUDONG.NGUOIMUA; null/rỗng trả null (dùng DefaultFor theo bill).</summary>
        public static EInvoiceBuyer Decode(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
                return null;
            Dictionary<string, string> d = EInvoiceSettingsCodec.Decode(text);
            if (d.Count == 0)
                return null;
            string walkin;
            bool isWalkIn = !d.TryGetValue("walkin", out walkin) || walkin != "0";
            if (isWalkIn)
                return new EInvoiceBuyer { IsWalkIn = true };
            return Normalize(new EInvoiceBuyer
            {
                IsWalkIn = false,
                CustomerCode = GetValue(d, "code"),
                BuyerName = GetValue(d, "name"),
                CompanyName = GetValue(d, "company"),
                TaxCode = GetValue(d, "tax"),
                CitizenId = GetValue(d, "cccd"),
                Address = GetValue(d, "address"),
                Email = GetValue(d, "email"),
                Phone = GetValue(d, "phone"),
                BudgetUnitCode = GetValue(d, "budget")
            });
        }

        private static void PutIfNotEmpty(IDictionary<string, string> dict, string key, string value)
        {
            if (!string.IsNullOrEmpty(value))
                dict[key] = value;
        }

        private static string GetValue(IDictionary<string, string> dict, string key)
        {
            string v;
            return dict.TryGetValue(key, out v) && !string.IsNullOrEmpty(v) ? v : null;
        }

        private static string Clean(string s)
        {
            if (s == null)
                return null;
            s = s.Trim();
            return s.Length == 0 ? null : s;
        }
    }
}
