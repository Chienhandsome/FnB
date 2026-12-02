using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Services
{
    /// <summary>
    /// Phần điều phối thực thi cho 2 báo cáo SQL đợt B7:
    /// - 84e983b5: CÔNG THỨC ĐỊNH LƯỢNG.
    /// - 8df4e25d: BÁO CÁO CHI TIẾT PHÂN QUYỀN HỆ THỐNG (hậu xử lý cờ quyền từ code.cs gốc).
    /// </summary>
    public sealed partial class SqlReportService
    {
        private bool TryExecuteB7(
            SqlReportCode code,
            SqlReportRequest request,
            out DataTable table)
        {
            table = null;
            switch (code)
            {
                case SqlReportCode.ProductFormula:
                    table = _repository.ExecuteProductFormula(
                        ReadProductGroupParam(request.ParamValues, "@DNHOMMATHANGID", "@DNHOMHANGID"));
                    return true;

                case SqlReportCode.SystemPermissionDetail:
                    table = _repository.ExecuteSystemPermissionDetailRaw(
                        ReadString(request.ParamValues, "@SGROUPUSERID"),
                        ReadString(request.ParamValues, "@USERID"),
                        ReadCheckboxFlag30(request.ParamValues, "@HienThiCaBaoCao"));
                    SqlReportB7PostProcessor.ApplyPermissionFlags(table);
                    return true;

                default:
                    return false;
            }
        }

        private static int ReadCheckboxFlag30(IDictionary<string, object> values, string name)
        {
            if (values == null)
                return 0;
            object raw;
            if (!values.TryGetValue(name, out raw) || raw == null || raw is DBNull)
                return 0;
            if (raw is bool)
                return (bool)raw ? 30 : 0;
            if (raw is int)
                return (int)raw == 30 ? 30 : 0;
            string s = (Convert.ToString(raw, CultureInfo.InvariantCulture) ?? "").Trim();
            if (string.Equals(s, "true", StringComparison.OrdinalIgnoreCase)
                || string.Equals(s, "30", StringComparison.Ordinal))
            {
                return 30;
            }
            int parsed;
            if (int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out parsed))
                return parsed == 30 ? 30 : 0;
            return 0;
        }
    }

    /// <summary>
    /// Hậu xử lý thuần C# (code.cs gốc) cho BÁO CÁO CHI TIẾT PHÂN QUYỀN HỆ THỐNG (8df4e25d):
    /// thêm 5 cột BIKHOA, XEM, THEM, SUA, XOA và điền "x" theo các cờ <see cref="RoleModes"/>.
    /// </summary>
    public static class SqlReportB7PostProcessor
    {
        public static void ApplyPermissionFlags(DataTable dt)
        {
            if (dt == null)
                throw new ArgumentNullException("dt");

            EnsureStringColumn(dt, "BIKHOA");
            EnsureStringColumn(dt, "XEM");
            EnsureStringColumn(dt, "THEM");
            EnsureStringColumn(dt, "SUA");
            EnsureStringColumn(dt, "XOA");

            bool hasNote = dt.Columns.Contains("NOTE");
            bool hasMode = dt.Columns.Contains("MODE");

            for (int i = 0; i < dt.Rows.Count; i++)
            {
                DataRow r = dt.Rows[i];
                string note = hasNote && r["NOTE"] != null && !(r["NOTE"] is DBNull)
                    ? Convert.ToString(r["NOTE"], CultureInfo.InvariantCulture)
                    : "";
                bool motQuyen = string.Equals(note, "View", StringComparison.Ordinal);

                int mode = 0;
                if (hasMode && r["MODE"] != null && !(r["MODE"] is DBNull))
                {
                    try
                    {
                        mode = Convert.ToInt32(r["MODE"], CultureInfo.InvariantCulture);
                    }
                    catch (FormatException)
                    {
                        mode = 0;
                    }
                    catch (InvalidCastException)
                    {
                        mode = 0;
                    }
                }

                bool xem = RoleLogic.Has(mode, RoleModes.View);
                bool them = RoleLogic.Has(mode, RoleModes.Add);
                bool sua = RoleLogic.Has(mode, RoleModes.Edit);
                bool xoa = RoleLogic.Has(mode, RoleModes.Remove);

                r["XEM"] = xem ? "x" : "";
                r["THEM"] = them ? "x" : "";
                r["SUA"] = sua ? "x" : "";
                r["XOA"] = xoa ? "x" : "";

                bool khoa = motQuyen ? !xem : !(xem || them || sua || xoa);
                r["BIKHOA"] = khoa ? "x" : "";
            }
        }

        private static void EnsureStringColumn(DataTable dt, string name)
        {
            if (!dt.Columns.Contains(name))
                dt.Columns.Add(name, typeof(string));
        }
    }
}
