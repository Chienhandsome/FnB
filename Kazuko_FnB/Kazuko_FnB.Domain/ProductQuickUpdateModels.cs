using System;
using System.Collections.Generic;

namespace Kazuko_FnB.Domain
{
    /// <summary>Các trường hỗ trợ cho chức năng Cập nhật nhanh mặt hàng từ Excel (docs/specs/cap-nhat-nhanh-va-dinh-luong.md §2).</summary>
    public enum ProductQuickUpdateField
    {
        Name = 0,
        Group = 1,
        Type = 2,
        Unit = 3,
        SellPrice = 4,
        BuyPrice = 5,
        BigUnit = 6,
        QuyDoi = 7,
        BigSellPrice = 8,
        TempLocked = 9,
        PriceByTime = 10,
        Note = 11,
        MinStock = 12,
        MaxStock = 13,
        Commission = 14,
        CostPrice = 15
    }

    public enum ProductQuickUpdateFieldKind
    {
        Key,
        Lookup,
        Money,
        Quantity,
        Bool,
        Text
    }

    /// <summary>Đặc tả một trường của Cập nhật nhanh mặt hàng, gắn tên cột DMATHANG cố định.</summary>
    public sealed class ProductQuickUpdateFieldSpec
    {
        public ProductQuickUpdateField Field { get; set; }
        public string DisplayName { get; set; }
        public string DbColumn { get; set; }
        public ProductQuickUpdateFieldKind Kind { get; set; }
        public bool RequiresViewBuyPrice { get; set; }
        public bool IsKey { get; set; }
    }

    /// <summary>Thông báo chuẩn cho Cập nhật nhanh mặt hàng từ Excel.</summary>
    public static class ProductQuickUpdateText
    {
        public const string DialogTitle = "Cập nhật nhanh mặt hàng từ Excel";
        public const string ViewBuyPriceFunctionName = "Xem giá nhập";

        public static string RequiredEmpty(string fieldName)
        {
            return "Trường '" + fieldName + "' không được phép trống!";
        }

        public static string DuplicateInGrid(string value)
        {
            return "Giá trị '" + value + "' bị trùng lặp trên lưới!";
        }

        public static string NotFound(string fieldLabel, string value)
        {
            return fieldLabel + " '" + value + "' không tồn tại trong hệ thống!";
        }

        public static string AmbiguousProduct(string name)
        {
            return "Tên mặt hàng '" + name + "' trùng nhiều mặt hàng trong hệ thống!";
        }

        public static string InvalidNumber(string fieldLabel, string raw)
        {
            return "Trường '" + fieldLabel + "' có giá trị '" + raw + "' không phải số hợp lệ!";
        }

        public static string NegativeNumber(string fieldLabel, string raw)
        {
            return "Trường '" + fieldLabel + "' có giá trị '" + raw + "' không được nhỏ hơn 0!";
        }

        public static string InvalidBool(string fieldLabel, string raw)
        {
            return "Trường '" + fieldLabel + "' có giá trị '" + raw + "' không hợp lệ (nhập Có/Không hoặc 1/0)!";
        }

        public static string AutoPriceFromRecipe(string fieldLabel, string productName)
        {
            return fieldLabel + " của mặt hàng '" + productName + "' được tính tự động từ định lượng, không thể sửa trực tiếp!";
        }

        public static string TypeNotAllowed(string typeName)
        {
            return "Không thể đổi loại mặt hàng sang '" + typeName + "' (chỉ được chọn loại hộp mặt hàng cho phép)!";
        }
    }

    /// <summary>
    /// Giá trị thuộc tính chung do người dùng tự tích chọn (mặc định KHÔNG tích mục nào — spec §2).
    /// Khóa chỉ tồn tại trong <see cref="CheckedValues"/> khi người dùng chủ động tích vào trường đó.
    /// </summary>
    public sealed class ProductQuickUpdateCommonValues
    {
        public Dictionary<ProductQuickUpdateField, object> CheckedValues { get; private set; }

        public ProductQuickUpdateCommonValues()
        {
            CheckedValues = new Dictionary<ProductQuickUpdateField, object>();
        }

        public void Set(ProductQuickUpdateField field, object value)
        {
            CheckedValues[field] = value;
        }

