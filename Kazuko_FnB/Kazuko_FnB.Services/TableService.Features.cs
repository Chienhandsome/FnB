using System.Collections.Generic;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Services
{
    /// <summary>Ô nào hiện ở hộp thanh toán theo gói (docs/specs/ban-theo-goi/phan-a-cach-lam.md §4.3).</summary>
    public sealed partial class TableService
    {
        /// <summary>Không có phần Khuyến mại thì ô voucher chỉ còn khi quán còn voucher đã phát dùng được.</summary>
        public bool ShowsVoucher(IList<string> billIds)
        {
            return SystemConfig.CoThanhToanVoucher
                && (FeatureGate.Has(FeaturePart.KhuyenMai) || LoadAvailableVouchers(billIds).Count > 0);
        }

        /// <summary>Không có phần Thẻ trả trước thì ô thẻ chỉ còn khi quán còn thẻ có tiền.</summary>
        public bool ShowsPrepaidCard()
        {
            return SystemConfig.SuDungTheTraTruoc
                && (FeatureGate.Has(FeaturePart.TheTraTruoc) || PayRepo().AnyUsablePrepaidCard());
        }
    }
}
