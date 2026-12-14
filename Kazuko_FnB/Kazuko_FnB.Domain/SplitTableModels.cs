using System;
using System.Collections.Generic;

namespace Kazuko_FnB.Domain
{
    /// <summary>Một dòng món chọn tách: ID dòng trên bill nguồn và số lượng tách.</summary>
    public sealed class SplitLinePick
    {
        public string LineId { get; set; }
        public decimal Quantity { get; set; }
    }

    /// <summary>Yêu cầu Tách bàn (docs/specs/tach-ban.md): chuyển nhiều dòng món sang bàn đích (trống hoặc có khách).</summary>
    public sealed class SplitTableRequest
    {
        public SplitTableRequest()
        {
            Lines = new List<SplitLinePick>();
        }

        public string SourceBillId { get; set; }
        public string SourceTableId { get; set; }
        public string TargetTableId { get; set; }
        public List<SplitLinePick> Lines { get; set; }
        public string ReducePassword { get; set; }
        public Action TestHookBeforeCommit { get; set; }
    }

    public static class SplitTableText
    {
        public const string NothingSelected = "Mời bạn chọn số lượng món cần tách.";
        public const string DepositBlocksSplitAll = "Bàn có tạm ứng, phải còn ít nhất một món ở bàn gốc.";
        public const string GroupBlocked = "Không thể tách bàn thuộc nhóm thanh toán chung.";
        public const string LineNotSplittable = "Có dòng món không tách được (dòng con combo, hàng tặng khuyến mại hoặc dòng trả đồ).";
        public const string ReasonComboChild = "Dòng con combo đi theo dòng combo chính.";
        public const string ReasonPromoGift = "Hàng tặng khuyến mại tính lại sau khi tách.";
        public const string ReasonNegative = "Dòng trả đồ không tách được.";

        public static string FixedDiscountExceeds(decimal discount, decimal remaining)
        {
            return string.Format(
                "Giảm giá hóa đơn {0} lớn hơn tiền hàng còn lại ở bàn gốc ({1}). Mời bạn sửa giảm giá hoặc tách ít món hơn.",
                DebtConstants.FormatMoneyVi(discount), DebtConstants.FormatMoneyVi(remaining < 0m ? 0m : remaining));
        }
    }
}
