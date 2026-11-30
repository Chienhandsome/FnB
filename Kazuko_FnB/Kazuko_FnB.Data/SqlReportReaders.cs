using System;
using System.Data;
using FirebirdSql.Data.FirebirdClient;

namespace Kazuko_FnB.Data
{
    /// <summary>
    /// Đọc FbDataReader vào DataTable "Table0" có schema cố định đúng tên cột SQL gốc
    /// và kiểu decimal cho toàn bộ cột tiền/số lượng (không double).
    /// </summary>
    internal static class SqlReportReaders
    {
        public static DataTable ReadDebtPeriodTable(FbCommand cmd)
        {
            var dt = new DataTable("Table0");
            dt.Columns.Add("ID", typeof(string));
            dt.Columns.Add("TENKHACH", typeof(string));
            dt.Columns.Add("NHOMKHACH", typeof(string));
            dt.Columns.Add("MAKHACH", typeof(string));
            dt.Columns.Add("DIACHI", typeof(string));
            dt.Columns.Add("DIENTHOAI", typeof(string));
            dt.Columns.Add("EMAIL", typeof(string));
            dt.Columns.Add("NODAU", typeof(decimal));
            dt.Columns.Add("MUA", typeof(decimal));
            dt.Columns.Add("THANHTOAN", typeof(decimal));
            dt.Columns.Add("NOCUOI", typeof(decimal));

            using (FbDataReader r = cmd.ExecuteReader())
            {
                while (r.Read())
                {
                    DataRow row = dt.NewRow();
                    row["ID"] = DbHelper.Str(r["ID"]) ?? "";
                    row["TENKHACH"] = DbHelper.Str(r["TENKHACH"]) ?? "";
                    row["NHOMKHACH"] = DbHelper.Str(r["NHOMKHACH"]) ?? "";
                    row["MAKHACH"] = DbHelper.Str(r["MAKHACH"]) ?? "";
                    row["DIACHI"] = DbHelper.Str(r["DIACHI"]) ?? "";
                    row["DIENTHOAI"] = DbHelper.Str(r["DIENTHOAI"]) ?? "";
                    row["EMAIL"] = DbHelper.Str(r["EMAIL"]) ?? "";
                    row["NODAU"] = DbHelper.Dec(r["NODAU"]);
                    row["MUA"] = DbHelper.Dec(r["MUA"]);
                    row["THANHTOAN"] = DbHelper.Dec(r["THANHTOAN"]);
                    row["NOCUOI"] = DbHelper.Dec(r["NOCUOI"]);
                    dt.Rows.Add(row);
                }
            }
            return dt;
        }

        public static DataTable ReadDebtSummaryTable(FbCommand cmd)
        {
            var dt = new DataTable("Table0");
            dt.Columns.Add("NHOMKHACH", typeof(string));
            dt.Columns.Add("MAKHACH", typeof(string));
            dt.Columns.Add("TENKHACH", typeof(string));
            dt.Columns.Add("DIACHI", typeof(string));
            dt.Columns.Add("DIENTHOAI", typeof(string));
            dt.Columns.Add("EMAIL", typeof(string));
            dt.Columns.Add("TONGNO", typeof(decimal));

            using (FbDataReader r = cmd.ExecuteReader())
            {
                while (r.Read())
                {
                    DataRow row = dt.NewRow();
                    row["NHOMKHACH"] = DbHelper.Str(r["NHOMKHACH"]) ?? "";
                    row["MAKHACH"] = DbHelper.Str(r["MAKHACH"]) ?? "";
                    row["TENKHACH"] = DbHelper.Str(r["TENKHACH"]) ?? "";
                    row["DIACHI"] = DbHelper.Str(r["DIACHI"]) ?? "";
                    row["DIENTHOAI"] = DbHelper.Str(r["DIENTHOAI"]) ?? "";
                    row["EMAIL"] = DbHelper.Str(r["EMAIL"]) ?? "";
                    row["TONGNO"] = DbHelper.Dec(r["TONGNO"]);
                    dt.Rows.Add(row);
                }
            }
            return dt;
        }

