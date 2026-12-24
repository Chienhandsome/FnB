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
    /// Danh mục Nhóm thẻ trả trước (DNHOMTHETRATRUOC — cây cha-con thụt cấp), mở trong <see cref="CatalogHostDialog"/>
    /// cỡ gọn từ nút "Danh mục" cạnh ô chọn Nhóm thẻ trả trước (docs/specs/danh-muc-hop-thoai/index.md Đợt 4).
    /// Quyền và nghiệp vụ đi qua <see cref="PrepaidCardGroupService"/>; hỗ trợ mở chỉ đọc khi chỉ có quyền Xem.
    /// </summary>
    internal sealed class PrepaidCardGroupCatalogView : HierarchicalCatalogView
    {
        public const string CatalogTitle = "Nhóm thẻ trả trước";
        public const string CatalogSubtitle = "Cho phép bạn quản lý và chỉnh sửa danh mục nhóm thẻ trả trước";

        private readonly PrepaidCardGroupService _service;

        internal Func<PrepaidCardGroupEditDialog, DialogResult> EditDialogOpenerForTest { get; set; }
        internal static Func<IWin32Window, CatalogHostDialog, DialogResult> HostDialogOpenerForTest { get; set; }

        public PrepaidCardGroupCatalogView(UserSession session)
            : base(session)
        {
            _service = new PrepaidCardGroupService(Session);
            InitializeCatalog();
        }

        protected override string CatalogKindName { get { return CatalogTitle; } }
        protected override string NameColumnHeader { get { return "Tên nhóm thẻ trả trước"; } }
        protected override bool CanView { get { return _service.CanView; } }
        protected override bool CanAdd { get { return _service.CanAdd; } }
        protected override bool CanEdit { get { return _service.CanEdit; } }
        protected override bool CanRemove { get { return _service.CanRemove; } }

        internal static CatalogHostDialog CreateHostDialog(UserSession session, IWin32Window owner = null)
        {
            return CreateHostDialogForView(
                new PrepaidCardGroupCatalogView(session),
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
            List<PrepaidCardGroupRow> rows = _service.LoadAll();
            return FlattenHierarchy(rows, r => r.Id, r => r.ParentId, r => r.Name, r => r.ImageId);
        }

        protected override IList<LookupItem> LoadRecycledRows()
        {
            if (!CanView)
                return new List<LookupItem>();
            List<PrepaidCardGroupRow> rows = _service.LoadRecycled();
            var items = new List<LookupItem>(rows.Count);
            foreach (PrepaidCardGroupRow r in rows)
                items.Add(new LookupItem { Id = r.Id, Name = r.Name ?? "" });
            return items;
        }

        protected override string LoadDefaultId()
        {
            return _service.LoadDefaultId();
        }

        protected override void SaveDefaultId(string id)
        {
            _service.SaveDefaultId(id);
        }

        protected override void OpenAddChildDialog(string parentId, Action<string> onSaved)
        {
            PrepaidCardGroupRow parent = LoadRowSafe(parentId);
            if (parent == null)
                return;
            OpenGroupEditDialog(null, parentId, false, onSaved);
        }

        protected override void OpenEditDialog(string id, bool readOnly, Action<string> onSaved)
        {
            if (readOnly)
            {
                if (!CanView || string.IsNullOrEmpty(id))
                    return;
                PrepaidCardGroupRow viewRow = LoadRowSafe(id);
                if (viewRow != null)
                    OpenGroupEditDialog(viewRow, null, true, null);
                return;
            }
            if (string.IsNullOrEmpty(id) ? !CanAdd : !CanEdit)
                return;
            PrepaidCardGroupRow existing = null;
            if (!string.IsNullOrEmpty(id))
            {
                existing = LoadRowSafe(id);
                if (existing == null)
                    return;
            }
            OpenGroupEditDialog(existing, null, false, onSaved);
        }

        private PrepaidCardGroupRow LoadRowSafe(string id)
        {
            PrepaidCardGroupRow row;
            try
            {
                row = _service.LoadById(id);
            }
            catch (DataAccessException ex)
            {
                ShowWarning("Không tải được dữ liệu: " + UserError.Text(ex), true);
                return null;
            }
            if (row == null || row.Status != RecycleBin.ActiveStatus)
            {
                ShowWarning(PrepaidCardText.GroupNotFound, false);
                Reload(null);
                return null;
            }
            return row;
        }

        private void OpenGroupEditDialog(PrepaidCardGroupRow existing, string parentId, bool readOnly, Action<string> onSaved)
        {
            using (var dlg = new PrepaidCardGroupEditDialog(Session, existing, parentId, readOnly))
                ShowSaveAwareDialog(dlg, readOnly, d => d.SavedId, EditDialogOpenerForTest, onSaved);
        }

        protected override string MoveToRecycle(string id)
        {
            return _service.MoveToRecycle(id);
        }

        protected override string RestoreFromRecycle(string id)
        {
            return _service.Restore(id);
        }

        protected override string DeletePermanently(string id)
        {
            PrepaidCardGroupDeleteResult res = _service.Delete(id);
            return res.Ok ? null : res.ErrorMessage;
        }
    }
}
