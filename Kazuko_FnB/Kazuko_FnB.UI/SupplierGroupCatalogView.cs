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
    /// Danh mục Nhóm nhà cung cấp (DNHOMNHACUNGCAP — cây cha-con thụt cấp), mở trong <see cref="CatalogHostDialog"/>
    /// cỡ gọn từ nút "Danh mục" cạnh ô chọn Nhóm nhà cung cấp (docs/specs/danh-muc-hop-thoai/index.md Đợt 4).
    /// Quyền và nghiệp vụ đi qua <see cref="SupplierGroupService"/>; hỗ trợ mở chỉ đọc khi chỉ có quyền Xem.
    /// </summary>
    internal sealed class SupplierGroupCatalogView : HierarchicalCatalogView
    {
        public const string CatalogTitle = "Nhóm nhà cung cấp";
        public const string CatalogSubtitle = "Cho phép bạn quản lý và chỉnh sửa danh mục nhóm nhà cung cấp";

        private readonly SupplierGroupService _service;

        internal Func<SupplierGroupEditDialog, DialogResult> EditDialogOpenerForTest { get; set; }
        internal static Func<IWin32Window, CatalogHostDialog, DialogResult> HostDialogOpenerForTest { get; set; }

        public SupplierGroupCatalogView(UserSession session)
            : base(session)
        {
            _service = new SupplierGroupService(Session);
            InitializeCatalog();
        }

        protected override string CatalogKindName { get { return CatalogTitle; } }
        protected override string NameColumnHeader { get { return "Tên nhóm nhà cung cấp"; } }
        protected override bool CanView { get { return _service.CanView; } }
        protected override bool CanAdd { get { return _service.CanAdd; } }
        protected override bool CanEdit { get { return _service.CanEdit; } }
        protected override bool CanRemove { get { return _service.CanRemove; } }

        internal static CatalogHostDialog CreateHostDialog(UserSession session, IWin32Window owner = null)
        {
            return CreateHostDialogForView(
                new SupplierGroupCatalogView(session),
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
            List<SupplierGroupRow> rows = _service.LoadAll();
            return FlattenHierarchy(rows, r => r.Id, r => r.ParentId, r => r.Name, r => r.ImageId);
        }

        protected override IList<LookupItem> LoadRecycledRows()
        {
            if (!CanView)
                return new List<LookupItem>();
            List<SupplierGroupRow> rows = _service.LoadRecycled();
            var items = new List<LookupItem>(rows.Count);
            foreach (SupplierGroupRow r in rows)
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
            SupplierGroupRow parent = LoadRowSafe(parentId);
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
                SupplierGroupRow viewRow = LoadRowSafe(id);
                if (viewRow != null)
                    OpenGroupEditDialog(viewRow, null, true, null);
                return;
            }
            if (string.IsNullOrEmpty(id) ? !CanAdd : !CanEdit)
                return;
            SupplierGroupRow existing = null;
            if (!string.IsNullOrEmpty(id))
            {
                existing = LoadRowSafe(id);
                if (existing == null)
                    return;
            }
            OpenGroupEditDialog(existing, null, false, onSaved);
        }

        private SupplierGroupRow LoadRowSafe(string id)
        {
            SupplierGroupRow row;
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
                ShowWarning(SupplierText.GroupNotFound, false);
                Reload(null);
                return null;
            }
            return row;
        }

        private void OpenGroupEditDialog(SupplierGroupRow existing, string parentId, bool readOnly, Action<string> onSaved)
        {
            using (var dlg = new SupplierGroupEditDialog(Session, existing, parentId, readOnly))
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
            SupplierGroupDeleteResult res = _service.Delete(id);
            return res.Ok ? null : res.ErrorMessage;
        }
    }
}
