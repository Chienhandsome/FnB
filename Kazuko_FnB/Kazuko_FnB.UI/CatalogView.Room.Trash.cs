using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;

namespace Kazuko_FnB.UI
{
    /// <summary>Thùng rác phòng/bàn trên <see cref="CatalogView"/> (docs/specs/thung-rac-danh-muc.md §3).</summary>
    internal sealed partial class CatalogView
    {
        /// <summary>Nạp lại lưới bàn theo nút đang chọn (đang dùng hay thùng rác), giữ cột và bộ lọc.</summary>
        private void ReloadRoomRowsForTrash()
        {
            _roomRows = _trashShown ? _roomRepo.LoadRecycledRooms() : _roomRepo.LoadRooms();
            _total = _roomRows.Count;
            BuildRoomTable();
        }

        /// <summary>Xóa ở danh sách thường: hỏi rồi đưa vào thùng rác (không chặn vì đang dùng).</summary>
        private void MoveRoomToTrash(RoomRow row)
        {
            if (!ConfirmTrash(RecycleText.MoveConfirm(1)))
                return;
            RoomDeleteResult res;
            try
            {
                res = _roomRepo.MoveRoomToRecycle(
                    row.Id, ActorId,
                    name => AuditText.RoomRecycledEntries(_databasePath, AppSession.Current, row.Id, name));
            }
            catch (DataAccessException ex)
            {
                Msg.Error(this, "Không xóa được dữ liệu: " + UserError.Text(ex));
                return;
            }
            if (!res.Ok)
            {
                Msg.Warning(this, res.ErrorMessage);
                return;
            }
            Reload();
        }

        /// <summary>Shift+Delete, hoặc Xóa khi đang ở thùng rác: xóa vĩnh viễn (chặn khi còn tham chiếu).</summary>
        private void DeleteRoomPermanently()
        {
            if (!_roomMode || !_canRemove)
                return;
            RoomRow row = CurrentRoomRow();
            if (row == null)
                return;
            if (!CanDeletePermanently)
            {
                Msg.Warning(this, RecycleText.PermanentDeleteAdminOnly);
                return;
            }
            if (!ConfirmTrash(RecycleText.PermanentConfirm(1)))
                return;
            RoomDeleteResult res;
            try
            {
                res = _roomRepo.DeleteRoom(
                    row.Id,
                    name => AuditText.RoomDeletedEntries(_databasePath, AppSession.Current, row.Id, name));
            }
            catch (DataAccessException ex)
            {
                Msg.Error(this, "Không xóa được dữ liệu: " + UserError.Text(ex));
                return;
            }
            if (!res.Ok)
            {
                Msg.Warning(this, res.ErrorMessage);
                return;
            }
            Reload();
        }

        private void RestoreRoomFromTrash()
        {
            if (!_roomMode || !_canRemove || !_trashShown)
                return;
            RoomRow row = CurrentRoomRow();
            if (row == null)
                return;
            if (!ConfirmTrash(RecycleText.RestoreConfirm(1)))
                return;
            RoomDeleteResult res;
            try
            {
                res = _roomRepo.RestoreRoom(row.Id, ActorId);
            }
            catch (DataAccessException ex)
            {
                Msg.Error(this, "Không khôi phục được dữ liệu: " + UserError.Text(ex));
                return;
            }
            if (!res.Ok)
            {
                Msg.Warning(this, res.ErrorMessage);
                return;
            }
            Reload();
        }
    }
}
