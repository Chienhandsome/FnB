using System;
using System.Collections.Generic;

namespace Kazuko_FnB.Domain
{
    /// <summary>Nhóm lựa chọn cho ly trà sữa (Đường = 1, Đá = 2).</summary>
    public enum MilkTeaOptionGroupKind
    {
        Sugar = 1,
        Ice = 2
    }

    /// <summary>Hằng số dùng chung cho nghiệp vụ trà sữa (docs/specs/kivaro-tra-sua/nghiep-vu.md §1–§4).</summary>
    public static class MilkTeaConstants
    {
        public const int DefaultMaxToppingPerCup = 3;
        public const int MaxNoteLength = 255;
        public const int ActiveProductStatus = 30;
        public const string FunctionName = ProductText.FunctionName;
        public const string MissingRecipeWarning = "Chưa có định lượng, sẽ không trừ kho";
        /// <summary>Mã khu vực "Tại quầy" dùng chung cho bản trà sữa (đơn tại quầy hiển thị #NNN trên tem).</summary>
        public const string CounterAreaId = "7ea50000-0001-4000-8000-000000000001";
    }

    /// <summary>Món gốc trà sữa (gom nhiều mặt hàng size trong DMATHANG).</summary>
    public sealed class MilkTeaProduct
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public string ImageId { get; set; }
        public int SortOrder { get; set; }
        public bool IsActive { get; set; }
        public bool UsesSugar { get; set; }
        public bool UsesIce { get; set; }
        public List<MilkTeaSize> Sizes { get; set; }
        public List<string> ToppingProductIds { get; set; }

