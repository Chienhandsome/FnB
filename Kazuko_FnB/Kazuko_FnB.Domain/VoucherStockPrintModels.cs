using System;
using System.Collections.Generic;

namespace Kazuko_FnB.Domain
{
    /// <summary>
    /// Dữ liệu đầy đủ của một Phiếu thu (LOAI = 0) hoặc Phiếu chi (LOAI = 1) đọc lại từ TTHUCHI để in
    /// (docs/specs/in-phieu/nghiep-vu.md). Không tính lại tiền, không ghi CSDL.
    /// </summary>
    public sealed class VoucherPrintDocument
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public DateTime Date { get; set; }
        public VoucherKind Kind { get; set; }
        public decimal IncomeAmount { get; set; }
        public decimal ExpenseAmount { get; set; }
        public string ObjectName { get; set; }
        public string Address { get; set; }
        public string Description { get; set; }
        public string OriginalDoc { get; set; }
        public string Note { get; set; }
        public string ReasonName { get; set; }
        public string StoreName { get; set; }
        public string BankAccountName { get; set; }
    }

    /// <summary>
    /// Dữ liệu đầy đủ của một phiếu kho (TDONHANG LOAI = 1 Nhập, 2 Xuất, 3 Chuyển, 4 Kiểm kê) đọc lại từ CSDL để in
    /// (docs/specs/in-phieu/nghiep-vu.md). Không tính lại tiền, không ghi CSDL.
    /// </summary>
    public sealed class StockPrintDocument
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public DateTime Date { get; set; }
        public int Loai { get; set; }
        public string Description { get; set; }
        public string Note { get; set; }

        /// <summary>Kho xuất (TDONHANG.DKHOXUATID -> tham số DKHOHANG_NAME).</summary>
        public string SourceWarehouseName { get; set; }
        /// <summary>Kho nhập / kho kiểm kê (TDONHANG.DKHONHAPID -> tham số DKHOHANG2_NAME).</summary>
        public string DestWarehouseName { get; set; }
        /// <summary>Nhân viên xuất (TDONHANG.DNHANVIENXUATID -> tham số DNHANVIEN_NAME).</summary>
        public string ExportEmployeeName { get; set; }
        /// <summary>Nhân viên nhập (TDONHANG.DNHANVIENNHAPID -> tham số DNHANVIEN2_NAME).</summary>
        public string ImportEmployeeName { get; set; }

        public string SupplierName { get; set; }
        public string SupplierAddress { get; set; }
        public string SupplierPhone { get; set; }

        public decimal TienHang { get; set; }
        public decimal TileGiamGia { get; set; }
        public decimal TienGiamGia { get; set; }
        public decimal TileThue { get; set; }
        public decimal TienThue { get; set; }
        public decimal PhiVanChuyen { get; set; }
        public decimal TongCong { get; set; }

        public List<StockPrintLine> Lines { get; set; }

        public StockPrintDocument()
        {
            Lines = new List<StockPrintLine>();
        }
    }

    /// <summary>Một dòng chi tiết phiếu kho (TDONHANGCHITIET) để đổ vào Data.Table0.</summary>
    public sealed class StockPrintLine
    {
        public string Id { get; set; }
        public string ProductId { get; set; }
        public string ProductCode { get; set; }
        public string ProductName { get; set; }
        public string UnitId { get; set; }
        public string UnitName { get; set; }
        public string Warranty { get; set; }
        public decimal DiscountPct { get; set; }
        public decimal Amount { get; set; }
        public decimal UnitPrice { get; set; }
        public decimal SlNhap { get; set; }
        public decimal SlXuat { get; set; }
        public decimal SlThucTe { get; set; }
        public decimal SlHeThong { get; set; }
        public decimal SlNhapChuaQuyDoi { get; set; }
        public decimal SlXuatChuaQuyDoi { get; set; }
        public string Note { get; set; }
    }
}
