using System;
using System.Data;
using FirebirdSql.Data.FirebirdClient;

namespace Kazuko_FnB.Data
{
    /// <summary>
    /// Đọc FbDataReader vào DataTable có đúng tên cột SQL gốc cho 9 báo cáo bán hàng và biểu đồ đợt B3;
    /// toàn bộ cột tiền/số lượng dùng kiểu decimal (không double).
    /// </summary>
    internal static class SqlReportB3Readers
    {
        public static DataTable ReadSalesDetailByDayTable0(FbCommand cmd)
        {
            var dt = new DataTable("Table0");
            dt.Columns.Add("ID", typeof(string));
            dt.Columns.Add("NGAY", typeof(DateTime));
            dt.Columns.Add("NAME", typeof(string));
            dt.Columns.Add("TONGCONG", typeof(decimal));
            dt.Columns.Add("TIENGIAMGIA", typeof(decimal));
            dt.Columns.Add("TIENHANG", typeof(decimal));
            dt.Columns.Add("TIENTHANHTOAN", typeof(decimal));
            dt.Columns.Add("TIENGIO", typeof(decimal));
            dt.Columns.Add("PHIDICHVU", typeof(decimal));
            dt.Columns.Add("TIENTHUE", typeof(decimal));
            dt.Columns.Add("CONGNO", typeof(decimal));
            dt.Columns.Add("KHACHHANG", typeof(string));

            using (FbDataReader r = cmd.ExecuteReader())
            {
                while (r.Read())
                {
                    DataRow row = dt.NewRow();
                    row["ID"] = DbHelper.Str(r[0]) ?? "";
                    row["NGAY"] = r[1] == null || r[1] is DBNull ? (object)DBNull.Value : Convert.ToDateTime(r[1]);
                    row["NAME"] = DbHelper.Str(r[2]) ?? "";
                    row["TONGCONG"] = DbHelper.Dec(r[3]);
                    row["TIENGIAMGIA"] = DbHelper.Dec(r[4]);
                    row["TIENHANG"] = DbHelper.Dec(r[5]);
                    row["TIENTHANHTOAN"] = DbHelper.Dec(r[6]);
                    row["TIENGIO"] = DbHelper.Dec(r[7]);
                    row["PHIDICHVU"] = DbHelper.Dec(r[8]);
                    row["TIENTHUE"] = DbHelper.Dec(r[9]);
                    row["CONGNO"] = DbHelper.Dec(r[10]);
                    row["KHACHHANG"] = DbHelper.Str(r[11]) ?? "";
                    dt.Rows.Add(row);
                }
            }
            return dt;
        }

        public static DataTable ReadSalesDetailByDayTable1(FbCommand cmd)
        {
            var dt = new DataTable("Table1");
            dt.Columns.Add("PARENTID", typeof(string));
            dt.Columns.Add("TENHANG", typeof(string));
            dt.Columns.Add("SOLUONG", typeof(decimal));
            dt.Columns.Add("DONGIA", typeof(decimal));
            dt.Columns.Add("THANHTIEN", typeof(decimal));
            dt.Columns.Add("TILEGIAMGIA", typeof(decimal));
            dt.Columns.Add("TIENGIAMGIA", typeof(decimal));

            using (FbDataReader r = cmd.ExecuteReader())
            {
                while (r.Read())
                {
                    DataRow row = dt.NewRow();
                    row["PARENTID"] = DbHelper.Str(r[0]) ?? "";
                    row["TENHANG"] = DbHelper.Str(r[1]) ?? "";
                    row["SOLUONG"] = DbHelper.Dec(r[2]);
                    row["DONGIA"] = DbHelper.Dec(r[3]);
                    row["THANHTIEN"] = DbHelper.Dec(r[4]);
                    row["TILEGIAMGIA"] = DbHelper.Dec(r[5]);
                    row["TIENGIAMGIA"] = DbHelper.Dec(r[6]);
                    dt.Rows.Add(row);
                }
            }
            return dt;
        }

        public static DataTable ReadSalesDetailByInvoiceTable(FbCommand cmd)
        {
            var dt = new DataTable("Table0");
            dt.Columns.Add("TENHANG", typeof(string));
            dt.Columns.Add("SOPHIEU", typeof(string));
            dt.Columns.Add("CKDONHANG", typeof(decimal));
            dt.Columns.Add("TIENGIAMGIA", typeof(decimal));
            dt.Columns.Add("GIOTHANHTOAN", typeof(DateTime));
            dt.Columns.Add("NHANVIEN", typeof(string));
            dt.Columns.Add("THUNGAN", typeof(string));
            dt.Columns.Add("DVT", typeof(string));
            dt.Columns.Add("SOLUONG", typeof(decimal));
            dt.Columns.Add("DONGIA", typeof(decimal));
            dt.Columns.Add("TILEGIAMGIA", typeof(decimal));
            dt.Columns.Add("THANHTIEN", typeof(decimal));
            dt.Columns.Add("TOTAL", typeof(decimal));
            dt.Columns.Add("TONGCONG", typeof(decimal));

            using (FbDataReader r = cmd.ExecuteReader())
            {
                while (r.Read())
                {
                    DataRow row = dt.NewRow();
                    row["TENHANG"] = DbHelper.Str(r[0]) ?? "";
                    row["SOPHIEU"] = DbHelper.Str(r[1]) ?? "";
                    row["CKDONHANG"] = DbHelper.Dec(r[2]);
                    row["TIENGIAMGIA"] = DbHelper.Dec(r[3]);
                    row["GIOTHANHTOAN"] = r[4] == null || r[4] is DBNull ? (object)DBNull.Value : Convert.ToDateTime(r[4]);
                    row["NHANVIEN"] = DbHelper.Str(r[5]) ?? "";
                    row["THUNGAN"] = DbHelper.Str(r[6]) ?? "";
                    row["DVT"] = DbHelper.Str(r[7]) ?? "";
                    row["SOLUONG"] = DbHelper.Dec(r[8]);
                    row["DONGIA"] = DbHelper.Dec(r[9]);
                    row["TILEGIAMGIA"] = DbHelper.Dec(r[10]);
                    row["THANHTIEN"] = DbHelper.Dec(r[11]);
                    row["TOTAL"] = DbHelper.Dec(r[12]);
                    row["TONGCONG"] = DbHelper.Dec(r[13]);
                    dt.Rows.Add(row);
                }
            }
            return dt;
        }

