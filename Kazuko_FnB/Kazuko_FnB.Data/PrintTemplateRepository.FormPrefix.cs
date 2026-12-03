using System;
using System.Collections.Generic;
using System.Data;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Data
{
    /// <summary>
    /// Phần đọc mẫu in STEMPLATE theo tiền tố SFORMID (8 ký tự đầu hoặc GUID đầy đủ, STATUS = 30, có nội dung TEMPLATE).
    /// Bỏ qua các mẫu có TEMPLATE NULL hoặc rỗng (vd. mẫu A5 của Kiểm kê kho không có nội dung). Chỉ đọc, SQL tham số hóa.
    /// </summary>
    public sealed partial class PrintTemplateRepository
    {
        public List<PrintTemplateRecord> LoadTemplatesForFormPrefix(string formIdPrefix)
        {
            if (string.IsNullOrWhiteSpace(formIdPrefix))
                return new List<PrintTemplateRecord>();

            string prefix = formIdPrefix.Trim().ToLowerInvariant();
            return DbHelper.Read(_databasePath, conn =>
            {
                const string sql =
                    "SELECT ID, NAME, SFORMID, STABLEDESCID, TEMPLATE " +
                    "FROM STEMPLATE " +
                    "WHERE LOWER(SFORMID) STARTING WITH CAST(@FormPrefix AS VARCHAR(36)) " +
                    "AND STATUS = @Status AND TEMPLATE IS NOT NULL " +
                    "ORDER BY NAME";

                DataTable dt = DbHelper.Table(conn, null, sql,
                    "@FormPrefix", prefix,
                    "@Status", PrintConstants.ActiveStatus);

                List<PrintTemplateRecord> all = ReadTemplatesAndConfig(conn, dt);
                var nonEmpty = new List<PrintTemplateRecord>(all.Count);
                for (int i = 0; i < all.Count; i++)
                {
                    if (all[i] != null && !string.IsNullOrWhiteSpace(all[i].TemplateXml))
                        nonEmpty.Add(all[i]);
                }
                return nonEmpty;
            });
        }
    }
}
