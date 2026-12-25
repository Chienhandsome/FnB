using System;
using System.Collections.Generic;
using System.Data;
using FirebirdSql.Data.FirebirdClient;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Data
{
    /// <summary>
    /// Đọc/ghi mẫu số phiếu NOTEMPLATE (STABLEDESC/SFORM) và sinh số chứng từ theo thuật toán GenSoHoaDon
    /// (docs/specs/so-phieu.md B.1–B.3). Mọi hàm *In chạy trong giao dịch do nơi gọi quản lý.
    /// </summary>
    public sealed class DocumentNumberRepository
    {
        public const int ActiveStatus = 30;

        private readonly string _databasePath;

        public DocumentNumberRepository(string databasePath)
        {
            if (string.IsNullOrEmpty(databasePath))
                throw new ArgumentException("Chưa có đường dẫn cơ sở dữ liệu.", "databasePath");
            _databasePath = databasePath;
        }

        public void RunInTransaction(Action<FbConnection, FbTransaction> work)
        {
            DbHelper.InTransaction(_databasePath, work);
        }

        /// <summary>Đọc mẫu NOTEMPLATE của một chứng từ (thiếu dòng hoặc rỗng → trả mẫu mặc định B.3, không ném lỗi).</summary>
        public string LoadTemplate(DocumentNumberKind kind)
        {
            return DbHelper.Read(_databasePath, conn => LoadTemplateIn(conn, null, kind));
        }

        /// <summary>Đọc 11 dòng tab "Số phiếu" theo đúng thứ tự spec B.2.</summary>
        public List<NumberTemplateItem> LoadTabItems()
        {
            return DbHelper.Read(_databasePath, conn => LoadTabItemsIn(conn, null));
        }

        public static List<NumberTemplateItem> LoadTabItemsIn(FbConnection conn, FbTransaction tx)
        {
            IList<DocumentNumberEntry> entries = DocumentNumberCatalog.TabEntries;
            var list = new List<NumberTemplateItem>(entries.Count);
            foreach (DocumentNumberEntry e in entries)
            {
                list.Add(new NumberTemplateItem
                {
                    Kind = e.Kind,
                    Label = e.Label,
                    Template = LoadTemplateIn(conn, tx, e.Kind),
                    IsEditable = e.IsEditable
                });
            }
            return list;
        }

        /// <summary>Đọc mẫu NOTEMPLATE trong giao dịch hiện tại; thiếu dòng hoặc rỗng → dùng mẫu mặc định B.3.</summary>
        public static string LoadTemplateIn(FbConnection conn, FbTransaction tx, DocumentNumberKind kind)
        {
            DocumentNumberEntry entry = DocumentNumberCatalog.Get(kind);
            if (entry.Storage == DocumentNumberStorage.None || string.IsNullOrEmpty(entry.StorageKey))
                return entry.DefaultTemplate;

            string sql = entry.Storage == DocumentNumberStorage.TableDesc
                ? "SELECT FIRST 1 NOTEMPLATE FROM STABLEDESC WHERE NAME = @Name AND STATUS = @St"
                : "SELECT FIRST 1 NOTEMPLATE FROM SFORM WHERE NAME = @Name AND STATUS = @St";

            object raw = DbHelper.Scalar(conn, tx, sql, "@Name", entry.StorageKey, "@St", ActiveStatus);
            string template = DbHelper.Str(raw);
            return string.IsNullOrWhiteSpace(template) ? entry.DefaultTemplate : template;
        }

        /// <summary>
        /// Ghi mẫu NOTEMPLATE mới vào đúng dòng chứng từ trong MỘT giao dịch (cập nhật TIMEMODIFIED, USERMODIFIEDID).
        /// Mẫu không hợp lệ hoặc dài hơn 36 ký tự → ném InvalidOperationException, không ghi.
        /// </summary>
        public int SaveTemplate(DocumentNumberKind kind, string template, string userId)
        {
            ValidateForSave(kind, template);
            int affected = 0;
            DbHelper.InTransaction(_databasePath, (conn, tx) =>
            {
                affected = SaveTemplateIn(conn, tx, kind, template, userId);
            });
            return affected;
        }

        /// <summary>Ghi mẫu NOTEMPLATE trong giao dịch đã mở sẵn.</summary>
        public static int SaveTemplateIn(
            FbConnection conn,
            FbTransaction tx,
            DocumentNumberKind kind,
            string template,
            string userId)
        {
            DocumentNumberEntry entry = ValidateForSave(kind, template);
            DateTime now = DbHelper.Now();
            string actor = userId ?? "";
            if (actor.Length > 36)
                actor = actor.Substring(0, 36);

            string sql = entry.Storage == DocumentNumberStorage.TableDesc
                ? "UPDATE STABLEDESC SET NOTEMPLATE = @Tpl, TIMEMODIFIED = @Now, USERMODIFIEDID = @User WHERE NAME = @Name AND STATUS = @St"
                : "UPDATE SFORM SET NOTEMPLATE = @Tpl, TIMEMODIFIED = @Now, USERMODIFIEDID = @User WHERE NAME = @Name AND STATUS = @St";

            return DbHelper.Exec(conn, tx, sql,
                "@Tpl", template,
                "@Now", now,
                "@User", actor,
                "@Name", entry.StorageKey,
                "@St", ActiveStatus);
        }

        /// <summary>
        /// Sinh số chứng từ tiếp theo theo mẫu NOTEMPLATE đang lưu của <paramref name="kind"/> (hoặc mặc định B.3).
        /// Tên bảng/cột do repository truyền bằng hằng chuỗi nội bộ, không nhận từ người dùng.
        /// </summary>
        public static string GenerateNextIn(
            FbConnection conn,
            FbTransaction tx,
            DocumentNumberKind kind,
            string tableName,
            string numberColumn,
            string dateColumn,
            DateTime voucherDate,
            HashSet<string> reserved = null,
            string extraWhere = null,
            params object[] extraArgs)
        {
            string template = LoadTemplateIn(conn, tx, kind);
            return GenerateNextWithTemplateIn(
                conn, tx, template, tableName, numberColumn, dateColumn, voucherDate,
                reserved, extraWhere, extraArgs);
        }

        /// <summary>
        /// Sinh số chứng từ tiếp theo theo một chuỗi mẫu cho trước (thuật toán GenSoHoaDon, spec B.1):
        /// lọc CHAR_LENGTH = độ dài mẫu − 2, tiền tố (STARTING WITH), hậu tố, và năm/tháng/ngày của cột ngày theo token mẫu;
        /// số kế = MAX phần số khớp + 1; vượt 10^N − 1 → ném InvalidOperationException.
        /// </summary>
        public static string GenerateNextWithTemplateIn(
            FbConnection conn,
            FbTransaction tx,
            string template,
            string tableName,
            string numberColumn,
            string dateColumn,
            DateTime voucherDate,
            HashSet<string> reserved = null,
            string extraWhere = null,
            params object[] extraArgs)
        {
            ValidateIdentifier(tableName, "tableName");
            ValidateIdentifier(numberColumn, "numberColumn");
            ValidateIdentifier(dateColumn, "dateColumn");

            DateTime date = voucherDate == DateTime.MinValue ? ServerClock.Today : voucherDate.Date;
            DocumentNumberPattern pattern = DocumentNumber.Parse(template, date);

            var args = new List<object> { "@Len", pattern.ExpectedLength };
            var where = new List<string>
            {
                numberColumn + " IS NOT NULL",
                "CHAR_LENGTH(" + numberColumn + ") = @Len"
            };

            if (pattern.Prefix.Length > 0)
            {
                where.Add(numberColumn + " STARTING WITH @Prefix");
                args.Add("@Prefix");
                args.Add(pattern.Prefix);
            }
            if (pattern.HasYear)
            {
                where.Add("EXTRACT(YEAR FROM " + dateColumn + ") = @Yr");
                args.Add("@Yr");
                args.Add(date.Year);
            }
            if (pattern.HasMonth)
            {
                where.Add("EXTRACT(MONTH FROM " + dateColumn + ") = @Mo");
                args.Add("@Mo");
                args.Add(date.Month);
            }
            if (pattern.HasDay)
            {
                where.Add("EXTRACT(DAY FROM " + dateColumn + ") = @Dy");
                args.Add("@Dy");
                args.Add(date.Day);
            }
            if (!string.IsNullOrWhiteSpace(extraWhere))
            {
                where.Add("(" + extraWhere + ")");
                if (extraArgs != null)
                {
                    for (int i = 0; i < extraArgs.Length; i++)
                        args.Add(extraArgs[i]);
                }
            }

            string sql = "SELECT " + numberColumn + " FROM " + tableName +
                " WHERE " + string.Join(" AND ", where.ToArray());

            DataTable dt = DbHelper.Table(conn, tx, sql, args.ToArray());
            int maxSeq = 0;
            foreach (DataRow row in dt.Rows)
            {
                string existing = DbHelper.Str(row[0]);
                int seq = pattern.ExtractSequence(existing, true);
                if (seq > maxSeq)
                    maxSeq = seq;
            }

            if (reserved != null)
            {
                foreach (string res in reserved)
                {
                    int seq = pattern.ExtractSequence(res, true);
                    if (seq > maxSeq)
                        maxSeq = seq;
                }
            }

            int nextSeq = maxSeq + 1;
            while (true)
            {
                if (nextSeq > pattern.MaxSequence)
                    throw new InvalidOperationException(DocumentNumber.ExhaustedMessage(pattern.RawTemplate));
                string candidate = pattern.FormatSequence(nextSeq);
                if (reserved == null || !reserved.Contains(candidate))
                {
                    SuggestedNumbers.Remember(tx, tableName, pattern.RawTemplate, candidate);
                    return candidate;
                }
                nextSeq++;
            }
        }

        /// <summary>
        /// Số này do app gợi ý (không phải người dùng tự gõ): lúc lưu bị trùng vì máy khác lấy trước thì cấp số mới,
        /// không báo trùng (may-chu-may-con/nghiep-vu.md §2).
        /// </summary>
        public static bool WasSuggested(string tableName, string number)
        {
            return SuggestedNumbers.Contains(tableName, number);
        }

        private static DocumentNumberEntry ValidateForSave(DocumentNumberKind kind, string template)
        {
            DocumentNumberEntry entry = DocumentNumberCatalog.Get(kind);
            if (!entry.IsEditable || entry.Storage == DocumentNumberStorage.None || string.IsNullOrEmpty(entry.StorageKey))
                throw new InvalidOperationException("Chứng từ \"" + entry.Label + "\" chưa hỗ trợ cấu hình mẫu số phiếu.");
            DocumentNumberValidation v = DocumentNumber.Validate(template);
            if (!v.IsValid)
                throw new InvalidOperationException(v.ErrorMessage);
            return entry;
        }

        private static void ValidateIdentifier(string identifier, string paramName)
        {
            if (string.IsNullOrEmpty(identifier))
                throw new ArgumentException("Tên bảng/cột không được trống.", paramName);
            for (int i = 0; i < identifier.Length; i++)
            {
                char ch = identifier[i];
                bool ok = (ch >= 'A' && ch <= 'Z')
                    || (ch >= 'a' && ch <= 'z')
                    || (i > 0 && ch >= '0' && ch <= '9')
                    || ch == '_';
                if (!ok)
                    throw new ArgumentException("Tên bảng/cột không hợp lệ: " + identifier, paramName);
            }
        }
    }
}
