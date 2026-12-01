using System;
using System.Data;
using FirebirdSql.Data.FirebirdClient;

namespace Kazuko_FnB.Data
{
    /// <summary>
    /// Đọc FbDataReader vào DataTable có đúng tên cột SQL gốc cho 7 báo cáo kho đợt B4;
    /// toàn bộ cột tiền/số lượng dùng kiểu decimal (không double).
    /// </summary>
    internal static class SqlReportB4Readers
    {
        public static DataTable ReadInventoryStockTable(FbCommand cmd)
        {
            var dt = new DataTable("Table0");
            dt.Columns.Add("NHOMHANG", typeof(string));
            dt.Columns.Add("MAHANG", typeof(string));
            dt.Columns.Add("TENHANG", typeof(string));
            dt.Columns.Add("DVT", typeof(string));
            dt.Columns.Add("TONTOITHIEU", typeof(decimal));
            dt.Columns.Add("TONTOIDA", typeof(decimal));
            dt.Columns.Add("GIABAN", typeof(decimal));
            dt.Columns.Add("GIAVON", typeof(decimal));
            dt.Columns.Add("TON", typeof(decimal));
            dt.Columns.Add("GIATRIVON", typeof(decimal));
            dt.Columns.Add("GIATRIBAN", typeof(decimal));

            using (FbDataReader r = cmd.ExecuteReader())
            {
                while (r.Read())
                {
                    DataRow row = dt.NewRow();
                    row["NHOMHANG"] = DbHelper.Str(r[0]) ?? "";
                    row["MAHANG"] = DbHelper.Str(r[1]) ?? "";
                    row["TENHANG"] = DbHelper.Str(r[2]) ?? "";
                    row["DVT"] = DbHelper.Str(r[3]) ?? "";
                    row["TONTOITHIEU"] = DbHelper.Dec(r[4]);
                    row["TONTOIDA"] = DbHelper.Dec(r[5]);
                    row["GIABAN"] = DbHelper.Dec(r[6]);
                    row["GIAVON"] = DbHelper.Dec(r[7]);
                    row["TON"] = DbHelper.Dec(r[8]);
                    row["GIATRIVON"] = DbHelper.Dec(r[9]);
                    row["GIATRIBAN"] = DbHelper.Dec(r[10]);
                    dt.Rows.Add(row);
                }
            }
            return dt;
        }

        public static DataTable ReadStockInOutSummaryRaw(FbCommand cmd)
        {
            var dt = new DataTable("RawXnt");
            dt.Columns.Add("NAME", typeof(string));
            dt.Columns.Add("CODE", typeof(string));
            dt.Columns.Add("NHOM", typeof(string));
            dt.Columns.Add("DVT", typeof(string));
            dt.Columns.Add("GIAVON", typeof(decimal));
            dt.Columns.Add("TONDAU", typeof(decimal));
            dt.Columns.Add("SLNHAP", typeof(decimal));
            dt.Columns.Add("SLXUAT", typeof(decimal));
            dt.Columns.Add("GTNHAP", typeof(decimal));
            dt.Columns.Add("GTXUAT", typeof(decimal));
            dt.Columns.Add("GTTONDAU", typeof(decimal));

            using (FbDataReader r = cmd.ExecuteReader())
            {
                while (r.Read())
                {
                    DataRow row = dt.NewRow();
                    row["NAME"] = DbHelper.Str(r[0]) ?? "";
                    row["CODE"] = DbHelper.Str(r[1]) ?? "";
                    row["NHOM"] = DbHelper.Str(r[2]) ?? "";
                    row["DVT"] = DbHelper.Str(r[3]) ?? "";
                    row["GIAVON"] = DbHelper.Dec(r[4]);
                    row["TONDAU"] = DbHelper.Dec(r[5]);
                    row["SLNHAP"] = DbHelper.Dec(r[6]);
                    row["SLXUAT"] = DbHelper.Dec(r[7]);
                    row["GTNHAP"] = DbHelper.Dec(r[8]);
                    row["GTXUAT"] = DbHelper.Dec(r[9]);
                    row["GTTONDAU"] = DbHelper.Dec(r[10]);
                    dt.Rows.Add(row);
                }
            }
            return dt;
        }

