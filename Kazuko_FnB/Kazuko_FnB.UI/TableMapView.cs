using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Controls;

namespace Kazuko_FnB.UI
{
    /// <summary>
    /// Sơ đồ bàn chỉ đọc theo khu vực với 2 dải tab trên (TABHIENTHI=0) và dưới (TABHIENTHI=1, ẩn nếu rỗng)
    /// (docs/specs/su-dung-dich-vu.md §2.1, §2.3, §3.1). Không chứa SQL; mọi màu/cỡ chữ lấy từ ThemeTokens/ThemeManager.
    /// </summary>
    internal sealed partial class TableMapView : Panel
    {
        private readonly SplitContainer _split = new SplitContainer
        {
            Dock = DockStyle.Fill,
            Orientation = Orientation.Horizontal,
            Panel2Collapsed = true
        };
        private readonly ThemedTabControl _topTabs = new ThemedTabControl { Dock = DockStyle.Fill };
        private readonly ThemedTabControl _bottomTabs = new ThemedTabControl { Dock = DockStyle.Fill };
        private readonly ThemedContextMenu _emptyMenu = new ThemedContextMenu();
        private readonly ThemedContextMenu _busyMenu = new ThemedContextMenu();
        private readonly Timer _refreshTimer = new Timer();

        private readonly Dictionary<string, TableTileButton> _tilesById = new Dictionary<string, TableTileButton>(StringComparer.Ordinal);
        private readonly List<ServiceAreaInfo> _areas = new List<ServiceAreaInfo>();
        private readonly List<ServiceTableInfo> _tables = new List<ServiceTableInfo>();

        private Func<List<ServiceAreaInfo>> _areasLoader;
        private Func<List<ServiceTableInfo>> _tablesLoader;
        private string _selectedTableId;
        private ServiceTableInfo _contextTable;
        private bool _showBillNote;
        private int _sizeMode;
        private ThemeTokens _theme = ThemeManager.Current;

        public bool PickerMode { get; set; }

        public event EventHandler<ServiceTableInfo> TableSelected;
        public event EventHandler<ServiceTableInfo> TableDoubleClicked;
        public event EventHandler<ServiceTableInfo> OpenTableRequested;
        public event EventHandler<ServiceTableInfo> PayRequested;
        public event EventHandler<ServiceTableInfo> GroupPayRequested;
        public event EventHandler<ServiceTableInfo> TempPrintRequested;
        public event EventHandler<ServiceTableInfo> MoveTableRequested;
        public event EventHandler<ServiceTableInfo> MergeTableRequested;
        public event EventHandler<ServiceTableInfo> CancelBillRequested;
        public event EventHandler<string> UnsupportedActionRequested;

        internal ThemedTabControl TopTabsForTest { get { return _topTabs; } }
        internal ThemedTabControl BottomTabsForTest { get { return _bottomTabs; } }
        internal bool BottomSectionHiddenForTest { get { return _split.Panel2Collapsed; } }
        internal Timer RefreshTimerForTest { get { return _refreshTimer; } }

        internal TableTileButton FindTileForTest(string tableId)
        {
            TableTileButton btn;
            return tableId != null && _tilesById.TryGetValue(tableId, out btn) ? btn : null;
        }

        public TableMapView()
        {
            DoubleBuffered = true;
            _split.Panel1.Controls.Add(_topTabs);
            _split.Panel2.Controls.Add(_bottomTabs);
            Controls.Add(_split);
            BuildLegend();

            BuildContextMenus();

            _refreshTimer.Interval = ServiceOrderConstants.TableMapRefreshIntervalMs;
            _refreshTimer.Tick += delegate { RefreshTablesQuietly(); };

            ThemeManager.ThemeChanged += OnThemeChanged;
            ApplyTheme(ThemeManager.Current);
        }

        public void BindLoaders(Func<List<ServiceAreaInfo>> areasLoader, Func<List<ServiceTableInfo>> tablesLoader)
        {
            _areasLoader = areasLoader;
            _tablesLoader = tablesLoader;
        }

        public void StartAutoRefresh()
        {
            _refreshTimer.Interval = ServiceOrderConstants.TableMapRefreshIntervalMs;
            if (!_refreshTimer.Enabled)
                _refreshTimer.Start();
        }

        public void StopAutoRefresh()
        {
            if (_refreshTimer.Enabled)
                _refreshTimer.Stop();
        }

        public void ReloadAll()
        {
            if (_areasLoader == null || _tablesLoader == null)
                return;
            _showBillNote = SystemConfig.HienThiGhiChuTrenGiaoDienBan;
            _sizeMode = SystemConfig.KichThuocHienThiOGiaoDienDichVu;

            List<ServiceAreaInfo> areas = _areasLoader() ?? new List<ServiceAreaInfo>();
            List<ServiceTableInfo> tables = _tablesLoader() ?? new List<ServiceTableInfo>();
            RenderData(areas, tables);
        }

        public void RefreshTablesQuietly()
        {
            if (_areasLoader == null || _tablesLoader == null || IsDisposed)
                return;
            try
            {
                ReloadAll();
            }
            catch
            {
                // Spec §3.1: làm tươi nền dùng kết nối riêng, lỗi bỏ qua.
            }
        }

