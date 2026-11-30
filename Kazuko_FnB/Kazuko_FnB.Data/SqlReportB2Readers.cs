using System;
using System.Data;
using FirebirdSql.Data.FirebirdClient;

namespace Kazuko_FnB.Data
{
    /// <summary>
    /// Đọc FbDataReader vào DataTable có đúng tên cột SQL gốc cho 7 báo cáo quản trị đợt B2;
    /// toàn bộ cột tiền/số lượng dùng decimal (không double).
    /// </summary>
    internal static class SqlReportB2Readers
    {
        public static DataTable ReadGrossProfitTable(FbCommand cmd, string codeColName)
        {
            var dt = new DataTable("Table0");
            dt.Columns.Add("LOAI", typeof(int));
            dt.Columns.Add("TENHANG", typeof(string));
            dt.Columns.Add(codeColName, typeof(string));
            dt.Columns.Add("DVT", typeof(string));
            dt.Columns.Add("NHOM", typeof(string));
            dt.Columns.Add("SOLUONG", typeof(decimal));
            dt.Columns.Add("DOITRA", typeof(decimal));
            dt.Columns.Add("DONGIA", typeof(decimal));
            dt.Columns.Add("GIANHAP", typeof(decimal));
            dt.Columns.Add("GIATRIVON", typeof(decimal));
            dt.Columns.Add("DOANHTHU", typeof(decimal));
            dt.Columns.Add("GIAMGIA", typeof(decimal));
            dt.Columns.Add("THUCTHU", typeof(decimal));
            dt.Columns.Add("LOINHUAN", typeof(decimal));

            using (FbDataReader r = cmd.ExecuteReader())
            {
                while (r.Read())
                {
                    DataRow row = dt.NewRow();
                    row["LOAI"] = DbHelper.Int(r[0]);
                    row["TENHANG"] = DbHelper.Str(r[1]) ?? "";
                    row[codeColName] = DbHelper.Str(r[2]) ?? "";
                    row["DVT"] = DbHelper.Str(r[3]) ?? "";
                    row["NHOM"] = DbHelper.Str(r[4]) ?? "";
                    row["SOLUONG"] = DbHelper.Dec(r[5]);
                    row["DOITRA"] = DbHelper.Dec(r[6]);
                    row["DONGIA"] = DbHelper.Dec(r[7]);
                    row["GIANHAP"] = DbHelper.Dec(r[8]);
                    row["GIATRIVON"] = DbHelper.Dec(r[9]);
                    row["DOANHTHU"] = DbHelper.Dec(r[10]);
                    row["GIAMGIA"] = DbHelper.Dec(r[11]);
                    row["THUCTHU"] = DbHelper.Dec(r[12]);
                    row["LOINHUAN"] = DbHelper.Dec(r[13]);
                    dt.Rows.Add(row);
                }
            }
            return dt;
        }

        public static DataTable ReadTop20Table(FbCommand cmd)
        {
            var dt = new DataTable("Table0");
            dt.Columns.Add("TENHANG", typeof(string));
            dt.Columns.Add("CODE", typeof(string));
            dt.Columns.Add("GIABAN", typeof(decimal));
            dt.Columns.Add("DVT", typeof(string));
            dt.Columns.Add("SOLUONG", typeof(decimal));

            using (FbDataReader r = cmd.ExecuteReader())
            {
                while (r.Read())
                {
                    DataRow row = dt.NewRow();
                    row["TENHANG"] = DbHelper.Str(r[0]) ?? "";
                    row["CODE"] = DbHelper.Str(r[1]) ?? "";
                    row["GIABAN"] = DbHelper.Dec(r[2]);
                    row["DVT"] = DbHelper.Str(r[3]) ?? "";
                    row["SOLUONG"] = DbHelper.Dec(r[4]);
                    dt.Rows.Add(row);
                }
            }
            return dt;
        }

        public static DataTable ReadSalesAnalysisTable0(FbCommand cmd)
        {
            var dt = new DataTable("Table0");
            dt.Columns.Add("SOLUONG", typeof(decimal));
            dt.Columns.Add("DONGIA", typeof(decimal));
            dt.Columns.Add("THANHTIEN", typeof(decimal));
            dt.Columns.Add("NAME", typeof(string));

            using (FbDataReader r = cmd.ExecuteReader())
            {
                while (r.Read())
                {
                    DataRow row = dt.NewRow();
                    row["SOLUONG"] = DbHelper.Dec(r[0]);
                    row["DONGIA"] = DbHelper.Dec(r[1]);
                    row["THANHTIEN"] = DbHelper.Dec(r[2]);
                    row["NAME"] = DbHelper.Str(r[3]) ?? "";
                    dt.Rows.Add(row);
                }
            }
            return dt;
        }

        public static DataTable ReadSalesAnalysisTable1(FbCommand cmd)
        {
            var dt = new DataTable("Table1");
            dt.Columns.Add("SOLUONG", typeof(decimal));
            dt.Columns.Add("THANHTIEN", typeof(decimal));
            dt.Columns.Add("NAME", typeof(string));

            using (FbDataReader r = cmd.ExecuteReader())
            {
                while (r.Read())
                {
                    DataRow row = dt.NewRow();
                    row["SOLUONG"] = DbHelper.Dec(r[0]);
                    row["THANHTIEN"] = DbHelper.Dec(r[1]);
                    row["NAME"] = DbHelper.Str(r[2]) ?? "";
                    dt.Rows.Add(row);
                }
            }
            return dt;
        }

        public static DataTable ReadSalesAnalysisTable2(FbCommand cmd)
        {
            var dt = new DataTable("Table2");
            using (FbDataReader r = cmd.ExecuteReader())
            {
                string sumColName = r.FieldCount > 2 ? (r.GetName(2) ?? "").Trim() : "";
                if (sumColName.Length == 0)
                    sumColName = "SUM";

                dt.Columns.Add("SOLUONG", typeof(decimal));
                dt.Columns.Add("DONGIA", typeof(decimal));
                dt.Columns.Add(sumColName, typeof(decimal));

                while (r.Read())
                {
                    DataRow row = dt.NewRow();
                    row["SOLUONG"] = DbHelper.Dec(r[0]);
                    row["DONGIA"] = DbHelper.Dec(r[1]);
                    row[sumColName] = DbHelper.Dec(r[2]);
                    dt.Rows.Add(row);
                }
            }
            return dt;
        }

        public static DataTable ReadSalesByHourTable(FbCommand cmd)
        {
            var dt = new DataTable("Table0");
            using (FbDataReader r = cmd.ExecuteReader())
            {
                string nextHourCol = r.FieldCount > 1 ? (r.GetName(1) ?? "").Trim() : "";
                if (nextHourCol.Length == 0)
                    nextHourCol = "ADD";

                dt.Columns.Add("GIOVAO", typeof(int));
                dt.Columns.Add(nextHourCol, typeof(int));
                dt.Columns.Add("SOHOADON", typeof(int));
                dt.Columns.Add("TONGCONG", typeof(decimal));

                while (r.Read())
                {
                    DataRow row = dt.NewRow();
                    row["GIOVAO"] = r[0] == null || r[0] is DBNull ? (object)DBNull.Value : DbHelper.Int(r[0]);
                    row[nextHourCol] = r[1] == null || r[1] is DBNull ? (object)DBNull.Value : DbHelper.Int(r[1]);
                    row["SOHOADON"] = DbHelper.Int(r[2]);
                    row["TONGCONG"] = DbHelper.Dec(r[3]);
                    dt.Rows.Add(row);
                }
            }
            return dt;
        }
    }
}
