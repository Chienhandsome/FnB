using System;
using System.Collections.Generic;
using System.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;

namespace Kazuko_FnB.UI.Printing
{
    /// <summary>
    /// Dựng DataSet ("Data" gồm 3 bảng theo đúng thứ tự: Table0 = hóa đơn, Table1 = mặt hàng, Table2 = thu chi)
    /// và đầy đủ tham số cho 4 mẫu STEMPLATE Báo cáo kết ca (SFORMID 1f516fe7-3b71-4cbf-a3e8-61ad116bfa79).
    /// </summary>
    internal static class ShiftClosingReportDataBuilder
    {
        public static PrintJobData Build(
            TouchStatsData data,
            CompanyPrintInfo companyInfo,
            string printedBy,
            DateTime printDateTime)
        {
            TouchStatsData src = data ?? new TouchStatsData { SelectedDate = printDateTime.Date };
            TouchStatsSummary summary = src.Summary ?? TouchStatsCalculator.ComputeSummary(src.Bills, src.CashFlows);
            CompanyPrintInfo company = companyInfo ?? new CompanyPrintInfo();
            string actor = printedBy ?? "";

            var ds = new DataSet("Data");
            ds.Tables.Add(BuildBillsTable0(src.Bills, actor));
            ds.Tables.Add(BuildItemsTable1(src.Items));
            ds.Tables.Add(BuildCashFlowsTable2(src.CashFlows));

            DateTime selectedDate = src.SelectedDate == DateTime.MinValue ? printDateTime.Date : src.SelectedDate.Date;
            DateTime effectiveNow = printDateTime == DateTime.MinValue ? ServerClock.Now : printDateTime;

            var job = new PrintJobData
            {
                DataSet = ds,
                DefaultFileName = "Bao-cao-ket-ca-" + selectedDate.ToString("yyyyMMdd"),
                PreviewTitle = "BÁO CÁO KẾT CA"
            };

            // 12 tham số nghiệp vụ kết ca
            job.Parameters["Ngày"] = selectedDate;
            job.Parameters["Tiền mặt"] = summary.TienMat;
            job.Parameters["Trừ tích lũy"] = summary.TruTichLuy;
            job.Parameters["Chuyển khoản"] = summary.ChuyenKhoan;
            job.Parameters["Tiền thẻ"] = summary.The;
            job.Parameters["Voucher"] = summary.Voucher;
            job.Parameters["Thẻ trả trước"] = summary.TheTraTruoc;
            job.Parameters["Tổng thu"] = summary.TongThu;
            job.Parameters["Tổng chi"] = summary.TongChi;
            job.Parameters["Thanh toán"] = summary.TienThanhToan;
            job.Parameters["Tiền nợ"] = summary.CongNo;
            job.Parameters["Tổng cộng"] = summary.Tong;

            // Tham số chung công ty / người in / ngày giờ in
            job.Parameters[PrintConstants.ConfigCompanyName] = company.CompanyName ?? "";
            job.Parameters[PrintConstants.ConfigCompanyAddress] = company.CompanyAddress ?? "";
            job.Parameters[PrintConstants.ConfigCompanyPhone] = company.CompanyPhone ?? "";
            job.Parameters[PrintConstants.ConfigCompanyEmail] = company.CompanyEmail ?? "";
            job.Parameters[PrintConstants.ConfigCompanyFax] = company.CompanyFax ?? "";
            job.Parameters[PrintConstants.PrintedByParameterName] = actor;
            job.Parameters["Date"] = effectiveNow;

            return job;
        }

