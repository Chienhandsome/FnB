using System.Windows.Forms;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.UI.Dialogs;

namespace Kazuko_FnB.UI
{
    /// <summary>Phần CRUD nhóm khách hàng (DNHOMKHACHHANG) ngay trên cây nhóm của <see cref="CatalogView"/>.</summary>
    internal sealed partial class CatalogView
    {
        private void AddCustomerGroup(string parentId)
        {
            if (!_customerMode || !_canAdd)
                return;
            if (parentId == UnsetTag || parentId == TrashTag)
                parentId = null;
            ShowCustomerGroupDialog(null, parentId, false);
        }

        private void EditCustomerGroup()
        {
            if (!_customerMode || !_canEdit)
                return;
            string id = SelectedGroupId();
            if (string.IsNullOrEmpty(id) || id == UnsetTag || id == TrashTag)
                return;
            CustomerGroupRow group = _customerGroupRepo.Load(id);
            if (group == null)
            {
                ShowCustomerWarning("Nhóm khách hàng không còn tồn tại.");
                Reload();
                return;
            }
            ShowCustomerGroupDialog(group, null, false);
        }

        /// <summary>Nhấp đôi nút nhóm trên cây: có quyền Sửa thì mở sửa; chỉ có quyền Xem thì mở chỉ đọc (§9.0.2 Q10).</summary>
        private void OpenCustomerGroupFromTree()
        {
            if (!_customerMode)
                return;
            string id = SelectedGroupId();
            if (string.IsNullOrEmpty(id) || id == UnsetTag || id == TrashTag)
                return;
            if (_canEdit)
            {
                EditCustomerGroup();
                return;
            }
            if (!_canViewCustomer)
                return;
            CustomerGroupRow group = _customerGroupRepo.Load(id);
            if (group == null)
                return;
            ShowCustomerGroupDialog(group, null, true);
        }

        private void ShowCustomerGroupDialog(CustomerGroupRow group, string parentId, bool readOnly)
        {
            using (var dlg = new CustomerGroupEditDialog(AppSession.Current, group, parentId, readOnly))
            {
                if (!readOnly)
                {
                    dlg.Saved += delegate
                    {
                        Reload();
                        SelectTreeNode(dlg.SavedId);
                    };
                }
                OpenCustomerGroupDialog(dlg);
            }
        }

        private DialogResult OpenCustomerGroupDialog(CustomerGroupEditDialog dlg)
        {
            if (CustomerGroupDialogOpenerForTest != null)
                return CustomerGroupDialogOpenerForTest(dlg);
            return dlg.ShowDialog(this);
        }

        private void DeleteCustomerGroup()
        {
            if (!_customerMode || !_canRemove)
                return;
            string id = SelectedGroupId();
            if (string.IsNullOrEmpty(id) || id == UnsetTag || id == TrashTag)
                return;
            CustomerGroupRow group = _customerGroupRepo.Load(id);
            if (group == null)
            {
                ShowCustomerWarning("Nhóm khách hàng không còn tồn tại.");
                Reload();
                return;
            }
            if (!SuppressCustomerPopupForTest && !Msg.Confirm(this, CustomerText.DeleteGroupConfirm(group.Name)))
                return;
            CustomerGroupDeleteResult res;
            try
            {
                res = _customerGroupRepo.Delete(
                    id,
                    name => AuditText.CustomerGroupDeletedEntries(_databasePath, AppSession.Current, id, name));
            }
            catch (DataAccessException ex)
            {
                ShowCustomerError("Không xóa được dữ liệu: " + ex.Message);
                return;
            }
            if (!res.Ok)
            {
                ShowCustomerWarning(res.ErrorMessage);
                return;
            }
            LastCustomerMessageForTest = null;
            Reload();
        }

        private void RenameSelectedCustomerGroup()
        {
            if (!_customerMode || !_canEdit)
                return;
            string id = SelectedGroupId();
            if (string.IsNullOrEmpty(id) || id == UnsetTag || id == TrashTag)
                return;
            if (_tree.SelectedNode != null)
                _tree.SelectedNode.BeginEdit();
        }

        private void RenameCustomerGroupLabel(NodeLabelEditEventArgs e)
        {
            if (e.Label == null || e.Node == null)
                return;
            string id = e.Node.Tag as string;
            if (string.IsNullOrEmpty(id) || id == UnsetTag || id == TrashTag)
            {
                e.CancelEdit = true;
                return;
            }
            if (string.IsNullOrWhiteSpace(e.Label))
            {
                ShowCustomerWarning(CustomerText.GroupNameEmpty);
                e.CancelEdit = true;
                return;
            }
            CustomerGroupRow group = _customerGroupRepo.Load(id);
            if (group == null)
            {
                e.CancelEdit = true;
                return;
            }
            group.Name = e.Label;
            CustomerGroupSaveResult res;
            try
            {
                res = _customerGroupRepo.Save(
                    group,
                    AppSession.UserId ?? "admin",
                    savedId => AuditText.CustomerGroupSavedEntries(_databasePath, AppSession.Current, false, savedId, group.Name));
            }
            catch (DataAccessException ex)
            {
                ShowCustomerError("Không ghi được dữ liệu: " + ex.Message);
                e.CancelEdit = true;
                return;
            }
            if (!res.Ok)
            {
                ShowCustomerWarning(res.ErrorMessage);
                e.CancelEdit = true;
                return;
            }
            Reload();
            SelectTreeNode(id);
        }

        private void TreeNodeMouseDoubleClick(object sender, TreeNodeMouseClickEventArgs e)
        {
            if ((!_customerMode && !_supplierMode && !_giftVoucherMode && !_wifiPasswordMode && !_prepaidCardMode && !_employeeMode
                 && !_productMode && !_roomMode) || e.Node == null)
                return;
            string id = e.Node.Tag as string;
            if (string.IsNullOrEmpty(id) || id == UnsetTag || id == TrashTag)
                return;
            _tree.SelectedNode = e.Node;
            if (_productMode)
                EditGroup();
            else if (_roomMode)
                EditArea();
            else if (_supplierMode)
                OpenSupplierGroupFromTree();
            else if (_giftVoucherMode)
                OpenGiftVoucherGroupFromTree();
            else if (_wifiPasswordMode)
                OpenWifiGroupFromTree();
            else if (_prepaidCardMode)
                OpenPrepaidCardGroupFromTree();
            else if (_employeeMode)
                OpenEmployeeFolderFromTree();
            else
                OpenCustomerGroupFromTree();
        }

        private void ShowCustomerWarning(string message)
        {
            LastCustomerMessageForTest = message;
            if (!SuppressCustomerPopupForTest)
                Msg.Warning(this, message);
        }

        private void ShowCustomerError(string message)
        {
            LastCustomerMessageForTest = message;
            if (!SuppressCustomerPopupForTest)
                Msg.Error(this, message);
        }
    }
}
