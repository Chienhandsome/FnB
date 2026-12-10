using System;
using System.Collections.Generic;

namespace Kazuko_FnB.Domain
{
    /// <summary>
    /// 19 mục xóa dữ liệu theo đúng thứ tự của spec docs/specs/xoa-du-lieu.md (§1, §6, §7).
    /// </summary>
    public enum DataWipeTarget
    {
        LoyaltyPoints = 0,
        Quotes = 1,
        RestaurantBills = 2,
        PurchaseReceipts = 3,
        StockExports = 4,
        StockTransfers = 5,
        StockTakes = 6,
        Bookings = 7,
        ActivityLogs = 8,
        TempOrders = 9,
        RepairNotices = 10,
        IncomeVouchers = 11,
        ExpenseVouchers = 12,
        DebtReceiptVouchers = 13,
        KitchenPrintCounters = 14,
        RewardPenalties = 15,
        Payrolls = 16,
        CancelledBills = 17,
        InvoiceNumbers = 18
    }

    /// <summary>Thông tin hiển thị của một mục xóa dữ liệu.</summary>
    public sealed class DataWipeTargetInfo
    {
        public DataWipeTarget Target { get; private set; }
        public string Label { get; private set; }
        public string ShortLabel { get; private set; }

        public DataWipeTargetInfo(DataWipeTarget target, string label, string shortLabel)
        {
            Target = target;
            Label = label ?? "";
            ShortLabel = shortLabel ?? label ?? "";
        }
    }

    /// <summary>Hằng tên và danh mục 19 mục xóa dữ liệu (Quản trị &gt; Xóa dữ liệu).</summary>
    public static class DataWipeCatalog
    {
        public const string FunctionName = "Xóa dữ liệu";
        public const string DialogTitle = "XÓA DỮ LIỆU";
        public const string MenuId = "admin.wipe";

        /// <summary>Đủ 19 mục theo đúng thứ tự trong spec.</summary>
        public static readonly DataWipeTargetInfo[] OrderedTargets =
        {
            new DataWipeTargetInfo(DataWipeTarget.LoyaltyPoints, "Dữ liệu tăng giảm điểm", "Tăng giảm điểm"),
            new DataWipeTargetInfo(DataWipeTarget.Quotes, "Dữ liệu báo giá", "Báo giá"),
            new DataWipeTargetInfo(DataWipeTarget.RestaurantBills, "Danh sách hóa đơn nhà hàng", "Hóa đơn nhà hàng"),
            new DataWipeTargetInfo(DataWipeTarget.PurchaseReceipts, "Danh sách phiếu nhập kho", "Phiếu nhập kho"),
            new DataWipeTargetInfo(DataWipeTarget.StockExports, "Danh sách phiếu xuất kho", "Phiếu xuất kho"),
            new DataWipeTargetInfo(DataWipeTarget.StockTransfers, "Danh sách phiếu chuyển kho", "Phiếu chuyển kho"),
            new DataWipeTargetInfo(DataWipeTarget.StockTakes, "Danh sách phiếu kiểm kê", "Phiếu kiểm kê"),
            new DataWipeTargetInfo(DataWipeTarget.Bookings, "Dữ liệu đặt hàng", "Đặt hàng"),
            new DataWipeTargetInfo(DataWipeTarget.ActivityLogs, "Dữ liệu lưu vết", "Lưu vết"),
            new DataWipeTargetInfo(DataWipeTarget.TempOrders, "Dữ liệu lưu tạm", "Lưu tạm"),
            new DataWipeTargetInfo(DataWipeTarget.RepairNotices, "Dữ liệu sửa chữa", "Sửa chữa"),
            new DataWipeTargetInfo(DataWipeTarget.IncomeVouchers, "Danh sách phiếu thu", "Phiếu thu"),
            new DataWipeTargetInfo(DataWipeTarget.ExpenseVouchers, "Danh sách phiếu chi", "Phiếu chi"),
            new DataWipeTargetInfo(DataWipeTarget.DebtReceiptVouchers, "Danh sách phiếu thu công nợ", "Phiếu thu công nợ"),
            new DataWipeTargetInfo(DataWipeTarget.KitchenPrintCounters, "Dữ liệu số in chế biến", "Số in chế biến"),
            new DataWipeTargetInfo(DataWipeTarget.RewardPenalties, "Dữ liệu thưởng phạt", "Thưởng phạt"),
            new DataWipeTargetInfo(DataWipeTarget.Payrolls, "Dữ liệu bảng lương", "Bảng lương"),
            new DataWipeTargetInfo(DataWipeTarget.CancelledBills, "Dữ liệu đơn hàng hủy", "Đơn hàng hủy"),
            new DataWipeTargetInfo(DataWipeTarget.InvoiceNumbers, "Dữ liệu số hóa đơn", "Số hóa đơn")
        };

