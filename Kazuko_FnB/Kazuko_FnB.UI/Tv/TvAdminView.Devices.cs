using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Windows.Forms;
using Kazuko_FnB.Services.Remote;
using Kazuko_FnB.Services.Tv;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Controls;

namespace Kazuko_FnB.UI.Tv
{
    /// <summary>Tab 1 — TV: lưới danh sách TV quảng cáo, thêm/sửa/xóa, ghép QR, thu hồi, tải lại và trạng thái runtime.</summary>
    internal sealed partial class TvAdminView
    {
        private const string ServerOffTooltip = "Cần bật máy chủ LAN (mục Từ xa) trước khi ghép hoặc điều khiển TV.";

        private readonly FlowLayoutPanel _devToolbar = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            WrapContents = false
        };
        private readonly DataGridView _devicesGrid = new DataGridView { Dock = DockStyle.Fill };
        private readonly Label _lblNoDevices = new Label
        {
            AutoSize = false,
            UseMnemonic = false,
            TextAlign = ContentAlignment.MiddleCenter,
            Tag = "muted",
            Text = "Chưa có TV nào. Bấm \"Thêm TV\" để tạo TV quảng cáo."
        };

        private FlatButton _btnAddDevice;
        private FlatButton _btnEditDevice;
        private FlatButton _btnDeleteDevice;
        private FlatButton _btnPairDevice;
        private FlatButton _btnRevokeDevice;
        private FlatButton _btnReloadDevice;
        private Control _lastDisabledTipTarget;

        private void BuildDevicesTab(float s)
        {
            int pad = (int)Math.Round(8 * s);
            _tabDevices.Padding = new Padding(pad);

            _devToolbar.Height = (int)Math.Round(44 * s);
            _devToolbar.Padding = new Padding(0, (int)Math.Round(2 * s), 0, (int)Math.Round(6 * s));

            _btnAddDevice = RegisterButton(TvUiHelpers.MakeButton(s, _font, "Thêm TV", "primary", delegate { OnAddDeviceClick(); }));
            _btnEditDevice = RegisterButton(TvUiHelpers.MakeButton(s, _font, "Sửa", null, delegate { OnEditDeviceClick(); }));
            _btnDeleteDevice = RegisterButton(TvUiHelpers.MakeButton(s, _font, "Xóa", "danger", delegate { OnDeleteDeviceClick(); }));

            _btnPairDevice = RegisterButton(TvUiHelpers.MakeButton(s, _font, "Ghép / Ghép lại", null, delegate { OnPairDeviceClick(); }));
            _btnRevokeDevice = RegisterButton(TvUiHelpers.MakeButton(s, _font, "Thu hồi", null, delegate { OnRevokeDeviceClick(); }));
            _btnReloadDevice = RegisterButton(TvUiHelpers.MakeButton(s, _font, "Tải lại TV", null, delegate { OnReloadDeviceClick(); }));
            _btnReloadDevice.Icon = IconCatalog.Named("refresh");
            _btnReloadDevice.Width += (int)Math.Round((_btnReloadDevice.IconSize + 6) * s);

            var spacer = new Panel { Width = (int)Math.Round(12 * s), Height = 1, Margin = new Padding(0) };

            _devToolbar.Controls.Add(_btnAddDevice);
            _devToolbar.Controls.Add(_btnEditDevice);
            _devToolbar.Controls.Add(_btnDeleteDevice);
            _devToolbar.Controls.Add(spacer);
            _devToolbar.Controls.Add(_btnPairDevice);
            _devToolbar.Controls.Add(_btnRevokeDevice);
            _devToolbar.Controls.Add(_btnReloadDevice);
            _devToolbar.MouseMove += OnDevToolbarMouseMove;
            _devToolbar.MouseLeave += delegate { HideDisabledToolTip(); };

            TvUiHelpers.StyleGrid(_devicesGrid, s, _font, 32);
            _devicesGrid.Columns.Add(TvUiHelpers.TextColumn(s, "colDevName", "Tên TV", 160));
            _devicesGrid.Columns.Add(TvUiHelpers.TextColumn(s, "colDevArea", "Khu vực", 120));
            _devicesGrid.Columns.Add(TvUiHelpers.TextColumn(s, "colDevPlaylist", "Danh sách phát", 140));
            _devicesGrid.Columns.Add(TvUiHelpers.TextColumn(s, "colDevStatus", "Trạng thái", 115));
            _devicesGrid.Columns.Add(TvUiHelpers.TextColumn(s, "colDevLastSeen", "Lần cuối", 120));
            _devicesGrid.Columns.Add(TvUiHelpers.TextColumn(s, "colDevIp", "IP", 110));
            _devicesGrid.Columns.Add(TvUiHelpers.TextColumn(s, "colDevPlaying", "Đang chiếu", 150, true));
            _devicesGrid.Columns.Add(TvUiHelpers.TextColumn(s, "colDevError", "Lỗi gần nhất", 150));

            _devicesGrid.SelectionChanged += delegate { UpdateDeviceActionButtons(); };
            _devicesGrid.CellDoubleClick += delegate (object sender, DataGridViewCellEventArgs e)
            {
                if (e.RowIndex >= 0)
                    OnEditDeviceClick();
            };
            _devicesGrid.CellPainting += OnDevicesGridCellPainting;
            _devicesGrid.Resize += delegate { LayoutEmptyOverlay(_devicesGrid, _lblNoDevices); };

            _lblNoDevices.Font = _font;
            _devicesGrid.Controls.Add(_lblNoDevices);

            _tabDevices.Controls.Add(_devicesGrid);
            _tabDevices.Controls.Add(_devToolbar);
            _devicesGrid.BringToFront();
        }