        private static DataTable BuildBillsTable0(IList<TouchStatsBillRow> bills, string actor)
        {
            var t = new DataTable("Table0");
            t.Columns.Add("ID", typeof(string));
            t.Columns.Add("NAME", typeof(string));
            t.Columns.Add("NGAY", typeof(DateTime));
            t.Columns.Add("NOTE", typeof(string));
            t.Columns.Add("BATDAU", typeof(DateTime));
            t.Columns.Add("KETTHUC", typeof(DateTime));
            t.Columns.Add("GIOTHANHTOAN", typeof(DateTime));
            t.Columns.Add("SOKHACH", typeof(int));
            t.Columns.Add("TIENHANG", typeof(decimal));
            t.Columns.Add("TIENHANGCHUAGIAM", typeof(decimal));
            t.Columns.Add("GIAMGIAMATHANG", typeof(decimal));
            t.Columns.Add("TIENGIAMGIA", typeof(decimal));
            t.Columns.Add("TILEGIAMGIA", typeof(decimal));
            t.Columns.Add("TIENGIAMGIATONG", typeof(decimal));
            t.Columns.Add("TIENTHUE", typeof(decimal));
            t.Columns.Add("TILETHUE", typeof(decimal));
            t.Columns.Add("PHIDICHVU", typeof(decimal));
            t.Columns.Add("PHIVANCHUYEN", typeof(decimal));
            t.Columns.Add("TONGCONG", typeof(decimal));
            t.Columns.Add("KHACHDUA", typeof(decimal));
            t.Columns.Add("TRALAI", typeof(decimal));
            t.Columns.Add("TIENTHANHTOAN", typeof(decimal));
            t.Columns.Add("LOAITHANHTOAN", typeof(int));
            t.Columns.Add("CONNO", typeof(int));
            t.Columns.Add("CONGNO", typeof(decimal));
            t.Columns.Add("VOUCHER", typeof(decimal));
            t.Columns.Add("THETRATRUOC", typeof(decimal));
            t.Columns.Add("TRUTICHLUY", typeof(decimal));
            t.Columns.Add("TIENMAT", typeof(decimal));
            t.Columns.Add("CHUYENKHOAN", typeof(decimal));
            t.Columns.Add("THE", typeof(decimal));
            t.Columns.Add("TIENGIO", typeof(decimal));
            t.Columns.Add("DATTRUOC", typeof(decimal));
            t.Columns.Add("DBANID", typeof(string));
            t.Columns.Add("DBAN_NAME", typeof(string));
            t.Columns.Add("DKHACHHANGID", typeof(string));
            t.Columns.Add("DKHACHHANG_NAME", typeof(string));
            t.Columns.Add("DKHACHHANG_MAKHACH", typeof(string));
            t.Columns.Add("DKHACHHANG_DIACHI", typeof(string));
            t.Columns.Add("DKHACHHANG_DIENTHOAI", typeof(string));
            t.Columns.Add("SUSER_NAME", typeof(string));

            if (bills == null)
                return t;

            for (int i = 0; i < bills.Count; i++)
            {
                TouchStatsBillRow b = bills[i];
                if (b == null)
                    continue;
                DataRow dr = t.NewRow();
                dr["ID"] = b.Id ?? "";
                dr["NAME"] = b.Name ?? "";
                dr["NGAY"] = b.Ngay;
                dr["NOTE"] = b.Note ?? "";
                dr["BATDAU"] = ToDbDateTime(b.BatDau);
                dr["KETTHUC"] = ToDbDateTime(b.KetThuc);
                dr["GIOTHANHTOAN"] = ToDbDateTime(b.GioThanhToan);
                dr["SOKHACH"] = b.SoKhach;
                dr["TIENHANG"] = b.TienHang;
                dr["TIENHANGCHUAGIAM"] = b.TienHangChuaGiam;
                dr["GIAMGIAMATHANG"] = b.GiamGiaMatHang;
                dr["TIENGIAMGIA"] = b.TienGiamGia;
                dr["TILEGIAMGIA"] = b.TileGiamGia;
                dr["TIENGIAMGIATONG"] = b.TienGiamGiaTong;
                dr["TIENTHUE"] = b.TienThue;
                dr["TILETHUE"] = b.TileThue;
                dr["PHIDICHVU"] = b.PhiDichVu;
                dr["PHIVANCHUYEN"] = b.PhiVanChuyen;
                dr["TONGCONG"] = b.TongCong;
                dr["KHACHDUA"] = b.KhachDua;
                dr["TRALAI"] = b.TraLai;
                dr["TIENTHANHTOAN"] = b.TienThanhToan;
                dr["LOAITHANHTOAN"] = b.LoaiThanhToan;
                dr["CONNO"] = b.ConNo;
                dr["CONGNO"] = b.CongNo;
                dr["VOUCHER"] = b.Voucher;
                dr["THETRATRUOC"] = b.TheTraTruoc;
                dr["TRUTICHLUY"] = b.TruTichLuy;
                dr["TIENMAT"] = b.TienMat;
                dr["CHUYENKHOAN"] = b.ChuyenKhoan;
                dr["THE"] = b.The;
                dr["TIENGIO"] = 0m;
                dr["DATTRUOC"] = 0m;
                dr["DBANID"] = b.TableId ?? "";
                dr["DBAN_NAME"] = b.TableName ?? "";
                dr["DKHACHHANGID"] = b.CustomerId ?? "";
                dr["DKHACHHANG_NAME"] = b.CustomerName ?? "";
                dr["DKHACHHANG_MAKHACH"] = b.CustomerCode ?? "";
                dr["DKHACHHANG_DIACHI"] = b.CustomerAddress ?? "";
                dr["DKHACHHANG_DIENTHOAI"] = b.CustomerPhone ?? "";
                dr["SUSER_NAME"] = actor;
                t.Rows.Add(dr);
            }
            return t;
        }

