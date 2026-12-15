using System;
using System.Collections.Generic;
using System.Data;
using System.Text;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Data
{
    /// <summary>
    /// Bộ lọc hai nhánh cho <see cref="EInvoiceAutoRepository.LoadDueWaiting(DateTime, int, EInvoiceAutoQueueFilter)"/>:
    /// nhánh NGUON = 0 (tự động) chỉ lấy cửa hàng Tự động; nhánh NGUON = 1 (từ hộp Thanh toán) lấy mọi cửa hàng đang phát hành.
    /// </summary>
    public sealed class EInvoiceAutoQueueFilter
    {
        public bool IncludeAuto { get; set; }
        public bool AutoAllStores { get; set; }
        public ICollection<string> AutoAllowedStoreIds { get; set; }
        public ICollection<string> AutoExcludedStoreIds { get; set; }

        public bool IncludePaymentDialog { get; set; }
        public bool PaymentAllStores { get; set; }
        public ICollection<string> PaymentAllowedStoreIds { get; set; }
        public ICollection<string> PaymentExcludedStoreIds { get; set; }
    }

    /// <summary>
    /// Đọc/ghi bảng hàng đợi tự động HDDT_TUDONG trong file HĐĐT (docs/specs/hddt-tu-dong/nghiep-vu.md §5).
    /// Không đọc hay ghi DATA.FDB. Mọi câu SQL tham số hóa.
    /// </summary>
    public sealed class EInvoiceAutoRepository
    {
        private const string Columns =
            "TDONHANGID, DCUAHANGID, TRANGTHAI, SOLANTHU, LANTHUKE, HDDT_HOADONID, LYDO, BUOCCUOI, GIOTAO, GIOSUA, NGUON, NGUOIMUA";

        private readonly string _path;

        public EInvoiceAutoRepository(string einvoicePath)
        {
            if (string.IsNullOrWhiteSpace(einvoicePath))
                throw new ArgumentException("Thiếu đường dẫn file HĐĐT.", "einvoicePath");
            _path = einvoicePath;
        }

        /// <summary>Thêm dòng hàng đợi mới nếu bill chưa có trong HDDT_TUDONG. Trả true nếu đã thêm, false nếu đã có.</summary>
        public bool InsertIfMissing(EInvoiceAutoItem item)
        {
            if (item == null || string.IsNullOrEmpty(item.BillId))
                return false;
            bool inserted = false;
            try
            {
                DbHelper.InTransaction(_path, (conn, tx) =>
                {
                    object found = DbHelper.Scalar(conn, tx,
                        "SELECT 1 FROM HDDT_TUDONG WHERE TDONHANGID = @B", "@B", item.BillId);
                    if (found != null)
                        return;
                    DateTime created = item.CreatedAt == default(DateTime) ? DbHelper.Now() : item.CreatedAt;
                    DateTime modified = item.ModifiedAt ?? created;
                    DbHelper.Exec(conn, tx,
                        "INSERT INTO HDDT_TUDONG (" + Columns + ") " +
                        "VALUES (@B, @S, @TT, @LAN, @KE, @HD, @LYDO, @BC, @TAO, @SUA, @NGUON, @MUA)",
                        "@B", Cut(item.BillId, 40),
                        "@S", Cut(item.StoreId ?? "", 40),
                        "@TT", (int)item.State,
                        "@LAN", item.Attempts,
                        "@KE", item.NextRetryAt.HasValue ? (object)item.NextRetryAt.Value : null,
                        "@HD", Cut(item.RecordId, 40),
                        "@LYDO", Cut(item.Reason, 1000),
                        "@BC", Cut(item.LastStep, 20),
                        "@TAO", created,
                        "@SUA", modified,
                        "@NGUON", (int)item.Source,
                        "@MUA", Cut(item.BuyerData, 2000));
                    inserted = true;
                });
            }
            catch (DataAccessException ex)
            {
                if (EInvoiceRepository.IsUniqueViolation(ex))
                    return false;
                throw;
            }
            return inserted;
        }

        /// <summary>Đọc tối đa <paramref name="limit"/> dòng Waiting có LANTHUKE &lt;= now (hoặc NULL), cũ trước.</summary>
        public List<EInvoiceAutoItem> LoadDueWaiting(DateTime now, int limit)
        {
            return LoadDueWaiting(now, limit, null, null);
        }

        /// <summary>
        /// Đọc tối đa <paramref name="limit"/> dòng Waiting đến hạn, có thể lọc theo danh sách cửa hàng đang bật Tự động
        /// (allowedStoreIds) hoặc loại trừ các cửa hàng tắt Tự động khi kết nối dùng chung đang bật (excludedStoreIds).
        /// </summary>
        public List<EInvoiceAutoItem> LoadDueWaiting(
            DateTime now,
            int limit,
            ICollection<string> allowedStoreIds,
            ICollection<string> excludedStoreIds)
        {
            if (limit <= 0)
                return new List<EInvoiceAutoItem>();
            return DbHelper.Read(_path, conn =>
            {
                var args = new List<object>
                {
                    "@LIM", limit,
                    "@TT", (int)EInvoiceAutoState.Waiting,
                    "@NOW", now
                };
                var sql = new StringBuilder();
                sql.Append("SELECT FIRST (CAST(@LIM AS INTEGER)) ").Append(Columns)
                   .Append(" FROM HDDT_TUDONG WHERE TRANGTHAI = @TT AND (LANTHUKE IS NULL OR LANTHUKE <= @NOW)");
                if (allowedStoreIds != null)
                {
                    var ph = new List<string>();
                    int idx = 0;
                    foreach (string s in allowedStoreIds)
                    {
                        string p = "@AS" + idx++;
                        ph.Add(p);
                        args.Add(p);
                        args.Add(s ?? "");
                    }
                    if (ph.Count == 0)
                        return new List<EInvoiceAutoItem>();
                    sql.Append(" AND DCUAHANGID IN (").Append(string.Join(", ", ph.ToArray())).Append(")");
                }
                else if (excludedStoreIds != null && excludedStoreIds.Count > 0)
                {
                    var ph = new List<string>();
                    int idx = 0;
                    foreach (string s in excludedStoreIds)
                    {
                        if (string.IsNullOrEmpty(s))
                            continue;
                        string p = "@ES" + idx++;
                        ph.Add(p);
                        args.Add(p);
                        args.Add(s);
                    }
                    if (ph.Count > 0)
                        sql.Append(" AND (DCUAHANGID IS NULL OR DCUAHANGID NOT IN (")
                           .Append(string.Join(", ", ph.ToArray())).Append("))");
                }
                sql.Append(" ORDER BY GIOTAO ASC, TDONHANGID ASC");
                return Map(DbHelper.Table(conn, null, sql.ToString(), args.ToArray()));
            });
        }

        /// <summary>
        /// Đọc tối đa <paramref name="limit"/> dòng Waiting đến hạn theo bộ lọc tách nguồn:
        /// dòng NGUON=0/NULL theo cửa hàng Tự động; dòng NGUON=1 (từ hộp Thanh toán) theo cửa hàng đang phát hành.
        /// </summary>
        public List<EInvoiceAutoItem> LoadDueWaiting(DateTime now, int limit, EInvoiceAutoQueueFilter filter)
        {
            if (limit <= 0 || filter == null)
                return new List<EInvoiceAutoItem>();
            return DbHelper.Read(_path, conn =>
            {
                var args = new List<object>
                {
                    "@LIM", limit,
                    "@TT", (int)EInvoiceAutoState.Waiting,
                    "@NOW", now
                };
                var branches = new List<string>(2);
                if (filter.IncludeAuto)
                {
                    string storeClause = BuildStoreClause(
                        filter.AutoAllStores, filter.AutoAllowedStoreIds, filter.AutoExcludedStoreIds, "@AS", args);
                    if (storeClause != null)
                        branches.Add(storeClause.Length == 0
                            ? "(NGUON IS NULL OR NGUON = 0)"
                            : "((NGUON IS NULL OR NGUON = 0) AND " + storeClause + ")");
                }
                if (filter.IncludePaymentDialog)
                {
                    string storeClause = BuildStoreClause(
                        filter.PaymentAllStores, filter.PaymentAllowedStoreIds, filter.PaymentExcludedStoreIds, "@PS", args);
                    if (storeClause != null)
                        branches.Add(storeClause.Length == 0
                            ? "(NGUON = 1)"
                            : "(NGUON = 1 AND " + storeClause + ")");
                }
                if (branches.Count == 0)
                    return new List<EInvoiceAutoItem>();

                var sql = new StringBuilder();
                sql.Append("SELECT FIRST (CAST(@LIM AS INTEGER)) ").Append(Columns)
                   .Append(" FROM HDDT_TUDONG WHERE TRANGTHAI = @TT AND (LANTHUKE IS NULL OR LANTHUKE <= @NOW)")
                   .Append(" AND (").Append(string.Join(" OR ", branches.ToArray())).Append(")")
                   .Append(" ORDER BY GIOTAO ASC, TDONHANGID ASC");
                return Map(DbHelper.Table(conn, null, sql.ToString(), args.ToArray()));
            });
        }

        private static string BuildStoreClause(
            bool allStores,
            ICollection<string> allowedStoreIds,
            ICollection<string> excludedStoreIds,
            string paramPrefix,
            List<object> args)
        {
            if (!allStores)
            {
                if (allowedStoreIds == null || allowedStoreIds.Count == 0)
                    return null;
                var ph = new List<string>(allowedStoreIds.Count);
                int idx = 0;
                foreach (string s in allowedStoreIds)
                {
                    string p = paramPrefix + idx++;
                    ph.Add(p);
                    args.Add(p);
                    args.Add(s ?? "");
                }
                return ph.Count == 0 ? null : "DCUAHANGID IN (" + string.Join(", ", ph.ToArray()) + ")";
            }
            if (excludedStoreIds == null || excludedStoreIds.Count == 0)
                return "";
            var exPh = new List<string>(excludedStoreIds.Count);
            int exIdx = 0;
            foreach (string s in excludedStoreIds)
            {
                if (string.IsNullOrEmpty(s))
                    continue;
                string p = paramPrefix + "X" + exIdx++;
                exPh.Add(p);
                args.Add(p);
                args.Add(s);
            }
            return exPh.Count == 0
                ? ""
                : "(DCUAHANGID IS NULL OR DCUAHANGID NOT IN (" + string.Join(", ", exPh.ToArray()) + "))";
        }

        public EInvoiceAutoItem GetByBillId(string billId)
        {
            if (string.IsNullOrEmpty(billId))
                return null;
            return DbHelper.Read(_path, conn =>
            {
                List<EInvoiceAutoItem> list = Map(DbHelper.Table(conn, null,
                    "SELECT " + Columns + " FROM HDDT_TUDONG WHERE TDONHANGID = @B", "@B", billId));
                return list.Count > 0 ? list[0] : null;
            });
        }

        public void Update(EInvoiceAutoItem item)
        {
            if (item == null || string.IsNullOrEmpty(item.BillId))
                return;
            DbHelper.InTransaction(_path, (conn, tx) => DbHelper.Exec(conn, tx,
                "UPDATE HDDT_TUDONG SET TRANGTHAI = @TT, SOLANTHU = @LAN, LANTHUKE = @KE, " +
                "HDDT_HOADONID = @HD, LYDO = @LYDO, BUOCCUOI = @BC, GIOSUA = @SUA " +
                "WHERE TDONHANGID = @B",
                "@TT", (int)item.State,
                "@LAN", item.Attempts,
                "@KE", item.NextRetryAt.HasValue ? (object)item.NextRetryAt.Value : null,
                "@HD", Cut(item.RecordId, 40),
                "@LYDO", Cut(item.Reason, 1000),
                "@BC", Cut(item.LastStep, 20),
                "@SUA", item.ModifiedAt ?? DbHelper.Now(),
                "@B", item.BillId));
        }

        public int CountNeedsManual()
        {
            return DbHelper.Read(_path, conn =>
                DbHelper.Int(DbHelper.Scalar(conn, null,
                    "SELECT COUNT(*) FROM HDDT_TUDONG WHERE TRANGTHAI = @TT",
                    "@TT", (int)EInvoiceAutoState.NeedsManual)));
        }

        /// <summary>Đọc toàn bộ TDONHANGID đã có trong HDDT_TUDONG (mọi trạng thái) trong một kết nối.</summary>
        public HashSet<string> LoadAllBillIds()
        {
            return DbHelper.Read(_path, conn =>
            {
                var set = new HashSet<string>(StringComparer.Ordinal);
                DataTable dt = DbHelper.Table(conn, null, "SELECT TDONHANGID FROM HDDT_TUDONG");
                foreach (DataRow r in dt.Rows)
                {
                    string id = DbHelper.Str(r["TDONHANGID"]);
                    if (!string.IsNullOrEmpty(id))
                        set.Add(id);
                }
                return set;
            });
        }

        /// <summary>Đếm Cần xuất tay mà không lỗi nếu file HĐĐT cũ chưa có bảng HDDT_TUDONG.</summary>
        public int CountNeedsManualSafe()
        {
            return DbHelper.Read(_path, conn =>
            {
                object hasTable = DbHelper.Scalar(conn, null,
                    "SELECT COUNT(*) FROM RDB$RELATIONS WHERE RDB$RELATION_NAME = 'HDDT_TUDONG'");
                if (DbHelper.Int(hasTable) == 0)
                    return 0;
                return DbHelper.Int(DbHelper.Scalar(conn, null,
                    "SELECT COUNT(*) FROM HDDT_TUDONG WHERE TRANGTHAI = @TT",
                    "@TT", (int)EInvoiceAutoState.NeedsManual));
            });
        }

        /// <summary>Danh sách các dòng đang ở trạng thái Cần xuất tay (để đối chiếu bill đã xử lý tay).</summary>
        public List<EInvoiceAutoItem> LoadNeedsManual()
        {
            return DbHelper.Read(_path, conn => Map(DbHelper.Table(conn, null,
                "SELECT " + Columns + " FROM HDDT_TUDONG WHERE TRANGTHAI = @TT ORDER BY GIOTAO ASC",
                "@TT", (int)EInvoiceAutoState.NeedsManual)));
        }

        /// <summary>Ngày tạo cũ nhất của dòng Cần xuất tay (null nếu không có).</summary>
        public DateTime? GetOldestNeedsManualCreatedAt()
        {
            return DbHelper.Read(_path, conn =>
            {
                object v = DbHelper.Scalar(conn, null,
                    "SELECT MIN(GIOTAO) FROM HDDT_TUDONG WHERE TRANGTHAI = @TT",
                    "@TT", (int)EInvoiceAutoState.NeedsManual);
                return v == null || v is DBNull ? (DateTime?)null : Convert.ToDateTime(v);
            });
        }

        /// <summary>Đọc dòng HDDT_TUDONG theo danh sách TDONHANGID (cho lưới Danh sách HĐĐT).</summary>
        public Dictionary<string, EInvoiceAutoItem> LoadByBillIds(ICollection<string> billIds)
        {
            var result = new Dictionary<string, EInvoiceAutoItem>(StringComparer.Ordinal);
            if (billIds == null || billIds.Count == 0)
                return result;
            var ids = new List<string>(billIds.Count);
            foreach (string id in billIds)
            {
                if (!string.IsNullOrEmpty(id) && !result.ContainsKey(id))
                    ids.Add(id);
            }
            if (ids.Count == 0)
                return result;

            const int chunkSize = 100;
            DbHelper.Read(_path, conn =>
            {
                for (int offset = 0; offset < ids.Count; offset += chunkSize)
                {
                    int take = Math.Min(chunkSize, ids.Count - offset);
                    var ph = new List<string>(take);
                    var args = new List<object>(take * 2);
                    for (int i = 0; i < take; i++)
                    {
                        string p = "@B" + i;
                        ph.Add(p);
                        args.Add(p);
                        args.Add(ids[offset + i]);
                    }
                    string sql = "SELECT " + Columns + " FROM HDDT_TUDONG WHERE TDONHANGID IN ("
                        + string.Join(", ", ph.ToArray()) + ")";
                    foreach (EInvoiceAutoItem it in Map(DbHelper.Table(conn, null, sql, args.ToArray())))
                        result[it.BillId] = it;
                }
                return true;
            });
            return result;
        }

        private static List<EInvoiceAutoItem> Map(DataTable dt)
        {
            var list = new List<EInvoiceAutoItem>(dt.Rows.Count);
            foreach (DataRow r in dt.Rows)
            {
                list.Add(new EInvoiceAutoItem
                {
                    BillId = DbHelper.Str(r["TDONHANGID"]) ?? "",
                    StoreId = DbHelper.Str(r["DCUAHANGID"]) ?? "",
                    State = (EInvoiceAutoState)DbHelper.Int(r["TRANGTHAI"]),
                    Attempts = DbHelper.Int(r["SOLANTHU"]),
                    NextRetryAt = r["LANTHUKE"] is DBNull ? (DateTime?)null : Convert.ToDateTime(r["LANTHUKE"]),
                    RecordId = DbHelper.Str(r["HDDT_HOADONID"]),
                    Reason = DbHelper.Str(r["LYDO"]),
                    LastStep = DbHelper.Str(r["BUOCCUOI"]),
                    CreatedAt = r["GIOTAO"] is DBNull ? DateTime.MinValue : Convert.ToDateTime(r["GIOTAO"]),
                    ModifiedAt = r["GIOSUA"] is DBNull ? (DateTime?)null : Convert.ToDateTime(r["GIOSUA"]),
                    Source = r["NGUON"] is DBNull
                        ? EInvoiceAutoSource.Auto
                        : (DbHelper.Int(r["NGUON"]) == (int)EInvoiceAutoSource.PaymentDialog
                            ? EInvoiceAutoSource.PaymentDialog
                            : EInvoiceAutoSource.Auto),
                    BuyerData = DbHelper.Str(r["NGUOIMUA"])
                });
            }
            return list;
        }

        private static string Cut(string s, int max)
        {
            return EInvoiceRepository.Cut(s, max);
        }
    }
}
