using System;
using System.Collections.Generic;
using System.Diagnostics;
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
            if (KitchenStationConstants.IsDefaultStation(station.Id) && !station.Active)
            {
                errorMessage = "Không thể tắt \"Đang dùng\" của trạm chế biến mặc định.";
                return null;
            }
            string name = (station.Name ?? "").Trim();
            if (name.Length == 0)
            {
                errorMessage = "Tên trạm không được để trống.";
                return null;
            }
            station.DisplayMode = KdsRules.NormalizeDisplayMode((int)station.DisplayMode);
            if (station.DisplayMode == KitchenDisplayMode.Screen)
            {
                if (station.Copies < 1 || station.Copies > 5)
                    station.Copies = 1;
            }
            else if (station.Copies < 1 || station.Copies > 5)
            {
                errorMessage = "Số liên phải từ 1 đến 5.";
                return null;
            }

            bool isNew = string.IsNullOrEmpty(station.Id);
            string savedId = _repo.SaveStation(station, out errorMessage);
            if (errorMessage == null)
            {
                KitchenStationCache.Invalidate();
                TryAudit(savedId ?? "", name, AuditText.KitchenStationSaved(isNew, name));
            }
            return savedId;
        }

        /// <summary>Xóa trạm; chặn nếu là trạm mặc định hoặc còn nhóm đang dùng ở DATA.FDB gán vào trạm này.</summary>
        public string DeleteStation(string stationId)
        {
            if (KitchenStationConstants.IsDefaultStation(stationId))
                return "Không thể xóa trạm chế biến mặc định.";
            KitchenStation existing = _repo.LoadStation(stationId);
            Dictionary<string, string> activeGroups = DbHelper.Read(_databasePath, conn => ProductGroupRepository.LoadParentMapIn(conn, null));
            string err = _repo.DeleteStation(stationId, activeGroups.Keys);
            if (err == null)
            {
                KitchenStationCache.Invalidate();
                string stationName = existing != null && !string.IsNullOrWhiteSpace(existing.Name) ? existing.Name : (stationId ?? "");
                TryAudit(stationId ?? "", stationName, AuditText.KitchenStationDeleted(stationName));
            }
            return err;
        }

        public bool MoveStation(string stationId, int delta)
        {
            KitchenStation existing = _repo.LoadStation(stationId);
            bool moved = _repo.MoveStation(stationId, delta);
            if (moved)
            {
                KitchenStationCache.Invalidate();
                string stationName = existing != null && !string.IsNullOrWhiteSpace(existing.Name) ? existing.Name : (stationId ?? "");
                TryAudit(stationId ?? "", stationName, AuditText.KitchenStationMoved(stationName));
            }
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
                string groupLabel = ResolveGroupLabel(groupId);
                TryAudit(groupId, groupLabel, AuditText.KitchenStationGroupSettingSaved(groupLabel));
                return null;
            }
            catch (Exception ex)
            {
                return DatabaseMaintenanceService.ShortErrorMessage("Không ghi được file trạm chế biến", ex);
            }
        }

        private string ResolveGroupLabel(string groupId)
        {
            try
            {
                ProductGroupRow group = new ProductGroupRepository(_databasePath).Load(groupId);
                if (group != null && !string.IsNullOrWhiteSpace(group.Name))
                    return group.Name.Trim();
            }
            catch (Exception ex)
            {
                Trace.TraceWarning("KitchenStation ResolveGroupLabel failed: " + ex.Message);
            }
            return (groupId ?? "").Trim();
        }

        private void TryAudit(string targetId, string targetName, string note)
        {
            // Lưu vết sau khi lưu: không cùng transaction vì dữ liệu trạm bếp nằm ở file CSDL phụ (_TRAM.FDB) khác DATA.FDB.
            try
            {
                if (string.IsNullOrEmpty(_databasePath))
                    return;
                UserSession session = AppSession.Current;
                var logger = new ActivityLogger(
                    _databasePath,
                    AuditText.ResolveAccount(session),
                    AuditText.ResolveUserId(session));
                logger.Write(
                    AuditText.FuncKitchenStation,
                    ActivityKind.Khac,
                    targetId ?? "",
                    AuditText.Clip((targetName ?? "").Trim()),
                    AuditText.Clip(note));
            }
            catch (Exception ex)
            {
                Trace.TraceWarning("KitchenStation audit log failed: " + ex.Message);
            }
        }
    }
}
