using System;
using System.Collections.Generic;
using System.Data;
using FirebirdSql.Data.FirebirdClient;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Data
{
    /// <summary>
    /// Đọc thông tin người dùng quản trị, đếm số bản ghi dự kiến xóa và thực thi xóa cứng 19 mục dữ liệu
    /// trong MỘT transaction theo spec docs/specs/xoa-du-lieu.md (§6, §7).
    /// SQL tham số hóa 100%; không đụng bảng danh mục (D*), hệ thống (S*) hay DBAN.
    /// </summary>
    public sealed class DataWipeRepository
    {
        private sealed class ChildSpec
        {
            public string Table { get; private set; }
            public string ForeignKey { get; private set; }

            public ChildSpec(string table, string foreignKey)
            {
                Table = table;
                ForeignKey = foreignKey;
            }
        }

        private sealed class TargetSpec
        {
            public DataWipeTarget Target { get; private set; }
            public string ParentTable { get; private set; }
            public string ExtraPredicateFormat { get; private set; }
            public bool AllowPayrollMonthFallback { get; private set; }
            public ChildSpec[] Children { get; private set; }

            public TargetSpec(
                DataWipeTarget target,
                string parentTable,
                string extraPredicateFormat,
                bool allowPayrollMonthFallback,
                params ChildSpec[] children)
            {
                Target = target;
                ParentTable = parentTable;
                ExtraPredicateFormat = extraPredicateFormat;
                AllowPayrollMonthFallback = allowPayrollMonthFallback;
                Children = children ?? new ChildSpec[0];
            }
        }

        private static readonly ChildSpec[] OrderChildren =
        {
            new ChildSpec("TDONHANGCHITIET", "TDONHANGID"),
            new ChildSpec("TDONHANGGIO", "TDONHANGID"),
            new ChildSpec("TINCHEBIEN", "TDONHANGID"),
            new ChildSpec("TCHITIETTHANHTOAN", "TDONHANGID")
        };

        private static readonly ChildSpec[] VoucherChildren =
        {
            new ChildSpec("TCHITIETTHANHTOAN", "TTHUCHIID")
        };

        private static readonly Dictionary<DataWipeTarget, TargetSpec> Specs = BuildSpecs();

        private readonly string _databasePath;

        public DataWipeRepository(string databasePath)
        {
            if (string.IsNullOrEmpty(databasePath))
                throw new ArgumentException("Chưa có đường dẫn cơ sở dữ liệu.", "databasePath");
            _databasePath = databasePath;
        }

        /// <summary>
        /// Đọc bản ghi SUSER của người đang đăng nhập (ưu tiên theo ID, dự phòng theo USERNAME giống LoginService).
        /// Trả null nếu không tìm thấy đúng 1 tài khoản.
        /// </summary>
        public UserRecord LoadCurrentUser(string userId, string userName)
        {
            return DbHelper.Read(_databasePath, conn =>
            {
                if (!string.IsNullOrEmpty(userId))
                {
                    DataTable dtById = DbHelper.Table(conn, null,
                        "SELECT ID, \"PASSWORD\", ISADMIN, NAME, USERNAME, SGROUPUSERID FROM SUSER WHERE ID = @Id",
                        "@Id", userId);
                    if (dtById.Rows.Count == 1)
                        return MapUser(dtById.Rows[0]);
                }

                if (!string.IsNullOrEmpty(userName))
                {
                    DataTable dtByName = DbHelper.Table(conn, null,
                        "SELECT ID, \"PASSWORD\", ISADMIN, NAME, USERNAME, SGROUPUSERID FROM SUSER WHERE USERNAME = @Name",
                        "@Name", userName);
                    if (dtByName.Rows.Count == 1)
                        return MapUser(dtByName.Rows[0]);
                }

                return null;
            });
        }

        /// <summary>Đếm số bản ghi cha và dòng con sẽ bị xóa cho từng mục đã chọn (chỉ đọc).</summary>
        public List<DataWipeItemCount> CountTargets(IList<DataWipeTarget> targets, DateTime? cutoffDate, bool deleteAll)
        {
            ValidateDateScope(cutoffDate, deleteAll);
            List<DataWipeTarget> ordered = DeduplicateOrdered(targets);

            return DbHelper.Read(_databasePath, conn =>
            {
                var colCache = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
                var results = new List<DataWipeItemCount>(ordered.Count);

                foreach (DataWipeTarget target in ordered)
                {
                    TargetSpec spec = Specs[target];
                    var item = new DataWipeItemCount
                    {
                        Target = target,
                        Label = DataWipeCatalog.LabelOf(target)
                    };

                    if (!HasColumnCached(conn, null, colCache, spec.ParentTable, "ID"))
                    {
                        results.Add(item);
                        continue;
                    }

                    object[] args;
                    string parentWhere = BuildParentWhere(conn, null, colCache, spec, "", cutoffDate, deleteAll, out args);
                    if (parentWhere == null)
                    {
                        results.Add(item);
                        continue;
                    }

                    item.ParentCount = DbHelper.Int(DbHelper.Scalar(conn, null,
                        "SELECT COUNT(*) FROM " + spec.ParentTable + " WHERE " + parentWhere,
                        args));

                    if (spec.Children.Length > 0)
                    {
                        object[] existsArgs;
                        string existsWhere = BuildParentWhere(conn, null, colCache, spec, "P.", cutoffDate, deleteAll, out existsArgs);
                        int childTotal = 0;
                        foreach (ChildSpec child in spec.Children)
                        {
                            if (!HasColumnCached(conn, null, colCache, child.Table, child.ForeignKey))
                                continue;
                            string childSql =
                                "SELECT COUNT(*) FROM " + child.Table + " C " +
                                "WHERE EXISTS (SELECT 1 FROM " + spec.ParentTable + " P " +
                                "WHERE P.ID = C." + child.ForeignKey + " AND " + existsWhere + ")";
                            childTotal += DbHelper.Int(DbHelper.Scalar(conn, null, childSql, existsArgs));
                        }
                        item.ChildCount = childTotal;
                    }

                    results.Add(item);
                }

                return results;
            });
        }

        /// <summary>
        /// Xóa toàn bộ mục đã chọn (con trước, cha sau) và ghi 1 dòng lưu vết sau khi xóa xong,
        /// tất cả trong MỘT giao dịch Firebird. Lỗi ở bất kỳ bước nào sẽ rollback toàn bộ.
        /// </summary>
        public List<DataWipeItemCount> ExecuteWipe(
            IList<DataWipeTarget> targets,
            DateTime? cutoffDate,
            bool deleteAll,
            Func<List<DataWipeItemCount>, ActivityLogEntry> auditEntryFactory)
        {
            ValidateDateScope(cutoffDate, deleteAll);
            List<DataWipeTarget> ordered = DeduplicateOrdered(targets);
            var results = new List<DataWipeItemCount>(ordered.Count);

            DbHelper.InTransaction(_databasePath, delegate(FbConnection conn, FbTransaction tx)
            {
                var colCache = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);

                foreach (DataWipeTarget target in ordered)
                {
                    TargetSpec spec = Specs[target];
                    var item = new DataWipeItemCount
                    {
                        Target = target,
                        Label = DataWipeCatalog.LabelOf(target)
                    };

                    if (!HasColumnCached(conn, tx, colCache, spec.ParentTable, "ID"))
                    {
                        results.Add(item);
                        continue;
                    }

                    object[] parentArgs;
                    string parentWhere = BuildParentWhere(conn, tx, colCache, spec, "", cutoffDate, deleteAll, out parentArgs);
                    if (parentWhere == null)
                    {
                        results.Add(item);
                        continue;
                    }

                    // Xóa dòng con trước khi xóa dòng cha (lọc theo điều kiện của cha, không theo ngày của con).
                    if (spec.Children.Length > 0)
                    {
                        object[] existsArgs;
                        string existsWhere = BuildParentWhere(conn, tx, colCache, spec, "P.", cutoffDate, deleteAll, out existsArgs);
                        int childDeleted = 0;
                        foreach (ChildSpec child in spec.Children)
                        {
                            if (!HasColumnCached(conn, tx, colCache, child.Table, child.ForeignKey))
                                continue;
                            string delChildSql =
                                "DELETE FROM " + child.Table + " " +
                                "WHERE EXISTS (SELECT 1 FROM " + spec.ParentTable + " P " +
                                "WHERE P.ID = " + child.Table + "." + child.ForeignKey + " AND " + existsWhere + ")";
                            childDeleted += DbHelper.Exec(conn, tx, delChildSql, existsArgs);
                        }
                        item.ChildCount = childDeleted;
                    }

                    string delParentSql = "DELETE FROM " + spec.ParentTable + " WHERE " + parentWhere;
                    item.ParentCount = DbHelper.Exec(conn, tx, delParentSql, parentArgs);
                    results.Add(item);
                }

                // Ghi lưu vết SAU khi đã xóa xong mọi bảng (kể cả TLUUVET) trong CÙNG giao dịch.
                if (auditEntryFactory != null)
                {
                    ActivityLogEntry auditEntry = auditEntryFactory(results);
                    if (auditEntry != null)
                        ActivityLogRepository.InsertBatch(conn, tx, new[] { auditEntry });
                }
            });

            return results;
        }

        private static string BuildParentWhere(
            FbConnection conn,
            FbTransaction tx,
            Dictionary<string, bool> colCache,
            TargetSpec spec,
            string aliasPrefix,
            DateTime? cutoffDate,
            bool deleteAll,
            out object[] args)
        {
            var clauses = new List<string>(2);
            var argList = new List<object>(4);

            if (!string.IsNullOrEmpty(spec.ExtraPredicateFormat))
                clauses.Add(string.Format(spec.ExtraPredicateFormat, aliasPrefix));

            if (!deleteAll)
            {
                DateTime cutoff = cutoffDate.Value.Date;
                bool hasNgay = HasColumnCached(conn, tx, colCache, spec.ParentTable, "NGAY");
                bool hasPayrollPeriod = spec.AllowPayrollMonthFallback
                    && HasColumnCached(conn, tx, colCache, spec.ParentTable, "NAM")
                    && HasColumnCached(conn, tx, colCache, spec.ParentTable, "THANG");

                string periodCond = hasPayrollPeriod
                    ? aliasPrefix + "NAM > 0 AND " + aliasPrefix + "THANG >= 1 AND " + aliasPrefix + "THANG <= 12 AND (" +
                      aliasPrefix + "NAM < @CutoffYear OR (" + aliasPrefix + "NAM = @CutoffYear AND " + aliasPrefix + "THANG < @CutoffMonth))"
                    : null;

                if (hasNgay && hasPayrollPeriod)
                {
                    clauses.Add("((" + aliasPrefix + "NGAY IS NOT NULL AND CAST(" + aliasPrefix + "NGAY AS DATE) < CAST(@CutoffDate AS DATE)) OR (" +
                        aliasPrefix + "NGAY IS NULL AND " + periodCond + "))");
                    argList.Add("@CutoffDate");
                    argList.Add(cutoff);
                    argList.Add("@CutoffYear");
                    argList.Add(cutoff.Year);
                    argList.Add("@CutoffMonth");
                    argList.Add(cutoff.Month);
                }
                else if (hasNgay)
                {
                    clauses.Add("(" + aliasPrefix + "NGAY IS NOT NULL AND CAST(" + aliasPrefix + "NGAY AS DATE) < CAST(@CutoffDate AS DATE))");
                    argList.Add("@CutoffDate");
                    argList.Add(cutoff);
                }
                else if (hasPayrollPeriod)
                {
                    clauses.Add("(" + periodCond + ")");
                    argList.Add("@CutoffYear");
                    argList.Add(cutoff.Year);
                    argList.Add("@CutoffMonth");
                    argList.Add(cutoff.Month);
                }
                else
                {
                    args = new object[0];
                    return null;
                }
            }

            args = argList.ToArray();
            return clauses.Count == 0 ? "1 = 1" : string.Join(" AND ", clauses.ToArray());
        }

        private static bool HasColumnCached(
            FbConnection conn,
            FbTransaction tx,
            Dictionary<string, bool> cache,
            string tableName,
            string columnName)
        {
            string key = tableName + "." + columnName;
            bool exists;
            if (cache.TryGetValue(key, out exists))
                return exists;
            exists = EmployeeRepository.ColumnExistsIn(conn, tx, tableName, columnName);
            cache[key] = exists;
            return exists;
        }

        private static void ValidateDateScope(DateTime? cutoffDate, bool deleteAll)
        {
            if (!deleteAll && !cutoffDate.HasValue)
                throw new ArgumentException("Chưa chọn ngày mốc xóa dữ liệu.", "cutoffDate");
        }

        private static List<DataWipeTarget> DeduplicateOrdered(IList<DataWipeTarget> targets)
        {
            var set = new HashSet<DataWipeTarget>();
            if (targets != null)
            {
                for (int i = 0; i < targets.Count; i++)
                    set.Add(targets[i]);
            }

            var ordered = new List<DataWipeTarget>(set.Count);
            for (int i = 0; i < DataWipeCatalog.OrderedTargets.Length; i++)
            {
                DataWipeTarget t = DataWipeCatalog.OrderedTargets[i].Target;
                if (set.Contains(t))
                    ordered.Add(t);
            }
            return ordered;
        }

        private static UserRecord MapUser(DataRow r)
        {
            return new UserRecord
            {
                Id = DbHelper.Str(r["ID"]),
                Password = DbHelper.Str(r["PASSWORD"]),
                IsAdmin = !(r["ISADMIN"] is DBNull) && Convert.ToInt32(r["ISADMIN"]) == 1,
                Name = DbHelper.Str(r["NAME"]),
                UserName = DbHelper.Str(r["USERNAME"]),
                GroupId = DbHelper.Str(r["SGROUPUSERID"])
            };
        }

        private static Dictionary<DataWipeTarget, TargetSpec> BuildSpecs()
        {
            var list = new[]
            {
                new TargetSpec(DataWipeTarget.LoyaltyPoints, "TTANGGIAMDIEM", null, false),
                new TargetSpec(DataWipeTarget.Quotes, "TBAOGIA", null, false,
                    new ChildSpec("TBAOGIACHITIET", "TBAOGIAID")),
                // Hóa đơn nhà hàng: LOAI = 0 chỉ xóa khi đã thanh toán (= 30); LOAI = 99 (nợ đầu khách) không phụ thuộc DATHANHTOAN.
                new TargetSpec(DataWipeTarget.RestaurantBills, "TDONHANG",
                    "(({0}LOAI = 0 AND COALESCE({0}DATHANHTOAN, 0) = 30) OR {0}LOAI = 99)", false, OrderChildren),
                // Phiếu nhập kho gồm LOAI = 1 và số đầu kỳ LOAI = 97 (tồn đầu), 98 (nợ đầu NCC); không phụ thuộc DATHANHTOAN.
                new TargetSpec(DataWipeTarget.PurchaseReceipts, "TDONHANG",
                    "({0}LOAI IN (1, 97, 98))", false, OrderChildren),
                new TargetSpec(DataWipeTarget.StockExports, "TDONHANG",
                    "({0}LOAI = 2)", false, OrderChildren),
                new TargetSpec(DataWipeTarget.StockTransfers, "TDONHANG",
                    "({0}LOAI = 3)", false, OrderChildren),
                new TargetSpec(DataWipeTarget.StockTakes, "TDONHANG",
                    "({0}LOAI = 4)", false, OrderChildren),
                new TargetSpec(DataWipeTarget.Bookings, "TDATHANG", null, false,
                    new ChildSpec("TDATHANGCHITIET", "TDATHANGID")),
                new TargetSpec(DataWipeTarget.ActivityLogs, "TLUUVET", null, false),
                new TargetSpec(DataWipeTarget.TempOrders, "TLUUTAM", null, false,
                    new ChildSpec("TLUUTAMCHITIET", "TLUUTAMID")),
                new TargetSpec(DataWipeTarget.RepairNotices, "TSUACHUA", null, false),
                // TTHUCHI tách 3 loại không chồng lấn: Phiếu thu, Phiếu chi, Phiếu thu công nợ.
                new TargetSpec(DataWipeTarget.IncomeVouchers, "TTHUCHI",
                    "({0}LOAI = 0 AND COALESCE({0}LAPHIEUTHUCONGNO, 0) <> 30)", false, VoucherChildren),
                new TargetSpec(DataWipeTarget.ExpenseVouchers, "TTHUCHI",
                    "({0}LOAI = 1 AND COALESCE({0}LAPHIEUTHUCONGNO, 0) <> 30)", false, VoucherChildren),
                new TargetSpec(DataWipeTarget.DebtReceiptVouchers, "TTHUCHI",
                    "({0}LAPHIEUTHUCONGNO = 30)", false, VoucherChildren),
                new TargetSpec(DataWipeTarget.KitchenPrintCounters, "TSOINCHEBIEN", null, false),
                new TargetSpec(DataWipeTarget.RewardPenalties, "TTHUONGPHAT", null, false),
                new TargetSpec(DataWipeTarget.Payrolls, "TBANGLUONG", null, true,
                    new ChildSpec("TBANGLUONGCHITIET", "TBANGLUONGID"),
                    new ChildSpec("TBANGLUONGTONGHOP", "TBANGLUONGID"),
                    new ChildSpec("TVAORA", "TBANGLUONGID")),
                new TargetSpec(DataWipeTarget.CancelledBills, "TDONHANGHUY", null, false,
                    new ChildSpec("TDONHANGHUYCHITIET", "TDONHANGHUYID")),
                new TargetSpec(DataWipeTarget.InvoiceNumbers, "TSOHOADON", null, false)
            };

            var map = new Dictionary<DataWipeTarget, TargetSpec>(list.Length);
            for (int i = 0; i < list.Length; i++)
                map[list[i].Target] = list[i];
            return map;
        }
    }
}
