using System;
using System.Collections.Generic;
using System.Data;
using FirebirdSql.Data.FirebirdClient;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Data
{
    /// <summary>
    /// Trả nợ nhà cung cấp theo từng phiếu nhập (docs/specs/tra-no-ncc-theo-phieu.md):
    /// nạp phiếu còn nợ, ghi MỘT phiếu chi TTHUCHI (LOAI = 1, LOAIDOITUONG = 3, LAPHIEUTHUCONGNO = 30)
    /// kèm dòng TCHITIETTHANHTOAN. KHÔNG sửa TDONHANG.TIENTHANHTOAN của phiếu nhập.
    /// Phiếu xuất trả gắn phiếu nhập qua TDONHANG.TDONHANGGOCID (cột thêm 14/12, có thể chưa có).
    /// </summary>
    public sealed partial class DebtRepository
    {
        private const int SupplierObjectType = 3;

        public SupplierPayData LoadSupplierPayData(string supplierId)
        {
            if (string.IsNullOrEmpty(supplierId))
                return new SupplierPayData();
            bool link = MainDbUpgrade.HasReturnSourceLink(_databasePath);
            return DbHelper.Read(_databasePath, conn =>
            {
                var data = new SupplierPayData();
                data.Docs = LoadSupplierOpenDocsIn(conn, null, supplierId, link).FindAll(d => d.Remaining > 0m);
                data.UnlinkedReturns = SumUnlinkedReturnsIn(conn, null, supplierId, link);
                data.TotalDebt = GetSupplierDebtIn(conn, null, supplierId);
                return data;
            });
        }

        /// <summary>Phiếu nhập (LOAI 1) và nợ đầu kỳ (LOAI 98) của NCC, cũ nhất trước, kèm các khoản đã trừ.</summary>
        public static List<SupplierOpenDocRow> LoadSupplierOpenDocsIn(
            FbConnection conn, FbTransaction tx, string supplierId, bool returnLinkSupported)
        {
            string returnedSql = returnLinkSupported
                ? "COALESCE((SELECT SUM(COALESCE(R.TONGCONG, 0) - COALESCE(R.TIENTHANHTOAN, 0)) FROM TDONHANG R " +
                  "WHERE R.TDONHANGGOCID = H.ID AND COALESCE(R.LOAI, 0) = 2 AND COALESCE(R.STATUS, 0) = 30 " +
                  "AND R.DNHACUNGCAPID = H.DNHACUNGCAPID), 0)"
                : "0";
            DataTable dt = DbHelper.Table(conn, tx,
                "SELECT H.ID, H.NAME, H.NGAY, COALESCE(H.LOAI, 0) AS LOAI, COALESCE(K.NAME, '') AS KHO, " +
                "COALESCE(H.TONGCONG, 0) AS TONGCONG, COALESCE(H.TIENTHANHTOAN, 0) AS TIENTHANHTOAN, " +
                returnedSql + " AS RETURNED, " +
                "COALESCE((SELECT SUM(COALESCE(CT.SOTIEN, 0)) " +
                "FROM TCHITIETTHANHTOAN CT INNER JOIN TTHUCHI T ON T.ID = CT.TTHUCHIID " +
                "WHERE CT.TDONHANGID = H.ID AND COALESCE(T.STATUS, 0) <> @Del), 0) AS ALLOCPAID " +
                "FROM TDONHANG H LEFT JOIN DKHOHANG K ON K.ID = H.DKHONHAPID " +
                "WHERE H.DNHACUNGCAPID = @S AND COALESCE(H.LOAI, 0) IN (1, 98) AND COALESCE(H.STATUS, 0) = 30 " +
                "ORDER BY H.NGAY ASC, H.TIMECREATED ASC, H.NAME ASC",
                "@S", supplierId, "@Del", DeletedStatus);

            var list = new List<SupplierOpenDocRow>(dt.Rows.Count);
            foreach (DataRow r in dt.Rows)
                list.Add(OpenDocFrom(r));
            return list;
        }

        /// <summary>Đọc lại một phiếu nhập/nợ đầu của NCC trong transaction để kiểm Còn nợ lúc lưu.</summary>
        public static SupplierOpenDocRow LoadSupplierDocIn(
            FbConnection conn, FbTransaction tx, string docId, string supplierId, bool returnLinkSupported)
        {
            if (string.IsNullOrEmpty(docId))
                return null;
            List<SupplierOpenDocRow> all = LoadSupplierOpenDocsIn(conn, tx, supplierId, returnLinkSupported);
            return all.Find(d => string.Equals(d.Id, docId, StringComparison.Ordinal));
        }

        public static decimal SumUnlinkedReturnsIn(FbConnection conn, FbTransaction tx, string supplierId, bool returnLinkSupported)
        {
            string linkFilter = returnLinkSupported ? "AND (TDONHANGGOCID IS NULL OR TDONHANGGOCID = '') " : "";
            return DbHelper.Dec(DbHelper.Scalar(conn, tx,
                "SELECT COALESCE(SUM(COALESCE(TONGCONG, 0) - COALESCE(TIENTHANHTOAN, 0)), 0) FROM TDONHANG " +
                "WHERE DNHACUNGCAPID = @S AND COALESCE(LOAI, 0) = 2 AND COALESCE(STATUS, 0) = 30 " + linkFilter,
                "@S", supplierId));
        }

        public static bool SupplierActiveExistsIn(
            FbConnection conn, FbTransaction tx, string supplierId, out string name, out string address)
        {
            name = "";
            address = "";
            if (string.IsNullOrEmpty(supplierId))
                return false;
            DataTable dt = DbHelper.Table(conn, tx,
                "SELECT NAME, DIACHI FROM DNHACUNGCAP WHERE ID = @I AND STATUS = @S",
                "@I", supplierId, "@S", ActiveStatus);
            if (dt.Rows.Count == 0)
                return false;
            name = DbHelper.Str(dt.Rows[0]["NAME"]) ?? "";
            address = DbHelper.Str(dt.Rows[0]["DIACHI"]) ?? "";
            return true;
        }

        /// <summary>Lý do chi dùng cho trả nợ NCC, tìm theo tên (Chiến chốt 14/12); null nếu danh mục không có.</summary>
        public string FindDefaultSupplierPayReasonId()
        {
            return DbHelper.Read(_databasePath, conn =>
            {
                DataTable dt = DbHelper.Table(conn, null,
                    "SELECT ID, NAME FROM DLYDOTHUCHI WHERE STATUS = @S AND COALESCE(LALYDOTHU, 0) <> 30 AND " + CashReasonRepository.ReasonItemFilter,
                    "@S", ActiveStatus);
                foreach (DataRow r in dt.Rows)
                {
                    string folded = CustomerText.FoldNoTrim((DbHelper.Str(r["NAME"]) ?? "").Trim());
                    if (folded == "chi tra no" || folded == "tra no" || folded == "tra no nha cung cap"
                        || folded == "chi tra no nha cung cap" || folded == "tra no ncc" || folded == "chi tra no ncc"
                        || folded == "chi cong no" || folded == "tra cong no")
                        return DbHelper.Str(r["ID"]);
                }
                return null;
            });
        }

        /// <summary>
        /// Ghi MỘT phiếu chi trả nợ NCC: LOAI = 1, LOAIDOITUONG = 3, LAPHIEUTHUCONGNO = 30 (màn Quỹ khóa sửa/xóa),
        /// KHONGTHAYDOICONGNO = 0, THU = 0, CHI = tổng trả.
        /// </summary>
        public static void InsertSupplierPayVoucherIn(
            FbConnection conn, FbTransaction tx, string voucherId, SupplierPayRequest req,
            decimal totalAmount, string actorId, DateTime createdAt)
        {
            DbHelper.Exec(conn, tx,
                "INSERT INTO TTHUCHI (" +
                "ID, NAME, NGAY, LOAI, LOAIDOITUONG, LAPHIEUTHUCONGNO, KHONGTHAYDOICONGNO, LATAMUNG, " +
                "TENDOITUONG, DIACHI, DNHANVIENID, DKHACHHANGID, DNHACUNGCAPID, DCUAHANGID, DLYDOTHUCHIID, " +
                "DIENGIAI, CHUNGTUGOC, NOTE, THU, CHI, CHUYENKHOAN, DTAIKHOANNGANHANGID, " +
                "STATUS, USERCREATEDID, TIMECREATED, USERMODIFIEDID, TIMEMODIFIED) " +
                "VALUES (@ID, @NAME, @NGAY, 1, @OBJ, 30, 0, 0, " +
                "@TEN, @DC, NULL, NULL, @NCC, @CH, @LD, " +
                "@DG, NULL, @NOTE, 0, @CHI, @CK, @TK, " +
                "@ST, @UC, @TC, NULL, NULL)",
                "@ID", voucherId,
                "@NAME", DebtConstants.ClipText((req.VoucherNumber ?? "").Trim()),
                "@NGAY", req.Date.Date,
                "@OBJ", SupplierObjectType,
                "@TEN", NullIfEmpty(DebtConstants.ClipText((req.SupplierName ?? "").Trim())),
                "@DC", NullIfEmpty(DebtConstants.ClipText((req.SupplierAddress ?? "").Trim())),
                "@NCC", req.SupplierId,
                "@CH", NullIfEmpty(req.StoreId),
                "@LD", NullIfEmpty(req.ReasonId),
                "@DG", NullIfEmpty(DebtConstants.ClipText((req.Description ?? "").Trim())),
                "@NOTE", NullIfEmpty(DebtConstants.ClipText((req.Note ?? "").Trim())),
                "@CHI", totalAmount,
                "@CK", req.Transfer ? ActiveStatus : 0,
                "@TK", req.Transfer ? NullIfEmpty(req.BankAccountId) : null,
                "@ST", ActiveStatus,
                "@UC", DebtConstants.ClipText(actorId ?? "", 36),
                "@TC", createdAt);
        }

        private static SupplierOpenDocRow OpenDocFrom(DataRow r)
        {
            return new SupplierOpenDocRow
            {
                Id = DbHelper.Str(r["ID"]) ?? "",
                Number = DbHelper.Str(r["NAME"]) ?? "",
                Date = ReadDate(r["NGAY"]),
                Loai = DbHelper.Int(r["LOAI"]),
                WarehouseName = DbHelper.Str(r["KHO"]) ?? "",
                Total = DbHelper.Dec(r["TONGCONG"]),
                PaidOnEntry = DbHelper.Dec(r["TIENTHANHTOAN"]),
                Returned = DbHelper.Dec(r["RETURNED"]),
                AllocatedPaid = DbHelper.Dec(r["ALLOCPAID"])
            };
        }
    }
}
