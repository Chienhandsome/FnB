using System;
using System.Data;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.UI.Printing
{
    /// <summary>
    /// Dựng DataSet ("Data" / "Table0") và các tham số đúng kiểu cho 4 loại phiếu kho
    /// (Nhập 24399cd6, Xuất 1f13b546, Chuyển cc92bb29, Kiểm kê 93d9d7d4) theo docs/specs/in-phieu/nghiep-vu.md.
    /// - Quyền Xem giá nhập (Q2): khi canViewBuyPrice = false, không đưa đơn giá/thành tiền/tổng tiền vào DataSet hay tham số
    ///   (DBNull.Value / null) và bật HideMoneyFields để bản in để trống các ô tiền và tiền bằng chữ.
    /// - Q3: bật DeduplicateVndWordsSuffix để tiền bằng chữ chỉ có một lần "đồng chẵn".
    /// </summary>
    internal static class StockPrintDataBuilder
    {
        public static PrintJobData Build(
            StockPrintDocument doc,
            CompanyPrintInfo companyInfo,
            string printedBy,
            bool canViewBuyPrice)
        {
            if (doc == null)
                throw new ArgumentNullException("doc");

            DateTime ngay = doc.Date == DateTime.MinValue ? ServerClock.Today : doc.Date;
            CompanyPrintInfo company = companyInfo ?? new CompanyPrintInfo();
            bool isStockTake = doc.Loai == StockTakeConstants.OrderType;
            bool includeMoney = canViewBuyPrice;

            var ds = new DataSet("Data");
            DataTable table = CreateTable0Schema();
            ds.Tables.Add(table);

            if (doc.Lines != null)
            {
                for (int i = 0; i < doc.Lines.Count; i++)
                {
                    StockPrintLine line = doc.Lines[i];
                    if (line == null)
                        continue;

                    DataRow dr = table.NewRow();
                    dr["ID"] = line.Id ?? "";
                    dr["NOTE"] = line.Note ?? "";
                    dr["DMATHANGID"] = line.ProductId ?? "";
                    dr["DMATHANG_NAME"] = line.ProductName ?? "";
                    dr["DDONVITINH_NAME"] = line.UnitName ?? "";
                    dr["DMATHANG_CODE"] = line.ProductCode ?? "";
                    dr["BAOHANH"] = line.Warranty ?? "";
                    dr["TILEGIAMGIA"] = includeMoney ? (object)line.DiscountPct : DBNull.Value;
                    dr["THANHTIEN"] = includeMoney ? (object)line.Amount : DBNull.Value;
                    dr["DONGIA"] = includeMoney ? (object)line.UnitPrice : DBNull.Value;
                    dr["SLNHAP"] = line.SlNhap;
                    dr["SLXUAT"] = line.SlXuat;
                    dr["SLTHUCTE"] = line.SlThucTe;
                    dr["SLHETHONG"] = line.SlHeThong;
                    dr["DDONVITINHID"] = line.UnitId ?? "";
                    dr["SLNHAPCHUAQUYDOI"] = line.SlNhapChuaQuyDoi;
                    dr["SLXUATCHUAQUYDOI"] = line.SlXuatChuaQuyDoi;
                    table.Rows.Add(dr);
                }
            }

            string docNumber = doc.Name ?? "";
            string safeSuffix = BookingPrintDataBuilder.SanitizeFileNamePart(docNumber);
            string filePrefix = ResolveFilePrefix(doc.Loai);

            var job = new PrintJobData
            {
                DataSet = ds,
                DefaultFileName = safeSuffix.Length > 0 ? filePrefix + "-" + safeSuffix : filePrefix,
                PreviewTitle = PrintConstants.DefaultPreviewTitle,
                DeduplicateVndWordsSuffix = true,
                HideMoneyFields = !canViewBuyPrice
            };

            // Kho: DKHOHANG2 là kho nhập (DKHONHAPID), DKHOHANG là kho xuất (DKHOXUATID).
            // Phiếu kiểm kê chỉ lưu DKHONHAPID (không có kho xuất): gán cả DKHOHANG2_NAME lẫn DKHOHANG_NAME để mẫu nào cũng hiện tên kho.
            string srcWarehouse = doc.SourceWarehouseName ?? "";
            string dstWarehouse = doc.DestWarehouseName ?? "";
            if (isStockTake && srcWarehouse.Length == 0)
                srcWarehouse = dstWarehouse;

            job.Parameters["NAME"] = docNumber;
            job.Parameters["NGAY"] = ngay;
            job.Parameters["NOTE"] = doc.Note ?? "";
            job.Parameters["DIENGIAI"] = doc.Description ?? "";

            if (includeMoney)
            {
                job.Parameters["TIENHANG"] = doc.TienHang;
                job.Parameters["TILEGIAMGIA"] = doc.TileGiamGia;
                job.Parameters["TIENGIAMGIA"] = doc.TienGiamGia;
                job.Parameters["TILETHUE"] = doc.TileThue;
                job.Parameters["TIENTHUE"] = doc.TienThue;
                job.Parameters["PHIVANCHUYEN"] = doc.PhiVanChuyen;
                job.Parameters["TONGCONG"] = doc.TongCong;
            }
            else
            {
                job.Parameters["TIENHANG"] = null;
                job.Parameters["TILEGIAMGIA"] = null;
                job.Parameters["TIENGIAMGIA"] = null;
                job.Parameters["TILETHUE"] = null;
                job.Parameters["TIENTHUE"] = null;
                job.Parameters["PHIVANCHUYEN"] = null;
                job.Parameters["TONGCONG"] = null;
            }

            job.Parameters["DKHOHANG_NAME"] = srcWarehouse;
            job.Parameters["DKHOHANG2_NAME"] = dstWarehouse;
            job.Parameters["DNHANVIEN_NAME"] = doc.ExportEmployeeName ?? "";
            job.Parameters["DNHANVIEN2_NAME"] = doc.ImportEmployeeName ?? "";
            job.Parameters["DNHACUNGCAP_NAME"] = doc.SupplierName ?? "";
            job.Parameters["DNHACUNGCAP_DIACHI"] = doc.SupplierAddress ?? "";
            job.Parameters["DNHACUNGCAP_DIENTHOAI"] = doc.SupplierPhone ?? "";

            job.Parameters[PrintConstants.PrintedByParameterName] = printedBy ?? "";
            job.Parameters[PrintConstants.ConfigCompanyName] = company.CompanyName ?? "";
            job.Parameters[PrintConstants.ConfigCompanyAddress] = company.CompanyAddress ?? "";
            job.Parameters[PrintConstants.ConfigCompanyPhone] = company.CompanyPhone ?? "";
            job.Parameters[PrintConstants.ConfigCompanyEmail] = company.CompanyEmail ?? "";
            job.Parameters[PrintConstants.ConfigCompanyFax] = company.CompanyFax ?? "";

            return job;
        }

        private static string ResolveFilePrefix(int loai)
        {
            if (loai == PurchaseConstants.OrderType)
                return "Phieu-nhap-kho";
            if (loai == StockDocumentConstants.ExportOrderType)
                return "Phieu-xuat-kho";
            if (loai == StockDocumentConstants.TransferOrderType)
                return "Phieu-chuyen-kho";
            if (loai == StockTakeConstants.OrderType)
                return "Phieu-kiem-ke";
            return "Phieu-kho";
        }

        private static DataTable CreateTable0Schema()
        {
            var table = new DataTable("Table0");
            table.Columns.Add("ID", typeof(string));
            table.Columns.Add("NOTE", typeof(string));
            table.Columns.Add("DMATHANGID", typeof(string));
            table.Columns.Add("DMATHANG_NAME", typeof(string));
            table.Columns.Add("DDONVITINH_NAME", typeof(string));
            table.Columns.Add("DMATHANG_CODE", typeof(string));
            table.Columns.Add("BAOHANH", typeof(string));
            table.Columns.Add(new DataColumn("TILEGIAMGIA", typeof(decimal)) { AllowDBNull = true });
            table.Columns.Add(new DataColumn("THANHTIEN", typeof(decimal)) { AllowDBNull = true });
            table.Columns.Add(new DataColumn("DONGIA", typeof(decimal)) { AllowDBNull = true });
            table.Columns.Add("SLNHAP", typeof(decimal));
            table.Columns.Add("SLXUAT", typeof(decimal));
            table.Columns.Add("SLTHUCTE", typeof(decimal));
            table.Columns.Add("SLHETHONG", typeof(decimal));
            table.Columns.Add("DDONVITINHID", typeof(string));
            table.Columns.Add("SLNHAPCHUAQUYDOI", typeof(decimal));
            table.Columns.Add("SLXUATCHUAQUYDOI", typeof(decimal));
            return table;
        }
    }
}
