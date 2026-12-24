using System;
using System.Collections.Generic;
using System.Windows.Forms;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.UI.Controls;
using Kazuko_FnB.UI.Dialogs;

namespace Kazuko_FnB.UI
{
    /// <summary>
    /// Danh mục Phương thức đặt (DPHUONGTHUCDAT, cây cha-con thụt cấp bằng <see cref="SimpleCatalogItem.IndentLevel"/>),
    /// mở trong <see cref="CatalogHostDialog"/> cỡ gọn từ nút "Danh mục" cạnh ô chọn Phương thức đặt
    /// (docs/specs/danh-muc-hop-thoai/index.md Đợt 3).
    /// Quyền theo Đặt hàng (<see cref="BookingText.FunctionName"/>); giữ nguyên hộp sửa, luật chặn xóa, thùng rác và lưu vết.
    /// </summary>
    internal sealed class BookingMethodCatalogView : HierarchicalCatalogView
    {
        public const string CatalogTitle = "Phương thức đặt";
        public const string CatalogSubtitle = "Cho phép bạn quản lý và chỉnh sửa danh mục phương thức đặt";

        private readonly BookingMethodRepository _repo;

        internal Func<BookingMethodEditDialog, DialogResult> EditDialogOpenerForTest { get; set; }
        internal static Func<IWin32Window, CatalogHostDialog, DialogResult> HostDialogOpenerForTest { get; set; }

        public BookingMethodCatalogView(UserSession session)
            : base(session)
        {
            _repo = new BookingMethodRepository(Session.DatabasePath);
            InitializeCatalog();
        }

        protected override string CatalogKindName { get { return CatalogTitle; } }
        protected override string NameColumnHeader { get { return "Tên phương thức đặt"; } }
        protected override bool CanView { get { return AppSession.Can(Session, BookingText.FunctionName, RoleModes.View); } }
        protected override bool CanAdd { get { return AppSession.Can(Session, BookingText.FunctionName, RoleModes.Add); } }
        protected override bool CanEdit { get { return AppSession.Can(Session, BookingText.FunctionName, RoleModes.Edit); } }
        protected override bool CanRemove { get { return AppSession.Can(Session, BookingText.FunctionName, RoleModes.Remove); } }
        protected override bool SupportsReadOnlyOpen { get { return false; } }

        internal static CatalogHostDialog CreateHostDialog(UserSession session, IWin32Window owner = null)
        {
            return CreateHostDialogForView(
                new BookingMethodCatalogView(session),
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
            List<BookingMethodRow> rows = _repo.LoadAll();
            return FlattenHierarchy(rows, r => r.Id, r => r.ParentId, r => r.Name, r => r.ImageId);
        }

        protected override IList<LookupItem> LoadRecycledRows()
        {
            if (!CanView)
                return new List<LookupItem>();
            List<BookingMethodRow> rows = _repo.LoadRecycled();
            var items = new List<LookupItem>(rows.Count);
            foreach (BookingMethodRow row in rows)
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

        protected override void OpenAddChildDialog(string parentId, Action<string> onSaved)
        {
            BookingMethodRow parent;
            try
            {
                parent = _repo.Load(parentId);
            }
            catch (DataAccessException ex)
            {
                ShowWarning("Không tải được dữ liệu: " + UserError.Text(ex), true);
                return;
            }
            if (parent == null)
            {
                ShowWarning(BookingMethodRepository.Gone, false);
                Reload(null);
                return;
            }
            OpenMethodEditDialog(null, parent, onSaved);
        }

        protected override void OpenEditDialog(string id, bool readOnly, Action<string> onSaved)
        {
            if (readOnly)
                return;
            if (string.IsNullOrEmpty(id) ? !CanAdd : !CanEdit)
                return;
            BookingMethodRow existing = null;
            if (!string.IsNullOrEmpty(id))
            {
                try
                {
                    existing = _repo.Load(id);
                }
                catch (DataAccessException ex)
                {
                    ShowWarning("Không tải được dữ liệu: " + UserError.Text(ex), true);
                    return;
                }
                if (existing == null)
                {
                    ShowWarning(BookingMethodRepository.Gone, false);
                    Reload(null);
                    return;
                }
            }
            OpenMethodEditDialog(existing, null, onSaved);
        }

        private void OpenMethodEditDialog(BookingMethodRow existing, BookingMethodRow parent, Action<string> onSaved)
        {
            using (var dlg = new BookingMethodEditDialog(Session, existing, parent))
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
            if (!CanRemove)
                return "Bạn không có quyền xóa dữ liệu.";
            return _repo.MoveToRecycle(
                id,
                ActorId,
                deletedName => AuditText.BookingMethodRecycledEntries(Session.DatabasePath, Session, id, deletedName));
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
                name => AuditText.BookingMethodDeletedEntries(Session.DatabasePath, Session, id, name));
        }
    }
}
