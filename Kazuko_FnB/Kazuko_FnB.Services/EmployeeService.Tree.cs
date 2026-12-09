using System;
using System.Collections.Generic;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Services
{
    /// <summary>
    /// Phần dịch vụ dạng cây, phân cách của <see cref="EmployeeService"/>
    /// (spec docs/specs/nhan-su-cay.md §1–§4).
    /// </summary>
    public sealed partial class EmployeeService
    {
        public List<EmployeeRow> LoadActiveFolders()
        {
            if (!CanView)
                return new List<EmployeeRow>();
            return _repo.LoadActiveFolders();
        }

        public List<EmployeeRow> LoadActiveGridItems()
        {
            if (!CanView)
                return new List<EmployeeRow>();
            return _repo.LoadActiveGridItems();
        }

        /// <summary>Thêm mới hoặc đổi tên thư mục nhân viên (ITEMTYPE = 1).</summary>
        public EmployeeSaveResult SaveFolder(EmployeeRow folder)
        {
            if (folder == null)
                return EmployeeSaveResult.Fail("Không có dữ liệu thư mục.");

            bool isNew = string.IsNullOrEmpty(folder.Id);
            if (isNew && !CanAdd)
                return EmployeeSaveResult.Fail(EmployeeText.NoPermission);
            if (!isNew && !CanEdit)
                return EmployeeSaveResult.Fail(EmployeeText.NoPermission);

            EmployeeSaveResult precheck = EmployeeRules.ValidateFolder(folder.Name, false);
            if (!precheck.Ok)
                return precheck;

            EmployeeSaveResult outcome = null;
            bool assignedNewId = false;
            try
            {
                _repo.RunInTransaction((conn, tx) =>
                {
                    string effectiveParentId = string.IsNullOrEmpty(folder.ParentId) ? "" : folder.ParentId;
                    string parentDir = "";

                    if (!isNew)
                    {
                        EmployeeRow existing = EmployeeRepository.LoadByIdIn(conn, tx, folder.Id);
                        if (existing == null || !existing.IsFolder || existing.Status != EmployeeRepository.ActiveStatus)
                        {
                            outcome = EmployeeSaveResult.Fail(EmployeeText.FolderNotFound);
                            return;
                        }
                        effectiveParentId = existing.ParentId ?? "";
                    }
                    else if (effectiveParentId.Length > 0)
                    {
                        EmployeeRow parent = EmployeeRepository.LoadByIdIn(conn, tx, effectiveParentId);
                        if (parent == null || !parent.IsFolder || parent.Status != EmployeeRepository.ActiveStatus)
                        {
                            outcome = EmployeeSaveResult.Fail(EmployeeText.ParentFolderGone);
                            return;
                        }
                        parentDir = EmployeeRepository.BuildParentDir(parent);
                    }

                    string excludeId = isNew ? "" : folder.Id;
                    if (EmployeeRepository.IsFolderNameTakenIn(conn, tx, folder.Name, effectiveParentId, excludeId))
                    {
                        outcome = EmployeeRules.ValidateFolder(folder.Name, true);
                        return;
                    }

                    DateTime serverNow = InvoiceNumberRepository.GetServerTimestamp(conn, tx);
                    if (isNew)
                    {
                        folder.Id = DbHelper.NewId();
                        assignedNewId = true;
                        folder.ItemType = EmployeeItemType.Folder;
                        folder.ParentId = effectiveParentId;
                        folder.ParentDir = parentDir;
                        folder.AutoId = EmployeeRepository.NextAutoIdIn(conn, tx);
                        folder.SortOrder = EmployeeRepository.NextSortOrderIn(conn, tx, effectiveParentId);
                        folder.Status = EmployeeRepository.ActiveStatus;
                        folder.CreatedById = _session.UserId ?? "";
                        folder.CreatedAt = serverNow;
                        folder.ModifiedById = null;
                        folder.ModifiedAt = null;
                        EmployeeRepository.InsertTreeItemIn(conn, tx, folder);
                    }
                    else
                    {
                        folder.ModifiedById = _session.UserId ?? "";
                        folder.ModifiedAt = serverNow;
                        if (EmployeeRepository.UpdateFolderNameIn(conn, tx, folder) == 0)
                        {
                            outcome = EmployeeSaveResult.Fail(EmployeeText.FolderNotFound);
                            return;
                        }
                    }

                    string note = (isNew ? "Thêm mới thư mục nhân viên: " : "Cập nhật thư mục nhân viên: ") + (folder.Name ?? "");
                    _activityLogger.WriteBatch(conn, tx, new[]
                    {
                        new ActivityLogRequest
                        {
                            FunctionName = EmployeeText.FunctionName,
                            Kind = ActivityKind.Khac,
                            BillId = folder.Id,
                            TableName = Clip(folder.Name),
                            Note = Clip(note),
                            Account = ResolveAccount(),
                            UserId = _session.UserId ?? "",
                            Time = serverNow
                        }
                    });

                    outcome = new EmployeeSaveResult { Ok = true, SavedId = folder.Id };
                });
            }
            catch
            {
                if (assignedNewId)
                    ResetNew(folder);
                throw;
            }

            if ((outcome == null || !outcome.Ok) && assignedNewId)
                ResetNew(folder);
            return outcome ?? EmployeeSaveResult.Fail("Không thể lưu thư mục nhân viên.");
        }

        /// <summary>Thêm dòng phân cách (ITEMTYPE = 2, NAME = "___________") vào thư mục đang chọn (hoặc gốc).</summary>
        public EmployeeSaveResult AddSeparator(string parentId)
        {
            if (!CanAdd)
                return EmployeeSaveResult.Fail(EmployeeText.NoPermission);

            EmployeeSaveResult outcome = null;
            _repo.RunInTransaction((conn, tx) =>
            {
                string effectiveParentId = string.IsNullOrEmpty(parentId) ? "" : parentId;
                string parentDir = "";
                if (effectiveParentId.Length > 0)
                {
                    EmployeeRow parent = EmployeeRepository.LoadByIdIn(conn, tx, effectiveParentId);
                    if (parent == null || !parent.IsFolder || parent.Status != EmployeeRepository.ActiveStatus)
                    {
                        outcome = EmployeeSaveResult.Fail(EmployeeText.ParentFolderGone);
                        return;
                    }
                    parentDir = EmployeeRepository.BuildParentDir(parent);
                }

                DateTime serverNow = InvoiceNumberRepository.GetServerTimestamp(conn, tx);
                var row = new EmployeeRow
                {
                    Id = DbHelper.NewId(),
                    Name = EmployeeText.SeparatorName,
                    ItemType = EmployeeItemType.Separator,
                    ParentId = effectiveParentId,
                    ParentDir = parentDir,
                    AutoId = EmployeeRepository.NextAutoIdIn(conn, tx),
                    SortOrder = EmployeeRepository.NextSortOrderIn(conn, tx, effectiveParentId),
                    Status = EmployeeRepository.ActiveStatus,
                    CreatedById = _session.UserId ?? "",
                    CreatedAt = serverNow
                };
                EmployeeRepository.InsertTreeItemIn(conn, tx, row);

                _activityLogger.WriteBatch(conn, tx, new[]
                {
                    new ActivityLogRequest
                    {
                        FunctionName = EmployeeText.FunctionName,
                        Kind = ActivityKind.Khac,
                        BillId = row.Id,
                        TableName = EmployeeText.SeparatorName,
                        Note = "Thêm mới phân cách danh mục nhân viên",
                        Account = ResolveAccount(),
                        UserId = _session.UserId ?? "",
                        Time = serverNow
                    }
                });

                outcome = new EmployeeSaveResult { Ok = true, SavedId = row.Id };
            });

            return outcome ?? EmployeeSaveResult.Fail("Không thể thêm phân cách.");
        }
    }
}
