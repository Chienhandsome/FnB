using System;
using System.Collections.Generic;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Services
{
    /// <summary>
    /// Danh sách cột chuẩn theo docs/specs/nhap-excel.md §3.1 (bỏ cột Ảnh), lọc cột theo quyền "Xem giá nhập"
    /// và tự động ghép cột theo tiêu đề file Excel. Không phụ thuộc UI hay Aspose.Cells.
    /// </summary>
    public static class ProductQuickAddSchema
    {
        private static readonly ProductExcelFieldSpec[] AllSpecs =
        {
            new ProductExcelFieldSpec { Field = ProductExcelField.Note, Header = "Ghi chú", Kind = ProductExcelDataKind.Text, MaxLength = 255, DefaultVisible = false },
            new ProductExcelFieldSpec { Field = ProductExcelField.Name, Header = "Tên mặt hàng", Kind = ProductExcelDataKind.Text, MaxLength = 255, DefaultVisible = true },
            new ProductExcelFieldSpec { Field = ProductExcelField.GroupName, Header = "Nhóm mặt hàng", Kind = ProductExcelDataKind.LookupGroup, MaxLength = 255, DefaultVisible = true },
            new ProductExcelFieldSpec { Field = ProductExcelField.SellPrice, Header = "Giá bán", Kind = ProductExcelDataKind.Decimal, AllowThousandsGrouping = true, DefaultVisible = true },
            new ProductExcelFieldSpec { Field = ProductExcelField.UnitName, Header = "Đơn vị tính", Kind = ProductExcelDataKind.LookupUnit, MaxLength = 255, DefaultVisible = true },
            new ProductExcelFieldSpec { Field = ProductExcelField.BuyPrice, Header = "Giá nhập", Kind = ProductExcelDataKind.Decimal, RequiresViewCostPrice = true, AllowThousandsGrouping = true, DefaultVisible = true },
            new ProductExcelFieldSpec { Field = ProductExcelField.MinStock, Header = "Tồn tối thiểu", Kind = ProductExcelDataKind.Decimal, AllowThousandsGrouping = false, DefaultVisible = false },
            new ProductExcelFieldSpec { Field = ProductExcelField.MaxStock, Header = "Tồn tối đa", Kind = ProductExcelDataKind.Decimal, AllowThousandsGrouping = false, DefaultVisible = false },
            new ProductExcelFieldSpec { Field = ProductExcelField.Commission, Header = "Hoa hồng", Kind = ProductExcelDataKind.Decimal, AllowThousandsGrouping = true, DefaultVisible = false },
            new ProductExcelFieldSpec { Field = ProductExcelField.CostPrice, Header = "Giá vốn", Kind = ProductExcelDataKind.Decimal, RequiresViewCostPrice = true, AllowThousandsGrouping = true, DefaultVisible = false },
            new ProductExcelFieldSpec { Field = ProductExcelField.BigUnitName, Header = "Đơn vị tính chẵn", Kind = ProductExcelDataKind.LookupUnit, OnlyWhenTwoUnits = true, MaxLength = 255, DefaultVisible = true },
            new ProductExcelFieldSpec { Field = ProductExcelField.QuyDoi, Header = "Quy đổi", Kind = ProductExcelDataKind.Decimal, OnlyWhenTwoUnits = true, AllowThousandsGrouping = false, DefaultVisible = true },
            new ProductExcelFieldSpec { Field = ProductExcelField.BigSellPrice, Header = "Giá bán chẵn", Kind = ProductExcelDataKind.Decimal, OnlyWhenTwoUnits = true, AllowThousandsGrouping = true, DefaultVisible = true },
            new ProductExcelFieldSpec { Field = ProductExcelField.ConsignmentName, Header = "Đối tác ký gửi", Kind = ProductExcelDataKind.LookupConsignment, MaxLength = 255, DefaultVisible = false },
            new ProductExcelFieldSpec { Field = ProductExcelField.DefaultDiscountRate, Header = "Mặc định giảm giá", Kind = ProductExcelDataKind.Decimal, AllowThousandsGrouping = false, DefaultVisible = false },
            new ProductExcelFieldSpec { Field = ProductExcelField.DefaultDiscountAmount, Header = "Mặc định giảm tiền", Kind = ProductExcelDataKind.Decimal, AllowThousandsGrouping = true, DefaultVisible = false },
            new ProductExcelFieldSpec { Field = ProductExcelField.TempLocked, Header = "Tạm khóa", Kind = ProductExcelDataKind.Bool, DefaultVisible = true },
            new ProductExcelFieldSpec { Field = ProductExcelField.TypeName, Header = "Loại mặt hàng", Kind = ProductExcelDataKind.LookupType, MaxLength = 255, DefaultVisible = true },
            new ProductExcelFieldSpec { Field = ProductExcelField.PriceByTime, Header = "Giá theo thời giá", Kind = ProductExcelDataKind.Bool, DefaultVisible = true },
            new ProductExcelFieldSpec { Field = ProductExcelField.Code, Header = "Mã hàng", Kind = ProductExcelDataKind.Text, OnlyWhenUseCode = true, MaxLength = 255, DefaultVisible = true }
        };

        private static readonly ProductExcelField[] DefaultVisibleOrder =
        {
            ProductExcelField.Name,
            ProductExcelField.GroupName,
            ProductExcelField.TypeName,
            ProductExcelField.UnitName,
            ProductExcelField.SellPrice,
            ProductExcelField.BuyPrice,
            ProductExcelField.BigUnitName,
            ProductExcelField.QuyDoi,
            ProductExcelField.BigSellPrice,
            ProductExcelField.TempLocked,
            ProductExcelField.PriceByTime,
            ProductExcelField.Code
        };

        private static readonly Dictionary<ProductExcelField, string[]> HeaderAliases =
            new Dictionary<ProductExcelField, string[]>
            {
                { ProductExcelField.Name, new[] { "ten hang", "mat hang", "name" } },
                { ProductExcelField.GroupName, new[] { "nhom", "nhom hang" } },
                { ProductExcelField.UnitName, new[] { "dvt", "don vi tinh le", "dvt le", "dvt ban" } },
                { ProductExcelField.BigUnitName, new[] { "dvt chan", "dvt nhap mua", "don vi tinh nhap mua" } },
                { ProductExcelField.TypeName, new[] { "loai", "loai hang" } },
                { ProductExcelField.Code, new[] { "code", "ma" } }
            };

        public static ProductExcelFieldSpec GetSpec(ProductExcelField field)
        {
            for (int i = 0; i < AllSpecs.Length; i++)
            {
                if (AllSpecs[i].Field == field)
                    return AllSpecs[i];
            }
            return null;
        }

        /// <summary>Tất cả cột mẫu theo đúng thứ tự spec §3.1 (bỏ Ảnh, lọc theo quyền xem giá, dùng mã hàng và dùng 2 ĐVT).</summary>
        public static List<ProductExcelFieldSpec> GetAllFields(bool canViewPrice, bool useProductCode, bool useTwoUnits)
        {
            var list = new List<ProductExcelFieldSpec>(AllSpecs.Length);
            for (int i = 0; i < AllSpecs.Length; i++)
            {
                ProductExcelFieldSpec s = AllSpecs[i];
                if (s.RequiresViewCostPrice && !canViewPrice)
                    continue;
                if (s.OnlyWhenUseCode && !useProductCode)
                    continue;
                if (s.OnlyWhenTwoUnits && !useTwoUnits)
                    continue;
                list.Add(s);
            }
            return list;
        }

        /// <summary>
        /// Danh sách cột đang hiển thị (theo tiêu đề lưới màn Danh mục mặt hàng nếu truyền vào, hoặc bộ mặc định),
        /// luôn lọc theo quyền xem giá, dùng mã hàng và dùng 2 đơn vị tính.
        /// </summary>
        public static List<ProductExcelFieldSpec> GetVisibleFields(
            IList<string> visibleHeaders,
            bool canViewPrice,
            bool useProductCode,
            bool useTwoUnits)
        {
            List<ProductExcelFieldSpec> allowed = GetAllFields(canViewPrice, useProductCode, useTwoUnits);
            var byFold = new Dictionary<string, ProductExcelFieldSpec>(StringComparer.Ordinal);
            for (int i = 0; i < allowed.Count; i++)
                byFold[ProductQuickAddText.FoldKey(allowed[i].Header)] = allowed[i];

            var result = new List<ProductExcelFieldSpec>();
            var added = new HashSet<ProductExcelField>();
            if (visibleHeaders != null && visibleHeaders.Count > 0)
            {
                for (int i = 0; i < visibleHeaders.Count; i++)
                {
                    string key = ProductQuickAddText.FoldKey(visibleHeaders[i]);
                    ProductExcelFieldSpec spec;
                    if (key.Length > 0 && byFold.TryGetValue(key, out spec) && added.Add(spec.Field))
                        result.Add(spec);
                }
            }

            if (result.Count > 0)
                return result;

            var allowedSet = new Dictionary<ProductExcelField, ProductExcelFieldSpec>();
            for (int i = 0; i < allowed.Count; i++)
                allowedSet[allowed[i].Field] = allowed[i];

            for (int i = 0; i < DefaultVisibleOrder.Length; i++)
            {
                ProductExcelFieldSpec spec;
                if (allowedSet.TryGetValue(DefaultVisibleOrder[i], out spec))
                    result.Add(spec);
            }
            return result;
        }

        public static List<string> ExtractHeaders(IList<ProductExcelFieldSpec> specs)
        {
            var headers = new List<string>();
            if (specs == null)
                return headers;
            for (int i = 0; i < specs.Count; i++)
                headers.Add(specs[i].Header);
            return headers;
        }

        /// <summary>
        /// Tự động ghép cột theo tiêu đề file Excel: ưu tiên khớp chính xác (không phân biệt hoa/thường/dấu) trước,
        /// sau đó mới xét bí danh. Không bao giờ ghép cột bị chặn quyền (Giá nhập/Giá vốn khi thiếu quyền).
        /// </summary>
        public static Dictionary<ProductExcelField, int> AutoDetectColumns(
            IList<string> headers,
            bool canViewPrice,
            bool useProductCode,
            bool useTwoUnits)
        {
            List<ProductExcelFieldSpec> allowed = GetAllFields(canViewPrice, useProductCode, useTwoUnits);
            var map = new Dictionary<ProductExcelField, int>();
            for (int i = 0; i < allowed.Count; i++)
                map[allowed[i].Field] = -1;

            if (headers == null || headers.Count == 0)
                return map;

            var foldedHeaders = new string[headers.Count];
            for (int i = 0; i < headers.Count; i++)
                foldedHeaders[i] = ProductQuickAddText.FoldKey(headers[i]);

            var usedCols = new HashSet<int>();

            // Vòng 1: khớp chính xác tiêu đề chuẩn.
            for (int i = 0; i < allowed.Count; i++)
            {
                ProductExcelFieldSpec spec = allowed[i];
                string expected = ProductQuickAddText.FoldKey(spec.Header);
                for (int c = 0; c < foldedHeaders.Length; c++)
                {
                    if (usedCols.Contains(c))
                        continue;
                    if (string.Equals(foldedHeaders[c], expected, StringComparison.Ordinal))
                    {
                        map[spec.Field] = c;
                        usedCols.Add(c);
                        break;
                    }
                }
            }

            // Vòng 2: khớp chính xác bí danh cho các trường chưa ghép được.
            for (int i = 0; i < allowed.Count; i++)
            {
                ProductExcelFieldSpec spec = allowed[i];
                if (map[spec.Field] >= 0)
                    continue;
                string[] aliases;
                if (!HeaderAliases.TryGetValue(spec.Field, out aliases))
                    continue;
                for (int a = 0; a < aliases.Length; a++)
                {
                    int found = -1;
                    for (int c = 0; c < foldedHeaders.Length; c++)
                    {
                        if (usedCols.Contains(c))
                            continue;
                        if (string.Equals(foldedHeaders[c], aliases[a], StringComparison.Ordinal))
                        {
                            found = c;
                            break;
                        }
                    }
                    if (found >= 0)
                    {
                        map[spec.Field] = found;
                        usedCols.Add(found);
                        break;
                    }
                }
            }

            return map;
        }
    }
}
