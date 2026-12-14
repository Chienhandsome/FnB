using System;
using System.Collections.Generic;

namespace Kazuko_FnB.Domain
{
    /// <summary>Thông báo của hộp "Trả nợ theo phiếu" nhà cung cấp (docs/specs/tra-no-ncc-theo-phieu.md).</summary>
    public static class SupplierPayText
    {
        public const string NoOpenDocsMessage = "Nhà cung cấp hiện không có phiếu nhập nào còn nợ.";
        public const string SupplierNotFound = "Nhà cung cấp không còn tồn tại.";
        public const string DocNotFound = "Phiếu nhập không còn tồn tại hoặc không thuộc nhà cung cấp này.";
        public const string ReturnSourceRequired = "Mời bạn chọn: Trả cho phiếu nhập";
        public const string ReturnSourceInvalid = "Phiếu nhập được chọn không còn tồn tại hoặc không thuộc nhà cung cấp này.";

        public static string AmountOverTotalDebt(decimal totalDebt, decimal amount)
        {
            return string.Format(
                "Số tiền trả ({0}) vượt tổng nợ hiện tại của nhà cung cấp ({1}).",
                DebtConstants.FormatMoneyVi(amount), DebtConstants.FormatMoneyVi(totalDebt));
        }

        public static string AllocationExceedsDoc(string docNumber, decimal remaining, decimal requested)
        {
            return string.Format("Phiếu \"{0}\" chỉ còn nợ {1}, không thể trả {2}.",
                docNumber ?? "", DebtConstants.FormatMoneyVi(remaining), DebtConstants.FormatMoneyVi(requested));
        }

        public static string ReturnOverDocDebt(string docNumber, decimal remaining, decimal returned)
        {
            return string.Format(
                "Tiền trả hàng ({0}) vượt Còn nợ của phiếu nhập {1} ({2}). Phiếu vẫn được lưu; phần vượt làm giảm tổng nợ nhà cung cấp.",
                DebtConstants.FormatMoneyVi(returned), docNumber ?? "", DebtConstants.FormatMoneyVi(remaining));
        }
    }

    /// <summary>
    /// Một phiếu nhập (LOAI = 1) hoặc nợ đầu kỳ (LOAI = 98) của NCC trong hộp trả nợ theo phiếu.
    /// Còn nợ = Tổng cộng − Đã trả lúc nhập − Đã trả hàng (phiếu xuất trả gắn phiếu này) − Đã trả sau (phân bổ).
    /// </summary>
    public sealed class SupplierOpenDocRow
    {
        public string Id { get; set; }
        public string Number { get; set; }
        public DateTime Date { get; set; }
        public int Loai { get; set; }
        public string WarehouseName { get; set; }
        public decimal Total { get; set; }
        public decimal PaidOnEntry { get; set; }
        public decimal Returned { get; set; }
        public decimal AllocatedPaid { get; set; }

        public decimal Remaining
        {
            get { return Total - PaidOnEntry - Returned - AllocatedPaid; }
        }
    }

    /// <summary>Dữ liệu nạp cho hộp trả nợ theo phiếu.</summary>
    public sealed class SupplierPayData
    {
        public SupplierPayData()
        {
            Docs = new List<SupplierOpenDocRow>();
        }

        /// <summary>Các phiếu còn nợ (&gt; 0), cũ nhất trước.</summary>
        public List<SupplierOpenDocRow> Docs { get; set; }

        /// <summary>Σ (TONGCONG − TIENTHANHTOAN) phiếu xuất trả NCC chưa gắn phiếu nhập (dữ liệu cũ).</summary>
        public decimal UnlinkedReturns { get; set; }

        /// <summary>Tổng nợ hiện tại của NCC (công thức cong-no.md §2, không đổi).</summary>
        public decimal TotalDebt { get; set; }
    }

    /// <summary>Yêu cầu lưu một phiếu chi trả nợ NCC kèm các dòng phân bổ theo phiếu nhập.</summary>
    public sealed class SupplierPayRequest
    {
        public SupplierPayRequest()
        {
            Allocations = new List<DebtAllocationLine>();
        }

        public string SupplierId { get; set; }
        public string SupplierName { get; set; }
        public string SupplierAddress { get; set; }
        public string VoucherNumber { get; set; }
        public DateTime Date { get; set; }
        public string StoreId { get; set; }
        public string ReasonId { get; set; }
        public bool Transfer { get; set; }
        public string BankAccountId { get; set; }
        public string Description { get; set; }
        public string Note { get; set; }
        public List<DebtAllocationLine> Allocations { get; set; }

        /// <summary>Chuyển sang dạng yêu cầu thu nợ để dùng chung bộ kiểm đầu vào (số phiếu, cửa hàng, dòng phân bổ).</summary>
        public DebtCollectRequest ToCollectShape()
        {
            return new DebtCollectRequest
            {
                CustomerId = SupplierId,
                VoucherNumber = VoucherNumber,
                Date = Date,
                StoreId = StoreId,
                ReasonId = ReasonId,
                Transfer = Transfer,
                BankAccountId = BankAccountId,
                Description = Description,
                Note = Note,
                Allocations = Allocations
            };
        }
    }
}
