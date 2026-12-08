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

        /// <summary>ID trạm đã kế thừa cho nhóm (có thể là trạm ngừng dùng); rỗng/null nếu không gán.</summary>
        public string ResolveStationId(string groupId)
        {
            if (string.IsNullOrEmpty(groupId))
                return null;
            ProductGroupStationSetting s;
            return ResolvedByGroupId.TryGetValue(groupId, out s) ? s.StationId : null;
        }

        /// <summary>Trạm đang dùng của nhóm (đã kế thừa nhóm cha); null nếu chưa gán hoặc trạm ngừng dùng.</summary>
        public KitchenStation ResolveActiveStation(string groupId)
        {
            string stationId = ResolveStationId(groupId);
            if (string.IsNullOrEmpty(stationId))
                return null;
            KitchenStation st;
            return StationById.TryGetValue(stationId, out st) && st.Active ? st : null;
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
                if (!loaded.HasError)
                {
                    _snapshot = loaded;
                    _loadedFrom = path;
                }
                else
                {
                    // Không giữ cache lỗi lâu dài để khi file phụ được khắc phục thì F10 chạy ngay không cần mở lại app.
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
