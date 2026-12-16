using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Controls;

namespace Kazuko_FnB.UI
{
    /// <summary>
    /// Tab "Báo cáo" mở từ nút Báo cáo trên thanh nút (docs/specs/tab-bao-cao): trái 3 tab con Tất cả / Thường dùng /
    /// Tìm kiếm, giữa khung tham số của báo cáo đang chọn, phải khung hướng dẫn. Không chứa SQL.
    /// </summary>
    internal sealed partial class ReportBrowserView : Panel
    {
        public const string MenuId = "tb.report";

        private readonly UserSession _session;
        private readonly ReportBrowserIndex _index;
        private readonly Action<MenuNode, ReportParameterSnapshot> _open;
        private readonly float _s;
        private readonly Font _bodyFont;
        private readonly Font _boldFont;

        private readonly Panel _left = new Panel { Dock = DockStyle.Left };
        private readonly ThemedTabControl _tabs = new ThemedTabControl { Dock = DockStyle.Fill };
        private readonly ReportTreeView _tree = new ReportTreeView { Dock = DockStyle.Fill };
        private readonly DataGridView _favGrid;
        private readonly DataGridView _searchGrid;
        private readonly InputBox _searchBox = new InputBox { Dock = DockStyle.Fill };
        private readonly Label _favEmpty = new Label { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter, Tag = "muted", Visible = false, Text = "Chưa có báo cáo thường dùng" };
        private readonly Label _noReports = new Label { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter, Tag = "muted", Visible = false, Text = "Không có báo cáo được phép xem" };

        private bool _filling;

        public ReportBrowserView(UserSession session, MenuNode reportRoot, Action<MenuNode, ReportParameterSnapshot> open)
        {
            if (session == null)
                throw new ArgumentNullException("session");
            _session = session;
            _open = open;
            _index = new ReportBrowserIndex(reportRoot, LoadFavoriteIds(session));

            DoubleBuffered = true;
            _s = DeviceDpi / 96f;
            _bodyFont = new Font(ThemeManager.BodyFontName, ThemeManager.BodyFontSize);
            _boldFont = new Font(ThemeManager.BodyFontName, ThemeManager.BodyFontSize, FontStyle.Bold);

            _favGrid = MakeGrid(null);
            _searchGrid = MakeGrid("Tên báo cáo");

            BuildLeft();
            BuildParameterPane();
            BuildHelpPane();

            Controls.Add(_paramPane);
            Controls.Add(_helpPane);
            Controls.Add(_left);
            _paramPane.BringToFront();

            ThemeManager.ThemeChanged += OnThemeChanged;
            ApplyTheme(ThemeManager.Current);

            FillLists();
        }

        internal ReportBrowserIndex IndexForTest { get { return _index; } }
        internal TreeView TreeForTest { get { return _tree; } }
        internal DataGridView FavoriteGridForTest { get { return _favGrid; } }
        internal DataGridView SearchGridForTest { get { return _searchGrid; } }
        internal InputBox SearchBoxForTest { get { return _searchBox; } }

        private static ICollection<string> LoadFavoriteIds(UserSession session)
        {
            try
            {
                return new ReportMenuRepository(session.DatabasePath).LoadFavoriteReportIds();
            }
            catch (DataAccessException)
            {
                return new HashSet<string>();
            }
        }

        // ------------------------------------------------------------------ cột trái

