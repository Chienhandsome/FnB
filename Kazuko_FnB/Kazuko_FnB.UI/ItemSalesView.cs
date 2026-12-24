using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Reflection;
using System.Windows.Forms;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Controls;
using Kazuko_FnB.UI.Dialogs;

namespace Kazuko_FnB.UI
{
    /// <summary>
    /// Màn chỉ xem "Thống kê mặt hàng bán" (docs/specs/thong-ke-mat-hang-ban.md):
    /// thanh lọc trên (Từ, Đến mặc định ngày DB, Cửa hàng, radio Theo giá vốn / Theo giá nhập, Lọc, Refresh (F5), In báo cáo),
    /// bên trái cây nhóm mặt hàng (bỏ nhóm nguyên liệu DLOAIDOID = '4', không có Chưa thiết lập),
    /// bên phải lưới 11 cột mặt hàng bán + khối tổng cộng (tính trên toàn phạm vi ngày &amp; cửa hàng, không đổi theo nhóm/ô Lọc).
    /// Quyền "Xem giá nhập" kiểm trên đúng phiên của view; không có quyền thì ẩn 5 cột, khối tổng và nút In.
    /// Không chứa SQL; mọi màu và cỡ chữ từ ThemeTokens / ThemeManager.
    /// </summary>
    internal sealed partial class ItemSalesView : Panel
    {
        public const string MenuId = ItemSalesConstants.MenuId;

        private static readonly CultureInfo ViCulture = AppCulture.Vi;

        private static readonly HashSet<string> CostProtectedColumns = new HashSet<string>(StringComparer.Ordinal)
        {
            "colThanhTien",
            "colGiaVon",
            "colThanhTienNhap",
            "colLai",
            "colTiLeLai"
        };

        private readonly UserSession _session;
        private readonly ItemSalesRepository _repository;
        private readonly bool _canViewCost;

        // Thanh lọc trên
        private readonly FlowLayoutPanel _topBar = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, WrapContents = true };
        private readonly DateBox _fromDate = new DateBox(false);
        private readonly DateBox _toDate = new DateBox(false);
        private readonly LookupCombo _cboStore = new LookupCombo { DropDownStyle = ComboBoxStyle.DropDownList, FlatStyle = FlatStyle.Flat };
        private readonly FieldFrame _storeFrame;
        private readonly FlowLayoutPanel _costModePanel = new FlowLayoutPanel { AutoSize = true, WrapContents = false };
        private readonly RadioButton _rbCostPrice = new ThemedRadioButton { Text = "Theo giá vốn", Checked = true, AutoSize = true };
        private readonly RadioButton _rbBuyPrice = new ThemedRadioButton { Text = "Theo giá nhập", Checked = false, AutoSize = true };
        private readonly InputBox _txtFilter = new InputBox();
        private readonly FlatButton _btnRefresh = new FlatButton { Text = "Làm mới (F5)", Tag = "primary" };
        private readonly FlatButton _btnPrint = new FlatButton { Text = "In báo cáo" };

        // Thân chính: trái cây nhóm, phải lưới + khối tổng
        private readonly SplitContainer _split = new SplitContainer { Dock = DockStyle.Fill, Orientation = Orientation.Vertical };
        private readonly Label _treeTitle = new Label { Text = "NHÓM MẶT HÀNG", Dock = DockStyle.Top, TextAlign = ContentAlignment.MiddleLeft };
        private readonly TreeView _tree = new TreeView { Dock = DockStyle.Fill, HideSelection = false, ShowLines = true, ShowRootLines = true };

        private readonly Label _gridTitle = new Label { Text = "MẶT HÀNG BÁN", Dock = DockStyle.Top, TextAlign = ContentAlignment.MiddleLeft };
        private readonly DataGridView _grid = new DataGridView { Dock = DockStyle.Fill };
        private readonly Label _emptyLabel = new Label { Dock = DockStyle.Bottom, TextAlign = ContentAlignment.MiddleCenter, Text = "Không có mặt hàng bán trong khoảng đã chọn", Visible = false };
        private readonly ThemedContextMenu _gridMenu;

        private readonly ToolTip _tip = new ToolTip();
        private readonly Dictionary<string, int> _baseColWidths = new Dictionary<string, int>(StringComparer.Ordinal);
        private readonly Font _bodyFont;
        private readonly Font _headingFont;
        private readonly Font _netProfitFont;

        private ThemeTokens _theme = ThemeManager.Current;
        private List<ItemSalesRow> _allRows = new List<ItemSalesRow>();
        private ItemSalesSummary _summary = new ItemSalesSummary();
        private readonly Dictionary<string, string> _groupNames = new Dictionary<string, string>(StringComparer.Ordinal);
        private readonly Printing.ItemSalesPrintCoordinator _printCoordinator = new Printing.ItemSalesPrintCoordinator();
        private DateTime _loadedFromDate;
        private DateTime _loadedToDate;
        private string _selectedGroupId;
        private bool _loading = true;
        private bool _splitPlaced;

