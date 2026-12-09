using System;
using System.Collections.Generic;
using System.Data;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Data
{
    public sealed partial class CustomerRepository
    {
        /// <summary>
        /// Lưu khách hàng (thêm mới hoặc sửa) trong MỘT transaction; kiểm bắt buộc, độ dài, điểm &gt;= 0,
        /// loại giá bán 0..4, và trùng Tên/Mã (lỗi Tên trước, gộp chung một thông báo khi trùng cả hai — §9.0.2).
        /// </summary>
        public CustomerSaveResult SaveCustomer(CustomerRow row, string actorId, CustomerSaveOptions options)
        {
            return SaveCustomer(row, actorId, options, null);
        }

        /// <summary>Lưu khách hàng kèm ghi lưu vết trong cùng transaction.</summary>
        public CustomerSaveResult SaveCustomer(
            CustomerRow row,
            string actorId,
            CustomerSaveOptions options,
            Func<string, IEnumerable<ActivityLogEntry>> auditEntriesFactory)
        {
            var result = new CustomerSaveResult();
            if (row == null)
            {
                result.ErrorMessage = "Không có dữ liệu khách hàng.";
                return result;
            }
            if (options == null)
                options = new CustomerSaveOptions();

            bool isNew = string.IsNullOrEmpty(row.Id);
            try
            {
                DbHelper.InTransaction(_databasePath, (conn, tx) =>
                {
                    string excludeId = isNew ? "" : row.Id;
                    List<string> errors = ValidateInTransaction(conn, tx, row, excludeId, options, result);
                    if (errors.Count > 0)
                    {
                        result.ErrorMessage = string.Join(Environment.NewLine, errors.ToArray());
                        return;
                    }

                    if (isNew)
                    {
                        row.Id = DbHelper.NewId();
                        row.Status = ActiveStatus;
                        row.CreatedById = actorId;
                        row.CreatedAt = DbHelper.Now();
                        row.ModifiedById = null;
                        row.ModifiedAt = null;
                        InsertCustomer(conn, tx, row);
                    }
                    else
                    {
                        row.ModifiedById = actorId;
                        row.ModifiedAt = DbHelper.Now();
                        if (UpdateCustomer(conn, tx, row) == 0)
                        {
                            result.ErrorMessage = "Khách hàng không còn tồn tại.";
                            return;
                        }
                    }

                    if (auditEntriesFactory != null)
                    {
                        IEnumerable<ActivityLogEntry> entries = auditEntriesFactory(row.Id);
                        if (entries != null)
                            ActivityLogRepository.InsertBatch(conn, tx, entries);
                    }

                    result.Ok = true;
                    result.SavedId = row.Id;
                });
            }
            catch
            {
                if (isNew)
                    ResetNew(row);
                throw;
            }
            if (!result.Ok && isNew)
                ResetNew(row);
            return result;
        }

        /// <summary>
        /// Xóa cứng khách hàng (Q2, §9.0): chặn nếu còn phát sinh ở bất kỳ bảng nào trong 7 bảng §4.4;
        /// kiểm và xóa trong cùng transaction.
        /// </summary>
        public CustomerDeleteResult DeleteCustomer(string id)
        {
            return DeleteCustomer(id, null);
        }

        /// <summary>Xóa cứng khách hàng kèm ghi lưu vết trong cùng transaction.</summary>
        public CustomerDeleteResult DeleteCustomer(
            string id,
            Func<string, string, IEnumerable<ActivityLogEntry>> auditEntriesFactory)
        {
            var result = new CustomerDeleteResult { Blocks = new List<ReferenceBlock>() };
            if (string.IsNullOrEmpty(id))
            {
                result.ErrorMessage = "Không có khách hàng để xóa.";
                return result;
            }

            DbHelper.InTransaction(_databasePath, (conn, tx) =>
            {
                DataTable dt = DbHelper.Table(conn, tx,
                    "SELECT NAME, MAKHACH FROM DKHACHHANG WHERE ID = @I", "@I", id);
                if (dt.Rows.Count == 0)
                {
                    result.ErrorMessage = "Khách hàng không còn tồn tại.";
                    return;
                }
                string name = DbHelper.Str(dt.Rows[0]["NAME"]) ?? "";
                string code = DbHelper.Str(dt.Rows[0]["MAKHACH"]) ?? "";

                result.Blocks = CheckReferencesIn(conn, tx, id);
                int totalRefs = 0;
                foreach (ReferenceBlock b in result.Blocks)
                    totalRefs += b.Count;
                if (totalRefs > 0)
                {
                    result.ErrorMessage = ReferenceChecker.BlockedMessage("khách hàng", name, totalRefs);
                    return;
                }

                if (DbHelper.Exec(conn, tx, "DELETE FROM DKHACHHANG WHERE ID = @I", "@I", id) == 0)
                {
                    result.ErrorMessage = "Khách hàng không còn tồn tại.";
                    return;
                }

                if (auditEntriesFactory != null)
                {
                    IEnumerable<ActivityLogEntry> entries = auditEntriesFactory(name, code);
                    if (entries != null)
                        ActivityLogRepository.InsertBatch(conn, tx, entries);
                }

                result.Ok = true;
            });
            return result;
        }
    }
}
