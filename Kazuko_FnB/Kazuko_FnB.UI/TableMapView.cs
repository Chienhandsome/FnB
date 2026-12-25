using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Controls;
using Kazuko_FnB.Services.ServerMode;

namespace Kazuko_FnB.UI
{
    /// <summary>
    /// Sơ đồ bàn chỉ đọc theo khu vực với 2 dải tab trên (TABHIENTHI=0) và dưới (TABHIENTHI=1, ẩn nếu rỗng)
    /// (docs/specs/su-dung-dich-vu.md §2.1, §2.3, §3.1). Không chứa SQL; mọi màu/cỡ chữ lấy từ ThemeTokens/ThemeManager.
    /// </summary>
    internal sealed partial class TableMapView : Panel
    {
        internal const int DefaultTileWidth = 120;
        internal const int DefaultTileHeight = 90;

        private readonly SplitContainer _split = new SplitContainer
        {
            Dock = DockStyle.Fill,
            Orientation = Orientation.Horizontal,
            Panel2Collapsed = true
        };
        private readonly ThemedTabControl _topTabs = new ThemedTabControl { Dock = DockStyle.Fill };
        private readonly ThemedTabControl _bottomTabs = new ThemedTabControl { Dock = DockStyle.Fill };
        private readonly Timer _refreshTimer = new Timer();

        private readonly Dictionary<string, TableTileButton> _tilesById = new Dictionary<string, TableTileButton>(StringComparer.Ordinal);
        private readonly List<ServiceAreaInfo> _areas = new List<ServiceAreaInfo>();
        private readonly List<ServiceTableInfo> _tables = new List<ServiceTableInfo>();

        private Func<List<ServiceAreaInfo>> _areasLoader;
        private Func<List<ServiceTableInfo>> _tablesLoader;
        private string _selectedTableId;
        private ServiceTableInfo _contextTable;
        private bool _showBillNote;
        private bool _canViewPrice = true;
        private int _sizeMode;
        private ThemeTokens _theme = ThemeManager.Current;
        private readonly TableIconCache _icons = new TableIconCache();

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

            BuildContextMenus();

            _refreshTimer.Interval = SharedShop.TableRefreshMs;
            _refreshTimer.Tick += delegate { _refreshTimer.Interval = SharedShop.TableRefreshMs; RefreshTablesQuietly(); };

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
            _refreshTimer.Interval = SharedShop.TableRefreshMs;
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
                if (!TryUpdateTiles(topAreas, bottomAreas))
                {
                    _tilesById.Clear();
                    PopulateTabs(_topTabs, topAreas, topAreaId);
                    PopulateTabs(_bottomTabs, bottomAreas, bottomAreaId);
                    RememberLayout(topAreas, bottomAreas);
                }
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

        public void SetCanViewPrice(bool canView)
        {
            if (_canViewPrice == canView)
                return;
            _canViewPrice = canView;
            foreach (TableTileButton tile in _tilesById.Values)
                tile.SetShowBillTotal(_canViewPrice);
        }

        public void UpdateTableBillTotal(string tableId, decimal billTotal)
        {
            if (string.IsNullOrEmpty(tableId))
                return;
            TableTileButton tile;
            if (_tilesById.TryGetValue(tableId, out tile))
                tile.UpdateBillTotal(billTotal);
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
            foreach (TableTileButton tile in _tilesById.Values)
                tile.ApplyTheme(_theme);
        }

        private void OnThemeChanged(object sender, EventArgs e)
        {
            if (!IsDisposed)
                ApplyTheme(ThemeManager.Current);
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

                foreach (ServiceTableInfo table in TablesOf(area))
                {
                    // Như app gốc: bàn trống hiện biểu tượng xám.
                    Image icon = _icons.Get(area, table.Status == TableStatus.Empty);
                    Size size = icon == null ? tileSize : new Size(tileSize.Width, tileSize.Height + (int)(28 * s));
                    var tile = new TableTileButton(table, _showBillNote, size, _theme, _canViewPrice) { Icon = icon };
                    tile.SetSelected(string.Equals(table.Id, _selectedTableId, StringComparison.Ordinal));
                    // Ô được dùng lại khi làm tươi nên luôn hỏi ô lấy số liệu mới nhất.
                    tile.Click += delegate
                    {
                        ServiceTableInfo current = tile.TableInfo;
                        SelectTableVisual(current.Id);
                        if (TableSelected != null)
                            TableSelected(this, current);
                    };
                    tile.DoubleClick += delegate
                    {
                        ServiceTableInfo current = tile.TableInfo;
                        SelectTableVisual(current.Id);
                        if (TableDoubleClicked != null)
                            TableDoubleClicked(this, current);
                    };
                    tile.MouseUp += delegate(object sender, MouseEventArgs e)
                    {
                        if (e.Button != MouseButtons.Right || PickerMode)
                            return;
                        SelectTableVisual(tile.TableInfo.Id);
                        ShowTableMenu(tile, tile.TableInfo, e.Location);
                    };
                    _tilesById[table.Id] = tile;
                    flow.Controls.Add(tile);
                }

                page.Controls.Add(flow);
                tabs.TabPages.Add(page);
            }

            if (tabs.TabPages.Count > 0)
                tabs.SelectedIndex = Math.Min(selectedIndex, tabs.TabPages.Count - 1);
        }

        private static string SelectedAreaId(TabControl tabs)
        {
            return tabs.SelectedTab != null ? tabs.SelectedTab.Tag as string : null;
        }

        internal static Size TileSizeFor(int sizeMode, float s)
        {
            // Cỡ ô cố định theo KichThuocHienThiOGiaoDienDichVu (0..3), nhân theo DPI (DeviceDpi / 96), không giãn ngang.
            // Mặc định (0 / chưa cấu hình): 120 × 90 px ở 100% DPI (S8).
            switch (sizeMode)
            {
                case 1: return new Size((int)Math.Round(108 * s), Math.Max((int)Math.Round(72 * s), (int)Math.Round(48 * s)));
                case 2: return new Size((int)Math.Round(96 * s), Math.Max((int)Math.Round(60 * s), (int)Math.Round(46 * s)));
                case 3: return new Size((int)Math.Round(88 * s), Math.Max((int)Math.Round(52 * s), (int)Math.Round(44 * s)));
                default: return new Size((int)Math.Round(DefaultTileWidth * s), (int)Math.Round(DefaultTileHeight * s));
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

        /// <summary>Màu đại diện từng trạng thái (dùng cho viền và nhãn góc).</summary>
        internal static Color StatusTone(TableStatus status, ThemeTokens t)
        {
            switch (status)
            {
                case TableStatus.InUse: return t.Primary;
                case TableStatus.TempPrinted:
                    // Bảng màu có Primary cùng tông với Info (Xanh Biển) thì dùng Warning để còn phân biệt "Đang dùng".
                    return Math.Abs(t.Info.GetHue() - t.Primary.GetHue()) < 20f ? t.Warning : t.Info;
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
                _icons.Dispose();
                ThemeManager.ThemeChanged -= OnThemeChanged;
            }
            base.Dispose(disposing);
        }
    }
}
