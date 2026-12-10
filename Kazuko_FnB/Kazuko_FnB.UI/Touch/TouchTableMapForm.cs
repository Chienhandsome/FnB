using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Dialogs;

namespace Kazuko_FnB.UI.Touch
{
    /// <summary>
    /// Màn sơ đồ bàn cảm ứng G2 (giống ảnh gốc):
    /// nền xanh thép; lưới bàn 3x5 chỉ hiện tên bàn ở giữa (đỏ tươi = có khách, tím = đã in tạm tính, xám = trống);
    /// cột phải hẹp (~9%) gồm tên người dùng trên cùng, lưới khu vực 1x5 (màu DKHUVUC.MAUSAC),
    /// và 4 nút xếp 1 cột dọc ở đáy (Đang mở, Thống kê, Đóng, Đăng xuất); tự làm mới 20 giây.
    /// </summary>
    internal sealed class TouchTableMapForm : BaseForm, IScreenPreview
    {
        public const int DefaultAreaColumns = 1;
        public const int DefaultAreaRows = 5;
        public const int DefaultTableColumns = 3;
        public const int DefaultTableRows = 5;

        private readonly UserSession _session;
        private readonly TableService _service;

        private readonly TouchPagedGrid _tableGrid = new TouchPagedGrid(DefaultTableColumns, DefaultTableRows, 1f);
        private readonly Panel _rightPanel = new Panel();
        private readonly Label _lblUser = new Label();
        private readonly TouchPagedGrid _areaGrid = new TouchPagedGrid(DefaultAreaColumns, DefaultAreaRows, -1f);
        private readonly TouchButton _btnOpenBills = new TouchButton { Text = "Đang mở" };
        private readonly TouchButton _btnStats = new TouchButton { Text = "Thống kê" };
        private readonly TouchButton _btnClose = new TouchButton { Text = "Đóng" };
        private readonly TouchButton _btnLogout = new TouchButton { Text = "Đăng xuất" };
        private readonly Timer _refreshTimer = new Timer();

        private readonly Font _userFont;
        private readonly Font _btnFont;

        private readonly List<ServiceAreaInfo> _areas = new List<ServiceAreaInfo>();
        private readonly List<ServiceTableInfo> _allTables = new List<ServiceTableInfo>();
        private readonly List<ServiceTableInfo> _visibleTables = new List<ServiceTableInfo>();
        private string _selectedAreaId;
        private bool _previewMode;

        public bool LogoutRequested { get; private set; }

        internal bool SuppressPopup { get; set; }
        internal string LastMessageForTest { get; private set; }
        internal Func<string, bool> ConfirmOpenUnderRepairForTest { get; set; }
        internal Action<ServiceTableInfo, ServiceOrderHeader> OrderOpenedOverrideForTest { get; set; }
        internal Func<string, string, UserSession> ReLoginOverrideForTest { get; set; }

        internal TouchPagedGrid TableGridForTest { get { return _tableGrid; } }
        internal TouchPagedGrid AreaGridForTest { get { return _areaGrid; } }
        internal Timer RefreshTimerForTest { get { return _refreshTimer; } }
        internal TouchButton OpenBillsButtonForTest { get { return _btnOpenBills; } }
        internal TouchButton StatsButtonForTest { get { return _btnStats; } }
        internal TouchButton CloseButtonForTest { get { return _btnClose; } }
        internal TouchButton LogoutButtonForTest { get { return _btnLogout; } }
        internal string SelectedAreaIdForTest { get { return _selectedAreaId; } }

        public TouchTableMapForm(UserSession session)
        {
            if (session == null)
                throw new ArgumentNullException("session");
            _session = session;
            _service = new TableService(session);

            Text = "KAZUKO F&B - Sơ đồ bàn cảm ứng";
            FormBorderStyle = FormBorderStyle.None;
            WindowState = FormWindowState.Maximized;
            StartPosition = FormStartPosition.Manual;
            DoubleBuffered = true;
            BackColor = TouchPalette.MapBackground;

            _userFont = TouchPalette.CreateHeadingFont(-0.5f, FontStyle.Bold);
            _btnFont = TouchPalette.CreateHeadingFont(-1f, FontStyle.Bold);

            BuildControls();

            _refreshTimer.Interval = ServiceOrderConstants.TableMapRefreshIntervalMs;
            _refreshTimer.Tick += delegate { RefreshQuietly(); };

            ReloadData();
        }

