using System;
using System.Collections.Generic;
using System.Data;
using FirebirdSql.Data.FirebirdClient;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Data
{
    /// <summary>
    /// Đọc/ghi file AppFood (<see cref="AppFoodStore"/>): đơn, dòng đơn, ánh xạ, kết nối, nhật ký.
    /// Không đọc hay ghi DATA.FDB. Bảng ghi ở docs/specs/appfood/nghiep-vu.md §1.
    /// </summary>
    public sealed partial class AppFoodRepository
    {
        private readonly string _path;

        public AppFoodRepository(string appFoodPath)
        {
            if (string.IsNullOrWhiteSpace(appFoodPath))
                throw new ArgumentException("Thiếu đường dẫn file AppFood.", "appFoodPath");
            _path = appFoodPath;
        }

        public string FilePath
        {
            get { return _path; }
        }

        /// <summary>Lỗi trùng khóa UNIQUE (cùng nền tảng, cùng mã đơn hãng).</summary>
        public static bool IsUniqueViolation(Exception ex)
        {
            return EInvoiceRepository.IsUniqueViolation(ex);
        }

        // ------------------------------------------------------------------ Đơn

        private const string OrderColumns =
            "ID, NENTANG, MADONHANG, MANGAN, DCUAHANGID, GIONHAN, GIOHEN, TRANGTHAI, TENKHACH, DIENTHOAI, DIACHI, " +
            "GHICHUKHACH, TULAY, TIENHANG, PHISHIP, GIAMGIAHANG, HOAHONG, TONGTHU, LYDOHUY, BENHUY, NGUON, NGUOITAO, DULIEUGOC, " +
            "CHUAXACNHAN, TRANGTHAIGOC, GIOHANGHUY";

        /// <summary>Danh sách đơn theo bộ lọc, mới nhất trước; không kèm dòng đơn. Lọc từ khóa làm ở đây (mã đơn, mã ngắn, khách, điện thoại).</summary>
        public List<AppFoodOrder> ListOrders(AppFoodFilter f)
        {
            return DbHelper.Read(_path, conn =>
            {
                string sql = "SELECT " + OrderColumns +
                    ", (SELECT COUNT(*) FROM AF_DONCHITIET D WHERE D.AF_DONHANGID = AF_DONHANG.ID) AS SOMON" +
                    ", (SELECT COUNT(*) FROM AF_DONCHITIET D WHERE D.AF_DONHANGID = AF_DONHANG.ID AND D.DMATHANGID IS NULL) AS CHUAANHXA" +
                    " FROM AF_DONHANG WHERE GIONHAN >= @F AND GIONHAN < @T";
                var args = new List<object> { "@F", f.From.Date, "@T", f.To.Date.AddDays(1) };
                if (f.Platform.HasValue)
                {
                    sql += " AND NENTANG = @P";
                    args.Add("@P"); args.Add((int)f.Platform.Value);
                }
                if (f.ActiveOnly)
                    sql += " AND TRANGTHAI IN (1, 2, 3, 4)";
                else if (f.Status.HasValue)
                {
                    sql += " AND TRANGTHAI = @S";
                    args.Add("@S"); args.Add((int)f.Status.Value);
                }
                if (f.QuickFilter == AppFoodQuickFilter.Pending)
                    sql += " AND TRANGTHAI = 1";
                else if (f.QuickFilter == AppFoodQuickFilter.Accepted)
                    sql += " AND TRANGTHAI IN (2, 3, 4, 5)";
                else if (f.QuickFilter == AppFoodQuickFilter.Cancelled)
                    sql += " AND TRANGTHAI IN (6, 7)";
                string kw = (f.Keyword ?? "").Trim();
                if (kw.Length > 0)
                {
                    sql += " AND (UPPER(MADONHANG) LIKE @K OR UPPER(COALESCE(MANGAN, '')) LIKE @K " +
                           "OR UPPER(COALESCE(TENKHACH, '')) LIKE @K OR UPPER(COALESCE(DIENTHOAI, '')) LIKE @K)";
                    args.Add("@K"); args.Add("%" + kw.ToUpperInvariant() + "%");
                }
                sql += " ORDER BY GIONHAN DESC";
                DataTable dt = DbHelper.Table(conn, null, sql, args.ToArray());
                var list = new List<AppFoodOrder>(dt.Rows.Count);
                foreach (DataRow r in dt.Rows)
                    list.Add(OrderFrom(r));
                return list;
            });
        }

        /// <summary>Đọc một đơn kèm dòng; null nếu không có.</summary>
        public AppFoodOrder GetOrder(string id)
        {
            return DbHelper.Read(_path, conn =>
            {
                DataTable dt = DbHelper.Table(conn, null, "SELECT " + OrderColumns + " FROM AF_DONHANG WHERE ID = @I", "@I", id);
                if (dt.Rows.Count == 0)
                    return null;
                AppFoodOrder o = OrderFrom(dt.Rows[0]);
                DataTable lines = DbHelper.Table(conn, null,
                    "SELECT ID, TENMON, MAMON, SOLUONG, DONGIA, GHICHU, DMATHANGID, DDONVITINHID, TENDONVI, LOAIDOID " +
                    "FROM AF_DONCHITIET WHERE AF_DONHANGID = @I ORDER BY STT", "@I", id);
                foreach (DataRow r in lines.Rows)
                {
                    o.Lines.Add(new AppFoodOrderLine
                    {
                        Id = DbHelper.Str(r["ID"]),
                        PlatformItemName = DbHelper.Str(r["TENMON"]) ?? "",
                        PlatformItemCode = DbHelper.Str(r["MAMON"]) ?? "",
                        Quantity = DbHelper.Dec(r["SOLUONG"]),
                        UnitPrice = DbHelper.Dec(r["DONGIA"]),
                        Note = DbHelper.Str(r["GHICHU"]) ?? "",
                        ProductId = DbHelper.Str(r["DMATHANGID"]) ?? "",
                        UnitId = DbHelper.Str(r["DDONVITINHID"]) ?? "",
                        UnitName = DbHelper.Str(r["TENDONVI"]) ?? "",
                        DrinkTypeId = DbHelper.Str(r["LOAIDOID"]) ?? ""
                    });
                }
                return o;
            });
        }

        /// <summary>ID đơn đã có của (nền tảng, mã đơn hãng); null nếu chưa.</summary>
        public string FindOrderId(AppFoodPlatform platform, string platformOrderId)
        {
            return DbHelper.Read(_path, conn => DbHelper.Str(DbHelper.Scalar(conn, null,
                "SELECT ID FROM AF_DONHANG WHERE NENTANG = @P AND MADONHANG = @M", "@P", (int)platform, "@M", platformOrderId)));
        }

        /// <summary>Thêm đơn kèm dòng và một dòng nhật ký, một giao dịch. Trùng (nền tảng, mã đơn) thì ném lỗi UNIQUE (<see cref="IsUniqueViolation"/>).</summary>
        public void InsertOrder(AppFoodOrder o, string logUser)
        {
            DbHelper.InTransaction(_path, (conn, tx) =>
            {
                InsertOrderInTx(conn, tx, o);
                WriteLog(conn, tx, o.Platform, o.PlatformOrderId, o.Id, "Tạo đơn (" + AppFoodText.Source(o.Source) + ")", AppFoodText.Status(o.Status), logUser);
            });
        }

        private static void InsertOrderInTx(FbConnection conn, FbTransaction tx, AppFoodOrder o)
        {
            DbHelper.Exec(conn, tx,
                "INSERT INTO AF_DONHANG (" + OrderColumns + ") VALUES (@ID, @NT, @MD, @MN, @CH, @GN, @GH, @TT, @TK, @DT, @DC, " +
                "@GC, @TL, @TH, @PS, @GG, @HH, @TG, @LD, @BH, @NG, @NV, @DL, @CX, @STG, @GHH)",
                "@ID", o.Id, "@NT", (int)o.Platform, "@MD", o.PlatformOrderId, "@MN", o.ShortCode, "@CH", o.StoreId,
                "@GN", o.ReceivedAt, "@GH", o.PickupAt, "@TT", (int)o.Status, "@TK", Cut(o.CustomerName, 200),
                "@DT", Cut(o.Phone, 50), "@DC", Cut(o.Address, 500), "@GC", Cut(o.CustomerNote, 1000),
                "@TL", o.SelfPickup ? 1 : 0, "@TH", o.ItemsTotal, "@PS", o.ShipFee, "@GG", o.PlatformDiscount,
                "@HH", o.Commission, "@TG", o.CollectedTotal, "@LD", Cut(o.CancelReason, 500), "@BH", Cut(o.CancelledBy, 30),
                "@NG", (int)o.Source, "@NV", Cut(o.CreatedBy, 100), "@DL", o.RawData,
                "@CX", o.Unconfirmed ? 1 : 0, "@STG", Cut(o.PlatformStatus, 100),
                "@GHH", o.PlatformCancelledAt.HasValue ? (object)o.PlatformCancelledAt.Value : null);
            int stt = 0;
            foreach (AppFoodOrderLine l in o.Lines)
            {
                stt++;
                DbHelper.Exec(conn, tx,
                    "INSERT INTO AF_DONCHITIET (ID, AF_DONHANGID, STT, TENMON, MAMON, SOLUONG, DONGIA, GHICHU, DMATHANGID, " +
                    "DDONVITINHID, TENDONVI, LOAIDOID) VALUES (@ID, @DH, @ST, @TM, @MM, @SL, @DG, @GC, @MH, @DV, @TD, @LD)",
                    "@ID", l.Id ?? DbHelper.NewId(), "@DH", o.Id, "@ST", stt, "@TM", Cut(l.PlatformItemName, 300),
                    "@MM", Cut(l.PlatformItemCode, 100), "@SL", l.Quantity, "@DG", l.UnitPrice, "@GC", Cut(l.Note, 1000),
                    "@MH", NullIfEmpty(l.ProductId), "@DV", NullIfEmpty(l.UnitId), "@TD", Cut(l.UnitName, 100),
                    "@LD", NullIfEmpty(l.DrinkTypeId));
            }
        }

        /// <summary>
        /// Đổi trạng thái đúng một lần: chỉ ghi khi trạng thái hiện tại vẫn là <paramref name="from"/> (hai máy cùng sửa thì một bên báo false).
        /// Ghi nhật ký cùng giao dịch.
        /// </summary>
        public bool UpdateStatus(string id, AppFoodStatus from, AppFoodStatus to, string reason, string cancelledBy, string user)
        {
            return UpdateStatus(id, from, to, reason, cancelledBy, user, false, "OK");
        }

        /// <summary>Đổi trạng thái kèm cờ chưa xác nhận với hãng và nội dung kết quả nhật ký.</summary>
        public bool UpdateStatus(string id, AppFoodStatus from, AppFoodStatus to, string reason, string cancelledBy, string user,
            bool unconfirmed, string logResult)
        {
            bool changed = false;
            DbHelper.InTransaction(_path, (conn, tx) =>
            {
                DataTable cur = DbHelper.Table(conn, tx, "SELECT NENTANG, MADONHANG FROM AF_DONHANG WHERE ID = @I", "@I", id);
                if (cur.Rows.Count == 0)
                    return;
                int n = DbHelper.Exec(conn, tx,
                    "UPDATE AF_DONHANG SET TRANGTHAI = @N, LYDOHUY = @L, BENHUY = @B, CHUAXACNHAN = @CX " +
                    "WHERE ID = @I AND TRANGTHAI = @O",
                    "@N", (int)to, "@L", Cut(reason, 500), "@B", Cut(cancelledBy, 30), "@CX", unconfirmed ? 1 : 0,
                    "@I", id, "@O", (int)from);
                if (n == 0)
                    return;
                changed = true;
                WriteLog(conn, tx, (AppFoodPlatform)DbHelper.Int(cur.Rows[0]["NENTANG"]), DbHelper.Str(cur.Rows[0]["MADONHANG"]), id,
                    AppFoodText.Status(from) + " → " + AppFoodText.Status(to) + (string.IsNullOrEmpty(reason) ? "" : ": " + reason),
                    string.IsNullOrEmpty(logResult) ? "OK" : logResult, user);
            });
            return changed;
        }

        /// <summary>Số đơn Mới (còn chờ quán xác nhận) và giờ nhận của đơn Mới cũ nhất (null nếu không có).</summary>
        public int CountNew(out DateTime? oldest)
        {
            DateTime? o = null;
            int count = DbHelper.Read(_path, conn =>
            {
                DataTable dt = DbHelper.Table(conn, null, "SELECT COUNT(*) AS N, MIN(GIONHAN) AS OLDEST FROM AF_DONHANG WHERE TRANGTHAI = 1");
                if (!(dt.Rows[0]["OLDEST"] is DBNull))
                    o = Convert.ToDateTime(dt.Rows[0]["OLDEST"]);
                return DbHelper.Int(dt.Rows[0]["N"]);
            });
            oldest = o;
            return count;
        }

        private static AppFoodOrder OrderFrom(DataRow r)
        {
            return new AppFoodOrder
            {
                Id = DbHelper.Str(r["ID"]),
                Platform = (AppFoodPlatform)DbHelper.Int(r["NENTANG"]),
                PlatformOrderId = DbHelper.Str(r["MADONHANG"]) ?? "",
                ShortCode = DbHelper.Str(r["MANGAN"]) ?? "",
                StoreId = DbHelper.Str(r["DCUAHANGID"]) ?? "",
                ReceivedAt = r["GIONHAN"] is DBNull ? DateTime.MinValue : Convert.ToDateTime(r["GIONHAN"]),
                PickupAt = r["GIOHEN"] is DBNull ? (DateTime?)null : Convert.ToDateTime(r["GIOHEN"]),
                Status = (AppFoodStatus)DbHelper.Int(r["TRANGTHAI"]),
                CustomerName = DbHelper.Str(r["TENKHACH"]) ?? "",
                Phone = DbHelper.Str(r["DIENTHOAI"]) ?? "",
                Address = DbHelper.Str(r["DIACHI"]) ?? "",
                CustomerNote = DbHelper.Str(r["GHICHUKHACH"]) ?? "",
                SelfPickup = DbHelper.Int(r["TULAY"]) == 1,
                ItemsTotal = DbHelper.Dec(r["TIENHANG"]),
                ShipFee = DbHelper.Dec(r["PHISHIP"]),
                PlatformDiscount = DbHelper.Dec(r["GIAMGIAHANG"]),
                Commission = DbHelper.Dec(r["HOAHONG"]),
                CollectedTotal = DbHelper.Dec(r["TONGTHU"]),
                CancelReason = DbHelper.Str(r["LYDOHUY"]) ?? "",
                CancelledBy = DbHelper.Str(r["BENHUY"]) ?? "",
                Source = (AppFoodSource)DbHelper.Int(r["NGUON"]),
                CreatedBy = DbHelper.Str(r["NGUOITAO"]) ?? "",
                RawData = DbHelper.Str(r["DULIEUGOC"]),
                Unconfirmed = r.Table.Columns.Contains("CHUAXACNHAN") && !(r["CHUAXACNHAN"] is DBNull) && DbHelper.Int(r["CHUAXACNHAN"]) == 1,
                PlatformStatus = r.Table.Columns.Contains("TRANGTHAIGOC") ? (DbHelper.Str(r["TRANGTHAIGOC"]) ?? "") : "",
                PlatformCancelledAt = r.Table.Columns.Contains("GIOHANGHUY") && !(r["GIOHANGHUY"] is DBNull)
                    ? (DateTime?)Convert.ToDateTime(r["GIOHANGHUY"])
                    : null,
                LineCount = r.Table.Columns.Contains("SOMON") ? DbHelper.Int(r["SOMON"]) : 0,
                UnmappedLineCount = r.Table.Columns.Contains("CHUAANHXA") ? DbHelper.Int(r["CHUAANHXA"]) : 0
            };
        }

        private static string Cut(string s, int max)
        {
            if (s == null)
                return null;
            return s.Length <= max ? s : s.Substring(0, max);
        }

        private static string NullIfEmpty(string s)
        {
            return string.IsNullOrEmpty(s) ? null : s;
        }
    }
}
