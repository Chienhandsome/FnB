using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using Kazuko_FnB.Services.Tv;
using Kazuko_FnB.Theme;

namespace Kazuko_FnB.UI.Tv
{
    /// <summary>Tab 3 — Danh sách phát: thao tác mục hình (thêm, sửa thời gian, khung giờ/ngày, lên/xuống, kéo thả) và nhạc nền.</summary>
    internal sealed partial class TvAdminView
    {
        private void WireVisualGridEvents()
        {
            _plItemsGrid.SelectionChanged += delegate { UpdatePlaylistActionButtons(); };
            _plItemsGrid.CurrentCellDirtyStateChanged += delegate
            {
                if (!_bindingPlaylists && _plItemsGrid.IsCurrentCellDirty && _plItemsGrid.CurrentCell is DataGridViewCheckBoxCell)
                    _plItemsGrid.CommitEdit(DataGridViewDataErrorContexts.Commit);
            };
            _plItemsGrid.CellValueChanged += OnVisualGridCellValueChanged;
            _plItemsGrid.CellEndEdit += OnVisualGridCellEndEdit;
            _plItemsGrid.CellDoubleClick += OnVisualGridCellDoubleClick;
            _plItemsGrid.MouseDown += OnVisualGridMouseDown;
            _plItemsGrid.MouseMove += OnVisualGridMouseMove;
            _plItemsGrid.DragOver += OnVisualGridDragOver;
            _plItemsGrid.DragDrop += OnVisualGridDragDrop;
            _plItemsGrid.Resize += delegate { LayoutEmptyOverlay(_plItemsGrid, _lblNoPlItems); };
        }

        private void RefreshCurrentPlaylistDetails(int selectVisualIndex = -1, int selectMusicIndex = -1)
        {
            if (_config == null)
                return;
            TvPlaylist pl = SelectedPlaylist();
            _bindingPlaylists = true;
            try
            {
                _plItemsGrid.Rows.Clear();
                _plMusicGrid.Rows.Clear();

                if (pl == null)
                {
                    _chkPauseMusicOnClip.Checked = true;
                    _lblPlAssigned.Text = "Đang gán cho: (Không)";
                    return;
                }

                ThemeTokens t = ThemeManager.Current;
                _chkPauseMusicOnClip.Checked = pl.PauseMusicOnClip;

                var imagesToThumb = new List<TvMedia>();
                for (int i = 0; i < pl.Items.Count; i++)
                {
                    TvPlaylistItem item = pl.Items[i];
                    TvMedia media = TvService.FindMedia(_config, item.MediaId);
                    bool missing = media == null || !_service.MediaLibrary.FileExists(media);
                    string name = media == null ? "(Đã xóa)" : (missing ? media.DisplayName + " (Thiếu file)" : media.DisplayName);
                    string kindText = media == null ? "" : TvMediaRules.KindLabel(media.Kind);
                    bool isClip = media != null && media.Kind == TvMediaKind.Clip;
                    string secText = isClip ? "Hết clip" : item.ImageSeconds.ToString(CultureInfo.InvariantCulture);

                    int rowIdx = _plItemsGrid.Rows.Add(
                        (i + 1).ToString(CultureInfo.InvariantCulture),
                        GetThumbnailForMedia(media),
                        name,
                        kindText,
                        secText,
                        TvScheduleRules.FormatTimeRange(item.FromTime, item.ToTime),
                        TvScheduleRules.FormatDays(item.Days),
                        item.Enabled);

                    DataGridViewRow row = _plItemsGrid.Rows[rowIdx];
                    row.Tag = item;
                    row.Cells["colSeconds"].ReadOnly = isClip;
                    if (missing)
                        row.Cells["colName"].Style.ForeColor = t.Danger;
                    else if (media != null && media.Kind == TvMediaKind.Image)
                        imagesToThumb.Add(media);
                }

                for (int i = 0; i < pl.Music.Count; i++)
                {
                    TvMedia media = TvService.FindMedia(_config, pl.Music[i]);
                    bool missing = media == null || !_service.MediaLibrary.FileExists(media);
                    string name = media == null ? "(Đã xóa)" : (missing ? media.DisplayName + " (Thiếu file)" : media.DisplayName);
                    string dur = media == null ? "" : TvMediaRules.FormatDuration(media.DurationSeconds);

                    int rowIdx = _plMusicGrid.Rows.Add(
                        (i + 1).ToString(CultureInfo.InvariantCulture),
                        name,
                        dur);
                    _plMusicGrid.Rows[rowIdx].Tag = pl.Music[i];
                    if (missing)
                        _plMusicGrid.Rows[rowIdx].Cells["colMName"].Style.ForeColor = t.Danger;
                }

                if (selectVisualIndex >= 0 && selectVisualIndex < _plItemsGrid.Rows.Count)
                {
                    _plItemsGrid.ClearSelection();
                    _plItemsGrid.Rows[selectVisualIndex].Selected = true;
                }
                if (selectMusicIndex >= 0 && selectMusicIndex < _plMusicGrid.Rows.Count)
                {
                    _plMusicGrid.ClearSelection();
                    _plMusicGrid.Rows[selectMusicIndex].Selected = true;
                }

                QueueThumbnailsAsync(imagesToThumb);
            }
            finally
            {
                _bindingPlaylists = false;
            }

            _lblNoPlItems.Visible = _plItemsGrid.Rows.Count == 0;
            _lblNoPlMusic.Visible = _plMusicGrid.Rows.Count == 0;
            LayoutEmptyOverlay(_plItemsGrid, _lblNoPlItems);
            LayoutEmptyOverlay(_plMusicGrid, _lblNoPlMusic);
            UpdatePlaylistAssignedLabel();
            UpdatePlaylistActionButtons();
        }