        public static TouchTableMapForm CreateForPreview(UserSession session)
        {
            var form = new TouchTableMapForm(session);
            form._previewMode = true;
            form.SuppressPopup = true;
            form.StopAutoRefresh();
            form.WindowState = FormWindowState.Normal;
            form.Size = new Size(1366, 768);
            return form;
        }

        public void Preview(string option)
        {
            Size sz;
            if (TouchModeRunner.ParsePreviewSize(option, out sz))
            {
                WindowState = FormWindowState.Normal;
                Size = sz;
                PerformLayout();
            }
        }

        public void StartAutoRefresh()
        {
            if (_previewMode || IsDisposed)
                return;
            _refreshTimer.Interval = ServiceOrderConstants.TableMapRefreshIntervalMs;
            if (!_refreshTimer.Enabled)
                _refreshTimer.Start();
        }

        public void StopAutoRefresh()
        {
            if (_refreshTimer.Enabled)
                _refreshTimer.Stop();
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            if (!_previewMode)
                StartAutoRefresh();
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            StopAutoRefresh();
            base.OnFormClosing(e);
        }

        private void BuildControls()
        {
            _tableGrid.SurfaceBackColor = TouchPalette.MapBackground;
            _tableGrid.EmptyText = "Khu vực này chưa có bàn.";
            _tableGrid.TileTapped += OnTableTileTapped;

            _rightPanel.BackColor = TouchPalette.MapBackground;

            _lblUser.Text = _session.DisplayName ?? _session.UserName ?? "";
            _lblUser.Font = _userFont;
            _lblUser.ForeColor = TouchPalette.TextLight;
            _lblUser.BackColor = TouchPalette.UserHeaderBack;
            _lblUser.TextAlign = ContentAlignment.MiddleCenter;
            _lblUser.AutoEllipsis = true;

            _areaGrid.SurfaceBackColor = TouchPalette.MapBackground;
            _areaGrid.EmptyText = "Chưa có khu vực";
            _areaGrid.TileTapped += OnAreaTileTapped;

            SetupActionButton(_btnOpenBills, TouchPalette.MapOpenBillsBack);
            SetupActionButton(_btnStats, TouchPalette.MapStatsBack);
            SetupActionButton(_btnClose, TouchPalette.MapCloseBack);
            SetupActionButton(_btnLogout, TouchPalette.MapLogoutBack);
            _btnStats.Enabled = TouchStatsCalculator.CanViewStats(_session);

            _btnOpenBills.Click += delegate { DoOpenBills(); };
            _btnStats.Click += delegate { DoOpenStats(); };
            _btnClose.Click += delegate { LogoutRequested = false; Close(); };
            _btnLogout.Click += delegate { LogoutRequested = true; Close(); };

            _rightPanel.Controls.AddRange(new Control[]
            {
                _lblUser, _areaGrid, _btnOpenBills, _btnStats, _btnClose, _btnLogout
            });

            Controls.Add(_tableGrid);
            Controls.Add(_rightPanel);
        }

        private void SetupActionButton(TouchButton btn, Color fill)
        {
            btn.Font = _btnFont;
            btn.FillColor = fill;
            btn.ForeColor = TouchPalette.TextLight;
            btn.BorderColor = TouchPalette.ButtonLightBorder;
            btn.MultiLine = true;
            btn.CornerRadius = 6;
        }

        public void ReloadData()
        {
            _areas.Clear();
            List<ServiceAreaInfo> loadedAreas = _service.LoadAreas();
            if (loadedAreas != null)
                _areas.AddRange(loadedAreas);

            _allTables.Clear();
            List<ServiceTableInfo> loadedTables = _service.LoadTables();
            if (loadedTables != null)
                _allTables.AddRange(loadedTables);

            if (string.IsNullOrEmpty(_selectedAreaId)
                || !_areas.Exists(a => string.Equals(a.Id, _selectedAreaId, StringComparison.Ordinal)))
            {
                _selectedAreaId = _areas.Count > 0 ? _areas[0].Id : null;
            }

            RenderAreas();
            RenderTablesForSelectedArea(false);
        }

        private void RefreshQuietly()
        {
            if (IsDisposed)
                return;
            try
            {
                ReloadData();
            }
            catch
            {
                // Làm tươi nền: bỏ qua lỗi tạm thời (giống TableMapView).
            }
        }

