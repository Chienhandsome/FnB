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

        private static string Clean(string s)
        {
            if (s == null)
                return null;
            s = s.Trim();
            return s.Length == 0 ? null : s;
        }
    }
}