        public void RenderData(List<ServiceAreaInfo> areas, List<ServiceTableInfo> tables)
        {
            string topAreaId = SelectedAreaId(_topTabs);
            string bottomAreaId = SelectedAreaId(_bottomTabs);

            _areas.Clear();
            if (areas != null)
                _areas.AddRange(areas);
            _tables.Clear();
            if (tables != null)
                _tables.AddRange(tables);

            var topAreas = _areas.FindAll(a => a.ShowTab != 1);
            var bottomAreas = _areas.FindAll(a => a.ShowTab == 1);

            SuspendLayout();
            try
            {
                _tilesById.Clear();
                PopulateTabs(_topTabs, topAreas, topAreaId);
                PopulateTabs(_bottomTabs, bottomAreas, bottomAreaId);
                _split.Panel2Collapsed = bottomAreas.Count == 0;
                if (!_split.Panel2Collapsed && _split.Height > 200)
                    _split.SplitterDistance = Math.Max(100, _split.Height / 2);
            }
            finally
            {
                ResumeLayout(true);
            }
        }

        public void SelectTableVisual(string tableId)
        {
            _selectedTableId = tableId;
            foreach (KeyValuePair<string, TableTileButton> kv in _tilesById)
                kv.Value.SetSelected(string.Equals(kv.Key, tableId, StringComparison.Ordinal));
        }

        public ServiceTableInfo FindTable(string tableId)
        {
            if (string.IsNullOrEmpty(tableId))
                return null;
            return _tables.Find(t => string.Equals(t.Id, tableId, StringComparison.Ordinal));
        }

        public void ApplyTheme(ThemeTokens t)
        {
            _theme = t ?? ThemeManager.Current;
            BackColor = _theme.Background;
            _split.BackColor = _theme.Border;
            _split.Panel1.BackColor = _theme.Background;
            _split.Panel2.BackColor = _theme.Background;
            _topTabs.Invalidate(true);
            _bottomTabs.Invalidate(true);
            _legend.Invalidate();
            foreach (TableTileButton tile in _tilesById.Values)
                tile.ApplyTheme(_theme);
        }

        private void OnThemeChanged(object sender, EventArgs e)
        {
            if (!IsDisposed)
                ApplyTheme(ThemeManager.Current);
        }

        private void BuildContextMenus()
        {
            _emptyMenu.AddItem("Mở bàn", delegate
            {
                if (_contextTable != null && OpenTableRequested != null)
                    OpenTableRequested(this, _contextTable);
            });
            _busyMenu.AddItem("Thanh toán (F11)", delegate
            {
                if (_contextTable != null && PayRequested != null)
                    PayRequested(this, _contextTable);
            });
            _busyMenu.AddItem("Thanh toán chung", delegate
            {
                if (_contextTable != null && GroupPayRequested != null)
                    GroupPayRequested(this, _contextTable);
            });
            _busyMenu.AddItem("In tạm tính", delegate
            {
                if (_contextTable != null && TempPrintRequested != null)
                    TempPrintRequested(this, _contextTable);
            });
            _busyMenu.AddItem("Chuyển bàn", delegate
            {
                if (_contextTable != null && MoveTableRequested != null)
                    MoveTableRequested(this, _contextTable);
            });
            _busyMenu.AddItem("Gộp bàn", delegate
            {
                if (_contextTable != null && MergeTableRequested != null)
                    MergeTableRequested(this, _contextTable);
            });
            _busyMenu.AddSeparator();
            _busyMenu.AddItem("Hủy hóa đơn", delegate
            {
                if (_contextTable != null && CancelBillRequested != null)
                    CancelBillRequested(this, _contextTable);
            });
        }

        private void RaiseUnsupported(string name)
        {
            if (UnsupportedActionRequested != null)
                UnsupportedActionRequested(this, name);
        }

