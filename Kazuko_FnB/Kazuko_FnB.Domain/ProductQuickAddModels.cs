using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Kazuko_FnB.Domain
{
    /// <summary>Các trường hỗ trợ nhập nhanh mặt hàng từ Excel (docs/specs/nhap-excel.md §3.1, bỏ Ảnh).</summary>
    public enum ProductExcelField
    {
        Note,
        Name,
        GroupName,
        SellPrice,
        UnitName,
        BuyPrice,
        MinStock,
        MaxStock,
        Commission,
        CostPrice,
        BigUnitName,
        QuyDoi,
        BigSellPrice,
        ConsignmentName,
        DefaultDiscountRate,
        DefaultDiscountAmount,
        TempLocked,
        TypeName,
        PriceByTime,
        Code
    }

    public enum ProductExcelDataKind
    {
        Text,
        Decimal,
        Bool,
        LookupGroup,
        LookupUnit,
        LookupType,
        LookupConsignment
    }

    /// <summary>Mô tả một cột nhập Excel của Danh mục mặt hàng.</summary>
    public sealed class ProductExcelFieldSpec
    {
        public ProductExcelField Field { get; set; }
        public string Header { get; set; }
        public ProductExcelDataKind Kind { get; set; }
        /// <summary>True với Giá nhập / Giá vốn: bị ẩn khỏi mẫu, lưới, ghép cột và không ghi khi thiếu quyền "Xem giá nhập".</summary>
        public bool RequiresViewCostPrice { get; set; }
        /// <summary>True với Mã hàng: chỉ dùng khi cấu hình SuDungMaHang = 30.</summary>
        public bool OnlyWhenUseCode { get; set; }
        /// <summary>True với ĐVT chẵn / Quy đổi / Giá bán chẵn: chỉ dùng khi cấu hình SuDung2DonViTinh = 30.</summary>
        public bool OnlyWhenTwoUnits { get; set; }
        /// <summary>Cho phép đọc dấu phẩy ngăn nghìn (15,000) khi phân tích số bằng QuoteExcelImporter.TryParseExcelNumber.</summary>
        public bool AllowThousandsGrouping { get; set; }
        public int MaxLength { get; set; }
        public bool DefaultVisible { get; set; }
    }

    /// <summary>Khung "Các thuộc tính chung": áp dụng cho các dòng để trống trường tương ứng trong file.</summary>
    public sealed class ProductQuickAddCommonValues
    {
        public bool UseGroup { get; set; }
        public string GroupId { get; set; }
        public string GroupName { get; set; }

        public bool UseType { get; set; }
        public string TypeId { get; set; }
        public string TypeName { get; set; }

        public bool UseUnit { get; set; }
        public string UnitId { get; set; }
        public string UnitName { get; set; }

        public bool UseBigUnit { get; set; }
        public string BigUnitId { get; set; }
        public string BigUnitName { get; set; }

        public bool UseQuyDoi { get; set; }
        public decimal QuyDoi { get; set; }

        public bool UseSellPrice { get; set; }
        public decimal SellPrice { get; set; }

        public bool UseBuyPrice { get; set; }
        public decimal BuyPrice { get; set; }

        public bool UseBigSellPrice { get; set; }
        public decimal BigSellPrice { get; set; }

        public bool UseConsignment { get; set; }
        public string ConsignmentId { get; set; }
        public string ConsignmentName { get; set; }

        public bool UseTempLocked { get; set; }
        public bool TempLocked { get; set; }

        public bool UsePriceByTime { get; set; }
        public bool PriceByTime { get; set; }
    }

    /// <summary>Bản chụp dữ liệu tra cứu hiện có trong CSDL để kiểm tra trước khi ghi.</summary>
    public sealed class ProductQuickAddLookupSnapshot
    {
        /// <summary>Tên mặt hàng đã chuẩn hóa (cắt khoảng trắng, so không phân biệt hoa/thường, GIỮ dấu tiếng Việt).</summary>
        public HashSet<string> ExistingProductNames { get; set; }
        public HashSet<string> ExistingProductCodes { get; set; }
        public List<ProductGroupRow> ActiveGroups { get; set; }
        public List<LookupItem> ActiveUnits { get; set; }
        public List<ProductTypeInfo> ActiveTypes { get; set; }
        public List<LookupItem> ActiveConsignments { get; set; }

        public ProductQuickAddLookupSnapshot()
        {
            ExistingProductNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            ExistingProductCodes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            ActiveGroups = new List<ProductGroupRow>();
            ActiveUnits = new List<LookupItem>();
            ActiveTypes = new List<ProductTypeInfo>();
            ActiveConsignments = new List<LookupItem>();
        }
    }

    /// <summary>Một dòng sau khi đọc từ Excel + ghép thuộc tính chung + kiểm tra hợp lệ.</summary>
    public sealed class ProductQuickAddParsedRow
    {
        public int RowIndex { get; set; }
        public Dictionary<ProductExcelField, string> DisplayValues { get; set; }
        public ProductRow Product { get; set; }
        public string ResolvedGroupName { get; set; }
        public bool NeedsNewGroup { get; set; }
        public string ResolvedUnitName { get; set; }
        public bool NeedsNewUnit { get; set; }
        public string ResolvedBigUnitName { get; set; }
        public bool NeedsNewBigUnit { get; set; }
        public List<string> Errors { get; set; }

        public ProductQuickAddParsedRow()
        {
            DisplayValues = new Dictionary<ProductExcelField, string>();
            Errors = new List<string>();
        }

        public bool HasError
        {
            get { return Errors.Count > 0; }
        }

        public string ErrorSummary
        {
            get { return Errors.Count == 0 ? "" : string.Join("; ", Errors.ToArray()); }
        }
    }

    /// <summary>Kết quả kiểm tra toàn bộ các dòng chuẩn bị nhập nhanh mặt hàng.</summary>
    public sealed class ProductQuickAddValidationResult
    {
        public List<ProductQuickAddParsedRow> Rows { get; set; }
        public List<string> NewGroupNames { get; set; }
        public List<string> NewUnitNames { get; set; }
        public List<string> AllErrors { get; set; }
        public int ErrorRowCount { get; set; }

        public ProductQuickAddValidationResult()
        {
            Rows = new List<ProductQuickAddParsedRow>();
            NewGroupNames = new List<string>();
            NewUnitNames = new List<string>();
            AllErrors = new List<string>();
        }

        public bool HasErrors
        {
            get { return ErrorRowCount > 0; }
        }

        public string FirstErrorMessage
        {
            get { return AllErrors.Count > 0 ? AllErrors[0] : null; }
        }
    }

    /// <summary>Một mục truyền xuống tầng Data để ghi trong một transaction cùng nhóm/đơn vị mới.</summary>
    public sealed class ProductQuickAddBatchItem
    {
        public ProductRow Product { get; set; }
        public string GroupName { get; set; }
        public string UnitName { get; set; }
        public string BigUnitName { get; set; }
    }

    /// <summary>Kết quả ghi hàng loạt nhóm mới, đơn vị mới và mặt hàng trong một giao dịch.</summary>
    public sealed class ProductQuickAddSaveResult
    {
        public bool Ok { get; set; }
        public string ErrorMessage { get; set; }
        public List<string> SavedProductIds { get; set; }
        public List<string> CreatedGroupIds { get; set; }
        public List<string> CreatedUnitIds { get; set; }

        public ProductQuickAddSaveResult()
        {
            SavedProductIds = new List<string>();
            CreatedGroupIds = new List<string>();
            CreatedUnitIds = new List<string>();
        }
    }

    /// <summary>Chuỗi thông báo chuẩn cho Thêm nhanh mặt hàng từ Excel.</summary>
    public static class ProductQuickAddText
    {
        public const int MaxTextLength = 255;

        public const string NameEmpty = "Trường 'Tên mặt hàng' không được phép trống!";
        public const string TypeEmpty = "Trường 'Loại mặt hàng' không được phép trống!";
        public const string NoData = "Chưa có dữ liệu mặt hàng để lưu.";
        public const string NoPermission = "Bạn không có quyền thêm mặt hàng.";

        public static string NameExists(string name)
        {
            return string.Format("Mặt hàng '{0}' đã tồn tại trong hệ thống!", name ?? "");
        }

        public static string NameDuplicateInFile(string name)
        {
            return string.Format("Mặt hàng '{0}' bị trùng trong danh sách nhập!", name ?? "");
        }

        public static string TypeNotFound(string name)
        {
            return string.Format("Loại mặt hàng '{0}' không tồn tại trong hệ thống!", name ?? "");
        }

        public static string ConsignmentNotFound(string name)
        {
            return string.Format("Đối tác ký gửi '{0}' không tồn tại trong hệ thống!", name ?? "");
        }

        public static string InvalidNumber(string raw, string columnHeader)
        {
            return string.Format("Giá trị '{0}' ở cột '{1}' không đọc được thành số!", raw ?? "", columnHeader ?? "");
        }

        public static string NegativeValue(string columnHeader)
        {
            return string.Format("Giá trị ở cột '{0}' không được âm!", columnHeader ?? "");
        }

        public static string InvalidBool(string raw, string columnHeader)
        {
            return string.Format("Giá trị '{0}' ở cột '{1}' không hợp lệ!", raw ?? "", columnHeader ?? "");
        }

        public static string DiscountOutOfRange(string columnHeader)
        {
            return string.Format("Giá trị ở cột '{0}' phải nằm trong khoảng 0 đến 100!", columnHeader ?? "");
        }

        public static string FieldTooLong(string columnHeader, int maxLength)
        {
            return string.Format("Trường '{0}' không được vượt quá {1} ký tự!", columnHeader ?? "", maxLength);
        }

        public static string ConfirmCreateMissing(IList<string> newGroups, IList<string> newUnits)
        {
            var parts = new List<string>();
            if (newGroups != null && newGroups.Count > 0)
                parts.Add("Nhóm mặt hàng mới (" + newGroups.Count + "): " + string.Join(", ", ToArray(newGroups)));
            if (newUnits != null && newUnits.Count > 0)
                parts.Add("Đơn vị tính mới (" + newUnits.Count + "): " + string.Join(", ", ToArray(newUnits)));
            return "Hệ thống chưa có các mục sau:" + Environment.NewLine
                + string.Join(Environment.NewLine, parts.ToArray()) + Environment.NewLine
                + "Bạn có muốn tự động tạo mới và tiếp tục lưu không?";
        }

        /// <summary>Chuẩn hóa không dấu + chữ thường, CHỈ dùng để tự ghép tiêu đề cột Excel và đọc Có/Không.</summary>
        public static string FoldKey(string value)
        {
            string trimmed = (value ?? "").Trim();
            if (trimmed.Length == 0)
                return "";
            string decomposed = trimmed.Normalize(NormalizationForm.FormD);
            var sb = new StringBuilder(decomposed.Length);
            for (int i = 0; i < decomposed.Length; i++)
            {
                char ch = decomposed[i];
                if (CharUnicodeInfo.GetUnicodeCategory(ch) == UnicodeCategory.NonSpacingMark)
                    continue;
                if (ch == 'đ' || ch == 'Đ')
                    sb.Append('d');
                else
                    sb.Append(char.ToLowerInvariant(ch));
            }
            return sb.ToString();
        }

        private static string[] ToArray(IList<string> items)
        {
            var arr = new string[items.Count];
            for (int i = 0; i < items.Count; i++)
                arr[i] = items[i];
            return arr;
        }
    }
}