        public static DataTable ReadReconcileTable(FbCommand cmd, bool hasDiscountRate)
        {
            var dt = new DataTable("Table0");
            dt.Columns.Add("LOAI", typeof(int));
            dt.Columns.Add("NGAY", typeof(DateTime));
            dt.Columns.Add("SO", typeof(string));
            dt.Columns.Add("MAHANG", typeof(string));
            dt.Columns.Add("TENHANG", typeof(string));
            dt.Columns.Add("DVT", typeof(string));
            dt.Columns.Add("TONGCONG", typeof(decimal));
            dt.Columns.Add("THANHTOAN", typeof(decimal));
            dt.Columns.Add("THANHTIEN", typeof(decimal));
            dt.Columns.Add("SOLUONG", typeof(decimal));
            dt.Columns.Add("DONGIA", typeof(decimal));
            dt.Columns.Add("THU", typeof(decimal));
            dt.Columns.Add("CHI", typeof(decimal));
            if (hasDiscountRate)
                dt.Columns.Add("TILEGIAMGIA", typeof(decimal));

            using (FbDataReader r = cmd.ExecuteReader())
            {
                while (r.Read())
                {
                    DataRow row = dt.NewRow();
                    row["LOAI"] = DbHelper.Int(r["LOAI"]);
                    row["NGAY"] = r["NGAY"] == null || r["NGAY"] is DBNull ? (object)DBNull.Value : Convert.ToDateTime(r["NGAY"]);
                    row["SO"] = DbHelper.Str(r["SO"]) ?? "";
                    row["MAHANG"] = DbHelper.Str(r["MAHANG"]) ?? "";
                    row["TENHANG"] = DbHelper.Str(r["TENHANG"]) ?? "";
                    row["DVT"] = DbHelper.Str(r["DVT"]) ?? "";
                    row["TONGCONG"] = DbHelper.Dec(r["TONGCONG"]);
                    row["THANHTOAN"] = DbHelper.Dec(r["THANHTOAN"]);
                    row["THANHTIEN"] = DbHelper.Dec(r["THANHTIEN"]);
                    row["SOLUONG"] = DbHelper.Dec(r["SOLUONG"]);
                    row["DONGIA"] = DbHelper.Dec(r["DONGIA"]);
                    row["THU"] = DbHelper.Dec(r["THU"]);
                    row["CHI"] = DbHelper.Dec(r["CHI"]);
                    if (hasDiscountRate)
                        row["TILEGIAMGIA"] = DbHelper.Dec(r["TILEGIAMGIA"]);
                    dt.Rows.Add(row);
                }
            }
            return dt;
        }

        public static DataTable ReadCashFundTable(FbCommand cmd)
        {
            var dt = new DataTable("Table0");
            dt.Columns.Add("NGAY", typeof(DateTime));
            dt.Columns.Add("SOPHIEU", typeof(string));
            dt.Columns.Add("DIENGIAI", typeof(string));
            dt.Columns.Add("THOIGIAN", typeof(DateTime));
            dt.Columns.Add("TAOBOI", typeof(string));
            dt.Columns.Add("THU", typeof(decimal));
            dt.Columns.Add("CHI", typeof(decimal));
            dt.Columns.Add("LOAI", typeof(int));
            dt.Columns.Add("TON", typeof(decimal));

            using (FbDataReader r = cmd.ExecuteReader())
            {
                while (r.Read())
                {
                    DataRow row = dt.NewRow();
                    row["NGAY"] = r["NGAY"] == null || r["NGAY"] is DBNull ? (object)DBNull.Value : Convert.ToDateTime(r["NGAY"]);
                    row["SOPHIEU"] = DbHelper.Str(r["SOPHIEU"]) ?? "";
                    row["DIENGIAI"] = DbHelper.Str(r["DIENGIAI"]) ?? "";
                    row["THOIGIAN"] = r["THOIGIAN"] == null || r["THOIGIAN"] is DBNull ? (object)DBNull.Value : Convert.ToDateTime(r["THOIGIAN"]);
                    row["TAOBOI"] = DbHelper.Str(r["TAOBOI"]) ?? "";
                    row["THU"] = DbHelper.Dec(r["THU"]);
                    row["CHI"] = DbHelper.Dec(r["CHI"]);
                    row["LOAI"] = DbHelper.Int(r["LOAI"]);
                    row["TON"] = DbHelper.Dec(r["TON"]);
                    dt.Rows.Add(row);
                }
            }
            return dt;
        }
    }
}