        private void UpdatePlaylistAssignedLabel()
        {
            TvPlaylist pl = SelectedPlaylist();
            if (pl == null)
            {
                _lblPlAssigned.Text = "Đang gán cho: (Chưa gán cho TV nào)";
                return;
            }
            List<string> devices = TvService.GetDeviceNamesUsingPlaylist(_config, pl.Id);
            _lblPlAssigned.Text = devices.Count > 0
                ? "Đang gán cho: " + string.Join(", ", devices.ToArray())
                : "Đang gán cho: (Chưa gán cho TV nào)";
        }

        private void UpdatePlaylistActionButtons()
        {
            TvPlaylist pl = SelectedPlaylist();
            bool hasPl = pl != null;
            bool editablePl = hasPl && !pl.IsDefault;

            _btnPlRename.Enabled = editablePl;
            _btnPlDelete.Enabled = editablePl;

            int vIdx = SelectedRowIndex(_plItemsGrid);
            int vCount = _plItemsGrid.Rows.Count;
            _btnItemAdd.Enabled = hasPl;
            _btnItemSchedule.Enabled = hasPl && vIdx >= 0;
            _btnItemUp.Enabled = hasPl && vIdx > 0;
            _btnItemDown.Enabled = hasPl && vIdx >= 0 && vIdx < vCount - 1;
            _btnItemRemove.Enabled = hasPl && vIdx >= 0;

            int mIdx = SelectedRowIndex(_plMusicGrid);
            int mCount = _plMusicGrid.Rows.Count;
            _btnMusicAdd.Enabled = hasPl;
            _btnMusicUp.Enabled = hasPl && mIdx > 0;
            _btnMusicDown.Enabled = hasPl && mIdx >= 0 && mIdx < mCount - 1;
            _btnMusicRemove.Enabled = hasPl && mIdx >= 0;
            _chkPauseMusicOnClip.Enabled = hasPl;
        }

        private static int SelectedRowIndex(DataGridView grid)
        {
            return grid.SelectedRows.Count > 0 ? grid.SelectedRows[0].Index : -1;
        }

        private void OnAddPlaylistVisualItemsClick()
        {
            TvPlaylist pl = SelectedPlaylist();
            if (pl == null)
                return;
            using (var dlg = new TvMediaPickerDialog(_config.Media, _service.MediaLibrary, GetThumbnailForMedia, false))
            {
                if (dlg.ShowDialog(FindForm()) != DialogResult.OK || dlg.SelectedMedia.Count == 0)
                    return;
                for (int i = 0; i < dlg.SelectedMedia.Count; i++)
                {
                    pl.Items.Add(new TvPlaylistItem
                    {
                        MediaId = dlg.SelectedMedia[i].Id,
                        ImageSeconds = TvPlaylistItem.DefaultImageSeconds,
                        Enabled = true
                    });
                }
                MarkDirty();
                RefreshCurrentPlaylistDetails(pl.Items.Count - 1, -1);
                RefreshLibraryGrid();
            }
        }

