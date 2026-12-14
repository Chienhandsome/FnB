using System;
using System.Collections.Generic;
using System.Data;
using FirebirdSql.Data.FirebirdClient;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Data
{
    /// <summary>
    /// Cột giấy tờ của nhân viên (quet-cccd-nhan-vien.md, cột thêm 14/12 qua nang-cap-csdl §2):
    /// DNHANVIEN.SOCCCD, NGAYSINH, GIOITINH (1 nam, 0 nữ, NULL chưa rõ), NGAYCAPCCCD.
    /// Đọc/ghi bằng truy vấn riêng để CSDL chưa có cột vẫn chạy (ẩn ô).
    /// </summary>
    public sealed partial class EmployeeRepository
    {
        public bool IdCardSupported
        {
            get { return MainDbUpgrade.HasEmployeeIdCard(_databasePath); }
        }

        public static void SaveIdCardIn(FbConnection conn, FbTransaction tx, EmployeeRow row)
        {
            string number = (row.IdCardNumber ?? "").Trim();
            DbHelper.Exec(conn, tx,
                "UPDATE DNHANVIEN SET SOCCCD = @N, NGAYSINH = @B, GIOITINH = @G, NGAYCAPCCCD = @I WHERE ID = @ID",
                "@N", number.Length == 0 ? null : number,
                "@B", row.BirthDate.HasValue ? (object)row.BirthDate.Value.Date : null,
                "@G", row.Gender.HasValue ? (object)(short)row.Gender.Value : null,
                "@I", row.IdCardIssueDate.HasValue ? (object)row.IdCardIssueDate.Value.Date : null,
                "@ID", row.Id);
        }

        /// <summary>Tên nhân viên đang hoạt động khác đã dùng số CCCD này; null nếu chưa ai dùng.</summary>
        public static string FindIdCardOwnerIn(FbConnection conn, FbTransaction tx, string number, string excludeId)
        {
            string v = (number ?? "").Trim();
            if (v.Length == 0)
                return null;
            DataTable dt = DbHelper.Table(conn, tx,
                "SELECT ID, NAME FROM DNHANVIEN WHERE SOCCCD = @N AND " + ActiveEmployeeWhere, "@N", v);
            foreach (DataRow r in dt.Rows)
            {
                if (string.Equals(DbHelper.Str(r["ID"]), excludeId ?? "", StringComparison.Ordinal))
                    continue;
                return DbHelper.Str(r["NAME"]) ?? "";
            }
            return null;
        }

        private void FillIdCards(FbConnection conn, List<EmployeeRow> rows)
        {
            if (rows.Count == 0 || !IdCardSupported)
                return;
            var byId = new Dictionary<string, EmployeeRow>(StringComparer.Ordinal);
            foreach (EmployeeRow r in rows)
                if (r != null)
                    byId[r.Id ?? ""] = r;
            DataTable dt = DbHelper.Table(conn, null,
                "SELECT ID, SOCCCD, NGAYSINH, GIOITINH, NGAYCAPCCCD FROM DNHANVIEN " +
                "WHERE SOCCCD IS NOT NULL OR NGAYSINH IS NOT NULL OR GIOITINH IS NOT NULL OR NGAYCAPCCCD IS NOT NULL");
            foreach (DataRow r in dt.Rows)
            {
                EmployeeRow row;
                if (!byId.TryGetValue(DbHelper.Str(r["ID"]) ?? "", out row))
                    continue;
                row.IdCardNumber = DbHelper.Str(r["SOCCCD"]) ?? "";
                row.BirthDate = r["NGAYSINH"] is DBNull ? (DateTime?)null : Convert.ToDateTime(r["NGAYSINH"]);
                row.Gender = r["GIOITINH"] is DBNull ? (int?)null : Convert.ToInt32(r["GIOITINH"]);
                row.IdCardIssueDate = r["NGAYCAPCCCD"] is DBNull ? (DateTime?)null : Convert.ToDateTime(r["NGAYCAPCCCD"]);
            }
        }
    }
}
