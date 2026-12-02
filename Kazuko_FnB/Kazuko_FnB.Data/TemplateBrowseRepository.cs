using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Data
{
    /// <summary>
    /// Chỉ đọc: dựng cây thư mục mẫu in cho tab "Mẫu hóa đơn" (docs/specs/mau-hoa-don.md §3, §4).
    /// Thư mục = "Mẫu cơ bản" (mẫu không có SFORMID và STABLEDESCID), rồi theo SFORM.NAME (xếp theo SFORM.ID),
    /// rồi theo STABLEDESC.DESCRIPTION (xếp theo STABLEDESC.ID). Chỉ mẫu STATUS = 30; không đọc cột TEMPLATE; không ghi DB.
    /// </summary>
    public sealed class TemplateBrowseRepository
    {
        public const string BaseFolderName = "Mẫu cơ bản";
        private const int ActiveStatus = 30;
        private static readonly CultureInfo Vi = new CultureInfo("vi-VN");

        private readonly string _databasePath;

        public TemplateBrowseRepository(string databasePath)
        {
            _databasePath = databasePath;
        }

        public List<TemplateFolderRow> LoadFolders()
        {
            DataTable dt = DbHelper.Read(_databasePath, conn => DbHelper.Table(conn, null,
                "SELECT t.ID, t.NAME, f.ID AS FID, f.NAME AS FNAME, d.ID AS DID, d.DESCRIPTION AS DDESC " +
                "FROM STEMPLATE t " +
                "LEFT JOIN SFORM f ON f.ID = t.SFORMID " +
                "LEFT JOIN STABLEDESC d ON d.ID = t.STABLEDESCID " +
                "WHERE t.STATUS = @S", "@S", ActiveStatus));

            var baseFolder = new TemplateFolderRow { Key = "base", Name = BaseFolderName, Templates = new List<TemplateRow>() };
            var forms = new Dictionary<string, TemplateFolderRow>(StringComparer.Ordinal);
            var tables = new Dictionary<string, TemplateFolderRow>(StringComparer.Ordinal);
            foreach (DataRow r in dt.Rows)
            {
                var row = new TemplateRow { Id = DbHelper.Str(r["ID"]), Name = (DbHelper.Str(r["NAME"]) ?? "").Trim() };
                string fid = DbHelper.Str(r["FID"]);
                string did = DbHelper.Str(r["DID"]);
                TemplateFolderRow target;
                if (!string.IsNullOrEmpty(fid))
                    target = GetOrAdd(forms, "f:" + fid, DbHelper.Str(r["FNAME"]));
                else if (!string.IsNullOrEmpty(did))
                    target = GetOrAdd(tables, "t:" + did, DbHelper.Str(r["DDESC"]));
                else
                    target = baseFolder;
                target.Templates.Add(row);
            }

            var result = new List<TemplateFolderRow>();
            if (baseFolder.Templates.Count > 0)
                result.Add(baseFolder);
            result.AddRange(SortedByKey(forms));
            result.AddRange(SortedByKey(tables));
            foreach (TemplateFolderRow f in result)
                f.Templates.Sort((a, b) => string.Compare(a.Name, b.Name, Vi, CompareOptions.IgnoreCase));
            return result;
        }

        private static TemplateFolderRow GetOrAdd(Dictionary<string, TemplateFolderRow> map, string key, string name)
        {
            TemplateFolderRow f;
            if (!map.TryGetValue(key, out f))
            {
                f = new TemplateFolderRow { Key = key, Name = (name ?? "").Trim(), Templates = new List<TemplateRow>() };
                map[key] = f;
            }
            return f;
        }

        private static List<TemplateFolderRow> SortedByKey(Dictionary<string, TemplateFolderRow> map)
        {
            var list = new List<TemplateFolderRow>(map.Values);
            list.Sort((a, b) => string.CompareOrdinal(a.Key.Substring(2), b.Key.Substring(2)));
            return list;
        }
    }
}
