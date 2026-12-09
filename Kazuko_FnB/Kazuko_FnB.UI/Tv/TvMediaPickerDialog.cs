using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Services.Tv;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Controls;
using Kazuko_FnB.UI.Dialogs;

namespace Kazuko_FnB.UI.Tv
{
    /// <summary>
    /// Hộp chọn nhiều file từ thư viện media để thêm vào danh sách phát (chế độ Ảnh/Clip hoặc chế độ Nhạc nền).
    /// </summary>
    internal sealed class TvMediaPickerDialog : ThemedDialog
    {
        private readonly List<TvMedia> _allMedia;
        private readonly TvMediaLibrary _library;
        private readonly Func<TvMedia, Image> _thumbnailProvider;
        private readonly bool _musicOnly;
        private readonly Font _font;
        private readonly DataGridView _grid = new DataGridView { Dock = DockStyle.Fill };
        private readonly Label _lblEmpty = new Label
        {
            AutoSize = false,
            UseMnemonic = false,
            TextAlign = ContentAlignment.MiddleCenter,
            Tag = "muted",
            Visible = false
        };
        private readonly FlatButton _btnAll;
        private readonly FlatButton _btnImages;
        private readonly FlatButton _btnClips;
        private readonly FlatButton _btnSelectAll;
        private readonly FlatButton _btnClearAll;
        private readonly HashSet<string> _selectedIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        private TvMediaKind? _filterKind;

        public List<TvMedia> SelectedMedia { get; private set; }

        public TvMediaPickerDialog(
            IList<TvMedia> mediaList,
            TvMediaLibrary library,
            Func<TvMedia, Image> thumbnailProvider,
            bool musicOnly)
            : base(
                musicOnly ? "CHỌN NHẠC NỀN TỪ THƯ VIỆN" : "CHỌN ẢNH / CLIP TỪ THƯ VIỆN",
                musicOnly ? "Tích chọn một hoặc nhiều bài nhạc để thêm vào danh sách phát" : "Tích chọn một hoặc nhiều ảnh/clip để thêm vào danh sách phát",
                700,
                450)
        {
            _allMedia = mediaList != null ? new List<TvMedia>(mediaList) : new List<TvMedia>();
            _library = library;
            _thumbnailProvider = thumbnailProvider;
            _musicOnly = musicOnly;
            _font = TvUiHelpers.MakeFont(ThemeManager.BodyFontSize, false);
            SelectedMedia = new List<TvMedia>();

            float s = Dpi;
            CancelButton = AddButton("Hủy", null, delegate { DialogResult = DialogResult.Cancel; Close(); });
            FlatButton ok = AddButton("Thêm đã chọn", "primary", delegate { OnOkClick(); });
            AcceptButton = ok;

            var topBar = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = (int)Math.Round(42 * s),
                WrapContents = false,
                Padding = new Padding(0, 0, 0, (int)(4 * s))
            };

            if (!musicOnly)
            {
                _btnAll = TvUiHelpers.MakeButton(s, _font, "Tất cả", "selected", delegate { SetFilter(null); });
                _btnImages = TvUiHelpers.MakeButton(s, _font, "Ảnh", null, delegate { SetFilter(TvMediaKind.Image); });
                _btnClips = TvUiHelpers.MakeButton(s, _font, "Clip", null, delegate { SetFilter(TvMediaKind.Clip); });
                topBar.Controls.Add(_btnAll);
                topBar.Controls.Add(_btnImages);
                topBar.Controls.Add(_btnClips);
            }

            _btnSelectAll = TvUiHelpers.MakeButton(s, _font, "Chọn tất cả", null, delegate { ToggleAllVisible(true); });
            _btnClearAll = TvUiHelpers.MakeButton(s, _font, "Bỏ chọn", null, delegate { ToggleAllVisible(false); });
            topBar.Controls.Add(_btnSelectAll);
            topBar.Controls.Add(_btnClearAll);

            TvUiHelpers.StyleGrid(_grid, s, _font, 44);
            _grid.ReadOnly = false;
            _grid.Columns.Add(new DataGridViewCheckBoxColumn
            {
                Name = "colPick",
                HeaderText = "Chọn",
                Width = (int)Math.Round(52 * s),
                SortMode = DataGridViewColumnSortMode.NotSortable
            });
            _grid.Columns.Add(TvUiHelpers.ThumbColumn(s, "colThumb", 50));
            _grid.Columns.Add(TvUiHelpers.TextColumn(s, "colName", "Tên", 220, true));
            _grid.Columns.Add(TvUiHelpers.TextColumn(s, "colKind", "Loại", 70));
            _grid.Columns.Add(TvUiHelpers.TextColumn(s, "colSize", "Dung lượng", 90));
            _grid.Columns.Add(TvUiHelpers.TextColumn(s, "colDur", "Thời lượng", 82));

