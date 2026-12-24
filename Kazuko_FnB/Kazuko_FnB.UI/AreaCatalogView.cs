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
    /// Danh mục Khu vực (DKHUVUC — danh sách phẳng), mở trong <see cref="CatalogHostDialog"/> cỡ gọn
    /// từ nút "Danh mục" cạnh ô chọn Khu vực (docs/specs/danh-muc-hop-thoai/index.md Đợt 4).
    /// Quyền theo Danh mục bàn khu vực (<see cref="RoomRules.FunctionName"/>); giữ nguyên <see cref="AreaEditDialog"/>
    /// (lắng nghe Saved, làm mới khi Deleted và truyền danh sách ID hiện tại để lùi/tới), luật chặn xóa, thùng rác và lưu vết.
    /// </summary>
    internal sealed class AreaCatalogView : SimpleCatalogView
    {
        public const string CatalogTitle = "Khu vực";
        public const string CatalogSubtitle = "Cho phép bạn quản lý và chỉnh sửa danh mục khu vực";

        private readonly AreaRepository _repo;

        internal Func<AreaEditDialog, DialogResult> EditDialogOpenerForTest { get; set; }
        internal static Func<IWin32Window, CatalogHostDialog, DialogResult> HostDialogOpenerForTest { get; set; }

        public AreaCatalogView(UserSession session)
            : base(session)
        {
            _repo = new AreaRepository(Session.DatabasePath);
            InitializeCatalog();
        }

        protected override string CatalogKindName { get { return CatalogTitle; } }
        protected override string NameColumnHeader { get { return "Tên khu vực"; } }
        protected override bool CanView { get { return AppSession.Can(Session, RoomRules.FunctionName, RoleModes.View); } }
        protected override bool CanAdd { get { return AppSession.Can(Session, RoomRules.FunctionName, RoleModes.Add); } }
        protected override bool CanEdit { get { return AppSession.Can(Session, RoomRules.FunctionName, RoleModes.Edit); } }
        protected override bool CanRemove { get { return AppSession.Can(Session, RoomRules.FunctionName, RoleModes.Remove); } }
        protected override bool SupportsReadOnlyOpen { get { return false; } }

        private string ActorId
        {
            get { return Session != null && !string.IsNullOrEmpty(Session.UserId) ? Session.UserId : (AppSession.UserId ?? "admin"); }
        }

        internal static CatalogHostDialog CreateHostDialog(UserSession session, IWin32Window owner = null)
        {
            return CreateHostDialogForView(
                new AreaCatalogView(session),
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
            List<AreaRow> rows = _repo.LoadAll();
            var items = new List<SimpleCatalogItem>(rows.Count);
            foreach (AreaRow r in rows)
            {
                items.Add(new SimpleCatalogItem
                {
                    Id = r.Id,
                    Name = r.Name ?? "",
                    ImageId = r.ImageId
                });
            }
            return items;
        }

        protected override IList<LookupItem> LoadRecycledRows()
        {
            if (!CanView)
                return new List<LookupItem>();
            List<AreaRow> rows = _repo.LoadRecycled();
            var items = new List<LookupItem>(rows.Count);
            foreach (AreaRow r in rows)
                items.Add(new LookupItem { Id = r.Id, Name = r.Name ?? "" });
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

        private List<string> CurrentRowIds()
        {
            var ids = new List<string>(Grid.Rows.Count);
            foreach (DataGridViewRow row in Grid.Rows)
            {
                var id = row.Tag as string;
                if (!string.IsNullOrEmpty(id))
                    ids.Add(id);
            }
            return ids;
        }

        protected override void OpenEditDialog(string id, bool readOnly, Action<string> onSaved)
        {
            if (readOnly)
                return;
            if (string.IsNullOrEmpty(id) ? !CanAdd : !CanEdit)
                return;
            if (!string.IsNullOrEmpty(id))
            {
                AreaRow existing;
                try
                {
                    existing = _repo.Load(id);
                }
                catch (DataAccessException ex)
                {
                    ShowWarning("Không tải được dữ liệu: " + UserError.Text(ex), true);
                    return;
                }
                if (existing == null || existing.Status != RecycleBin.ActiveStatus)
                {
                    ShowWarning(RoomText.AreaGone, false);
                    Reload(null);
                    return;
                }
            }

            using (var dlg = new AreaEditDialog(Session, id, CurrentRowIds()))
            {
                bool savedFired = false;
                if (onSaved != null)
                {
                    dlg.Saved += delegate
                    {
                        savedFired = true;
                        onSaved(dlg.SavedId);
                    };
                }
                DialogResult res = EditDialogOpenerForTest != null
                    ? EditDialogOpenerForTest(dlg)
                    : dlg.ShowDialog(FindForm());
                if (dlg.Deleted)
                    Reload(null);
                else if (!savedFired && res == DialogResult.OK && onSaved != null)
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
                name => AuditText.AreaRecycledEntries(Session.DatabasePath, Session, id, name));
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
                name => AuditText.AreaDeletedEntries(Session.DatabasePath, Session, id, name));
        }
    }
}
