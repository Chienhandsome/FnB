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
    /// Danh mục Nhóm khách hàng (DNHOMKHACHHANG — cây cha-con thụt cấp), mở trong <see cref="CatalogHostDialog"/>
    /// cỡ gọn từ nút "Danh mục" cạnh ô chọn Nhóm khách hàng (docs/specs/danh-muc-hop-thoai/index.md Đợt 4).
    /// Quyền theo <see cref="CustomerRules"/>; hỗ trợ mở chỉ đọc khi chỉ có quyền Xem.
    /// </summary>
    internal sealed class CustomerGroupCatalogView : HierarchicalCatalogView
    {
        public const string CatalogTitle = "Nhóm khách hàng";
        public const string CatalogSubtitle = "Cho phép bạn quản lý và chỉnh sửa danh mục nhóm khách hàng";

        private readonly CustomerGroupRepository _repo;

        internal Func<CustomerGroupEditDialog, DialogResult> EditDialogOpenerForTest { get; set; }
        internal static Func<IWin32Window, CatalogHostDialog, DialogResult> HostDialogOpenerForTest { get; set; }

        public CustomerGroupCatalogView(UserSession session)
            : base(session)
        {
            _repo = new CustomerGroupRepository(Session.DatabasePath);
            InitializeCatalog();
        }

        protected override string CatalogKindName { get { return CatalogTitle; } }
        protected override string NameColumnHeader { get { return "Tên nhóm khách hàng"; } }
        protected override bool CanView { get { return CustomerRules.Can(Session, RoleModes.View); } }
        protected override bool CanAdd { get { return CustomerRules.Can(Session, RoleModes.Add); } }
        protected override bool CanEdit { get { return CustomerRules.Can(Session, RoleModes.Edit); } }
        protected override bool CanRemove { get { return CustomerRules.Can(Session, RoleModes.Remove); } }

        internal static CatalogHostDialog CreateHostDialog(UserSession session, IWin32Window owner = null)
        {
            return CreateHostDialogForView(
                new CustomerGroupCatalogView(session),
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
            List<CustomerGroupRow> rows = _repo.LoadAll();
            return FlattenHierarchy(rows, r => r.Id, r => r.ParentId, r => r.Name, r => r.ImageId);
        }

        protected override IList<LookupItem> LoadRecycledRows()
        {
            if (!CanView)
                return new List<LookupItem>();
            List<CustomerGroupRow> rows = _repo.LoadRecycled();
            var items = new List<LookupItem>(rows.Count);
            foreach (CustomerGroupRow r in rows)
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
            CustomerGroupRow parent = LoadRowSafe(parentId);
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
                CustomerGroupRow viewRow = LoadRowSafe(id);
                if (viewRow != null)
                    OpenGroupEditDialog(viewRow, null, true, null);
                return;
            }
            if (string.IsNullOrEmpty(id) ? !CanAdd : !CanEdit)
                return;
            CustomerGroupRow existing = null;
            if (!string.IsNullOrEmpty(id))
            {
                existing = LoadRowSafe(id);
                if (existing == null)
                    return;
            }
            OpenGroupEditDialog(existing, null, false, onSaved);
        }

        private CustomerGroupRow LoadRowSafe(string id)
        {
            CustomerGroupRow row;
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
                ShowWarning("Nhóm khách hàng không còn tồn tại.", false);
                Reload(null);
                return null;
            }
            return row;
        }

        private void OpenGroupEditDialog(CustomerGroupRow existing, string parentId, bool readOnly, Action<string> onSaved)
        {
            using (var dlg = new CustomerGroupEditDialog(Session, existing, parentId, readOnly))
                ShowSaveAwareDialog(dlg, readOnly, d => d.SavedId, EditDialogOpenerForTest, onSaved);
        }

        protected override string MoveToRecycle(string id)
        {
            if (!CanRemove)
                return "Bạn không có quyền xóa dữ liệu.";
            return _repo.MoveToRecycle(
                id,
                ActorId,
                name => AuditText.CustomerGroupRecycledEntries(Session.DatabasePath, Session, id, name));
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
            CustomerGroupDeleteResult res = _repo.Delete(
                id,
                name => AuditText.CustomerGroupDeletedEntries(Session.DatabasePath, Session, id, name));
            return res.Ok ? null : res.ErrorMessage;
        }
    }
}