        private void BuildLeft()
        {
            var pageAll = new TabPage("Tất cả");
            var pageFav = new TabPage("Thường dùng");
            var pageSearch = new TabPage("Tìm kiếm");

            _tree.Font = _bodyFont;
            _tree.ItemHeight = (int)(32 * _s);
            _tree.AfterSelect += delegate { OnTreeSelected(); };
            _tree.ReportActivated += OpenWithDefaults;
            pageAll.Controls.Add(_tree);

            _favEmpty.Font = _bodyFont;
            pageFav.Controls.Add(_favGrid);
            pageFav.Controls.Add(_favEmpty);

            var searchRow = new Panel { Dock = DockStyle.Top, Height = (int)(42 * _s), Padding = new Padding((int)(6 * _s)) };
            var lblFind = new Label { Text = "Tìm:", Dock = DockStyle.Left, AutoSize = false, Width = (int)(44 * _s), TextAlign = ContentAlignment.MiddleLeft, Font = _bodyFont };
            _searchBox.Inner.Font = _bodyFont;
            _searchBox.Placeholder = "Gõ tên báo cáo (không cần dấu)";
            _searchBox.Inner.TextChanged += delegate { FillSearch(); };
            searchRow.Controls.Add(_searchBox);
            searchRow.Controls.Add(lblFind);
            pageSearch.Controls.Add(_searchGrid);
            pageSearch.Controls.Add(searchRow);

            _tabs.TabPages.Add(pageAll);
            _tabs.TabPages.Add(pageFav);
            _tabs.TabPages.Add(pageSearch);

            _noReports.Font = _bodyFont;
            _left.Padding = new Padding((int)(6 * _s));
            _left.Controls.Add(_tabs);
            _left.Controls.Add(_noReports);

            _favGrid.SelectionChanged += delegate { if (!_filling) LoadParameters(SelectedNode(_favGrid)); };
            // Tìm kiếm: gõ không tự nạp, bấm một dòng mới nạp (nghiep-vu.md §4).
            _searchGrid.CellClick += delegate (object sender, DataGridViewCellEventArgs e)
            {
                if (e.RowIndex >= 0)
                    LoadParameters(_searchGrid.Rows[e.RowIndex].Tag as MenuNode);
            };
            foreach (DataGridView g in new[] { _favGrid, _searchGrid })
            {
                DataGridView grid = g;
                grid.CellDoubleClick += delegate (object sender, DataGridViewCellEventArgs e)
                {
                    if (e.RowIndex >= 0)
                        OpenWithDefaults(grid.Rows[e.RowIndex].Tag as MenuNode);
                };
            }
        }

        private DataGridView MakeGrid(string header)
        {
            var g = new DataGridView
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AllowUserToResizeRows = false,
                AllowUserToResizeColumns = false,
                RowHeadersVisible = false,
                MultiSelect = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                ColumnHeadersVisible = header != null,
                ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing,
                ColumnHeadersHeight = (int)(32 * _s),
                Font = _bodyFont,
                StandardTab = true
            };
            g.RowTemplate.Height = (int)(32 * _s);
            g.Columns.Add(new DataGridViewTextBoxColumn
            {
                HeaderText = header ?? "",
                AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill,
                SortMode = DataGridViewColumnSortMode.NotSortable
            });
            return g;
        }

        private void FillLists()
        {
            bool any = _index.AllReports.Count > 0;
            _noReports.Visible = !any;
            _tabs.Visible = any;

            _filling = true;
            try
            {
                _tree.BeginUpdate();
                _tree.Nodes.Clear();
                foreach (MenuNode f in _index.RootFolders)
                {
                    TreeNode root = MakeTreeNode(f);
                    root.NodeFont = _boldFont;
                    _tree.Nodes.Add(root);
                }
                _tree.EndUpdate();

                FillGrid(_favGrid, _index.Favorites);
                _favEmpty.Visible = _index.Favorites.Count == 0;
                _favGrid.Visible = _index.Favorites.Count > 0;
                FillGrid(_searchGrid, _index.Search(""));
            }
            finally
            {
                _filling = false;
            }

            // Mở tab lần đầu: xổ nhóm gốc đầu và chọn báo cáo đầu của nó (nghiep-vu.md §2).
            TreeNode first = _tree.Nodes.Count > 0 ? _tree.Nodes[0] : null;
            while (first != null && ReportBrowserIndex.IsFolder(first.Tag as MenuNode))
            {
                first.Expand();
                first = FirstChild(first);
            }
            if (first != null)
                _tree.SelectedNode = first;
            else
                LoadParameters(null);
        }

