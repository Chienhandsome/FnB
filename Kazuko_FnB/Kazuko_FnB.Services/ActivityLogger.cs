using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using FirebirdSql.Data.FirebirdClient;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Services
{
    /// <summary>
    /// Dịch vụ ghi và đọc lưu vết hoạt động (TLUUVET), docs/specs/luu-vet-hoat-dong.md §2.5, §3.1, §3.4.
    /// Chỉ ghi khi KichHoatLuuVetHoatDong = 30; cắt ngắn TAIKHOAN/CHUCNANG &gt; 36 ký tự (Q5);
    /// hỗ trợ ghi nhiều dòng trong một transaction.
    /// </summary>
    public sealed class ActivityLogger
    {
        private readonly string _databasePath;
        private readonly string _defaultUserName;
        private readonly string _defaultUserId;
        private readonly ActivityLogRepository _repository;

        public ActivityLogger(string databasePath, string userName = null, string userId = null)
        {
            if (string.IsNullOrEmpty(databasePath))
                throw new ArgumentException("Chưa có đường dẫn cơ sở dữ liệu.", "databasePath");
            _databasePath = databasePath;
            _defaultUserName = userName;
            _defaultUserId = userId;
            _repository = new ActivityLogRepository(databasePath);
        }

        /// <summary>Tên máy mặc định khi req.Device rỗng (rỗng = Environment.MachineName như desktop).</summary>
        public string DefaultDevice { get; set; }

        /// <summary>Hợp đồng gọi dùng chung cho các màn nghiệp vụ (spec §2.5), dùng phiên AppSession.Current.</summary>
        public static bool Track(
            string chucNang,
            ActivityKind phanLoai,
            string soDonHangId,
            string ban,
            string noiDung,
            string tenHang = "",
            decimal soLuong = 0m,
            decimal donGia = 0m,
            decimal thanhTien = 0m)
        {
            string db = AppSession.DatabasePath;
            if (string.IsNullOrEmpty(db))
                return false;
            var logger = new ActivityLogger(db, CurrentUserName(), AppSession.UserId);
            return logger.Write(chucNang, phanLoai, soDonHangId, ban, noiDung, tenHang, soLuong, donGia, thanhTien);
        }

        /// <summary>Ghi nhiều dòng lưu vết trong một transaction (dùng phiên AppSession.Current).</summary>
        public static int TrackBatch(IEnumerable<ActivityLogRequest> requests)
        {
            string db = AppSession.DatabasePath;
            if (string.IsNullOrEmpty(db))
                return 0;
            var logger = new ActivityLogger(db, CurrentUserName(), AppSession.UserId);
            return logger.WriteBatch(requests);
        }

        /// <summary>Ghi nhiều dòng lưu vết trong transaction đã mở sẵn (chỉ ghi khi cờ bật).</summary>
        public static int TrackBatch(FbConnection conn, FbTransaction tx, IEnumerable<ActivityLogRequest> requests,
            string databasePath = null)
        {
            string db = databasePath ?? AppSession.DatabasePath;
            if (string.IsNullOrEmpty(db) || !IsEnabledFor(db))
                return 0;
            List<ActivityLogEntry> entries = BuildEntries(requests, CurrentUserName(), AppSession.UserId);
            if (entries.Count == 0)
                return 0;
            return ActivityLogRepository.InsertBatch(conn, tx, entries);
        }

        /// <summary>Kiểm tra cờ KichHoatLuuVetHoatDong = 30 cho DB của logger này.</summary>
        public bool IsEnabled()
        {
            return IsEnabledFor(_databasePath);
        }

        /// <summary>Đọc lại trực tiếp từ DB (dùng khi mở màn Lưu vết để cảnh báo kịp thời sau khi đổi cấu hình).</summary>
        public bool IsEnabledFresh()
        {
            return _repository.IsLoggingEnabled();
        }

        public bool Write(
            string chucNang,
            ActivityKind phanLoai,
            string soDonHangId,
            string ban,
            string noiDung,
            string tenHang = "",
            decimal soLuong = 0m,
            decimal donGia = 0m,
            decimal thanhTien = 0m)
        {
            int written = WriteBatch(new[]
            {
                new ActivityLogRequest
                {
                    FunctionName = chucNang,
                    Kind = phanLoai,
                    BillId = soDonHangId,
                    TableName = ban,
                    Note = noiDung,
                    ItemName = tenHang,
                    Quantity = soLuong,
                    UnitPrice = donGia,
                    Amount = thanhTien
                }
            });
            return written > 0;
        }

        /// <summary>Ghi danh sách lưu vết trong một transaction; không ghi khi cờ KichHoatLuuVetHoatDong ≠ 30.</summary>
        public int WriteBatch(IEnumerable<ActivityLogRequest> requests)
        {
            if (requests == null || !IsEnabled())
                return 0;
            List<ActivityLogEntry> entries = BuildEntries(requests, ResolveDefaultUserName(), ResolveDefaultUserId(), DefaultDevice);
            if (entries.Count == 0)
                return 0;
            return _repository.InsertBatch(entries);
        }

        /// <summary>Ghi danh sách lưu vết vào transaction có sẵn; không ghi khi cờ KichHoatLuuVetHoatDong ≠ 30.</summary>
        public int WriteBatch(FbConnection conn, FbTransaction tx, IEnumerable<ActivityLogRequest> requests)
        {
            if (requests == null || !IsEnabled())
                return 0;
            List<ActivityLogEntry> entries = BuildEntries(requests, ResolveDefaultUserName(), ResolveDefaultUserId(), DefaultDevice);
            if (entries.Count == 0)
                return 0;
            return ActivityLogRepository.InsertBatch(conn, tx, entries);
        }

        /// <summary>
        /// Dựng danh sách ActivityLogEntry đã kiểm cờ KichHoatLuuVetHoatDong và cắt trường theo giới hạn cột
        /// để truyền cho repository ghi kèm trong cùng transaction; trả danh sách rỗng nếu cờ lưu vết tắt.
        /// </summary>
        public List<ActivityLogEntry> PrepareEntries(IEnumerable<ActivityLogRequest> requests)
        {
            if (requests == null || !IsEnabled())
                return new List<ActivityLogEntry>();
            return BuildEntries(requests, ResolveDefaultUserName(), ResolveDefaultUserId(), DefaultDevice);
        }

        public DateTime GetServerDate()
        {
            return _repository.GetServerTime().Date;
        }

        public List<ActivityBillItem> LoadBills(DateTime fromDate, DateTime toDate, string billNumber)
        {
            return _repository.LoadBills(fromDate, toDate, billNumber);
        }

        public List<ActivityLogEntry> LoadLogs(string billId, string accountName)
        {
            List<ActivityLogEntry> list = _repository.LoadLogs(billId, accountName);
            ApplyRiskLevels(list);
            return list;
        }

        /// <summary>
        /// Chế độ "Tất cả thao tác" (docs/specs/luu-vet-mo-rong/nghiep-vu.md §1.1):
        /// nạp lưu vết trong khoảng ngày (giới hạn <paramref name="limit"/> dòng mới nhất) và gán RiskLevel cho từng dòng.
        /// </summary>
        public List<ActivityLogEntry> LoadAllLogs(
            DateTime from,
            DateTime to,
            string account,
            string functionName,
            int limit,
            out bool truncated)
        {
            List<ActivityLogEntry> list = _repository.LoadAllLogs(from, to, account, functionName, limit, out truncated);
            ApplyRiskLevels(list);
            return list;
        }

        /// <summary>Danh sách tên chức năng xuất hiện trong TLUUVET thuộc khoảng ngày Từ–Đến.</summary>
        public List<string> LoadFunctionNames(DateTime from, DateTime to)
        {
            return _repository.LoadFunctionNames(from, to);
        }

        public List<ActivityAccountItem> LoadAccounts()
        {
            return _repository.LoadAccounts();
        }

        /// <summary>
        /// Xóa toàn bộ lưu vết (spec gốc §3.4 &amp; mở rộng nghiep-vu.md §5).
        /// Kiểm tra quyền admin và mật khẩu tại lớp Services; xóa và ghi lại 1 dòng mức Nghiêm trọng
        /// trong CÙNG transaction (luôn ghi kể cả khi KichHoatLuuVetHoatDong tắt). Trả về số dòng đã xóa.
        /// </summary>
        public int DeleteAll(UserSession session, string password)
        {
            if (session == null || !session.IsAdmin)
                throw new UnauthorizedAccessException("Chỉ tài khoản quản trị mới được xóa lưu vết hoạt động.");
            if (!IsDeletePasswordValid(password))
                throw new InvalidOperationException("Mật khẩu xác nhận xóa lưu vết không đúng.");

            string rawAccount = !string.IsNullOrEmpty(session.UserName)
                ? session.UserName
                : (session.DisplayName ?? "");
            string account = TruncateField(rawAccount, ActivityConstants.MaxAccountLength, "TAIKHOAN");
            string device = !string.IsNullOrEmpty(DefaultDevice) ? DefaultDevice : Environment.MachineName;
            string userId = session.UserId ?? "";

            return _repository.DeleteAll(deletedCount => new ActivityLogEntry
            {
                Time = DateTime.MinValue,
                Date = DateTime.MinValue,
                BillId = "",
                TableName = "",
                FunctionName = TruncateField(ActivityConstants.FunctionName, ActivityConstants.MaxFunctionLength, "CHUCNANG"),
                KindValue = (int)ActivityKind.Khac,
                Note = string.Format(CultureInfo.InvariantCulture, "{0}: {1} dòng", ActivityConstants.DeleteAllNotePrefix, deletedCount),
                Account = account,
                Device = device ?? "",
                ItemName = "",
                Quantity = 0m,
                UnitPrice = 0m,
                Amount = 0m,
                CreatedById = userId
            });
        }

        // ------------------------------------------------------------------ Luật thuần (dễ kiểm bằng selftest)

        /// <summary>Cắt chuỗi vượt quá độ dài cột (Q5: TAIKHOAN/CHUCNANG tối đa 36 ký tự, ghi cảnh báo vào log).</summary>
        public static string TruncateField(string value, int maxLength, string fieldName, out bool truncated)
        {
            string text = value ?? "";
            if (maxLength > 0 && text.Length > maxLength)
            {
                truncated = true;
                string cut = text.Substring(0, maxLength);
                Trace.TraceWarning("TLUUVET.{0} vượt quá {1} ký tự (gốc {2} ký tự), đã cắt ngắn còn '{3}'.",
                    fieldName, maxLength, text.Length, cut);
                return cut;
            }
            truncated = false;
            return text;
        }

        public static string TruncateField(string value, int maxLength, string fieldName)
        {
            bool ignored;
            return TruncateField(value, maxLength, fieldName, out ignored);
        }

        /// <summary>Nút Xóa lưu vết chỉ hiện khi là admin VÀ giữ Ctrl+Shift lúc mở màn (spec §3.4).</summary>
        public static bool CanShowDeleteButton(UserSession session, bool ctrlShiftHeld)
        {
            return session != null && session.IsAdmin && ctrlShiftHeld;
        }

        /// <summary>Mật khẩu xóa lưu vết: so chuỗi thô với "9876" (spec §3.4, Q1).</summary>
        public static bool IsDeletePasswordValid(string password)
        {
            return string.Equals(password, ActivityConstants.DeletePassword, StringComparison.Ordinal);
        }

        /// <summary>Lọc phía lưới phải theo chuỗi gõ ở ô "Lọc dữ liệu" trên 9 cột hiển thị (không phân biệt hoa/thường/dấu).</summary>
        public static bool MatchesFilter(ActivityLogEntry entry, string query)
        {
            if (entry == null)
                return false;
            string q = CatalogRepository.Fold(query ?? "").Trim();
            if (q.Length == 0)
                return true;

            string[] fields =
            {
                ActivityRiskRules.DisplayName(entry.RiskLevel),
                entry.Date.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture),
                entry.Time.ToString("HH:mm:ss", CultureInfo.InvariantCulture),
                entry.BillNumber ?? "",
                entry.Note ?? "",
                entry.Account ?? "",
                entry.Device ?? "",
                entry.TableName ?? "",
                entry.FunctionName ?? "",
                entry.KindDisplayName ?? ""
            };
            for (int i = 0; i < fields.Length; i++)
            {
                if (CatalogRepository.Fold(fields[i]).IndexOf(q, StringComparison.Ordinal) >= 0)
                    return true;
            }
            return false;
        }

        // ------------------------------------------------------------------ Nội bộ

        private static void ApplyRiskLevels(List<ActivityLogEntry> entries)
        {
            if (entries == null)
                return;
            for (int i = 0; i < entries.Count; i++)
            {
                ActivityLogEntry entry = entries[i];
                if (entry != null)
                    entry.RiskLevel = ActivityRiskRules.Classify(entry.KindValue, entry.FunctionName, entry.Note);
            }
        }

        private static bool IsEnabledFor(string databasePath)
        {
            if (string.Equals(databasePath, AppSession.DatabasePath, StringComparison.OrdinalIgnoreCase))
                return SystemConfig.KichHoatLuuVetHoatDong;
            return new ActivityLogRepository(databasePath).IsLoggingEnabled();
        }

        private string ResolveDefaultUserName()
        {
            if (!string.IsNullOrEmpty(_defaultUserName))
                return _defaultUserName;
            return CurrentUserName();
        }

        private string ResolveDefaultUserId()
        {
            if (!string.IsNullOrEmpty(_defaultUserId))
                return _defaultUserId;
            return AppSession.UserId ?? "";
        }

        private static string CurrentUserName()
        {
            if (AppSession.Current == null)
                return "";
            if (!string.IsNullOrEmpty(AppSession.Current.UserName))
                return AppSession.Current.UserName;
            return AppSession.Current.DisplayName ?? "";
        }

        private static List<ActivityLogEntry> BuildEntries(IEnumerable<ActivityLogRequest> requests,
            string defaultUserName, string defaultUserId, string defaultDevice = null)
        {
            var result = new List<ActivityLogEntry>();
            foreach (ActivityLogRequest req in requests)
            {
                if (req == null)
                    continue;
                string rawAccount = req.Account ?? defaultUserName ?? "";
                string rawFunc = req.FunctionName ?? "";
                string device = !string.IsNullOrEmpty(req.Device)
                    ? req.Device
                    : (!string.IsNullOrEmpty(defaultDevice) ? defaultDevice : Environment.MachineName);

                result.Add(new ActivityLogEntry
                {
                    Time = req.Time ?? DateTime.MinValue,
                    Date = req.Time.HasValue ? req.Time.Value.Date : DateTime.MinValue,
                    BillId = req.BillId ?? "",
                    TableName = req.TableName ?? "",
                    Note = req.Note ?? "",
                    Account = TruncateField(rawAccount, ActivityConstants.MaxAccountLength, "TAIKHOAN"),
                    Device = device ?? "",
                    FunctionName = TruncateField(rawFunc, ActivityConstants.MaxFunctionLength, "CHUCNANG"),
                    KindValue = (int)req.Kind,
                    ItemName = req.ItemName ?? "",
                    Quantity = req.Quantity,
                    UnitPrice = req.UnitPrice,
                    Amount = req.Amount,
                    CreatedById = req.UserId ?? defaultUserId ?? ""
                });
            }
            return result;
        }
    }
}
