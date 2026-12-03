using System;
using System.Collections.Generic;
using System.Data;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Data
{
    /// <summary>
    /// Đọc thông tin kiểm toán (TIMECREATED, USERCREATEDID, TIMEMODIFIED, USERMODIFIEDID) cho hộp Thuộc tính
    /// trên các lưới chỉ-xem (docs/specs/ghi-chu-va-nut.md §3).
    /// Tên bảng chỉ lấy từ danh sách trắng cố định đã kiểm tra đủ 4 cột kiểm toán; khóa dòng truyền qua tham số.
    /// </summary>
    public sealed class RecordAuditRepository
    {
        private static readonly Dictionary<string, string> SupportedTables = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { "TDONHANG", "Hóa đơn nhà hàng" },
            { "TDONHANGCHITIET", "Đơn hàng chi tiết" },
            { "TTHUCHI", "Phiếu thu chi" },
            { "TBAOGIA", "Báo giá" },
            { "TDATHANG", "Đặt hàng" },
            { "DVOUCHER", "Phiếu mua hàng" },
            { "DKHACHHANG", "Khách hàng" },
            { "DKHUVUC", "Khu vực" },
            { "DBAN", "Bàn" },
            { "DBANGGIATHEOBAN", "Bảng giá theo bàn" },
            { "TSUACHUA", "Phiếu sửa chữa" },
            { "TTANGGIAMDIEM", "Tăng giảm điểm" },
            { "DMATHANG", "Mặt hàng" }
        };

        private readonly string _databasePath;

        public RecordAuditRepository(string databasePath)
        {
            if (string.IsNullOrEmpty(databasePath))
                throw new ArgumentException("Chưa có đường dẫn cơ sở dữ liệu.", "databasePath");
            _databasePath = databasePath;
        }

        public static bool IsSupportedTable(string tableName)
        {
            return !string.IsNullOrEmpty(tableName) && SupportedTables.ContainsKey(tableName.Trim());
        }

        public RecordAuditInfo Load(string tableName, string recordId, string displayTypeName)
        {
            if (string.IsNullOrEmpty(tableName) || string.IsNullOrEmpty(recordId))
                return null;

            string normalizedTable = null;
            string defaultLabel = null;
            foreach (KeyValuePair<string, string> kv in SupportedTables)
            {
                if (string.Equals(kv.Key, tableName.Trim(), StringComparison.OrdinalIgnoreCase))
                {
                    normalizedTable = kv.Key;
                    defaultLabel = kv.Value;
                    break;
                }
            }
            if (normalizedTable == null)
                return null;

            return DbHelper.Read(_databasePath, conn =>
            {
                string sql =
                    "SELECT T.TIMECREATED, T.USERCREATEDID, UC.NAME AS CREATEDNAME, UC.USERNAME AS CREATEDUSER, " +
                    "T.TIMEMODIFIED, T.USERMODIFIEDID, UM.NAME AS MODIFIEDNAME, UM.USERNAME AS MODIFIEDUSER " +
                    "FROM \"" + normalizedTable + "\" T " +
                    "LEFT JOIN SUSER UC ON UC.ID = T.USERCREATEDID " +
                    "LEFT JOIN SUSER UM ON UM.ID = T.USERMODIFIEDID " +
                    "WHERE T.ID = @ID";

                DataTable dt = DbHelper.Table(conn, null, sql, "@ID", recordId);
                if (dt.Rows.Count == 0)
                    return null;

                DataRow r = dt.Rows[0];
                string typeText = string.IsNullOrWhiteSpace(displayTypeName) ? defaultLabel : displayTypeName.Trim();
                return new RecordAuditInfo
                {
                    DisplayTypeName = typeText,
                    TimeCreated = ReadDateTime(r["TIMECREATED"]),
                    UserCreatedName = ResolveUserDisplay(r["CREATEDNAME"], r["CREATEDUSER"]),
                    TimeModified = ReadDateTime(r["TIMEMODIFIED"]),
                    UserModifiedName = ResolveUserDisplay(r["MODIFIEDNAME"], r["MODIFIEDUSER"])
                };
            });
        }

        private static DateTime? ReadDateTime(object v)
        {
            if (v == null || v is DBNull)
                return null;
            if (v is DateTime)
                return (DateTime)v;
            return Convert.ToDateTime(v);
        }

        private static string ResolveUserDisplay(object nameObj, object userObj)
        {
            string name = (DbHelper.Str(nameObj) ?? "").Trim();
            if (name.Length > 0)
                return name;
            return (DbHelper.Str(userObj) ?? "").Trim();
        }
    }
}