        private void RenderAreas()
        {
            var tiles = new List<TouchGridTile>(_areas.Count);
            for (int i = 0; i < _areas.Count; i++)
            {
                ServiceAreaInfo area = _areas[i];
                Color fill = TouchPalette.ResolveDataColor(area.ColorArgb, TouchPalette.DefaultAreaBack);
                tiles.Add(new TouchGridTile
                {
                    Tag = area,
                    Title = area.Name ?? "",
                    BackColor = fill,
                    ForeColor = TouchPalette.ReadableForeColor(fill),
                    IsSelected = string.Equals(area.Id, _selectedAreaId, StringComparison.Ordinal)
                });
            }
            _areaGrid.SetItems(tiles, false);
        }

        private void RenderTablesForSelectedArea(bool resetPage)
        {
            _visibleTables.Clear();
            for (int i = 0; i < _allTables.Count; i++)
            {
                ServiceTableInfo tb = _allTables[i];
                if (string.IsNullOrEmpty(_selectedAreaId)
                    || string.Equals(tb.AreaId, _selectedAreaId, StringComparison.Ordinal))
                {
                    _visibleTables.Add(tb);
                }
            }
            _visibleTables.Sort((a, b) => string.Compare(a.Name, b.Name, StringComparison.CurrentCultureIgnoreCase));

            var tiles = new List<TouchGridTile>(_visibleTables.Count);
            for (int i = 0; i < _visibleTables.Count; i++)
            {
                ServiceTableInfo tb = _visibleTables[i];
                Color fill = TouchPalette.ResolveTableBackColor(tb.Status);
                // Giống ảnh gốc: ô bàn CHỈ hiện tên bàn ở giữa, phân biệt trạng thái bằng màu.
                tiles.Add(new TouchGridTile
                {
                    Tag = tb,
                    Title = tb.Name ?? "",
                    BackColor = fill,
                    ForeColor = TouchPalette.ReadableForeColor(fill)
                });
            }
            _tableGrid.SetItems(tiles, resetPage);
        }

        private void OnAreaTileTapped(object sender, TouchTileTapEventArgs e)
        {
            var area = e.Tile != null ? e.Tile.Tag as ServiceAreaInfo : null;
            if (area == null)
                return;
            _selectedAreaId = area.Id;
            RenderAreas();
            RenderTablesForSelectedArea(true);
        }

        private void OnTableTileTapped(object sender, TouchTileTapEventArgs e)
        {
            var table = e.Tile != null ? e.Tile.Tag as ServiceTableInfo : null;
            if (table == null)
                return;
            OpenTableScreen(table);
        }

        internal int FindTableVisibleIndexForTest(string tableId)
        {
            for (int i = 0; i < _visibleTables.Count; i++)
            {
                if (string.Equals(_visibleTables[i].Id, tableId, StringComparison.Ordinal))
                    return i;
            }
            return -1;
        }

        internal int FindAreaIndexForTest(string areaId)
        {
            for (int i = 0; i < _areas.Count; i++)
            {
                if (string.Equals(_areas[i].Id, areaId, StringComparison.Ordinal))
                    return i;
            }
            return -1;
        }

        private void OpenTableScreen(ServiceTableInfo table)
        {
            ServiceOpResult selectRes = _service.SelectTable(table.Id);
            if (!selectRes.Ok)
            {
                ShowWarning(selectRes.ErrorMessage);
                return;
            }

            bool opened = false;
            try
            {
                ServiceOrderHeader bill = selectRes.Bill;
                if (bill == null)
                {
                    ServiceOpResult openRes = _service.OpenTable(table.Id, false);
                    if (openRes.NeedsConfirmation)
                    {
                        bool confirmed = ConfirmOpenUnderRepairForTest != null
                            ? ConfirmOpenUnderRepairForTest(openRes.ErrorMessage)
                            : (!SuppressPopup && Msg.Confirm(this, openRes.ErrorMessage));
                        if (!confirmed)
                            return;
                        openRes = _service.OpenTable(table.Id, true);
                    }
                    if (!openRes.Ok)
                    {
                        ShowWarning(openRes.ErrorMessage);
                        return;
                    }
                    bill = openRes.Bill;
                    if (!string.IsNullOrEmpty(openRes.PromotionWarning))
                        ShowWarning(openRes.PromotionWarning);
                }
                else if (!string.IsNullOrEmpty(selectRes.PromotionWarning))
                {
                    ShowWarning(selectRes.PromotionWarning);
                }

                opened = true;
                if (OrderOpenedOverrideForTest != null)
                {
                    OrderOpenedOverrideForTest(table, bill);
                    return;
                }

                StopAutoRefresh();
                try
                {
                    using (var orderForm = new TouchOrderForm(_session, _service, table, bill))
                    {
                        orderForm.SuppressPopup = SuppressPopup;
                        orderForm.ShowDialog(this);
                    }
                }
                finally
                {
                    ReloadData();
                    StartAutoRefresh();
                }
            }
            finally
            {
                // Nếu SelectTable đã giữ khóa nhưng không mở màn gọi món (từ chối sửa chữa, OpenTable lỗi) thì phải nhả khóa.
                if (!opened)
                {
                    try { _service.UnlockTable(table.Id); } catch { }
                }
            }
        }