        public void Clear(ProductQuickUpdateField field)
        {
            CheckedValues.Remove(field);
        }

        public bool IsChecked(ProductQuickUpdateField field)
        {
            return CheckedValues.ContainsKey(field);
        }
    }

    /// <summary>Một dòng đang xem/kiểm tra trên lưới Cập nhật nhanh.</summary>
    public sealed class ProductQuickUpdateRow
    {
        public int RowIndex { get; set; }
        public string RawName { get; set; }
        public Dictionary<ProductQuickUpdateField, QuoteExcelCell> Cells { get; private set; }
        public string MatchedProductId { get; set; }
        public string MatchedProductName { get; set; }
        public Dictionary<ProductQuickUpdateField, object> ResolvedChanges { get; private set; }
        public bool RecalcSelfFromRecipe { get; set; }
        public bool RecalcParents { get; set; }
        public List<string> Errors { get; private set; }

        public bool HasError { get { return Errors.Count > 0; } }
        public string ErrorText { get { return string.Join("; ", Errors.ToArray()); } }

        public ProductQuickUpdateRow()
        {
            Cells = new Dictionary<ProductQuickUpdateField, QuoteExcelCell>();
            ResolvedChanges = new Dictionary<ProductQuickUpdateField, object>();
            Errors = new List<string>();
        }
    }

    /// <summary>Dữ liệu nền đọc từ DB để kiểm tra và đối khớp Cập nhật nhanh.</summary>
    public sealed class ProductQuickUpdateContext
    {
        public List<ProductRow> ActiveProducts { get; set; }
        public Dictionary<string, List<RecipeValidationLine>> RecipesByProductId { get; set; }
        public List<LookupItem> ActiveGroups { get; set; }
        public List<ProductTypeInfo> ActiveTypes { get; set; }
        public List<LookupItem> ActiveUnits { get; set; }

        public ProductQuickUpdateContext()
        {
            ActiveProducts = new List<ProductRow>();
            RecipesByProductId = new Dictionary<string, List<RecipeValidationLine>>(StringComparer.Ordinal);
            ActiveGroups = new List<LookupItem>();
            ActiveTypes = new List<ProductTypeInfo>();
            ActiveUnits = new List<LookupItem>();
        }
    }

    /// <summary>Lệnh cập nhật có chọn lọc đúng các cột cần đổi của một mặt hàng.</summary>
    public sealed class ProductQuickUpdateCommand
    {
        public string ProductId { get; set; }
        public string ProductName { get; set; }
        public Dictionary<ProductQuickUpdateField, object> Changes { get; set; }
        public List<string> ChangedFieldLabels { get; set; }
        public bool RecalcSelfFromRecipe { get; set; }
        public bool RecalcParents { get; set; }

        public ProductQuickUpdateCommand()
        {
            Changes = new Dictionary<ProductQuickUpdateField, object>();
            ChangedFieldLabels = new List<string>();
        }
    }

    /// <summary>Kết quả kiểm tra toàn lưới Cập nhật nhanh.</summary>
    public sealed class ProductQuickUpdateValidationResult
    {
        public List<ProductQuickUpdateRow> Rows { get; private set; }
        public int ErrorRowCount { get; set; }
        public int EffectiveUpdateRowCount { get; set; }
        public List<string> EffectiveFieldNames { get; private set; }

        public bool HasErrors { get { return ErrorRowCount > 0; } }

        public ProductQuickUpdateValidationResult()
        {
            Rows = new List<ProductQuickUpdateRow>();
            EffectiveFieldNames = new List<string>();
        }
    }

    /// <summary>Kết quả lưu Cập nhật nhanh.</summary>
    public sealed class ProductQuickUpdateSaveResult
    {
        public bool Ok { get; set; }
        public string ErrorMessage { get; set; }
        public int UpdatedCount { get; set; }
        public List<string> UpdatedFieldNames { get; set; }

        public ProductQuickUpdateSaveResult()
        {
            UpdatedFieldNames = new List<string>();
        }

        public static ProductQuickUpdateSaveResult Fail(string message)
        {
            return new ProductQuickUpdateSaveResult { Ok = false, ErrorMessage = message };
        }
    }
}
