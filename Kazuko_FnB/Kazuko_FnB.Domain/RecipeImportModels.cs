using System;
using System.Collections.Generic;

namespace Kazuko_FnB.Domain
{
    /// <summary>Thông báo chuẩn cho chức năng Import định lượng từ Excel (docs/specs/cap-nhat-nhanh-va-dinh-luong.md §1).</summary>
    public static class RecipeImportText
    {
        public const string PreviewTitle = "NHẬP ĐỊNH LƯỢNG TỪ EXCEL";
        public const string ConfirmSave = "Hệ thống sẽ xóa các định lượng cũ đi và cập nhật lại định lượng mới.\nBạn có muốn thực hiện không?";
        public const string SaveSuccess = "Đã cập nhật xong";

        public static string MissingColumn(string columnLabel)
        {
            return "Bạn chưa chọn cột " + columnLabel;
        }

        public static string InvalidQuantityNumber(string rawValue, string cellRef)
        {
            return "Giá trị (" + rawValue + ") cột số lượng ở ô [" + cellRef + "] phải là giá trị số.";
        }

        public static string NonPositiveQuantity(string rawValue, string cellRef)
        {
            return "Giá trị (" + rawValue + ") cột số lượng ở ô [" + cellRef + "] phải lớn hơn 0.";
        }

        public static string NotFound(string fieldLabel, string value)
        {
            return fieldLabel + ": '" + value + "' không tồn tại trong hệ thống";
        }

        public static string InvalidMaterialType(string materialName)
        {
            return "Nguyên liệu '" + materialName + "' cần có thuộc tính 'Mặt hàng pha chế' hoặc 'Nguyên liệu'.";
        }
    }

    /// <summary>Chỉ số cột Excel được gán cho 3 trường import định lượng (-1 = chưa chọn).</summary>
    public sealed class RecipeImportColumnMap
    {
        public int ProductColIndex { get; set; }
        public int MaterialColIndex { get; set; }
        public int QuantityColIndex { get; set; }

        public RecipeImportColumnMap()
        {
            ProductColIndex = -1;
            MaterialColIndex = -1;
            QuantityColIndex = -1;
        }
    }

    /// <summary>Thông tin mặt hàng đang hoạt động (STATUS = 30) phục vụ đối khớp import định lượng.</summary>
    public sealed class RecipeImportProductInfo
    {
        public string Id { get; set; }
        public string Code { get; set; }
        public string Name { get; set; }
        public string TypeId { get; set; }
        public string UnitName { get; set; }

        public string EffectiveTypeId
        {
            get { return string.IsNullOrEmpty(TypeId) ? ProductTypeIds.Dual : TypeId; }
        }
    }

    /// <summary>Một lỗi phát hiện ở một dòng trong tệp Excel import định lượng.</summary>
    public sealed class RecipeImportRowError
    {
        public int ExcelRowNumber { get; set; }
        public string Message { get; set; }
    }

    /// <summary>Một dòng định lượng hợp lệ sẵn sàng xem trước và ghi vào DDINHLUONG.</summary>
    public sealed class RecipeImportPreviewLine
    {
        public int ExcelRowNumber { get; set; }
        public string ProductId { get; set; }
        public string ProductCode { get; set; }
        public string ProductName { get; set; }
        public string MaterialId { get; set; }
        public string MaterialCode { get; set; }
        public string MaterialName { get; set; }
        public string MaterialUnitName { get; set; }
        public decimal Quantity { get; set; }
    }

    /// <summary>Nhóm các dòng định lượng thuộc cùng một mặt hàng.</summary>
    public sealed class RecipeImportProductGroup
    {
        public string ProductId { get; set; }
        public string ProductCode { get; set; }
        public string ProductName { get; set; }
        public List<RecipeImportPreviewLine> Lines { get; set; }

        public RecipeImportProductGroup()
        {
            Lines = new List<RecipeImportPreviewLine>();
        }
    }

    /// <summary>Kết quả đọc và kiểm tra tệp Excel import định lượng.</summary>
    public sealed class RecipeImportParseResult
    {
        public string MissingColumnError { get; set; }
        public int TotalDataRows { get; set; }
        public int SkippedEmptyRows { get; set; }
        public List<RecipeImportPreviewLine> Lines { get; set; }
        public List<RecipeImportRowError> Errors { get; set; }

        public bool HasErrors { get { return Errors.Count > 0; } }

        public RecipeImportParseResult()
        {
            Lines = new List<RecipeImportPreviewLine>();
            Errors = new List<RecipeImportRowError>();
        }
    }

    /// <summary>Kết quả ghi định lượng vào CSDL.</summary>
    public sealed class RecipeImportSaveResult
    {
        public bool Ok { get; set; }
        public string ErrorMessage { get; set; }
        public int UpdatedProductCount { get; set; }
        public int InsertedLineCount { get; set; }

        public static RecipeImportSaveResult Fail(string message)
        {
            return new RecipeImportSaveResult { Ok = false, ErrorMessage = message };
        }
    }
}