        private void OnDevToolbarMouseMove(object sender, MouseEventArgs e)
        {
            Control hit = _devToolbar.GetChildAtPoint(e.Location);
            bool isTvNetBtn = hit == _btnPairDevice || hit == _btnRevokeDevice || hit == _btnReloadDevice;
            if (isTvNetBtn && !hit.Enabled && !RemoteOrderHost.Instance.IsRunning)
            {
                if (_lastDisabledTipTarget != hit)
                {
                    _lastDisabledTipTarget = hit;
                    _toolTip.Show(ServerOffTooltip, _devToolbar, hit.Left + (int)(8 * _scale), hit.Bottom + (int)(4 * _scale), 2500);
                }
            }
            else
            {
                HideDisabledToolTip();
            }
        }

        private void HideDisabledToolTip()
        {
            if (_lastDisabledTipTarget != null)
            {
                _lastDisabledTipTarget = null;
                _toolTip.Hide(_devToolbar);
            }
        }

        private void RefreshDevicesGrid()
        {
            if (_config == null)
                return;
            string selectedId = SelectedDeviceId();
            _devicesGrid.Rows.Clear();
            DateTime now = DateTime.Now;
            Dictionary<string, TvDeviceRuntimeInfo> runtimes = RemoteOrderHost.Instance.GetTvRuntimeSnapshots();
            int restoreIdx = -1;

            for (int i = 0; i < _config.Devices.Count; i++)
            {
                TvDevice d = _config.Devices[i];
                string areaName = "";
                if (!string.IsNullOrEmpty(d.AreaId))
                    _areaNames.TryGetValue(d.AreaId, out areaName);

                TvPlaylist pl = TvService.FindPlaylist(_config, d.PlaylistId);
                string plName = pl != null ? pl.Name : TvConfig.DefaultPlaylistName;

                TvDeviceRuntimeInfo rt = null;
                if (runtimes != null && !string.IsNullOrEmpty(d.Id))
                    runtimes.TryGetValue(d.Id, out rt);

                DateTime? lastSeenAt = rt != null ? rt.LastSeenAt : null;
                string status = TvDeviceRuntimeStore.ComputeStatusText(d.TokenHash, lastSeenAt, now);
                string lastSeen = lastSeenAt.HasValue
                    ? lastSeenAt.Value.ToString("dd/MM HH:mm:ss", CultureInfo.InvariantCulture)
                    : "";

                int idx = _devicesGrid.Rows.Add(
                    d.Name ?? "",
                    areaName ?? "",
                    plName,
                    status,
                    lastSeen,
                    rt != null ? (rt.LastIp ?? "") : "",
                    rt != null ? (rt.NowPlaying ?? "") : "",
                    rt != null ? (rt.LastError ?? "") : "");
                _devicesGrid.Rows[idx].Tag = d;
                if (selectedId != null && string.Equals(d.Id, selectedId, StringComparison.OrdinalIgnoreCase))
                    restoreIdx = idx;
            }

            if (restoreIdx >= 0 && restoreIdx < _devicesGrid.Rows.Count)
                _devicesGrid.Rows[restoreIdx].Selected = true;

            _lblNoDevices.Visible = _devicesGrid.Rows.Count == 0;
            LayoutEmptyOverlay(_devicesGrid, _lblNoDevices);
            UpdateDeviceActionButtons();
        }