        public static DataWipeTargetInfo Find(DataWipeTarget target)
        {
            for (int i = 0; i < OrderedTargets.Length; i++)
            {
                if (OrderedTargets[i].Target == target)
                    return OrderedTargets[i];
            }
            return null;
        }

        public static string LabelOf(DataWipeTarget target)
        {
            DataWipeTargetInfo info = Find(target);
            return info != null ? info.Label : target.ToString();
        }

        public static string ShortLabelOf(DataWipeTarget target)
        {
            DataWipeTargetInfo info = Find(target);
            return info != null ? info.ShortLabel : target.ToString();
        }
    }

    /// <summary>Đầu vào cho thao tác đếm xem trước và thực thi xóa dữ liệu.</summary>
    public sealed class DataWipeRequest
    {
        public DateTime? CutoffDate { get; set; }
        public bool DeleteAll { get; set; }
        public bool BackupBeforeWipe { get; set; }
        public string Password { get; set; }
        /// <summary>Tùy chọn đường dẫn tệp sao lưu .gbk; để trống sẽ tự lưu trong thư mục sao lưu cấu hình.</summary>
        public string BackupFilePath { get; set; }
        public List<DataWipeTarget> Targets { get; set; }

        public DataWipeRequest()
        {
            BackupBeforeWipe = true;
            Targets = new List<DataWipeTarget>();
        }
    }

    /// <summary>Số bản ghi dự kiến hoặc đã xóa của một mục.</summary>
    public sealed class DataWipeItemCount
    {
        public DataWipeTarget Target { get; set; }
        public string Label { get; set; }
        public int ParentCount { get; set; }
        public int ChildCount { get; set; }

        public int TotalCount
        {
            get { return ParentCount + ChildCount; }
        }
    }

    /// <summary>Kết quả kiểm quyền, mật khẩu và đếm số bản ghi từng mục trước khi xác nhận xóa.</summary>
    public sealed class DataWipePreviewResult
    {
        public bool Ok { get; set; }
        public string ErrorMessage { get; set; }
        public bool IsUnauthorized { get; set; }
        public bool IsWrongPassword { get; set; }
        public List<DataWipeItemCount> Counts { get; set; }
        public int TotalParentRows { get; set; }
        public int TotalChildRows { get; set; }

        public int TotalRows
        {
            get { return TotalParentRows + TotalChildRows; }
        }

        public DataWipePreviewResult()
        {
            Counts = new List<DataWipeItemCount>();
        }
    }

    /// <summary>Kết quả thực thi sao lưu + xóa dữ liệu trong một transaction + ghi lưu vết.</summary>
    public sealed class DataWipeResult
    {
        public bool Ok { get; set; }
        public string Message { get; set; }
        public string BackupFilePath { get; set; }
        public bool IsUnauthorized { get; set; }
        public bool IsWrongPassword { get; set; }
        public bool BackupFailed { get; set; }
        public List<DataWipeItemCount> DeletedCounts { get; set; }
        public int TotalParentDeleted { get; set; }
        public int TotalChildDeleted { get; set; }

        public int TotalDeleted
        {
            get { return TotalParentDeleted + TotalChildDeleted; }
        }

        public DataWipeResult()
        {
            DeletedCounts = new List<DataWipeItemCount>();
        }
    }
}
