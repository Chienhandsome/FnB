using System;
using System.Collections.Generic;
using System.Data;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Data
{
    /// <summary>Bảng HDDT_HOADON: mỗi lần xuất một dòng (docs/specs/hoa-don-dien-tu/nghiep-vu.md §1–§3).</summary>
    public sealed partial class EInvoiceRepository
    {
        private const string RecordColumns =
            "ID, TDONHANGID, SOHD, NGAYBILL, DCUAHANGID, NHACUNGCAP, KHOA, LAN, IDNCC, KYHIEU, MAUSO, SOHOADON, MACQT, " +
            "MATRACUU, TRANGTHAI, TRANGTHAINCC, TIENTRUOCTHUE, TIENTHUE, TONGTIEN, THUESUAT, NGUOIMUA, LOI, SOLANGUI, " +
            "LYDOBO, NGUOITAO, GIOTAO, NGUOISUA, GIOSUA, THAYTHECHO, LYDOTHAYTHE";

        /// <summary>
        /// Ghi dòng mới (thường ở trạng thái Đang gửi) trước khi gọi nhà cung cấp.
        /// Ném <see cref="DataAccessException"/>; dùng <see cref="IsUniqueViolation"/> để biết bill đang được giữ bởi dòng khác.
        /// </summary>
        public void InsertRecord(EInvoiceRecord r)
        {
            if (string.IsNullOrEmpty(r.Id))
                r.Id = DbHelper.NewId();
            DbHelper.InTransaction(_path, (conn, tx) => DbHelper.Exec(conn, tx,
                "INSERT INTO HDDT_HOADON (" + RecordColumns + ", KHOAHIEULUC, KHOATHAYTHE) VALUES (" +
                "@ID, @BILL, @SOHD, @NGAY, @STORE, @NCC, @KHOA, @LAN, @IDNCC, @KYHIEU, @MAUSO, @SO, @MACQT, @MATRACUU, " +
                "@TT, @TTNCC, @TRUOC, @THUE, @TONG, @TS, @MUA, @LOI, @GUI, @BO, @TAO, @GIOTAO, @SUA, @GIOSUA, @TTCHO, @LYDOTT, @HL, @KTT)",
                RecordArgs(r, true)));
        }

        /// <summary>Cập nhật toàn bộ phần đổi được của dòng (trạng thái, số, mã CQT, lỗi…); KHOAHIEULUC theo trạng thái.</summary>
        public void UpdateRecord(EInvoiceRecord r)
        {
            UpdateRecords(r);
        }

        /// <summary>
        /// Cập nhật nhiều dòng trong một giao dịch, theo đúng thứ tự truyền vào (thay thế thành công: dòng gốc nhả
        /// KHOAHIEULUC trước, dòng thay thế nhận sau — nghiep-vu §6.1).
        /// </summary>
        public void UpdateRecords(params EInvoiceRecord[] records)
        {
            DbHelper.InTransaction(_path, (conn, tx) =>
            {
                foreach (EInvoiceRecord r in records)
                {
                    DbHelper.Exec(conn, tx,
                        "UPDATE HDDT_HOADON SET IDNCC = @IDNCC, KYHIEU = @KYHIEU, MAUSO = @MAUSO, SOHOADON = @SO, MACQT = @MACQT, " +
                        "MATRACUU = @MATRACUU, TRANGTHAI = @TT, TRANGTHAINCC = @TTNCC, LOI = @LOI, SOLANGUI = @GUI, LYDOBO = @BO, " +
                        "NGUOISUA = @SUA, GIOSUA = @GIOSUA, KHOAHIEULUC = @HL, KHOATHAYTHE = @KTT WHERE ID = @ID",
                        RecordArgs(r, false));
                }
            });
        }

        public EInvoiceRecord GetRecord(string id)
        {
            List<EInvoiceRecord> list = Query("WHERE ID = @P", id);
            return list.Count > 0 ? list[0] : null;
        }

        /// <summary>Dòng đang giữ bill (khác Lỗi/Đã bỏ), null nếu không có.</summary>
        public EInvoiceRecord GetHoldingRecord(string billId)
        {
            List<EInvoiceRecord> list = Query("WHERE KHOAHIEULUC = @P", billId);
            return list.Count > 0 ? list[0] : null;
        }

        /// <summary>Đọc toàn bộ TDONHANGID đang có dòng giữ bill (KHOAHIEULUC IS NOT NULL) trong một kết nối.</summary>
        public HashSet<string> LoadHoldingBillIds()
        {
            return DbHelper.Read(_path, conn =>
            {
                var set = new HashSet<string>(StringComparer.Ordinal);
                DataTable dt = DbHelper.Table(conn, null,
                    "SELECT KHOAHIEULUC FROM HDDT_HOADON WHERE KHOAHIEULUC IS NOT NULL");
                foreach (DataRow r in dt.Rows)
                {
                    string id = DbHelper.Str(r["KHOAHIEULUC"]);
                    if (!string.IsNullOrEmpty(id))
                        set.Add(id);
                }
                return set;
            });
        }

        /// <summary>Mọi dòng của một bill, mới nhất trước.</summary>
        public List<EInvoiceRecord> GetRecordsForBill(string billId)
        {
            return Query("WHERE TDONHANGID = @P ORDER BY GIOTAO DESC, LAN DESC", billId);
        }

        /// <summary>Mọi dòng có ngày bill trong [from, to + 1 ngày), mới nhất trước.</summary>
        public List<EInvoiceRecord> GetRecordsInRange(DateTime from, DateTime to)
        {
            return DbHelper.Read(_path, conn => Map(DbHelper.Table(conn, null,
                "SELECT " + RecordColumns + " FROM HDDT_HOADON WHERE NGAYBILL >= @F AND NGAYBILL < @T ORDER BY GIOTAO DESC, LAN DESC",
                "@F", from.Date, "@T", to.Date.AddDays(1))));
        }

        public int MaxAttempt(string billId)
        {
            return DbHelper.Read(_path, conn =>
                DbHelper.Int(DbHelper.Scalar(conn, null, "SELECT MAX(LAN) FROM HDDT_HOADON WHERE TDONHANGID = @B", "@B", billId)));
        }

        /// <summary>App tắt giữa lúc gửi: mọi dòng Đang gửi thành Chưa rõ (§2). Trả số dòng đã đổi.</summary>
        public int MarkSendingAsUnknown()
        {
            int n = 0;
            DbHelper.InTransaction(_path, (conn, tx) =>
            {
                n = DbHelper.Exec(conn, tx,
                    "UPDATE HDDT_HOADON SET TRANGTHAI = @U, LOI = @M, GIOSUA = @G WHERE TRANGTHAI = @S",
                    "@U", (int)EInvoiceStatus.Unknown,
                    "@M", "App đã tắt khi đang gửi. Bấm Kiểm tra lại.",
                    "@G", DbHelper.Now(),
                    "@S", (int)EInvoiceStatus.Sending);
            });
            return n;
        }

        private List<EInvoiceRecord> Query(string where, string p)
        {
            return DbHelper.Read(_path, conn => Map(DbHelper.Table(conn, null,
                "SELECT " + RecordColumns + " FROM HDDT_HOADON " + where, "@P", p)));
        }

        private static object[] RecordArgs(EInvoiceRecord r, bool insert)
        {
            var args = new List<object>
            {
                "@ID", r.Id,
                "@IDNCC", Cut(r.ProviderInvoiceId, 100),
                "@KYHIEU", Cut(r.Symbol, 50),
                "@MAUSO", Cut(r.TemplateCode, 50),
                "@SO", Cut(r.InvoiceNumber, 50),
                "@MACQT", Cut(r.TaxAuthorityCode, 100),
                "@MATRACUU", Cut(r.LookupCode, 100),
                "@TT", (int)r.Status,
                "@TTNCC", Cut(r.ProviderStatus, 200),
                "@LOI", Cut(r.LastError, 1000),
                "@GUI", r.SendCount,
                "@BO", Cut(r.AbandonReason, 500),
                "@SUA", Cut(r.ModifiedBy, 100),
                "@GIOSUA", r.ModifiedAt ?? DbHelper.Now(),
                "@HL", r.HoldsBill ? r.BillId : null,
                "@KTT", r.ReplacementActive ? r.ReplacesId : null
            };
            if (insert)
            {
                args.AddRange(new object[]
                {
                    "@BILL", r.BillId,
                    "@SOHD", Cut(r.BillNumber, 50),
                    "@NGAY", r.BillDate,
                    "@STORE", r.StoreId ?? "",
                    "@NCC", r.ProviderCode,
                    "@KHOA", r.DedupKey,
                    "@LAN", r.Attempt,
                    "@TRUOC", r.Subtotal,
                    "@THUE", r.TaxAmount,
                    "@TONG", r.Total,
                    "@TS", r.TaxCode,
                    "@MUA", EncodeBuyer(r.Buyer),
                    "@TAO", Cut(r.CreatedBy, 100),
                    "@GIOTAO", r.CreatedAt == default(DateTime) ? DbHelper.Now() : r.CreatedAt,
                    "@TTCHO", r.ReplacesId,
                    "@LYDOTT", Cut(r.ReplaceReason, 500)
                });
            }
            return args.ToArray();
        }

        private static List<EInvoiceRecord> Map(DataTable dt)
        {
            var list = new List<EInvoiceRecord>();
            foreach (DataRow r in dt.Rows)
            {
                list.Add(new EInvoiceRecord
                {
                    Id = DbHelper.Str(r["ID"]),
                    BillId = DbHelper.Str(r["TDONHANGID"]),
                    BillNumber = DbHelper.Str(r["SOHD"]),
                    BillDate = r["NGAYBILL"] is DBNull ? DateTime.MinValue : Convert.ToDateTime(r["NGAYBILL"]),
                    StoreId = DbHelper.Str(r["DCUAHANGID"]) ?? "",
                    ProviderCode = DbHelper.Str(r["NHACUNGCAP"]),
                    DedupKey = DbHelper.Str(r["KHOA"]),
                    Attempt = DbHelper.Int(r["LAN"]),
                    ProviderInvoiceId = DbHelper.Str(r["IDNCC"]),
                    Symbol = DbHelper.Str(r["KYHIEU"]),
                    TemplateCode = DbHelper.Str(r["MAUSO"]),
                    InvoiceNumber = DbHelper.Str(r["SOHOADON"]),
                    TaxAuthorityCode = DbHelper.Str(r["MACQT"]),
                    LookupCode = DbHelper.Str(r["MATRACUU"]),
                    Status = (EInvoiceStatus)DbHelper.Int(r["TRANGTHAI"]),
                    ProviderStatus = DbHelper.Str(r["TRANGTHAINCC"]),
                    Subtotal = DbHelper.Dec(r["TIENTRUOCTHUE"]),
                    TaxAmount = DbHelper.Dec(r["TIENTHUE"]),
                    Total = DbHelper.Dec(r["TONGTIEN"]),
                    TaxCode = DbHelper.Str(r["THUESUAT"]),
                    Buyer = DecodeBuyer(DbHelper.Str(r["NGUOIMUA"])),
                    LastError = DbHelper.Str(r["LOI"]),
                    SendCount = DbHelper.Int(r["SOLANGUI"]),
                    AbandonReason = DbHelper.Str(r["LYDOBO"]),
                    CreatedBy = DbHelper.Str(r["NGUOITAO"]),
                    CreatedAt = r["GIOTAO"] is DBNull ? DateTime.MinValue : Convert.ToDateTime(r["GIOTAO"]),
                    ModifiedBy = DbHelper.Str(r["NGUOISUA"]),
                    ModifiedAt = r["GIOSUA"] is DBNull ? (DateTime?)null : Convert.ToDateTime(r["GIOSUA"]),
                    ReplacesId = DbHelper.Str(r["THAYTHECHO"]),
                    ReplaceReason = DbHelper.Str(r["LYDOTHAYTHE"])
                });
            }
            return list;
        }

        private static string EncodeBuyer(EInvoiceBuyer b)
        {
            b = b ?? new EInvoiceBuyer { IsWalkIn = true };
            var d = new Dictionary<string, string>
            {
                { "walkin", b.IsWalkIn ? "1" : "0" },
                { "code", b.CustomerCode ?? "" },
                { "name", b.BuyerName ?? "" },
                { "company", b.CompanyName ?? "" },
                { "tax", b.TaxCode ?? "" },
                { "cccd", b.CitizenId ?? "" },
                { "address", b.Address ?? "" },
                { "email", b.Email ?? "" },
                { "phone", b.Phone ?? "" },
                { "budget", b.BudgetUnitCode ?? "" }
            };
            return EInvoiceSettingsCodec.Encode(d);
        }

        private static EInvoiceBuyer DecodeBuyer(string text)
        {
            Dictionary<string, string> d = EInvoiceSettingsCodec.Decode(text);
            Func<string, string> g = k => { string v; return d.TryGetValue(k, out v) && v.Length > 0 ? v : null; };
            return new EInvoiceBuyer
            {
                IsWalkIn = g("walkin") != "0",
                CustomerCode = g("code"),
                BuyerName = g("name"),
                CompanyName = g("company"),
                TaxCode = g("tax"),
                CitizenId = g("cccd"),
                Address = g("address"),
                Email = g("email"),
                Phone = g("phone"),
                BudgetUnitCode = g("budget")
            };
        }
    }
}