        private void OnEditItemScheduleClick()
        {
            TvPlaylist pl = SelectedPlaylist();
            int idx = SelectedRowIndex(_plItemsGrid);
            if (pl == null || idx < 0 || idx >= pl.Items.Count)
                return;
            TvPlaylistItem item = pl.Items[idx];
            TvMedia media = TvService.FindMedia(_config, item.MediaId);
            string title = media != null ? media.DisplayName : "";

            using (var dlg = new TvScheduleDialog(title, item.FromTime, item.ToTime, item.Days))
            {
                if (dlg.ShowDialog(FindForm()) != DialogResult.OK)
                    return;
                item.FromTime = dlg.ResultFromTime;
                item.ToTime = dlg.ResultToTime;
                item.Days = dlg.ResultDays;
                MarkDirty();
                RefreshCurrentPlaylistDetails(idx, -1);
            }
        }

        private void OnVisualGridCellDoubleClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0 || e.ColumnIndex < 0)
                return;
            string colName = _plItemsGrid.Columns[e.ColumnIndex].Name;
            if (colName == "colHours" || colName == "colDays")
                OnEditItemScheduleClick();
        }

        private void OnVisualGridCellValueChanged(object sender, DataGridViewCellEventArgs e)
        {
            if (_bindingPlaylists || e.RowIndex < 0 || e.ColumnIndex < 0)
                return;
            TvPlaylist pl = SelectedPlaylist();
            if (pl == null || e.RowIndex >= pl.Items.Count)
                return;
            string colName = _plItemsGrid.Columns[e.ColumnIndex].Name;
            if (colName == "colEnabled")
            {
                pl.Items[e.RowIndex].Enabled = Convert.ToBoolean(_plItemsGrid.Rows[e.RowIndex].Cells[e.ColumnIndex].Value ?? true);
                MarkDirty();
            }
        }

        private void OnVisualGridCellEndEdit(object sender, DataGridViewCellEventArgs e)
        {
            if (_bindingPlaylists || e.RowIndex < 0 || e.ColumnIndex < 0)
                return;
            if (_plItemsGrid.Columns[e.ColumnIndex].Name != "colSeconds")
                return;
            TvPlaylist pl = SelectedPlaylist();
            if (pl == null || e.RowIndex >= pl.Items.Count)
                return;

            TvPlaylistItem item = pl.Items[e.RowIndex];
            TvMedia media = TvService.FindMedia(_config, item.MediaId);
            if (media != null && media.Kind == TvMediaKind.Clip)
                return;

            string raw = (Convert.ToString(_plItemsGrid.Rows[e.RowIndex].Cells["colSeconds"].Value) ?? "").Trim();
            int parsed;
            if (int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out parsed))
            {
                int clamped = TvPlaylistItem.ClampImageSeconds(parsed);
                if (item.ImageSeconds != clamped)
                {
                    item.ImageSeconds = clamped;
                    MarkDirty();
                }
            }
            _bindingPlaylists = true;
            _plItemsGrid.Rows[e.RowIndex].Cells["colSeconds"].Value = item.ImageSeconds.ToString(CultureInfo.InvariantCulture);
            _bindingPlaylists = false;
        }

        private void MoveVisualItem(int delta)
        {
            TvPlaylist pl = SelectedPlaylist();
            int idx = SelectedRowIndex(_plItemsGrid);
            int target = idx + delta;
            if (pl == null || idx < 0 || target < 0 || target >= pl.Items.Count)
                return;
            TvPlaylistItem item = pl.Items[idx];
            pl.Items.RemoveAt(idx);
            pl.Items.Insert(target, item);
            MarkDirty();
            RefreshCurrentPlaylistDetails(target, -1);
        }

        private void OnRemoveVisualItemClick()
        {
            TvPlaylist pl = SelectedPlaylist();
            int idx = SelectedRowIndex(_plItemsGrid);
            if (pl == null || idx < 0 || idx >= pl.Items.Count)
                return;
            pl.Items.RemoveAt(idx);
            MarkDirty();
            int nextIdx = Math.Min(idx, pl.Items.Count - 1);
            RefreshCurrentPlaylistDetails(nextIdx, -1);
            RefreshLibraryGrid();
        }

        // ------------------------------------------------------------------ Kéo thả đổi thứ tự mục hình

        private void OnVisualGridMouseDown(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left)
            {
                _dragRowIndex = -1;
                return;
            }
            DataGridView.HitTestInfo hit = _plItemsGrid.HitTest(e.X, e.Y);
            if (hit.Type == DataGridViewHitTestType.Cell && hit.RowIndex >= 0)
            {
                string colName = _plItemsGrid.Columns[hit.ColumnIndex].Name;
                if (colName == "colSeconds" || colName == "colEnabled")
                {
                    _dragRowIndex = -1;
                    return;
                }
                _dragRowIndex = hit.RowIndex;
                _dragStartPoint = e.Location;
            }
            else
            {
                _dragRowIndex = -1;
            }
        }

        private void OnVisualGridMouseMove(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left || _dragRowIndex < 0)
                return;
            int dx = Math.Abs(e.X - _dragStartPoint.X);
            int dy = Math.Abs(e.Y - _dragStartPoint.Y);
            if (dx >= SystemInformation.DragSize.Width || dy >= SystemInformation.DragSize.Height)
            {
                int rowToDrag = _dragRowIndex;
                _dragRowIndex = -1;
                _plItemsGrid.DoDragDrop(rowToDrag, DragDropEffects.Move);
            }
        }

        private void OnVisualGridDragOver(object sender, DragEventArgs e)
        {
            if (e.Data != null && e.Data.GetDataPresent(typeof(int)))
                e.Effect = DragDropEffects.Move;
            else
                e.Effect = DragDropEffects.None;
        }

        private void OnVisualGridDragDrop(object sender, DragEventArgs e)
        {
            if (e.Data == null || !e.Data.GetDataPresent(typeof(int)))
                return;
            TvPlaylist pl = SelectedPlaylist();
            if (pl == null || pl.Items.Count < 2)
                return;

            int fromIdx = (int)e.Data.GetData(typeof(int));
            Point clientPoint = _plItemsGrid.PointToClient(new Point(e.X, e.Y));
            DataGridView.HitTestInfo hit = _plItemsGrid.HitTest(clientPoint.X, clientPoint.Y);
            int toIdx = hit.RowIndex;
            if (toIdx < 0)
                toIdx = pl.Items.Count - 1;
            if (fromIdx < 0 || fromIdx >= pl.Items.Count || toIdx < 0 || toIdx >= pl.Items.Count || fromIdx == toIdx)
                return;

            TvPlaylistItem moved = pl.Items[fromIdx];
            pl.Items.RemoveAt(fromIdx);
            pl.Items.Insert(toIdx, moved);
            MarkDirty();
            RefreshCurrentPlaylistDetails(toIdx, -1);
        }

        // ------------------------------------------------------------------ Nhạc nền

        private void OnPauseMusicOnClipChanged(object sender, EventArgs e)
        {
            if (_bindingPlaylists)
                return;
            TvPlaylist pl = SelectedPlaylist();
            if (pl == null)
                return;
            pl.PauseMusicOnClip = _chkPauseMusicOnClip.Checked;
            MarkDirty();
        }

        private void OnAddPlaylistMusicClick()
        {
            TvPlaylist pl = SelectedPlaylist();
            if (pl == null)
                return;
            using (var dlg = new TvMediaPickerDialog(_config.Media, _service.MediaLibrary, GetThumbnailForMedia, true))
            {
                if (dlg.ShowDialog(FindForm()) != DialogResult.OK || dlg.SelectedMedia.Count == 0)
                    return;
                for (int i = 0; i < dlg.SelectedMedia.Count; i++)
                    pl.Music.Add(dlg.SelectedMedia[i].Id);
                MarkDirty();
                RefreshCurrentPlaylistDetails(-1, pl.Music.Count - 1);
                RefreshLibraryGrid();
            }
        }

        private void MoveMusicItem(int delta)
        {
            TvPlaylist pl = SelectedPlaylist();
            int idx = SelectedRowIndex(_plMusicGrid);
            int target = idx + delta;
            if (pl == null || idx < 0 || target < 0 || target >= pl.Music.Count)
                return;
            string id = pl.Music[idx];
            pl.Music.RemoveAt(idx);
            pl.Music.Insert(target, id);
            MarkDirty();
            RefreshCurrentPlaylistDetails(-1, target);
        }

        private void OnRemoveMusicItemClick()
        {
            TvPlaylist pl = SelectedPlaylist();
            int idx = SelectedRowIndex(_plMusicGrid);
            if (pl == null || idx < 0 || idx >= pl.Music.Count)
                return;
            pl.Music.RemoveAt(idx);
            MarkDirty();
            int nextIdx = Math.Min(idx, pl.Music.Count - 1);
            RefreshCurrentPlaylistDetails(-1, nextIdx);
            RefreshLibraryGrid();
        }
    }
}
