using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Theme;

namespace Kazuko_FnB.UI.Controls
{
    /// <summary>
    /// Kiểu lưới chung của các pane dưới (cùng cỡ chữ/chiều cao tiêu đề/dòng với lưới chính, tiêu đề cột không bị
    /// cắt, dòng "Chưa có dữ liệu" khi rỗng).
    /// </summary>
    internal static class PaneGrid
    {
        public static void Configure(DataGridView g)
        {
            float s = g.DeviceDpi / 96f;
            g.Font = new Font("Segoe UI", 10f);
            g.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI Semibold", 10f);
            g.ColumnHeadersDefaultCellStyle.WrapMode = DataGridViewTriState.False;
            g.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            g.ColumnHeadersHeight = (int)(32 * s);
            g.RowTemplate.Height = (int)(28 * s);
            g.RowHeadersVisible = false;
            g.AllowUserToResizeRows = false;
        }

        /// <summary>Nới cột đủ rộng cho tiêu đề (chữ + lề + mũi tên sắp xếp) để không bị cắt.</summary>
        public static void FitHeaderWidths(DataGridView g)
        {
            float s = g.DeviceDpi / 96f;
            Font font = g.ColumnHeadersDefaultCellStyle.Font ?? g.Font;
            foreach (DataGridViewColumn col in g.Columns)
            {
                if (string.IsNullOrEmpty(col.HeaderText))
                    continue;
                int need = TextRenderer.MeasureText(col.HeaderText, font).Width + (int)(34 * s);
                if (col.Width < need)
                    col.Width = need;
            }
        }

        public static Label AttachEmpty(DataGridView g, string text)
        {
            var empty = new Label
            {
                Text = text,
                AutoSize = false,
                TextAlign = ContentAlignment.MiddleCenter,
                Font = new Font("Segoe UI", 10.5f),
                Visible = false
            };
            g.Controls.Add(empty);
            g.Resize += delegate { Place(g, empty); };
            return empty;
        }

        public static void Place(DataGridView g, Label empty)
        {
            int h = Math.Max(24, (int)(36 * g.DeviceDpi / 96f));
            int free = g.ClientSize.Height - g.ColumnHeadersHeight - h;
            empty.SetBounds(0, g.ColumnHeadersHeight + Math.Max(4, free / 2), g.ClientSize.Width, h);
        }

        public static void ApplyEmptyTheme(DataGridView g, Label empty, ThemeTokens t)
        {
            empty.BackColor = g.BackgroundColor;
            empty.ForeColor = t.TextMuted;
        }
    }

    /// <summary>
    /// Thêm các tab liên quan (xem DetailRepository) vào một TabControl có sẵn (sau tab "Thông tin"): mỗi tab một
    /// lưới chỉ-xem nạp theo dòng đang chọn, nạp lười khi bấm tab (như No1TreeGrid của app gốc). Lỗi đọc DB không
    /// làm hỏng màn hình: tab đó hiện lưới rỗng.
    /// </summary>
    internal sealed class DetailTabsHost
    {
        private sealed class Page
        {
            public DetailTab Tab;
            public TabPage Control;
            public DataGridView Grid;
            public ThemedContextMenu Menu;
            public Label Empty;
            public bool IsOwn;
            public bool Stale = true;
        }

        private readonly TabControl _tabs;
        private readonly string _databasePath;
        private readonly DetailRepository _repo;
        private readonly string _masterTable;
        private readonly int _managerLoai;
        private readonly IWin32Window _owner;
        private readonly List<Page> _pages = new List<Page>();
        private string _masterId;
        private ThemeTokens _theme;
        private bool _built;

        /// <param name="managerLoai">LOAI của màn quản lý phiếu (cấu hình tab lấy ở form quản lý); -1: màn danh mục.</param>
        public DetailTabsHost(TabControl tabs, string databasePath, string masterTable, IWin32Window owner,
            int managerLoai = -1)
        {
            _tabs = tabs;
            _databasePath = databasePath;
            _repo = new DetailRepository(databasePath, AppSession.DetailAccessOf(AppSession.Current));
            _masterTable = masterTable;
            _managerLoai = managerLoai;
            _owner = owner;
            _tabs.SelectedIndexChanged += delegate { LoadSelected(); };
        }

        private string _ownTable;
        private TabPage _ownPage;

        /// <summary>
        /// Màn đã có tab viết tay cho bảng <paramref name="tableName"/>: dùng tab đó ở đúng vị trí và tên của tab
        /// tương ứng, không dựng tab trùng. Gọi trước Attach.
        /// </summary>
        public void UseOwnPage(string tableName, TabPage page)
        {
            _ownTable = tableName;
            _ownPage = page;
        }

