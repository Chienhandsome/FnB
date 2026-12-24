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
    /// Danh mục Nhóm mặt hàng (DNHOMMATHANG — cây cha-con thụt cấp), mở trong <see cref="CatalogHostDialog"/>
    /// cỡ gọn từ nút "Danh mục" cạnh ô chọn Nhóm mặt hàng (docs/specs/danh-muc-hop-thoai/index.md Đợt 4).
    /// Quyền theo Danh mục mặt hàng (<see cref="ProductText.FunctionName"/>); chỉ Xem không mở hộp sửa.
    /// </summary>
    internal sealed class ProductGroupCatalogView : HierarchicalCatalogView
    {
        public const string CatalogTitle = "Nhóm mặt hàng";
        public const string CatalogSubtitle = "Cho phép bạn quản lý và chỉnh sửa danh mục nhóm mặt hàng";

        private readonly ProductGroupRepository _repo;

        internal Func<ProductGroupEditDialog, DialogResult> EditDialogOpenerForTest { get; set; }
        internal static Func<IWin32Window, CatalogHostDialog, DialogResult> HostDialogOpenerForTest { get; set; }

        public ProductGroupCatalogView(UserSession session)
            : base(session)
        {
            _repo = new ProductGroupRepository(Session.DatabasePath);
            InitializeCatalog();
        }

        protected override string CatalogKindName { get { return CatalogTitle; } }
        protected override string NameColumnHeader { get { return "Tên nhóm mặt hàng"; } }
        protected override bool CanView { get { return AppSession.Can(Session, ProductText.FunctionName, RoleModes.View); } }
        protected override bool CanAdd { get { return AppSession.Can(Session, ProductText.FunctionName, RoleModes.Add); } }
        protected override bool CanEdit { get { return AppSession.Can(Session, ProductText.FunctionName, RoleModes.Edit); } }
        protected override bool CanRemove { get { return AppSession.Can(Session, ProductText.FunctionName, RoleModes.Remove); } }
        protected override bool SupportsReadOnlyOpen { get { return false; } }

        internal static CatalogHostDialog CreateHostDialog(UserSession session, IWin32Window owner = null)
        {
            return CreateHostDialogForView(
                new ProductGroupCatalogView(session),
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
            List<ProductGroupRow> rows = _repo.LoadAll();
            return FlattenHierarchy(rows, r => r.Id, r => r.ParentId, r => r.Name, r => r.ImageId);
        }

        protected override IList<LookupItem> LoadRecycledRows()
        {
            if (!CanView)
                return new List<LookupItem>();
            List<ProductGroupRow> rows = _repo.LoadRecycled();
            var items = new List<LookupItem>(rows.Count);
            foreach (ProductGroupRow r in rows)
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

        protected override void OpenAddChildDialog(string parentId, Action<string> onSaved)
        {
            ProductGroupRow parent = LoadRowSafe(parentId);
            if (parent == null)
                return;
            OpenGroupEditDialog(null, parentId, onSaved);
        }

        protected override void OpenEditDialog(string id, bool readOnly, Action<string> onSaved)
        {
            if (readOnly)
                return;
            if (string.IsNullOrEmpty(id) ? !CanAdd : !CanEdit)
                return;
            ProductGroupRow existing = null;
            if (!string.IsNullOrEmpty(id))
            {
                existing = LoadRowSafe(id);
                if (existing == null)
                    return;
            }
            OpenGroupEditDialog(existing, null, onSaved);
        }

        private ProductGroupRow LoadRowSafe(string id)
        {
            ProductGroupRow row;
            try
            {
                row = _repo.Load(id);
            }
            catch (DataAccessException ex)
            {
                ShowWarning("Không tải được dữ liệu: " + UserError.Text(ex), true);
                return null;
            }
            if (row == null || row.Status != RecycleBin.ActiveStatus)
            {
                ShowWarning("Nhóm mặt hàng không còn tồn tại.", false);
                Reload(null);
                return null;
            }
            return row;
        }

        private void OpenGroupEditDialog(ProductGroupRow existing, string parentId, Action<string> onSaved)
        {
            using (var dlg = new ProductGroupEditDialog(Session, existing, parentId))
                ShowSaveAwareDialog(dlg, false, d => d.SavedId, EditDialogOpenerForTest, onSaved);
        }

        protected override string MoveToRecycle(string id)
        {
            if (!CanRemove)
                return "Bạn không có quyền xóa dữ liệu.";
            return _repo.MoveToRecycle(
                id,
                ActorId,
                name => AuditText.ProductGroupRecycledEntries(Session.DatabasePath, Session, id, name));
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
                name => AuditText.ProductGroupDeletedEntries(Session.DatabasePath, Session, id, name));
        }
    }
}