        public static DataTable ReadStockInOutDetailTable(FbCommand cmd)
        {
            var dt = new DataTable("Table0");
            dt.Columns.Add("NHOM", typeof(string));
            dt.Columns.Add("CODE", typeof(string));
            dt.Columns.Add("NAME", typeof(string));
            dt.Columns.Add("DVT", typeof(string));
            dt.Columns.Add("TONDAU", typeof(decimal));
            dt.Columns.Add("SLNHAPMUA", typeof(decimal));
            dt.Columns.Add("SLNHAPDIEUCHINH", typeof(decimal));
            dt.Columns.Add("SLNHAPCHUYENKHO", typeof(decimal));
            dt.Columns.Add("TONGNHAP", typeof(decimal));
            dt.Columns.Add("SLXUATBAN", typeof(decimal));
            dt.Columns.Add("SLXUATVATTU", typeof(decimal));
            dt.Columns.Add("SLXUATDIEUCHINH", typeof(decimal));
            dt.Columns.Add("SLXUATCHUYENKHO", typeof(decimal));
            dt.Columns.Add("SLXUATKHAC", typeof(decimal));
            dt.Columns.Add("TONGXUAT", typeof(decimal));
            dt.Columns.Add("TONKHO", typeof(decimal));

            using (FbDataReader r = cmd.ExecuteReader())
            {
                while (r.Read())
                {
                    DataRow row = dt.NewRow();
                    row["NHOM"] = DbHelper.Str(r[0]) ?? "";
                    row["CODE"] = DbHelper.Str(r[1]) ?? "";
                    row["NAME"] = DbHelper.Str(r[2]) ?? "";
                    row["DVT"] = DbHelper.Str(r[3]) ?? "";
                    row["TONDAU"] = DbHelper.Dec(r[4]);
                    row["SLNHAPMUA"] = DbHelper.Dec(r[5]);
                    row["SLNHAPDIEUCHINH"] = DbHelper.Dec(r[6]);
                    row["SLNHAPCHUYENKHO"] = DbHelper.Dec(r[7]);
                    row["TONGNHAP"] = DbHelper.Dec(r[8]);
                    row["SLXUATBAN"] = DbHelper.Dec(r[9]);
                    row["SLXUATVATTU"] = DbHelper.Dec(r[10]);
                    row["SLXUATDIEUCHINH"] = DbHelper.Dec(r[11]);
                    row["SLXUATCHUYENKHO"] = DbHelper.Dec(r[12]);
                    row["SLXUATKHAC"] = DbHelper.Dec(r[13]);
                    row["TONGXUAT"] = DbHelper.Dec(r[14]);
                    row["TONKHO"] = DbHelper.Dec(r[15]);
                    dt.Rows.Add(row);
                }
            }
            return dt;
        }

        public static DataTable ReadStockCardMovementsRaw(FbCommand cmd)
        {
            var dt = new DataTable("RawMovements");
            dt.Columns.Add("SOPHIEU", typeof(string));
            dt.Columns.Add("NGAY", typeof(DateTime));
            dt.Columns.Add("DIENGIAI", typeof(string));
            dt.Columns.Add("SLNHAP", typeof(decimal));
            dt.Columns.Add("SLXUAT", typeof(decimal));

            using (FbDataReader r = cmd.ExecuteReader())
            {
                while (r.Read())
                {
                    DataRow row = dt.NewRow();
                    row["SOPHIEU"] = DbHelper.Str(r[0]) ?? "";
                    row["NGAY"] = r[1] == null || r[1] is DBNull ? (object)DBNull.Value : Convert.ToDateTime(r[1]);
                    row["DIENGIAI"] = DbHelper.Str(r[2]) ?? "";
                    row["SLNHAP"] = DbHelper.Dec(r[3]);
                    row["SLXUAT"] = DbHelper.Dec(r[4]);
                    dt.Rows.Add(row);
                }
            }
            return dt;
        }

        public static DataTable ReadExpiryStockTable(FbCommand cmd)
        {
            var dt = new DataTable("Table0");
            dt.Columns.Add("MAHANG", typeof(string));
            dt.Columns.Add("TENHANG", typeof(string));
            dt.Columns.Add("DVT", typeof(string));
            dt.Columns.Add("NHOMHANG", typeof(string));
            dt.Columns.Add("TON", typeof(decimal));
            dt.Columns.Add("HANSUDUNG", typeof(DateTime));

            using (FbDataReader r = cmd.ExecuteReader())
            {
                while (r.Read())
                {
                    DataRow row = dt.NewRow();
                    row["MAHANG"] = DbHelper.Str(r[0]) ?? "";
                    row["TENHANG"] = DbHelper.Str(r[1]) ?? "";
                    row["DVT"] = DbHelper.Str(r[2]) ?? "";
                    row["NHOMHANG"] = DbHelper.Str(r[3]) ?? "";
                    row["TON"] = DbHelper.Dec(r[4]);
                    row["HANSUDUNG"] = r[5] == null || r[5] is DBNull ? (object)DBNull.Value : Convert.ToDateTime(r[5]);
                    dt.Rows.Add(row);
                }
            }
            return dt;
        }
    }
}
