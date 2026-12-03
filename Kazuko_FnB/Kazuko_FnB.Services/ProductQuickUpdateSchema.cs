using System;
using System.Collections.Generic;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Services
{
    /// <summary>
    /// Danh mục 16 trường (1 khóa bắt buộc Tên mặt hàng + 15 trường cập nhật có trong DMATHANG)
    /// cho chức năng Cập nhật nhanh mặt hàng từ Excel (docs/specs/cap-nhat-nhanh-va-dinh-luong.md §2).
    /// </summary>
    public static class ProductQuickUpdateSchema
    {
        private static readonly ProductQuickUpdateFieldSpec[] AllSpecs =
        {
            new ProductQuickUpdateFieldSpec { Field = ProductQuickUpdateField.Name, DisplayName = "Tên mặt hàng", DbColumn = "NAME", Kind = ProductQuickUpdateFieldKind.Key, IsKey = true },
            new ProductQuickUpdateFieldSpec { Field = ProductQuickUpdateField.Group, DisplayName = "Nhóm mặt hàng", DbColumn = "DNHOMMATHANGID", Kind = ProductQuickUpdateFieldKind.Lookup },
            new ProductQuickUpdateFieldSpec { Field = ProductQuickUpdateField.Type, DisplayName = "Loại mặt hàng", DbColumn = "DLOAIMATHANGID", Kind = ProductQuickUpdateFieldKind.Lookup },
            new ProductQuickUpdateFieldSpec { Field = ProductQuickUpdateField.Unit, DisplayName = "Đơn vị tính", DbColumn = "DDONVITINHID", Kind = ProductQuickUpdateFieldKind.Lookup },
            new ProductQuickUpdateFieldSpec { Field = ProductQuickUpdateField.SellPrice, DisplayName = "Giá bán", DbColumn = "GIABAN", Kind = ProductQuickUpdateFieldKind.Money },
            new ProductQuickUpdateFieldSpec { Field = ProductQuickUpdateField.BuyPrice, DisplayName = "Giá nhập", DbColumn = "GIANHAP", Kind = ProductQuickUpdateFieldKind.Money, RequiresViewBuyPrice = true },
            new ProductQuickUpdateFieldSpec { Field = ProductQuickUpdateField.BigUnit, DisplayName = "Đơn vị tính chẵn", DbColumn = "DDONVITINHCHANID", Kind = ProductQuickUpdateFieldKind.Lookup },
            new ProductQuickUpdateFieldSpec { Field = ProductQuickUpdateField.QuyDoi, DisplayName = "Quy đổi", DbColumn = "QUYDOI", Kind = ProductQuickUpdateFieldKind.Quantity },
            new ProductQuickUpdateFieldSpec { Field = ProductQuickUpdateField.BigSellPrice, DisplayName = "Giá bán chẵn", DbColumn = "GIABANCHAN", Kind = ProductQuickUpdateFieldKind.Money },
            new ProductQuickUpdateFieldSpec { Field = ProductQuickUpdateField.TempLocked, DisplayName = "Tạm khóa", DbColumn = "TAMKHOA", Kind = ProductQuickUpdateFieldKind.Bool },
            new ProductQuickUpdateFieldSpec { Field = ProductQuickUpdateField.PriceByTime, DisplayName = "Giá theo thời giá", DbColumn = "GIATHEOTHOIGIA", Kind = ProductQuickUpdateFieldKind.Bool },
            new ProductQuickUpdateFieldSpec { Field = ProductQuickUpdateField.Note, DisplayName = "Ghi chú", DbColumn = "NOTE", Kind = ProductQuickUpdateFieldKind.Text },
            new ProductQuickUpdateFieldSpec { Field = ProductQuickUpdateField.MinStock, DisplayName = "Tồn tối thiểu", DbColumn = "TONTOITHIEU", Kind = ProductQuickUpdateFieldKind.Quantity },
            new ProductQuickUpdateFieldSpec { Field = ProductQuickUpdateField.MaxStock, DisplayName = "Tồn tối đa", DbColumn = "TONTOIDA", Kind = ProductQuickUpdateFieldKind.Quantity },
            new ProductQuickUpdateFieldSpec { Field = ProductQuickUpdateField.Commission, DisplayName = "Hoa hồng", DbColumn = "HOAHONG", Kind = ProductQuickUpdateFieldKind.Money },
            new ProductQuickUpdateFieldSpec { Field = ProductQuickUpdateField.CostPrice, DisplayName = "Giá vốn", DbColumn = "GIAVON", Kind = ProductQuickUpdateFieldKind.Money, RequiresViewBuyPrice = true }
        };

        public static List<ProductQuickUpdateFieldSpec> GetAllFields(bool canViewBuyPrice)
        {
            var list = new List<ProductQuickUpdateFieldSpec>();
            for (int i = 0; i < AllSpecs.Length; i++)
            {
                if (!canViewBuyPrice && AllSpecs[i].RequiresViewBuyPrice)
                    continue;
                list.Add(AllSpecs[i]);
            }
            return list;
        }

        public static List<ProductQuickUpdateFieldSpec> GetSelectableFields(bool canViewBuyPrice)
        {
            var list = new List<ProductQuickUpdateFieldSpec>();
            for (int i = 0; i < AllSpecs.Length; i++)
            {
                if (AllSpecs[i].IsKey)
                    continue;
                if (!canViewBuyPrice && AllSpecs[i].RequiresViewBuyPrice)
                    continue;
                list.Add(AllSpecs[i]);
            }
            return list;
        }

        public static ProductQuickUpdateFieldSpec GetSpec(ProductQuickUpdateField field)
        {
            for (int i = 0; i < AllSpecs.Length; i++)
                if (AllSpecs[i].Field == field)
                    return AllSpecs[i];
            return null;
        }

        public static Dictionary<ProductQuickUpdateField, int> AutoDetectColumns(IList<string> headers, bool canViewBuyPrice)
        {
            var map = new Dictionary<ProductQuickUpdateField, int>();
            if (headers == null || headers.Count == 0)
                return map;

            List<ProductQuickUpdateFieldSpec> allowed = GetAllFields(canViewBuyPrice);
            var used = new HashSet<int>();
            for (int f = 0; f < allowed.Count; f++)
            {
                ProductQuickUpdateFieldSpec spec = allowed[f];
                string[] aliases = AliasesFor(spec.Field);
                int idx = FindHeader(headers, aliases, used);
                if (idx >= 0)
                {
                    map[spec.Field] = idx;
                    used.Add(idx);
                }
            }
            return map;
        }

        private static int FindHeader(IList<string> headers, string[] aliases, HashSet<int> used)
        {
            for (int a = 0; a < aliases.Length; a++)
            {
                for (int i = 0; i < headers.Count; i++)
                {
                    if (used.Contains(i))
                        continue;
                    string folded = CatalogRepository.Fold(headers[i] ?? "");
                    if (folded == aliases[a])
                        return i;
                }
            }
            return -1;
        }

        private static string[] AliasesFor(ProductQuickUpdateField field)
        {
            switch (field)
            {
                case ProductQuickUpdateField.Name: return new[] { "ten mat hang", "ten hang", "mat hang" };
                case ProductQuickUpdateField.Group: return new[] { "nhom mat hang", "nhom hang" };
                case ProductQuickUpdateField.Type: return new[] { "loai mat hang", "loai hang" };
                case ProductQuickUpdateField.Unit: return new[] { "don vi tinh", "dvt", "dvt ban", "dvt le" };
                case ProductQuickUpdateField.SellPrice: return new[] { "gia ban", "gia ban le" };
                case ProductQuickUpdateField.BuyPrice: return new[] { "gia nhap" };
                case ProductQuickUpdateField.BigUnit: return new[] { "don vi tinh chan", "dvt chan", "dvt nhap mua" };
                case ProductQuickUpdateField.QuyDoi: return new[] { "quy doi" };
                case ProductQuickUpdateField.BigSellPrice: return new[] { "gia ban chan" };
                case ProductQuickUpdateField.TempLocked: return new[] { "tam khoa" };
                case ProductQuickUpdateField.PriceByTime: return new[] { "gia theo thoi gia" };
                case ProductQuickUpdateField.Note: return new[] { "ghi chu" };
                case ProductQuickUpdateField.MinStock: return new[] { "ton toi thieu" };
                case ProductQuickUpdateField.MaxStock: return new[] { "ton toi da" };
                case ProductQuickUpdateField.Commission: return new[] { "hoa hong" };
                case ProductQuickUpdateField.CostPrice: return new[] { "gia von" };
                default: return new string[0];
            }
        }
    }
}
