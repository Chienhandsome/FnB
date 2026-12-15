using System;
using System.Collections.Generic;

namespace Kazuko_FnB.Domain
{
    /// <summary>Trạng thái hóa đơn điện tử trong app (docs/specs/hoa-don-dien-tu/nghiep-vu.md §2). Giá trị lưu xuống file HĐĐT.</summary>
    public enum EInvoiceStatus
    {
        NotIssued = 0,
        Sending = 10,
        Unknown = 20,
        Created = 30,
        Succeeded = 40,
        Rejected = 50,
        Failed = 60,
        Abandoned = 70,
        /// <summary>Đã có hóa đơn thay thế Thành công (nghiep-vu §6.1, sửa đổi 1).</summary>
        Replaced = 80
    }

    public enum EInvoiceLineKind
    {
        Goods = 1,
        Promotion = 2,
        Discount = 3
    }

    public enum EInvoicePaymentMethod
    {
        Cash,
        Transfer,
        Mixed
    }

    public static class EInvoiceStatusText
    {
        public static string Of(EInvoiceStatus s)
        {
            switch (s)
            {
                case EInvoiceStatus.NotIssued: return "Chưa xuất";
                case EInvoiceStatus.Sending: return "Đang gửi";
                case EInvoiceStatus.Unknown: return "Chưa rõ";
                case EInvoiceStatus.Created: return "Đã tạo";
                case EInvoiceStatus.Succeeded: return "Thành công";
                case EInvoiceStatus.Rejected: return "Bị từ chối";
                case EInvoiceStatus.Failed: return "Lỗi";
                case EInvoiceStatus.Abandoned: return "Đã bỏ";
                case EInvoiceStatus.Replaced: return "Đã bị thay thế";
                default: return s.ToString();
            }
        }

        /// <summary>Trạng thái còn giữ bill (không được xuất bill đó lần nữa).</summary>
        public static bool HoldsBill(EInvoiceStatus s)
        {
            return s != EInvoiceStatus.Failed && s != EInvoiceStatus.Abandoned && s != EInvoiceStatus.NotIssued
                && s != EInvoiceStatus.Replaced;
        }

        public static string PaymentText(EInvoicePaymentMethod m)
        {
            switch (m)
            {
                case EInvoicePaymentMethod.Cash: return "Tiền mặt";
                case EInvoicePaymentMethod.Transfer: return "Chuyển khoản";
                default: return "Tiền mặt/Chuyển khoản";
            }
        }
    }

    /// <summary>Mã thuế suất: "0", "5", "8", "10", "KCT" (không chịu thuế), "KKKNT" (không kê khai nộp thuế).</summary>
    public static class EInvoiceTaxCodes
    {
        public const string NotSubject = "KCT";
        public const string NotDeclared = "KKKNT";

        public static readonly string[] All = { "0", "5", "8", "10", NotSubject, NotDeclared };

        public static bool IsValid(string code)
        {
            return Array.IndexOf(All, code) >= 0;
        }

        /// <summary>Phần trăm thuế; KCT, KKKNT = 0.</summary>
        public static decimal Percent(string code)
        {
            switch (code)
            {
                case "5": return 5m;
                case "8": return 8m;
                case "10": return 10m;
                default: return 0m;
            }
        }

        public static string Text(string code)
        {
            switch (code)
            {
                case NotSubject: return "Không chịu thuế";
                case NotDeclared: return "Không kê khai nộp thuế";
                default: return (code ?? "") + "%";
            }
        }

        /// <summary>Mã cho TILETHUE của bill; null nếu không phải 0/5/8/10.</summary>
        public static string FromBillRate(decimal rate)
        {
            if (rate == 0m) return "0";
            if (rate == 5m) return "5";
            if (rate == 8m) return "8";
            if (rate == 10m) return "10";
            return null;
        }
    }

    /// <summary>Chế độ phát hành HĐĐT của một cửa hàng (docs/specs/hddt-tu-dong/nghiep-vu.md §1).</summary>
    public enum EInvoiceIssueMode
    {
        Manual = 0,
        Auto = 1
    }

