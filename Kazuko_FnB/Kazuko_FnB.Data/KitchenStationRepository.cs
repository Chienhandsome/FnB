using System;
using System.Collections.Generic;
using System.Data;
using System.Diagnostics;
using FirebirdSql.Data.FirebirdClient;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Data
{
    /// <summary>
    /// Đọc/ghi danh mục trạm chế biến (TR_TRAM) và gán nhóm/thuế suất (TR_NHOM) trong file phụ &lt;CSDL&gt;_TRAM.FDB.
    /// Đọc khi file chưa tồn tại trả danh sách rỗng và KHÔNG tạo file; chỉ tạo file khi GHI.
    /// Mọi câu SQL tham số hóa.
    /// </summary>
    public sealed class KitchenStationRepository
    {
        private readonly string _mainDatabasePath;
        private readonly string _storePath;

        public KitchenStationRepository(string mainDatabasePath)
        {
            if (string.IsNullOrWhiteSpace(mainDatabasePath))
                throw new ArgumentException("Thiếu đường dẫn CSDL chính.", "mainDatabasePath");
            _mainDatabasePath = mainDatabasePath;
            _storePath = KitchenStationStore.PathFor(mainDatabasePath);
        }

        public string StorePath
        {
            get { return _storePath; }
        }

        // ------------------------------------------------------------------ TR_TRAM

        /// <summary>
        /// Đọc toàn bộ trạm sắp theo THUTU, TEN. Tự bảo đảm có trạm mặc định TRAM_MAC_DINH (tạo file _TRAM.FDB nếu cần);
        /// nếu tạo lỗi (file khóa/không ghi được) thì không văng và không chặn đọc trạm hiện có.
        /// </summary>
        public List<KitchenStation> LoadStations()
        {
            List<KitchenStation> existing = null;
            if (KitchenStationStore.EnsureUpgradedIfExists(_mainDatabasePath))
                existing = DbHelper.Read(_storePath, conn => LoadStationsIn(conn, null));

            if (existing != null && ContainsDefaultStation(existing))
                return existing;

            if (KitchenStationStore.TryEnsureDefaultStation(_mainDatabasePath)
                && KitchenStationStore.EnsureUpgradedIfExists(_mainDatabasePath))
            {
                try
                {
                    return DbHelper.Read(_storePath, conn => LoadStationsIn(conn, null));
                }
                catch (Exception ex)
                {
                    Trace.TraceWarning("KitchenStationRepository reload after ensure failed: " + ex.Message);
                }
            }

            return existing ?? new List<KitchenStation>();
        }

        /// <summary>Đọc một trạm theo ID; null nếu không có hoặc file chưa tồn tại.</summary>
        public KitchenStation LoadStation(string id)
        {
            if (string.IsNullOrWhiteSpace(id) || !KitchenStationStore.EnsureUpgradedIfExists(_mainDatabasePath))
                return null;
            return DbHelper.Read(_storePath, conn =>
            {
                DataTable dt = DbHelper.Table(conn, null,
                    "SELECT ID, TEN, MAYIN, SOLIEN, DANGDUNG, THUTU, HIENTHI FROM TR_TRAM WHERE ID = @I",
                    "@I", id);
                return dt.Rows.Count == 0 ? null : StationFrom(dt.Rows[0]);
            });
        }

        /// <summary>Kiểm tra trùng tên trạm (bỏ khoảng trắng đầu/cuối, không phân biệt hoa thường).</summary>
        public bool IsStationNameTaken(string name, string excludeId)
        {
            string norm = NormalizeName(name);
            if (norm.Length == 0 || !KitchenStationStore.EnsureUpgradedIfExists(_mainDatabasePath))
                return false;
            return DbHelper.Read(_storePath, conn => IsStationNameTakenIn(conn, null, norm, excludeId));
        }

        /// <summary>
        /// Thêm mới hoặc cập nhật một trạm chế biến trong một transaction. Tạo file phụ nếu chưa có.
        /// Trả ID đã lưu hoặc null kèm <paramref name="errorMessage"/> nếu dữ liệu không hợp lệ / trùng tên.
        /// </summary>
        public string SaveStation(KitchenStation station, out string errorMessage)
        {
            errorMessage = null;
            if (station == null)
            {
                errorMessage = "Không có dữ liệu trạm chế biến.";
                return null;
            }
            if (KitchenStationConstants.IsDefaultStation(station.Id) && !station.Active)
            {
                errorMessage = "Không thể tắt \"Đang dùng\" của trạm chế biến mặc định.";
                return null;
            }
            string name = NormalizeName(station.Name);
            if (name.Length == 0)
            {
                errorMessage = "Tên trạm không được để trống.";
                return null;
            }
            if (name.Length > 200)
                name = name.Substring(0, 200);

            KitchenDisplayMode displayMode = NormalizeDisplayMode((int)station.DisplayMode);
            int copies = station.Copies;
            if (displayMode == KitchenDisplayMode.Screen)
            {
                if (copies < 1 || copies > 5)
                    copies = 1;
            }
            else if (copies < 1 || copies > 5)
            {
                errorMessage = "Số liên phải từ 1 đến 5.";
                return null;
            }

            string printer = (station.PrinterName ?? "").Trim();
            if (printer.Length > 300)
                printer = printer.Substring(0, 300);

            KitchenStationStore.EnsureCreated(_mainDatabasePath);

            bool isNew = string.IsNullOrEmpty(station.Id);
            string savedId = null;
            string error = null;

            DbHelper.InTransaction(_storePath, (conn, tx) =>
            {
                if (IsStationNameTakenIn(conn, tx, name, station.Id))
                {
                    error = "Tên trạm \"" + name + "\" đã tồn tại.";
                    return;
                }

                if (isNew)
                {
                    string newId = DbHelper.NewId();
                    int nextOrder = station.SortOrder > 0
                        ? station.SortOrder
                        : DbHelper.Int(DbHelper.Scalar(conn, tx, "SELECT COALESCE(MAX(THUTU), 0) + 1 FROM TR_TRAM"));
                    DbHelper.Exec(conn, tx,
                        "INSERT INTO TR_TRAM (ID, TEN, MAYIN, SOLIEN, DANGDUNG, THUTU, HIENTHI) " +
                        "VALUES (@ID, @TEN, @MAYIN, @SOLIEN, @DANGDUNG, @THUTU, @HIENTHI)",
                        "@ID", newId,
                        "@TEN", name,
                        "@MAYIN", printer,
                        "@SOLIEN", copies,
                        "@DANGDUNG", station.Active ? 1 : 0,
                        "@THUTU", nextOrder,
                        "@HIENTHI", (int)displayMode);
                    station.Id = newId;
                    station.Name = name;
                    station.PrinterName = printer;
                    station.Copies = copies;
                    station.DisplayMode = displayMode;
                    station.SortOrder = nextOrder;
                    savedId = newId;
                }
                else
                {
                    int updated = DbHelper.Exec(conn, tx,
                        "UPDATE TR_TRAM SET TEN = @TEN, MAYIN = @MAYIN, SOLIEN = @SOLIEN, DANGDUNG = @DANGDUNG, HIENTHI = @HIENTHI " +
                        "WHERE ID = @ID",
                        "@ID", station.Id,
                        "@TEN", name,
                        "@MAYIN", printer,
                        "@SOLIEN", copies,
                        "@DANGDUNG", station.Active ? 1 : 0,
                        "@HIENTHI", (int)displayMode);
                    if (updated == 0)
                    {
                        error = "Trạm chế biến không còn tồn tại.";
                        return;
                    }
                    station.Name = name;
                    station.PrinterName = printer;
                    station.Copies = copies;
                    station.DisplayMode = displayMode;
                    savedId = station.Id;
                }
            });

            errorMessage = error;
            return error == null ? savedId : null;
        }

        /// <summary>Đếm số dòng TR_NHOM đang gán cho trạm (chưa lọc nhóm mồ côi).</summary>
        public int CountAssignedGroups(string stationId)
        {
            if (string.IsNullOrWhiteSpace(stationId) || !KitchenStationStore.EnsureUpgradedIfExists(_mainDatabasePath))
                return 0;
            return DbHelper.Read(_storePath, conn =>
                DbHelper.Int(DbHelper.Scalar(conn, null,
                    "SELECT COUNT(*) FROM TR_NHOM WHERE TRAMID = @S", "@S", stationId)));
        }

        /// <summary>Danh sách ID nhóm mặt hàng trong TR_NHOM đang gán cho trạm (để đối chiếu nhóm còn tồn tại ở DATA.FDB).</summary>
        public List<string> LoadAssignedGroupIds(string stationId)
        {
            var ids = new List<string>();
            if (string.IsNullOrWhiteSpace(stationId) || !KitchenStationStore.EnsureUpgradedIfExists(_mainDatabasePath))
                return ids;
            return DbHelper.Read(_storePath, conn =>
            {
                DataTable dt = DbHelper.Table(conn, null,
                    "SELECT DNHOMMATHANGID FROM TR_NHOM WHERE TRAMID = @S", "@S", stationId);
                foreach (DataRow r in dt.Rows)
                {
                    string gid = DbHelper.Str(r["DNHOMMATHANGID"]);
                    if (!string.IsNullOrEmpty(gid))
                        ids.Add(gid);
                }
                return ids;
            });
        }

        /// <summary>
        /// Xóa hẳn trạm. Nếu truyền <paramref name="activeGroupIds"/>, chỉ chặn khi còn nhóm đang tồn tại ở DATA.FDB gán trạm này
        /// (bỏ qua dòng mồ côi và tự dọn TRAMID ở dòng mồ côi khi xóa). Trả null nếu xóa thành công.
        /// </summary>
        public string DeleteStation(string stationId, ICollection<string> activeGroupIds = null)
        {
            if (string.IsNullOrWhiteSpace(stationId))
                return "Chưa chọn trạm để xóa.";
            if (KitchenStationConstants.IsDefaultStation(stationId))
                return "Không thể xóa trạm chế biến mặc định.";
            if (!KitchenStationStore.EnsureUpgradedIfExists(_mainDatabasePath))
                return "Trạm chế biến không còn tồn tại.";

            string error = null;
            DbHelper.InTransaction(_storePath, (conn, tx) =>
            {
                DataTable refs = DbHelper.Table(conn, tx,
                    "SELECT DNHOMMATHANGID FROM TR_NHOM WHERE TRAMID = @S", "@S", stationId);
                int activeCount = 0;
                if (activeGroupIds == null)
                {
                    activeCount = refs.Rows.Count;
                }
                else
                {
                    var activeSet = activeGroupIds as HashSet<string>
                        ?? new HashSet<string>(activeGroupIds, StringComparer.Ordinal);
                    foreach (DataRow r in refs.Rows)
                    {
                        string gid = DbHelper.Str(r["DNHOMMATHANGID"]) ?? "";
                        if (activeSet.Contains(gid))
                            activeCount++;
                    }
                }

                if (activeCount > 0)
                {
                    error = "Không thể xóa trạm vì đang có " + activeCount + " nhóm mặt hàng được gán vào trạm này.";
                    return;
                }

                // Dọn tham chiếu mồ côi (nếu có) trước khi xóa trạm.
                if (refs.Rows.Count > 0)
                {
                    DbHelper.Exec(conn, tx,
                        "UPDATE TR_NHOM SET TRAMID = NULL WHERE TRAMID = @S", "@S", stationId);
                    DbHelper.Exec(conn, tx,
                        "DELETE FROM TR_NHOM WHERE TRAMID IS NULL AND THUESUAT IS NULL");
                }

                int deleted = DbHelper.Exec(conn, tx,
                    "DELETE FROM TR_TRAM WHERE ID = @I", "@I", stationId);
                if (deleted == 0)
                    error = "Trạm chế biến không còn tồn tại.";
            });
            return error;
        }

        /// <summary>Đổi thứ tự hiển thị của trạm lên (-1) hoặc xuống (+1). Trả true nếu có thay đổi.</summary>
        public bool MoveStation(string stationId, int delta)
        {
            if (string.IsNullOrWhiteSpace(stationId) || delta == 0 || !KitchenStationStore.EnsureUpgradedIfExists(_mainDatabasePath))
                return false;

            bool moved = false;
            DbHelper.InTransaction(_storePath, (conn, tx) =>
            {
                List<KitchenStation> list = LoadStationsIn(conn, tx);
                int idx = list.FindIndex(s => string.Equals(s.Id, stationId, StringComparison.Ordinal));
                int target = idx + (delta < 0 ? -1 : 1);
                if (idx < 0 || target < 0 || target >= list.Count)
                    return;

                KitchenStation tmp = list[idx];
                list[idx] = list[target];
                list[target] = tmp;

                for (int i = 0; i < list.Count; i++)
                {
                    int newOrder = i + 1;
                    DbHelper.Exec(conn, tx,
                        "UPDATE TR_TRAM SET THUTU = @O WHERE ID = @I",
                        "@O", newOrder, "@I", list[i].Id);
                }
                moved = true;
            });
            return moved;
        }

        // ------------------------------------------------------------------ TR_NHOM

        /// <summary>Đọc cấu hình trạm &amp; thuế suất của một nhóm; null nếu chưa đặt hoặc file chưa có.</summary>
        public ProductGroupStationSetting LoadGroupSetting(string groupId)
        {
            if (string.IsNullOrWhiteSpace(groupId) || !KitchenStationStore.EnsureUpgradedIfExists(_mainDatabasePath))
                return null;
            return DbHelper.Read(_storePath, conn =>
            {
                DataTable dt = DbHelper.Table(conn, null,
                    "SELECT DNHOMMATHANGID, TRAMID, THUESUAT FROM TR_NHOM WHERE DNHOMMATHANGID = @G",
                    "@G", groupId);
                return dt.Rows.Count == 0 ? null : GroupSettingFrom(dt.Rows[0]);
            });
        }

        /// <summary>Đọc toàn bộ bảng TR_NHOM. File chưa có trả danh sách rỗng (không tạo file).</summary>
        public List<ProductGroupStationSetting> LoadAllGroupSettings()
        {
            if (!KitchenStationStore.EnsureUpgradedIfExists(_mainDatabasePath))
                return new List<ProductGroupStationSetting>();
            return DbHelper.Read(_storePath, conn =>
            {
                DataTable dt = DbHelper.Table(conn, null,
                    "SELECT DNHOMMATHANGID, TRAMID, THUESUAT FROM TR_NHOM");
                var list = new List<ProductGroupStationSetting>(dt.Rows.Count);
                foreach (DataRow r in dt.Rows)
                    list.Add(GroupSettingFrom(r));
                return list;
            });
        }

        /// <summary>
        /// Lưu một dòng TR_NHOM. Nếu cả StationId và TaxRate đều trống: xóa dòng nếu file đã có, không tạo file mới.
        /// Nếu có giá trị: tạo file phụ nếu chưa có rồi upsert trong một transaction.
        /// </summary>
        public void SaveGroupSetting(ProductGroupStationSetting setting)
        {
            if (setting == null || string.IsNullOrWhiteSpace(setting.GroupId))
                return;

            string groupId = setting.GroupId.Trim();
            string stationId = string.IsNullOrWhiteSpace(setting.StationId) ? null : setting.StationId.Trim();
            decimal? taxRate = setting.TaxRate.HasValue
                ? (decimal?)Math.Round(setting.TaxRate.Value, 2, MidpointRounding.AwayFromZero)
                : null;

            if (stationId == null && !taxRate.HasValue)
            {
                if (!KitchenStationStore.EnsureUpgradedIfExists(_mainDatabasePath))
                    return;
                DbHelper.InTransaction(_storePath, (conn, tx) =>
                {
                    DbHelper.Exec(conn, tx, "DELETE FROM TR_NHOM WHERE DNHOMMATHANGID = @G", "@G", groupId);
                });
                return;
            }

            KitchenStationStore.EnsureCreated(_mainDatabasePath);
            DbHelper.InTransaction(_storePath, (conn, tx) =>
            {
                int updated = DbHelper.Exec(conn, tx,
                    "UPDATE TR_NHOM SET TRAMID = @T, THUESUAT = @R WHERE DNHOMMATHANGID = @G",
                    "@T", (object)stationId ?? DBNull.Value,
                    "@R", taxRate.HasValue ? (object)taxRate.Value : DBNull.Value,
                    "@G", groupId);
                if (updated == 0)
                {
                    DbHelper.Exec(conn, tx,
                        "INSERT INTO TR_NHOM (DNHOMMATHANGID, TRAMID, THUESUAT) VALUES (@G, @T, @R)",
                        "@G", groupId,
                        "@T", (object)stationId ?? DBNull.Value,
                        "@R", taxRate.HasValue ? (object)taxRate.Value : DBNull.Value);
                }
            });
        }

        // ------------------------------------------------------------------ Helpers

        private static List<KitchenStation> LoadStationsIn(FbConnection conn, FbTransaction tx)
        {
            DataTable dt = DbHelper.Table(conn, tx,
                "SELECT ID, TEN, MAYIN, SOLIEN, DANGDUNG, THUTU, HIENTHI FROM TR_TRAM ORDER BY THUTU, TEN");
            var list = new List<KitchenStation>(dt.Rows.Count);
            foreach (DataRow r in dt.Rows)
                list.Add(StationFrom(r));
            return list;
        }

        private static bool IsStationNameTakenIn(FbConnection conn, FbTransaction tx, string normalizedName, string excludeId)
        {
            DataTable dt = DbHelper.Table(conn, tx, "SELECT ID, TEN FROM TR_TRAM");
            foreach (DataRow r in dt.Rows)
            {
                string id = DbHelper.Str(r["ID"]) ?? "";
                if (!string.IsNullOrEmpty(excludeId) && string.Equals(id, excludeId, StringComparison.Ordinal))
                    continue;
                if (string.Equals(NormalizeName(DbHelper.Str(r["TEN"])), normalizedName, StringComparison.OrdinalIgnoreCase))
                    return true;
            }
            return false;
        }

        private static bool ContainsDefaultStation(IList<KitchenStation> list)
        {
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i] != null && KitchenStationConstants.IsDefaultStation(list[i].Id))
                    return true;
            }
            return false;
        }

        private static string NormalizeName(string name)
        {
            return (name ?? "").Trim();
        }

        private static KitchenStation StationFrom(DataRow r)
        {
            int copies = DbHelper.Int(r["SOLIEN"]);
            return new KitchenStation
            {
                Id = DbHelper.Str(r["ID"]) ?? "",
                Name = DbHelper.Str(r["TEN"]) ?? "",
                PrinterName = DbHelper.Str(r["MAYIN"]) ?? "",
                Copies = copies < 1 ? 1 : (copies > 5 ? 5 : copies),
                Active = DbHelper.Int(r["DANGDUNG"]) != 0,
                SortOrder = DbHelper.Int(r["THUTU"]),
                DisplayMode = NormalizeDisplayMode(DbHelper.Int(r["HIENTHI"]))
            };
        }

        private static KitchenDisplayMode NormalizeDisplayMode(int raw)
        {
            if (raw == (int)KitchenDisplayMode.Screen)
                return KitchenDisplayMode.Screen;
            if (raw == (int)KitchenDisplayMode.PaperAndScreen)
                return KitchenDisplayMode.PaperAndScreen;
            return KitchenDisplayMode.Paper;
        }

        private static ProductGroupStationSetting GroupSettingFrom(DataRow r)
        {
            object rawTax = r["THUESUAT"];
            return new ProductGroupStationSetting
            {
                GroupId = DbHelper.Str(r["DNHOMMATHANGID"]) ?? "",
                StationId = DbHelper.Str(r["TRAMID"]),
                TaxRate = rawTax == null || rawTax is DBNull ? (decimal?)null : Convert.ToDecimal(rawTax)
            };
        }
    }
}
