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
    /// <summary>Cây lý do thu chi bên trái và tab liên quan dưới lưới của danh mục phiếu thu, chi.</summary>
    internal sealed partial class VoucherListView
    {
        private readonly FilterTree _groupTree = new FilterTree();
        private readonly HashSet<string> _systemReasonIds = new HashSet<string>(StringComparer.Ordinal);
        private DetailTabsHost _detail;

        internal FilterTree GroupTreeForTest { get { return _groupTree; } }

        private void BuildReasonTree(Label title, Control filters)
        {
            _groupTree.SetPermissions(
                VoucherRules.CanReasonCatalog(_session, RoleModes.Add),
                VoucherRules.CanReasonCatalog(_session, RoleModes.Edit),
                VoucherRules.CanReasonCatalog(_session, RoleModes.Remove));
            _groupTree.CanDeleteItem = delegate(string id) { return !_systemReasonIds.Contains(id); };
            _groupTree.GroupChanged += delegate { if (!_loading) Reload(); };
            _groupTree.AddRequested += delegate { EditReasonFromTree(null); };
            _groupTree.EditRequested += delegate { EditReasonFromTree(_groupTree.GroupId); };
            _groupTree.DeleteRequested += delegate { DeleteReasonFromTree(_groupTree.GroupId); };
            _groupTree.RefreshRequested += delegate { LoadReasonTree(); Reload(); };
            title.Text = "Lý do thu chi";
            FilterTree.Arrange(_split.Panel1, title, filters, _groupTree);
            LoadReasonTree();
        }

        /// <summary>Mọi lý do đang dùng, không lọc theo thu hay chi (như app gốc).</summary>
        private void LoadReasonTree()
        {
            var items = new List<LookupItem>();
            _systemReasonIds.Clear();
            try
            {
                foreach (CashReasonRow r in new CashReasonRepository(_session.DatabasePath).LoadAll())
                {
                    items.Add(new LookupItem { Id = r.Id, Name = r.Name });
                    if (r.IsSystem && !string.IsNullOrEmpty(r.Id))
                        _systemReasonIds.Add(r.Id);
                }
            }
            catch (DataAccessException)
            {
                // Cây chỉ còn "Tất cả" và "Chưa thiết lập" nếu lỗi đọc.
            }
            _groupTree.SetItems(items);
        }

        private void EditReasonFromTree(string reasonId)
        {
            using (var dlg = new CashReasonEditDialog(_session, reasonId, false))
            {
                dlg.Saved += delegate
                {
                    LoadReasonTree();
                    Reload();
                };
                dlg.ShowDialog(FindForm());
            }
        }

        private void DeleteReasonFromTree(string reasonId)
        {
            if (string.IsNullOrEmpty(reasonId) || _systemReasonIds.Contains(reasonId))
                return;
            if (!VoucherRules.CanReasonCatalog(_session, RoleModes.Remove))
                return;
            if (!SuppressPopup && !Msg.Confirm(this, VoucherConstants.DeleteConfirm))
                return;
            SimpleCatalogDeleteResult res;
            try
            {
                res = new CashReasonRepository(_session.DatabasePath).Delete(
                    reasonId,
                    name => AuditText.CashReasonDeletedEntries(_session.DatabasePath, _session, reasonId, name));
            }
            catch (DataAccessException ex)
            {
                if (!SuppressPopup)
                    Msg.Warning(this, "Không xóa được dữ liệu: " + ex.Message);
                return;
            }
            if (!res.Ok)
            {
                if (!SuppressPopup)
                    Msg.Warning(this, res.ErrorMessage);
                return;
            }
            LoadReasonTree();
            Reload();
        }
    }
}
