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
    /// Thùng rác nhóm và khu vực trên cây trái của <see cref="CatalogView"/>
    /// (docs/specs/thung-rac-nhom.md §2–§3): áp cho 7 bảng nhóm
    /// (DNHOMMATHANG, DKHUVUC, DNHOMKHACHHANG, DNHOMNHACUNGCAP, DNHOMVOUCHER, DNHOMTHETRATRUOC, DNHOMWIFI).
    /// Xóa thường / nút Xóa thanh cây / phím Delete trên cây -> chuyển vào thùng rác (giữ luật chặn còn mục/nhóm con đang dùng);
    /// Shift+Delete trên cây -> xóa vĩnh viễn (chỉ quản trị); mục menu cây "Thùng rác" -> mở <see cref="RecycleBinDialog"/>.
    /// </summary>
    internal sealed partial class CatalogView
    {
        internal string LastGroupTrashMessageForTest { get; private set; }

        internal ThemedContextMenu ActiveGroupTreeMenuForTest
        {
            get
            {
                if (_roomMode) return _roomTreeMenu;
                if (_customerMode) return _customerTreeMenu;
                if (_supplierMode) return _supplierTreeMenu;
                if (_giftVoucherMode) return _giftVoucherTreeMenu;
                if (_prepaidCardMode) return _prepaidTreeMenu;
                if (_wifiPasswordMode) return _wifiTreeMenu;
                if (_productMode) return _treeMenu;
                return null;
            }
        }

        internal bool ProcessTreeKeyForTest(Keys keyData)
        {
            Message m = new Message();
            return ProcessCmdKey(ref m, keyData);
        }

        internal RecycleBinDialog CreateGroupTrashDialogForTest()
        {
            return CreateGroupTrashDialog();
        }

        private bool SupportsGroupTrash
        {
            get
            {
                return _productMode || _roomMode || _customerMode
                    || _supplierMode || _giftVoucherMode || _prepaidCardMode || _wifiPasswordMode;
            }
        }

        private bool SuppressGroupTrashPopup
        {
            get
            {
                if (SuppressTrashConfirmForTest)
                    return true;
                if (_customerMode) return SuppressCustomerPopupForTest;
                if (_supplierMode) return SuppressSupplierPopupForTest;
                if (_giftVoucherMode) return SuppressGiftVoucherPopupForTest;
                if (_prepaidCardMode) return SuppressPrepaidCardPopupForTest;
                if (_wifiPasswordMode) return SuppressWifiPopupForTest;
                return false;
            }
        }

        private bool HandleGroupTreeDeleteKey(Keys keyData)
        {
            if (!SupportsGroupTrash || !_tree.Focused)
                return false;
            if (_tree.SelectedNode != null && _tree.SelectedNode.IsEditing)
                return false;
            if (keyData == Keys.Delete)
            {
                MoveSelectedGroupToTrash();
                return true;
            }
            if (keyData == (Keys.Shift | Keys.Delete))
            {
                DeleteSelectedGroupPermanently();
                return true;
            }
            return false;
        }

        private void MoveSelectedGroupToTrash()
        {
            if (!SupportsGroupTrash || !_canRemove)
                return;
            string id = SelectedGroupId();
            if (string.IsNullOrEmpty(id) || id == UnsetTag || id == TrashTag)
                return;
            if (!SuppressGroupTrashPopup && !Msg.Confirm(this, RecycleText.MoveConfirm(1)))
                return;

            string error;
            try
            {
                error = ExecuteMoveGroupToRecycle(id);
            }
            catch (DataAccessException ex)
            {
                ShowGroupTrashError("Không xóa được dữ liệu: " + UserError.Text(ex));
                return;
            }
            if (error != null)
            {
                ShowGroupTrashWarning(error);
                return;
            }
            ClearGroupTrashMessage();
            Reload();
        }

        private void DeleteSelectedGroupPermanently()
        {
            if (!SupportsGroupTrash || !_canRemove)
                return;
            string id = SelectedGroupId();
            if (string.IsNullOrEmpty(id) || id == UnsetTag || id == TrashTag)
                return;
            if (!CanDeletePermanently)
            {
                ShowGroupTrashWarning(RecycleText.PermanentDeleteAdminOnly);
                return;
            }
            if (!SuppressGroupTrashPopup && !Msg.Confirm(this, RecycleText.PermanentConfirm(1)))
                return;

            string error;
            try
            {
                error = ExecuteDeleteGroupPermanently(id);
            }
            catch (DataAccessException ex)
            {
                ShowGroupTrashError("Không xóa được dữ liệu: " + UserError.Text(ex));
                return;
            }
            if (error != null)
            {
                ShowGroupTrashWarning(error);
                return;
            }
            ClearGroupTrashMessage();
            Reload();
        }

        private void OpenGroupTrash()
        {
            if (!SupportsGroupTrash || !_canRemove)
                return;
            using (RecycleBinDialog dlg = CreateGroupTrashDialog())
            {
                dlg.ShowDialog(FindForm());
                if (dlg.Changed)
                    Reload();
            }
        }

        private RecycleBinDialog CreateGroupTrashDialog()
        {
            return new RecycleBinDialog(
                GroupTrashCatalogName(),
                LoadRecycledGroupItems,
                RestoreGroupById,
                ExecuteDeleteGroupPermanently,
                _ => RecycleText.RestoreConfirm(1),
                _ => RecycleText.PermanentConfirm(1),
                _canRemove,
                _canRemove && CanDeletePermanently);
        }

        private string GroupTrashCatalogName()
        {
            if (_roomMode) return "Khu vực";
            if (_customerMode) return "Nhóm khách hàng";
            if (_supplierMode) return "Nhóm nhà cung cấp";
            if (_giftVoucherMode) return "Nhóm voucher";
            if (_prepaidCardMode) return "Nhóm thẻ trả trước";
            if (_wifiPasswordMode) return "Nhóm wifi";
            return "Nhóm mặt hàng";
        }

        private IList<LookupItem> LoadRecycledGroupItems()
        {
            var list = new List<LookupItem>();
            if (_productMode)
            {
                foreach (ProductGroupRow row in _groupRepo.LoadRecycled())
                    list.Add(new LookupItem { Id = row.Id, Name = row.Name });
            }
            else if (_roomMode)
            {
                foreach (AreaRow row in _areaRepo.LoadRecycled())
                    list.Add(new LookupItem { Id = row.Id, Name = row.Name });
            }
            else if (_customerMode)
            {
                foreach (CustomerGroupRow row in _customerGroupRepo.LoadRecycled())
                    list.Add(new LookupItem { Id = row.Id, Name = row.Name });
            }
            else if (_supplierMode)
            {
                foreach (SupplierGroupRow row in _supplierGroupService.LoadRecycled())
                    list.Add(new LookupItem { Id = row.Id, Name = row.Name });
            }
            else if (_giftVoucherMode)
            {
                foreach (GiftVoucherGroupRow row in _giftVoucherGroupService.LoadRecycled())
                    list.Add(new LookupItem { Id = row.Id, Name = row.Name });
            }
            else if (_prepaidCardMode)
            {
                foreach (PrepaidCardGroupRow row in _prepaidCardGroupService.LoadRecycled())
                    list.Add(new LookupItem { Id = row.Id, Name = row.Name });
            }
            else if (_wifiPasswordMode)
            {
                foreach (WifiGroupRow row in _wifiGroupService.LoadRecycled())
                    list.Add(new LookupItem { Id = row.Id, Name = row.Name });
            }
            return list;
        }

        private string ExecuteMoveGroupToRecycle(string id)
        {
            if (_productMode)
            {
                return _groupRepo.MoveToRecycle(
                    id,
                    ActorId,
                    name => AuditText.ProductGroupRecycledEntries(_databasePath, AppSession.Current, id, name));
            }
            if (_roomMode)
            {
                return _areaRepo.MoveToRecycle(
                    id,
                    ActorId,
                    name => AuditText.AreaRecycledEntries(_databasePath, AppSession.Current, id, name));
            }
            if (_customerMode)
            {
                return _customerGroupRepo.MoveToRecycle(
                    id,
                    ActorId,
                    name => AuditText.CustomerGroupRecycledEntries(_databasePath, AppSession.Current, id, name));
            }
            if (_supplierMode)
                return _supplierGroupService.MoveToRecycle(id);
            if (_giftVoucherMode)
                return _giftVoucherGroupService.MoveToRecycle(id);
            if (_prepaidCardMode)
                return _prepaidCardGroupService.MoveToRecycle(id);
            if (_wifiPasswordMode)
                return _wifiGroupService.MoveToRecycle(id);
            return null;
        }

        private string RestoreGroupById(string id)
        {
            if (_productMode)
                return _groupRepo.Restore(id, ActorId);
            if (_roomMode)
                return _areaRepo.Restore(id, ActorId);
            if (_customerMode)
                return _customerGroupRepo.Restore(id, ActorId);
            if (_supplierMode)
                return _supplierGroupService.Restore(id);
            if (_giftVoucherMode)
                return _giftVoucherGroupService.Restore(id);
            if (_prepaidCardMode)
                return _prepaidCardGroupService.Restore(id);
            if (_wifiPasswordMode)
                return _wifiGroupService.Restore(id);
            return null;
        }

        private string ExecuteDeleteGroupPermanently(string id)
        {
            if (_productMode)
            {
                return _groupRepo.Delete(
                    id,
                    name => AuditText.ProductGroupDeletedEntries(_databasePath, AppSession.Current, id, name));
            }
            if (_roomMode)
            {
                return _areaRepo.Delete(
                    id,
                    name => AuditText.AreaDeletedEntries(_databasePath, AppSession.Current, id, name));
            }
            if (_customerMode)
            {
                CustomerGroupDeleteResult res = _customerGroupRepo.Delete(
                    id,
                    name => AuditText.CustomerGroupDeletedEntries(_databasePath, AppSession.Current, id, name));
                return res.Ok ? null : res.ErrorMessage;
            }
            if (_supplierMode)
            {
                SupplierGroupDeleteResult res = _supplierGroupService.Delete(id);
                return res.Ok ? null : res.ErrorMessage;
            }
            if (_giftVoucherMode)
            {
                GiftVoucherGroupDeleteResult res = _giftVoucherGroupService.Delete(id);
                return res.Ok ? null : res.ErrorMessage;
            }
            if (_prepaidCardMode)
            {
                PrepaidCardGroupDeleteResult res = _prepaidCardGroupService.Delete(id);
                return res.Ok ? null : res.ErrorMessage;
            }
            if (_wifiPasswordMode)
            {
                WifiGroupDeleteResult res = _wifiGroupService.Delete(id);
                return res.Ok ? null : res.ErrorMessage;
            }
            return null;
        }

        private void ClearGroupTrashMessage()
        {
            LastGroupTrashMessageForTest = null;
            if (_customerMode) LastCustomerMessageForTest = null;
            else if (_supplierMode) LastSupplierMessageForTest = null;
            else if (_giftVoucherMode) LastGiftVoucherMessageForTest = null;
            else if (_prepaidCardMode) LastPrepaidCardMessageForTest = null;
            else if (_wifiPasswordMode) LastWifiMessageForTest = null;
        }

        private void ShowGroupTrashWarning(string message)
        {
            SetGroupTrashMessage(message);
            if (!SuppressGroupTrashPopup)
                Msg.Warning(this, message);
        }

        private void ShowGroupTrashError(string message)
        {
            SetGroupTrashMessage(message);
            if (!SuppressGroupTrashPopup)
                Msg.Error(this, message);
        }

        private void SetGroupTrashMessage(string message)
        {
            LastGroupTrashMessageForTest = message;
            if (_customerMode) LastCustomerMessageForTest = message;
            else if (_supplierMode) LastSupplierMessageForTest = message;
            else if (_giftVoucherMode) LastGiftVoucherMessageForTest = message;
            else if (_prepaidCardMode) LastPrepaidCardMessageForTest = message;
            else if (_wifiPasswordMode) LastWifiMessageForTest = message;
        }
    }
}
