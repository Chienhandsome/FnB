using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Services
{
    /// <summary>
    /// Giao diện lưu/đọc cấu hình máy in bếp và danh sách máy in cài đặt trên máy.
    /// Selftest thay bằng bản bộ nhớ để kiểm mọi nhánh mà không đụng đĩa/registry hay máy in Windows thật.
    /// </summary>
    public interface IKitchenPrinterStore
    {
        List<string> GetInstalledPrinters();
        string GetConfiguredPrinter(string key);
        void SetConfiguredPrinter(string key, string printerName);
    }

    /// <summary>
    /// Lưu cấu hình máy in bếp vào file cục bộ trong %LOCALAPPDATA%\KazukoFnB\kitchen-printers.dat
    /// (thay thế EasyReg của app gốc mà không sửa registry hay CSDL).
    /// </summary>
    public sealed class FileKitchenPrinterStore : IKitchenPrinterStore
    {
        private readonly Func<List<string>> _installedPrintersProvider;
        private readonly string _filePath;

        public FileKitchenPrinterStore(Func<List<string>> installedPrintersProvider, string filePath = null)
        {
            _installedPrintersProvider = installedPrintersProvider;
            if (!string.IsNullOrWhiteSpace(filePath))
            {
                _filePath = filePath;
            }
            else
            {
                string dir = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "KazukoFnB");
                _filePath = Path.Combine(dir, "kitchen-printers.dat");
            }
        }

        public List<string> GetInstalledPrinters()
        {
            if (_installedPrintersProvider == null)
                return new List<string>();
            try
            {
                return _installedPrintersProvider() ?? new List<string>();
            }
            catch
            {
                return new List<string>();
            }
        }

        public string GetConfiguredPrinter(string key)
        {
            if (string.IsNullOrWhiteSpace(key))
                return "";
            Dictionary<string, string> map = LoadAll();
            string raw;
            if (!map.TryGetValue(key.Trim(), out raw) || string.IsNullOrWhiteSpace(raw))
                return "";
            List<string> installed = GetInstalledPrinters();
            for (int i = 0; i < installed.Count; i++)
            {
                if (string.Equals(installed[i], raw.Trim(), StringComparison.OrdinalIgnoreCase))
                    return installed[i];
            }
            return "";
        }

        public void SetConfiguredPrinter(string key, string printerName)
        {
            if (string.IsNullOrWhiteSpace(key))
                return;
            Dictionary<string, string> map = LoadAll();
            map[key.Trim()] = (printerName ?? "").Trim();
            SaveAll(map);
        }

        private Dictionary<string, string> LoadAll()
        {
            var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            try
            {
                if (!File.Exists(_filePath))
                    return map;
                string[] lines = File.ReadAllLines(_filePath, Encoding.UTF8);
                for (int i = 0; i < lines.Length; i++)
                {
                    string line = lines[i];
                    if (string.IsNullOrWhiteSpace(line))
                        continue;
                    int eq = line.IndexOf('=');
                    if (eq <= 0)
                        continue;
                    string k = line.Substring(0, eq).Trim();
                    string v = line.Substring(eq + 1).Trim();
                    if (k.Length > 0)
                        map[k] = v;
                }
            }
            catch
            {
            }
            return map;
        }

        private void SaveAll(Dictionary<string, string> map)
        {
            try
            {
                string dir = Path.GetDirectoryName(_filePath);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                    Directory.CreateDirectory(dir);
                var lines = new List<string>(map.Count);
                foreach (KeyValuePair<string, string> kv in map)
                    lines.Add(kv.Key + "=" + (kv.Value ?? ""));
                File.WriteAllLines(_filePath, lines.ToArray(), new UTF8Encoding(false));
            }
            catch
            {
            }
        }
    }

    /// <summary>
    /// Luật nghiệp vụ thuần (không SQL, không WinForms) cho in bếp/chế biến theo trạm chế biến
    /// (docs/specs/tram-che-bien/nghiep-vu.md §4) và phân tuyến máy in hóa đơn theo khu vực (goc-PrintInvoice).
    /// </summary>
    public static class KitchenPrintRules
    {
        public static string AreaInvoicePrinterKey(string areaId)
        {
            return "IN_HD_KV_" + (areaId ?? "");
        }

        /// <summary>
        /// Tính chênh lệch số lượng cần in xuống bếp (InCheBienTs.GetSqlInCheBien):
        /// cộng SL trên bill trừ SL đã ghi trong TINCHEBIEN, nhóm theo (Note, TenHang, LoaiDo, DonVi [, DonGia]),
        /// chỉ giữ các nhóm có |100 * SUM| > 1 (lệch hơn 0.01). SL dương = gọi thêm, SL âm = giảm/hủy.
        /// Khi gom, ưu tiên GroupId lấy từ dòng bill; dòng chỉ còn trong TINCHEBIEN (đã xóa khỏi bill) lấy GroupId tra theo tên hàng.
        /// </summary>
        public static List<KitchenPendingItem> ComputePendingItems(
            IList<KitchenRawLine> billLines,
            IList<KitchenRawLine> printedLines,
            bool includeUnitPrice)
        {
            var map = new Dictionary<string, KitchenPendingItem>(StringComparer.Ordinal);
            var order = new List<string>();

            Accumulate(map, order, billLines, 1m, includeUnitPrice, true);
            Accumulate(map, order, printedLines, -1m, includeUnitPrice, false);

            var result = new List<KitchenPendingItem>();
            for (int i = 0; i < order.Count; i++)
            {
                KitchenPendingItem item = map[order[i]];
                if (Math.Abs(100m * item.Quantity) > 1m)
                    result.Add(item);
            }
            return result;
        }

        private static void Accumulate(
            Dictionary<string, KitchenPendingItem> map,
            List<string> order,
            IList<KitchenRawLine> lines,
            decimal sign,
            bool includeUnitPrice,
            bool isBillLine)
        {
            if (lines == null)
                return;

            for (int i = 0; i < lines.Count; i++)
            {
                KitchenRawLine r = lines[i];
                if (r == null)
                    continue;
                string note = (r.Note ?? "").Trim();
                string name = (r.ItemName ?? "").Trim();
                string drinkType = string.IsNullOrEmpty(r.DrinkTypeId) ? ServicePrintConstants.DrinkTypeDrink : r.DrinkTypeId.Trim();
                string unitId = (r.UnitId ?? "").Trim();
                string groupId = (r.GroupId ?? "").Trim();
                string productId = (r.ProductId ?? "").Trim();
                decimal price = includeUnitPrice ? r.UnitPrice : 0m;
                string key = note + "\u001F" + name + "\u001F" + drinkType + "\u001F" + unitId
                    + (includeUnitPrice ? ("\u001F" + price.ToString(CultureInfo.InvariantCulture)) : "");

                KitchenPendingItem acc;
                if (!map.TryGetValue(key, out acc))
                {
                    acc = new KitchenPendingItem
                    {
                        ProductId = productId.Length > 0 ? productId : null,
                        ItemName = name,
                        Note = note,
                        UnitId = unitId,
                        UnitName = r.UnitName ?? "",
                        DrinkTypeId = drinkType,
                        GroupId = groupId,
                        UnitPrice = price,
                        Quantity = 0m
                    };
                    map[key] = acc;
                    order.Add(key);
                }
                else
                {
                    if (string.IsNullOrEmpty(acc.UnitName) && !string.IsNullOrEmpty(r.UnitName))
                        acc.UnitName = r.UnitName;
                    if (groupId.Length > 0 && (isBillLine || string.IsNullOrEmpty(acc.GroupId)))
                        acc.GroupId = groupId;
                    if (productId.Length > 0 && (isBillLine || string.IsNullOrEmpty(acc.ProductId)))
                        acc.ProductId = productId;
                }
                acc.Quantity += sign * r.Quantity;
            }
        }

        /// <summary>
        /// Phân nhóm các dòng cần in thành danh sách phiếu theo Trạm chế biến (nghiep-vu.md §4):
        /// - Mỗi trạm đang dùng có ít nhất 1 món → một <see cref="KitchenPrintBatch"/> (theo thứ tự trạm).
        /// - Món thuộc nhóm không gán trạm hoặc gán trạm ngừng dùng → bỏ qua, đếm vào <paramref name="skippedItemCount"/>.
        /// - Trạm có máy in chưa chọn hoặc không tồn tại trong <paramref name="installedPrinters"/> → đánh dấu
        ///   <see cref="KitchenPrintBatch.PrinterMissing"/> = true để UI tô cảnh báo và bỏ qua khi in, các trạm khác vẫn in.
        /// </summary>
        public static List<KitchenPrintBatch> BuildBatches(
            KitchenPrintSettings settings,
            IList<KitchenPendingItem> pendingItems,
            IList<KitchenStation> stations,
            Func<string, string> resolveStationIdForGroup,
            IList<string> installedPrinters,
            out int skippedItemCount)
        {
            skippedItemCount = 0;
            var batches = new List<KitchenPrintBatch>();
            if (settings == null || !settings.Enabled || pendingItems == null || pendingItems.Count == 0)
                return batches;

            var activeStations = new List<KitchenStation>();
            var activeById = new Dictionary<string, KitchenStation>(StringComparer.Ordinal);
            if (stations != null)
            {
                for (int i = 0; i < stations.Count; i++)
                {
                    KitchenStation st = stations[i];
                    if (st == null || !st.Active || string.IsNullOrEmpty(st.Id))
                        continue;
                    if (!activeById.ContainsKey(st.Id))
                    {
                        activeById[st.Id] = st;
                        activeStations.Add(st);
                    }
                }
            }

            var buckets = new Dictionary<string, List<KitchenPendingItem>>(StringComparer.Ordinal);
            for (int i = 0; i < pendingItems.Count; i++)
            {
                KitchenPendingItem item = pendingItems[i];
                if (item == null)
                    continue;
                string stationId = resolveStationIdForGroup != null ? resolveStationIdForGroup(item.GroupId) : null;
                if (string.IsNullOrEmpty(stationId) || !activeById.ContainsKey(stationId))
                {
                    skippedItemCount++;
                    continue;
                }
                List<KitchenPendingItem> list;
                if (!buckets.TryGetValue(stationId, out list))
                {
                    list = new List<KitchenPendingItem>();
                    buckets[stationId] = list;
                }
                list.Add(item);
            }

            var installedMap = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            if (installedPrinters != null)
            {
                for (int i = 0; i < installedPrinters.Count; i++)
                {
                    string p = (installedPrinters[i] ?? "").Trim();
                    if (p.Length > 0 && !installedMap.ContainsKey(p))
                        installedMap[p] = p;
                }
            }

            for (int i = 0; i < activeStations.Count; i++)
            {
                KitchenStation st = activeStations[i];
                List<KitchenPendingItem> items;
                if (!buckets.TryGetValue(st.Id, out items) || items.Count == 0)
                    continue;

                bool usesPaper = KdsRules.UsesPaper(st.DisplayMode);
                string rawPrinter = (st.PrinterName ?? "").Trim();
                string matchedPrinter = null;
                bool hasPrinter = usesPaper && rawPrinter.Length > 0 && installedMap.TryGetValue(rawPrinter, out matchedPrinter);

                string err = null;
                bool printerMissing = false;
                if (usesPaper && !hasPrinter)
                {
                    printerMissing = true;
                    err = rawPrinter.Length == 0
                        ? "Trạm \"" + st.Name + "\" chưa chọn máy in."
                        : "Trạm \"" + st.Name + "\": không tìm thấy máy in \"" + rawPrinter + "\" trên máy này.";
                }

                batches.Add(new KitchenPrintBatch
                {
                    StationId = st.Id,
                    Caption = st.Name ?? "",
                    DisplayMode = st.DisplayMode,
                    PrinterName = usesPaper ? (hasPrinter ? matchedPrinter : rawPrinter) : "",
                    Copies = Math.Max(1, Math.Min(5, st.Copies)),
                    PrinterMissing = printerMissing,
                    ErrorMessage = err,
                    Items = items
                });
            }

            return batches;
        }

        /// <summary>
        /// Phân tuyến máy in hóa đơn theo cấu hình InHoaDonTheoKhuVuc (goc-PrintInvoice-nhahang.cs.txt dòng 55–66 &amp; 180–184).
        /// </summary>
        public static string ResolveInvoicePrinter(
            InvoiceAreaPrintMode mode,
            bool isTempPrint,
            bool isReprint,
            string defaultPrinter,
            string areaPrinter,
            out string secondCopyPrinter)
        {
            secondCopyPrinter = null;
            string def = (defaultPrinter ?? "").Trim();
            string area = string.IsNullOrWhiteSpace(areaPrinter) ? def : areaPrinter.Trim();

            if (mode == InvoiceAreaPrintMode.ByArea)
                return area;
            if (mode == InvoiceAreaPrintMode.TempByAreaBillAtCounter && isTempPrint)
                return area;
            if (mode == InvoiceAreaPrintMode.OneAtCounterOneByArea && !isReprint && !string.IsNullOrWhiteSpace(areaPrinter))
                secondCopyPrinter = area;
            return def;
        }
    }
}