        private void DoOpenBills()
        {
            ServiceTableInfo picked = TouchOpenBillsDialog.Ask(this, _service, SuppressPopup);
            if (picked == null)
            {
                ReloadData();
                return;
            }
            OpenTableScreen(picked);
        }

        internal void TriggerOpenStatsForTest()
        {
            DoOpenStats();
        }

        private void DoOpenStats()
        {
            if (!TouchStatsCalculator.CanUseStats(_session))
            {
                UserSession verified = ReLoginOverrideForTest != null
                    ? ReLoginOverrideForTest(ServiceOrderConstants.FuncThongKe, "Thống kê")
                    : TouchReLoginDialog.Ask(this, _session.DatabasePath, ServiceOrderConstants.FuncThongKe, "Thống kê", SuppressPopup);
                if (verified == null)
                {
                    if (SuppressPopup && ReLoginOverrideForTest == null)
                        ShowWarning(ServiceOrderConstants.NoPermission);
                    return;
                }
            }

            if (TouchStatsForm.PromptOverrideForTest != null)
            {
                TouchStatsForm.PromptOverrideForTest(_session);
                return;
            }
            if (SuppressPopup)
                return;

            StopAutoRefresh();
            try
            {
                using (var statsForm = new TouchStatsForm(_session))
                {
                    statsForm.SuppressPopup = SuppressPopup;
                    statsForm.ShowDialog(this);
                }
            }
            finally
            {
                ReloadData();
                StartAutoRefresh();
            }
        }

        private void ShowWarning(string message)
        {
            LastMessageForTest = message;
            if (!SuppressPopup)
                Msg.Warning(this, message);
        }

        protected override void OnLayout(LayoutEventArgs levent)
        {
            base.OnLayout(levent);
            int w = ClientSize.Width;
            int h = ClientSize.Height;
            if (w < 300 || h < 240)
                return;

            float s = DeviceDpi / 96f;
            int pad = Math.Max(3, (int)(4 * s));
            int gap = Math.Max(4, (int)(5 * s));
            // Cột phải hẹp ~9% chiều rộng như ảnh gốc (co giãn đủ chữ ở 125% DPI)
            int rightW = Math.Max((int)(118 * s), Math.Min((int)(164 * s), w * 9 / 100));
            int leftW = Math.Max(200, w - rightW);

            _tableGrid.SetBounds(pad, pad, Math.Max(100, leftW - pad * 2), Math.Max(100, h - pad * 2));
            _rightPanel.SetBounds(leftW, 0, rightW, h);

            int rw = Math.Max(60, rightW - pad * 2);
            int userH = Math.Max(28, (int)(32 * s));
            _lblUser.SetBounds(pad, pad, rw, userH);

            int btnH = Math.Max(44, Math.Min((int)(56 * s), (h - userH - pad * 3) / 9));
            int btnsTotalH = btnH * 4 + gap * 3;
            int btnsY = h - pad - btnsTotalH;

            _btnOpenBills.SetBounds(pad, btnsY, rw, btnH);
            _btnStats.SetBounds(pad, btnsY + (btnH + gap), rw, btnH);
            _btnClose.SetBounds(pad, btnsY + (btnH + gap) * 2, rw, btnH);
            _btnLogout.SetBounds(pad, btnsY + (btnH + gap) * 3, rw, btnH);

            int areaY = _lblUser.Bottom + gap;
            int areaH = Math.Max(80, btnsY - areaY - gap);
            _areaGrid.SetBounds(pad, areaY, rw, areaH);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                StopAutoRefresh();
                _refreshTimer.Dispose();
                _userFont.Dispose();
                _btnFont.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
