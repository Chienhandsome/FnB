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
    /// Tab 3 — Danh sách phát (bố cục + danh sách bên trái + khối Hình &amp; Nhạc nền bên phải).
    /// Hành động chỉnh sửa mục hình, kéo thả và nhạc nền đặt ở TvAdminView.Playlists.Actions.cs.
    /// </summary>
    internal sealed partial class TvAdminView
    {
        private readonly ThemedListBox _lstPlaylists = new ThemedListBox
        {
            Dock = DockStyle.Fill,
            IntegralHeight = false,
            BorderStyle = BorderStyle.FixedSingle
        };
        private readonly DataGridView _plItemsGrid = new DataGridView { Dock = DockStyle.Fill };
        private readonly DataGridView _plMusicGrid = new DataGridView { Dock = DockStyle.Fill };
        private readonly ThemedCheckBox _chkPauseMusicOnClip = new ThemedCheckBox
        {
            Text = "Ngừng nhạc khi phát clip có tiếng",
            AutoSize = true
        };
        private readonly Label _lblPlAssigned = new Label
        {
            Dock = DockStyle.Bottom,
            AutoSize = false,
            UseMnemonic = false,
            Tag = "muted",
            TextAlign = ContentAlignment.MiddleLeft
        };
        private readonly Label _lblNoPlItems = new Label
        {
            AutoSize = false,
            UseMnemonic = false,
            TextAlign = ContentAlignment.MiddleCenter,
            Tag = "muted",
            Text = "Danh sách phát chưa có ảnh/clip nào. Bấm \"Thêm từ thư viện…\" để thêm."
        };
        private readonly Label _lblNoPlMusic = new Label
        {
            AutoSize = false,
            UseMnemonic = false,
            TextAlign = ContentAlignment.MiddleCenter,
            Tag = "muted",
            Text = "Chưa có nhạc nền."
        };

        private FlatButton _btnPlAdd;
        private FlatButton _btnPlRename;
        private FlatButton _btnPlDelete;

        private FlatButton _btnItemAdd;
        private FlatButton _btnItemSchedule;
        private FlatButton _btnItemUp;
        private FlatButton _btnItemDown;
        private FlatButton _btnItemRemove;

        private FlatButton _btnMusicAdd;
        private FlatButton _btnMusicUp;
        private FlatButton _btnMusicDown;
        private FlatButton _btnMusicRemove;

        private bool _bindingPlaylists;
        private int _dragRowIndex = -1;
        private Point _dragStartPoint = Point.Empty;

        private void BuildPlaylistsTab(float s)
        {
            int pad = (int)Math.Round(8 * s);
            _tabPlaylists.Padding = new Padding(pad);

            var root = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1,
                Margin = new Padding(0)
            };
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, (int)Math.Round(248 * s)));
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

            Panel leftPane = BuildPlaylistsLeftPane(s);
            Panel rightPane = BuildPlaylistsRightPane(s);
            leftPane.Margin = new Padding(0, 0, pad, 0);
            rightPane.Margin = new Padding(0);

            root.Controls.Add(leftPane, 0, 0);
            root.Controls.Add(rightPane, 1, 0);
            _tabPlaylists.Controls.Add(root);
        }

        private Panel BuildPlaylistsLeftPane(float s)
        {
            var pane = new Panel { Dock = DockStyle.Fill };

            var lblTitle = new Label
            {
                Text = "Danh sách phát",
                Font = _boldFont,
                Dock = DockStyle.Top,
                Height = (int)Math.Round(26 * s),
                AutoSize = false,
                UseMnemonic = false,
                TextAlign = ContentAlignment.MiddleLeft
            };

            var btnRow = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = (int)Math.Round(42 * s),
                WrapContents = false,
                Padding = new Padding(0, (int)Math.Round(2 * s), 0, (int)Math.Round(4 * s))
            };
            _btnPlAdd = RegisterButton(TvUiHelpers.MakeButton(s, _font, "Thêm", "primary", delegate { OnAddPlaylistClick(); }));
            _btnPlRename = RegisterButton(TvUiHelpers.MakeButton(s, _font, "Đổi tên", null, delegate { OnRenamePlaylistClick(); }));
            _btnPlDelete = RegisterButton(TvUiHelpers.MakeButton(s, _font, "Xóa", "danger", delegate { OnDeletePlaylistClick(); }));
            _btnPlAdd.Width = (int)Math.Round(68 * s);
            _btnPlRename.Width = (int)Math.Round(82 * s);
            _btnPlDelete.Width = (int)Math.Round(64 * s);
            btnRow.Controls.Add(_btnPlAdd);
            btnRow.Controls.Add(_btnPlRename);
            btnRow.Controls.Add(_btnPlDelete);

            _lstPlaylists.Font = _font;
            _lstPlaylists.ItemHeight = (int)Math.Round(30 * s);
            _lstPlaylists.DisplayMember = "Name";
            _lstPlaylists.SelectedIndexChanged += delegate
            {
                if (!_bindingPlaylists)
                    RefreshCurrentPlaylistDetails();
            };

            pane.Controls.Add(_lstPlaylists);
            pane.Controls.Add(btnRow);
            pane.Controls.Add(lblTitle);
            _lstPlaylists.BringToFront();
            return pane;
        }

        private Panel BuildPlaylistsRightPane(float s)
        {
            var pane = new Panel { Dock = DockStyle.Fill };

            var split = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 2,
                Margin = new Padding(0)
            };
            split.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            split.RowStyles.Add(new RowStyle(SizeType.Percent, 64f));
            split.RowStyles.Add(new RowStyle(SizeType.Percent, 36f));

            Panel visualBlock = BuildVisualBlock(s);
            Panel musicBlock = BuildMusicBlock(s);
            visualBlock.Margin = new Padding(0, 0, 0, (int)Math.Round(6 * s));
            musicBlock.Margin = new Padding(0);

            split.Controls.Add(visualBlock, 0, 0);
            split.Controls.Add(musicBlock, 0, 1);

            _lblPlAssigned.Font = _smallFont;
            _lblPlAssigned.Height = (int)Math.Round(24 * s);

            pane.Controls.Add(split);
            pane.Controls.Add(_lblPlAssigned);
            split.BringToFront();
            return pane;
        }

        private Panel BuildVisualBlock(float s)
        {
            var block = new Panel { Dock = DockStyle.Fill };

            var bar = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = (int)Math.Round(42 * s),
                WrapContents = false,
                Padding = new Padding(0, (int)Math.Round(2 * s), 0, (int)Math.Round(4 * s))
            };
            var lbl = new Label
            {
                Text = "Hình (ảnh / clip):",
                Font = _boldFont,
                AutoSize = false,
                UseMnemonic = false,
                Width = (int)Math.Round(126 * s),
                Height = (int)Math.Round(34 * s),
                TextAlign = ContentAlignment.MiddleLeft
            };

            _btnItemAdd = RegisterButton(TvUiHelpers.MakeButton(s, _font, "Thêm từ thư viện…", "primary", delegate { OnAddPlaylistVisualItemsClick(); }));
            _btnItemSchedule = RegisterButton(TvUiHelpers.MakeButton(s, _font, "Khung giờ / Ngày…", null, delegate { OnEditItemScheduleClick(); }));
            _btnItemUp = RegisterButton(TvUiHelpers.MakeButton(s, _font, "Lên", null, delegate { MoveVisualItem(-1); }));
            _btnItemDown = RegisterButton(TvUiHelpers.MakeButton(s, _font, "Xuống", null, delegate { MoveVisualItem(1); }));
            _btnItemRemove = RegisterButton(TvUiHelpers.MakeButton(s, _font, "Bỏ", "danger", delegate { OnRemoveVisualItemClick(); }));

            bar.Controls.Add(lbl);
            bar.Controls.Add(_btnItemAdd);
            bar.Controls.Add(_btnItemSchedule);
            bar.Controls.Add(_btnItemUp);
            bar.Controls.Add(_btnItemDown);
            bar.Controls.Add(_btnItemRemove);

            TvUiHelpers.StyleGrid(_plItemsGrid, s, _font, 42);
            _plItemsGrid.ReadOnly = false;
            _plItemsGrid.AllowDrop = true;
            _plItemsGrid.EditMode = DataGridViewEditMode.EditOnEnter;

            _plItemsGrid.Columns.Add(TvUiHelpers.TextColumn(s, "colStt", "STT", 44));
            _plItemsGrid.Columns.Add(TvUiHelpers.ThumbColumn(s, "colThumb", 48));
            _plItemsGrid.Columns.Add(TvUiHelpers.TextColumn(s, "colName", "Tên", 190, true));
            _plItemsGrid.Columns.Add(TvUiHelpers.TextColumn(s, "colKind", "Loại", 64));

            var colSec = TvUiHelpers.TextColumn(s, "colSeconds", "Thời gian (s)", 96);
            colSec.ReadOnly = false;
            colSec.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            _plItemsGrid.Columns.Add(colSec);

            _plItemsGrid.Columns.Add(TvUiHelpers.TextColumn(s, "colHours", "Khung giờ", 100));
            _plItemsGrid.Columns.Add(TvUiHelpers.TextColumn(s, "colDays", "Ngày", 108));
            _plItemsGrid.Columns.Add(new DataGridViewCheckBoxColumn
            {
                Name = "colEnabled",
                HeaderText = "Đang dùng",
                Width = (int)Math.Round(78 * s),
                SortMode = DataGridViewColumnSortMode.NotSortable
            });

            WireVisualGridEvents();

            _lblNoPlItems.Font = _font;
            _plItemsGrid.Controls.Add(_lblNoPlItems);

            block.Controls.Add(_plItemsGrid);
            block.Controls.Add(bar);
            _plItemsGrid.BringToFront();
            return block;
        }

        private Panel BuildMusicBlock(float s)
        {
            var block = new Panel { Dock = DockStyle.Fill };

            var bar = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = (int)Math.Round(42 * s),
                WrapContents = false,
                Padding = new Padding(0, (int)Math.Round(2 * s), 0, (int)Math.Round(4 * s))
            };
            var lbl = new Label
            {
                Text = "Nhạc nền:",
                Font = _boldFont,
                AutoSize = false,
                UseMnemonic = false,
                Width = (int)Math.Round(84 * s),
                Height = (int)Math.Round(34 * s),
                TextAlign = ContentAlignment.MiddleLeft
            };

            _btnMusicAdd = RegisterButton(TvUiHelpers.MakeButton(s, _font, "Thêm nhạc…", null, delegate { OnAddPlaylistMusicClick(); }));
            _btnMusicUp = RegisterButton(TvUiHelpers.MakeButton(s, _font, "Lên", null, delegate { MoveMusicItem(-1); }));
            _btnMusicDown = RegisterButton(TvUiHelpers.MakeButton(s, _font, "Xuống", null, delegate { MoveMusicItem(1); }));
            _btnMusicRemove = RegisterButton(TvUiHelpers.MakeButton(s, _font, "Bỏ", "danger", delegate { OnRemoveMusicItemClick(); }));

            _chkPauseMusicOnClip.Font = _font;
            _chkPauseMusicOnClip.Margin = new Padding((int)Math.Round(10 * s), (int)Math.Round(7 * s), 0, 0);
            _chkPauseMusicOnClip.CheckedChanged += OnPauseMusicOnClipChanged;

            bar.Controls.Add(lbl);
            bar.Controls.Add(_btnMusicAdd);
            bar.Controls.Add(_btnMusicUp);
            bar.Controls.Add(_btnMusicDown);
            bar.Controls.Add(_btnMusicRemove);
            bar.Controls.Add(_chkPauseMusicOnClip);

            TvUiHelpers.StyleGrid(_plMusicGrid, s, _font, 30);
            _plMusicGrid.Columns.Add(TvUiHelpers.TextColumn(s, "colMStt", "STT", 44));
            _plMusicGrid.Columns.Add(TvUiHelpers.TextColumn(s, "colMName", "Tên bài nhạc", 280, true));
            _plMusicGrid.Columns.Add(TvUiHelpers.TextColumn(s, "colMDur", "Thời lượng", 90));
            _plMusicGrid.SelectionChanged += delegate { UpdatePlaylistActionButtons(); };
            _plMusicGrid.Resize += delegate { LayoutEmptyOverlay(_plMusicGrid, _lblNoPlMusic); };

            _lblNoPlMusic.Font = _font;
            _plMusicGrid.Controls.Add(_lblNoPlMusic);

            block.Controls.Add(_plMusicGrid);
            block.Controls.Add(bar);
            _plMusicGrid.BringToFront();
            return block;
        }

        private TvPlaylist SelectedPlaylist()
        {
            return _lstPlaylists.SelectedItem as TvPlaylist;
        }

        private void RefreshPlaylistsList(string selectId)
        {
            string targetId = selectId;
            if (string.IsNullOrEmpty(targetId))
            {
                TvPlaylist cur = SelectedPlaylist();
                if (cur != null)
                    targetId = cur.Id;
            }

            _bindingPlaylists = true;
            try
            {
                _lstPlaylists.Items.Clear();
                int selIdx = 0;
                for (int i = 0; i < _config.Playlists.Count; i++)
                {
                    TvPlaylist pl = _config.Playlists[i];
                    _lstPlaylists.Items.Add(pl);
                    if (!string.IsNullOrEmpty(targetId) && string.Equals(pl.Id, targetId, StringComparison.OrdinalIgnoreCase))
                        selIdx = i;
                }
                if (_lstPlaylists.Items.Count > 0)
                    _lstPlaylists.SelectedIndex = selIdx;
            }
            finally
            {
                _bindingPlaylists = false;
            }

            RefreshCurrentPlaylistDetails();
        }

        private void OnAddPlaylistClick()
        {
            string name = PromptDialog.Ask(FindForm(), "THÊM DANH SÁCH PHÁT", "Nhập tên danh sách phát mới:", "");
            if (name == null)
                return;
            string err;
            TvPlaylist created = TvService.AddPlaylist(_config, name, out err);
            if (created == null)
            {
                Msg.Warning(FindForm(), err);
                return;
            }
            MarkDirty();
            RefreshPlaylistsList(created.Id);
        }

        private void OnRenamePlaylistClick()
        {
            TvPlaylist pl = SelectedPlaylist();
            if (pl == null || pl.IsDefault)
                return;
            string next = PromptDialog.Ask(FindForm(), "ĐỔI TÊN DANH SÁCH PHÁT", "Nhập tên mới cho danh sách phát:", pl.Name);
            if (next == null)
                return;
            string err;
            if (!TvService.RenamePlaylist(_config, pl.Id, next, out err))
            {
                Msg.Warning(FindForm(), err);
                return;
            }
            MarkDirty();
            RefreshPlaylistsList(pl.Id);
            RefreshDevicesGrid();
        }

        private void OnDeletePlaylistClick()
        {
            TvPlaylist pl = SelectedPlaylist();
            if (pl == null || pl.IsDefault)
                return;
            List<string> assigned = TvService.GetDeviceNamesUsingPlaylist(_config, pl.Id);
            string msg = assigned.Count > 0
                ? string.Format(
                    "Danh sách phát \"{0}\" đang gán cho {1} TV ({2}).\r\nXóa sẽ chuyển các TV này về danh sách \"Mặc định\". Bạn có chắc muốn xóa?",
                    pl.Name,
                    assigned.Count,
                    string.Join(", ", assigned.ToArray()))
                : "Xóa danh sách phát \"" + pl.Name + "\"?";
            if (!Msg.Confirm(FindForm(), msg))
                return;
            string err;
            if (!TvService.DeletePlaylist(_config, pl.Id, out err))
            {
                Msg.Warning(FindForm(), err);
                return;
            }
            MarkDirty();
            RefreshPlaylistsList(TvConfig.DefaultPlaylistId);
            RefreshDevicesGrid();
            RefreshLibraryGrid();
        }
    }
}
