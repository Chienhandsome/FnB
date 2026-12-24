using System;
using System.Collections.Generic;
using System.Windows.Forms;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.UI.Dialogs;

namespace Kazuko_FnB.UI
{
    /// <summary>
    /// Danh mục Loại phòng (DLOAIPHONG, danh sách phẳng ảnh + tên), mở trong <see cref="CatalogHostDialog"/> cỡ gọn
    /// từ menu HOẠT ĐỘNG &gt; Danh mục loại phòng và nút "Danh mục" cạnh ô chọn Loại phòng (docs/specs/danh-muc-hop-thoai/index.md Đợt 3).
    /// Quyền theo Danh mục bàn khu vực (<see cref="RoomRules.FunctionName"/>); chỉ Xem thì mở chỉ đọc; giữ nguyên hộp sửa, thùng rác và lưu vết.
    /// </summary>
    internal sealed class RoomTypeCatalogView : SimpleCatalogView
    {
        public const string CatalogTitle = "Loại phòng";
        public const string CatalogSubtitle = "Cho phép bạn quản lý và chỉnh sửa danh mục loại phòng";

        private readonly RoomTypeRepository _repo;

        internal Func<RoomTypeEditDialog, DialogResult> EditDialogOpenerForTest { get; set; }
        internal static Func<IWin32Window, CatalogHostDialog, DialogResult> HostDialogOpenerForTest { get; set; }

        public RoomTypeCatalogView(UserSession session)
            : base(session)
        {
            _repo = new RoomTypeRepository(Session.DatabasePath);
            InitializeCatalog();
        }

        protected override string CatalogKindName { get { return CatalogTitle; } }
        protected override string NameColumnHeader { get { return "Tên loại phòng"; } }
        protected override bool CanView { get { return AppSession.Can(Session, RoomRules.FunctionName, RoleModes.View); } }
        protected override bool CanAdd { get { return AppSession.Can(Session, RoomRules.FunctionName, RoleModes.Add); } }
        protected override bool CanEdit { get { return AppSession.Can(Session, RoomRules.FunctionName, RoleModes.Edit); } }
        protected override bool CanRemove { get { return AppSession.Can(Session, RoomRules.FunctionName, RoleModes.Remove); } }

        private string ActorId
        {
            get { return Session != null && !string.IsNullOrEmpty(Session.UserId) ? Session.UserId : (AppSession.UserId ?? "admin"); }
        }

        internal static CatalogHostDialog CreateHostDialog(UserSession session, IWin32Window owner = null)
        {
            return CreateHostDialogForView(
                new RoomTypeCatalogView(session),
                CatalogTitle,
                CatalogSubtitle,
                owner);
        }

        internal static void ShowCatalogDialog(IWin32Window owner, UserSession session)
        {
            ShowCatalogDialogForView(owner, session, CreateHostDialog, HostDialogOpenerForTest);
        }

        protected override IList<SimpleCatalogItem> LoadActiveRows()
        {
            if (!CanView)
                return new List<SimpleCatalogItem>();
            List<RoomTypeRow> rows = _repo.LoadAll();
            var items = new List<SimpleCatalogItem>(rows.Count);
            foreach (RoomTypeRow row in rows)
                items.Add(new SimpleCatalogItem { Id = row.Id, Name = row.Name ?? "", ImageId = row.ImageId });
            return items;
        }

        protected override IList<LookupItem> LoadRecycledRows()
        {
            if (!CanView)
                return new List<LookupItem>();
            List<RoomTypeRow> rows = _repo.LoadRecycled();
            var items = new List<LookupItem>(rows.Count);
            foreach (RoomTypeRow row in rows)
                items.Add(new LookupItem { Id = row.Id, Name = row.Name ?? "" });
            return items;
        }

        protected override string LoadDefaultId()
        {
            return CanView ? _repo.LoadDefaultId() : null;
        }

        protected override void SaveDefaultId(string id)
        {
            if (CanEdit)
                _repo.SaveDefaultId(id);
        }

        protected override void OpenEditDialog(string id, bool readOnly, Action<string> onSaved)
        {
            if (readOnly)
            {
                if (!CanView || string.IsNullOrEmpty(id))
                    return;
            }
            else if (string.IsNullOrEmpty(id) ? !CanAdd : !CanEdit)
            {
                return;
            }
            RoomTypeRow row = null;
            if (!string.IsNullOrEmpty(id))
            {
                try
                {
                    row = _repo.Load(id);
                }
                catch (DataAccessException ex)
                {
                    ShowWarning("Không tải được dữ liệu: " + UserError.Text(ex), true);
                    return;
                }
                if (row == null)
                {
                    ShowWarning(RoomTypeRepository.Gone, false);
                    Reload(null);
                    return;
                }
            }
            using (var dlg = new RoomTypeEditDialog(Session, row, readOnly))
            {
                DialogResult res = EditDialogOpenerForTest != null
                    ? EditDialogOpenerForTest(dlg)
                    : dlg.ShowDialog(FindForm());
                if (res == DialogResult.OK && !readOnly && onSaved != null)
                    onSaved(dlg.SavedId);
            }
        }

        protected override string MoveToRecycle(string id)
        {
            if (!CanRemove)
                return "Bạn không có quyền xóa dữ liệu.";
            return _repo.MoveToRecycle(
                id,
                ActorId,
                deletedName => AuditText.RoomTypeRecycledEntries(Session.DatabasePath, Session, id, deletedName));
        }

        protected override string RestoreFromRecycle(string id)
        {
            if (!CanRemove)
                return "Bạn không có quyền khôi phục dữ liệu.";
            return _repo.Restore(id, ActorId);
        }

        protected override string DeletePermanently(string id)
        {
            if (!CanRemove)
                return "Bạn không có quyền xóa dữ liệu.";
            return _repo.Delete(
                id,
                name => AuditText.RoomTypeDeletedEntries(Session.DatabasePath, Session, id, name));
        }
    }
}
