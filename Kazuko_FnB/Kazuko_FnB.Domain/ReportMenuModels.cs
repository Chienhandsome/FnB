using System;
using System.Collections.Generic;
using System.Globalization;

namespace Kazuko_FnB.Domain
{
    /// <summary>Hằng số nền menu Báo cáo đọc từ bảng SREPORT / SREPORTROLE (đợt B0).</summary>
    public static class ReportMenuConstants
    {
        public const int ActiveStatus = 30;
        public const int ReportItemType = 0;
        public const int FolderItemType = 1;
        public const int ReportRoleAllowedMode = 30;
        /// <summary>SREPORT.THUONGDUNG = 30: báo cáo nằm trong tab con "Thường dùng".</summary>
        public const int FavoriteFlag = 30;

        /// <summary>Tiền tố SREPORT.ID của Báo cáo kết quả kinh doanh (mở BusinessResultView).</summary>
        public const string BusinessResultReportIdPrefix = "9c30f012";

        /// <summary>Tiền tố SREPORT.ID của Chi tiết hoạt động trong ngày (mở DailyActivityView).</summary>
        public const string DailyActivityReportIdPrefix = "5b986bf4";

        public const string NotImplementedMessage = "Báo cáo này chưa làm";

        /// <summary>Thứ tự cố định 8 nhóm gốc theo app gốc (CHỜ-2 / Q8).</summary>
        public static readonly string[] RootGroupOrder =
        {
            "BÁO CÁO QUỸ",
            "BÁO CÁO DANH MỤC",
            "BÁO CÁO BÁN HÀNG",
            "BÁO CÁO ĐẶT HÀNG",
            "BÁO CÁO KHO HÀNG",
            "BÁO CÁO CÔNG NỢ",
            "BÁO CÁO QUẢN TRỊ",
            "BÁO CÁO BIỂU ĐỒ"
        };

        private static readonly StringComparer ViIgnoreCase =
            StringComparer.Create(new CultureInfo("vi-VN"), true);

        public static int RootGroupRank(string groupName)
        {
            string trimmed = (groupName ?? "").Trim();
            for (int i = 0; i < RootGroupOrder.Length; i++)
            {
                if (ViIgnoreCase.Equals(trimmed, RootGroupOrder[i]))
                    return i;
            }
            return int.MaxValue;
        }

        public static bool IsBusinessResultReport(string reportId)
        {
            return !string.IsNullOrEmpty(reportId)
                && reportId.Trim().StartsWith(BusinessResultReportIdPrefix, StringComparison.OrdinalIgnoreCase);
        }

        public static bool IsDailyActivityReport(string reportId)
        {
            return !string.IsNullOrEmpty(reportId)
                && reportId.Trim().StartsWith(DailyActivityReportIdPrefix, StringComparison.OrdinalIgnoreCase);
        }
    }

    /// <summary>Một nút trong cây menu Báo cáo đọc từ bảng SREPORT (chỉ đọc).</summary>
    public sealed class ReportMenuNode
    {
        public ReportMenuNode()
        {
            Children = new List<ReportMenuNode>();
        }

        public string Id { get; set; }
        /// <summary>Tên đúng như cột SREPORT.NAME trong DB (giữ chữ hoa toàn bộ theo Q8).</summary>
        public string Name { get; set; }
        public string ParentId { get; set; }
        public string SortOrder { get; set; }
        /// <summary>SREPORT.ITEMTYPE: 0 = báo cáo lá, 1 = nhóm/thư mục.</summary>
        public int ItemType { get; set; }
        public List<ReportMenuNode> Children { get; private set; }

        public bool IsFolder
        {
            get { return ItemType == ReportMenuConstants.FolderItemType || Children.Count > 0; }
        }
    }
}
