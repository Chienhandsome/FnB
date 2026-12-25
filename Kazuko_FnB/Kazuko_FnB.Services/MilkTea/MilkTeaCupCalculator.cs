using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Services.MilkTea
{
    /// <summary>
    /// Lớp tính giá, kiểm lựa chọn, dựng ghi chú và khóa gộp ly trà sữa (thuần, không đọc CSDL).
    /// Dùng chung cho hộp chọn ly desktop và cảm ứng (docs/specs/kivaro-tra-sua/nghiep-vu.md §2–§4).
    /// </summary>
    public static class MilkTeaCupCalculator
    {
        /// <summary>Giá một ly = giá size + tổng (giá topping × số phần). Dùng decimal, không làm tròn thêm.</summary>
        public static decimal CalculateUnitPrice(MilkTeaCupChoice choice)
        {
            if (choice == null)
                return 0m;
            decimal sizePrice = choice.Size != null ? choice.Size.Price : 0m;
            return CalculateUnitPrice(sizePrice, choice.Toppings);
        }

        /// <summary>Giá một ly theo giá size (ví dụ theo bảng giá khu vực) cộng tổng tiền topping. Không làm tròn thêm.</summary>
        public static decimal CalculateUnitPrice(decimal sizePrice, IList<MilkTeaToppingChoice> toppings)
        {
            decimal total = sizePrice;
            if (toppings != null)
            {
                for (int i = 0; i < toppings.Count; i++)
                {
                    MilkTeaToppingChoice item = toppings[i];
                    if (item == null || item.Topping == null || item.Quantity <= 0)
                        continue;
                    total += item.Topping.Price * item.Quantity;
                }
            }
            return total;
        }

        /// <summary>Thành tiền dòng ly = giá một ly × số ly. Dùng decimal, không làm tròn thêm.</summary>
        public static decimal CalculateLineTotal(MilkTeaCupChoice choice)
        {
            if (choice == null)
                return 0m;
            return CalculateUnitPrice(choice) * choice.CupCount;
        }

        /// <summary>
        /// Kiểm lựa chọn ly: thiếu size, thiếu nhóm bắt buộc (trả nhóm nào thiếu), size hoặc topping "Hết",
        /// topping quá MaxPerCup, topping không thuộc món, số ly &lt;= 0.
        /// </summary>
        public static MilkTeaCupValidationResult Validate(
            MilkTeaCupChoice choice,
            IList<MilkTeaOptionGroup> optionGroups = null)
        {
            if (choice == null)
                return MilkTeaCupValidationResult.Fail("Chưa có thông tin ly, hãy chọn lại.");

            if (choice.Size == null || string.IsNullOrWhiteSpace(choice.Size.ProductId))
                return MilkTeaCupValidationResult.Fail("Hãy chọn size cho ly.", missingSize: true);

            string sizeLabel = FormatSizeLabel(choice.Size);
            if (!choice.Size.IsAvailable)
                return MilkTeaCupValidationResult.Fail("Size " + sizeLabel + " đã ngừng bán, hãy chọn size khác.");
            if (choice.Size.IsOutOfStock)
                return MilkTeaCupValidationResult.Fail("Size " + sizeLabel + " đã hết, hãy chọn size khác.");

            if (choice.CupCount <= 0m)
                return MilkTeaCupValidationResult.Fail("Số ly phải lớn hơn 0, hãy nhập lại.");

            bool usesSugar = choice.Product == null || choice.Product.UsesSugar;
            bool usesIce = choice.Product == null || choice.Product.UsesIce;

            if (usesSugar)
            {
                if (choice.SugarOption == null)
                {
                    if (IsGroupRequired(optionGroups, MilkTeaOptionGroupKind.Sugar))
                        return MilkTeaCupValidationResult.Fail("Hãy chọn mức đường.", missingGroup: MilkTeaOptionGroupKind.Sugar);
                }
                else if (choice.SugarOption.Group != MilkTeaOptionGroupKind.Sugar)
                {
                    return MilkTeaCupValidationResult.Fail("Lựa chọn đường không hợp lệ, hãy chọn lại.", missingGroup: MilkTeaOptionGroupKind.Sugar);
                }
            }

            if (usesIce)
            {
                if (choice.IceOption == null)
                {
                    if (IsGroupRequired(optionGroups, MilkTeaOptionGroupKind.Ice))
                        return MilkTeaCupValidationResult.Fail("Hãy chọn mức đá.", missingGroup: MilkTeaOptionGroupKind.Ice);
                }
                else if (choice.IceOption.Group != MilkTeaOptionGroupKind.Ice)
                {
                    return MilkTeaCupValidationResult.Fail("Lựa chọn đá không hợp lệ, hãy chọn lại.", missingGroup: MilkTeaOptionGroupKind.Ice);
                }
            }

            if (choice.Toppings != null && choice.Toppings.Count > 0)
            {
                HashSet<string> allowedToppings = BuildAllowedToppingSet(choice.Product);
                var qtyByProduct = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
                var toppingByProduct = new Dictionary<string, MilkTeaTopping>(StringComparer.OrdinalIgnoreCase);

                for (int i = 0; i < choice.Toppings.Count; i++)
                {
                    MilkTeaToppingChoice item = choice.Toppings[i];
                    if (item == null)
                        continue;
                    if (item.Quantity < 0)
                        return MilkTeaCupValidationResult.Fail("Số phần topping không được âm, hãy chỉnh lại.");
                    if (item.Quantity == 0)
                        continue;
                    if (item.Topping == null || string.IsNullOrWhiteSpace(item.Topping.ProductId))
                        return MilkTeaCupValidationResult.Fail("Topping không hợp lệ, hãy chọn lại.");

                    string tid = item.Topping.ProductId.Trim();
                    string tName = FormatToppingLabel(item.Topping);

                    if (allowedToppings != null && !allowedToppings.Contains(tid))
                        return MilkTeaCupValidationResult.Fail("Topping " + tName + " không thuộc món này, hãy bỏ chọn.");
                    if (!item.Topping.IsAvailable)
                        return MilkTeaCupValidationResult.Fail("Topping " + tName + " đã ngừng bán, hãy bỏ chọn.");
                    if (item.Topping.IsOutOfStock)
                        return MilkTeaCupValidationResult.Fail("Topping " + tName + " đã hết, hãy bỏ chọn.");

                    int prev;
                    qtyByProduct.TryGetValue(tid, out prev);
                    qtyByProduct[tid] = prev + item.Quantity;
                    if (!toppingByProduct.ContainsKey(tid))
                        toppingByProduct[tid] = item.Topping;
                }

                foreach (KeyValuePair<string, int> kv in qtyByProduct)
                {
                    MilkTeaTopping top = toppingByProduct[kv.Key];
                    int max = top.MaxPerCup > 0 ? top.MaxPerCup : MilkTeaConstants.DefaultMaxToppingPerCup;
                    if (kv.Value > max)
                    {
                        return MilkTeaCupValidationResult.Fail(
                            "Topping " + FormatToppingLabel(top) + " tối đa " + max + " phần mỗi ly, hãy giảm bớt.");
                    }
                }
            }

            return MilkTeaCupValidationResult.Ok();
        }

        /// <summary>
        /// Dựng chuỗi ghi chú: "50% đường, Ít đá, + Trân châu x2, + Thạch dừa, &lt;ghi chú khách&gt;".
        /// Mức đường có chữ số thì thêm " đường"; topping 1 phần không ghi x1; topping xếp theo SortOrder rồi tên.
        /// Dài quá 255 ký tự thì trả lỗi, KHÔNG tự cắt.
        /// </summary>
        public static MilkTeaNoteResult BuildNote(MilkTeaCupChoice choice)
        {
            if (choice == null)
                return new MilkTeaNoteResult { Note = "" };

            var parts = new List<string>();
            bool usesSugar = choice.Product == null || choice.Product.UsesSugar;
            bool usesIce = choice.Product == null || choice.Product.UsesIce;

            if (usesSugar && choice.SugarOption != null)
            {
                string sugarText = FormatSugarName(choice.SugarOption.Name);
                if (sugarText.Length > 0)
                    parts.Add(sugarText);
            }

            if (usesIce && choice.IceOption != null)
            {
                string iceText = (choice.IceOption.Name ?? "").Trim();
                if (iceText.Length > 0)
                    parts.Add(iceText);
            }

            List<MergedTopping> mergedToppings = MergeAndSortToppings(choice.Toppings);
            for (int i = 0; i < mergedToppings.Count; i++)
            {
                MergedTopping mt = mergedToppings[i];
                string tName = FormatToppingLabel(mt.Topping);
                parts.Add(mt.Quantity > 1
                    ? "+ " + tName + " x" + mt.Quantity.ToString(CultureInfo.InvariantCulture)
                    : "+ " + tName);
            }

            string customerNote = (choice.CustomerNote ?? "").Trim();
            if (customerNote.Length > 0)
                parts.Add(customerNote);

            string note = string.Join(", ", parts.ToArray());
            if (note.Length > MilkTeaConstants.MaxNoteLength)
            {
                return new MilkTeaNoteResult
                {
                    Note = null,
                    ErrorMessage = "Ghi chú lựa chọn dài " + note.Length
                        + " ký tự, vượt tối đa " + MilkTeaConstants.MaxNoteLength
                        + " ký tự; hãy rút gọn ghi chú hoặc bỏ bớt topping."
                };
            }
            return new MilkTeaNoteResult { Note = note };
        }

        /// <summary>
        /// Khóa gộp ly: hai ly cùng size, đường, đá, bộ topping và số phần, ghi chú (bỏ khoảng trắng đầu cuối)
        /// thì cùng khóa; khác một thứ thì khác khóa.
        /// </summary>
        public static string BuildCupKey(MilkTeaCupChoice choice)
        {
            if (choice == null)
                return "";

            bool usesSugar = choice.Product == null || choice.Product.UsesSugar;
            bool usesIce = choice.Product == null || choice.Product.UsesIce;

            string sizeKey = "";
            if (choice.Size != null)
            {
                string pid = (choice.Size.ProductId ?? "").Trim();
                sizeKey = pid.Length > 0 ? pid : (choice.Size.SizeName ?? "").Trim();
            }

            string sugarKey = usesSugar ? OptionKey(choice.SugarOption) : "";
            string iceKey = usesIce ? OptionKey(choice.IceOption) : "";

            var toppingMap = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            if (choice.Toppings != null)
            {
                for (int i = 0; i < choice.Toppings.Count; i++)
                {
                    MilkTeaToppingChoice item = choice.Toppings[i];
                    if (item == null || item.Topping == null || item.Quantity <= 0)
                        continue;
                    string key = (item.Topping.ProductId ?? "").Trim();
                    if (key.Length == 0)
                        key = (item.Topping.ProductName ?? "").Trim();
                    int prev;
                    toppingMap.TryGetValue(key, out prev);
                    toppingMap[key] = prev + item.Quantity;
                }
            }

            var toppingKeys = new List<string>(toppingMap.Keys);
            toppingKeys.Sort(StringComparer.OrdinalIgnoreCase);
            var topSb = new StringBuilder();
            for (int i = 0; i < toppingKeys.Count; i++)
            {
                if (i > 0)
                    topSb.Append(';');
                string k = toppingKeys[i];
                topSb.Append(EscapeKeyPart(k.ToUpperInvariant()))
                    .Append('=')
                    .Append(toppingMap[k].ToString(CultureInfo.InvariantCulture));
            }

            string noteKey = (choice.CustomerNote ?? "").Trim();

            return "S:" + EscapeKeyPart(sizeKey.ToUpperInvariant())
                + "|G:" + EscapeKeyPart(sugarKey.ToUpperInvariant())
                + "|I:" + EscapeKeyPart(iceKey.ToUpperInvariant())
                + "|T:" + topSb
                + "|N:" + EscapeKeyPart(noteKey);
        }

        /// <summary>Kiểm lựa chọn, dựng ghi chú, tính giá và CupKey trong một bước.</summary>
        public static MilkTeaCupSummary Evaluate(
            MilkTeaCupChoice choice,
            IList<MilkTeaOptionGroup> optionGroups = null)
        {
            MilkTeaCupValidationResult val = Validate(choice, optionGroups);
            if (!val.IsValid)
            {
                return new MilkTeaCupSummary
                {
                    ErrorMessage = val.ErrorMessage,
                    MissingSize = val.MissingSize,
                    MissingGroup = val.MissingGroup
                };
            }

            MilkTeaNoteResult noteRes = BuildNote(choice);
            if (!noteRes.IsValid)
            {
                return new MilkTeaCupSummary
                {
                    ErrorMessage = noteRes.ErrorMessage
                };
            }

            decimal unit = CalculateUnitPrice(choice);
            return new MilkTeaCupSummary
            {
                UnitPrice = unit,
                LineTotal = unit * choice.CupCount,
                Note = noteRes.Note,
                CupKey = BuildCupKey(choice)
            };
        }

        // ------------------------------------------------------------------ Helpers

        private sealed class MergedTopping
        {
            public MilkTeaTopping Topping;
            public int Quantity;
        }

        private static List<MergedTopping> MergeAndSortToppings(IList<MilkTeaToppingChoice> toppings)
        {
            var merged = new List<MergedTopping>();
            if (toppings == null || toppings.Count == 0)
                return merged;

            var byKey = new Dictionary<string, MergedTopping>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < toppings.Count; i++)
            {
                MilkTeaToppingChoice item = toppings[i];
                if (item == null || item.Topping == null || item.Quantity <= 0)
                    continue;
                string key = (item.Topping.ProductId ?? "").Trim();
                if (key.Length == 0)
                    key = (item.Topping.ProductName ?? "").Trim();
                MergedTopping cur;
                if (byKey.TryGetValue(key, out cur))
                {
                    cur.Quantity += item.Quantity;
                }
                else
                {
                    cur = new MergedTopping { Topping = item.Topping, Quantity = item.Quantity };
                    byKey[key] = cur;
                    merged.Add(cur);
                }
            }

            CompareInfo vi = AppCulture.Vi.CompareInfo;
            merged.Sort(delegate (MergedTopping a, MergedTopping b)
            {
                int c = a.Topping.SortOrder.CompareTo(b.Topping.SortOrder);
                if (c != 0)
                    return c;
                c = vi.Compare(
                    (a.Topping.ProductName ?? "").Trim(),
                    (b.Topping.ProductName ?? "").Trim(),
                    CompareOptions.IgnoreCase);
                if (c != 0)
                    return c;
                return string.CompareOrdinal(a.Topping.ProductId ?? "", b.Topping.ProductId ?? "");
            });
            return merged;
        }

        private static bool IsGroupRequired(IList<MilkTeaOptionGroup> groups, MilkTeaOptionGroupKind kind)
        {
            if (groups == null || groups.Count == 0)
                return true;
            for (int i = 0; i < groups.Count; i++)
            {
                if (groups[i] != null && groups[i].Group == kind)
                    return groups[i].IsRequired;
            }
            return true;
        }

        private static HashSet<string> BuildAllowedToppingSet(MilkTeaProduct product)
        {
            if (product == null)
                return null;
            var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (product.ToppingProductIds != null)
            {
                for (int i = 0; i < product.ToppingProductIds.Count; i++)
                {
                    string id = (product.ToppingProductIds[i] ?? "").Trim();
                    if (id.Length > 0)
                        set.Add(id);
                }
            }
            return set;
        }

        private static string FormatSugarName(string rawName)
        {
            string s = (rawName ?? "").Trim();
            if (s.Length == 0)
                return "";
            if (ContainsDigit(s) && !s.EndsWith(" đường", StringComparison.OrdinalIgnoreCase))
                return s + " đường";
            return s;
        }

        private static bool ContainsDigit(string text)
        {
            for (int i = 0; i < text.Length; i++)
            {
                if (text[i] >= '0' && text[i] <= '9')
                    return true;
            }
            return false;
        }

        private static string FormatSizeLabel(MilkTeaSize size)
        {
            if (size == null)
                return "";
            string s = (size.SizeName ?? "").Trim();
            if (s.Length > 0)
                return s;
            return (size.ProductName ?? size.ProductId ?? "").Trim();
        }

        private static string FormatToppingLabel(MilkTeaTopping topping)
        {
            if (topping == null)
                return "";
            string n = (topping.ProductName ?? "").Trim();
            return n.Length > 0 ? n : (topping.ProductId ?? "").Trim();
        }

        private static string OptionKey(MilkTeaOption opt)
        {
            if (opt == null)
                return "";
            string id = (opt.Id ?? "").Trim();
            return id.Length > 0 ? id : (opt.Name ?? "").Trim();
        }

        private static string EscapeKeyPart(string value)
        {
            if (string.IsNullOrEmpty(value))
                return "";
            return value
                .Replace("\\", "\\\\")
                .Replace("|", "\\p")
                .Replace(";", "\\s")
                .Replace("=", "\\e");
        }
    }
}
