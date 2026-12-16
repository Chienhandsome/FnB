using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.UI.Dialogs;

namespace Kazuko_FnB.UI
{
    /// <summary>Nạp dữ liệu, giá trị mặc định, Thêm/Sửa/Xem/Xóa và Thùng rác của <see cref="WarehouseCatalogView"/>.</summary>
    internal sealed partial class WarehouseCatalogView
    {
        internal void Reload(string selectId)
        {
            try
            {
                List<WarehouseRow> rows = _service.LoadAll();
                string defaultId = _service.LoadDefaultId();
                Dictionary<string, Image> thumbs = LoadThumbs(rows);
                _grid.Rows.Clear();
                _default.Items.Clear();
                _default.Items.Add(new LookupItem { Id = null, Name = "" });
                int defaultIndex = 0;
                foreach (WarehouseRow row in rows)
                {
                    Image thumb = null;
                    if (!string.IsNullOrEmpty(row.ImageId))
                        thumbs.TryGetValue(row.ImageId, out thumb);
                    int index = _grid.Rows.Add(thumb, row.Name ?? "");
                    _grid.Rows[index].Tag = row.Id;
                    if (string.Equals(row.Id, selectId, StringComparison.Ordinal))
                        _grid.CurrentCell = _grid.Rows[index].Cells[1];
                    _default.Items.Add(new LookupItem { Id = row.Id, Name = row.Name ?? "" });
                    if (string.Equals(row.Id, defaultId, StringComparison.Ordinal))
                        defaultIndex = _default.Items.Count - 1;
                }
                _default.SelectedIndex = defaultIndex;
            }
            catch (DataAccessException ex)
            {
                ShowWarning("Không tải được danh mục: " + ex.Message, true);
            }
            UpdateButtons();
        }

        internal bool SelectRowByIdForTest(string id)
        {
            if (string.IsNullOrEmpty(id))
                return false;
            foreach (DataGridViewRow row in _grid.Rows)
            {
                if (string.Equals(row.Tag as string, id, StringComparison.Ordinal))
                {
                    _grid.ClearSelection();
                    _grid.CurrentCell = row.Cells[1];
                    row.Selected = true;
                    UpdateButtons();
                    return true;
                }
            }
            return false;
        }

        private void UpdateButtons()
        {
            bool hasRow = _grid.Rows.Count > 0;
            _btnEdit.Enabled = _canEdit && hasRow;
            _btnRemove.Enabled = _canRemove && hasRow;
        }

        private Dictionary<string, Image> LoadThumbs(List<WarehouseRow> rows)
        {
            DisposeThumbs();
            var result = new Dictionary<string, Image>(StringComparer.Ordinal);
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (WarehouseRow r in rows)
                if (!string.IsNullOrEmpty(r.ImageId))
                    ids.Add(r.ImageId);
            if (ids.Count == 0)
                return result;
            try
            {
                int px = Math.Max(16, (int)Math.Round(20 * DeviceDpi / 96f));
                foreach (ImageRecord rec in new ImageRepository(_session.DatabasePath).LoadByIds(ids))
                {
                    if (rec.Data == null || rec.Data.Length == 0 || result.ContainsKey(rec.Id))
                        continue;
                    Bitmap thumb = ImageUtil.Thumb(rec.Data, px);
                    if (thumb == null)
                        continue;
                    result[rec.Id] = thumb;
                    _thumbs.Add(thumb);
                }
            }
            catch (Exception)
            {
                // Ảnh hỏng hoặc không đọc được: danh sách vẫn hiện tên kho.
            }
            return result;
        }

        private void DisposeThumbs()
        {
            foreach (Image img in _thumbs)
                img.Dispose();
            _thumbs.Clear();
        }

        private void SaveDefault()
        {
            if (!_canEdit)
                return;
            var item = _default.SelectedItem as LookupItem;
            try
            {
                _service.SaveDefaultId(item == null ? null : item.Id);
            }
            catch (DataAccessException ex)
            {
                ShowWarning("Không ghi được dữ liệu: " + ex.Message, true);
                Reload(SelectedId);
            }
        }

        private void Add()
        {
            if (_canAdd)
                ShowEditor(null, false);
        }

        private void Edit()
        {
            string id = SelectedId;
            if (id == null || !_canEdit)
                return;
            ShowEditor(id, false);
        }

        /// <summary>Nhấp đôi hoặc F4: có quyền Sửa thì mở sửa; chỉ có quyền Xem thì mở chỉ đọc (Q4).</summary>
        private void OpenSelected()
        {
            string id = SelectedId;
            if (id == null)
                return;
            if (_canEdit)
            {
                ShowEditor(id, false);
                return;
            }
            if (_canView)
                ShowEditor(id, true);
        }

        private void ShowEditor(string id, bool readOnly)
        {
            using (var dlg = new WarehouseEditDialog(_session, id, readOnly))
            {
                if (!readOnly)
                    dlg.Saved += delegate { Reload(dlg.SavedId); };
                if (EditDialogOpenerForTest != null)
                    EditDialogOpenerForTest(dlg);
                else
                    dlg.ShowDialog(FindForm());
            }
        }

        private void Remove()
        {
            string id = SelectedId;
            if (id == null || !_canRemove)
                return;
            if (!SuppressPopupForTest && !Msg.Confirm(this, RecycleText.MoveConfirm(1)))
                return;
            WarehouseDeleteResult res;
            try
            {
                res = _service.MoveToRecycle(id);
            }
            catch (DataAccessException ex)
            {
                ShowWarning("Không xóa được dữ liệu: " + ex.Message, true);
                return;
            }
            if (!res.Ok)
            {
                ShowWarning(res.ErrorMessage, false);
                return;
            }
            LastMessageForTest = null;
            Reload(null);
        }

        internal RecycleBinDialog CreateTrashDialogForTest()
        {
            return CreateTrashDialog();
        }

        private RecycleBinDialog CreateTrashDialog()
        {
            return new RecycleBinDialog(
                WarehouseText.Kind,
                LoadTrashItems,
                RestoreFromTrash,
                DeletePermanentlyFromTrash,
                name => RecycleText.RestoreConfirm(1),
                name => RecycleText.PermanentConfirm(1),
                true,
                CanDeletePermanently);
        }

        private void OpenTrash()
        {
            if (!_canRemove)
                return;
            using (RecycleBinDialog dlg = CreateTrashDialog())
            {
                dlg.ShowDialog(FindForm());
                if (dlg.Changed)
                    Reload(SelectedId);
            }
        }

        private IList<LookupItem> LoadTrashItems()
        {
            var list = new List<LookupItem>();
            foreach (WarehouseRow row in _service.LoadRecycled())
                list.Add(new LookupItem { Id = row.Id, Name = row.Name ?? "" });
            return list;
        }

        private string RestoreFromTrash(string id)
        {
            WarehouseDeleteResult res = _service.Restore(id);
            return res.Ok ? null : (res.ErrorMessage ?? "Không khôi phục được dữ liệu.");
        }

        private string DeletePermanentlyFromTrash(string id)
        {
            if (!CanDeletePermanently)
                return RecycleText.PermanentDeleteAdminOnly;
            WarehouseDeleteResult res = _service.Delete(id);
            if (!res.Ok)
                LastMessageForTest = res.ErrorMessage;
            return res.Ok ? null : (res.ErrorMessage ?? "Không xóa được dữ liệu.");
        }

        private void ShowWarning(string message, bool isError)
        {
            LastMessageForTest = message;
            if (SuppressPopupForTest)
                return;
            if (isError)
                Msg.Error(this, message);
            else
                Msg.Warning(this, message);
        }
    }
}
