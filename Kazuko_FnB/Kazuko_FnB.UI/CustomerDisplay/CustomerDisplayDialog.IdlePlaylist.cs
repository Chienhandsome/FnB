using System;
using System.Collections.Generic;
using System.Windows.Forms;
using Kazuko_FnB.Services.CustomerDisplay;
using Kazuko_FnB.Services.Tv;
using Kazuko_FnB.UI.Controls;

namespace Kazuko_FnB.UI.CustomerDisplay
{
    /// <summary>
    /// Ô "Lúc rảnh chiếu danh sách phát" + combo chọn danh sách phát dùng chung từ TV quảng cáo
    /// cho <see cref="CustomerDisplayDialog"/> (docs/specs/tv-quang-cao/nghiep-vu.md §7).
    /// </summary>
    internal sealed partial class CustomerDisplayDialog
    {
        private sealed class PlaylistOption
        {
            public string Id;
            public string Name;

            public override string ToString()
            {
                return Name ?? "";
            }
        }

        private readonly ThemedCheckBox _chkIdlePlaylist = new ThemedCheckBox
        {
            Text = "Lúc rảnh chiếu danh sách phát:",
            AutoSize = false
        };
        private readonly ComboBox _cboIdlePlaylist = new ComboBox
        {
            DropDownStyle = ComboBoxStyle.DropDownList
        };

        private Panel BuildIdlePlaylistBar(float s)
        {
            var bar = new Panel
            {
                Dock = DockStyle.Top,
                Height = (int)(36 * s),
                Padding = new Padding((int)(10 * s), (int)(2 * s), (int)(10 * s), (int)(2 * s))
            };

            var tbl = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1,
                Margin = new Padding(0)
            };
            tbl.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, (int)(236 * s)));
            tbl.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            tbl.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

            _chkIdlePlaylist.Font = _font;
            _chkIdlePlaylist.Dock = DockStyle.Fill;
            _chkIdlePlaylist.Margin = new Padding(0, 0, (int)(8 * s), 0);

            _cboIdlePlaylist.Font = _font;
            _cboIdlePlaylist.Dock = DockStyle.Fill;
            _cboIdlePlaylist.Margin = new Padding(0, (int)(3 * s), 0, (int)(3 * s));

            tbl.Controls.Add(_chkIdlePlaylist, 0, 0);
            tbl.Controls.Add(_cboIdlePlaylist, 1, 0);
            bar.Controls.Add(tbl);
            return bar;
        }

        private void LoadIdlePlaylistControls(CustomerDisplaySettings settings)
        {
            bool enabled = settings != null && settings.IdlePlaylistEnabled;
            string savedId = settings != null ? (settings.IdlePlaylistId ?? "") : "";

            _cboIdlePlaylist.Items.Clear();
            List<TvPlaylist> playlists = null;
            try
            {
                TvConfig tvCfg = new TvConfigStore(_session.DatabasePath).Load();
                playlists = tvCfg != null ? tvCfg.Playlists : null;
            }
            catch
            {
                playlists = null;
            }

            if (playlists == null || playlists.Count == 0)
            {
                _cboIdlePlaylist.Items.Add(new PlaylistOption
                {
                    Id = TvConfig.DefaultPlaylistId,
                    Name = TvConfig.DefaultPlaylistName
                });
            }
            else
            {
                for (int i = 0; i < playlists.Count; i++)
                {
                    TvPlaylist pl = playlists[i];
                    if (pl == null || string.IsNullOrWhiteSpace(pl.Id))
                        continue;
                    _cboIdlePlaylist.Items.Add(new PlaylistOption
                    {
                        Id = pl.Id,
                        Name = string.IsNullOrWhiteSpace(pl.Name) ? TvConfig.DefaultPlaylistName : pl.Name
                    });
                }
            }

            int selIdx = 0;
            if (!string.IsNullOrWhiteSpace(savedId))
            {
                for (int i = 0; i < _cboIdlePlaylist.Items.Count; i++)
                {
                    var opt = _cboIdlePlaylist.Items[i] as PlaylistOption;
                    if (opt != null && string.Equals(opt.Id, savedId, StringComparison.OrdinalIgnoreCase))
                    {
                        selIdx = i;
                        break;
                    }
                }
            }
            if (_cboIdlePlaylist.Items.Count > 0)
                _cboIdlePlaylist.SelectedIndex = selIdx;

            _chkIdlePlaylist.Checked = enabled;
            _cboIdlePlaylist.Enabled = enabled;
        }

        private void WireIdlePlaylistEvents()
        {
            _chkIdlePlaylist.CheckedChanged += delegate
            {
                _cboIdlePlaylist.Enabled = _chkIdlePlaylist.Checked;
                MarkDirty();
            };
            _cboIdlePlaylist.SelectedIndexChanged += delegate { MarkDirty(); };
        }

        private void ApplyIdlePlaylistToSettings(CustomerDisplaySettings target)
        {
            if (target == null)
                return;
            var sel = _cboIdlePlaylist.SelectedItem as PlaylistOption;
            target.IdlePlaylistEnabled = _chkIdlePlaylist.Checked;
            target.IdlePlaylistId = sel != null ? (sel.Id ?? TvConfig.DefaultPlaylistId) : TvConfig.DefaultPlaylistId;
        }
    }
}
