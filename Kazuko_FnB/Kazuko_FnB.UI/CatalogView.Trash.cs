using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.UI.Controls;

namespace Kazuko_FnB.UI
{
    /// <summary>
    /// Nút "Thùng rác" cuối cây nhóm (docs/specs/thung-rac-danh-muc.md §3, kiểu danh mục có cây):
    /// chọn nút này thì lưới hiện bản ghi STATUS = -30; Xóa = xóa vĩnh viễn; menu chuột phải Khôi phục / Xóa vĩnh viễn.
    /// Mỗi chế độ bật bằng <see cref="SupportsTreeTrash"/> và nạp dữ liệu theo <see cref="_trashShown"/>.
    /// </summary>
    internal sealed partial class CatalogView
    {
        /// <summary>Tag của nút "Thùng rác" (không trùng ID GUID nào).</summary>
        internal const string TrashTag = "\u0001trash";

        /// <summary>Lưới đang hiện bản ghi trong thùng rác.</summary>
        private bool _trashShown;

        private readonly ThemedContextMenu _trashGridMenu = new ThemedContextMenu();
        private bool _trashMenuBuilt;

        internal bool TrashShownForTest { get { return _trashShown; } }
        internal bool SuppressTrashConfirmForTest { get; set; }

        private bool ConfirmTrash(string text)
        {
            return SuppressTrashConfirmForTest || Msg.Confirm(this, text);
        }

        /// <summary>Chế độ danh mục có nút "Thùng rác" cuối cây nhóm.</summary>
        private bool SupportsTreeTrash
        {
            get
            {
                return _customerMode || _productMode || _roomMode
                    || _employeeMode || _supplierMode || _warehouseMode || _storeMode
                    || _shiftMode || _reasonMode || _bankAccountMode
                    || _promotionMode || _giftVoucherMode || _prepaidCardMode || _wifiPasswordMode;
            }
        }

        private bool IsTrashNodeSelected
        {
            get { return _tree.SelectedNode != null && (_tree.SelectedNode.Tag as string) == TrashTag; }
        }

        /// <summary>Xóa vĩnh viễn: tạm chỉ quản trị (spec §3, chưa xác minh quyền gốc).</summary>
        private static bool CanDeletePermanently
        {
            get { return AppSession.Current != null && AppSession.Current.IsAdmin; }
        }

        private static string ActorId
        {
            get { return AppSession.Current == null ? null : AppSession.Current.UserId; }
        }

        /// <summary>Gọi trong <c>BuildTree</c>: thêm nút "Thùng rác" cuối cây (cùng cấp "Chưa thiết lập").</summary>
        private void AddTrashNode(TreeNode root)
        {
            if (SupportsTreeTrash)
                root.Nodes.Add(new TreeNode(RecycleText.TrashNodeTitle) { Tag = TrashTag });
        }

        /// <summary>
        /// Gọi đầu <c>AfterSelect</c> của cây: chuyển giữa dữ liệu đang dùng và thùng rác khi cần.
        /// Trả true nếu đã nạp lại lưới.
        /// </summary>
        private bool SyncTrashView()
        {
            if (_loading)
                return false;
            bool want = SupportsTreeTrash && IsTrashNodeSelected;
            if (want == _trashShown)
                return false;
            _trashShown = want;
            if (_customerMode)
                ReloadCustomerRowsForTrash();
            else if (_productMode)
                ReloadProductRowsForTrash();
            else if (_roomMode)
                ReloadRoomRowsForTrash();
            else if (_employeeMode)
                ReloadEmployeeRowsForTrash();
            else if (_supplierMode)
                ReloadSupplierRowsForTrash();
            else if (_warehouseMode)
                ReloadWarehouseRowsForTrash();
            else if (_storeMode)
                ReloadStoreRowsForTrash();
            else if (_shiftMode)
                ReloadShiftRowsForTrash();
            else if (_reasonMode)
                ReloadReasonRowsForTrash();
            else if (_bankAccountMode)
                ReloadBankAccountRowsForTrash();
            else if (_promotionMode)
                ReloadPromotionRowsForTrash();
            else if (_giftVoucherMode)
                ReloadGiftVoucherRowsForTrash();
            else if (_prepaidCardMode)
                ReloadPrepaidCardRowsForTrash();
            else if (_wifiPasswordMode)
                ReloadWifiPasswordRowsForTrash();
            return true;
        }

