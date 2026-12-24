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
    /// Thùng rác phương thức đặt phòng trên cây trái của <see cref="BookingListView"/>
    /// (docs/specs/thung-rac-danh-muc.md §3): xóa thường chuyển vào thùng rác (chặn khi còn con đang dùng),
    /// Shift+Delete xóa vĩnh viễn (chỉ quản trị), nút "Thùng rác" mở <see cref="RecycleBinDialog"/>.
    /// </summary>
    internal sealed partial class BookingListView
    {
        private readonly FlatButton _folderTrash = new FlatButton
        {
            Text = "",
            Icon = IconCatalog.Named("empty_trash"),
            IconSize = 16,
            BorderWidth = 1.2f,
            AccessibleName = RecycleText.TrashNodeTitle
        };

        internal bool SuppressFolderTrashConfirmForTest { get; set; }
        internal string LastFolderWarningForTest { get; private set; }
        internal TreeView FolderTreeForTest { get { return _tree; } }
        internal FlatButton FolderDeleteButtonForTest { get { return _folderDelete; } }
        internal FlatButton FolderTrashButtonForTest { get { return _folderTrash; } }
        internal string FolderTrashTooltipForTest { get { return _treeTips.GetToolTip(_folderTrash); } }

        private static bool CanDeleteFolderPermanently
        {
            get { return AppSession.Current != null && AppSession.Current.IsAdmin; }
        }

        private void WireFolderTrashButton()
        {
            _treeTips.SetToolTip(_folderTrash, RecycleText.TrashNodeTitle);
            _folderTrash.Click += delegate { OpenFolderTrash(); };
        }

        private bool SuppressFolderPopup
        {
            get { return SuppressPopup || SuppressFolderTrashConfirmForTest; }
        }

        private void MoveSelectedFolderToTrash()
        {
            string id = SelectedFolderId();
            if (!_canRemove || id == null)
                return;
            if (!SuppressFolderPopup && !Msg.Confirm(this, RecycleText.MoveConfirm(1)))
                return;
            string error;
            try
            {
                error = _methodRepo.MoveToRecycle(
                    id,
                    AppSession.UserId,
                    deletedName => AuditText.BookingMethodRecycledEntries(_databasePath, AppSession.Current, id, deletedName));
            }
            catch (DataAccessException ex)
            {
                LastFolderWarningForTest = "Không xóa được dữ liệu: " + UserError.Text(ex);
                if (!SuppressFolderPopup)
                    Msg.Error(this, LastFolderWarningForTest);
                return;
            }
            if (error != null)
            {
                LastFolderWarningForTest = error;
                if (!SuppressFolderPopup)
                    Msg.Warning(this, error);
                return;
            }
            LastFolderWarningForTest = null;
            ReloadTree(null);
        }

        private void DeleteSelectedFolderPermanently()
        {
            string id = SelectedFolderId();
            if (!_canRemove || id == null)
                return;
            if (!CanDeleteFolderPermanently)
            {
                LastFolderWarningForTest = RecycleText.PermanentDeleteAdminOnly;
                if (!SuppressFolderPopup)
                    Msg.Warning(this, RecycleText.PermanentDeleteAdminOnly);
                return;
            }
            if (!SuppressFolderPopup && !Msg.Confirm(this, RecycleText.PermanentConfirm(1)))
                return;
            string error;
            try
            {
                error = _methodRepo.Delete(
                    id,
                    deletedName => AuditText.BookingMethodDeletedEntries(_databasePath, AppSession.Current, id, deletedName));
            }
            catch (DataAccessException ex)
            {
                LastFolderWarningForTest = "Không xóa được dữ liệu: " + UserError.Text(ex);
                if (!SuppressFolderPopup)
                    Msg.Error(this, LastFolderWarningForTest);
                return;
            }
            if (error != null)
            {
                LastFolderWarningForTest = error;
                if (!SuppressFolderPopup)
                    Msg.Warning(this, error);
                return;
            }
            LastFolderWarningForTest = null;
            ReloadTree(null);
        }

        private void OpenFolderTrash()
        {
            using (RecycleBinDialog dlg = CreateFolderTrashDialog())
            {
                dlg.ShowDialog(FindForm());
                if (dlg.Changed)
                    ReloadTree(SelectedFolderId());
            }
        }

        internal RecycleBinDialog CreateFolderTrashDialogForTest()
        {
            return CreateFolderTrashDialog();
        }

        private RecycleBinDialog CreateFolderTrashDialog()
        {
            return new RecycleBinDialog(
                "Phương thức đặt",
                LoadRecycledFolderItems,
                id => _methodRepo.Restore(id, AppSession.UserId),
                id => _methodRepo.Delete(
                    id, deletedName => AuditText.BookingMethodDeletedEntries(_databasePath, AppSession.Current, id, deletedName)),
                _ => RecycleText.RestoreConfirm(1),
                _ => RecycleText.PermanentConfirm(1),
                _canRemove,
                _canRemove && CanDeleteFolderPermanently);
        }

        private IList<LookupItem> LoadRecycledFolderItems()
        {
            var list = new List<LookupItem>();
            foreach (BookingMethodRow row in _methodRepo.LoadRecycled())
                list.Add(new LookupItem { Id = row.Id, Name = row.Name });
            return list;
        }
    }
}
