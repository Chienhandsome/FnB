using System;
using System.Collections.Generic;
using FirebirdSql.Data.FirebirdClient;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Data
{
    /// <summary>
    /// Đọc người dùng / quyền / cửa hàng. Chỉ đọc, không ghi DB.
    /// SQL giữ đúng logic app gốc (No1Lib.Sys: đăng nhập theo USERNAME).
    /// </summary>
    public sealed class UserRepository
    {
        private readonly string _databasePath;

        public UserRepository(string databasePath)
        {
            _databasePath = databasePath;
        }

        public List<UserRecord> FindByUserName(string userName)
        {
            return DbHelper.Guard(() => FindByUserNameCore(userName));
        }

        private List<UserRecord> FindByUserNameCore(string userName)
        {
            var list = new List<UserRecord>();
            using (var conn = KazukoConnection.Open(_databasePath))
            using (var cmd = conn.CreateCommand())
            {
                cmd.CommandText =
                    "SELECT ID, \"PASSWORD\", ISADMIN, NAME, USERNAME, SGROUPUSERID " +
                    "FROM SUSER WHERE USERNAME = @Name";
                cmd.Parameters.Add("@Name", FbDbType.VarChar).Value = userName;
                using (var r = cmd.ExecuteReader())
                {
                    while (r.Read())
                    {
                        list.Add(new UserRecord
                        {
                            Id = AsString(r[0]),
                            Password = AsString(r[1]),
                            IsAdmin = !(r[2] is DBNull) && Convert.ToInt32(r[2]) == 1,
                            Name = AsString(r[3]),
                            UserName = AsString(r[4]),
                            GroupId = AsString(r[5])
                        });
                    }
                }
            }
            return list;
        }

        /// <summary>
        /// Cờ quyền (SGROUPROLE.MODE) của người dùng với một chức năng (SFUNCTION.ID).
        /// Không có dòng nào = 0 (Locked), giống app gốc.
        /// </summary>
        public int GetFunctionMode(string userId, string functionId)
        {
            return DbHelper.Guard(() => GetFunctionModeCore(userId, functionId));
        }

        private int GetFunctionModeCore(string userId, string functionId)
        {
            using (var conn = KazukoConnection.Open(_databasePath))
            using (var cmd = conn.CreateCommand())
            {
                cmd.CommandText =
                    "SELECT MAX(COALESCE(R.MODE, 0)) FROM SUSER U " +
                    "INNER JOIN SGROUPROLE R ON U.SGROUPUSERID = R.SGROUPUSERID " +
                    "WHERE U.ID = @UserId AND R.SFUNCTIONID = @FunctionId";
                cmd.Parameters.Add("@UserId", FbDbType.VarChar).Value = userId;
                cmd.Parameters.Add("@FunctionId", FbDbType.VarChar).Value = functionId;
                object v = cmd.ExecuteScalar();
                return v == null || v is DBNull ? 0 : Convert.ToInt32(v);
            }
        }

        /// <summary>Nạp toàn bộ quyền chức năng của người dùng trong một truy vấn. Admin không cần truy vấn.</summary>
        public FunctionPermissions GetFunctionPermissions(string userId, bool isAdmin)
        {
            return DbHelper.Guard(() => GetFunctionPermissionsCore(userId, isAdmin));
        }

        private FunctionPermissions GetFunctionPermissionsCore(string userId, bool isAdmin)
        {
            var perms = new FunctionPermissions(isAdmin);
            if (isAdmin)
                return perms;
            using (var conn = KazukoConnection.Open(_databasePath))
            {
                using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText =
                        "SELECT F.ID, F.NAME, MAX(COALESCE(R.MODE, 0)) " +
                        "FROM SUSER U " +
                        "INNER JOIN SGROUPROLE R ON U.SGROUPUSERID = R.SGROUPUSERID " +
                        "INNER JOIN SFUNCTION F ON F.ID = R.SFUNCTIONID " +
                        "WHERE U.ID = @UserId GROUP BY F.ID, F.NAME";
                    cmd.Parameters.Add("@UserId", FbDbType.VarChar).Value = userId;
                    using (var r = cmd.ExecuteReader())
                    {
                        while (r.Read())
                            perms.Add(AsString(r[0]), AsString(r[1]), r[2] is DBNull ? 0 : Convert.ToInt32(r[2]));
                    }
                }
                perms.MarkReportPermissionsLoaded();
                using (var rcmd = conn.CreateCommand())
                {
                    rcmd.CommandText =
                        "SELECT DISTINCT R.SREPORTID " +
                        "FROM SUSER U " +
                        "INNER JOIN SREPORTROLE R ON U.SGROUPUSERID = R.SGROUPUSERID " +
                        "WHERE U.ID = @UserId AND COALESCE(R.MODE, 0) = @AllowedMode";
                    rcmd.Parameters.Add("@UserId", FbDbType.VarChar).Value = userId;
                    rcmd.Parameters.Add("@AllowedMode", FbDbType.Integer).Value = ReportMenuConstants.ReportRoleAllowedMode;
                    using (var r = rcmd.ExecuteReader())
                    {
                        while (r.Read())
                        {
                            string rid = AsString(r[0]);
                            if (!string.IsNullOrEmpty(rid))
                                perms.AddReport(rid);
                        }
                    }
                }
            }
            return perms;
        }

        /// <summary>Tên nhóm người dùng (SGROUPUSER.NAME), null nếu không có.</summary>
        public string GetGroupName(string groupId)
        {
            return DbHelper.Guard(() => GetGroupNameCore(groupId));
        }

        private string GetGroupNameCore(string groupId)
        {
            if (string.IsNullOrEmpty(groupId))
                return null;
            using (var conn = KazukoConnection.Open(_databasePath))
            using (var cmd = conn.CreateCommand())
            {
                cmd.CommandText = "SELECT NAME FROM SGROUPUSER WHERE ID = @Id";
                cmd.Parameters.Add("@Id", FbDbType.VarChar).Value = groupId;
                object v = cmd.ExecuteScalar();
                return v == null || v is DBNull ? null : v.ToString();
            }
        }

        public List<StoreRecord> GetStores(string userId)
        {
            return DbHelper.Guard(() => GetStoresCore(userId));
        }

        private List<StoreRecord> GetStoresCore(string userId)
        {
            var list = new List<StoreRecord>();
            using (var conn = KazukoConnection.Open(_databasePath))
            using (var cmd = conn.CreateCommand())
            {
                cmd.CommandText =
                    "SELECT C.ID, C.NAME, C.DKHOHANGID FROM TNGUOIDUNGTHEOCUAHANG T " +
                    "INNER JOIN DCUAHANG C ON C.ID = T.DCUAHANGID " +
                    "WHERE T.SUSERID = @UserId ORDER BY C.NAME";
                cmd.Parameters.Add("@UserId", FbDbType.VarChar).Value = userId;
                using (var r = cmd.ExecuteReader())
                {
                    while (r.Read())
                        list.Add(new StoreRecord
                        {
                            Id = AsString(r[0]),
                            Name = AsString(r[1]),
                            DefaultWarehouseId = AsString(r[2])
                        });
                }
            }
            return list;
        }

        private static string AsString(object v)
        {
            return v == null || v is DBNull ? null : v.ToString();
        }
    }
}