        /// <summary>Một nhóm cùng báo cáo và nhóm con của nó, giữ thứ tự cây gốc.</summary>
        private static TreeNode MakeTreeNode(MenuNode folder)
        {
            var tn = new TreeNode(ReportDisplayName.Folder(folder.Title)) { Tag = folder, ToolTipText = folder.Title };
            int count = 0;
            foreach (MenuNode c in folder.Children)
            {
                if (ReportBrowserIndex.IsReport(c))
                {
                    tn.Nodes.Add(new TreeNode(ReportDisplayName.Report(c.Title)) { Tag = c, ToolTipText = c.Title });
                    count++;
                }
                else if (ReportBrowserIndex.IsFolder(c))
                {
                    TreeNode sub = MakeTreeNode(c);
                    tn.Nodes.Add(sub);
                    count += int.Parse(sub.Name, CultureInfo.InvariantCulture);
                }
            }
            // Name giữ số báo cáo của cả nhóm để vẽ.
            tn.Name = count.ToString(CultureInfo.InvariantCulture);
            return tn;
        }

        private static TreeNode FirstChild(TreeNode node)
        {
            return node.Nodes.Count > 0 ? node.Nodes[0] : null;
        }

        private void FillGrid(DataGridView grid, IList<MenuNode> nodes)
        {
            bool was = _filling;
            _filling = true;
            try
            {
                grid.Rows.Clear();
                foreach (MenuNode n in nodes)
                {
                    int i = grid.Rows.Add(ReportDisplayName.Report(n.Title));
                    grid.Rows[i].Tag = n;
                }
                grid.ClearSelection();
            }
            finally
            {
                _filling = was;
            }
        }

        private void OnTreeSelected()
        {
            var item = _tree.SelectedNode == null ? null : _tree.SelectedNode.Tag as MenuNode;
            // Dòng nhóm chỉ xổ/thu, không đổi báo cáo đang chọn.
            if (ReportBrowserIndex.IsReport(item))
                LoadParameters(item);
        }

        private void FillSearch()
        {
            FillGrid(_searchGrid, _index.Search(_searchBox.Text));
        }

        private static MenuNode SelectedNode(DataGridView grid)
        {
            return grid.SelectedRows.Count > 0 ? grid.SelectedRows[0].Tag as MenuNode : null;
        }

        private void OpenWithDefaults(MenuNode report)
        {
            if (report != null && _open != null)
                _open(report, null);
        }

        // ------------------------------------------------------------------ theme

        private void OnThemeChanged(object sender, EventArgs e)
        {
            ApplyTheme(ThemeManager.Current);
        }

        private void ApplyTheme(ThemeTokens t)
        {
            BackColor = t.Background;
            ThemeApplier.Apply(_left, t);
            ApplyPaneTheme(t);
            _tree.Invalidate();
        }

        protected override void OnLayout(LayoutEventArgs levent)
        {
            LayoutColumns();
            base.OnLayout(levent);
        }

        /// <summary>Trái ~30%, khung tham số ~45%, hướng dẫn phần còn lại; hẹp dưới 1280 px thì ẩn hướng dẫn.</summary>
        private void LayoutColumns()
        {
            int w = ClientSize.Width;
            if (w <= 0)
                return;
            bool showHelp = w >= (int)(1280 * _s);
            _helpPane.Visible = showHelp;
            _left.Width = Math.Max((int)(240 * _s), w * (showHelp ? 30 : 38) / 100);
            _helpPane.Width = showHelp ? w * 25 / 100 : 0;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                ThemeManager.ThemeChanged -= OnThemeChanged;
                DisposeParameterView();
                _bodyFont.Dispose();
                _boldFont.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