        private void RefreshDevicesRuntimeCells()
        {
            if (_devicesGrid.Rows.Count == 0)
                return;
            DateTime now = DateTime.Now;
            Dictionary<string, TvDeviceRuntimeInfo> runtimes = RemoteOrderHost.Instance.GetTvRuntimeSnapshots();
            for (int i = 0; i < _devicesGrid.Rows.Count; i++)
            {
                DataGridViewRow row = _devicesGrid.Rows[i];
                var d = row.Tag as TvDevice;
                if (d == null)
                    continue;
                TvDeviceRuntimeInfo rt = null;
                if (runtimes != null && !string.IsNullOrEmpty(d.Id))
                    runtimes.TryGetValue(d.Id, out rt);

                DateTime? lastSeenAt = rt != null ? rt.LastSeenAt : null;
                row.Cells["colDevStatus"].Value = TvDeviceRuntimeStore.ComputeStatusText(d.TokenHash, lastSeenAt, now);
                row.Cells["colDevLastSeen"].Value = lastSeenAt.HasValue
                    ? lastSeenAt.Value.ToString("dd/MM HH:mm:ss", CultureInfo.InvariantCulture)
                    : "";
                row.Cells["colDevIp"].Value = rt != null ? (rt.LastIp ?? "") : "";
                row.Cells["colDevPlaying"].Value = rt != null ? (rt.NowPlaying ?? "") : "";
                row.Cells["colDevError"].Value = rt != null ? (rt.LastError ?? "") : "";
            }
        }