        public MilkTeaProduct()
        {
            IsActive = true;
            UsesSugar = true;
            UsesIce = true;
            Sizes = new List<MilkTeaSize>();
            ToppingProductIds = new List<string>();
        }
    }

    /// <summary>Một size của món gốc, ánh xạ duy nhất tới một mặt hàng DMATHANG.ID.</summary>
    public sealed class MilkTeaSize
    {
        public string Id { get; set; }
        public string MilkTeaProductId { get; set; }
        /// <summary>Mã mặt hàng trong CSDL chính (DMATHANG.ID).</summary>
        public string ProductId { get; set; }
        public string SizeName { get; set; }
        public int SortOrder { get; set; }
        public bool IsDefault { get; set; }

        // Thông tin mặt hàng luôn đọc từ CSDL chính lúc nạp, không lưu lại trong _TRASUA.FDB.
        public string ProductCode { get; set; }
        public string ProductName { get; set; }
        public decimal Price { get; set; }
        public decimal Price2 { get; set; }
        public decimal Price3 { get; set; }
        public decimal Price4 { get; set; }
        public int ProductStatus { get; set; }
        public bool ProductExists { get; set; }
        public bool IsAvailable { get; set; }
        /// <summary>Cờ "Hết" khi DMATHANG.TAMKHOA khác 0.</summary>
        public bool IsOutOfStock { get; set; }
        /// <summary>Mặt hàng size đã có dòng định lượng (DDINHLUONG.STATUS = 30) hay chưa.</summary>
        public bool HasRecipe { get; set; }

        public MilkTeaSize()
        {
            ProductStatus = MilkTeaConstants.ActiveProductStatus;
            ProductExists = true;
            IsAvailable = true;
        }
    }

    /// <summary>Nhóm lựa chọn Đường / Đá và cờ bắt buộc.</summary>
    public sealed class MilkTeaOptionGroup
    {
        public MilkTeaOptionGroupKind Group { get; set; }
        public string Name { get; set; }
        public bool IsRequired { get; set; }
    }

    /// <summary>Một mức lựa chọn (ví dụ 50%, 100%, Ít đá, Đá thường).</summary>
    public sealed class MilkTeaOption
    {
        public string Id { get; set; }
        public MilkTeaOptionGroupKind Group { get; set; }
        public string Name { get; set; }
        public int SortOrder { get; set; }
        public bool IsDefault { get; set; }
    }

    /// <summary>Một mặt hàng topping trong danh sách topping chung.</summary>
    public sealed class MilkTeaTopping
    {
        /// <summary>Mã mặt hàng trong CSDL chính (DMATHANG.ID).</summary>
        public string ProductId { get; set; }
        public int SortOrder { get; set; }
        public int MaxPerCup { get; set; }

        // Thông tin mặt hàng luôn đọc từ CSDL chính lúc nạp, không lưu lại trong _TRASUA.FDB.
        public string ProductCode { get; set; }
        public string ProductName { get; set; }
        public decimal Price { get; set; }
        public decimal Price2 { get; set; }
        public decimal Price3 { get; set; }
        public decimal Price4 { get; set; }
        public int ProductStatus { get; set; }
        public bool ProductExists { get; set; }
        public bool IsAvailable { get; set; }
        /// <summary>Cờ "Hết" khi DMATHANG.TAMKHOA khác 0.</summary>
        public bool IsOutOfStock { get; set; }

        public MilkTeaTopping()
        {
            MaxPerCup = MilkTeaConstants.DefaultMaxToppingPerCup;
            ProductStatus = MilkTeaConstants.ActiveProductStatus;
            ProductExists = true;
            IsAvailable = true;
        }
    }

    /// <summary>Một topping khách chọn kèm số phần cho mỗi ly.</summary>
    public sealed class MilkTeaToppingChoice
    {
        public MilkTeaTopping Topping { get; set; }
        public int Quantity { get; set; }
    }

    /// <summary>Toàn bộ lựa chọn cho một ly (size, đường, đá, topping, ghi chú khách, số ly).</summary>
    public sealed class MilkTeaCupChoice
    {
        public MilkTeaProduct Product { get; set; }
        public MilkTeaSize Size { get; set; }
        public MilkTeaOption SugarOption { get; set; }
        public MilkTeaOption IceOption { get; set; }
        public List<MilkTeaToppingChoice> Toppings { get; set; }
        public string CustomerNote { get; set; }
        public decimal CupCount { get; set; }

        public MilkTeaCupChoice()
        {
            Toppings = new List<MilkTeaToppingChoice>();
            CupCount = 1m;
        }
    }

    /// <summary>Kết quả kiểm lựa chọn ly (thuần, không đụng CSDL).</summary>
    public sealed class MilkTeaCupValidationResult
    {
        public bool IsValid { get { return string.IsNullOrEmpty(ErrorMessage); } }
        public string ErrorMessage { get; set; }
        public bool MissingSize { get; set; }
        public MilkTeaOptionGroupKind? MissingGroup { get; set; }

        public static MilkTeaCupValidationResult Ok()
        {
            return new MilkTeaCupValidationResult();
        }

        public static MilkTeaCupValidationResult Fail(
            string errorMessage,
            bool missingSize = false,
            MilkTeaOptionGroupKind? missingGroup = null)
        {
            return new MilkTeaCupValidationResult
            {
                ErrorMessage = errorMessage,
                MissingSize = missingSize,
                MissingGroup = missingGroup
            };
        }
    }

    /// <summary>Kết quả dựng chuỗi ghi chú lựa chọn ly (giới hạn 255 ký tự, không tự cắt).</summary>
    public sealed class MilkTeaNoteResult
    {
        public bool IsValid { get { return string.IsNullOrEmpty(ErrorMessage); } }
        public string Note { get; set; }
        public string ErrorMessage { get; set; }
    }

    /// <summary>Kết quả tổng hợp kiểm tra + tính giá + dựng ghi chú + CupKey cho một ly.</summary>
    public sealed class MilkTeaCupSummary
    {
        public bool IsValid { get { return string.IsNullOrEmpty(ErrorMessage); } }
        public string ErrorMessage { get; set; }
        public bool MissingSize { get; set; }
        public MilkTeaOptionGroupKind? MissingGroup { get; set; }
        public decimal UnitPrice { get; set; }
        public decimal LineTotal { get; set; }
        public string Note { get; set; }
        public string CupKey { get; set; }
    }

    /// <summary>Thông tin mặt hàng gọn từ DMATHANG dùng cho hộp chọn mặt hàng size / topping.</summary>
    public sealed class MilkTeaItemLookup
    {
        public string ProductId { get; set; }
        public string Code { get; set; }
        public string Name { get; set; }
        public string GroupId { get; set; }
        public string GroupName { get; set; }
        public decimal SellPrice { get; set; }
        public decimal SellPrice2 { get; set; }
        public decimal SellPrice3 { get; set; }
        public decimal SellPrice4 { get; set; }
        public int Status { get; set; }
        public bool IsOutOfStock { get; set; }
        public bool HasRecipe { get; set; }
    }

    /// <summary>Kết quả lưu món gốc trà sữa (kèm cảnh báo không chặn như size chưa có định lượng).</summary>
    public sealed class MilkTeaProductSaveResult
    {
        public bool Ok { get; set; }
        public string SavedId { get; set; }
        public string ErrorMessage { get; set; }
        public List<string> Warnings { get; set; }

        public MilkTeaProductSaveResult()
        {
            Warnings = new List<string>();
        }
    }

    /// <summary>Thông tin một size gắn trên dòng món gốc ở màn bán để tìm kiếm theo mã/tên size và định dạng giá.</summary>
    public sealed class MilkTeaSizeMenuEntry
    {
        public string ProductId { get; set; }
        public string Code { get; set; }
        public string Name { get; set; }
        public string SizeName { get; set; }
        public decimal SellPrice { get; set; }
        public decimal SellPrice2 { get; set; }
        public decimal SellPrice3 { get; set; }
        public decimal SellPrice4 { get; set; }
        public bool TempLocked { get; set; }
    }

    /// <summary>Bản chụp toàn bộ dữ liệu trà sữa đã nạp kèm thông tin mặt hàng từ CSDL chính.</summary>
    public sealed class MilkTeaCatalogSnapshot
    {
        public List<MilkTeaProduct> Products { get; set; }
        public List<MilkTeaOptionGroup> OptionGroups { get; set; }
        public List<MilkTeaOption> Options { get; set; }
        public List<MilkTeaTopping> Toppings { get; set; }

        public MilkTeaCatalogSnapshot()
        {
            Products = new List<MilkTeaProduct>();
            OptionGroups = new List<MilkTeaOptionGroup>();
            Options = new List<MilkTeaOption>();
            Toppings = new List<MilkTeaTopping>();
        }
    }
}
