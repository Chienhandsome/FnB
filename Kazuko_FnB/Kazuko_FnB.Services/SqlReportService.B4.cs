using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Services
{
    /// <summary>
    /// Phần điều phối thực thi, lọc lookup theo báo cáo và kiểm quyền "Xem giá nhập" cho 7 báo cáo kho đợt B4
    /// (TONKHO, XNT, XNT-CT, THEKHO, HSD-TON, HSD-HET, HSD-THEO).
    /// </summary>
    public sealed partial class SqlReportService
    {
        private static readonly string[] InventoryStockCostColumns = { "GIAVON", "GIATRIVON" };

        private static readonly string[] StockInOutSummaryCostColumns =
        {
            "GIAVON", "GIATRITONDAU", "GIATRINHAP", "GIATRIXUAT", "GIATRITON"
        };

        /// <summary>Đọc danh sách mục chọn LOOKUP có xét mã báo cáo (THEKHO lọc DMATHANG loại '0' hoặc '2').</summary>
        public List<SqlReportLookupItem> LoadLookupItems(string tableName, SqlReportCode reportCode)
        {
            return _repository.LoadLookupItems(tableName, reportCode);
        }

        private bool TryExecuteB4(
            SqlReportCode code,
            SqlReportRequest request,
            DateTime fromDate,
            DateTime toDate,
            out DataTable table)
        {
            table = null;
            switch (code)
            {
                case SqlReportCode.InventoryStock:
                    table = _repository.ExecuteInventoryStock(
                        toDate,
                        ReadString(request.ParamValues, "@DKHOHANGID"),
                        ReadProductGroupParam(request.ParamValues, "@DNHOMMATHANGID", "@DNHOMHANGID"));
                    return true;

                case SqlReportCode.StockInOutSummary:
                    using (DataTable raw = _repository.ExecuteStockInOutSummaryRaw(
                        fromDate,
                        toDate,
                        ReadString(request.ParamValues, "@DKHOHANGID"),
                        ReadProductGroupParam(request.ParamValues, "@DNHOMHANGID", "@DNHOMMATHANGID")))
                    {
                        table = SqlReportB4PostProcessor.BuildStockInOutSummaryTable(raw);
                    }
                    return true;

                case SqlReportCode.StockInOutDetail:
                    table = _repository.ExecuteStockInOutDetail(
                        ReadString(request.ParamValues, "@DKHOHANGID"));
                    return true;

                case SqlReportCode.StockCard:
                    {
                        StockCardRawData raw = _repository.ExecuteStockCardRaw(
                            fromDate,
                            toDate,
                            ReadString(request.ParamValues, "@DMATHANGID"),
                            ReadString(request.ParamValues, "@DKHOHANGID"));
                        try
                        {
                            table = SqlReportB4PostProcessor.BuildStockCardTable(raw);
                        }
                        finally
                        {
                            if (raw != null && raw.Movements != null)
                                raw.Movements.Dispose();
                        }
                        return true;
                    }

                case SqlReportCode.ExpiryInventoryStock:
                    table = _repository.ExecuteExpiryInventoryStock(
                        toDate,
                        ReadString(request.ParamValues, "@DKHOHANGID"),
                        ReadProductGroupParam(request.ParamValues, "@DNHOMMATHANGID", "@DNHOMHANGID"));
                    return true;

                case SqlReportCode.ExpiredStock:
                    table = _repository.ExecuteExpiredStock(
                        toDate,
                        ReadString(request.ParamValues, "@DKHOHANGID"),
                        ReadProductGroupParam(request.ParamValues, "@DNHOMMATHANGID", "@DNHOMHANGID"));
                    return true;

                case SqlReportCode.StockByExpiry:
                    table = _repository.ExecuteStockByExpiry(
                        fromDate,
                        toDate,
                        ReadString(request.ParamValues, "@DKHOHANGID"),
                        ReadProductGroupParam(request.ParamValues, "@DNHOMMATHANGID", "@DNHOMHANGID"));
                    return true;

                default:
                    return false;
            }
        }

        /// <summary>
        /// Quy tắc 5 (docs/specs/bao-cao/b4-kho.md): khi người dùng không có quyền "Xem giá nhập",
        /// TONKHO và XNT vẫn chạy báo cáo số lượng nhưng các cột giá vốn / giá trị vốn được gán 0 trong Table0
        /// (giữ cột để mẫu in FastReport không lỗi; ô in hiện 0) và bị loại khỏi lưới hiển thị / Excel / sao chép.
        /// GIABAN và GIATRIBAN của TONKHO không bị ảnh hưởng.
        /// </summary>
        private static void ApplyB4CostVisibility(SqlReportResult result, UserSession session)
        {
            if (result == null || CanViewCost(session))
                return;

            string[] restrictedCols = null;
            if (result.Code == SqlReportCode.InventoryStock)
                restrictedCols = InventoryStockCostColumns;
            else if (result.Code == SqlReportCode.StockInOutSummary)
                restrictedCols = StockInOutSummaryCostColumns;

            if (restrictedCols == null)
                return;

            SqlReportB4PostProcessor.ZeroOutColumns(result.Table, restrictedCols);

            var restrictedSet = new HashSet<string>(restrictedCols, StringComparer.OrdinalIgnoreCase);
            var adjusted = new List<SqlReportColumnMeta>(result.Columns.Count);
            for (int i = 0; i < result.Columns.Count; i++)
            {
                SqlReportColumnMeta src = result.Columns[i];
                if (src == null)
                    continue;
                bool isRestricted = restrictedSet.Contains(src.ColumnName ?? "");
                adjusted.Add(new SqlReportColumnMeta
                {
                    ColumnName = src.ColumnName,
                    HeaderText = src.HeaderText,
                    IsDecimal = src.IsDecimal,
                    IsDate = src.IsDate,
                    IsDateTime = src.IsDateTime,
                    IsHidden = src.IsHidden || isRestricted,
                    ExcludeFromGrid = src.ExcludeFromGrid || isRestricted
                });
            }
            result.Columns = adjusted;
        }
    }

    /// <summary>
    /// Logic hậu xử lý thuần C# (AfterGetData từ code.cs gốc) cho XNT và THEKHO đợt B4.
    /// Toàn bộ tính toán dùng kiểu decimal (không double) và không truy vấn DB trực tiếp.
    /// </summary>
    public static class SqlReportB4PostProcessor
    {
        public const string RowOpeningStock = "TỒN ĐẦU KỲ";
        public const string RowClosingStock = "TỒN CUỐI KỲ";

        /// <summary>
        /// AfterGetData của BÁO CÁO TỔNG HỢP XUẤT NHẬP TỒN (XNT, code.cs gốc):
        /// - Một GIAVON mới nhất cho mọi giá trị; Ton = TonDau + SlNhap - SlXuat; GiaTriTon = GtTonDau + GtNhap - GtXuat.
        /// - Nếu Ton == 0 thì GiaVon = 0.
        /// - Chỉ giữ dòng có TonDau, SlNhap, SlXuat hoặc Ton khác 0.
        /// </summary>
        public static DataTable BuildStockInOutSummaryTable(DataTable rawTable)
        {
            var dt = new DataTable("Table0");
            dt.Columns.Add("NHOMHANG", typeof(string));
            dt.Columns.Add("MAHANG", typeof(string));
            dt.Columns.Add("TENHANG", typeof(string));
            dt.Columns.Add("DVT", typeof(string));
            dt.Columns.Add("GIAVON", typeof(decimal));
            dt.Columns.Add("TONDAU", typeof(decimal));
            dt.Columns.Add("GIATRITONDAU", typeof(decimal));
            dt.Columns.Add("NHAP", typeof(decimal));
            dt.Columns.Add("GIATRINHAP", typeof(decimal));
            dt.Columns.Add("XUAT", typeof(decimal));
            dt.Columns.Add("GIATRIXUAT", typeof(decimal));
            dt.Columns.Add("TON", typeof(decimal));
            dt.Columns.Add("GIATRITON", typeof(decimal));

            if (rawTable == null)
                return dt;

            for (int i = 0; i < rawTable.Rows.Count; i++)
            {
                DataRow r = rawTable.Rows[i];
                string maHang = ReadCellString(r, "CODE");
                string tenHang = ReadCellString(r, "NAME");
                string nhomHang = ReadCellString(r, "NHOM");
                string dvt = ReadCellString(r, "DVT");

                decimal giaVon = SqlReportPostProcessor.ToDecimal(r["GIAVON"]);
                decimal tonDau = SqlReportPostProcessor.ToDecimal(r["TONDAU"]);
                decimal gtTonDau = SqlReportPostProcessor.ToDecimal(r["GTTONDAU"]);
                decimal slNhap = SqlReportPostProcessor.ToDecimal(r["SLNHAP"]);
                decimal gtNhap = SqlReportPostProcessor.ToDecimal(r["GTNHAP"]);
                decimal slXuat = SqlReportPostProcessor.ToDecimal(r["SLXUAT"]);
                decimal gtXuat = SqlReportPostProcessor.ToDecimal(r["GTXUAT"]);

                decimal ton = tonDau + slNhap - slXuat;
                decimal giaTriTon = gtTonDau + gtNhap - gtXuat;

                if (ton == 0m)
                    giaVon = 0m;

                if (tonDau != 0m || slNhap != 0m || slXuat != 0m || ton != 0m)
                {
                    DataRow newRow = dt.NewRow();
                    newRow["NHOMHANG"] = nhomHang;
                    newRow["MAHANG"] = maHang;
                    newRow["TENHANG"] = tenHang;
                    newRow["DVT"] = dvt;
                    newRow["GIAVON"] = giaVon;
                    newRow["TONDAU"] = tonDau;
                    newRow["GIATRITONDAU"] = gtTonDau;
                    newRow["NHAP"] = slNhap;
                    newRow["GIATRINHAP"] = gtNhap;
                    newRow["XUAT"] = slXuat;
                    newRow["GIATRIXUAT"] = gtXuat;
                    newRow["TON"] = ton;
                    newRow["GIATRITON"] = giaTriTon;
                    dt.Rows.Add(newRow);
                }
            }

            return dt;
        }

        /// <summary>
        /// AfterGetData của THẺ KHO (THEKHO, code.cs gốc):
        /// - Dòng đầu: TỒN ĐẦU KỲ (MODE = -1).
        /// - Từng phiếu trong kỳ (MODE = 0, đã sắp theo NGAY, TIMECREATED): cộng dồn SLTON; các cột giá trị bằng 0.
        /// - Dòng cuối: TỒN CUỐI KỲ (MODE = 1).
        /// - GIATON tính theo công thức AddRow gốc (SlTon == 0 ? 0 : Round(GiaTriTon / SlTon, 2)).
        /// </summary>
        public static DataTable BuildStockCardTable(StockCardRawData raw)
        {
            var dt = new DataTable("Table0");
            dt.Columns.Add("SOPHIEU", typeof(string));
            dt.Columns.Add("NGAYTHANG", typeof(DateTime));
            dt.Columns.Add("DIENGIAI", typeof(string));
            dt.Columns.Add("SLNHAP", typeof(decimal));
            dt.Columns.Add("SLXUAT", typeof(decimal));
            dt.Columns.Add("SLTON", typeof(decimal));
            dt.Columns.Add("MODE", typeof(int));
            dt.Columns.Add("GIATRINHAP", typeof(decimal));
            dt.Columns.Add("GIATRIXUAT", typeof(decimal));
            dt.Columns.Add("GIATRITON", typeof(decimal));
            dt.Columns.Add("GIANHAP", typeof(decimal));
            dt.Columns.Add("GIAXUAT", typeof(decimal));
            dt.Columns.Add("GIATON", typeof(decimal));

            decimal slTon = raw == null ? 0m : raw.OpeningQuantity;

            AddStockCardRow(
                dt, "", DBNull.Value, RowOpeningStock,
                DBNull.Value, DBNull.Value, slTon,
                -1, DBNull.Value, DBNull.Value, 0m,
                DBNull.Value, DBNull.Value);

            if (raw != null && raw.Movements != null)
            {
                for (int i = 0; i < raw.Movements.Rows.Count; i++)
                {
                    DataRow r = raw.Movements.Rows[i];
                    decimal slNhap = SqlReportPostProcessor.ToDecimal(r["SLNHAP"]);
                    decimal slXuat = SqlReportPostProcessor.ToDecimal(r["SLXUAT"]);
                    slTon = slTon + slNhap - slXuat;

                    AddStockCardRow(
                        dt,
                        ReadCellString(r, "SOPHIEU"),
                        r["NGAY"],
                        ReadCellString(r, "DIENGIAI"),
                        slNhap,
                        slXuat,
                        slTon,
                        0,
                        0m,
                        0m,
                        0m,
                        0m,
                        0m);
                }
            }

            AddStockCardRow(
                dt, "", DBNull.Value, RowClosingStock,
                DBNull.Value, DBNull.Value, slTon,
                1, DBNull.Value, DBNull.Value, 0m,
                DBNull.Value, DBNull.Value);

            return dt;
        }

        public static void ZeroOutColumns(DataTable table, params string[] columnNames)
        {
            if (table == null || columnNames == null || columnNames.Length == 0)
                return;

            var cols = new List<DataColumn>();
            for (int i = 0; i < columnNames.Length; i++)
            {
                string name = columnNames[i];
                if (!string.IsNullOrEmpty(name) && table.Columns.Contains(name))
                    cols.Add(table.Columns[name]);
            }
            if (cols.Count == 0)
                return;

            for (int r = 0; r < table.Rows.Count; r++)
            {
                DataRow row = table.Rows[r];
                for (int c = 0; c < cols.Count; c++)
                    row[cols[c]] = 0m;
            }
        }

        private static void AddStockCardRow(
            DataTable dt,
            string soPhieu,
            object ngayThang,
            string dienGiai,
            object slNhap,
            object slXuat,
            object slTon,
            int mode,
            object giaTriNhap,
            object giaTriXuat,
            object giaTriTon,
            object giaNhap,
            object giaXuat)
        {
            DataRow r = dt.NewRow();
            r["SOPHIEU"] = soPhieu ?? "";
            r["NGAYTHANG"] = ngayThang ?? DBNull.Value;
            r["DIENGIAI"] = dienGiai ?? "";
            r["SLNHAP"] = slNhap ?? DBNull.Value;
            r["SLXUAT"] = slXuat ?? DBNull.Value;
            r["SLTON"] = slTon ?? DBNull.Value;
            r["MODE"] = mode;
            r["GIATRINHAP"] = giaTriNhap ?? DBNull.Value;
            r["GIATRIXUAT"] = giaTriXuat ?? DBNull.Value;
            r["GIATRITON"] = giaTriTon ?? DBNull.Value;
            r["GIANHAP"] = giaNhap ?? DBNull.Value;
            r["GIAXUAT"] = giaXuat ?? DBNull.Value;
            if (slTon != null && !(slTon is DBNull))
            {
                decimal tonDec = SqlReportPostProcessor.ToDecimal(slTon);
                decimal gtTonDec = SqlReportPostProcessor.ToDecimal(giaTriTon);
                r["GIATON"] = tonDec == 0m ? 0m : Math.Round(gtTonDec / tonDec, 2);
            }
            dt.Rows.Add(r);
        }

        private static string ReadCellString(DataRow row, string colName)
        {
            if (row == null || !row.Table.Columns.Contains(colName))
                return "";
            object v = row[colName];
            return v == null || v is DBNull ? "" : Convert.ToString(v, CultureInfo.CurrentCulture) ?? "";
        }
    }
}
