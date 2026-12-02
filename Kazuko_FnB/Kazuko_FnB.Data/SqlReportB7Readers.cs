using System.Data;
using FirebirdSql.Data.FirebirdClient;

namespace Kazuko_FnB.Data
{
    /// <summary>
    /// Đọc FbDataReader sang DataTable "Table0" đúng tên cột SQL gốc cho 2 báo cáo SQL đợt B7;
    /// cột số lượng dùng kiểu decimal (không double).
    /// </summary>
    internal static class SqlReportB7Readers
    {
        public static DataTable ReadProductFormulaTable(FbCommand cmd)
        {
            var dt = new DataTable("Table0");
            dt.Columns.Add("NHOM", typeof(string));
            dt.Columns.Add("MATHANG", typeof(string));
            dt.Columns.Add("VATTU", typeof(string));
            dt.Columns.Add("SOLUONG", typeof(decimal));
            dt.Columns.Add("DVT", typeof(string));
            dt.Columns.Add("DVT_DINHLUONG", typeof(string));

            using (FbDataReader r = cmd.ExecuteReader())
            {
                while (r.Read())
                {
                    DataRow row = dt.NewRow();
                    row["NHOM"] = DbHelper.Str(r[0]) ?? "";
                    row["MATHANG"] = DbHelper.Str(r[1]) ?? "";
                    row["VATTU"] = DbHelper.Str(r[2]) ?? "";
                    row["SOLUONG"] = DbHelper.Dec(r[3]);
                    row["DVT"] = DbHelper.Str(r[4]) ?? "";
                    row["DVT_DINHLUONG"] = DbHelper.Str(r[5]) ?? "";
                    dt.Rows.Add(row);
                }
            }
            return dt;
        }

        public static DataTable ReadSystemPermissionDetailRaw(FbCommand cmd)
        {
            var dt = new DataTable("Table0");
            dt.Columns.Add("NHOM", typeof(string));
            dt.Columns.Add("MODE", typeof(int));
            dt.Columns.Add("NAME", typeof(string));
            dt.Columns.Add("PHANLOAI", typeof(string));
            dt.Columns.Add("NOTE", typeof(string));
            dt.Columns.Add("GROUPNAME", typeof(string));

            using (FbDataReader r = cmd.ExecuteReader())
            {
                while (r.Read())
                {
                    DataRow row = dt.NewRow();
                    row["NHOM"] = DbHelper.Str(r[0]) ?? "";
                    row["MODE"] = DbHelper.Int(r[1]);
                    row["NAME"] = DbHelper.Str(r[2]) ?? "";
                    row["PHANLOAI"] = DbHelper.Str(r[3]) ?? "";
                    row["NOTE"] = DbHelper.Str(r[4]) ?? "";
                    row["GROUPNAME"] = DbHelper.Str(r[5]) ?? "";
                    dt.Rows.Add(row);
                }
            }
            return dt;
        }
    }
}