    /// <summary>5 mức trạng thái kết nối HĐĐT trên danh sách cửa hàng (docs/specs/hddt-appfood-kzpos §2.1).</summary>
    public enum EInvoiceConfigState
    {
        Pending = 0,
        SavedUntested = 1,
        TestedNotActive = 2,
        Active = 3,
        TestError = 4
    }

    /// <summary>Trạng thái một bill trong hàng đợi tự động HDDT_TUDONG (docs/specs/hddt-tu-dong/nghiep-vu.md §5).</summary>
    public enum EInvoiceAutoState
    {
        Waiting = 0,
        Done = 1,
        NeedsManual = 2
    }

    /// <summary>Nguồn đưa bill vào hàng đợi HDDT_TUDONG (docs/specs/hddt-appfood-kzpos §2.5).</summary>
    public enum EInvoiceAutoSource
    {
        /// <summary>Hàng đợi tự động theo chế độ Tự động của cửa hàng (mặc định, kể cả dòng cũ NGUON NULL).</summary>
        Auto = 0,
        /// <summary>Thu ngân bật nút "Xuất HĐĐT" trong hộp Thanh toán (xử lý cả khi cửa hàng đang ở Thủ công).</summary>
        PaymentDialog = 1
    }

    /// <summary>Kết nối HĐĐT của một cửa hàng (bảng HDDT_KETNOI). Settings giữ cả ô bí mật ở dạng chữ thường trong bộ nhớ.</summary>
    public sealed class EInvoiceConnection
    {
        public EInvoiceConnection()
        {
            Settings = new Dictionary<string, string>(StringComparer.Ordinal);
            DefaultTaxCode = "8";
        }

        public string Id { get; set; }
        /// <summary>DCUAHANG.ID; rỗng = dùng chung khi không chia cửa hàng.</summary>
        public string StoreId { get; set; }
        public string ProviderCode { get; set; }
        public Dictionary<string, string> Settings { get; private set; }
        public string SymbolId { get; set; }
        public string Symbol { get; set; }
        public string TemplateCode { get; set; }
        public string DefaultTaxCode { get; set; }
        public bool IsActive { get; set; }
        public EInvoiceIssueMode Mode { get; set; }
        public DateTime? AutoSince { get; set; }
        public DateTime? LastTestAt { get; set; }
        /// <summary>null = chưa kiểm, true = thành công, false = lỗi.</summary>
        public bool? LastTestOk { get; set; }
        public string LastTestMessage { get; set; }
        /// <summary>Băm SHA-256 thông tin kết nối tại lần kiểm tra gần nhất.</summary>
        public string TestedHash { get; set; }
        public string ModifiedBy { get; set; }
        public DateTime? ModifiedAt { get; set; }

        public string Get(string key)
        {
            string v;
            return key != null && Settings.TryGetValue(key, out v) ? v : null;
        }
    }

    /// <summary>Một dòng trong bảng hàng đợi tự động HDDT_TUDONG (một dòng mỗi bill).</summary>
    public sealed class EInvoiceAutoItem
    {
        public string BillId { get; set; }
        public string StoreId { get; set; }
        public EInvoiceAutoState State { get; set; }
        public int Attempts { get; set; }
        public DateTime? NextRetryAt { get; set; }
        public string RecordId { get; set; }
        public string Reason { get; set; }
        /// <summary>Bước vừa gọi: Issue / CheckAgain / SendPending (để phân biệt Lỗi từ Issue và Lỗi từ CheckAgain).</summary>
        public string LastStep { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? ModifiedAt { get; set; }
        /// <summary>Nguồn đưa vào hàng đợi (0 = tự động, 1 = từ hộp Thanh toán).</summary>
        public EInvoiceAutoSource Source { get; set; }
        /// <summary>Chuỗi thông tin người mua đã chọn từ hộp Thanh toán (mã hóa ở lớp Services); null = dùng mặc định theo bill.</summary>
        public string BuyerData { get; set; }
    }

