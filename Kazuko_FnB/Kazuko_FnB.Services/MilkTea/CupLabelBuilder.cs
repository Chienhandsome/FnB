using System;
using System.Collections.Generic;
using System.Globalization;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Services.MilkTea
{
    /// <summary>
    /// Dựng danh sách tem dán ly từ kế hoạch in bếp (<see cref="KitchenPrintPlan"/>) hoặc từ một dòng ly khi in lại
    /// (thuần nghiệp vụ, không đụng giao diện hay máy in; docs/specs/kivaro-tra-sua/nghiep-vu.md §6, giao-dien.md §3).
    /// Tách đường, đá, topping, ghi chú từ Note bằng đúng <see cref="MilkTeaLineRules.ParseNote"/>.
    /// </summary>
    public static class CupLabelBuilder
    {
        /// <summary>
        /// Dựng kế hoạch ra tem và phần món vẫn phải ra phiếu giấy cho từng batch trong <paramref name="plan"/>.
        /// Đánh số i/N liên tục trên CẢ lần gửi (mọi trạm ra tem trong plan).
        /// </summary>
        public static CupLabelPlan Build(
            KitchenPrintPlan plan,
            MilkTeaCatalogSnapshot catalog,
            IDictionary<string, StationLabelSetting> settingsByStation,
            DateTime printedAt)
        {
            var result = new CupLabelPlan();
            if (plan == null || plan.Batches == null || plan.Batches.Count == 0)
                return result;

            Dictionary<string, SizeLookup> sizeMap = IndexSizes(catalog);
            IList<MilkTeaOption> options = ResolveOptions(catalog);
            string headerLeft = FormatHeaderLeft(plan.AreaId, plan.TableName, plan.BillName);
            string timeText = FormatPrintedTime(printedAt);
            var allLabels = new List<CupLabelData>();

            for (int b = 0; b < plan.Batches.Count; b++)
            {
                KitchenPrintBatch batch = plan.Batches[b];
                if (batch == null)
                    continue;

                string stationId = (batch.StationId ?? "").Trim();
                StationLabelSetting setting = ResolveSetting(settingsByStation, stationId);
                var batchPlan = new CupLabelBatchPlan
                {
                    StationId = stationId,
                    Setting = setting
                };

                if (batch.Items != null)
                {
                    for (int i = 0; i < batch.Items.Count; i++)
                    {
                        KitchenPendingItem item = batch.Items[i];
                        if (item == null)
                            continue;

                        if (!setting.UsesLabel)
                        {
                            batchPlan.PaperItems.Add(item);
                            continue;
                        }

                        SizeLookup sizeMatch;
                        bool isDeclaredCup = TryMatchDeclaredSize(sizeMap, item.ProductId, out sizeMatch);
                        if (!isDeclaredCup || item.Quantity <= 0m)
                        {
                            // Món không phải size trà sữa hoặc dòng giảm/hủy (SL <= 0): không ra tem, vẫn ra phiếu.
                            batchPlan.PaperItems.Add(item);
                            continue;
                        }

                        int count = ComputeLabelCount(item.Quantity);
                        decimal unitPrice = item.UnitPrice > 0m ? item.UnitPrice : item.BillUnitPrice;
                        CupLabelData template = CreateLabelData(
                            stationId,
                            batch.Caption,
                            setting,
                            headerLeft,
                            sizeMatch,
                            item.ItemName,
                            item.Note,
                            options,
                            unitPrice,
                            printedAt,
                            timeText);

                        batchPlan.LabeledItems.Add(item);
                        for (int c = 0; c < count; c++)
                        {
                            CupLabelData copy = CloneLabel(template);
                            batchPlan.Labels.Add(copy);
                            allLabels.Add(copy);
                        }

                        if (setting.OutputMode == CupLabelOutputMode.Both)
                            batchPlan.PaperItems.Add(item);
                    }
                }

                result.Batches.Add(batchPlan);
                if (stationId.Length > 0 && !result.ByStationId.ContainsKey(stationId))
                    result.ByStationId[stationId] = batchPlan;
            }

            int total = allLabels.Count;
            result.TotalLabels = total;
            for (int i = 0; i < total; i++)
            {
                allLabels[i].Index = i + 1;
                allLabels[i].TotalCount = total;
            }

            return result;
        }

        /// <summary>Dựng danh sách tem cho thao tác "In lại tem" của một dòng ly đang chọn (đánh số 1/N của riêng dòng đó).</summary>
        public static List<CupLabelData> BuildForReprint(
            ServiceOrderHeader bill,
            ServiceOrderLine line,
            MilkTeaCatalogSnapshot catalog,
            StationLabelSetting setting,
            string stationName,
            DateTime printedAt)
        {
            var labels = new List<CupLabelData>();
            if (bill == null || line == null || line.Quantity <= 0m)
                return labels;

            StationLabelSetting effective = setting ?? StationLabelSetting.CreateDefault("");
            Dictionary<string, SizeLookup> sizeMap = IndexSizes(catalog);
            SizeLookup sizeMatch;
            TryMatchDeclaredSize(sizeMap, line.ProductId, out sizeMatch);

            IList<MilkTeaOption> options = ResolveOptions(catalog);
            string headerLeft = FormatHeaderLeft(bill.AreaId, bill.TableName, bill.Name);
            string timeText = FormatPrintedTime(printedAt);
            int count = ComputeLabelCount(line.Quantity);

            CupLabelData template = CreateLabelData(
                effective.StationId,
                stationName,
                effective,
                headerLeft,
                sizeMatch,
                line.ItemName,
                line.Note,
                options,
                line.UnitPrice,
                printedAt,
                timeText);

            for (int i = 0; i < count; i++)
            {
                CupLabelData copy = CloneLabel(template);
                copy.Index = i + 1;
                copy.TotalCount = count;
                labels.Add(copy);
            }
            return labels;
        }

        /// <summary>Dựng một tem mẫu dùng cho nút "In thử tem" trong hộp sửa trạm chế biến.</summary>
        public static CupLabelData BuildSampleLabel(string stationName, StationLabelSetting setting, DateTime printedAt)
        {
            StationLabelSetting effective = setting ?? StationLabelSetting.CreateDefault("");
            string stLabel = string.IsNullOrWhiteSpace(stationName) ? "Trạm" : stationName.Trim();
            return new CupLabelData
            {
                StationId = effective.StationId ?? "",
                StationName = stLabel,
                LabelSize = effective.LabelSize,
                LabelPrinterName = effective.LabelPrinterName ?? "",
                ShowPrice = effective.ShowPrice,
                HeaderLeft = "#001",
                Index = 1,
                TotalCount = 1,
                ProductTitle = "TRÀ SỮA TRUYỀN THỐNG (L)",
                OptionsLine = "50% đường, Ít đá",
                ToppingsLine = "+ Trân châu x2, + Thạch dừa",
                NoteLine = "Ghi chú: In thử — " + stLabel,
                UnitPrice = 48000m,
                PriceText = effective.ShowPrice ? FormatPrice(48000m) : "",
                PrintedAt = printedAt,
                TimeText = FormatPrintedTime(printedAt)
            };
        }

        /// <summary>Số tem mỗi món = làm tròn LÊN số lượng dương; SL &lt;= 0 trả 0.</summary>
        public static int ComputeLabelCount(decimal quantity)
        {
            if (quantity <= 0m)
                return 0;
            return (int)Math.Ceiling(quantity);
        }

        /// <summary>Dòng 1 trái: bàn thuộc khu vực Tại quầy thì "#NNN" từ số hóa đơn; đơn bàn thì tên bàn.</summary>
        public static string FormatHeaderLeft(string areaId, string tableName, string billName)
        {
            if (string.Equals((areaId ?? "").Trim(), MilkTeaConstants.CounterAreaId, StringComparison.OrdinalIgnoreCase))
                return FormatCounterOrderNumber(billName);
            string tbl = (tableName ?? "").Trim();
            if (tbl.Length > 0)
                return tbl;
            return (billName ?? "").Trim();
        }

        /// <summary>Lấy 3 chữ số ở cuối số hóa đơn (thiếu thì thêm '0' bên trái), thêm tiền tố "#" (vd. "#027").</summary>
        public static string FormatCounterOrderNumber(string billName)
        {
            string s = (billName ?? "").Trim();
            int end = s.Length - 1;
            while (end >= 0 && !char.IsDigit(s[end]))
                end--;
            if (end < 0)
                return "#000";

            int start = end;
            while (start > 0 && char.IsDigit(s[start - 1]))
                start--;
            string digits = s.Substring(start, end - start + 1);
            if (digits.Length > 3)
                digits = digits.Substring(digits.Length - 3);
            else if (digits.Length < 3)
                digits = digits.PadLeft(3, '0');
            return "#" + digits;
        }

        /// <summary>Kiểm tra mặt hàng có nằm trong danh sách size trà sữa đã khai báo của catalog hay không.</summary>
        public static bool IsDeclaredMilkTeaSize(MilkTeaCatalogSnapshot catalog, string productId)
        {
            if (catalog == null || catalog.Products == null || string.IsNullOrWhiteSpace(productId))
                return false;
            string pid = productId.Trim();
            for (int i = 0; i < catalog.Products.Count; i++)
            {
                MilkTeaProduct p = catalog.Products[i];
                if (p == null || p.Sizes == null)
                    continue;
                for (int j = 0; j < p.Sizes.Count; j++)
                {
                    MilkTeaSize sz = p.Sizes[j];
                    if (sz != null && string.Equals((sz.ProductId ?? "").Trim(), pid, StringComparison.Ordinal))
                        return true;
                }
            }
            return false;
        }

        // ------------------------------------------------------------------ Helpers

        private sealed class SizeLookup
        {
            public MilkTeaProduct Product;
            public MilkTeaSize Size;
        }

        private static Dictionary<string, SizeLookup> IndexSizes(MilkTeaCatalogSnapshot catalog)
        {
            var map = new Dictionary<string, SizeLookup>(StringComparer.Ordinal);
            if (catalog == null || catalog.Products == null)
                return map;
            for (int i = 0; i < catalog.Products.Count; i++)
            {
                MilkTeaProduct p = catalog.Products[i];
                if (p == null || p.Sizes == null)
                    continue;
                for (int j = 0; j < p.Sizes.Count; j++)
                {
                    MilkTeaSize sz = p.Sizes[j];
                    string pid = sz != null ? (sz.ProductId ?? "").Trim() : "";
                    if (pid.Length > 0 && !map.ContainsKey(pid))
                        map[pid] = new SizeLookup { Product = p, Size = sz };
                }
            }
            return map;
        }

        private static bool TryMatchDeclaredSize(
            Dictionary<string, SizeLookup> sizeMap,
            string productId,
            out SizeLookup match)
        {
            match = null;
            string pid = (productId ?? "").Trim();
            return pid.Length > 0 && sizeMap.TryGetValue(pid, out match);
        }

        private static IList<MilkTeaOption> ResolveOptions(MilkTeaCatalogSnapshot catalog)
        {
            if (catalog != null && catalog.Options != null && catalog.Options.Count > 0)
                return catalog.Options;
            return MilkTeaStore.BuildDefaultOptions();
        }

        private static StationLabelSetting ResolveSetting(
            IDictionary<string, StationLabelSetting> map,
            string stationId)
        {
            StationLabelSetting setting;
            if (map != null && stationId.Length > 0 && map.TryGetValue(stationId, out setting) && setting != null)
                return setting;
            return StationLabelSetting.CreateDefault(stationId);
        }

        private static CupLabelData CreateLabelData(
            string stationId,
            string stationName,
            StationLabelSetting setting,
            string headerLeft,
            SizeLookup sizeMatch,
            string fallbackItemName,
            string rawNote,
            IList<MilkTeaOption> options,
            decimal unitPrice,
            DateTime printedAt,
            string timeText)
        {
            string title = FormatProductTitle(sizeMatch, fallbackItemName);
            bool usesSugar = sizeMatch == null || sizeMatch.Product == null || sizeMatch.Product.UsesSugar;
            bool usesIce = sizeMatch == null || sizeMatch.Product == null || sizeMatch.Product.UsesIce;
            MilkTeaParsedNote parsed = MilkTeaLineRules.ParseNote(rawNote, options, usesSugar, usesIce);

            var optParts = new List<string>(2);
            if (!string.IsNullOrEmpty(parsed.SugarText))
                optParts.Add(parsed.SugarText);
            if (!string.IsNullOrEmpty(parsed.IceText))
                optParts.Add(parsed.IceText);

            string optionsLine = string.Join(", ", optParts.ToArray());
            string toppingsLine = parsed.ToppingTexts.Count > 0
                ? string.Join(", ", parsed.ToppingTexts.ToArray())
                : "";
            string noteLine = !string.IsNullOrWhiteSpace(parsed.CustomerNote)
                ? "Ghi chú: " + parsed.CustomerNote.Trim()
                : "";

            return new CupLabelData
            {
                StationId = stationId ?? "",
                StationName = stationName ?? "",
                LabelSize = setting.LabelSize,
                LabelPrinterName = setting.LabelPrinterName ?? "",
                ShowPrice = setting.ShowPrice,
                HeaderLeft = headerLeft,
                ProductTitle = title,
                OptionsLine = optionsLine,
                ToppingsLine = toppingsLine,
                NoteLine = noteLine,
                UnitPrice = unitPrice,
                PriceText = setting.ShowPrice ? FormatPrice(unitPrice) : "",
                PrintedAt = printedAt,
                TimeText = timeText
            };
        }

        private static string FormatProductTitle(SizeLookup match, string fallbackItemName)
        {
            if (match != null && match.Product != null && match.Size != null)
            {
                string prodName = (match.Product.Name ?? "").Trim();
                string sizeName = (match.Size.SizeName ?? "").Trim();
                if (prodName.Length > 0 && sizeName.Length > 0)
                    return prodName.ToUpper(AppCulture.Vi) + " (" + sizeName + ")";
                if (prodName.Length > 0)
                    return prodName.ToUpper(AppCulture.Vi);
            }
            return (fallbackItemName ?? "").Trim();
        }

        private static string FormatPrice(decimal price)
        {
            return NumberInput.FormatForDisplay(price, 0, true);
        }

        private static string FormatPrintedTime(DateTime dt)
        {
            return dt.ToString("dd/MM HH:mm", CultureInfo.InvariantCulture);
        }

        private static CupLabelData CloneLabel(CupLabelData src)
        {
            return new CupLabelData
            {
                StationId = src.StationId,
                StationName = src.StationName,
                LabelSize = src.LabelSize,
                LabelPrinterName = src.LabelPrinterName,
                ShowPrice = src.ShowPrice,
                HeaderLeft = src.HeaderLeft,
                Index = src.Index,
                TotalCount = src.TotalCount,
                ProductTitle = src.ProductTitle,
                OptionsLine = src.OptionsLine,
                ToppingsLine = src.ToppingsLine,
                NoteLine = src.NoteLine,
                UnitPrice = src.UnitPrice,
                PriceText = src.PriceText,
                PrintedAt = src.PrintedAt,
                TimeText = src.TimeText
            };
        }
    }
}
