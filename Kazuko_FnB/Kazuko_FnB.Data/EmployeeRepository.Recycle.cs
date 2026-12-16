using System;
using System.Collections.Generic;
using System.Data;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Data
{
    /// <summary>Thùng rác nhân viên (DNHANVIEN, docs/specs/thung-rac-danh-muc.md §3). Bỏ qua dòng STATUS = 0 cũ.</summary>
    public sealed partial class EmployeeRepository
    {
        /// <summary>Mọi nhân viên trong thùng rác (STATUS = -30, không gồm thư mục/phân cách và STATUS = 0 cũ).</summary>
        public List<EmployeeRow> LoadRecycledEmployees()
        {
            return DbHelper.Read(_databasePath, conn =>
            {
                DataTable dt = DbHelper.Table(conn, null,
                    SelectSql + "WHERE E.STATUS = @S AND " + AliasItemFilter + " ORDER BY COALESCE(E.SORTORDER, ''), E.NAME",
                    "@S", RecycleBin.RecycledStatus);
                var list = new List<EmployeeRow>(dt.Rows.Count);
                foreach (DataRow r in dt.Rows)
                    list.Add(RowFrom(r));
                FillIdCards(conn, list);
                return list;
            });
        }

        /// <summary>Đưa nhân viên vào thùng rác (STATUS = -30); không chặn vì đang được dùng.</summary>
        public EmployeeDeleteResult MoveEmployeeToRecycle(string id, string actorId)
        {
            return MoveEmployeeToRecycle(id, actorId, null);
        }

        /// <summary>Đưa nhân viên vào thùng rác (STATUS = -30); không chặn vì đang được dùng. Ghi lưu vết cùng transaction.</summary>
        public EmployeeDeleteResult MoveEmployeeToRecycle(
            string id,
            string actorId,
            Func<string, IEnumerable<ActivityLogEntry>> auditEntriesFactory)
        {
            var result = new EmployeeDeleteResult { Blocks = new List<ReferenceBlock>() };
            if (string.IsNullOrEmpty(id))
            {
                result.ErrorMessage = EmployeeText.NotFound;
                return result;
            }
            DbHelper.InTransaction(_databasePath, (conn, tx) =>
            {
                EmployeeRow existing = LoadByIdIn(conn, tx, id);
                if (existing == null || !existing.IsEmployee || RecycleBin.MoveIn(conn, tx, "DNHANVIEN", id, actorId) == 0)
                {
                    result.ErrorMessage = EmployeeText.NotFound;
                    return;
                }
                ClearDefaultIfMatchesIn(conn, tx, id);
                if (auditEntriesFactory != null)
                {
                    IEnumerable<ActivityLogEntry> entries = auditEntriesFactory(existing.Name ?? "");
                    if (entries != null)
                        ActivityLogRepository.InsertBatch(conn, tx, entries);
                }
                result.Ok = true;
            });
            return result;
        }

        /// <summary>Khôi phục nhân viên từ thùng rác; chặn khi đã có nhân viên đang dùng trùng tên, mã hoặc CCCD.</summary>
        public EmployeeDeleteResult RestoreEmployee(string id, string actorId)
        {
            var result = new EmployeeDeleteResult { Blocks = new List<ReferenceBlock>() };
            if (string.IsNullOrEmpty(id))
            {
                result.ErrorMessage = "Không có nhân viên để khôi phục.";
                return result;
            }
            DbHelper.InTransaction(_databasePath, (conn, tx) =>
            {
                EmployeeRow existing = LoadByIdIn(conn, tx, id);
                if (existing == null || !existing.IsEmployee || existing.Status != RecycleBin.RecycledStatus)
                {
                    result.ErrorMessage = "Nhân viên không còn trong thùng rác.";
                    return;
                }
                string name = existing.Name ?? "";
                string code = existing.Code ?? "";
                bool dupIdCard = false;
                if (IdCardSupported)
                {
                    string idCard = DbHelper.Str(DbHelper.Scalar(conn, tx,
                        "SELECT SOCCCD FROM DNHANVIEN WHERE ID = @I", "@I", id)) ?? "";
                    if (!string.IsNullOrWhiteSpace(idCard) && FindIdCardOwnerIn(conn, tx, idCard, id) != null)
                        dupIdCard = true;
                }
                if ((name.Length > 0 && IsNameTakenIn(conn, tx, name, id))
                    || (!string.IsNullOrWhiteSpace(code) && IsCodeTakenIn(conn, tx, code, id))
                    || dupIdCard)
                {
                    result.ErrorMessage = RecycleText.RestoreDuplicate("nhân viên", name);
                    return;
                }
                if (RecycleBin.RestoreIn(conn, tx, "DNHANVIEN", id, actorId) == 0)
                {
                    result.ErrorMessage = "Nhân viên không còn trong thùng rác.";
                    return;
                }
                result.Ok = true;
            });
            return result;
        }
    }
}