        private void PopulateTabs(ThemedTabControl tabs, List<ServiceAreaInfo> areas, string previousAreaId)
        {
            tabs.TabPages.Clear();
            float s = DeviceDpi / 96f;
            Size tileSize = TileSizeFor(_sizeMode, s);
            int selectedIndex = 0;

            for (int i = 0; i < areas.Count; i++)
            {
                ServiceAreaInfo area = areas[i];
                if (!string.IsNullOrEmpty(previousAreaId) && string.Equals(area.Id, previousAreaId, StringComparison.Ordinal))
                    selectedIndex = i;

                var page = new TabPage(area.Name)
                {
                    Tag = area.Id,
                    BackColor = _theme.Background,
                    Padding = new Padding((int)(6 * s))
                };
                var flow = new FlowLayoutPanel
                {
                    Dock = DockStyle.Fill,
                    AutoScroll = true,
                    WrapContents = true,
                    BackColor = _theme.Background,
                    Padding = new Padding((int)(4 * s))
                };
                flow.SizeChanged += delegate { FitTiles(flow, tileSize); };

                List<ServiceTableInfo> areaTables = _tables.FindAll(tb => string.Equals(tb.AreaId, area.Id, StringComparison.Ordinal));
                areaTables.Sort((a, b) => string.Compare(a.Name, b.Name, StringComparison.CurrentCultureIgnoreCase));

                foreach (ServiceTableInfo table in areaTables)
                {
                    var tile = new TableTileButton(table, _showBillNote, tileSize, _theme);
                    tile.SetSelected(string.Equals(table.Id, _selectedTableId, StringComparison.Ordinal));
                    ServiceTableInfo captured = table;
                    tile.Click += delegate
                    {
                        SelectTableVisual(captured.Id);
                        if (TableSelected != null)
                            TableSelected(this, captured);
                    };
                    tile.DoubleClick += delegate
                    {
                        SelectTableVisual(captured.Id);
                        if (TableDoubleClicked != null)
                            TableDoubleClicked(this, captured);
                    };
                    tile.MouseUp += delegate(object sender, MouseEventArgs e)
                    {
                        if (e.Button != MouseButtons.Right || PickerMode)
                            return;
                        _contextTable = captured;
                        SelectTableVisual(captured.Id);
                        bool busy = captured.Status == TableStatus.InUse || captured.Status == TableStatus.TempPrinted;
                        ThemedContextMenu menu = busy ? _busyMenu : _emptyMenu;
                        menu.Show(tile, e.Location);
                    };
                    _tilesById[table.Id] = tile;
                    flow.Controls.Add(tile);
                }

                page.Controls.Add(flow);
                tabs.TabPages.Add(page);
                FitTiles(flow, tileSize);
            }

            if (tabs.TabPages.Count > 0)
                tabs.SelectedIndex = Math.Min(selectedIndex, tabs.TabPages.Count - 1);
        }

        /// <summary>
        /// Giãn đều ô bàn cho kín bề rộng: tính số ô vừa một hàng theo cỡ cấu hình rồi chia đều phần thừa.
        /// Luôn chừa chỗ thanh cuộn dọc để bề rộng không nhảy qua lại khi thanh cuộn hiện/ẩn.
        /// </summary>
        private static void FitTiles(FlowLayoutPanel flow, Size baseSize)
        {
            if (flow.Controls.Count == 0 || flow.ClientSize.Width <= 0)
                return;
            int margin = flow.Controls[0].Margin.Horizontal;
            int avail = flow.Width - flow.Padding.Horizontal - SystemInformation.VerticalScrollBarWidth - 2;
            int cols = Math.Max(1, avail / (baseSize.Width + margin));
            int w = Math.Max(baseSize.Width, avail / cols - margin);
            if (flow.Controls[0].Width == w)
                return;
            flow.SuspendLayout();
            foreach (Control c in flow.Controls)
                c.Width = w;
            flow.ResumeLayout(true);
        }

        private static string SelectedAreaId(TabControl tabs)
        {
            return tabs.SelectedTab != null ? tabs.SelectedTab.Tag as string : null;
        }

        private static Size TileSizeFor(int sizeMode, float s)
        {
            // Cỡ ô theo KichThuocHienThiOGiaoDienDichVu (0..3), đảm bảo tối thiểu 44px cho cảm ứng (§7).
            switch (sizeMode)
            {
                case 1: return new Size((int)(108 * s), Math.Max((int)(72 * s), (int)(48 * s)));
                case 2: return new Size((int)(96 * s), Math.Max((int)(60 * s), (int)(46 * s)));
                case 3: return new Size((int)(88 * s), Math.Max((int)(52 * s), (int)(44 * s)));
                default: return new Size((int)(122 * s), (int)(86 * s));
            }
        }

        /// <summary>
        /// Ánh xạ trạng thái bàn sang bộ màu (nền, viền, chữ) hoàn toàn từ ThemeTokens (§3.1, §7).
        /// Nền pha đậm để đứng xa quầy vẫn phân biệt được; bàn trống để nền trắng cho bàn có khách nổi lên.
        /// </summary>
        internal static void ResolveTileColors(TableStatus status, ThemeTokens t, out Color fill, out Color border, out Color fore)
        {
            Color tone = StatusTone(status, t);
            if (status == TableStatus.Empty)
            {
                fill = t.Surface;
                border = Draw.StrongBorder(t);
                fore = t.Text;
                return;
            }
            fill = Draw.Mix(t.Surface, tone, 0.42f);
            border = tone;
            fore = Draw.Mix(t.Text, tone, 0.25f);
        }

        /// <summary>Màu đại diện từng trạng thái (dùng cho viền, nhãn góc và dòng chú thích).</summary>
        internal static Color StatusTone(TableStatus status, ThemeTokens t)
        {
            switch (status)
            {
                case TableStatus.InUse: return t.Primary;
                case TableStatus.TempPrinted: return t.Info;
                case TableStatus.Reserved: return t.Accent;
                case TableStatus.NeedCleaning:
                case TableStatus.Cleaning: return t.Success;
                case TableStatus.UnderRepair: return t.Danger;
                default: return Draw.StrongBorder(t);
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                StopAutoRefresh();
                _refreshTimer.Dispose();
                ThemeManager.ThemeChanged -= OnThemeChanged;
            }
            base.Dispose(disposing);
        }
    }
}
