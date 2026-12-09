using System;

namespace Kazuko_FnB.Domain
{
    /// <summary>Trạng thái món trên màn hình bếp KDS (docs/specs/kds/nghiep-vu.md §4).</summary>
    public enum KdsItemStatus
    {
        Waiting = 0,
        Preparing = 1,
        Cooking = 2,
        Done = 3,
        Cancelled = 4
    }

    /// <summary>Nguồn gửi món lên KDS (docs/specs/kds/nghiep-vu.md §2).</summary>
    public enum KdsSource
    {
        Table = 0,
        AppFood = 1
    }

    /// <summary>Hằng số dùng chung cho luồng KDS.</summary>
    public static class KdsConstants
    {
        public const string AutoCleanupDevice = "tự dọn";
        public const int DefaultDoneRetentionMinutes = 30;
        public const int DefaultStaleHours = 12;
        public const int DefaultDeleteDays = 30;
        public const int DefaultUndoWindowSeconds = 10;
    }

    /// <summary>
    /// Một dòng món hiển thị trên màn hình bếp (bảng TR_KDS_MON trong DATA_TRAM.FDB).
    /// Xem docs/specs/kds/nghiep-vu.md §2.
    /// </summary>
    public sealed class KdsItem
    {
        public string Id { get; set; }
        public string StationId { get; set; }
        public KdsSource Source { get; set; }
        public string OrderId { get; set; }
        public string OrderCode { get; set; }
        public string LocationLabel { get; set; }
        public string ProductId { get; set; }
        public string ItemName { get; set; }
        public string UnitName { get; set; }
        public decimal Quantity { get; set; }
        public string Note { get; set; }
        public KdsItemStatus Status { get; set; }
        public decimal CancelledQuantity { get; set; }
        public bool CancelUnconfirmed { get; set; }
        public DateTime SentAt { get; set; }
        public DateTime UpdatedAt { get; set; }
        public string SentBy { get; set; }
        public string Device { get; set; }
        public long Version { get; set; }
    }

    /// <summary>Yêu cầu trừ hủy một mặt hàng từ dòng âm F10 (docs/specs/kds/nghiep-vu.md §5).</summary>
    public sealed class KdsCancelRequest
    {
        public string ProductId { get; set; }
        public string ItemName { get; set; }
        public string UnitName { get; set; }
        public string Note { get; set; }
        public decimal Quantity { get; set; }
    }

    /// <summary>Loại thay đổi áp xuống một dòng TR_KDS_MON khi xử lý hủy/giảm.</summary>
    public enum KdsCancelMutationKind
    {
        Delete = 0,
        ReduceQuantity = 1,
        MarkCancelPending = 2
    }

    /// <summary>Kế hoạch thay đổi một dòng TR_KDS_MON sau khi tính trừ hủy thuần trong bộ nhớ.</summary>
    public sealed class KdsCancelMutation
    {
        public string ItemId { get; set; }
        public KdsCancelMutationKind Kind { get; set; }
        public decimal NewQuantity { get; set; }
        public decimal NewCancelledQuantity { get; set; }
    }

    /// <summary>Yêu cầu chuyển một món chưa Xong sang hóa đơn/bàn khác (TableService.TransferItem).</summary>
    public sealed class KdsItemTransferRequest
    {
        public string ProductId { get; set; }
        public string ItemName { get; set; }
        public string UnitName { get; set; }
        public string Note { get; set; }
        public decimal Quantity { get; set; }
    }

    /// <summary>Kế hoạch chuyển/tách một dòng TR_KDS_MON sang hóa đơn đích khi chuyển món.</summary>
    public sealed class KdsItemTransferAction
    {
        public string ItemId { get; set; }
        public bool MoveWholeRow { get; set; }
        public decimal RemainingSourceQuantity { get; set; }
        public KdsItem SplitTargetItem { get; set; }
    }

    /// <summary>Kết quả một lượt dọn dẹp KDS theo docs/specs/kds/nghiep-vu.md §6.</summary>
    public sealed class KdsCleanupResult
    {
        public int AutoCompletedCount { get; set; }
        public int DeletedCount { get; set; }
        public long LatestVersion { get; set; }
    }
}
