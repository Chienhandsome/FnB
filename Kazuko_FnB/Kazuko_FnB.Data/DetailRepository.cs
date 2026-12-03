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
        /// </summary>
        public List<DetailTab> LoadTabs(string masterTable, int managerLoai)
        {
            return DbHelper.Read(_databasePath, conn =>
            {
                var tabs = new List<DetailTab>();
                string masterId = DbHelper.Str(DbHelper.Scalar(conn, null,
                    "SELECT ID FROM STABLEDESC WHERE NAME = @N", "@N", masterTable));
                if (string.IsNullOrEmpty(masterId))
                    return tabs;

                TabConfig config = LoadConfig(conn, masterId, managerLoai);
                DataTable refs = DbHelper.Table(conn, null,
                    "SELECT D.TABLETYPE, C.NAME AS COLNAME, D.MASTERTABLEID, D.ID, D.NAME, D.DESCRIPTION " +
                    "FROM SCOLUMN C INNER JOIN STABLEDESC D ON D.ID = C.STABLEDESCID " +
                    "WHERE C.REFTABLEID = @M ORDER BY D.DESCRIPTION", "@M", masterId);

                var keys = new Dictionary<string, List<string>>(StringComparer.Ordinal);
                foreach (DataRow r in refs.Rows)
                {
                    string id = DbHelper.Str(r["ID"]);
                    List<string> list;
                    if (!keys.TryGetValue(id, out list))
                        keys[id] = list = new List<string>();
                    list.Add(Upper(DbHelper.Str(r["COLNAME"])));
                }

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
                        Description = DbHelper.Str(r["DESCRIPTION"])
                    };
                    string parentId = DbHelper.Str(r["MASTERTABLEID"]);
                    if (type == TableTypeDetail && !string.IsNullOrEmpty(parentId) && parentId != masterId)
                    {
                        DataTable parent = DbHelper.Table(conn, null,
                            "SELECT NAME, DESCRIPTION FROM STABLEDESC WHERE ID = @I", "@I", parentId);
                        if (parent.Rows.Count > 0)
                        {
                            source.LinkTable = source.GridTable;
                            source.GridTableId = parentId;
                            source.GridTable = Upper(DbHelper.Str(parent.Rows[0]["NAME"]));
                            source.Description = DbHelper.Str(parent.Rows[0]["DESCRIPTION"]);
                        }
                    }
                    if (string.IsNullOrEmpty(source.Description))
                        source.Description = source.GridTable;

                    DataTable forms = DbHelper.Table(conn, null,
                        "SELECT NAME, LOAI FROM SFORM WHERE STABLEDESCID = @T AND FORMTYPE = @F AND STATUS = @S ORDER BY LOAI, NAME",
                        "@T", source.GridTableId, "@F", FormTypeRecord, "@S", ActiveStatus);
                    if (forms.Rows.Count == 0)
                    {
                        AddTab(conn, tabs, config, source, config.Caption(id) ?? source.Description, -1, managerLoai);
                        continue;
                    }
                    foreach (DataRow f in forms.Rows)
                        AddTab(conn, tabs, config, source, DbHelper.Str(f["NAME"]) ?? source.Description,
                            DbHelper.Int(f["LOAI"]), managerLoai);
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
            public List<string> Keys;
        }

        private void AddTab(FbConnection conn, List<DetailTab> tabs, TabConfig config, TabSource source, string title,
            int loai, int managerLoai)
        {
            if (config.Hidden.Contains(source.RefTableId + "|" + loai))
                return;
            if (!CanViewTable(conn, source.GridTableId, loai))
                return;
            List<DetailColumn> columns = BuildColumns(conn, config, source, loai, managerLoai);
            if (columns.Count == 0)
                return;
            tabs.Add(new DetailTab
            {
                Title = title,
                TableName = source.GridTable,
                TableId = source.RefTableId,
                LinkTable = source.LinkTable,
                KeyColumn = source.Keys[0],
                ExtraKeyColumns = source.Keys.GetRange(1, source.Keys.Count - 1),
                Loai = loai,
                Columns = columns
            });
        }

        /// <summary>Quyền Xem của tab: chức năng của form quản lý đúng LOAI, không có thì của bảng.</summary>
        private bool CanViewTable(FbConnection conn, string tableId, int loai)
        {
            if (_access.IsAdmin || _access.CanView == null)
                return true;
            string function = null;
            if (loai >= 0)
                function = DbHelper.Str(DbHelper.Scalar(conn, null,
                    "SELECT FIRST 1 F.NAME FROM SFORM M INNER JOIN SFUNCTION F ON F.ID = M.SFUNCTIONID " +
                    "WHERE M.STABLEDESCID = @T AND M.FORMTYPE = @F AND M.LOAI = @L AND M.STATUS = @S",
                    "@T", tableId, "@F", FormTypeManager, "@L", loai, "@S", ActiveStatus));
            if (string.IsNullOrEmpty(function))
                function = DbHelper.Str(DbHelper.Scalar(conn, null,
                    "SELECT F.NAME FROM STABLEDESC D INNER JOIN SFUNCTION F ON F.ID = D.SFUNCTIONID WHERE D.ID = @T",
                    "@T", tableId));
            return string.IsNullOrEmpty(function) || _access.CanView(function);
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

        private TabConfig LoadConfig(FbConnection conn, string masterId, int managerLoai)
        {
            var config = new TabConfig();
            if (managerLoai < 0)
            {
                LoadHidden(config, ReadXml(conn, "SELECT REFCONFIG FROM STABLEDESC WHERE ID = @T", "@T", masterId));
                return config;
            }
            string where = " FROM SFORM WHERE STABLEDESCID = @T AND FORMTYPE = @F AND LOAI = @L AND STATUS = @S";
            object[] args = { "@T", masterId, "@F", FormTypeManager, "@L", managerLoai, "@S", ActiveStatus };
            LoadHidden(config, ReadXml(conn, "SELECT FIRST 1 REFCONFIG" + where, args));
            XmlDocument layout = ReadXml(conn, "SELECT FIRST 1 AELAYOUT" + where, args);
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

        private static XmlDocument ReadXml(FbConnection conn, string sql, params object[] args)
        {
            object blob = DbHelper.Scalar(conn, null, sql, args);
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
                doc.LoadXml(xml.TrimStart('﻿'));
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