        /// <summary>Tắt hộp thoại báo lỗi/thông báo modal khi chụp màn hình (--render-screen) hoặc selftest.</summary>
        internal bool SuppressErrorPopup { get; set; }

        /// <summary>Ghi nhận thông báo cuối cùng để selftest kiểm khi SuppressErrorPopup = true.</summary>
        internal string LastInfoMessageForTest { get; private set; }

        internal Printing.IPrintOutputHandler PrintOutputHandlerForTest { get; set; }
        internal Func<IWin32Window, IList<PrintTemplateRecord>, PrintSelectionResult> PrintTemplatePickerForTest { get; set; }

        public ItemSalesView(UserSession session)
        {
            if (session == null)
                throw new ArgumentNullException("session");
            _session = session;
            _repository = new ItemSalesRepository(session.DatabasePath);
            _canViewCost = AppSession.Can(_session, ItemSalesConstants.ViewCostPermissionName, RoleModes.View);

            DoubleBuffered = true;
            float s = DeviceDpi / 96f;
            _bodyFont = new Font(ThemeManager.BodyFontName, ThemeManager.BodyFontSize);
            _headingFont = new Font(ThemeManager.HeadingFontName, ThemeManager.BodyFontSize);
            _netProfitFont = new Font(ThemeManager.HeadingFontName, ThemeManager.BodyFontSize + 11f, FontStyle.Bold);

            _storeFrame = new FieldFrame(_cboStore, 0);

            BuildTopBar(s);
            BuildTreePane(s);
            BuildGridPane(s);
            BuildSummaryPanel(s);

            _gridMenu = DetailGridMenu.AttachMenu(_grid, this, ReloadAll);
            _gridMenu.Opening += GridMenu_Opening;

            _split.FixedPanel = FixedPanel.Panel1;
            _split.SplitterWidth = Math.Max(5, (int)(6 * s));
            _split.SizeChanged += delegate { PlaceSplit(); };

            Controls.Add(_split);
            Controls.Add(_bottomPanel);
            Controls.Add(_topBar);
            _split.BringToFront();

            ApplyCostPermissionVisibility();

            ThemeManager.ThemeChanged += OnThemeChanged;
            ApplyTheme(ThemeManager.Current);

            InitializeData();
        }

        // ------------------------------------------------------------------ Dựng giao diện

