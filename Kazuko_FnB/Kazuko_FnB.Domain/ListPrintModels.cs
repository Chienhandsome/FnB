using System.Collections.Generic;

namespace Kazuko_FnB.Domain
{
    /// <summary>Hằng số dùng chung cho chức năng "In danh sách" (docs/specs/in-danh-sach.md, in-dot-2.md §4).</summary>
    public static class ListPrintConstants
    {
        public const string DialogTitle = "Cấu hình trang in";
        public const string DialogSubtitle = "Thiết lập tiêu đề, mẫu in và các cột hiển thị";
        public const string PreviewTitle = "In danh sách";
        public const string ProductListDefaultTitle = "Mặt hàng";

        public const string Template80 = "Mẫu 80";
        public const string TemplateA4Landscape = "Mẫu A4 nằm ngang";
        public const string TemplateA4Portrait = "Mẫu A4 thẳng đứng";

        public static readonly string[] AllTemplateNames =
        {
            Template80,
            TemplateA4Landscape,
            TemplateA4Portrait
        };

        public const string DefaultTemplateName = TemplateA4Portrait;
        public const string RowNumberColumnHeader = "STT";
        public const string BooleanCheckedText = "x";

        public const string PlaceholderTitle = "[TIÊU ĐỀ BÁO CÁO]";
        public const string PlaceholderNote = "[Tham số báo cáo]";
        public const string TitleParamName = "__ListPrintTitle";
        public const string NoteParamName = "__ListPrintNote";

        public const string NoColumnSelectedMessage = "Vui lòng chọn ít nhất một cột hiển thị để in.";
        public const string NoPrintableColumnsMessage = "Lưới hiện không có cột hiển thị nào để in.";
        public const string TooManyNumericColumnsWarning =
            "Quá nhiều cột số cho khổ giấy này, hãy bỏ bớt cột hoặc chọn A4 nằm ngang.";
    }

    /// <summary>Mô tả một cột đang hiện trên lưới dùng cho hộp "Cấu hình trang in" và bộ dựng bảng.</summary>
    public sealed class ListPrintColumnSpec
    {
        public int GridColumnIndex { get; set; }
        public string ColumnName { get; set; }
        public string HeaderText { get; set; }
        public int GridWidth { get; set; }
        public string HorzAlign { get; set; }
        public bool IsBoolean { get; set; }
        public bool Selected { get; set; }

        public ListPrintColumnSpec()
        {
            ColumnName = "";
            HeaderText = "";
            HorzAlign = "Left";
            Selected = true;
        }
    }

    /// <summary>Kết quả người dùng cấu hình trong hộp "Cấu hình trang in".</summary>
    public sealed class ListPrintConfig
    {
        public string Title { get; set; }
        public string Note { get; set; }
        public string TemplateName { get; set; }
        public bool IncludeRowNumber { get; set; }
        public List<ListPrintColumnSpec> SelectedColumns { get; set; }

        public ListPrintConfig()
        {
            Title = "";
            Note = "";
            TemplateName = ListPrintConstants.DefaultTemplateName;
            IncludeRowNumber = true;
            SelectedColumns = new List<ListPrintColumnSpec>();
        }
    }
}
