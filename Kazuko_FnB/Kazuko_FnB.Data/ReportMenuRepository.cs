using System;
using System.Collections.Generic;
using FirebirdSql.Data.FirebirdClient;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Data
{
    /// <summary>
    /// Đọc cây menu Báo cáo từ bảng SREPORT và quyền xem báo cáo từ SREPORTROLE (chỉ đọc, SQL tham số hóa).
    /// </summary>
    public sealed class ReportMenuRepository
    {
        private readonly string _databasePath;

        public ReportMenuRepository(string databasePath)
        {
            _databasePath = databasePath;
        }

        /// <summary>
        /// Nạp cây báo cáo đang hoạt động (STATUS = 30) từ SREPORT:
        /// - Nhóm gốc (PARENTID rỗng, ITEMTYPE = 1) sắp theo thứ tự cố định 8 nhóm của app gốc.
        /// - Nhóm con và mục lá giữ đúng tên NAME chữ hoa từ DB và thứ tự SORTORDER của DB.
        /// </summary>
        public List<ReportMenuNode> LoadTree()
        {
            return DbHelper.Guard(LoadTreeCore);
        }

        private List<ReportMenuNode> LoadTreeCore()
        {
            var byId = new Dictionary<string, ReportMenuNode>(StringComparer.OrdinalIgnoreCase);
            var ordered = new List<ReportMenuNode>();

            using (FbConnection conn = KazukoConnection.Open(_databasePath))
            using (FbCommand cmd = conn.CreateCommand())
            {
                cmd.CommandText =
                    "SELECT ID, NAME, PARENTID, SORTORDER, ITEMTYPE " +
                    "FROM SREPORT " +
                    "WHERE STATUS = @Status " +
                    "ORDER BY SORTORDER, NAME";
                cmd.Parameters.Add("@Status", FbDbType.Integer).Value = ReportMenuConstants.ActiveStatus;

                using (FbDataReader r = cmd.ExecuteReader())
                {
                    while (r.Read())
                    {
                        string id = Str(r[0]).Trim();
                        if (string.IsNullOrEmpty(id))
                            continue;
                        var node = new ReportMenuNode
                        {
                            Id = id,
                            Name = Str(r[1]).Trim(),
                            ParentId = Str(r[2]).Trim(),
                            SortOrder = Str(r[3]),
                            ItemType = Int(r[4])
                        };
                        byId[id] = node;
                        ordered.Add(node);
                    }
                }
            }

            var rootEntries = new List<RootEntry>();
            for (int i = 0; i < ordered.Count; i++)
            {
                ReportMenuNode node = ordered[i];
                if (string.IsNullOrEmpty(node.ParentId))
                {
                    if (node.ItemType == ReportMenuConstants.FolderItemType)
                        rootEntries.Add(new RootEntry(node, ReportMenuConstants.RootGroupRank(node.Name), i));
                    continue;
                }

                ReportMenuNode parent;
                if (byId.TryGetValue(node.ParentId, out parent)
                    && !string.Equals(parent.Id, node.Id, StringComparison.OrdinalIgnoreCase))
                {
                    parent.Children.Add(node);
                }
            }

            rootEntries.Sort(delegate (RootEntry a, RootEntry b)
            {
                int cmp = a.Rank.CompareTo(b.Rank);
                return cmp != 0 ? cmp : a.DbOrder.CompareTo(b.DbOrder);
            });

            var roots = new List<ReportMenuNode>(rootEntries.Count);
            for (int i = 0; i < rootEntries.Count; i++)
                roots.Add(rootEntries[i].Node);
            return roots;
        }

        /// <summary>
        /// Danh sách SREPORT.ID người dùng được phép xem theo SREPORTROLE (MODE = 30) của nhóm SUSER.SGROUPUSERID.
        /// </summary>
        public HashSet<string> LoadAllowedReportIdsForUser(string userId)
        {
            return DbHelper.Guard(() => LoadAllowedReportIdsForUserCore(userId));
        }

        private HashSet<string> LoadAllowedReportIdsForUserCore(string userId)
        {
            var allowed = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (string.IsNullOrEmpty(userId))
                return allowed;

            using (FbConnection conn = KazukoConnection.Open(_databasePath))
            using (FbCommand cmd = conn.CreateCommand())
            {
                cmd.CommandText =
                    "SELECT DISTINCT R.SREPORTID " +
                    "FROM SUSER U " +
                    "INNER JOIN SREPORTROLE R ON U.SGROUPUSERID = R.SGROUPUSERID " +
                    "WHERE U.ID = @UserId AND COALESCE(R.MODE, 0) = @AllowedMode";
                cmd.Parameters.Add("@UserId", FbDbType.VarChar).Value = userId;
                cmd.Parameters.Add("@AllowedMode", FbDbType.Integer).Value = ReportMenuConstants.ReportRoleAllowedMode;

                using (FbDataReader r = cmd.ExecuteReader())
                {
                    while (r.Read())
                    {
                        string rid = Str(r[0]).Trim();
                        if (!string.IsNullOrEmpty(rid))
                            allowed.Add(rid);
                    }
                }
            }
            return allowed;
        }

        /// <summary>ID các báo cáo "thường dùng" (SREPORT.THUONGDUNG = 30, đang hoạt động) cho tab Báo cáo.</summary>
        public HashSet<string> LoadFavoriteReportIds()
        {
            return DbHelper.Guard(LoadFavoriteReportIdsCore);
        }

        private HashSet<string> LoadFavoriteReportIdsCore()
        {
            var ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            using (FbConnection conn = KazukoConnection.Open(_databasePath))
            using (FbCommand cmd = conn.CreateCommand())
            {
                cmd.CommandText =
                    "SELECT ID FROM SREPORT " +
                    "WHERE STATUS = @Status AND COALESCE(THUONGDUNG, 0) = @Favorite";
                cmd.Parameters.Add("@Status", FbDbType.Integer).Value = ReportMenuConstants.ActiveStatus;
                cmd.Parameters.Add("@Favorite", FbDbType.Integer).Value = ReportMenuConstants.FavoriteFlag;
                using (FbDataReader r = cmd.ExecuteReader())
                {
                    while (r.Read())
                    {
                        string id = Str(r[0]).Trim();
                        if (id.Length > 0)
                            ids.Add(id);
                    }
                }
            }
            return ids;
        }

        private sealed class RootEntry
        {
            public readonly ReportMenuNode Node;
            public readonly int Rank;
            public readonly int DbOrder;

            public RootEntry(ReportMenuNode node, int rank, int dbOrder)
            {
                Node = node;
                Rank = rank;
                DbOrder = dbOrder;
            }
        }

        private static string Str(object v)
        {
            return v == null || v is DBNull ? "" : v.ToString();
        }

        private static int Int(object v)
        {
            if (v == null || v is DBNull)
                return 0;
            try
            {
                return Convert.ToInt32(v);
            }
            catch (FormatException)
            {
                return 0;
            }
        }
    }
}
