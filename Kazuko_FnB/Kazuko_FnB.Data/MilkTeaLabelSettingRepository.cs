using System;
using System.Collections.Generic;
using System.Data;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Data
{
    /// <summary>
    /// Đọc/ghi cấu hình in tem ly theo trạm chế biến trong bảng TS_TRAM_TEM của tệp phụ &lt;CSDL&gt;_TRASUA.FDB.
    /// Chưa có tệp phụ thì mọi hàm đọc trả mặc định/rỗng và KHÔNG tạo tệp; chỉ tạo tệp khi GHI.
    /// </summary>
    public sealed class MilkTeaLabelSettingRepository
    {
        private readonly string _mainDatabasePath;
        private readonly string _storePath;

        public MilkTeaLabelSettingRepository(string mainDatabasePath)
        {
            if (string.IsNullOrWhiteSpace(mainDatabasePath))
                throw new ArgumentException("Thiếu đường dẫn CSDL chính.", "mainDatabasePath");
            _mainDatabasePath = mainDatabasePath;
            _storePath = MilkTeaStore.PathFor(mainDatabasePath);
        }

        public string StorePath
        {
            get { return _storePath; }
        }

        /// <summary>Đọc toàn bộ cài đặt tem ly theo TRAMID. Chưa có tệp phụ trả rỗng (không tạo tệp).</summary>
        public Dictionary<string, StationLabelSetting> LoadAll()
        {
            var map = new Dictionary<string, StationLabelSetting>(StringComparer.Ordinal);
            if (!MilkTeaStore.EnsureUpgradedIfExists(_mainDatabasePath))
                return map;

            return DbHelper.Read(_storePath, conn =>
            {
                DataTable dt = DbHelper.Table(conn, null,
                    "SELECT TRAMID, CACHRA, KHO, MAYIN, HIENGIA FROM TS_TRAM_TEM");
                foreach (DataRow r in dt.Rows)
                {
                    StationLabelSetting item = FromRow(r);
                    if (!string.IsNullOrEmpty(item.StationId))
                        map[item.StationId] = item;
                }
                return map;
            });
        }

        /// <summary>Đọc cài đặt tem ly của một trạm; chưa có dòng trả mặc định (chỉ ra phiếu, 50x30, hiện giá).</summary>
        public StationLabelSetting LoadForStation(string stationId)
        {
            string id = (stationId ?? "").Trim();
            if (id.Length == 0 || !MilkTeaStore.EnsureUpgradedIfExists(_mainDatabasePath))
                return StationLabelSetting.CreateDefault(id);

            return DbHelper.Read(_storePath, conn =>
            {
                DataTable dt = DbHelper.Table(conn, null,
                    "SELECT TRAMID, CACHRA, KHO, MAYIN, HIENGIA FROM TS_TRAM_TEM WHERE TRAMID = @I",
                    "@I", id);
                return dt.Rows.Count == 0 ? StationLabelSetting.CreateDefault(id) : FromRow(dt.Rows[0]);
            });
        }

        /// <summary>Lưu (upsert) cấu hình tem ly cho một trạm trong một giao dịch. Tạo tệp phụ nếu chưa có.</summary>
        public void Save(StationLabelSetting setting)
        {
            if (setting == null || string.IsNullOrWhiteSpace(setting.StationId))
                throw new ArgumentException("Thiếu mã trạm chế biến.", "setting");

            string stationId = setting.StationId.Trim();
            if (stationId.Length > 40)
                stationId = stationId.Substring(0, 40);

            int outputMode = (int)StationLabelSetting.NormalizeOutputMode((int)setting.OutputMode);
            int labelSize = (int)StationLabelSetting.NormalizeLabelSize((int)setting.LabelSize);
            string printer = (setting.LabelPrinterName ?? "").Trim();
            if (printer.Length > 300)
                printer = printer.Substring(0, 300);
            int showPrice = setting.ShowPrice ? 1 : 0;

            MilkTeaStore.EnsureCreated(_mainDatabasePath);
            DbHelper.InTransaction(_storePath, (conn, tx) =>
            {
                int updated = DbHelper.Exec(conn, tx,
                    "UPDATE TS_TRAM_TEM SET CACHRA = @C, KHO = @K, MAYIN = @M, HIENGIA = @H WHERE TRAMID = @I",
                    "@C", outputMode,
                    "@K", labelSize,
                    "@M", printer,
                    "@H", showPrice,
                    "@I", stationId);
                if (updated == 0)
                {
                    DbHelper.Exec(conn, tx,
                        "INSERT INTO TS_TRAM_TEM (TRAMID, CACHRA, KHO, MAYIN, HIENGIA) VALUES (@I, @C, @K, @M, @H)",
                        "@I", stationId,
                        "@C", outputMode,
                        "@K", labelSize,
                        "@M", printer,
                        "@H", showPrice);
                }
            });
        }

        /// <summary>Xóa dòng cấu hình tem ly của trạm (nếu tệp phụ đã tồn tại).</summary>
        public void Delete(string stationId)
        {
            string id = (stationId ?? "").Trim();
            if (id.Length == 0 || !MilkTeaStore.EnsureUpgradedIfExists(_mainDatabasePath))
                return;

            DbHelper.InTransaction(_storePath, (conn, tx) =>
            {
                DbHelper.Exec(conn, tx, "DELETE FROM TS_TRAM_TEM WHERE TRAMID = @I", "@I", id);
            });
        }

        private static StationLabelSetting FromRow(DataRow r)
        {
            return new StationLabelSetting
            {
                StationId = (DbHelper.Str(r["TRAMID"]) ?? "").Trim(),
                OutputMode = StationLabelSetting.NormalizeOutputMode(DbHelper.Int(r["CACHRA"])),
                LabelSize = StationLabelSetting.NormalizeLabelSize(DbHelper.Int(r["KHO"])),
                LabelPrinterName = (DbHelper.Str(r["MAYIN"]) ?? "").Trim(),
                ShowPrice = DbHelper.Int(r["HIENGIA"]) != 0
            };
        }
    }
}
