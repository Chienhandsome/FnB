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
    internal sealed class BookingMethodCatalogView : SimpleCatalogView
    {
        public const string CatalogTitle = "Phương thức đặt";
        public const string CatalogSubtitle = "Cho phép bạn quản lý và chỉnh sửa danh mục phương thức đặt";

        private readonly BookingMethodRepository _repo;
        private ToolStripMenuItem _addChildMenuItem;

        internal Func<BookingMethodEditDialog, DialogResult> EditDialogOpenerForTest { get; set; }
        internal static Func<IWin32Window, CatalogHostDialog, DialogResult> HostDialogOpenerForTest { get; set; }
        internal ToolStripMenuItem AddChildMenuItemForTest { get { return _addChildMenuItem; } }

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

        private string ActorId
        {
            get { return Session != null && !string.IsNullOrEmpty(Session.UserId) ? Session.UserId : (AppSession.UserId ?? "admin"); }
        }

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

        protected override void BuildExtraContextMenuItems(ThemedContextMenu menu)
        {
            if (CanAdd)
                _addChildMenuItem = menu.AddItem("Thêm mục con", delegate { AddChild(); });
        }

        protected override void UpdateExtraContextMenuItems(ThemedContextMenu menu, bool hasSelectedRow)
        {
            if (_addChildMenuItem != null)
                _addChildMenuItem.Enabled = CanAdd && hasSelectedRow;
        }

        protected override IList<SimpleCatalogItem> LoadActiveRows()
        {
            if (!CanView)
                return new List<SimpleCatalogItem>();
            List<BookingMethodRow> rows = _repo.LoadAll();
            return FlattenHierarchy(rows);
        }

        /// <summary>
        /// Xếp thứ tự cây cha rồi con (trong cùng cấp giữ nguyên thứ tự SORTORDER, NAME từ LoadAll);
        /// dòng có cha không còn dùng (rỗng, đã xóa hoặc trong thùng rác) hiện ở cấp gốc (IndentLevel = 0).
        /// </summary>
        private static List<SimpleCatalogItem> FlattenHierarchy(List<BookingMethodRow> rows)
        {
            var result = new List<SimpleCatalogItem>(rows.Count);
            if (rows.Count == 0)
                return result;

            var activeIds = new HashSet<string>(StringComparer.Ordinal);
            foreach (BookingMethodRow r in rows)
                if (!string.IsNullOrEmpty(r.Id))
                    activeIds.Add(r.Id);

            var byParent = new Dictionary<string, List<BookingMethodRow>>(StringComparer.Ordinal);
            foreach (BookingMethodRow r in rows)
            {
                string key = string.IsNullOrEmpty(r.ParentId)
                    || string.Equals(r.ParentId, r.Id, StringComparison.Ordinal)
                    || !activeIds.Contains(r.ParentId)
                    ? ""
                    : r.ParentId;
                List<BookingMethodRow> list;
                if (!byParent.TryGetValue(key, out list))
                    byParent[key] = list = new List<BookingMethodRow>();
                list.Add(r);
            }

            var seen = new HashSet<string>(StringComparer.Ordinal);
            AppendChildren(result, "", byParent, seen, 0);
            foreach (BookingMethodRow r in rows)
            {
                if (!string.IsNullOrEmpty(r.Id) && seen.Add(r.Id))
                    result.Add(new SimpleCatalogItem { Id = r.Id, Name = r.Name ?? "", ImageId = r.ImageId, IndentLevel = 0 });
            }
            return result;
        }

        private static void AppendChildren(
            List<SimpleCatalogItem> result,
            string parentKey,
            Dictionary<string, List<BookingMethodRow>> byParent,
            HashSet<string> seen,
            int depth)
        {
            List<BookingMethodRow> kids;
            if (depth > 32 || !byParent.TryGetValue(parentKey, out kids))
                return;
            foreach (BookingMethodRow m in kids)
            {
                if (string.IsNullOrEmpty(m.Id) || !seen.Add(m.Id))
                    continue;
                result.Add(new SimpleCatalogItem
                {
                    Id = m.Id,
                    Name = m.Name ?? "",
                    ImageId = m.ImageId,
                    IndentLevel = depth
                });
                AppendChildren(result, m.Id, byParent, seen, depth + 1);
            }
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

        private void AddChild()
        {
            string parentId = SelectedId;
            if (!CanAdd || string.IsNullOrEmpty(parentId))
                return;
            BookingMethodRow parent;
            try
            {
                parent = _repo.Load(parentId);
            }
            catch (DataAccessException ex)
            {
                ShowWarning("Không tải được dữ liệu: " + ex.Message, true);
                return;
            }
            if (parent == null)
            {
                ShowWarning(BookingMethodRepository.Gone, false);
                Reload(null);
                return;
            }
            OpenMethodEditDialog(null, parent, delegate(string savedId) { Reload(savedId); });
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
                    ShowWarning("Không tải được dữ liệu: " + ex.Message, true);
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
