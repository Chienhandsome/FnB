using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.UI.Dialogs;

namespace Kazuko_FnB.UI
{
    /// <summary>Nạp dữ liệu, giá trị mặc định, Thêm/Sửa/Xem/Xóa và Thùng rác dùng chung của <see cref="SimpleCatalogView"/>.</summary>
    internal abstract partial class SimpleCatalogView
    {
        protected abstract IList<SimpleCatalogItem> LoadActiveRows();
        protected abstract IList<LookupItem> LoadRecycledRows();
        protected abstract string LoadDefaultId();
        protected abstract void SaveDefaultId(string id);
        protected abstract void OpenEditDialog(string id, bool readOnly, Action<string> onSaved);
        protected abstract string MoveToRecycle(string id);
        protected abstract string RestoreFromRecycle(string id);
        protected abstract string DeletePermanently(string id);

        protected virtual string FormatRowDisplayName(SimpleCatalogItem row)
        {
            string name = row == null ? "" : (row.Name ?? "");
            if (row != null && row.IndentLevel > 0)
                return new string(' ', row.IndentLevel * 4) + name;
            return name;
        }

        protected virtual void PopulateGridRows(IList<SimpleCatalogItem> rows, Dictionary<string, Image> thumbs, string selectId)
        {
            _grid.Rows.Clear();
            if (rows == null)
                return;
            foreach (SimpleCatalogItem row in rows)
            {
                Image thumb = null;
                if (!string.IsNullOrEmpty(row.ImageId))
                    thumbs.TryGetValue(row.ImageId, out thumb);
                int index = _grid.Rows.Add(thumb, FormatRowDisplayName(row));
                _grid.Rows[index].Tag = row.Id;
                if (string.Equals(row.Id, selectId, StringComparison.Ordinal))
                    _grid.CurrentCell = _grid.Rows[index].Cells[1];
            }
        }

        internal void Reload(string selectId)
        {
            try
            {
                IList<SimpleCatalogItem> rows = LoadActiveRows() ?? new List<SimpleCatalogItem>();
                string defaultId = ShowDefaultBar ? LoadDefaultId() : null;
                Dictionary<string, Image> thumbs = LoadThumbs(rows);
                PopulateGridRows(rows, thumbs, selectId);

                if (ShowDefaultBar)
                {
                    _default.Items.Clear();
                    _default.Items.Add(new LookupItem { Id = null, Name = "" });
                    int defaultIndex = 0;
                    foreach (SimpleCatalogItem row in rows)
                    {
                        _default.Items.Add(new LookupItem { Id = row.Id, Name = row.Name ?? "" });
                        if (string.Equals(row.Id, defaultId, StringComparison.Ordinal))
                            defaultIndex = _default.Items.Count - 1;
                    }
                    _default.SelectedIndex = defaultIndex;
                }
            }
            catch (DataAccessException ex)
            {
                ShowWarning("Không tải được danh mục: " + UserError.Text(ex), true);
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

        private Dictionary<string, Image> LoadThumbs(IList<SimpleCatalogItem> rows)
        {
            DisposeThumbs();
            var result = new Dictionary<string, Image>(StringComparer.Ordinal);
            if (rows == null || _session == null || string.IsNullOrEmpty(_session.DatabasePath))
                return result;
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (SimpleCatalogItem r in rows)
                if (r != null && !string.IsNullOrEmpty(r.ImageId))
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
                // Ảnh hỏng hoặc không đọc được: danh sách vẫn hiện tên.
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
            if (!_canEdit || !ShowDefaultBar)
                return;
            var item = _default.SelectedItem as LookupItem;
            try
            {
                SaveDefaultId(item == null ? null : item.Id);
            }
            catch (DataAccessException ex)
            {
                ShowWarning("Không ghi được dữ liệu: " + UserError.Text(ex), true);
                Reload(SelectedId);
            }
        }

        private void Add()
        {
            if (_canAdd)
                OpenEditDialog(null, false, delegate(string savedId) { Reload(savedId); });
        }

        private void Edit()
        {
            string id = SelectedId;
            if (id == null || !_canEdit)
                return;
            OpenEditDialog(id, false, delegate(string savedId) { Reload(savedId); });
        }

        /// <summary>Nhấp đôi hoặc F4: có quyền Sửa thì mở sửa; chỉ có quyền Xem thì mở chỉ đọc.</summary>
        private void OpenSelected()
        {
            string id = SelectedId;
            if (id == null)
                return;
            if (_canEdit)
            {
                OpenEditDialog(id, false, delegate(string savedId) { Reload(savedId); });
                return;
            }
            if (_canView && SupportsReadOnlyOpen)
                OpenEditDialog(id, true, null);
        }

        private void Remove()
        {
            string id = SelectedId;
            if (id == null || !_canRemove)
                return;
            if (!SuppressPopupForTest && !Msg.Confirm(this, RecycleText.MoveConfirm(1)))
                return;
            string error;
            try
            {
                error = MoveToRecycle(id);
            }
            catch (DataAccessException ex)
            {
                ShowWarning("Không xóa được dữ liệu: " + UserError.Text(ex), true);
                return;
            }
            if (!string.IsNullOrEmpty(error))
            {
                ShowWarning(error, false);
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
                CatalogKindName,
                LoadTrashItemsSafe,
                RestoreFromTrash,
                DeletePermanentlyFromTrash,
                name => RecycleText.RestoreConfirm(1),
                name => RecycleText.PermanentConfirm(1),
                _canRemove,
                _canRemove && CanDeletePermanently);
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

        private IList<LookupItem> LoadTrashItemsSafe()
        {
            return LoadRecycledRows() ?? new List<LookupItem>();
        }

        private string RestoreFromTrash(string id)
        {
            try
            {
                string error = RestoreFromRecycle(id);
                return string.IsNullOrEmpty(error) ? null : error;
            }
            catch (DataAccessException ex)
            {
                return "Không khôi phục được dữ liệu: " + UserError.Text(ex);
            }
        }

        private string DeletePermanentlyFromTrash(string id)
        {
            if (!CanDeletePermanently)
                return RecycleText.PermanentDeleteAdminOnly;
            string error;
            try
            {
                error = DeletePermanently(id);
            }
            catch (DataAccessException ex)
            {
                error = "Không xóa được dữ liệu: " + UserError.Text(ex);
            }
            if (!string.IsNullOrEmpty(error))
            {
                LastMessageForTest = error;
                return error;
            }
            return null;
        }

        protected void ShowWarning(string message, bool isError)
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