        private void OnDevicesGridCellPainting(object sender, DataGridViewCellPaintingEventArgs e)
        {
            if (e.RowIndex < 0 || e.ColumnIndex < 0 || _devicesGrid.Columns[e.ColumnIndex].Name != "colDevStatus")
                return;
            e.PaintBackground(e.CellBounds, true);
            ThemeTokens t = ThemeManager.Current;
            bool selected = (e.State & DataGridViewElementStates.Selected) != 0;
            string text = Convert.ToString(e.FormattedValue) ?? "";
            Color dotColor = text == "Đang mở" ? t.Success : t.TextMuted;
            Color textColor = selected ? t.OnPrimary : (text == "Đang mở" ? t.Success : t.TextMuted);

            int dotSize = Math.Max(7, (int)Math.Round(8 * _scale));
            int dotX = e.CellBounds.Left + (int)Math.Round(8 * _scale);
            int dotY = e.CellBounds.Top + (e.CellBounds.Height - dotSize) / 2;

            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            if (text == "Chưa ghép")
            {
                using (var pen = new Pen(selected ? t.OnPrimary : dotColor, 1.4f))
                    e.Graphics.DrawEllipse(pen, dotX, dotY, dotSize, dotSize);
            }
            else
            {
                using (var br = new SolidBrush(selected ? t.OnPrimary : dotColor))
                    e.Graphics.FillEllipse(br, dotX, dotY, dotSize, dotSize);
            }
            e.Graphics.SmoothingMode = SmoothingMode.Default;

            int textLeft = dotX + dotSize + (int)Math.Round(6 * _scale);
            var textRect = new Rectangle(textLeft, e.CellBounds.Top, Math.Max(0, e.CellBounds.Right - textLeft - 4), e.CellBounds.Height);
            TextRenderer.DrawText(e.Graphics, text, _font, textRect, textColor,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            e.Handled = true;
        }

        private TvDevice SelectedDevice()
        {
            if (_devicesGrid.SelectedRows.Count == 0)
                return null;
            return _devicesGrid.SelectedRows[0].Tag as TvDevice;
        }

        private string SelectedDeviceId()
        {
            TvDevice d = SelectedDevice();
            return d != null ? d.Id : null;
        }

        private void UpdateDeviceActionButtons()
        {
            if (_btnEditDevice == null)
                return;
            TvDevice sel = SelectedDevice();
            bool hasSel = sel != null;
            bool running = RemoteOrderHost.Instance.IsRunning;
            bool isPaired = hasSel && !string.IsNullOrWhiteSpace(sel.TokenHash);

            _btnEditDevice.Enabled = hasSel;
            _btnDeleteDevice.Enabled = hasSel;
            _btnPairDevice.Enabled = running && hasSel;
            _btnRevokeDevice.Enabled = running && isPaired;
            _btnReloadDevice.Enabled = running && isPaired;

            if (!running)
            {
                _toolTip.SetToolTip(_btnPairDevice, ServerOffTooltip);
                _toolTip.SetToolTip(_btnRevokeDevice, ServerOffTooltip);
                _toolTip.SetToolTip(_btnReloadDevice, ServerOffTooltip);
            }
            else
            {
                _toolTip.SetToolTip(_btnPairDevice, "Hiện mã QR và link ghép cho TV đang chọn");
                _toolTip.SetToolTip(_btnRevokeDevice, "Thu hồi quyền kết nối của TV đang chọn");
                _toolTip.SetToolTip(_btnReloadDevice, "Yêu cầu TV tải lại trang chiếu ở lần hỏi kế");
            }
        }

        private void OnAddDeviceClick()
        {
            TvDevice added = null;
            using (var dlg = new TvDeviceEditDialog(_config, null, _areas))
            {
                if (dlg.ShowDialog(FindForm()) != DialogResult.OK || dlg.Result == null)
                    return;
                string err;
                if (!TvService.UpsertDevice(_config, dlg.Result, out err))
                {
                    Msg.Warning(FindForm(), err);
                    return;
                }
                added = TvService.FindDevice(_config, dlg.Result.Id);
                if (added == null && _config.Devices.Count > 0)
                    added = _config.Devices[_config.Devices.Count - 1];
                MarkDirty();
                RefreshDevicesGrid();
                if (added != null)
                    SelectDeviceRow(added.Id);
                UpdatePlaylistAssignedLabel();
            }

            if (added != null && Msg.Confirm(FindForm(), "Đã thêm TV \"" + added.Name + "\". Ghép TV này ngay?"))
            {
                OnPairDeviceClick();
            }
        }

        private void OnEditDeviceClick()
        {
            TvDevice current = SelectedDevice();
            if (current == null)
                return;
            using (var dlg = new TvDeviceEditDialog(_config, current, _areas))
            {
                if (dlg.ShowDialog(FindForm()) != DialogResult.OK || dlg.Result == null)
                    return;
                string err;
                if (!TvService.UpsertDevice(_config, dlg.Result, out err))
                {
                    Msg.Warning(FindForm(), err);
                    return;
                }
                MarkDirty();
                RefreshDevicesGrid();
                SelectDeviceRow(dlg.Result.Id);
                UpdatePlaylistAssignedLabel();
            }
        }

        private void OnDeleteDeviceClick()
        {
            TvDevice current = SelectedDevice();
            if (current == null)
                return;
            if (!Msg.Confirm(FindForm(), "Xóa TV \"" + current.Name + "\"?"))
                return;
            TvService.DeleteDevice(_config, current.Id);
            MarkDirty();
            RefreshDevicesGrid();
            UpdatePlaylistAssignedLabel();
        }

        private void OnPairDeviceClick()
        {
            TvDevice current = SelectedDevice();
            if (current == null)
                return;
            if (!RemoteOrderHost.Instance.IsRunning)
            {
                Msg.Warning(FindForm(), ServerOffTooltip);
                return;
            }

            bool needSave = _dirty || TvService.FindDevice(_service.LoadConfig(), current.Id) == null;
            if (needSave)
            {
                if (!Msg.Confirm(FindForm(), "Cấu hình TV có thay đổi chưa ghi. Cần ghi cấu hình trước khi ghép TV — Ghi ngay?"))
                    return;
                if (!SaveConfig())
                    return;
                current = TvService.FindDevice(_config, current.Id);
                if (current == null)
                    return;
            }

            using (var dlg = new TvPairDialog(_service.DatabasePath, current, _autoIp))
            {
                dlg.ShowDialog(FindForm());
            }

            SyncServerManagedDeviceFieldsFromDisk();
            RefreshDevicesGrid();
            RefreshServerStatusBanner();
        }

        private void OnRevokeDeviceClick()
        {
            TvDevice current = SelectedDevice();
            if (current == null || string.IsNullOrWhiteSpace(current.TokenHash))
                return;
            if (!RemoteOrderHost.Instance.IsRunning)
            {
                Msg.Warning(FindForm(), ServerOffTooltip);
                return;
            }
            if (!Msg.Confirm(FindForm(), "Thu hồi TV \"" + current.Name + "\"? TV này sẽ bị ngắt và phải quét lại mã QR mới."))
                return;

            RemoteOrderHost.Instance.RevokeTvDevice(_service.DatabasePath, current.Id);
            current.TokenHash = "";
            current.PairedIp = "";
            RefreshDevicesGrid();
            RefreshServerStatusBanner();
            _lblFooterStatus.Text = "Đã thu hồi quyền kết nối của TV \"" + current.Name + "\".";
        }

        private void OnReloadDeviceClick()
        {
            TvDevice current = SelectedDevice();
            if (current == null || string.IsNullOrWhiteSpace(current.TokenHash))
                return;
            if (!RemoteOrderHost.Instance.IsRunning)
            {
                Msg.Warning(FindForm(), ServerOffTooltip);
                return;
            }

            RemoteOrderHost.Instance.RequestTvReload(current.Id);
            _lblFooterStatus.Text = "Đã gửi lệnh tải lại cho TV \"" + current.Name + "\" (áp dụng ở lần hỏi kế, tối đa 30 giây).";
        }

        private void SelectDeviceRow(string deviceId)
        {
            for (int i = 0; i < _devicesGrid.Rows.Count; i++)
            {
                var d = _devicesGrid.Rows[i].Tag as TvDevice;
                if (d != null && string.Equals(d.Id, deviceId, StringComparison.OrdinalIgnoreCase))
                {
                    _devicesGrid.ClearSelection();
                    _devicesGrid.Rows[i].Selected = true;
                    return;
                }
            }
        }

        private static void LayoutEmptyOverlay(DataGridView grid, Label label)
        {
            int top = grid.ColumnHeadersHeight;
            label.SetBounds(0, top, grid.ClientSize.Width, Math.Max(0, grid.ClientSize.Height - top));
        }
    }
}
