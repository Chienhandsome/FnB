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
    /// Danh mục Tỉnh thành (DTINHTHANH, danh sách phẳng không ảnh), mở trong <see cref="CatalogHostDialog"/> cỡ gọn
    /// từ nút "Danh mục" cạnh ô chọn Tỉnh thành (docs/specs/danh-muc-hop-thoai/index.md Đợt 3).
    /// Giữ nguyên việc không kiểm quyền như bản gốc; giữ nguyên hộp sửa, thùng rác, mặc định và lưu vết.
    /// </summary>
    internal sealed class ProvinceCatalogView : SimpleCatalogView
    {
        public const string CatalogTitle = "Tỉnh thành";
        public const string CatalogSubtitle = "Cho phép bạn quản lý và chỉnh sửa danh mục tỉnh thành";

        private readonly ProvinceRepository _repo;

        internal Func<ProvinceEditDialog, DialogResult> EditDialogOpenerForTest { get; set; }
        internal static Func<IWin32Window, CatalogHostDialog, DialogResult> HostDialogOpenerForTest { get; set; }

        public ProvinceCatalogView(UserSession session)
            : base(session)
        {
            _repo = new ProvinceRepository(Session.DatabasePath);
            InitializeCatalog();
        }

        protected override string CatalogKindName { get { return CatalogTitle; } }
        protected override string NameColumnHeader { get { return "Tên tỉnh thành"; } }
        protected override bool CanView { get { return true; } }
        protected override bool CanAdd { get { return true; } }
        protected override bool CanEdit { get { return true; } }
        protected override bool CanRemove { get { return true; } }
        protected override bool SupportsReadOnlyOpen { get { return false; } }

        private string ActorId
        {
            get { return Session != null && !string.IsNullOrEmpty(Session.UserId) ? Session.UserId : (AppSession.UserId ?? "admin"); }
        }

        internal static CatalogHostDialog CreateHostDialog(UserSession session, IWin32Window owner = null)
        {
            return CreateHostDialogForView(
                new ProvinceCatalogView(session),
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
            List<ProvinceRow> rows = _repo.LoadAll();
            var items = new List<SimpleCatalogItem>(rows.Count);
            foreach (ProvinceRow row in rows)
                items.Add(new SimpleCatalogItem { Id = row.Id, Name = row.Name ?? "", ImageId = null });
            return items;
        }

        protected override IList<LookupItem> LoadRecycledRows()
        {
            List<ProvinceRow> rows = _repo.LoadRecycled();
            var items = new List<LookupItem>(rows.Count);
            foreach (ProvinceRow row in rows)
                items.Add(new LookupItem { Id = row.Id, Name = row.Name ?? "" });
            return items;
        }

        protected override string LoadDefaultId()
        {
            return _repo.LoadDefaultId();
        }

        protected override void SaveDefaultId(string id)
        {
            _repo.SaveDefaultId(id);
        }

        protected override void OpenEditDialog(string id, bool readOnly, Action<string> onSaved)
        {
            if (readOnly)
                return;
            ProvinceRow row = null;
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
                    ShowWarning(ProvinceRepository.Gone, false);
                    Reload(null);
                    return;
                }
            }
            using (var dlg = new ProvinceEditDialog(Session, row))
            {
                DialogResult res = EditDialogOpenerForTest != null
                    ? EditDialogOpenerForTest(dlg)
                    : dlg.ShowDialog(FindForm());
                if (res == DialogResult.OK && onSaved != null)
                    onSaved(dlg.SavedId);
            }
        }

        protected override string MoveToRecycle(string id)
        {
            return _repo.MoveToRecycle(
                id,
                ActorId,
                deletedName => AuditText.ProvinceRecycledEntries(Session.DatabasePath, Session, id, deletedName));
        }

        protected override string RestoreFromRecycle(string id)
        {
            return _repo.Restore(id, ActorId);
        }

        protected override string DeletePermanently(string id)
        {
            return _repo.Delete(
                id,
                name => AuditText.ProvinceDeletedEntries(Session.DatabasePath, Session, id, name));
        }
    }
}
