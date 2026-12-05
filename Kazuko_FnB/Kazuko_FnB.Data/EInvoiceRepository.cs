using System;
using System.Collections.Generic;
using System.Data;
using FirebirdSql.Data.FirebirdClient;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Data
{
    /// <summary>Kết nối đã lưu kèm phần bí mật đã mã hóa (lớp Services giải mã).</summary>
    public sealed class EInvoiceConnectionRow
    {
        public EInvoiceConnection Connection { get; set; }
        public string ProtectedSecrets { get; set; }
    }

    /// <summary>
    /// Đọc/ghi file HĐĐT (<see cref="EInvoiceStore"/>): kết nối, hóa đơn, nhật ký.
    /// Không đọc hay ghi DATA.FDB. Bảng ghi ở docs/specs/hoa-don-dien-tu/nghiep-vu.md §1.
    /// </summary>
    public sealed partial class EInvoiceRepository
    {
        private const int FbUniqueViolation = 335544665;
        private const int FbNoDuplicate = 335544349;

        private readonly string _path;

        /// <param name="einvoicePath">Đường dẫn file HĐĐT đã tạo (<see cref="EInvoiceStore.EnsureCreated"/>).</param>
        public EInvoiceRepository(string einvoicePath)
        {
            if (string.IsNullOrWhiteSpace(einvoicePath))
                throw new ArgumentException("Thiếu đường dẫn file HĐĐT.", "einvoicePath");
            _path = einvoicePath;
        }

        public string FilePath
        {
            get { return _path; }
        }

        /// <summary>Lỗi trùng khóa UNIQUE (dòng khác đang giữ bill, hoặc trùng khóa chống trùng).</summary>
        public static bool IsUniqueViolation(Exception ex)
        {
            for (Exception e = ex; e != null; e = e.InnerException)
            {
                var fb = e as FbException;
                if (fb == null)
                    continue;
                if (fb.ErrorCode == FbUniqueViolation || fb.ErrorCode == FbNoDuplicate)
                    return true;
                foreach (FbError err in fb.Errors)
                {
                    if (err.Number == FbUniqueViolation || err.Number == FbNoDuplicate)
                        return true;
                }
            }
            return false;
        }

        // ------------------------------------------------------------------ Kết nối

        public List<EInvoiceConnectionRow> LoadConnections()
        {
            return DbHelper.Read(_path, conn =>
            {
                DataTable dt = DbHelper.Table(conn, null,
                    "SELECT ID, DCUAHANGID, NHACUNGCAP, MOITRUONG, CAUHINH, BIMAT, KYHIEUID, KYHIEU, MAUSO, " +
                    "THUESUAT, DANGDUNG, NGUOISUA, GIOSUA FROM HDDT_KETNOI");
                var list = new List<EInvoiceConnectionRow>();
                foreach (DataRow r in dt.Rows)
                {
                    var c = new EInvoiceConnection
                    {
                        Id = DbHelper.Str(r["ID"]),
                        StoreId = DbHelper.Str(r["DCUAHANGID"]) ?? "",
                        ProviderCode = DbHelper.Str(r["NHACUNGCAP"]) ?? "",
                        Environment = DbHelper.Int(r["MOITRUONG"]) == (int)EInvoiceEnvironment.Production
                            ? EInvoiceEnvironment.Production : EInvoiceEnvironment.Test,
                        SymbolId = DbHelper.Str(r["KYHIEUID"]),
                        Symbol = DbHelper.Str(r["KYHIEU"]),
                        TemplateCode = DbHelper.Str(r["MAUSO"]),
                        DefaultTaxCode = DbHelper.Str(r["THUESUAT"]) ?? "8",
                        IsActive = DbHelper.Int(r["DANGDUNG"]) == 1,
                        ModifiedBy = DbHelper.Str(r["NGUOISUA"]),
                        ModifiedAt = r["GIOSUA"] is DBNull ? (DateTime?)null : Convert.ToDateTime(r["GIOSUA"])
                    };
                    foreach (KeyValuePair<string, string> kv in EInvoiceSettingsCodec.Decode(DbHelper.Str(r["CAUHINH"])))
                        c.Settings[kv.Key] = kv.Value;
                    list.Add(new EInvoiceConnectionRow { Connection = c, ProtectedSecrets = DbHelper.Str(r["BIMAT"]) });
                }
                return list;
            });
        }

        /// <summary>Thêm hoặc sửa kết nối của cửa hàng (một dòng mỗi DCUAHANGID). publicSettings không chứa ô bí mật.</summary>
        public void SaveConnection(EInvoiceConnection c, string publicSettings, string protectedSecrets)
        {
            DbHelper.InTransaction(_path, (conn, tx) =>
            {
                string storeId = c.StoreId ?? "";
                object existing = DbHelper.Scalar(conn, tx, "SELECT ID FROM HDDT_KETNOI WHERE DCUAHANGID = @S", "@S", storeId);
                string id = DbHelper.Str(existing);
                object[] args =
                {
                    "@S", storeId,
                    "@P", c.ProviderCode ?? "",
                    "@M", (int)c.Environment,
                    "@C", publicSettings ?? "",
                    "@B", protectedSecrets ?? "",
                    "@KI", c.SymbolId,
                    "@K", c.Symbol,
                    "@MS", c.TemplateCode,
                    "@T", c.DefaultTaxCode,
                    "@D", c.IsActive ? 1 : 0,
                    "@U", Cut(c.ModifiedBy, 100),
                    "@G", DbHelper.Now(),
                    "@I", id ?? DbHelper.NewId()
                };
                if (id == null)
                {
                    DbHelper.Exec(conn, tx,
                        "INSERT INTO HDDT_KETNOI (ID, DCUAHANGID, NHACUNGCAP, MOITRUONG, CAUHINH, BIMAT, KYHIEUID, KYHIEU, " +
                        "MAUSO, THUESUAT, DANGDUNG, NGUOISUA, GIOSUA) VALUES (@I, @S, @P, @M, @C, @B, @KI, @K, @MS, @T, @D, @U, @G)",
                        args);
                }
                else
                {
                    DbHelper.Exec(conn, tx,
                        "UPDATE HDDT_KETNOI SET NHACUNGCAP = @P, MOITRUONG = @M, CAUHINH = @C, BIMAT = @B, KYHIEUID = @KI, " +
                        "KYHIEU = @K, MAUSO = @MS, THUESUAT = @T, DANGDUNG = @D, NGUOISUA = @U, GIOSUA = @G " +
                        "WHERE ID = @I AND DCUAHANGID = @S",
                        args);
                }
                c.Id = DbHelper.Str(args[args.Length - 1]);
            });
        }

        // ------------------------------------------------------------------ Nhật ký

        public void AddLog(EInvoiceLogEntry e)
        {
            DbHelper.InTransaction(_path, (conn, tx) => DbHelper.Exec(conn, tx,
                "INSERT INTO HDDT_NHATKY (ID, HDDT_HOADONID, THOIGIAN, THAOTAC, MAHTTP, KETQUA, THONGBAO) " +
                "VALUES (@I, @H, @T, @O, @C, @R, @M)",
                "@I", DbHelper.NewId(),
                "@H", e.RecordId,
                "@T", DbHelper.Now(),
                "@O", Cut(e.Operation, 50),
                "@C", e.HttpStatus,
                "@R", Cut(e.Result, 50),
                "@M", Cut(e.Message, 1000)));
        }

        public List<EInvoiceLogEntry> LoadLogs(string recordId)
        {
            return DbHelper.Read(_path, conn =>
            {
                DataTable dt = DbHelper.Table(conn, null,
                    "SELECT ID, HDDT_HOADONID, THOIGIAN, THAOTAC, MAHTTP, KETQUA, THONGBAO FROM HDDT_NHATKY " +
                    "WHERE HDDT_HOADONID = @H ORDER BY THOIGIAN, ID", "@H", recordId);
                var list = new List<EInvoiceLogEntry>();
                foreach (DataRow r in dt.Rows)
                {
                    list.Add(new EInvoiceLogEntry
                    {
                        Id = DbHelper.Str(r["ID"]),
                        RecordId = DbHelper.Str(r["HDDT_HOADONID"]),
                        Time = Convert.ToDateTime(r["THOIGIAN"]),
                        Operation = DbHelper.Str(r["THAOTAC"]),
                        HttpStatus = DbHelper.Int(r["MAHTTP"]),
                        Result = DbHelper.Str(r["KETQUA"]),
                        Message = DbHelper.Str(r["THONGBAO"])
                    });
                }
                return list;
            });
        }

        // ------------------------------------------------------------------ Quyền theo nhóm (sửa đổi 1, nghiep-vu §7)

        /// <summary>Các nhóm người dùng (SGROUPUSER.ID) được thao tác HĐĐT.</summary>
        public List<string> LoadAllowedGroups()
        {
            return DbHelper.Read(_path, conn =>
            {
                var list = new List<string>();
                foreach (DataRow r in DbHelper.Table(conn, null, "SELECT SGROUPUSERID FROM HDDT_QUYEN").Rows)
                    list.Add(DbHelper.Str(r[0]));
                return list;
            });
        }

        /// <summary>Ghi đè danh sách nhóm được thao tác HĐĐT.</summary>
        public void SaveAllowedGroups(IEnumerable<string> groupIds, string user)
        {
            DbHelper.InTransaction(_path, (conn, tx) =>
            {
                DbHelper.Exec(conn, tx, "DELETE FROM HDDT_QUYEN");
                foreach (string id in groupIds)
                {
                    DbHelper.Exec(conn, tx, "INSERT INTO HDDT_QUYEN (SGROUPUSERID, NGUOISUA, GIOSUA) VALUES (@G, @U, @T)",
                        "@G", id, "@U", Cut(user, 100), "@T", DbHelper.Now());
                }
            });
        }

        internal static string Cut(string s, int max)
        {
            if (s == null)
                return null;
            return s.Length <= max ? s : s.Substring(0, max);
        }
    }
}
