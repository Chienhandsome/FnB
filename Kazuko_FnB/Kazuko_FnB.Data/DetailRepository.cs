using System;
using System.Collections.Generic;
using System.Data;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml;
using FirebirdSql.Data.FirebirdClient;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Data
{
    /// <summary>
    /// Các tab liên quan dưới lưới (pane dưới), dựng theo đúng cơ chế app gốc (No1Lib.Sys
    /// No1TreeGrid.LoadReferences): mọi bảng có cột SCOLUMN.REFTABLEID trỏ tới bảng đang xem là một ứng viên;
    /// bảng có SFORM (FORMTYPE = 0) thì mỗi form một tab (tên form, LOAI), không thì một tab tên
    /// STABLEDESC.DESCRIPTION. Bảng con của một bảng KHÁC thì lưới hiện bảng cha (lọc bằng EXISTS trên bảng con).
    /// Cột, dòng đều dựng từ siêu dữ liệu: xem DetailRepository.Columns.cs và DetailRepository.Rows.cs.
    /// </summary>
    public sealed partial class DetailRepository
    {
        private const int ActiveStatus = 30;
        private const int TableTypeLink = 1;
        private const int TableTypeDetail = 4;
        private const int FormTypeRecord = 0;
        private const int FormTypeManager = 1;
        private const int InChunkSize = 200;
        private const int PairChunkSize = 50;
        private static readonly Regex Identifier = new Regex("^[A-Z][A-Z0-9_]*$", RegexOptions.Compiled);

        private readonly string _databasePath;
        private readonly DetailAccess _access;

        public DetailRepository(string databasePath) : this(databasePath, null)
        {
        }

        public DetailRepository(string databasePath, DetailAccess access)
        {
            _databasePath = databasePath;
            _access = access ?? DetailAccess.Full();
        }

        /// <summary>Tab của màn danh mục (cấu hình ẩn tab ở STABLEDESC).</summary>
        public List<DetailTab> LoadTabs(string masterTable)
        {
            return LoadTabs(masterTable, -1);
        }

        /// <summary>
        /// Tab của một màn. <paramref name="managerLoai"/> &gt;= 0: màn quản lý phiếu, cấu hình ẩn tab, tên tab và cột
        /// lấy ở form quản lý (SFORM.FORMTYPE = 1) của bảng đó với đúng LOAI.
        /// Đọc siêu dữ liệu theo lô trên cùng một kết nối; không nhớ đệm giữa các lần gọi.
        /// </summary>
        public List<DetailTab> LoadTabs(string masterTable, int managerLoai)
        {
            return DbHelper.Read(_databasePath, conn =>
            {
                var tabs = new List<DetailTab>();
                string masterId;
                TabConfig config = LoadMasterAndConfig(conn, masterTable, managerLoai, out masterId);
                if (string.IsNullOrEmpty(masterId))
                    return tabs;

                List<string> gridTableIds;
                List<TabSource> sources = LoadSources(conn, masterId, out gridTableIds);
                if (sources.Count == 0)
                    return tabs;

                Dictionary<string, List<RecordFormInfo>> recordForms = LoadRecordForms(conn, gridTableIds);
                var candidates = new List<CandidateTab>();
                var managerPairs = new List<TableLoaiKey>();
                var seenPairs = new HashSet<string>(StringComparer.Ordinal);
                foreach (TabSource source in sources)
                {
                    List<RecordFormInfo> forms;
                    if (!recordForms.TryGetValue(source.GridTableId, out forms) || forms.Count == 0)
                    {
                        AddCandidate(candidates, config, source, config.Caption(source.RefTableId) ?? source.Description,
                            -1, managerPairs, seenPairs);
                        continue;
                    }
                    foreach (RecordFormInfo f in forms)
                        AddCandidate(candidates, config, source, f.Name ?? source.Description, f.Loai,
                            managerPairs, seenPairs);
                }
                if (candidates.Count == 0)
                    return tabs;

                Dictionary<string, List<LayoutRow>> managerLayouts;
                Dictionary<string, string> managerFunctions;
                LoadManagerForms(conn, managerPairs, out managerLayouts, out managerFunctions);

                var visible = new List<CandidateTab>();
                foreach (CandidateTab c in candidates)
                    if (CanViewCandidate(c, managerFunctions))
                        visible.Add(c);
                if (visible.Count == 0)
                    return tabs;

                BatchColumnMeta batchMeta = LoadBatchColumnMeta(conn, visible);
                foreach (CandidateTab c in visible)
                {
                    List<DetailColumn> columns = BuildColumns(config, c.Source, c.Loai, managerLoai,
                        managerLayouts, batchMeta);
                    if (columns.Count == 0)
                        continue;
                    tabs.Add(new DetailTab
                    {
                        Title = c.Title,
                        TableName = c.Source.GridTable,
                        TableId = c.Source.RefTableId,
                        LinkTable = c.Source.LinkTable,
                        KeyColumn = c.Source.Keys[0],
                        ExtraKeyColumns = c.Source.Keys.GetRange(1, c.Source.Keys.Count - 1),
                        Loai = c.Loai,
                        Columns = columns
                    });
                }
                return tabs;
            });
        }

        private sealed class TabSource
        {
            public string RefTableId;
            public string GridTableId;
            public string GridTable;
            public string LinkTable;
            public string Description;
            public string TableFunctionName;
            public List<string> Keys;
        }

        private sealed class RecordFormInfo
        {
            public string Name;
            public int Loai;
        }

        private sealed class CandidateTab
        {
            public TabSource Source;
            public string Title;
            public int Loai;
        }

        private sealed class TableLoaiKey
        {
            public string TableId;
            public int Loai;
        }

        private static List<TabSource> LoadSources(FbConnection conn, string masterId, out List<string> gridTableIds)
        {
            DataTable refs = DbHelper.Table(conn, null,
                "SELECT D.TABLETYPE, C.NAME AS COLNAME, D.MASTERTABLEID, D.ID, D.NAME, D.DESCRIPTION, " +
                "P.ID AS PARENTID, P.NAME AS PARENTNAME, P.DESCRIPTION AS PARENTDESC, " +
                "DF.NAME AS DFUNC, PF.NAME AS PFUNC " +
                "FROM SCOLUMN C INNER JOIN STABLEDESC D ON D.ID = C.STABLEDESCID " +
                "LEFT JOIN STABLEDESC P ON P.ID = D.MASTERTABLEID " +
                "LEFT JOIN SFUNCTION DF ON DF.ID = D.SFUNCTIONID " +
                "LEFT JOIN SFUNCTION PF ON PF.ID = P.SFUNCTIONID " +
                "WHERE C.REFTABLEID = @M ORDER BY D.DESCRIPTION", "@M", masterId);

            var keys = new Dictionary<string, List<string>>(StringComparer.Ordinal);
            foreach (DataRow r in refs.Rows)
            {
                string id = DbHelper.Str(r["ID"]);
                if (string.IsNullOrEmpty(id))
                    continue;
                List<string> list;
                if (!keys.TryGetValue(id, out list))
                    keys[id] = list = new List<string>();
                list.Add(Upper(DbHelper.Str(r["COLNAME"])));
            }

            var sources = new List<TabSource>();
            gridTableIds = new List<string>();
            var seenGridIds = new HashSet<string>(StringComparer.Ordinal);
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (DataRow r in refs.Rows)
            {
                string id = DbHelper.Str(r["ID"]);
                if (string.IsNullOrEmpty(id) || !seen.Add(id))
                    continue; // mỗi bảng một lần (app gốc cũng loại trùng theo STABLEDESC.ID)
                int type = DbHelper.Int(r["TABLETYPE"]);
                if (type == TableTypeLink)
                    continue;

                var source = new TabSource
                {
                    RefTableId = id,
                    Keys = keys[id],
                    GridTableId = id,
                    GridTable = Upper(DbHelper.Str(r["NAME"])),
                    Description = DbHelper.Str(r["DESCRIPTION"]),
                    TableFunctionName = DbHelper.Str(r["DFUNC"])
                };
                string parentId = DbHelper.Str(r["MASTERTABLEID"]);
                if (type == TableTypeDetail && !string.IsNullOrEmpty(parentId) && parentId != masterId
                    && !string.IsNullOrEmpty(DbHelper.Str(r["PARENTID"])))
                {
                    source.LinkTable = source.GridTable;
                    source.GridTableId = parentId;
                    source.GridTable = Upper(DbHelper.Str(r["PARENTNAME"]));
                    source.Description = DbHelper.Str(r["PARENTDESC"]);
                    source.TableFunctionName = DbHelper.Str(r["PFUNC"]);
                }
                if (string.IsNullOrEmpty(source.Description))
                    source.Description = source.GridTable;

                sources.Add(source);
                if (!string.IsNullOrEmpty(source.GridTableId) && seenGridIds.Add(source.GridTableId))
                    gridTableIds.Add(source.GridTableId);
            }
            return sources;
        }

        private static Dictionary<string, List<RecordFormInfo>> LoadRecordForms(FbConnection conn,
            List<string> gridTableIds)
        {
            var map = new Dictionary<string, List<RecordFormInfo>>(StringComparer.Ordinal);
            for (int start = 0; start < gridTableIds.Count; start += InChunkSize)
            {
                int count = Math.Min(InChunkSize, gridTableIds.Count - start);
                var args = new List<object> { "@F", FormTypeRecord, "@S", ActiveStatus };
                string inClause = BuildInClause(gridTableIds, start, count, "@T", args);
                DataTable dt = DbHelper.Table(conn, null,
                    "SELECT STABLEDESCID, NAME, LOAI FROM SFORM " +
                    "WHERE STABLEDESCID IN (" + inClause + ") AND FORMTYPE = @F AND STATUS = @S " +
                    "ORDER BY STABLEDESCID, LOAI, NAME", args.ToArray());
                foreach (DataRow r in dt.Rows)
                {
                    string tid = DbHelper.Str(r["STABLEDESCID"]);
                    if (string.IsNullOrEmpty(tid))
                        continue;
                    List<RecordFormInfo> list;
                    if (!map.TryGetValue(tid, out list))
                        map[tid] = list = new List<RecordFormInfo>();
                    list.Add(new RecordFormInfo { Name = DbHelper.Str(r["NAME"]), Loai = DbHelper.Int(r["LOAI"]) });
                }
            }
            return map;
        }

        private static void AddCandidate(List<CandidateTab> candidates, TabConfig config, TabSource source,
            string title, int loai, List<TableLoaiKey> managerPairs, HashSet<string> seenPairs)
        {
            if (config.Hidden.Contains(source.RefTableId + "|" + loai))
                return;
            candidates.Add(new CandidateTab { Source = source, Title = title, Loai = loai });
            if (loai >= 0 && !string.IsNullOrEmpty(source.GridTableId)
                && seenPairs.Add(source.GridTableId + "|" + loai))
                managerPairs.Add(new TableLoaiKey { TableId = source.GridTableId, Loai = loai });
        }

        private static void LoadManagerForms(FbConnection conn, List<TableLoaiKey> pairs,
            out Dictionary<string, List<LayoutRow>> layouts, out Dictionary<string, string> functions)
        {
            layouts = new Dictionary<string, List<LayoutRow>>(StringComparer.Ordinal);
            functions = new Dictionary<string, string>(StringComparer.Ordinal);
            var seenLayout = new HashSet<string>(StringComparer.Ordinal);
            for (int start = 0; start < pairs.Count; start += PairChunkSize)
            {
                int count = Math.Min(PairChunkSize, pairs.Count - start);
                var args = new List<object> { "@F", FormTypeManager, "@S", ActiveStatus };
                var cond = new StringBuilder();
                for (int i = 0; i < count; i++)
                {
                    if (i > 0)
                        cond.Append(" OR ");
                    string tp = "@T" + i;
                    string lp = "@L" + i;
                    cond.Append("(M.STABLEDESCID = ").Append(tp).Append(" AND M.LOAI = ").Append(lp).Append(')');
                    args.Add(tp);
                    args.Add(pairs[start + i].TableId);
                    args.Add(lp);
                    args.Add(pairs[start + i].Loai);
                }
                DataTable dt = DbHelper.Table(conn, null,
                    "SELECT M.STABLEDESCID, M.LOAI, M.AELAYOUT, F.NAME AS FUNCTIONNAME " +
                    "FROM SFORM M LEFT JOIN SFUNCTION F ON F.ID = M.SFUNCTIONID " +
                    "WHERE M.FORMTYPE = @F AND M.STATUS = @S AND (" + cond + ")", args.ToArray());
                foreach (DataRow r in dt.Rows)
                {
                    string key = DbHelper.Str(r["STABLEDESCID"]) + "|" + DbHelper.Int(r["LOAI"]);
                    if (seenLayout.Add(key))
                    {
                        List<LayoutRow> rows = ExtractMainLayout(ParseBlobXml(r["AELAYOUT"]));
                        if (rows != null)
                            layouts[key] = rows;
                    }
                    string func = DbHelper.Str(r["FUNCTIONNAME"]);
                    if (!string.IsNullOrEmpty(func) && !functions.ContainsKey(key))
                        functions[key] = func;
                }
            }
        }

        /// <summary>Quyền Xem của tab: chức năng của form quản lý đúng LOAI, không có thì của bảng.</summary>
        private bool CanViewCandidate(CandidateTab c, Dictionary<string, string> managerFunctions)
        {
            if (_access.IsAdmin || _access.CanView == null)
                return true;
            string function = null;
            if (c.Loai >= 0)
                managerFunctions.TryGetValue(c.Source.GridTableId + "|" + c.Loai, out function);
            if (string.IsNullOrEmpty(function))
                function = c.Source.TableFunctionName;
            return string.IsNullOrEmpty(function) || _access.CanView(function);
        }

        private static string BuildInClause(List<string> values, int start, int count, string prefix, List<object> args)
        {
            var sb = new StringBuilder();
            for (int i = 0; i < count; i++)
            {
                if (i > 0)
                    sb.Append(", ");
                string p = prefix + i;
                sb.Append(p);
                args.Add(p);
                args.Add(values[start + i]);
            }
            return sb.ToString();
        }

        // ------------------------------------------------------------------ Cấu hình tab của màn

        private sealed class TabConfig
        {
            public readonly HashSet<string> Hidden = new HashSet<string>(StringComparer.Ordinal);
            public readonly Dictionary<string, string> Captions = new Dictionary<string, string>(StringComparer.Ordinal);
            public readonly Dictionary<string, List<LayoutRow>> Layouts = new Dictionary<string, List<LayoutRow>>(StringComparer.Ordinal);

            public string Caption(string tableId)
            {
                string c;
                return Captions.TryGetValue(tableId, out c) ? c : null;
            }
        }

        private static TabConfig LoadMasterAndConfig(FbConnection conn, string masterTable, int managerLoai,
            out string masterId)
        {
            var config = new TabConfig();
            if (managerLoai < 0)
            {
                DataTable master = DbHelper.Table(conn, null,
                    "SELECT FIRST 1 ID, REFCONFIG FROM STABLEDESC WHERE NAME = @N", "@N", masterTable);
                if (master.Rows.Count == 0)
                {
                    masterId = null;
                    return config;
                }
                masterId = DbHelper.Str(master.Rows[0]["ID"]);
                if (!string.IsNullOrEmpty(masterId))
                    LoadHidden(config, ParseBlobXml(master.Rows[0]["REFCONFIG"]));
                return config;
            }

            masterId = DbHelper.Str(DbHelper.Scalar(conn, null,
                "SELECT FIRST 1 ID FROM STABLEDESC WHERE NAME = @N", "@N", masterTable));
            if (string.IsNullOrEmpty(masterId))
                return config;

            DataTable cfg = DbHelper.Table(conn, null,
                "SELECT FIRST 1 REFCONFIG, AELAYOUT FROM SFORM " +
                "WHERE STABLEDESCID = @T AND FORMTYPE = @F AND LOAI = @L AND STATUS = @S",
                "@T", masterId, "@F", FormTypeManager, "@L", managerLoai, "@S", ActiveStatus);
            if (cfg.Rows.Count == 0)
                return config;
            LoadHidden(config, ParseBlobXml(cfg.Rows[0]["REFCONFIG"]));
            XmlDocument layout = ParseBlobXml(cfg.Rows[0]["AELAYOUT"]);
            if (layout == null)
                return config;
            foreach (XmlNode data in layout.SelectNodes("/DocumentElement/Data"))
            {
                string tableId = Text(data, "TABLEID");
                if (string.IsNullOrEmpty(tableId))
                    continue;
                string caption = Text(data, "CAPTION");
                if (!string.IsNullOrEmpty(caption))
                    config.Captions[tableId] = caption;
                List<LayoutRow> rows = ParseLayout(Text(data, "DATA"));
                if (rows.Count > 0)
                    config.Layouts[tableId] = rows;
            }
            return config;
        }

        /// <summary>REFCONFIG (XML: &lt;Data&gt;&lt;ID/&gt;&lt;LOAI/&gt;&lt;/Data&gt;…) → tập "idBảng|LOAI" bị ẩn.</summary>
        private static void LoadHidden(TabConfig config, XmlDocument doc)
        {
            if (doc == null)
                return;
            foreach (XmlNode data in doc.SelectNodes("//Data"))
            {
                string id = Text(data, "ID");
                int loai;
                if (!string.IsNullOrEmpty(id) && int.TryParse(Text(data, "LOAI"), out loai))
                    config.Hidden.Add(id + "|" + loai);
            }
        }

        private static XmlDocument ParseBlobXml(object blob)
        {
            if (blob == null || blob is DBNull)
                return null;
            var bytes = blob as byte[];
            string xml = bytes != null ? Encoding.UTF8.GetString(bytes) : blob as string;
            return ParseXml(xml);
        }

        private static XmlDocument ParseXml(string xml)
        {
            if (string.IsNullOrWhiteSpace(xml))
                return null;
            try
            {
                var doc = new XmlDocument();
                doc.LoadXml(xml.TrimStart('\uFEFF'));
                return doc;
            }
            catch (XmlException)
            {
                return null; // cấu hình hỏng: coi như không có.
            }
        }

        private static string Text(XmlNode node, string child)
        {
            XmlNode n = node.SelectSingleNode(child);
            return n == null ? null : n.InnerText.Trim();
        }

        private static string Upper(string s)
        {
            return string.IsNullOrWhiteSpace(s) ? null : s.Trim().ToUpperInvariant();
        }

        private static bool IsIdentifier(string name)
        {
            return name != null && Identifier.IsMatch(name);
        }
    }
}
