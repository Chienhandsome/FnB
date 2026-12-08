using System;
using System.Collections.Generic;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Services
{
    /// <summary>
    /// Dịch vụ quản lý trạm chế biến và gán trạm/thuế suất theo nhóm mặt hàng (không SQL trong UI).
    /// Tự động làm mới <see cref="KitchenStationCache"/> sau mọi thao tác ghi.
    /// </summary>
    public sealed class KitchenStationService
    {
        private readonly string _databasePath;
        private readonly KitchenStationRepository _repo;

        public KitchenStationService(string databasePath)
        {
            if (string.IsNullOrWhiteSpace(databasePath))
                throw new ArgumentException("Thiếu đường dẫn CSDL.", "databasePath");
            _databasePath = databasePath;
            _repo = new KitchenStationRepository(databasePath);
        }

        public List<KitchenStation> LoadStations()
        {
            return _repo.LoadStations();
        }

        public List<KitchenStation> LoadActiveStations()
        {
            List<KitchenStation> all = _repo.LoadStations();
            var active = new List<KitchenStation>(all.Count);
            for (int i = 0; i < all.Count; i++)
            {
                if (all[i].Active)
                    active.Add(all[i]);
            }
            return active;
        }

        public KitchenStation LoadStation(string id)
        {
            return _repo.LoadStation(id);
        }

        public string SaveStation(KitchenStation station, out string errorMessage)
        {
            errorMessage = null;
            if (station == null)
            {
                errorMessage = "Không có dữ liệu trạm chế biến.";
                return null;
            }
            string name = (station.Name ?? "").Trim();
            if (name.Length == 0)
            {
                errorMessage = "Tên trạm không được để trống.";
                return null;
            }
            if (station.Copies < 1 || station.Copies > 5)
            {
                errorMessage = "Số liên phải từ 1 đến 5.";
                return null;
            }

            string savedId = _repo.SaveStation(station, out errorMessage);
            if (errorMessage == null)
                KitchenStationCache.Invalidate();
            return savedId;
        }

        /// <summary>Xóa trạm; chặn nếu còn nhóm đang dùng ở DATA.FDB gán vào trạm này.</summary>
        public string DeleteStation(string stationId)
        {
            Dictionary<string, string> activeGroups = DbHelper.Read(_databasePath, conn => ProductGroupRepository.LoadParentMapIn(conn, null));
            string err = _repo.DeleteStation(stationId, activeGroups.Keys);
            if (err == null)
                KitchenStationCache.Invalidate();
            return err;
        }

        public bool MoveStation(string stationId, int delta)
        {
            bool moved = _repo.MoveStation(stationId, delta);
            if (moved)
                KitchenStationCache.Invalidate();
            return moved;
        }

        public ProductGroupStationSetting LoadGroupSetting(string groupId)
        {
            return _repo.LoadGroupSetting(groupId);
        }

        /// <summary>
        /// Lưu cấu hình trạm &amp; thuế suất cho nhóm vào file phụ.
        /// Trả null nếu lưu thành công; trả thông báo lỗi nếu file phụ không ghi được (không văng để UI báo nhẹ sau khi DATA.FDB đã lưu).
        /// </summary>
        public string SaveGroupSetting(string groupId, string stationId, decimal? taxRate)
        {
            if (string.IsNullOrWhiteSpace(groupId))
                return "Thiếu mã nhóm mặt hàng.";
            if (taxRate.HasValue && (taxRate.Value < 0m || taxRate.Value > 100m))
                return "Thuế suất riêng phải nằm trong khoảng 0 đến 100%.";

            try
            {
                _repo.SaveGroupSetting(new ProductGroupStationSetting
                {
                    GroupId = groupId,
                    StationId = string.IsNullOrWhiteSpace(stationId) ? null : stationId.Trim(),
                    TaxRate = taxRate.HasValue
                        ? (decimal?)Math.Round(taxRate.Value, 2, MidpointRounding.AwayFromZero)
                        : null
                });
                KitchenStationCache.Invalidate();
                return null;
            }
            catch (Exception ex)
            {
                return DatabaseMaintenanceService.ShortErrorMessage("Không ghi được file trạm chế biến", ex);
            }
        }
    }
}
