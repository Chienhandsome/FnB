using System;
using System.Collections.Generic;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Services
{
    /// <summary>
    /// Nghiệp vụ quản trị danh mục ghi chú pha chế sẵn (DGHICHUPHACHE, docs/specs/ghi-chu-va-nut.md §1).
    /// Tạm giới hạn quyền thêm/sửa/xóa cho tài khoản quản trị (IsAdmin).
    /// </summary>
    public sealed class LineNoteService
    {
        public const int MaxNameLength = 255;
        private readonly string _databasePath;
        private readonly LineNoteRepository _repo;

        public LineNoteService(string databasePath)
        {
            _databasePath = databasePath;
            _repo = new LineNoteRepository(databasePath);
        }

        public static bool CanManage(UserSession session)
        {
            return session != null && session.IsAdmin;
        }

        public static string ValidateName(string rawName, out string trimmed)
        {
            trimmed = (rawName ?? "").Trim();
            if (trimmed.Length == 0)
                return "Tên ghi chú không được để trống.";
            if (trimmed.Length > MaxNameLength)
                return "Tên ghi chú tối đa " + MaxNameLength + " ký tự.";
            return null;
        }

        public List<LineNoteNode> LoadAll()
        {
            return _repo.LoadAll();
        }

        public List<LineNoteNode> LoadRecycled()
        {
            return _repo.LoadRecycled();
        }

        public LineNoteOpResult Add(string rawName, string parentId, UserSession actor)
        {
            if (!CanManage(actor))
                return LineNoteOpResult.Fail("Bạn không có quyền quản trị danh mục ghi chú.");
            string trimmed;
            string err = ValidateName(rawName, out trimmed);
            if (err != null)
                return LineNoteOpResult.Fail(err);
            string savedId = _repo.Add(
                trimmed,
                parentId,
                actor.UserId,
                id => AuditText.LineNoteAddedEntries(_databasePath, actor, id, trimmed));
            if (string.IsNullOrEmpty(savedId))
                return LineNoteOpResult.Fail("Không tìm thấy ghi chú cha để thêm nút con.");
            return new LineNoteOpResult { Ok = true, SavedId = savedId };
        }

        public LineNoteOpResult Rename(string id, string rawName, UserSession actor)
        {
            if (!CanManage(actor))
                return LineNoteOpResult.Fail("Bạn không có quyền quản trị danh mục ghi chú.");
            if (string.IsNullOrEmpty(id))
                return LineNoteOpResult.Fail("Chưa chọn ghi chú cần đổi tên.");
            string trimmed;
            string err = ValidateName(rawName, out trimmed);
            if (err != null)
                return LineNoteOpResult.Fail(err);
            if (!_repo.Rename(id, trimmed, actor.UserId, AuditText.LineNoteRenamedEntries(_databasePath, actor, id, trimmed)))
                return LineNoteOpResult.Fail("Ghi chú không còn tồn tại trong hệ thống.");
            return new LineNoteOpResult { Ok = true, SavedId = id };
        }

        public int CountActiveDescendants(string id)
        {
            return _repo.CountActiveDescendants(id);
        }

        public LineNoteOpResult DeleteSubtree(string id, UserSession actor)
        {
            if (!CanManage(actor))
                return LineNoteOpResult.Fail("Bạn không có quyền quản trị danh mục ghi chú.");
            if (string.IsNullOrEmpty(id))
                return LineNoteOpResult.Fail("Chưa chọn ghi chú cần xóa.");
            int deleted = _repo.DeleteSubtree(
                id,
                rootName => AuditText.LineNoteDeletedEntries(_databasePath, actor, id, rootName));
            if (deleted <= 0)
                return LineNoteOpResult.Fail("Ghi chú không còn tồn tại trong hệ thống.");
            return new LineNoteOpResult { Ok = true, DeletedCount = deleted };
        }

        public LineNoteOpResult MoveToRecycle(string id, UserSession actor)
        {
            if (!CanManage(actor))
                return LineNoteOpResult.Fail("Bạn không có quyền quản trị danh mục ghi chú.");
            if (string.IsNullOrEmpty(id))
                return LineNoteOpResult.Fail("Chưa chọn ghi chú cần xóa.");
            int moved = _repo.MoveToRecycle(
                id,
                actor.UserId,
                rootName => AuditText.LineNoteRecycledEntries(_databasePath, actor, id, rootName));
            if (moved <= 0)
                return LineNoteOpResult.Fail("Ghi chú không còn tồn tại trong hệ thống.");
            return new LineNoteOpResult { Ok = true, DeletedCount = moved };
        }

        public LineNoteOpResult Restore(string id, UserSession actor)
        {
            if (!CanManage(actor))
                return LineNoteOpResult.Fail("Bạn không có quyền quản trị danh mục ghi chú.");
            if (string.IsNullOrEmpty(id))
                return LineNoteOpResult.Fail("Chưa chọn ghi chú cần khôi phục.");
            string err = _repo.Restore(id, actor.UserId);
            if (err != null)
                return LineNoteOpResult.Fail(err);
            return new LineNoteOpResult { Ok = true, SavedId = id };
        }
    }
}