        /// <summary>
        /// Tab của bốn màn phiếu kho: dựng theo form quản lý đúng LOAI của TDONHANG; tab chi tiết viết tay
        /// <paramref name="linesPage"/> đứng đúng chỗ và mang tên tab chi tiết của app gốc.
        /// </summary>
        public static DetailTabsHost ForStockScreen(TabControl tabs, string databasePath, int loai, TabPage linesPage,
            IWin32Window owner)
        {
            var host = new DetailTabsHost(tabs, databasePath, "TDONHANG", owner, loai);
            host.UseOwnPage("TDONHANGCHITIET", linesPage);
            host.Attach();
            tabs.SelectedIndex = 0;
            return host;
        }

        /// <summary>Hiện dữ liệu của dòng chủ và đọc lại, kể cả khi vẫn là dòng cũ (vừa sửa phiếu, làm mới).</summary>
        public void ShowMaster(string id)
        {
            _masterId = id;
            Refresh();
        }

        /// <summary>Dựng các tab (một lần) và gắn vào TabControl; gọi lại để gắn lại sau khi Detach.</summary>
        public void Attach()
        {
            if (!_built)
            {
                _built = true;
                List<DetailTab> defs;
                try
                {
                    defs = _repo.LoadTabs(_masterTable, _managerLoai);
                }
                catch (DataAccessException)
                {
                    defs = new List<DetailTab>();
                }
                foreach (DetailTab def in defs)
                {
                    if (_ownPage != null && def.TableName == _ownTable && def.LinkTable == null)
                    {
                        _ownPage.Text = def.Title;
                        _tabs.TabPages.Remove(_ownPage);
                        _pages.Add(new Page { Tab = def, Control = _ownPage, IsOwn = true });
                    }
                    else
                        _pages.Add(new Page { Tab = def, Control = new TabPage(def.Title) });
                }
            }
            foreach (Page p in _pages)
            {
                if (!_tabs.TabPages.Contains(p.Control))
                    _tabs.TabPages.Add(p.Control);
            }
            // Tab liên quan đang đứng sẵn (màn phiếu kho mở ở tab đầu) không có sự kiện chọn: dựng lưới ngay,
            // kẻo danh sách trống thì pane trắng.
            TabPage selected = _tabs.SelectedTab;
            foreach (Page p in _pages)
                if (p.Control == selected)
                    EnsureGridBuilt(p);
        }

        /// <summary>Gỡ các tab khỏi TabControl (khi màn chuyển sang chế độ khác).</summary>
        public void Detach()
        {
            foreach (Page p in _pages)
            {
                if (_tabs.TabPages.Contains(p.Control))
                    _tabs.TabPages.Remove(p.Control);
            }
        }

        /// <summary>Đổi dòng chủ: đánh dấu mọi tab cần nạp lại, nạp ngay tab đang mở.</summary>
        public void SetMaster(string id)
        {
            if (string.Equals(id, _masterId, StringComparison.Ordinal))
                return;
            _masterId = id;
            foreach (Page p in _pages)
                p.Stale = true;
            LoadSelected();
        }

        /// <summary>Nạp lại tab đang mở (sau khi dữ liệu chính được làm mới).</summary>
        public void Refresh()
        {
            foreach (Page p in _pages)
                p.Stale = true;
            LoadSelected();
        }

        public void ApplyTheme(ThemeTokens t)
        {
            _theme = t;
            foreach (Page p in _pages)
            {
                p.Control.BackColor = t.Background;
                ApplyGridTheme(p, t);
            }
        }

        private static void ApplyGridTheme(Page p, ThemeTokens t)
        {
            if (p.Grid == null || t == null)
                return; // tab viết tay hoặc chưa dựng lưới.
            ThemeApplier.ApplyGrid(p.Grid, t);
            p.Grid.BorderStyle = BorderStyle.None; // viền đã có ở khung tab: tránh viền kép
            PaneGrid.ApplyEmptyTheme(p.Grid, p.Empty, t);
        }

