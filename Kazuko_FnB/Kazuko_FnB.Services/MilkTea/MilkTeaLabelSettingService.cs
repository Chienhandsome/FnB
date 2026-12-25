using System;
using System.Collections.Generic;
using System.Diagnostics;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Services.MilkTea
{
    /// <summary>
    /// Dịch vụ quản lý cấu hình tem ly theo từng trạm chế biến (bảng TS_TRAM_TEM trong tệp phụ _TRASUA.FDB).
    /// Dùng quyền như sửa trạm chế biến ("Cấu hình toàn hệ thống"), có lưu vết hoạt động.
    /// Bản FnB đọc trả rỗng/mặc định và tuyệt đối không tạo tệp phụ.
    /// </summary>
    public sealed class MilkTeaLabelSettingService
    {
        public const string MissingLabelPrinterMessage = "Mời bạn chọn máy in tem.";

        private readonly string _databasePath;
        private readonly MilkTeaLabelSettingRepository _repo;
        private readonly bool _isMilkTeaEnabled;

        public MilkTeaLabelSettingService(string databasePath)
            : this(databasePath, MilkTeaService.IsMilkTeaEdition)
        {
        }

        public MilkTeaLabelSettingService(string databasePath, bool isMilkTeaEnabled)
        {
            if (string.IsNullOrWhiteSpace(databasePath))
                throw new ArgumentException("Thiếu đường dẫn CSDL.", "databasePath");
            _databasePath = databasePath;
            _repo = new MilkTeaLabelSettingRepository(databasePath);
            _isMilkTeaEnabled = isMilkTeaEnabled;
        }

        /// <summary>Quyền như sửa trạm chế biến (menu Quản trị ▸ Cấu hình máy in dùng quyền "Cấu hình toàn hệ thống").</summary>
        public static bool CanEdit(UserSession session = null)
        {
            UserSession actor = session ?? AppSession.Current;
            if (actor == null)
                return false;
            if (actor.IsAdmin)
                return true;
            return actor.Permissions != null && actor.Permissions.AllowsName(ActivityConstants.FuncConfigSystem);
        }

        public Dictionary<string, StationLabelSetting> LoadAll()
        {
            if (!_isMilkTeaEnabled)
                return new Dictionary<string, StationLabelSetting>(StringComparer.Ordinal);
            return _repo.LoadAll();
        }

        public StationLabelSetting LoadForStation(string stationId)
        {
            if (!_isMilkTeaEnabled)
                return StationLabelSetting.CreateDefault(stationId);
            return _repo.LoadForStation(stationId);
        }

        public bool Save(
            StationLabelSetting setting,
            string stationName,
            out string errorMessage,
            UserSession session = null)
        {
            errorMessage = null;
            if (!_isMilkTeaEnabled)
            {
                errorMessage = "Chức năng chỉ dùng trên bản Kivaro Trà Sữa.";
                return false;
            }
            UserSession actor = session ?? AppSession.Current;
            if (!CanEdit(actor))
            {
                errorMessage = "Bạn không có quyền sửa cấu hình tem ly của trạm chế biến.";
                return false;
            }
            if (setting == null || string.IsNullOrWhiteSpace(setting.StationId))
            {
                errorMessage = "Chưa có thông tin trạm chế biến.";
                return false;
            }
            if (setting.UsesLabel && string.IsNullOrWhiteSpace(setting.LabelPrinterName))
            {
                errorMessage = MissingLabelPrinterMessage;
                return false;
            }

            _repo.Save(setting);
            string label = string.IsNullOrWhiteSpace(stationName) ? setting.StationId.Trim() : stationName.Trim();
            TryAudit(actor, setting.StationId.Trim(), label, AuditText.MilkTeaLabelSettingSaved(label, setting));
            return true;
        }

        public void DeleteForStation(string stationId, UserSession session = null)
        {
            if (!_isMilkTeaEnabled || string.IsNullOrWhiteSpace(stationId))
                return;
            UserSession actor = session ?? AppSession.Current;
            if (!CanEdit(actor))
                return;
            _repo.Delete(stationId);
        }

        private void TryAudit(UserSession session, string targetId, string targetName, string note)
        {
            // Lưu vết sau khi lưu: không cùng transaction vì TS_TRAM_TEM nằm ở tệp phụ (_TRASUA.FDB) khác DATA.FDB.
            try
            {
                if (string.IsNullOrEmpty(_databasePath))
                    return;
                UserSession actor = session ?? AppSession.Current;
                var logger = new ActivityLogger(
                    _databasePath,
                    AuditText.ResolveAccount(actor),
                    AuditText.ResolveUserId(actor));
                logger.Write(
                    AuditText.FuncKitchenStation,
                    ActivityKind.Khac,
                    targetId ?? "",
                    AuditText.Clip((targetName ?? "").Trim()),
                    AuditText.Clip(note));
            }
            catch (Exception ex)
            {
                Trace.TraceWarning("MilkTeaLabelSettingService audit log failed: " + ex.Message);
            }
        }
    }
}
