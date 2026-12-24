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
            _groupTree.ShowTrashNode = _service.CanRemove;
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
            if (!SuppressPopup && !Msg.Confirm(this, RecycleText.MoveConfirm(1)))
                return;
            SimpleCatalogDeleteResult res;
            try
            {
                string actorId = _session == null ? AppSession.UserId : _session.UserId;
                res = new CashReasonRepository(_session.DatabasePath).MoveCashReasonToRecycle(
                    reasonId,
                    actorId,
                    name => AuditText.CashReasonRecycledEntries(_session.DatabasePath, _session, reasonId, name));
            }
            catch (DataAccessException ex)
            {
                ShowWarning("Không xóa được dữ liệu: " + UserError.Text(ex));
                return;
            }
            if (!res.Ok)
            {
                ShowWarning(res.ErrorMessage);
                return;
            }
            LastWarningMessageForTest = null;
            LoadReasonTree();
            Reload();
        }

        private void DeleteReasonPermanentlyFromTree(string reasonId)
        {
            if (string.IsNullOrEmpty(reasonId) || _systemReasonIds.Contains(reasonId))
                return;
            if (!VoucherRules.CanReasonCatalog(_session, RoleModes.Remove))
                return;
            bool isAdmin = (_session != null && _session.IsAdmin)
                && (AppSession.Current == null || AppSession.Current.IsAdmin);
            if (!isAdmin)
            {
                ShowWarning(RecycleText.PermanentDeleteAdminOnly);
                return;
            }
            if (!SuppressPopup && !Msg.Confirm(this, RecycleText.PermanentConfirm(1)))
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
                ShowWarning("Không xóa được dữ liệu: " + UserError.Text(ex));
                return;
            }
            if (!res.Ok)
            {
                ShowWarning(res.ErrorMessage);
                return;
            }
            LastWarningMessageForTest = null;
            LoadReasonTree();
            Reload();
        }

        internal bool ProcessTreeKeyForTest(Keys keyData)
        {
            Message m = new Message();
            return ProcessCmdKey(ref m, keyData);
        }

        private bool IsReasonTreeActive()
        {
            if (_groupTree.ContainsFocus)
                return true;
            Form form = FindForm();
            Control active = form == null ? null : form.ActiveControl;
            return active != null && (active == _groupTree || _groupTree.Contains(active));
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (IsReasonTreeActive())
            {
                if (keyData == (Keys.Shift | Keys.Delete))
                {
                    if (!_groupTree.IsTrashSelected)
                        DeleteReasonPermanentlyFromTree(_groupTree.GroupId);
                    return true;
                }
                if (keyData == Keys.Delete)
                {
                    if (!_groupTree.IsTrashSelected)
                        DeleteReasonFromTree(_groupTree.GroupId);
                    return true;
                }
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }
    }
}
