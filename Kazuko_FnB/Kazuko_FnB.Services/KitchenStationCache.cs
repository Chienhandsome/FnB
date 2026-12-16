using System;
using System.Collections.Generic;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Services
{
    /// <summary>
    /// Ảnh chụp bất biến cấu hình trạm &amp; nhóm đã phân giải kế thừa nhóm cha cho một CSDL.
    /// </summary>
    public sealed class KitchenStationSnapshot
    {
        public List<KitchenStation> Stations { get; private set; }
        public Dictionary<string, KitchenStation> StationById { get; private set; }
        public Dictionary<string, ProductGroupStationSetting> ResolvedByGroupId { get; private set; }
        public string LoadError { get; private set; }

        public bool HasError
        {
            get { return !string.IsNullOrEmpty(LoadError); }
        }

        public KitchenStationSnapshot(
            List<KitchenStation> stations,
            Dictionary<string, ProductGroupStationSetting> resolvedByGroupId,
            string loadError)
        {
            Stations = stations ?? new List<KitchenStation>();
            StationById = new Dictionary<string, KitchenStation>(StringComparer.Ordinal);
            for (int i = 0; i < Stations.Count; i++)
            {
                KitchenStation s = Stations[i];
                if (s != null && !string.IsNullOrEmpty(s.Id))
                    StationById[s.Id] = s;
            }
            ResolvedByGroupId = resolvedByGroupId ?? new Dictionary<string, ProductGroupStationSetting>(StringComparer.Ordinal);
            LoadError = loadError;
        }

        /// <summary>Trạm mặc định đang dùng trong ảnh chụp hiện tại; null nếu không tồn tại hoặc ngừng dùng.</summary>
        public KitchenStation DefaultActiveStation
        {
            get
            {
                KitchenStation def;
                return StationById.TryGetValue(KitchenStationConstants.DefaultStationId, out def) && def != null && def.Active
                    ? def
                    : null;
            }
        }

        /// <summary>True nếu nhóm (hoặc nhóm cha gần nhất có đặt) đã tắt "Trạm in" (TRAMID = KHONG_IN, §6).</summary>
        public bool IsGroupNoPrint(string groupId)
        {
            string key = string.IsNullOrWhiteSpace(groupId) ? null : groupId.Trim();
            if (key == null)
                return false;
            ProductGroupStationSetting s;
            return ResolvedByGroupId.TryGetValue(key, out s)
                && s != null
                && KitchenStationConstants.IsNoPrintStation(s.StationId);
        }

        /// <summary>
        /// ID trạm đang dùng sau định tuyến cho nhóm (§2 &amp; §6):
        /// - Nhóm đã tắt "Trạm in" (trực tiếp hoặc kế thừa cha) → trả <see cref="KitchenStationConstants.NoPrintStationId"/>.
        /// - Nhóm có trạm hợp lệ hoặc rơi về trạm mặc định → trả ID trạm đang dùng.
        /// - Null chỉ khi không có trạm hợp lệ lẫn không có trạm mặc định.
        /// </summary>
        public string ResolveStationId(string groupId)
        {
            if (IsGroupNoPrint(groupId))
                return KitchenStationConstants.NoPrintStationId;
            KitchenStation st = ResolveActiveStation(groupId);
            return st != null ? st.Id : null;
        }

        /// <summary>
        /// Trạm đang dùng của nhóm (đã kế thừa nhóm cha):
        /// nhóm tắt "Trạm in" (KHONG_IN) → null (không rơi về trạm mặc định, §6);
        /// nhóm chưa gán, gán trạm tắt/không còn hoặc món không rõ nhóm → trạm mặc định (§2).
        /// </summary>
        public KitchenStation ResolveActiveStation(string groupId)
        {
            string key = string.IsNullOrWhiteSpace(groupId) ? null : groupId.Trim();
            if (key != null)
            {
                ProductGroupStationSetting s;
                if (ResolvedByGroupId.TryGetValue(key, out s) && s != null && !string.IsNullOrEmpty(s.StationId))
                {
                    if (KitchenStationConstants.IsNoPrintStation(s.StationId))
                        return null;
                    KitchenStation st;
                    if (StationById.TryGetValue(s.StationId, out st) && st != null && st.Active)
                        return st;
                }
            }
            return DefaultActiveStation;
        }

        /// <summary>Thuế suất riêng đã kế thừa cho nhóm (sẵn sàng cho đợt 2); null = theo thuế chung.</summary>
        public decimal? ResolveTaxRate(string groupId)
        {
            if (string.IsNullOrEmpty(groupId))
                return null;
            ProductGroupStationSetting s;
            return ResolvedByGroupId.TryGetValue(groupId, out s) ? s.TaxRate : null;
        }
    }

    /// <summary>
    /// Cache theo đường dẫn CSDL (giống <see cref="SystemConfig"/>) cho danh mục trạm và bảng nhóm → (trạm, thuế suất)
    /// đã kế thừa nhóm cha gần nhất có đặt (bản đồ cha từ <see cref="ProductGroupRepository.LoadParentMapIn"/>).
    /// Gọi <see cref="Invalidate"/> sau khi lưu trạm hoặc lưu nhóm.
    /// Lỗi đọc file phụ không văng ngoại lệ mà lưu lại trong <see cref="KitchenStationSnapshot.LoadError"/>.
    /// </summary>
    public static class KitchenStationCache
    {
        private static readonly object Lock = new object();
        private static KitchenStationSnapshot _snapshot;
        private static string _loadedFrom;

        public static void Invalidate()
        {
            lock (Lock)
            {
                _snapshot = null;
                _loadedFrom = null;
            }
        }

        /// <summary>Lấy ảnh chụp cấu hình trạm/nhóm cho <paramref name="databasePath"/> (mặc định <see cref="AppSession.DatabasePath"/>).</summary>
        public static KitchenStationSnapshot GetSnapshot(string databasePath = null)
        {
            string path = string.IsNullOrWhiteSpace(databasePath) ? AppSession.DatabasePath : databasePath;
            lock (Lock)
            {
                if (string.IsNullOrWhiteSpace(path))
                    return new KitchenStationSnapshot(null, null, null);

                if (_snapshot != null
                    && !_snapshot.HasError
                    && string.Equals(_loadedFrom, path, StringComparison.OrdinalIgnoreCase))
                {
                    return _snapshot;
                }

                KitchenStationSnapshot loaded = LoadFresh(path);
                if (!loaded.HasError && loaded.DefaultActiveStation != null)
                {
                    _snapshot = loaded;
                    _loadedFrom = path;
                }
                else
                {
                    // Không giữ cache khi lỗi đọc hoặc chưa tạo được trạm mặc định để khi file hết khóa thì F10 chạy ngay.
                    _snapshot = null;
                    _loadedFrom = null;
                }
                return loaded;
            }
        }

        /// <summary>Tra trạm chế biến đang dùng theo nhóm mặt hàng (đã kế thừa nhóm cha); null nếu không thuộc trạm nào.</summary>
        public static KitchenStation ResolveActiveStation(string groupId, string databasePath = null)
        {
            return GetSnapshot(databasePath).ResolveActiveStation(groupId);
        }

        /// <summary>Tra thuế suất riêng theo nhóm mặt hàng (đã kế thừa nhóm cha; đợt 2 sẽ gọi); null = theo thuế chung.</summary>
        public static decimal? ResolveTaxRate(string groupId, string databasePath = null)
        {
            KitchenStationSnapshot snap = GetSnapshot(databasePath);
            return snap.HasError ? null : snap.ResolveTaxRate(groupId);
        }

        /// <summary>
        /// Hàm thuần phân giải kế thừa nhóm cha gần nhất cho cả StationId và TaxRate (độc lập nhau).
        /// Dòng TR_NHOM mồ côi (nhóm không còn trong <paramref name="parentMap"/>) bị bỏ qua.
        /// </summary>
        public static Dictionary<string, ProductGroupStationSetting> ResolveGroupSettings(
            IDictionary<string, string> parentMap,
            IList<ProductGroupStationSetting> rawSettings)
        {
            var resolved = new Dictionary<string, ProductGroupStationSetting>(StringComparer.Ordinal);
            if (parentMap == null || parentMap.Count == 0 || rawSettings == null || rawSettings.Count == 0)
                return resolved;

            var direct = new Dictionary<string, ProductGroupStationSetting>(rawSettings.Count, StringComparer.Ordinal);
            for (int i = 0; i < rawSettings.Count; i++)
            {
                ProductGroupStationSetting row = rawSettings[i];
                if (row == null || string.IsNullOrEmpty(row.GroupId))
                    continue;
                if (!parentMap.ContainsKey(row.GroupId))
                    continue; // Bỏ qua dòng mồ côi khi nhóm đã bị xóa khỏi DATA.FDB (§1).
                direct[row.GroupId] = row;
            }

            foreach (string groupId in parentMap.Keys)
            {
                string stationId = null;
                decimal? taxRate = null;
                var visited = new HashSet<string>(StringComparer.Ordinal);
                string cur = groupId;

                while (!string.IsNullOrEmpty(cur) && visited.Add(cur))
                {
                    ProductGroupStationSetting own;
                    if (direct.TryGetValue(cur, out own))
                    {
                        if (stationId == null && !string.IsNullOrWhiteSpace(own.StationId))
                            stationId = own.StationId.Trim();
                        if (!taxRate.HasValue && own.TaxRate.HasValue)
                            taxRate = own.TaxRate;
                        if (stationId != null && taxRate.HasValue)
                            break;
                    }
                    string parentId;
                    if (!parentMap.TryGetValue(cur, out parentId) || string.IsNullOrWhiteSpace(parentId))
                        break;
                    cur = parentId.Trim();
                }

                if (stationId != null || taxRate.HasValue)
                {
                    resolved[groupId] = new ProductGroupStationSetting
                    {
                        GroupId = groupId,
                        StationId = stationId,
                        TaxRate = taxRate
                    };
                }
            }

            return resolved;
        }

        /// <summary>
        /// Tính giá trị TRAMID cần lưu vào TR_NHOM cho hộp sửa nhóm mặt hàng (docs/specs/tram-mac-dinh.md §6):
        /// - Tắt "Trạm in": nếu nhóm chưa đặt và cha đang tắt → giữ null (tiếp tục theo cha); ngược lại lưu KHONG_IN.
        /// - Bật "Trạm in" và có chọn trạm → lưu trạm đã chọn.
        /// - Bật "Trạm in" nhưng để trống trạm trong khi cha đang tắt → lưu TRAM_MAC_DINH để thắng kế thừa từ cha.
        /// - Bật "Trạm in", để trống trạm, cha không tắt → lưu null (chưa đặt).
        /// </summary>
        public static string ResolveGroupStationIdToSave(
            string initialOwnStationId,
            bool parentNoPrint,
            bool printEnabled,
            string selectedStationId)
        {
            string init = (initialOwnStationId ?? "").Trim();
            string sel = (selectedStationId ?? "").Trim();
            if (!printEnabled)
            {
                if (init.Length == 0 && parentNoPrint)
                    return null;
                return KitchenStationConstants.NoPrintStationId;
            }
            if (sel.Length > 0)
                return sel;
            if (parentNoPrint)
                return KitchenStationConstants.DefaultStationId;
            return null;
        }

        private static KitchenStationSnapshot LoadFresh(string databasePath)
        {
            List<KitchenStation> stations;
            List<ProductGroupStationSetting> rawSettings;
            try
            {
                var repo = new KitchenStationRepository(databasePath);
                stations = repo.LoadStations();
                rawSettings = repo.LoadAllGroupSettings();
            }
            catch (Exception ex)
            {
                string err = DatabaseMaintenanceService.ShortErrorMessage("Không mở được file trạm chế biến", ex);
                return new KitchenStationSnapshot(null, null, err);
            }

            Dictionary<string, string> parentMap;
            try
            {
                parentMap = DbHelper.Read(databasePath, conn => ProductGroupRepository.LoadParentMapIn(conn, null));
            }
            catch (Exception ex)
            {
                string err = DatabaseMaintenanceService.ShortErrorMessage("Không đọc được cây nhóm mặt hàng", ex);
                return new KitchenStationSnapshot(stations, null, err);
            }

            Dictionary<string, ProductGroupStationSetting> resolved = ResolveGroupSettings(parentMap, rawSettings);
            return new KitchenStationSnapshot(stations, resolved, null);
        }
    }
}