        public static DataTable ReadRevenueByItemTypeTable(FbCommand cmd)
        {
            var dt = new DataTable("Table0");
            dt.Columns.Add("NGAY", typeof(DateTime));
            dt.Columns.Add("DOAN", typeof(decimal));
            dt.Columns.Add("DOUONG", typeof(decimal));
            dt.Columns.Add("DICHVU", typeof(decimal));
            dt.Columns.Add("DOKHAC", typeof(decimal));
            dt.Columns.Add("TONGCONG", typeof(decimal));

            using (FbDataReader r = cmd.ExecuteReader())
            {
                while (r.Read())
                {
                    DataRow row = dt.NewRow();
                    row["NGAY"] = r[0] == null || r[0] is DBNull ? (object)DBNull.Value : Convert.ToDateTime(r[0]);
                    row["DOAN"] = DbHelper.Dec(r[1]);
                    row["DOUONG"] = DbHelper.Dec(r[2]);
                    row["DICHVU"] = DbHelper.Dec(r[3]);
                    row["DOKHAC"] = DbHelper.Dec(r[4]);
                    row["TONGCONG"] = DbHelper.Dec(r[5]);
                    dt.Rows.Add(row);
                }
            }
            return dt;
        }

        public static DataTable ReadMonthlySalesTable(FbCommand cmd)
        {
            var dt = new DataTable("Table0");
            dt.Columns.Add("NHOM", typeof(string));
            dt.Columns.Add("CODE", typeof(string));
            dt.Columns.Add("NAME", typeof(string));
            dt.Columns.Add("DVT", typeof(string));
            for (int d = 1; d <= 31; d++)
                dt.Columns.Add("D" + d.ToString("00"), typeof(decimal));

            using (FbDataReader r = cmd.ExecuteReader())
            {
                while (r.Read())
                {
                    DataRow row = dt.NewRow();
                    row["NHOM"] = DbHelper.Str(r[0]) ?? "";
                    row["CODE"] = DbHelper.Str(r[1]) ?? "";
                    row["NAME"] = DbHelper.Str(r[2]) ?? "";
                    row["DVT"] = DbHelper.Str(r[3]) ?? "";
                    for (int d = 1; d <= 31; d++)
                        row["D" + d.ToString("00")] = DbHelper.Dec(r[3 + d]);
                    dt.Rows.Add(row);
                }
            }
            return dt;
        }

        public static DataTable ReadNameTotalTable(FbCommand cmd)
        {
            var dt = new DataTable("Table0");
            dt.Columns.Add("NAME", typeof(string));
            dt.Columns.Add("TONGCONG", typeof(decimal));

            using (FbDataReader r = cmd.ExecuteReader())
            {
                while (r.Read())
                {
                    DataRow row = dt.NewRow();
                    row["NAME"] = DbHelper.Str(r[0]) ?? "";
                    row["TONGCONG"] = DbHelper.Dec(r[1]);
                    dt.Rows.Add(row);
                }
            }
            return dt;
        }

        public static DataTable ReadChartRevenueByDayRaw(FbCommand cmd)
        {
            var dt = new DataTable("Table0");
            dt.Columns.Add("NGAY", typeof(int));
            for (int m = 1; m <= 12; m++)
                dt.Columns.Add("THANG" + m, typeof(decimal));

            using (FbDataReader r = cmd.ExecuteReader())
            {
                while (r.Read())
                {
                    DataRow row = dt.NewRow();
                    row["NGAY"] = DbHelper.Int(r[0]);
                    for (int m = 1; m <= 12; m++)
                        row["THANG" + m] = DbHelper.Dec(r[m]);
                    dt.Rows.Add(row);
                }
            }
            return dt;
        }

        public static DataTable ReadChartRevenueByMonthRaw(FbCommand cmd)
        {
            var dt = new DataTable("RawMonth");
            dt.Columns.Add("NAM", typeof(int));
            dt.Columns.Add("THANG", typeof(int));
            dt.Columns.Add("TONGCONG", typeof(decimal));

            using (FbDataReader r = cmd.ExecuteReader())
            {
                while (r.Read())
                {
                    DataRow row = dt.NewRow();
                    row["NAM"] = DbHelper.Int(r[0]);
                    row["THANG"] = DbHelper.Int(r[1]);
                    row["TONGCONG"] = DbHelper.Dec(r[2]);
                    dt.Rows.Add(row);
                }
            }
            return dt;
        }
    }
}
