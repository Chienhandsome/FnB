using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Services.MilkTea
{
    /// <summary>Kết quả tách chuỗi ghi chú ly trà sữa thành đường, đá, danh sách topping và ghi chú khách.</summary>
    public sealed class MilkTeaParsedNote
    {
        public MilkTeaOption SugarOption { get; set; }
        public MilkTeaOption IceOption { get; set; }
        public string SugarText { get; set; }
        public string IceText { get; set; }
        public List<string> ToppingTexts { get; set; }
        public string CustomerNote { get; set; }

        public MilkTeaParsedNote()
        {
            ToppingTexts = new List<string>();
            SugarText = "";
            IceText = "";
            CustomerNote = "";
        }
    }

    /// <summary>
    /// Quy ước dùng chung duy nhất để nhận diện dòng ly có topping, đọc danh sách topping con,
    /// dựng ToppingSignature và khôi phục lựa chọn ly từ dòng hóa đơn
    /// (docs/specs/kivaro-tra-sua/nghiep-vu.md §3–§6).
    /// Combo thường (TypeCombo, TypeComboOpen) và món thường KHÔNG bị xem là ly có topping.
    /// </summary>
    public static class MilkTeaLineRules
    {
        /// <summary>Loại mặt hàng được phép là dòng ly (KHÔNG phải Combo hay Combo mở).</summary>
        public static bool IsCupProductType(string productTypeId)
        {
            return !string.Equals(productTypeId, ProductTypeIds.Combo, StringComparison.Ordinal)
                && !string.Equals(productTypeId, ProductTypeIds.ComboOpen, StringComparison.Ordinal);
        }

        /// <summary>Dòng cha ứng viên cho dòng ly (không phải con combo, xuất vật tư, quà tặng, Combo/ComboOpen).</summary>
        public static bool IsCupParentCandidate(ServiceOrderLine line)
        {
            return line != null
                && !line.IsComboChild
                && !line.IsMaterialExport
                && !line.IsPromoGift
                && !string.IsNullOrEmpty(line.ComboId)
                && IsCupProductType(line.ProductTypeId);
        }

        /// <summary>Các dòng con topping của một dòng ly (trả rỗng nếu không phải dòng ly hợp lệ hoặc không có con).</summary>
        public static List<ServiceOrderLine> ToppingsOf(ServiceOrderLine line, IEnumerable<ServiceOrderLine> allLines)
        {
            var result = new List<ServiceOrderLine>();
            if (!IsCupParentCandidate(line) || allLines == null)
                return result;

            foreach (ServiceOrderLine ch in allLines)
            {
                if (ch == null || ch.IsMaterialExport)
                    continue;
                if (string.Equals(ch.ComboParentId, line.ComboId, StringComparison.Ordinal))
                    result.Add(ch);
            }
            return result;
        }

        /// <summary>True khi <paramref name="line"/> là dòng ly có ít nhất một dòng con topping.</summary>
        public static bool IsCupWithToppings(ServiceOrderLine line, IEnumerable<ServiceOrderLine> allLines)
        {
            if (!IsCupParentCandidate(line) || allLines == null)
                return false;

            foreach (ServiceOrderLine ch in allLines)
            {
                if (ch == null || ch.IsMaterialExport)
                    continue;
                if (string.Equals(ch.ComboParentId, line.ComboId, StringComparison.Ordinal))
                    return true;
            }
            return false;
        }

        /// <summary>
        /// Số ly của một đơn: mặt hàng khai báo làm size (cả ly nằm trong combo, giống cách ra tem),
        /// hoặc dòng có topping mà size nay không còn khai báo. Bánh, món thường, dòng topping không tính.
        /// </summary>
        public static decimal CountCups(IList<ServiceOrderLine> lines, ICollection<string> declaredSizeIds)
        {
            decimal total = 0m;
            if (lines == null)
                return total;
            foreach (ServiceOrderLine l in lines)
            {
                if (l == null || l.IsMaterialExport || MilkTeaMenuBuilder.IsHiddenToppingChild(l, lines))
                    continue;
                bool declared = declaredSizeIds != null && declaredSizeIds.Contains((l.ProductId ?? "").Trim());
                if (declared || IsCupWithToppings(l, lines))
                    total += l.Quantity;
            }
            return total;
        }

        /// <summary>Chữ ký bộ topping của một dòng ly: các cặp ProductId và ComboQty đã sắp xếp; rỗng khi không có topping.</summary>
        public static string ToppingSignature(ServiceOrderLine line, IEnumerable<ServiceOrderLine> allLines)
        {
            List<ServiceOrderLine> toppings = ToppingsOf(line, allLines);
            return ToppingSignature(toppings);
        }

        /// <summary>Chữ ký bộ topping từ danh sách dòng con topping; rỗng khi không có topping.</summary>
        public static string ToppingSignature(IEnumerable<ServiceOrderLine> toppingLines)
        {
            if (toppingLines == null)
                return "";

            var map = new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase);
            foreach (ServiceOrderLine ch in toppingLines)
            {
                if (ch == null || string.IsNullOrWhiteSpace(ch.ProductId) || ch.ComboQty <= 0m)
                    continue;
                string key = ch.ProductId.Trim().ToUpperInvariant();
                decimal cur;
                map.TryGetValue(key, out cur);
                map[key] = cur + ch.ComboQty;
            }
            return BuildSignatureString(map);
        }

        /// <summary>Chữ ký bộ topping từ lựa chọn <see cref="MilkTeaToppingChoice"/>; cùng định dạng với dòng con.</summary>
        public static string ToppingSignature(IEnumerable<MilkTeaToppingChoice> toppings)
        {
            if (toppings == null)
                return "";

            var map = new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase);
            foreach (MilkTeaToppingChoice item in toppings)
            {
                if (item == null || item.Topping == null || string.IsNullOrWhiteSpace(item.Topping.ProductId) || item.Quantity <= 0)
                    continue;
                string key = item.Topping.ProductId.Trim().ToUpperInvariant();
                decimal cur;
                map.TryGetValue(key, out cur);
                map[key] = cur + item.Quantity;
            }
            return BuildSignatureString(map);
        }

        /// <summary>Định dạng hậu tố topping hiển thị khi trả món, ví dụ "+ Trân châu x2, + Thạch dừa".</summary>
        public static string FormatToppingsSuffix(IList<ServiceOrderLine> toppings)
        {
            if (toppings == null || toppings.Count == 0)
                return "";

            var parts = new List<string>(toppings.Count);
            for (int i = 0; i < toppings.Count; i++)
            {
                ServiceOrderLine ch = toppings[i];
                if (ch == null || ch.ComboQty <= 0m)
                    continue;
                string name = (ch.ItemName ?? "").Trim();
                if (name.Length == 0)
                    name = (ch.ProductId ?? "").Trim();
                if (ch.ComboQty == 1m)
                    parts.Add("+ " + name);
                else
                    parts.Add("+ " + name + " x" + FormatQty(ch.ComboQty));
            }
            return string.Join(", ", parts.ToArray());
        }

        /// <summary>
        /// Dựng lại <see cref="MilkTeaCupChoice"/> từ dòng ly và danh sách dòng hóa đơn theo bản chụp khai báo:
        /// size theo ProductId, topping theo dòng con, đường/đá tách từ Note so với các mức đã khai báo,
        /// phần còn lại làm ghi chú khách.
        /// </summary>
        public static MilkTeaCupChoice ParseCupChoice(
            ServiceOrderLine line,
            IList<ServiceOrderLine> lines,
            MilkTeaCatalogSnapshot catalog,
            IList<MilkTeaOption> fallbackOptions = null)
        {
            if (line == null)
                return null;

            MilkTeaProduct foundProduct = null;
            MilkTeaSize foundSize = null;
            var toppingById = new Dictionary<string, MilkTeaTopping>(StringComparer.Ordinal);
            var options = new List<MilkTeaOption>();

            if (catalog != null)
            {
                if (catalog.Products != null)
                {
                    for (int i = 0; i < catalog.Products.Count && foundSize == null; i++)
                    {
                        MilkTeaProduct p = catalog.Products[i];
                        if (p == null || p.Sizes == null)
                            continue;
                        for (int j = 0; j < p.Sizes.Count; j++)
                        {
                            MilkTeaSize s = p.Sizes[j];
                            if (s != null && string.Equals(s.ProductId, line.ProductId, StringComparison.Ordinal))
                            {
                                foundProduct = p;
                                foundSize = s;
                                break;
                            }
                        }
                    }
                }
                if (catalog.Toppings != null)
                {
                    for (int i = 0; i < catalog.Toppings.Count; i++)
                    {
                        MilkTeaTopping t = catalog.Toppings[i];
                        if (t != null && !string.IsNullOrEmpty(t.ProductId) && !toppingById.ContainsKey(t.ProductId))
                            toppingById[t.ProductId] = t;
                    }
                }
                if (catalog.Options != null && catalog.Options.Count > 0)
                    options.AddRange(catalog.Options);
            }

            if (options.Count == 0 && fallbackOptions != null)
                options.AddRange(fallbackOptions);

            if (foundSize == null)
            {
                foundSize = new MilkTeaSize
                {
                    ProductId = line.ProductId ?? "",
                    ProductName = line.ItemName ?? "",
                    SizeName = line.ItemName ?? "",
                    Price = line.UnitPrice,
                    ProductExists = true,
                    IsAvailable = true
                };
            }

            var choice = new MilkTeaCupChoice
            {
                Product = foundProduct,
                Size = foundSize,
                CupCount = line.Quantity > 0m ? line.Quantity : 1m
            };

            List<ServiceOrderLine> childLines = ToppingsOf(line, lines);
            var toppingTokens = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < childLines.Count; i++)
            {
                ServiceOrderLine ch = childLines[i];
                int qty = (int)Math.Round(ch.ComboQty, 0, MidpointRounding.AwayFromZero);
                if (qty <= 0 || string.IsNullOrEmpty(ch.ProductId))
                    continue;

                MilkTeaTopping top;
                if (!toppingById.TryGetValue(ch.ProductId, out top))
                {
                    top = new MilkTeaTopping
                    {
                        ProductId = ch.ProductId,
                        ProductName = ch.ItemName ?? "",
                        MaxPerCup = MilkTeaConstants.DefaultMaxToppingPerCup,
                        ProductExists = true,
                        IsAvailable = true
                    };
                }
                choice.Toppings.Add(new MilkTeaToppingChoice { Topping = top, Quantity = qty });
                AddExpectedToppingTokens(toppingTokens, top.ProductName, qty);
                AddExpectedToppingTokens(toppingTokens, ch.ItemName, qty);
            }

            ParseNoteTokens(choice, line.Note, options, toppingTokens);
            return choice;
        }

        // ------------------------------------------------------------------ Helpers

        private static string BuildSignatureString(Dictionary<string, decimal> map)
        {
            if (map.Count == 0)
                return "";

            var keys = new List<string>(map.Keys);
            keys.Sort(StringComparer.OrdinalIgnoreCase);
            var sb = new StringBuilder();
            for (int i = 0; i < keys.Count; i++)
            {
                if (i > 0)
                    sb.Append(';');
                string k = keys[i];
                sb.Append(k).Append('=').Append(FormatQty(map[k]));
            }
            return sb.ToString();
        }

        private static string FormatQty(decimal value)
        {
            return value.ToString("0.########", CultureInfo.InvariantCulture);
        }

        private static void AddExpectedToppingTokens(HashSet<string> set, string rawName, int qty)
        {
            string name = (rawName ?? "").Trim();
            if (name.Length == 0)
                return;
            if (qty > 1)
                set.Add("+ " + name + " x" + qty.ToString(CultureInfo.InvariantCulture));
            else
                set.Add("+ " + name);
        }

        /// <summary>
        /// Bộ tách ghi chú ly dùng chung duy nhất cho cả khôi phục hộp sửa ly (<see cref="ParseCupChoice"/>)
        /// và dựng tem dán ly (<see cref="CupLabelBuilder"/>).
        /// Khi <paramref name="knownToppingTokens"/> khác null, đối chiếu chính xác token topping từ dòng con;
        /// khi null, nhận diện token topping bằng đúng tiền tố "+ " do <see cref="MilkTeaCupCalculator.BuildNote"/> sinh ra.
        /// </summary>
        public static MilkTeaParsedNote ParseNote(
            string note,
            IList<MilkTeaOption> options,
            bool usesSugar = true,
            bool usesIce = true,
            HashSet<string> knownToppingTokens = null)
        {
            var result = new MilkTeaParsedNote();
            string raw = (note ?? "").Trim();
            if (raw.Length == 0)
                return result;

            string[] tokens = raw.Split(',');
            var customerParts = new List<string>();
            for (int i = 0; i < tokens.Length; i++)
            {
                string tok = tokens[i].Trim();
                if (tok.Length == 0)
                    continue;

                if (usesSugar && result.SugarOption == null)
                {
                    MilkTeaOption sugar = MatchOption(options, MilkTeaOptionGroupKind.Sugar, tok);
                    if (sugar != null)
                    {
                        result.SugarOption = sugar;
                        result.SugarText = FormatSugarDisplay((sugar.Name ?? "").Trim());
                        continue;
                    }
                }

                if (usesIce && result.IceOption == null)
                {
                    MilkTeaOption ice = MatchOption(options, MilkTeaOptionGroupKind.Ice, tok);
                    if (ice != null)
                    {
                        result.IceOption = ice;
                        result.IceText = (ice.Name ?? "").Trim();
                        continue;
                    }
                }

                if (knownToppingTokens != null)
                {
                    if (knownToppingTokens.Contains(tok))
                    {
                        result.ToppingTexts.Add(tok);
                        continue;
                    }
                }
                else if (tok.StartsWith("+ ", StringComparison.Ordinal))
                {
                    result.ToppingTexts.Add(tok);
                    continue;
                }

                customerParts.Add(tok);
            }

            result.CustomerNote = string.Join(", ", customerParts.ToArray());
            return result;
        }

        private static void ParseNoteTokens(
            MilkTeaCupChoice choice,
            string note,
            List<MilkTeaOption> options,
            HashSet<string> toppingTokens)
        {
            bool usesSugar = choice.Product == null || choice.Product.UsesSugar;
            bool usesIce = choice.Product == null || choice.Product.UsesIce;
            MilkTeaParsedNote parsed = ParseNote(note, options, usesSugar, usesIce, toppingTokens);
            choice.SugarOption = parsed.SugarOption;
            choice.IceOption = parsed.IceOption;
            choice.CustomerNote = parsed.CustomerNote;
        }

        private static MilkTeaOption MatchOption(IList<MilkTeaOption> options, MilkTeaOptionGroupKind group, string token)
        {
            if (options == null)
                return null;
            for (int i = 0; i < options.Count; i++)
            {
                MilkTeaOption opt = options[i];
                if (opt == null || opt.Group != group)
                    continue;
                string rawName = (opt.Name ?? "").Trim();
                if (rawName.Length == 0)
                    continue;
                if (string.Equals(token, rawName, StringComparison.OrdinalIgnoreCase))
                    return opt;
                if (group == MilkTeaOptionGroupKind.Sugar)
                {
                    string formatted = FormatSugarDisplay(rawName);
                    if (string.Equals(token, formatted, StringComparison.OrdinalIgnoreCase))
                        return opt;
                }
            }
            return null;
        }

        private static string FormatSugarDisplay(string rawName)
        {
            bool hasDigit = false;
            for (int i = 0; i < rawName.Length; i++)
            {
                if (rawName[i] >= '0' && rawName[i] <= '9')
                {
                    hasDigit = true;
                    break;
                }
            }
            if (hasDigit && !rawName.EndsWith(" đường", StringComparison.OrdinalIgnoreCase))
                return rawName + " đường";
            return rawName;
        }
    }
}