        private static DataTable BuildItemsTable1(IList<TouchStatsItemRow> items)
        {
            var t = new DataTable("Table1");
            t.Columns.Add("TENHANG", typeof(string));
            t.Columns.Add("SLXUAT", typeof(decimal));
            t.Columns.Add("DONGIA", typeof(decimal));
            t.Columns.Add("TILEGIAMGIA", typeof(decimal));
            t.Columns.Add("THANHTIEN", typeof(decimal));
            t.Columns.Add("DDONVITINH_NAME", typeof(string));
            t.Columns.Add("DMATHANG_CODE", typeof(string));
            t.Columns.Add("DMATHANG_MASANCO", typeof(string));

            if (items == null)
                return t;

            for (int i = 0; i < items.Count; i++)
            {
                TouchStatsItemRow it = items[i];
                if (it == null)
                    continue;
                DataRow dr = t.NewRow();
                dr["TENHANG"] = it.ItemName ?? "";
                dr["SLXUAT"] = it.Quantity;
                dr["DONGIA"] = it.UnitPrice;
                dr["TILEGIAMGIA"] = it.DiscountRate;
                dr["THANHTIEN"] = it.Amount;
                dr["DDONVITINH_NAME"] = it.UnitName ?? "";
                dr["DMATHANG_CODE"] = it.ProductCode ?? "";
                dr["DMATHANG_MASANCO"] = it.Barcode ?? "";
                t.Rows.Add(dr);
            }
            return t;
        }

        private static DataTable BuildCashFlowsTable2(IList<TouchStatsCashFlowRow> cashFlows)
        {
            var t = new DataTable("Table2");
            t.Columns.Add("ID", typeof(string));
            t.Columns.Add("NAME", typeof(string));
            t.Columns.Add("NGAY", typeof(DateTime));
            t.Columns.Add("TENDOITUONG", typeof(string));
            t.Columns.Add("DIENGIAI", typeof(string));
            t.Columns.Add("THU", typeof(decimal));
            t.Columns.Add("CHI", typeof(decimal));

            if (cashFlows == null)
                return t;

            for (int i = 0; i < cashFlows.Count; i++)
            {
                TouchStatsCashFlowRow cf = cashFlows[i];
                if (cf == null)
                    continue;
                DataRow dr = t.NewRow();
                dr["ID"] = cf.Id ?? "";
                dr["NAME"] = cf.Name ?? "";
                dr["NGAY"] = cf.Ngay;
                dr["TENDOITUONG"] = cf.ObjectName ?? "";
                dr["DIENGIAI"] = cf.Description ?? "";
                dr["THU"] = cf.Thu;
                dr["CHI"] = cf.Chi;
                t.Rows.Add(dr);
            }
            return t;
        }

        private static object ToDbDateTime(DateTime? value)
        {
            return value.HasValue ? (object)value.Value : DBNull.Value;
        }
    }
}