        private void BuildTopBar(float s)
        {
            _topBar.Padding = new Padding((int)(10 * s), (int)(6 * s), (int)(10 * s), (int)(6 * s));

            _fromDate.Inner.Font = _bodyFont;
            _fromDate.Size = new Size((int)(136 * s), (int)(32 * s));
            _fromDate.Margin = new Padding((int)(2 * s), (int)(3 * s), (int)(10 * s), (int)(3 * s));
            _fromDate.ValueChanged += delegate { if (!_loading) ReloadReportData(); };

            _toDate.Inner.Font = _bodyFont;
            _toDate.Size = new Size((int)(136 * s), (int)(32 * s));
            _toDate.Margin = new Padding((int)(2 * s), (int)(3 * s), (int)(12 * s), (int)(3 * s));
            _toDate.ValueChanged += delegate { if (!_loading) ReloadReportData(); };

            _cboStore.Font = _bodyFont;
            _cboStore.CatalogLink = CatalogLinks.ForFilter(CatalogLinks.Stores(_session, LoadStoreFilterItems));
            _storeFrame.Size = new Size((int)(200 * s), (int)(32 * s));
            _storeFrame.Margin = new Padding((int)(2 * s), (int)(3 * s), (int)(12 * s), (int)(3 * s));
            _cboStore.SelectedIndexChanged += delegate { if (!_loading) ReloadReportData(); };

            _rbCostPrice.Font = _bodyFont;
            _rbCostPrice.Margin = new Padding((int)(2 * s), (int)(6 * s), (int)(10 * s), (int)(2 * s));
            _rbCostPrice.CheckedChanged += delegate
            {
                if (!_loading && _rbCostPrice.Checked)
                    ReloadReportData();
            };

            _rbBuyPrice.Font = _bodyFont;
            _rbBuyPrice.Margin = new Padding(0, (int)(6 * s), (int)(8 * s), (int)(2 * s));
            _rbBuyPrice.CheckedChanged += delegate
            {
                if (!_loading && _rbBuyPrice.Checked)
                    ReloadReportData();
            };

            _costModePanel.Margin = new Padding(0, 0, (int)(8 * s), 0);
            _costModePanel.Controls.Add(_rbCostPrice);
            _costModePanel.Controls.Add(_rbBuyPrice);

            _txtFilter.Inner.Font = _bodyFont;
            _txtFilter.Placeholder = "Lọc tên hàng...";
            _txtFilter.Size = new Size((int)(200 * s), (int)(32 * s));
            _txtFilter.Margin = new Padding((int)(2 * s), (int)(3 * s), (int)(10 * s), (int)(3 * s));
            _txtFilter.TextChanged += delegate { if (!_loading) ApplyGridFilter(); };

            _btnRefresh.Font = _bodyFont;
            _btnRefresh.Icon = IconCatalog.Named("refresh");
            int refreshIconW = _btnRefresh.Icon != null ? (int)Math.Round((_btnRefresh.IconSize + 6) * s) : 0;
            int refreshW = Math.Max((int)(112 * s) + refreshIconW, TextRenderer.MeasureText(_btnRefresh.Text, _bodyFont).Width + refreshIconW + (int)(26 * s));
            _btnRefresh.Size = new Size(refreshW, (int)(32 * s));
            _btnRefresh.Margin = new Padding((int)(2 * s), (int)(3 * s), (int)(8 * s), (int)(3 * s));
            _btnRefresh.Click += delegate { ReloadAll(); };

            _btnPrint.Font = _bodyFont;
            int printW = Math.Max((int)(108 * s), TextRenderer.MeasureText(_btnPrint.Text, _bodyFont).Width + (int)(26 * s));
            _btnPrint.Size = new Size(printW, (int)(32 * s));
            _btnPrint.Margin = new Padding(0, (int)(3 * s), 0, (int)(3 * s));
            _btnPrint.Click += delegate { PrintReport(); };

            _topBar.Controls.Add(MakeFlowLabel("Từ", s));
            _topBar.Controls.Add(_fromDate);
            _topBar.Controls.Add(MakeFlowLabel("Đến", s));
            _topBar.Controls.Add(_toDate);
            _topBar.Controls.Add(MakeFlowLabel("Cửa hàng", s));
            _topBar.Controls.Add(_storeFrame);
            _topBar.Controls.Add(_costModePanel);
            // Nhãn "Lọc" và ô lọc chung một khối: thanh xuống dòng thì cả hai cùng xuống (trước đây nhãn đứng lẻ cuối hàng 1).
            var filterGroup = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = Padding.Empty, Padding = Padding.Empty, BackColor = Color.Transparent };
            filterGroup.Controls.Add(MakeFlowLabel("Lọc", s));
            filterGroup.Controls.Add(_txtFilter);
            _topBar.Controls.Add(filterGroup);
            _topBar.Controls.Add(_btnRefresh);
            _topBar.Controls.Add(_btnPrint);
        }

        private void BuildTreePane(float s)
        {
            _treeTitle.Font = _headingFont;
            _treeTitle.Height = (int)(30 * s);
            _treeTitle.Padding = new Padding((int)(10 * s), 0, (int)(8 * s), 0);

            _tree.Font = _bodyFont;
            _tree.ItemHeight = (int)(30 * s);
            _tree.ShowNodeToolTips = true;
            _tree.DrawMode = TreeViewDrawMode.OwnerDrawText;
            _tree.DrawNode += DrawTreeNode;
            _tree.AfterSelect += delegate(object sender, TreeViewEventArgs e)
            {
                if (_loading || e.Node == null)
                    return;
                _selectedGroupId = e.Node.Tag as string;
                ApplyGridFilter();
            };

            _split.Panel1.Controls.Add(_tree);
            _split.Panel1.Controls.Add(_treeTitle);
            _tree.BringToFront();
        }

        private void BuildGridPane(float s)
        {
            _gridTitle.Font = _headingFont;
            _gridTitle.Height = (int)(30 * s);
            _gridTitle.Padding = new Padding((int)(10 * s), 0, (int)(8 * s), 0);

            ConfigureGrid(_grid, s);
            _grid.ScrollBars = ScrollBars.Both;

            // Đúng 11 cột theo thứ tự spec §1 và §2.0:
            // Mặt hàng, Số lượng, ĐVT, Đơn giá, Tiền giảm, Thành tiền bán, Giá vốn, Giảm giá %, Thành tiền nhập, Lãi, Tỉ lệ lãi.
            AddColumn(s, "colTenHang", "Mặt hàng", 200, DataGridViewContentAlignment.MiddleLeft, typeof(string), null, "Trà sữa trân châu đường đen");
            AddColumn(s, "colSoLuong", "Số lượng", 88, DataGridViewContentAlignment.MiddleRight, typeof(decimal), "#,##0.##", "1,000.5");
            AddColumn(s, "colDvt", "ĐVT", 74, DataGridViewContentAlignment.MiddleLeft, typeof(string), null, "Ly");
            AddColumn(s, "colDonGia", "Đơn giá", 100, DataGridViewContentAlignment.MiddleRight, typeof(decimal), "n0", "1,000,000");
            AddColumn(s, "colTienGiam", "Tiền giảm", 98, DataGridViewContentAlignment.MiddleRight, typeof(decimal), "n0", "1,000,000");
            AddColumn(s, "colThanhTien", "Thành tiền bán", 122, DataGridViewContentAlignment.MiddleRight, typeof(decimal), "n0", "10,000,000");
            AddColumn(s, "colGiaVon", "Giá vốn", 98, DataGridViewContentAlignment.MiddleRight, typeof(decimal), "n0", "1,000,000");
            AddColumn(s, "colTiLeGiamGia", "Giảm giá %", 96, DataGridViewContentAlignment.MiddleRight, typeof(decimal), "0.##", "100.5");
            AddColumn(s, "colThanhTienNhap", "Thành tiền nhập", 128, DataGridViewContentAlignment.MiddleRight, typeof(decimal), "n0", "10,000,000");
            AddColumn(s, "colLai", "Lãi", 104, DataGridViewContentAlignment.MiddleRight, typeof(decimal), "n0", "10,000,000");
            AddColumn(s, "colTiLeLai", "Tỉ lệ lãi", 88, DataGridViewContentAlignment.MiddleRight, typeof(decimal), "0.##", "100.55");

            _grid.CellDoubleClick += Grid_CellDoubleClick;

            _emptyLabel.Font = _bodyFont;
            _emptyLabel.Height = (int)(32 * s);

            _split.Panel2.Controls.Add(_grid);
            _split.Panel2.Controls.Add(_emptyLabel);
            _split.Panel2.Controls.Add(_gridTitle);
            _grid.BringToFront();
        }

        private Label MakeFlowLabel(string text, float s)
        {
            return new Label
            {
                Text = text,
                AutoSize = false,
                Size = new Size(TextRenderer.MeasureText(text, _bodyFont).Width + (int)(8 * s), (int)(34 * s)),
                TextAlign = ContentAlignment.MiddleLeft,
                Font = _bodyFont,
                Margin = new Padding((int)(4 * s), (int)(2 * s), 0, (int)(2 * s))
            };
        }

        private void ConfigureGrid(DataGridView grid, float s)
        {
            grid.ReadOnly = true;
            grid.AllowUserToAddRows = false;
            grid.AllowUserToDeleteRows = false;
            grid.AllowUserToResizeRows = false;
            grid.RowHeadersVisible = false;
            grid.MultiSelect = false;
            grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            grid.AutoGenerateColumns = false;
            grid.Font = _bodyFont;
            grid.ColumnHeadersDefaultCellStyle.Font = _headingFont;
            grid.ColumnHeadersDefaultCellStyle.WrapMode = DataGridViewTriState.False;
            grid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            grid.ColumnHeadersHeight = (int)(36 * s);
            grid.RowTemplate.Height = (int)(36 * s); // đủ lớn cho màn cảm ứng
            PropertyInfo prop = typeof(DataGridView).GetProperty("DoubleBuffered", BindingFlags.Instance | BindingFlags.NonPublic);
            if (prop != null)
                prop.SetValue(grid, true, null);
        }

        private int MeasureColumnWidth(string header, int minWidthAt96, float s, string sample)
        {
            int pad = (int)Math.Ceiling(22 * s);
            int width = (int)Math.Ceiling(minWidthAt96 * s);
            int headerW = TextRenderer.MeasureText(header ?? "", _headingFont).Width + pad;
            if (headerW > width)
                width = headerW;
            if (!string.IsNullOrEmpty(sample))
            {
                int sampleW = TextRenderer.MeasureText(sample, _bodyFont).Width + pad;
                if (sampleW > width)
                    width = sampleW;
            }
            return width;
        }

        private void AddColumn(
            float s, string name, string header, int minWidthAt96,
            DataGridViewContentAlignment alignment, Type valueType,
            string format, string sample)
        {
            int width = MeasureColumnWidth(header, minWidthAt96, s, sample);
            var col = new DataGridViewTextBoxColumn
            {
                Name = name,
                HeaderText = header,
                Width = width,
                MinimumWidth = width,
                AutoSizeMode = DataGridViewAutoSizeColumnMode.None,
                ValueType = valueType,
                ReadOnly = true,
                SortMode = DataGridViewColumnSortMode.NotSortable
            };
            col.DefaultCellStyle.Alignment = alignment;
            col.DefaultCellStyle.NullValue = "";
            if (alignment == DataGridViewContentAlignment.MiddleRight)
                col.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleRight;
            if (!string.IsNullOrEmpty(format))
            {
                col.DefaultCellStyle.Format = format;
                col.DefaultCellStyle.FormatProvider = ViCulture;
            }
            _grid.Columns.Add(col);
            _baseColWidths[name] = width;
        }

        private void AdjustColumnWidths()
        {
            float s = DeviceDpi / 96f;
            int pad = (int)Math.Ceiling(22 * s);
            int maxW = (int)Math.Ceiling(360 * s);

            foreach (DataGridViewColumn col in _grid.Columns)
            {
                if (!col.Visible)
                    continue;
                int baseWidth;
                if (!_baseColWidths.TryGetValue(col.Name, out baseWidth))
                    continue;
                int target = baseWidth;
                for (int r = 0; r < _grid.Rows.Count; r++)
                {
                    string text = Convert.ToString(_grid.Rows[r].Cells[col.Index].FormattedValue);
                    if (string.IsNullOrEmpty(text))
                        continue;
                    int needed = TextRenderer.MeasureText(text, _bodyFont).Width + pad;
                    if (needed > target)
                        target = needed;
                }
                if (target > maxW)
                    target = maxW;
                if (col.Width != target)
                    col.Width = target;
            }
        }

        private void ApplyCostPermissionVisibility()
        {
            foreach (string colName in CostProtectedColumns)
            {
                DataGridViewColumn col = _grid.Columns[colName];
                if (col != null)
                    col.Visible = _canViewCost;
            }
            _bottomPanel.Visible = _canViewCost;
            _btnPrint.Visible = _canViewCost;
        }

        private void GridMenu_Opening(object sender, System.ComponentModel.CancelEventArgs e)
        {
            if (_canViewCost)
                return;
            // Không cho bật lại 5 cột bị ẩn bởi quyền Xem giá nhập trong hộp "Chọn cột hiển thị".
            Dialogs.ColumnChooserDialog.SetLockedColumns(_grid, CostProtectedColumns);
        }

        private void PlaceSplit()
        {
            if (_splitPlaced)
                return;
            float s = DeviceDpi / 96f;
            int want = (int)(240 * s);
            if (_split.Width > want + (int)(320 * s))
            {
                _split.SplitterDistance = want;
                _splitPlaced = true;
            }
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == Keys.F5)
            {
                ReloadAll();
                return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        // ------------------------------------------------------------------ Dữ liệu

        private void InitializeData()
        {
            _loading = true;
            try
            {
                DateTime dbToday = _repository.GetServerDate();
                _fromDate.Value = dbToday;
                _toDate.Value = dbToday;
                LoadStores();
                LoadGroupTree();
            }
            catch (DataAccessException ex)
            {
                if (!SuppressErrorPopup)
                    Msg.Error(this, "Không khởi tạo được dữ liệu thống kê mặt hàng bán: " + UserError.Text(ex));
            }
            finally
            {
                _loading = false;
            }
            ReloadReportData();
        }

        /// <summary>Tải lại cửa hàng, cây nhóm (giữ nhóm đang chọn theo P4), dữ liệu lưới và khối tổng.</summary>
        public void ReloadAll()
        {
            bool was = _loading;
            _loading = true;
            try
            {
                LoadStores();
                LoadGroupTree();
            }
            catch (DataAccessException ex)
            {
                if (!SuppressErrorPopup)
                    Msg.Error(this, "Không làm mới được danh mục lọc: " + UserError.Text(ex));
            }
            finally
            {
                _loading = was;
            }
            ReloadReportData();
        }

        private IList<LookupItem> LoadStoreFilterItems()
        {
            var items = new List<LookupItem> { new LookupItem { Id = "", Name = "Tất cả cửa hàng" } };
            foreach (StoreRecord st in _repository.LoadAllowedStores(_session.UserId, _session.IsAdmin))
                items.Add(new LookupItem { Id = st.Id, Name = st.Name });
            return items;
        }

        private void LoadStores()
        {
            var keep = _cboStore.SelectedItem as LookupItem;
            string keepId = keep == null ? "" : (keep.Id ?? "");

            _cboStore.SetItems(LoadStoreFilterItems());

            int idx = 0;
            if (keepId.Length > 0)
            {
                for (int i = 1; i < _cboStore.Items.Count; i++)
                {
                    var item = _cboStore.Items[i] as LookupItem;
                    if (item != null && string.Equals(item.Id, keepId, StringComparison.Ordinal))
                    {
                        idx = i;
                        break;
                    }
                }
            }
            _cboStore.SelectedIndex = idx;
        }

        private void LoadGroupTree()
        {
            string keepGroupId = _selectedGroupId;
            List<ItemSalesGroupNode> groups = _repository.LoadProductGroups();

            _tree.BeginUpdate();
            _tree.Nodes.Clear();
            var root = new TreeNode("Tất cả") { Tag = null };
            _tree.Nodes.Add(root);

            var byId = new Dictionary<string, ItemSalesGroupNode>(StringComparer.Ordinal);
            _groupNames.Clear();
            foreach (ItemSalesGroupNode g in groups)
            {
                if (!string.IsNullOrEmpty(g.Id))
                {
                    byId[g.Id] = g;
                    _groupNames[g.Id] = g.Name ?? "";
                }
            }

            var byParent = new Dictionary<string, List<ItemSalesGroupNode>>(StringComparer.Ordinal);
            var tops = new List<ItemSalesGroupNode>();
            foreach (ItemSalesGroupNode g in groups)
            {
                if (string.IsNullOrEmpty(g.ParentId) || !byId.ContainsKey(g.ParentId) || string.Equals(g.ParentId, g.Id, StringComparison.Ordinal))
                {
                    tops.Add(g);
                    continue;
                }
                List<ItemSalesGroupNode> kids;
                if (!byParent.TryGetValue(g.ParentId, out kids))
                    byParent[g.ParentId] = kids = new List<ItemSalesGroupNode>();
                kids.Add(g);
            }

            foreach (ItemSalesGroupNode top in tops)
                AddGroupTreeNode(root.Nodes, top, byParent, 0);
            ApplyGroupTreeImages(root, byId); // ảnh nhóm (SIMAGEID) như cây Danh mục

            root.ExpandAll();

            // Giữ nhóm đang chọn sau Refresh (P4); nếu nhóm đã bị xóa thì quay về "Tất cả".
            TreeNode selected = string.IsNullOrEmpty(keepGroupId) ? root : (FindGroupNode(root, keepGroupId) ?? root);
            _selectedGroupId = selected.Tag as string;
            _tree.SelectedNode = selected;
            _tree.EndUpdate();
        }

        private static void AddGroupTreeNode(
            TreeNodeCollection into,
            ItemSalesGroupNode node,
            Dictionary<string, List<ItemSalesGroupNode>> byParent,
            int depth)
        {
            var tn = new TreeNode(node.Name ?? "") { Tag = node.Id };
            into.Add(tn);
            List<ItemSalesGroupNode> kids;
            if (depth < 64 && byParent.TryGetValue(node.Id, out kids))
            {
                foreach (ItemSalesGroupNode child in kids)
                    AddGroupTreeNode(tn.Nodes, child, byParent, depth + 1);
            }
        }

        private static TreeNode FindGroupNode(TreeNode from, string groupId)
        {
            foreach (TreeNode child in from.Nodes)
            {
                if (string.Equals(child.Tag as string, groupId, StringComparison.Ordinal))
                    return child;
                TreeNode found = FindGroupNode(child, groupId);
                if (found != null)
                    return found;
            }
            return null;
        }

        private BillReportScope BuildCurrentScope()
        {
            var selectedStore = _cboStore.SelectedItem as LookupItem;
            return new BillReportScope
            {
                FromDate = _fromDate.Value.Date,
                ToDate = _toDate.Value.Date,
                StoreId = selectedStore == null ? "" : (selectedStore.Id ?? ""),
                UserId = _session.UserId,
                IsAdmin = _session.IsAdmin
            };
        }

        private ItemSalesCostMode CurrentCostMode()
        {
            return _rbBuyPrice.Checked ? ItemSalesCostMode.ProductBuyPrice : ItemSalesCostMode.LineCost;
        }

        /// <summary>Tải lại dữ liệu lưới (toàn phạm vi ngày + cửa hàng) và khối tổng.</summary>
        public void ReloadReportData()
        {
            try
            {
                BillReportScope scope = BuildCurrentScope();
                _loadedFromDate = scope.FromDate;
                _loadedToDate = scope.ToDate;
                ItemSalesCostMode costMode = CurrentCostMode();
                bool sortByCode = _repository.ShouldSortByCode();

                _allRows = _repository.LoadItemSales(scope, costMode, sortByCode);
                if (_canViewCost)
                {
                    ItemSalesCalculator.ApplyRowMetrics(_allRows);
                    ItemSalesBillTotals billTotals = _repository.LoadBillSummaryTotals(scope);
                    _summary = ItemSalesCalculator.ComputeSummary(_allRows, billTotals);
                }
                else
                {
                    _summary = new ItemSalesSummary();
                }

                UpdateSummaryDisplay();
                ApplyGridFilter();
            }
            catch (DataAccessException ex)
            {
                _allRows = new List<ItemSalesRow>();
                _summary = new ItemSalesSummary();
                UpdateSummaryDisplay();
                _grid.Rows.Clear();
                _emptyLabel.Visible = true;
                if (!SuppressErrorPopup)
                    Msg.Error(this, "Không đọc được dữ liệu thống kê mặt hàng bán: " + UserError.Text(ex));
            }
        }

        /// <summary>Áp bộ lọc cây nhóm và ô Lọc lên lưới; KHÔNG thay đổi khối tổng.</summary>
        private void ApplyGridFilter()
        {
            string query = _txtFilter.Text ?? "";
            _grid.Rows.Clear();
            foreach (ItemSalesRow row in _allRows)
            {
                if (!ItemSalesFilter.Matches(row, _selectedGroupId, query))
                    continue;
                int idx = _grid.Rows.Add(
                    row.ItemName ?? "",
                    row.Quantity,
                    row.UnitName ?? "",
                    row.UnitPrice,
                    row.LineDiscountAmount,
                    _canViewCost ? (object)row.SalesAmount : null,
                    _canViewCost ? (object)row.UnitCost : null,
                    row.DiscountRate,
                    _canViewCost ? (object)row.CostAmount : null,
                    _canViewCost ? (object)row.Profit : null,
                    _canViewCost ? (object)row.ProfitRate : null);
                // Khi không có quyền Xem giá nhập, chỉ gắn khóa mở dialog (không giữ giá vốn/tiền nhập/thành tiền/lãi trong Tag).
                _grid.Rows[idx].Tag = _canViewCost
                    ? (object)row
                    : new ItemSalesDetailKey
                    {
                        ProductId = row.ProductId,
                        ItemName = row.ItemName,
                        UnitPrice = row.UnitPrice,
                        DiscountRate = row.DiscountRate,
                        UnitCost = 0m
                    };
            }
            AdjustColumnWidths();
            _grid.ClearSelection();
            _emptyLabel.Text = _allRows.Count == 0
                ? "Không có mặt hàng bán trong khoảng đã chọn"
                : "Không có mặt hàng khớp điều kiện lọc";
            _emptyLabel.Visible = _grid.Rows.Count == 0;
        }

        private void Grid_CellDoubleClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0 || e.RowIndex >= _grid.Rows.Count)
                return;
            using (ItemSalesDetailDialog dlg = CreateDetailDialogForRow(e.RowIndex))
            {
                if (dlg == null)
                    return;
                dlg.SuppressErrorPopup = SuppressErrorPopup;
                dlg.ShowDialog(FindForm());
            }
        }

        /// <summary>Tạo dialog chi tiết cho dòng lưới <paramref name="rowIndex"/> (dùng chung cho nhấp đúp và selftest).</summary>
        internal ItemSalesDetailDialog CreateDetailDialogForRow(int rowIndex)
        {
            if (rowIndex < 0 || rowIndex >= _grid.Rows.Count)
                return null;
            object tag = _grid.Rows[rowIndex].Tag;
            var key = tag as ItemSalesDetailKey;
            if (key == null)
            {
                var row = tag as ItemSalesRow;
                if (row == null)
                    return null;
                key = new ItemSalesDetailKey
                {
                    ProductId = row.ProductId,
                    ItemName = row.ItemName,
                    UnitPrice = row.UnitPrice,
                    DiscountRate = row.DiscountRate,
                    UnitCost = _canViewCost ? row.UnitCost : 0m
                };
            }
            return new ItemSalesDetailDialog(_session.DatabasePath, BuildCurrentScope(), key);
        }

        // ------------------------------------------------------------------ In báo cáo (logic ở Printing/ItemSalesPrintCoordinator)

        internal bool PrintReport()
        {
            return _printCoordinator.Print(
                this,
                _btnPrint,
                _session.DatabasePath,
                _canViewCost,
                CollectVisibleRowsForPrint(),
                _groupNames,
                _summary,
                _loadedFromDate,
                _loadedToDate,
                PrintOutputHandlerForTest,
                PrintTemplatePickerForTest,
                delegate (string msg) { LastInfoMessageForTest = msg; });
        }

        internal PrintJobData BuildPrintJobDataForTest()
        {
            return _printCoordinator.BuildJobData(
                _session.DatabasePath,
                _canViewCost,
                CollectVisibleRowsForPrint(),
                _groupNames,
                _summary,
                _loadedFromDate,
                _loadedToDate);
        }

        private List<ItemSalesRow> CollectVisibleRowsForPrint()
        {
            var rows = new List<ItemSalesRow>(_grid.Rows.Count);
            for (int i = 0; i < _grid.Rows.Count; i++)
            {
                var row = _grid.Rows[i].Tag as ItemSalesRow;
                if (row != null)
                    rows.Add(row);
            }
            return rows;
        }

        // ------------------------------------------------------------------ Vẽ cây nhóm theo theme

        private void DrawTreeNode(object sender, DrawTreeNodeEventArgs e)
        {
            if (e.Node == null || e.Bounds.IsEmpty)
                return;
            bool selected = (e.State & TreeNodeStates.Selected) != 0;
            Color back = selected ? _theme.Primary : _tree.BackColor;
            Color fore = selected ? _theme.OnPrimary : _theme.Text;
            using (var b = new SolidBrush(back))
                e.Graphics.FillRectangle(b, e.Bounds);
            TextRenderer.DrawText(e.Graphics, e.Node.Text, e.Node.NodeFont ?? _tree.Font, e.Bounds, fore,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine
                | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
        }

        // ------------------------------------------------------------------ Hỗ trợ selftest & --render-screen

        internal DateTime FromDateValue { get { return _fromDate.Value; } }
        internal DateTime ToDateValue { get { return _toDate.Value; } }
        internal DateBox FromDateBoxForTest { get { return _fromDate; } }
        internal DateBox ToDateBoxForTest { get { return _toDate; } }
        internal ComboBox StoreComboForTest { get { return _cboStore; } }
        internal RadioButton RadioCostPriceForTest { get { return _rbCostPrice; } }
        internal RadioButton RadioBuyPriceForTest { get { return _rbBuyPrice; } }
        internal InputBox FilterBoxForTest { get { return _txtFilter; } }
        internal FlatButton RefreshButtonForTest { get { return _btnRefresh; } }
        internal FlatButton PrintButtonForTest { get { return _btnPrint; } }
        internal TreeView GroupTreeForTest { get { return _tree; } }
        internal DataGridView GridForTest { get { return _grid; } }
        internal Panel BottomPanelForTest { get { return _bottomPanel; } }
        internal Label NetProfitValueLabelForTest { get { return _lblNetProfitValue; } }
        internal Label NetProfitCaptionLabelForTest { get { return _lblNetProfitCaption; } }
        internal string NetProfitTooltipForTest { get { return _tip.GetToolTip(_lblNetProfitCaption) ?? ""; } }
        internal ItemSalesSummary CurrentSummaryForTest { get { return _summary; } }
        internal int GridRowCount { get { return _grid.Rows.Count; } }
        internal Font HeadingFontForTest { get { return _headingFont; } }

        internal List<string> GridColumnHeaders()
        {
            var headers = new List<string>(_grid.Columns.Count);
            foreach (DataGridViewColumn col in _grid.Columns)
                headers.Add(col.HeaderText);
            return headers;
        }

        internal string GetSummaryText(string kind)
        {
            switch (kind)
            {
                case "sales": return _lblTotalSalesValue.Text;
                case "cost": return _lblTotalCostValue.Text;
                case "gross": return _lblGrossProfitValue.Text;
                case "time": return _lblTimeChargeValue.Text;
                case "discount": return _lblDiscountValue.Text;
                case "service": return _lblServiceFeeValue.Text;
                case "tax": return _lblTaxValue.Text;
                case "net": return _lblNetProfitValue.Text;
                default: return "";
            }
        }

        internal bool SelectRow(int index)
        {
            if (index < 0 || index >= _grid.Rows.Count)
                return false;
            int firstVisible = -1;
            for (int i = 0; i < _grid.Columns.Count; i++)
            {
                if (_grid.Columns[i].Visible)
                {
                    firstVisible = i;
                    break;
                }
            }
            if (firstVisible < 0)
                return false;
            _grid.CurrentCell = _grid.Rows[index].Cells[firstVisible];
            _grid.Rows[index].Selected = true;
            return true;
        }

        internal TreeNode FindGroupNodeById(string groupId)
        {
            if (_tree.Nodes.Count == 0)
                return null;
            if (string.IsNullOrEmpty(groupId))
                return _tree.Nodes[0];
            return FindGroupNode(_tree.Nodes[0], groupId);
        }

        internal void Preview(string option)
        {
            string[] parts = (option ?? "").Split(new[] { '=' }, 2);
            if (parts.Length != 2)
                return;

            if (parts[0] == "from")
            {
                _fromDate.Inner.Text = parts[1];
                _fromDate.Commit();
            }
            else if (parts[0] == "to")
            {
                _toDate.Inner.Text = parts[1];
                _toDate.Commit();
            }
            else if (parts[0] == "select")
            {
                int idx;
                if (int.TryParse(parts[1], out idx) && idx >= 0 && idx < _grid.Rows.Count)
                    SelectRow(idx);
            }
            else if (parts[0] == "mode")
            {
                if (string.Equals(parts[1], "buy", StringComparison.OrdinalIgnoreCase))
                    _rbBuyPrice.Checked = true;
                else
                    _rbCostPrice.Checked = true;
            }
            else if (parts[0] == "filter")
            {
                _txtFilter.Text = parts[1];
            }
        }

        // ------------------------------------------------------------------ Giao diện / Theme

        private void OnThemeChanged(object sender, EventArgs e)
        {
            ApplyTheme(ThemeManager.Current);
        }

        public void ApplyTheme(ThemeTokens t)
        {
            _theme = t;
            ThemeApplier.Apply(this, t);
            BackColor = t.Background;

            _topBar.BackColor = t.Background;
            _costModePanel.BackColor = t.Background;
            _rbCostPrice.BackColor = Color.Transparent;
            _rbCostPrice.ForeColor = t.Text;
            _rbBuyPrice.BackColor = Color.Transparent;
            _rbBuyPrice.ForeColor = t.Text;

            _fromDate.ApplyTheme(t, t.Background);
            _toDate.ApplyTheme(t, t.Background);
            _storeFrame.ApplyTheme(t, t.Background);

            Color strong = Draw.StrongBorder(t);
            ThemeApplier.ApplyInput(_txtFilter, t, t.Background, strong);
            ThemeApplier.ApplyButton(_btnRefresh, t, "primary");
            ThemeApplier.ApplyButton(_btnPrint, t, null);

            _split.BackColor = strong;
            _split.Panel1.BackColor = t.Background;
            _split.Panel2.BackColor = t.Background;
            _treeTitle.ForeColor = t.Primary;
            _gridTitle.ForeColor = t.Primary;

            _tree.BackColor = t.Surface;
            _tree.ForeColor = t.Text;
            _tree.LineColor = strong;
            _tree.BorderStyle = BorderStyle.FixedSingle;

            ThemeApplier.ApplyGrid(_grid, t);
            _emptyLabel.BackColor = t.Background;
            _emptyLabel.ForeColor = t.TextMuted;

            ApplySummaryTheme(t);

            _grid.Invalidate();
            _tree.Invalidate();
            _bottomPanel.Invalidate(true);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                ThemeManager.ThemeChanged -= OnThemeChanged;
                _tip.Dispose();
                _bodyFont.Dispose();
                _headingFont.Dispose();
                _netProfitFont.Dispose();
                _summaryValueFont.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
