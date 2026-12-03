using System;
using System.Collections.Generic;
using System.Data;
using FirebirdSql.Data.FirebirdClient;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Data
{
    /// <summary>
    /// Truy vấn chỉ đọc dữ liệu Phiếu thu / Phiếu chi (TTHUCHI) và 4 loại phiếu kho (TDONHANG LOAI = 1..4)
    /// để đổ vào mẫu in FastReport (docs/specs/in-phieu/nghiep-vu.md).
    /// Luôn đọc lại phiếu đã lưu có STATUS = 30 bằng SQL tham số hóa; không tính lại tiền, không ghi CSDL.
    /// </summary>
    public sealed partial class DocumentPrintRepository
    {
        /// <summary>
        /// Đọc phiếu thu (LOAI = 0) hoặc phiếu chi (LOAI = 1) đang hoạt động (STATUS = 30) từ TTHUCHI.
        /// Trả null nếu phiếu chưa lưu, đã xóa hoặc không khớp loại yêu cầu.
        /// </summary>
        public VoucherPrintDocument LoadVoucherForPrint(string voucherId, VoucherKind? expectedKind = null)
        {
            if (string.IsNullOrWhiteSpace(voucherId))
                return null;

            return DbHelper.Read(_databasePath, conn =>
            {
                const string sql =
                    "SELECT T.ID, T.NAME, T.NGAY, COALESCE(T.LOAI, 0) AS LOAI, " +
                    "T.TENDOITUONG, T.DIACHI, T.DIENGIAI, T.CHUNGTUGOC, T.NOTE, " +
                    "COALESCE(T.THU, 0) AS THU, COALESCE(T.CHI, 0) AS CHI, " +
                    "COALESCE(CH.NAME, '') AS STORENAME, " +
                    "COALESCE(LD.NAME, '') AS REASONNAME, " +
                    "COALESCE(TK.NAME, '') AS BANKNAME " +
                    "FROM TTHUCHI T " +
                    "LEFT JOIN DCUAHANG CH ON CH.ID = T.DCUAHANGID " +
                    "LEFT JOIN DLYDOTHUCHI LD ON LD.ID = T.DLYDOTHUCHIID " +
                    "LEFT JOIN DTAIKHOANNGANHANG TK ON TK.ID = T.DTAIKHOANNGANHANGID " +
                    "WHERE T.ID = @id AND COALESCE(T.STATUS, 0) = @status";

                DataTable dt = DbHelper.Table(conn, null, sql,
                    "@id", voucherId.Trim(),
                    "@status", PrintConstants.ActiveStatus);
                if (dt.Rows.Count == 0)
                    return null;

                DataRow r = dt.Rows[0];
                int rawLoai = DbHelper.Int(r["LOAI"]);
                VoucherKind kind = rawLoai == 1 ? VoucherKind.Expense : VoucherKind.Income;
                if (expectedKind.HasValue && kind != expectedKind.Value)
                    return null;

                return new VoucherPrintDocument
                {
                    Id = DbHelper.Str(r["ID"]) ?? "",
                    Name = DbHelper.Str(r["NAME"]) ?? "",
                    Date = r["NGAY"] is DBNull ? DateTime.Today : Convert.ToDateTime(r["NGAY"]),
                    Kind = kind,
                    IncomeAmount = DbHelper.Dec(r["THU"]),
                    ExpenseAmount = DbHelper.Dec(r["CHI"]),
                    ObjectName = DbHelper.Str(r["TENDOITUONG"]) ?? "",
                    Address = DbHelper.Str(r["DIACHI"]) ?? "",
                    Description = DbHelper.Str(r["DIENGIAI"]) ?? "",
                    OriginalDoc = DbHelper.Str(r["CHUNGTUGOC"]) ?? "",
                    Note = DbHelper.Str(r["NOTE"]) ?? "",
                    StoreName = DbHelper.Str(r["STORENAME"]) ?? "",
                    ReasonName = DbHelper.Str(r["REASONNAME"]) ?? "",
                    BankAccountName = DbHelper.Str(r["BANKNAME"]) ?? ""
                };
            });
        }

        /// <summary>
        /// Đọc đầu phiếu và danh sách chi tiết phiếu kho đang hoạt động (TDONHANG LOAI = expectedLoai, STATUS = 30).
        /// Chuyển kho (LOAI = 3) chỉ đọc dòng nhập (SLNHAP &gt; 0), bỏ dòng xuất đối ứng; Xuất khác (LOAI = 2) đọc dòng SLXUAT &gt; 0.
        /// Trả null nếu phiếu không tồn tại hoặc đã xóa.
        /// </summary>
        public StockPrintDocument LoadStockDocumentForPrint(string documentId, int expectedLoai)
        {
            if (string.IsNullOrWhiteSpace(documentId))
                return null;

            return DbHelper.Read(_databasePath, conn =>
            {
                const string headerSql =
                    "SELECT H.ID, H.NAME, H.NGAY, COALESCE(H.LOAI, 0) AS LOAI, " +
                    "H.DIENGIAI, H.NOTE, " +
                    "COALESCE(H.TIENHANG, 0) AS TIENHANG, COALESCE(H.TILEGIAMGIA, 0) AS TILEGIAMGIA, " +
                    "COALESCE(H.TIENGIAMGIA, 0) AS TIENGIAMGIA, COALESCE(H.TILETHUE, 0) AS TILETHUE, " +
                    "COALESCE(H.TIENTHUE, 0) AS TIENTHUE, COALESCE(H.PHIVANCHUYEN, 0) AS PHIVANCHUYEN, " +
                    "COALESCE(H.TONGCONG, 0) AS TONGCONG, " +
                    "COALESCE(KX.NAME, '') AS SRCWHNAME, COALESCE(KN.NAME, '') AS DSTWHNAME, " +
                    "COALESCE(NVX.NAME, '') AS EXPEMPNAME, COALESCE(NVN.NAME, '') AS IMPEMPNAME, " +
                    "COALESCE(NCC.NAME, '') AS SUPPNAME, COALESCE(NCC.DIACHI, '') AS SUPPADDR, " +
                    "COALESCE(NCC.DIENTHOAI, '') AS SUPPPHONE " +
                    "FROM TDONHANG H " +
                    "LEFT JOIN DKHOHANG KX ON KX.ID = H.DKHOXUATID " +
                    "LEFT JOIN DKHOHANG KN ON KN.ID = H.DKHONHAPID " +
                    "LEFT JOIN DNHANVIEN NVX ON NVX.ID = H.DNHANVIENXUATID " +
                    "LEFT JOIN DNHANVIEN NVN ON NVN.ID = H.DNHANVIENNHAPID " +
                    "LEFT JOIN DNHACUNGCAP NCC ON NCC.ID = H.DNHACUNGCAPID " +
                    "WHERE H.ID = @id AND COALESCE(H.LOAI, 0) = @loai AND COALESCE(H.STATUS, 0) = @status";

                DataTable dt = DbHelper.Table(conn, null, headerSql,
                    "@id", documentId.Trim(),
                    "@loai", expectedLoai,
                    "@status", PrintConstants.ActiveStatus);
                if (dt.Rows.Count == 0)
                    return null;

                DataRow r = dt.Rows[0];
                string id = DbHelper.Str(r["ID"]) ?? "";
                return new StockPrintDocument
                {
                    Id = id,
                    Name = DbHelper.Str(r["NAME"]) ?? "",
                    Date = r["NGAY"] is DBNull ? DateTime.Today : Convert.ToDateTime(r["NGAY"]),
                    Loai = DbHelper.Int(r["LOAI"]),
                    Description = DbHelper.Str(r["DIENGIAI"]) ?? "",
                    Note = DbHelper.Str(r["NOTE"]) ?? "",
                    SourceWarehouseName = DbHelper.Str(r["SRCWHNAME"]) ?? "",
                    DestWarehouseName = DbHelper.Str(r["DSTWHNAME"]) ?? "",
                    ExportEmployeeName = DbHelper.Str(r["EXPEMPNAME"]) ?? "",
                    ImportEmployeeName = DbHelper.Str(r["IMPEMPNAME"]) ?? "",
                    SupplierName = DbHelper.Str(r["SUPPNAME"]) ?? "",
                    SupplierAddress = DbHelper.Str(r["SUPPADDR"]) ?? "",
                    SupplierPhone = DbHelper.Str(r["SUPPPHONE"]) ?? "",
                    TienHang = DbHelper.Dec(r["TIENHANG"]),
                    TileGiamGia = DbHelper.Dec(r["TILEGIAMGIA"]),
                    TienGiamGia = DbHelper.Dec(r["TIENGIAMGIA"]),
                    TileThue = DbHelper.Dec(r["TILETHUE"]),
                    TienThue = DbHelper.Dec(r["TIENTHUE"]),
                    PhiVanChuyen = DbHelper.Dec(r["PHIVANCHUYEN"]),
                    TongCong = DbHelper.Dec(r["TONGCONG"]),
                    Lines = LoadStockPrintLines(conn, id, expectedLoai)
                };
            });
        }

        private static List<StockPrintLine> LoadStockPrintLines(FbConnection conn, string orderId, int loai)
        {
            string qtyFilter = "";
            if (loai == StockDocumentConstants.TransferOrderType)
                qtyFilter = "AND COALESCE(L.SLNHAP, 0) > 0 ";
            else if (loai == StockDocumentConstants.ExportOrderType)
                qtyFilter = "AND COALESCE(L.SLXUAT, 0) > 0 ";

            string sql =
                "SELECT L.ID, L.DMATHANGID, L.TENHANG, L.DDONVITINHID, " +
                "COALESCE(L.SLNHAP, 0) AS SLNHAP, COALESCE(L.SLNHAPCHUAQUYDOI, 0) AS SLNHAPCHUAQUYDOI, " +
                "COALESCE(L.SLXUAT, 0) AS SLXUAT, COALESCE(L.SLXUATCHUAQUYDOI, 0) AS SLXUATCHUAQUYDOI, " +
                "COALESCE(L.SLTHUCTE, 0) AS SLTHUCTE, COALESCE(L.SLHETHONG, 0) AS SLHETHONG, " +
                "COALESCE(L.DONGIA, 0) AS DONGIA, COALESCE(L.TILEGIAMGIA, 0) AS TILEGIAMGIA, " +
                "COALESCE(L.THANHTIEN, 0) AS THANHTIEN, " +
                "COALESCE(L.BAOHANH, M.BAOHANH, '') AS BAOHANH, L.NOTE, " +
                "COALESCE(M.CODE, '') AS PCODE, COALESCE(M.NAME, '') AS PNAME, " +
                "M.DDONVITINHID AS BASEUNITID, " +
                "COALESCE(UL.NAME, '') AS LINEUNITNAME, COALESCE(U1.NAME, '') AS BASEUNITNAME " +
                "FROM TDONHANGCHITIET L " +
                "LEFT JOIN DMATHANG M ON M.ID = L.DMATHANGID " +
                "LEFT JOIN DDONVITINH UL ON UL.ID = L.DDONVITINHID " +
                "LEFT JOIN DDONVITINH U1 ON U1.ID = M.DDONVITINHID " +
                "WHERE L.TDONHANGID = @id AND COALESCE(L.STATUS, 0) = @status " + qtyFilter +
                "ORDER BY L.TIMECREATED, L.ID";

            DataTable dt = DbHelper.Table(conn, null, sql,
                "@id", orderId,
                "@status", PrintConstants.ActiveStatus);

            var list = new List<StockPrintLine>(dt.Rows.Count);
            foreach (DataRow r in dt.Rows)
            {
                string lineName = DbHelper.Str(r["TENHANG"]);
                string prodName = DbHelper.Str(r["PNAME"]) ?? "";
                string unitId = DbHelper.Str(r["DDONVITINHID"]);
                if (string.IsNullOrEmpty(unitId))
                    unitId = DbHelper.Str(r["BASEUNITID"]) ?? "";
                string unitName = DbHelper.Str(r["LINEUNITNAME"]) ?? "";
                if (unitName.Length == 0)
                    unitName = DbHelper.Str(r["BASEUNITNAME"]) ?? "";

                decimal slNhap = DbHelper.Dec(r["SLNHAP"]);
                decimal slNhapRaw = DbHelper.Dec(r["SLNHAPCHUAQUYDOI"]);
                if (slNhapRaw == 0m && slNhap != 0m)
                    slNhapRaw = slNhap;

                decimal slXuat = DbHelper.Dec(r["SLXUAT"]);
                decimal slXuatRaw = DbHelper.Dec(r["SLXUATCHUAQUYDOI"]);
                if (slXuatRaw == 0m && slXuat != 0m)
                    slXuatRaw = slXuat;

                list.Add(new StockPrintLine
                {
                    Id = DbHelper.Str(r["ID"]) ?? "",
                    ProductId = DbHelper.Str(r["DMATHANGID"]) ?? "",
                    ProductCode = DbHelper.Str(r["PCODE"]) ?? "",
                    ProductName = string.IsNullOrEmpty(lineName) ? prodName : lineName,
                    UnitId = unitId,
                    UnitName = unitName,
                    Warranty = DbHelper.Str(r["BAOHANH"]) ?? "",
                    DiscountPct = DbHelper.Dec(r["TILEGIAMGIA"]),
                    Amount = DbHelper.Dec(r["THANHTIEN"]),
                    UnitPrice = DbHelper.Dec(r["DONGIA"]),
                    SlNhap = slNhap,
                    SlXuat = slXuat,
                    SlThucTe = DbHelper.Dec(r["SLTHUCTE"]),
                    SlHeThong = DbHelper.Dec(r["SLHETHONG"]),
                    SlNhapChuaQuyDoi = slNhapRaw,
                    SlXuatChuaQuyDoi = slXuatRaw,
                    Note = DbHelper.Str(r["NOTE"]) ?? ""
                });
            }
            return list;
        }
    }
}
