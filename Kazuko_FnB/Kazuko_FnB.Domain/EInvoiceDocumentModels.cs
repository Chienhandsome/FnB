using System;
using System.Collections.Generic;
using System.Text;

namespace Kazuko_FnB.Domain
{
    /// <summary>Bill nguồn đọc từ DATA.FDB để lập HĐĐT (chỉ đọc).</summary>
    public sealed class EInvoiceBillInfo
    {
        public EInvoiceBillInfo()
        {
            Lines = new List<EInvoiceBillLine>();
        }

        public string Id { get; set; }
        public string BillNumber { get; set; }
        public DateTime Ngay { get; set; }
        public string StoreId { get; set; }
        public string TableName { get; set; }
        public int Loai { get; set; }
        public int Status { get; set; }
        public int PaidFlag { get; set; }
        public decimal TienGiamGia { get; set; }
        public decimal PhiDichVu { get; set; }
        public decimal TileThue { get; set; }
        public decimal TienThue { get; set; }
        public decimal TongCong { get; set; }
        public decimal TienMat { get; set; }
        public decimal ChuyenKhoan { get; set; }
        public decimal The { get; set; }
        public string CustomerId { get; set; }
        public string CustomerCode { get; set; }
        public string CustomerName { get; set; }
        public string CustomerTaxCode { get; set; }
        public string CustomerAddress { get; set; }
        public string CustomerEmail { get; set; }
        public string CustomerPhone { get; set; }
        public List<EInvoiceBillLine> Lines { get; private set; }
    }

    /// <summary>Dòng cha của bill (TDONHANGCHITIET bỏ XUATVATTU và dòng con combo).</summary>
    public sealed class EInvoiceBillLine
    {
        public string Code { get; set; }
        public string Name { get; set; }
        public string Unit { get; set; }
        /// <summary>SLXUAT - SLNHAP, như bill in.</summary>
        public decimal Quantity { get; set; }
        public decimal UnitPrice { get; set; }
        /// <summary>THANHTIEN (đã trừ giảm giá dòng).</summary>
        public decimal Amount { get; set; }
        /// <summary>ID nhóm mặt hàng (DMATHANG.DNHOMMATHANGID) để tra thuế suất theo nhóm.</summary>
        public string GroupId { get; set; }
        /// <summary>Tên nhóm mặt hàng (DNHOMMATHANG.NAME) để báo lỗi rõ khi thuế suất nhóm không hợp lệ.</summary>
        public string GroupName { get; set; }
        /// <summary>Thuế suất riêng theo nhóm đã phân giải kế thừa nhóm cha; null = nhóm chưa đặt thuế suất.</summary>
        public decimal? GroupTaxRate { get; set; }
    }

    /// <summary>Bill trong danh sách HĐĐT (chưa xuất hoặc đã xuất).</summary>
    public sealed class EInvoiceBillSummary
    {
        public string Id { get; set; }
        public string BillNumber { get; set; }
        public DateTime Ngay { get; set; }
        public string StoreId { get; set; }
        public string TableName { get; set; }
        public decimal TongCong { get; set; }
    }

    public sealed class EInvoiceListRow
    {
        public EInvoiceBillSummary Bill { get; set; }
        /// <summary>Dòng HĐĐT mới nhất của bill; null = chưa xuất.</summary>
        public EInvoiceRecord Record { get; set; }
        /// <summary>Dòng hàng đợi tự động (HDDT_TUDONG); null = bill không qua hàng đợi.</summary>
        public EInvoiceAutoItem AutoItem { get; set; }
        /// <summary>Bill đã hủy hoặc tổng tiền khác lúc xuất (nghiep-vu §6).</summary>
        public bool BillChanged { get; set; }
        /// <summary>Dòng thay thế: "Thay thế cho &lt;ký hiệu&gt; số &lt;số&gt;" (sửa đổi 1); rỗng với hóa đơn gốc.</summary>
        public string ReplacesText { get; set; }

        public EInvoiceStatus Status
        {
            get { return Record == null ? EInvoiceStatus.NotIssued : Record.Status; }
        }
    }

    /// <summary>Hóa đơn đã tính tiền, sẵn sàng gửi nhà cung cấp (nghiep-vu §5).</summary>
    public sealed class EInvoiceDocument
    {
        public EInvoiceDocument()
        {
            Lines = new List<EInvoiceLine>();
            Currency = "VND";
        }

        public string BillId { get; set; }
        public string BillNumber { get; set; }
        public string DedupKey { get; set; }
        public DateTime IssueDate { get; set; }
        public string StoreName { get; set; }
        public EInvoiceBuyer Buyer { get; set; }
        public EInvoicePaymentMethod PaymentMethod { get; set; }
        public string TaxCode { get; set; }
        /// <summary>true khi bill đã cộng thuế (TILETHUE &gt; 0); false = giá đã gồm thuế, thuế được tách ra.</summary>
        public bool TaxFromBill { get; set; }
        /// <summary>true khi hóa đơn có từ 2 mã thuế suất khác nhau trở lên trên các dòng (hddt-nhieu-thue-suat.md §6).</summary>
        public bool HasMultipleTaxRates { get; set; }
        public string Currency { get; set; }
        public List<EInvoiceLine> Lines { get; private set; }
        public decimal Subtotal { get; set; }
        public decimal TaxAmount { get; set; }
        public decimal Total { get; set; }
    }

    public sealed class EInvoiceLine
    {
        public int No { get; set; }
        public EInvoiceLineKind Kind { get; set; }
        public string Code { get; set; }
        public string Name { get; set; }
        public string Unit { get; set; }
        public decimal Quantity { get; set; }
        /// <summary>Đơn giá trước thuế (tối đa 4 số lẻ).</summary>
        public decimal UnitPrice { get; set; }
        public decimal AmountBeforeTax { get; set; }
        public string TaxCode { get; set; }
        public decimal TaxAmount { get; set; }
        public decimal AmountAfterTax { get; set; }
    }

    /// <summary>Ghi/đọc từ điển chuỗi thành một chuỗi (mỗi dòng "khóa=base64(UTF-8)"), dùng cho cột cấu hình của file HĐĐT.</summary>
    public static class EInvoiceSettingsCodec
    {
        public static string Encode(IDictionary<string, string> values)
        {
            if (values == null || values.Count == 0)
                return "";
            var sb = new StringBuilder();
            foreach (KeyValuePair<string, string> kv in values)
            {
                if (string.IsNullOrEmpty(kv.Key) || kv.Value == null)
                    continue;
                sb.Append(kv.Key).Append('=').Append(Convert.ToBase64String(Encoding.UTF8.GetBytes(kv.Value))).Append('\n');
            }
            return sb.ToString();
        }

        public static Dictionary<string, string> Decode(string text)
        {
            var d = new Dictionary<string, string>(StringComparer.Ordinal);
            if (string.IsNullOrEmpty(text))
                return d;
            foreach (string raw in text.Split('\n'))
            {
                int eq = raw.IndexOf('=');
                if (eq <= 0)
                    continue;
                try
                {
                    d[raw.Substring(0, eq)] = Encoding.UTF8.GetString(Convert.FromBase64String(raw.Substring(eq + 1).Trim()));
                }
                catch (FormatException)
                {
                    // Dòng hỏng thì bỏ qua, người dùng nhập lại ở màn cấu hình.
                }
            }
            return d;
        }
    }
}