        /// <summary>Dựng lưới và cột khi tab được bấm tới lần đầu để không làm chậm lúc mở màn.</summary>
        private void EnsureGridBuilt(Page p)
        {
            if (p.Grid != null || p.IsOwn)
                return;
            DetailTab def = p.Tab;
            var grid = new DataGridView
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AllowUserToResizeRows = false,
                AutoGenerateColumns = false,
                RowHeadersVisible = false,
                MultiSelect = true,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect
            };
            PaneGrid.Configure(grid);
            float s = grid.DeviceDpi / 96f;
            var vi = new CultureInfo("vi-VN");
            if (def.Columns != null)
            {
                foreach (DetailColumn c in def.Columns)
                {
                    var col = new DataGridViewTextBoxColumn
                    {
                        Name = "d_" + c.Field,
                        DataPropertyName = c.Field,
                        HeaderText = c.Header,
                        Width = (int)(c.Width * s),
                        ReadOnly = true,
                        SortMode = DataGridViewColumnSortMode.Automatic
                    };
                    col.DefaultCellStyle.FormatProvider = vi;
                    switch (c.Kind)
                    {
                        case DetailKind.Money:
                            col.DefaultCellStyle.Format = "#,##0.##";
                            col.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
                            break;
                        case DetailKind.Date:
                            col.DefaultCellStyle.Format = "dd/MM/yyyy";
                            break;
                        case DetailKind.DateTime:
                            col.DefaultCellStyle.Format = "dd/MM/yyyy HH:mm";
                            break;
                        case DetailKind.Bool:
                            col.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
                            break;
                    }
                    grid.Columns.Add(col);
                }
            }
            PaneGrid.FitHeaderWidths(grid);
            if (grid.Columns.Count > 0)
                grid.Columns[grid.Columns.Count - 1].AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
            Label empty = PaneGrid.AttachEmpty(grid, "Chưa có dữ liệu");
            empty.Visible = true;
            grid.CellFormatting += delegate(object sender, DataGridViewCellFormattingEventArgs e)
            {
                if (def.Columns == null || e.ColumnIndex < 0 || e.ColumnIndex >= def.Columns.Count
                    || def.Columns[e.ColumnIndex].Kind != DetailKind.Bool)
                    return;
                bool on = e.Value != null && !(e.Value is DBNull) && Convert.ToInt32(e.Value, CultureInfo.InvariantCulture) != 0;
                e.Value = on ? "✓" : "";
                e.FormattingApplied = true;
            };

            p.Grid = grid;
            p.Empty = empty;
            p.Control.Controls.Add(grid);
            p.Menu = DetailGridMenu.AttachMenu(grid, _owner, delegate { Reload(p); }, _databasePath,
                delegate (DataGridViewRow row) { return ResolveRecordRef(p.Tab, row); });
            ThemeTokens t = _theme ?? ThemeManager.Current;
            if (t != null)
            {
                p.Control.BackColor = t.Background;
                ApplyGridTheme(p, t);
            }
        }

        private void LoadSelected()
        {
            TabPage selected = _tabs.SelectedTab;
            foreach (Page p in _pages)
            {
                if (p.Control == selected && !p.IsOwn)
                {
                    EnsureGridBuilt(p);
                    if (p.Stale)
                        Reload(p);
                    return;
                }
            }
        }

        private void Reload(Page p)
        {
            p.Stale = false;
            DataTable rows;
            string emptyText = "Chưa có dữ liệu";
            try
            {
                rows = _repo.LoadRows(p.Tab, _masterId);
            }
            catch (DataAccessException)
            {
                rows = new DataTable();
                emptyText = "Không đọc được dữ liệu";
            }
            p.Empty.Text = emptyText;
            p.Grid.DataSource = rows.Columns.Count == 0 ? null : rows;
            p.Empty.Visible = rows.Rows.Count == 0;
            PaneGrid.Place(p.Grid, p.Empty);
        }

        private static DetailRecordRef ResolveRecordRef(DetailTab tab, DataGridViewRow row)
        {
            if (tab == null || row == null)
                return null;
            DataRowView drv = row.DataBoundItem as DataRowView;
            if (drv == null || drv.DataView == null || drv.DataView.Table == null
                || !drv.DataView.Table.Columns.Contains("__ROWID"))
                return null;
            object rawId = drv["__ROWID"];
            string id = rawId == null || rawId is DBNull ? "" : Convert.ToString(rawId, CultureInfo.InvariantCulture);
            if (string.IsNullOrEmpty(id))
                return null;
            return new DetailRecordRef
            {
                TableName = tab.TableName,
                DisplayTypeName = tab.Title,
                RecordId = id
            };
        }

        internal DataGridView FindTabGridForTest(string title)
        {
            foreach (Page p in _pages)
                if (p.Tab != null && string.Equals(p.Tab.Title, title, StringComparison.Ordinal))
                    return p.Grid;
            return null;
        }

        internal ThemedContextMenu FindTabMenuForTest(string title)
        {
            foreach (Page p in _pages)
                if (p.Tab != null && string.Equals(p.Tab.Title, title, StringComparison.Ordinal))
                    return p.Menu;
            return null;
        }
    }
}