        /// <summary>Danh mục đang hiện thùng rác thì Xóa/Shift+Delete đều là xóa vĩnh viễn.</summary>
        private bool HandleTrashDeleteKey(Keys keyData)
        {
            if (HandleGroupTreeDeleteKey(keyData))
                return true;
            if (!SupportsTreeTrash)
                return false;
            if (keyData == (Keys.Shift | Keys.Delete) || (keyData == Keys.Delete && _trashShown))
            {
                if (!_tree.Focused)
                {
                    DeleteSelectedPermanently();
                    return true;
                }
            }
            return false;
        }

        /// <summary>Menu chuột phải khi đang ở thùng rác.</summary>
        private void ShowTrashGridMenu(System.Drawing.Point location)
        {
            if (!_trashMenuBuilt)
            {
                _trashMenuBuilt = true;
                _trashGridMenu.AddItem(RecycleText.RestoreMenu, delegate { RestoreSelectedFromTrash(); });
                _trashGridMenu.AddSeparator();
                _trashGridMenu.AddItem("Làm mới", delegate { Reload(); });
                _trashGridMenu.AddItem("Sao chép ô", delegate { CopyCell(); });
                _trashGridMenu.AddSeparator();
                _trashGridMenu.AddItem(RecycleText.PermanentDeleteMenu, delegate { DeleteSelectedPermanently(); });
            }
            bool hasRow = _grid.CurrentRow != null;
            foreach (ToolStripItem item in _trashGridMenu.Items)
            {
                var mi = item as ToolStripMenuItem;
                if (mi == null)
                    continue;
                if (mi.Text == RecycleText.RestoreMenu)
                    mi.Enabled = hasRow && _canRemove;
                else if (mi.Text == RecycleText.PermanentDeleteMenu)
                    mi.Enabled = hasRow && _canRemove && CanDeletePermanently;
            }
            _trashGridMenu.Show(_grid, location);
        }

        private void RestoreSelectedFromTrash()
        {
            if (_customerMode)
                RestoreCustomerFromTrash();
            else if (_productMode)
                RestoreProductFromTrash();
            else if (_roomMode)
                RestoreRoomFromTrash();
            else if (_employeeMode)
                RestoreEmployeeFromTrash();
            else if (_supplierMode)
                RestoreSupplierFromTrash();
            else if (_warehouseMode)
                RestoreWarehouseFromTrash();
            else if (_storeMode)
                RestoreStoreFromTrash();
            else if (_shiftMode)
                RestoreShiftFromTrash();
            else if (_reasonMode)
                RestoreReasonFromTrash();
            else if (_bankAccountMode)
                RestoreBankAccountFromTrash();
            else if (_promotionMode)
                RestorePromotionFromTrash();
            else if (_giftVoucherMode)
                RestoreGiftVoucherFromTrash();
            else if (_prepaidCardMode)
                RestorePrepaidCardFromTrash();
            else if (_wifiPasswordMode)
                RestoreWifiPasswordFromTrash();
        }

        private void DeleteSelectedPermanently()
        {
            if (_customerMode)
                DeleteCustomerPermanently();
            else if (_productMode)
                DeleteProductPermanently();
            else if (_roomMode)
                DeleteRoomPermanently();
            else if (_employeeMode)
                DeleteEmployeePermanently();
            else if (_supplierMode)
                DeleteSupplierPermanently();
            else if (_warehouseMode)
                DeleteWarehousePermanently();
            else if (_storeMode)
                DeleteStorePermanently();
            else if (_shiftMode)
                DeleteShiftPermanently();
            else if (_reasonMode)
                DeleteReasonPermanently();
            else if (_bankAccountMode)
                DeleteBankAccountPermanently();
            else if (_promotionMode)
                DeletePromotionPermanently();
            else if (_giftVoucherMode)
                DeleteGiftVoucherPermanently();
            else if (_prepaidCardMode)
                DeletePrepaidCardPermanently();
            else if (_wifiPasswordMode)
                DeleteWifiPasswordPermanently();
        }
    }
}