            _grid.CurrentCellDirtyStateChanged += delegate
            {
                if (_grid.IsCurrentCellDirty)
                    _grid.CommitEdit(DataGridViewDataErrorContexts.Commit);
            };
            _grid.CellValueChanged += OnGridCellValueChanged;
            _grid.CellClick += OnGridCellClick;
            _grid.Resize += delegate { LayoutEmptyLabel(); };

            _lblEmpty.Font = _font;
            _grid.Controls.Add(_lblEmpty);

            Body.Controls.Add(_grid);
            Body.Controls.Add(topBar);
            _grid.BringToFront();

            BindGrid();
            ApplyDialogTheme();
        }

        private void SetFilter(TvMediaKind? kind)
        {
            _filterKind = kind;
            if (_btnAll != null) _btnAll.Tag = kind == null ? "selected" : null;
            if (_btnImages != null) _btnImages.Tag = kind == TvMediaKind.Image ? "selected" : null;
            if (_btnClips != null) _btnClips.Tag = kind == TvMediaKind.Clip ? "selected" : null;
            ThemeTokens t = ThemeManager.Current;
            if (_btnAll != null) ThemeApplier.ApplyButton(_btnAll, t, _btnAll.Tag as string);
            if (_btnImages != null) ThemeApplier.ApplyButton(_btnImages, t, _btnImages.Tag as string);
            if (_btnClips != null) ThemeApplier.ApplyButton(_btnClips, t, _btnClips.Tag as string);
            BindGrid();
        }

        private void BindGrid()
        {
            _grid.Rows.Clear();
            for (int i = 0; i < _allMedia.Count; i++)
            {
                TvMedia m = _allMedia[i];
                if (_musicOnly)
                {
                    if (m.Kind != TvMediaKind.Music)
                        continue;
                }
                else
                {
                    if (m.Kind == TvMediaKind.Music)
                        continue;
                    if (_filterKind.HasValue && m.Kind != _filterKind.Value)
                        continue;
                }

                bool missing = _library != null && !_library.FileExists(m);
                string name = missing ? m.DisplayName + " (Thiếu file)" : m.DisplayName;
                Image thumb = _thumbnailProvider != null ? _thumbnailProvider(m) : null;
                int rowIdx = _grid.Rows.Add(
                    _selectedIds.Contains(m.Id),
                    thumb,
                    name,
                    TvMediaRules.KindLabel(m.Kind),
                    TvMediaRules.FormatSize(m.SizeBytes),
                    TvMediaRules.FormatDuration(m.DurationSeconds));
                _grid.Rows[rowIdx].Tag = m;
                if (missing)
                    _grid.Rows[rowIdx].Cells["colName"].Style.ForeColor = ThemeManager.Current.Danger;
            }

            _lblEmpty.Text = _musicOnly
                ? "Chưa có file nhạc nào trong thư viện. Hãy thêm file ở tab Thư viện media trước."
                : "Chưa có ảnh hoặc clip nào trong thư viện. Hãy thêm file ở tab Thư viện media trước.";
            _lblEmpty.Visible = _grid.Rows.Count == 0;
            LayoutEmptyLabel();
        }

        private void LayoutEmptyLabel()
        {
            int top = _grid.ColumnHeadersHeight;
            _lblEmpty.SetBounds(0, top, _grid.ClientSize.Width, Math.Max(0, _grid.ClientSize.Height - top));
        }

        private void OnGridCellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0 || e.ColumnIndex <= 0)
                return;
            DataGridViewRow row = _grid.Rows[e.RowIndex];
            bool cur = Convert.ToBoolean(row.Cells["colPick"].Value ?? false);
            row.Cells["colPick"].Value = !cur;
        }

        private void OnGridCellValueChanged(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0 || e.ColumnIndex != 0)
                return;
            var m = _grid.Rows[e.RowIndex].Tag as TvMedia;
            if (m == null)
                return;
            bool picked = Convert.ToBoolean(_grid.Rows[e.RowIndex].Cells["colPick"].Value ?? false);
            if (picked) _selectedIds.Add(m.Id);
            else _selectedIds.Remove(m.Id);
        }

        private void ToggleAllVisible(bool select)
        {
            for (int i = 0; i < _grid.Rows.Count; i++)
                _grid.Rows[i].Cells["colPick"].Value = select;
        }

        private void OnOkClick()
        {
            var picked = new List<TvMedia>();
            for (int i = 0; i < _allMedia.Count; i++)
            {
                if (_selectedIds.Contains(_allMedia[i].Id))
                    picked.Add(_allMedia[i]);
            }
            if (picked.Count == 0)
            {
                Msg.Warning(this, "Vui lòng chọn ít nhất một file.");
                return;
            }
            SelectedMedia = picked;
            DialogResult = DialogResult.OK;
            Close();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
                _font.Dispose();
            base.Dispose(disposing);
        }
    }
}
