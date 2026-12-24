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
    /// Danh mục Loại mặt hàng (DLOAIMATHANG, danh sách phẳng ảnh + tên), mở trong <see cref="CatalogHostDialog"/> cỡ gọn
    /// từ nút "Danh mục" cạnh ô chọn Loại mặt hàng (docs/specs/danh-muc-hop-thoai/index.md Đợt 3).
    /// Quyền theo Danh mục mặt hàng (<see cref="ProductText.FunctionName"/>); giữ nguyên hộp sửa, thùng rác, mặc định và lưu vết.
    /// </summary>
    internal sealed class ProductTypeCatalogView : SimpleCatalogView
    {
        private readonly ProductTypeRepository _repo;

        internal Func<ProductTypeEditDialog, DialogResult> EditDialogOpenerForTest { get; set; }
        internal static Func<IWin32Window, CatalogHostDialog, DialogResult> HostDialogOpenerForTest { get; set; }

        public ProductTypeCatalogView(UserSession session)
            : base(session)
        {
            _repo = new ProductTypeRepository(Session.DatabasePath);
            InitializeCatalog();
        }

        protected override string CatalogKindName { get { return ProductTypeText.Kind; } }
        protected override string NameColumnHeader { get { return "Tên loại mặt hàng"; } }
        protected override bool CanView { get { return AppSession.Can(Session, ProductText.FunctionName, RoleModes.View); } }
        protected override bool CanAdd { get { return AppSession.Can(Session, ProductText.FunctionName, RoleModes.Add); } }
        protected override bool CanEdit { get { return AppSession.Can(Session, ProductText.FunctionName, RoleModes.Edit); } }
        protected override bool CanRemove { get { return AppSession.Can(Session, ProductText.FunctionName, RoleModes.Remove); } }
        protected override bool SupportsReadOnlyOpen { get { return false; } }

        private string ActorId
        {
            get { return Session != null && !string.IsNullOrEmpty(Session.UserId) ? Session.UserId : (AppSession.UserId ?? "admin"); }
        }

        internal static CatalogHostDialog CreateHostDialog(UserSession session, IWin32Window owner = null)
        {
            return CreateHostDialogForView(
                new ProductTypeCatalogView(session),
                ProductTypeText.CatalogTitle,
                ProductTypeText.CatalogSubtitle,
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
            List<ProductTypeRow> rows = _repo.LoadAll();
            var items = new List<SimpleCatalogItem>(rows.Count);
            foreach (ProductTypeRow row in rows)
                items.Add(new SimpleCatalogItem { Id = row.Id, Name = row.Name ?? "", ImageId = row.ImageId });
            return items;
        }

        protected override IList<LookupItem> LoadRecycledRows()
        {
            if (!CanView)
                return new List<LookupItem>();
            List<ProductTypeRow> rows = _repo.LoadRecycled();
            var items = new List<LookupItem>(rows.Count);
            foreach (ProductTypeRow row in rows)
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
                return;
            if (string.IsNullOrEmpty(id) ? !CanAdd : !CanEdit)
                return;
            ProductTypeRow row = null;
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
                    ShowWarning(ProductTypeText.Gone, false);
                    Reload(null);
                    return;
                }
            }
            using (var dlg = new ProductTypeEditDialog(Session, row))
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
                deletedName => AuditText.ProductTypeRecycledEntries(Session.DatabasePath, Session, id, deletedName));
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
            return _repo.DeletePermanently(
                id,
                name => AuditText.ProductTypeDeletedEntries(Session.DatabasePath, Session, id, name));
        }
    }
}
