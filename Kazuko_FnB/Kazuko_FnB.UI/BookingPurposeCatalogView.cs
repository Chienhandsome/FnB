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
    /// Danh mục Mục đích đặt (DMUCDICHDAT, danh sách phẳng không ảnh), mở trong <see cref="CatalogHostDialog"/> cỡ gọn
    /// từ nút "Danh mục" cạnh ô chọn Mục đích đặt (docs/specs/danh-muc-hop-thoai/index.md Đợt 3).
    /// Giữ nguyên việc không kiểm quyền như bản gốc; giữ nguyên hộp sửa, thùng rác, mặc định và lưu vết.
    /// </summary>
    internal sealed class BookingPurposeCatalogView : SimpleCatalogView
    {
        public const string CatalogTitle = "Mục đích đặt";
        public const string CatalogSubtitle = "Cho phép bạn quản lý và chỉnh sửa danh mục mục đích đặt";

        private readonly BookingPurposeRepository _repo;

        internal Func<BookingPurposeEditDialog, DialogResult> EditDialogOpenerForTest { get; set; }
        internal static Func<IWin32Window, CatalogHostDialog, DialogResult> HostDialogOpenerForTest { get; set; }

        public BookingPurposeCatalogView(UserSession session)
            : base(session)
        {
            _repo = new BookingPurposeRepository(Session.DatabasePath);
            InitializeCatalog();
        }

        protected override string CatalogKindName { get { return CatalogTitle; } }
        protected override string NameColumnHeader { get { return "Tên mục đích đặt"; } }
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
                new BookingPurposeCatalogView(session),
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
            List<BookingPurposeRow> rows = _repo.LoadAll();
            var items = new List<SimpleCatalogItem>(rows.Count);
            foreach (BookingPurposeRow row in rows)
                items.Add(new SimpleCatalogItem { Id = row.Id, Name = row.Name ?? "", ImageId = null });
            return items;
        }

        protected override IList<LookupItem> LoadRecycledRows()
        {
            List<BookingPurposeRow> rows = _repo.LoadRecycled();
            var items = new List<LookupItem>(rows.Count);
            foreach (BookingPurposeRow row in rows)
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
            BookingPurposeRow row = null;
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
                    ShowWarning(BookingPurposeRepository.Gone, false);
                    Reload(null);
                    return;
                }
            }
            using (var dlg = new BookingPurposeEditDialog(Session, row))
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
                deletedName => AuditText.BookingPurposeRecycledEntries(Session.DatabasePath, Session, id, deletedName));
        }

        protected override string RestoreFromRecycle(string id)
        {
            return _repo.Restore(id, ActorId);
        }

        protected override string DeletePermanently(string id)
        {
            return _repo.Delete(
                id,
                name => AuditText.BookingPurposeDeletedEntries(Session.DatabasePath, Session, id, name));
        }
    }
}