    public sealed class EInvoiceBuyer
    {
        public bool IsWalkIn { get; set; }
        public string CustomerCode { get; set; }
        public string BuyerName { get; set; }
        public string CompanyName { get; set; }
        public string TaxCode { get; set; }
        public string CitizenId { get; set; }
        public string Address { get; set; }
        public string Email { get; set; }
        public string Phone { get; set; }
        public string BudgetUnitCode { get; set; }

        public string DisplayName
        {
            get
            {
                if (IsWalkIn) return "Khách lẻ";
                if (!string.IsNullOrWhiteSpace(CompanyName)) return CompanyName;
                return string.IsNullOrWhiteSpace(BuyerName) ? "Khách lẻ" : BuyerName;
            }
        }
    }

    /// <summary>Một lần xuất HĐĐT cho một bill (bảng HDDT_HOADON).</summary>
    public sealed class EInvoiceRecord
    {
        public EInvoiceRecord()
        {
            Buyer = new EInvoiceBuyer { IsWalkIn = true };
        }

        public string Id { get; set; }
        public string BillId { get; set; }
        public string BillNumber { get; set; }
        public DateTime BillDate { get; set; }
        public string StoreId { get; set; }
        public string ProviderCode { get; set; }
        public string DedupKey { get; set; }
        public int Attempt { get; set; }
        public string ProviderInvoiceId { get; set; }
        public string Symbol { get; set; }
        public string TemplateCode { get; set; }
        public string InvoiceNumber { get; set; }
        public string TaxAuthorityCode { get; set; }
        public string LookupCode { get; set; }
        public EInvoiceStatus Status { get; set; }
        public string ProviderStatus { get; set; }
        public decimal Subtotal { get; set; }
        public decimal TaxAmount { get; set; }
        public decimal Total { get; set; }
        public string TaxCode { get; set; }
        public EInvoiceBuyer Buyer { get; set; }
        public string LastError { get; set; }
        public int SendCount { get; set; }
        public string AbandonReason { get; set; }
        public string CreatedBy { get; set; }
        public DateTime CreatedAt { get; set; }
        public string ModifiedBy { get; set; }
        public DateTime? ModifiedAt { get; set; }
        /// <summary>ID dòng bị thay thế; null = hóa đơn gốc (sửa đổi 1).</summary>
        public string ReplacesId { get; set; }
        public string ReplaceReason { get; set; }

        public bool IsReplacement
        {
            get { return !string.IsNullOrEmpty(ReplacesId); }
        }

        /// <summary>
        /// Dòng đang giữ bill (nghiep-vu §1): khác Lỗi/Đã bỏ/Đã bị thay thế; dòng thay thế chỉ giữ bill khi đã Thành công.
        /// </summary>
        public bool HoldsBill
        {
            get { return EInvoiceStatusText.HoldsBill(Status) && (!IsReplacement || Status == EInvoiceStatus.Succeeded); }
        }

        /// <summary>Dòng thay thế còn chạy (chặn lập thay thế thứ hai cho cùng dòng gốc).</summary>
        public bool ReplacementActive
        {
            get { return IsReplacement && Status != EInvoiceStatus.Failed && Status != EInvoiceStatus.Abandoned; }
        }

        /// <summary>Dòng thay thế chưa xong (Đang gửi/Chưa rõ/Đã tạo/Bị từ chối): chưa giữ bill, cũng chưa bị thay thế tiếp.</summary>
        public bool ReplacementPending
        {
            get { return ReplacementActive && Status != EInvoiceStatus.Succeeded && Status != EInvoiceStatus.Replaced; }
        }
    }

    public sealed class EInvoiceLogEntry
    {
        public string Id { get; set; }
        public string RecordId { get; set; }
        public DateTime Time { get; set; }
        public string Operation { get; set; }
        public int HttpStatus { get; set; }
        public string Result { get; set; }
        public string Message { get; set; }
    }
}
