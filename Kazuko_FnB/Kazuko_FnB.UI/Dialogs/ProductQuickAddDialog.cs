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

namespace Kazuko_FnB.UI.Dialogs
{
    /// <summary>
    /// Hộp thoại "Thêm nhanh mặt hàng từ Excel" (docs/specs/nhap-excel.md §3, §5 N2–N4).
    /// Bố cục 2 tab gọn cho 150% DPI trên 1366x768: Tab 1 lưới xem trước + tô dòng lỗi theo theme;
    /// Tab 2 Các thuộc tính chung. Toàn bộ nhóm mới, đơn vị mới và mặt hàng ghi trong MỘT transaction lúc Chấp nhận.
    /// </summary>
    internal sealed partial class ProductQuickAddDialog : ThemedDialog
    {
        private readonly string _databasePath;
        private readonly string _actorId;
        private readonly bool _canViewPrice;
        private readonly bool _useProductCode;
        private readonly bool _useTwoUnits;
        private readonly List<string> _catalogVisibleHeaders;
        private readonly ProductQuickAddRepository _repo;

        private readonly Panel _topBar = new Panel { Dock = DockStyle.Top };
        private readonly FlatButton _btnChooseFile = new FlatButton { Text = "Chọn file Excel" };
        private readonly FlatButton _btnTemplate = new FlatButton { Text = "Xuất file mẫu ▾" };
        private readonly FlatButton _btnMapColumns = new FlatButton { Text = "Ghép cột" };
        private readonly FlatButton _btnDeleteError = new FlatButton { Text = "Xóa dữ liệu lỗi", Tag = "danger" };
        private readonly Label _lblStatus = new Label { AutoSize = false, TextAlign = ContentAlignment.MiddleRight };
        private readonly ThemedContextMenu _templateMenu = new ThemedContextMenu();

        private readonly ThemedTabControl _tabs = new ThemedTabControl { Dock = DockStyle.Fill };
        private readonly TabPage _tabData = new TabPage("Dữ liệu nhập");
        private readonly TabPage _tabCommon = new TabPage("Các thuộc tính chung");

        private readonly DataGridView _grid = new DataGridView();
        private readonly Label _lblSummary = new Label { AutoSize = false, Dock = DockStyle.Bottom, TextAlign = ContentAlignment.MiddleLeft };

        private readonly FlatButton _btnCancel;
        private readonly FlatButton _btnAccept;

        private ProductQuickAddLookupSnapshot _snapshot = new ProductQuickAddLookupSnapshot();
        private List<string> _sheetHeaders = new List<string>();
        private List<QuoteExcelCell[]> _rawRows = new List<QuoteExcelCell[]>();
        private Dictionary<ProductExcelField, int> _columnMap = new Dictionary<ProductExcelField, int>();
        private List<ProductExcelFieldSpec> _gridFields = new List<ProductExcelFieldSpec>();
        private ProductQuickAddValidationResult _lastValidation = new ProductQuickAddValidationResult();
        private bool _loadingUi;

        public ProductQuickAddSaveResult SaveResult { get; private set; }

        // Hook kiểm thử (selftest không mở hộp chọn file hay MessageBox thật).
        internal bool SuppressPopup { get; set; }
        internal string LastWarningForTest { get; private set; }
        internal string LastInfoForTest { get; private set; }
        internal Func<string, bool> ConfirmCreateMissingOverrideForTest { get; set; }
        internal Func<IList<string>, Dictionary<ProductExcelField, int>, Dictionary<ProductExcelField, int>> ColumnMapOverrideForTest { get; set; }
        internal Action<int> FaultAfterProductIndexForTest { get; set; }

        internal DataGridView PreviewGridForTest { get { return _grid; } }
        internal TabControl TabsForTest { get { return _tabs; } }
        internal FlatButton ChooseFileButtonForTest { get { return _btnChooseFile; } }
        internal FlatButton MapColumnsButtonForTest { get { return _btnMapColumns; } }
        internal FlatButton DeleteErrorButtonForTest { get { return _btnDeleteError; } }
        internal FlatButton AcceptButtonForTest { get { return _btnAccept; } }
        internal FlatButton CancelButtonForTest { get { return _btnCancel; } }
        internal ProductQuickAddValidationResult LastValidationForTest { get { return _lastValidation; } }
        internal Dictionary<ProductExcelField, int> CurrentColumnMapForTest { get { return _columnMap; } }
        internal bool CanViewPriceForTest { get { return _canViewPrice; } }

        public ProductQuickAddDialog(UserSession session, IList<string> catalogVisibleHeaders)
            : base("THÊM NHANH MẶT HÀNG TỪ EXCEL",
                   "Chọn file Excel, ghép cột, kiểm tra dữ liệu và bấm Chấp nhận để lưu.",
                   860, 470)
        {
            if (session == null || string.IsNullOrEmpty(session.DatabasePath))
                throw new ArgumentException("Phiên làm việc không hợp lệ.", "session");

            AllowResize = true;
            MaximizeBox = true;
            MinimumSize = new Size((int)(720 * Dpi), (int)(400 * Dpi));

            _databasePath = session.DatabasePath;
            _actorId = session.UserId ?? "";
            _canViewPrice = FeatureGate.Has(FeaturePart.Kho) && AppSession.Can("Xem giá nhập", RoleModes.View);
            _useProductCode = SystemConfig.SuDungMaHang;
            _useTwoUnits = SystemConfig.SuDung2DonViTinh;
            _catalogVisibleHeaders = catalogVisibleHeaders == null
                ? new List<string>()
                : new List<string>(catalogVisibleHeaders);
            _repo = new ProductQuickAddRepository(_databasePath);

            _btnCancel = AddButton("Hủy bỏ", null, delegate { DialogResult = DialogResult.Cancel; Close(); });
            _btnAccept = AddButton("Chấp nhận", "primary", delegate { AcceptAndSave(); });
            CancelButton = _btnCancel;

            BuildTopBar();
            BuildDataTab();
            BuildCommonTab();

            _tabs.Font = new Font(ThemeManager.BodyFontName, ThemeManager.BodyFontSize);
            _tabs.TabPages.Add(_tabData);
            _tabs.TabPages.Add(_tabCommon);
            Body.Controls.Add(_tabs);
            Body.Controls.Add(_topBar);

            LoadInitialLookups();
            BuildGridColumns(ProductQuickAddSchema.GetVisibleFields(_catalogVisibleHeaders, _canViewPrice, _useProductCode, _useTwoUnits));
            UpdateActionStates();
        }

        private void BuildTopBar()
        {
            float s = Dpi;
            Font bodyFont = new Font(ThemeManager.BodyFontName, ThemeManager.BodyFontSize);

            _topBar.Height = (int)(40 * s);
            _topBar.Padding = new Padding(0, 0, 0, (int)(6 * s));

            _btnChooseFile.Font = bodyFont;
            _btnTemplate.Font = bodyFont;
            _btnMapColumns.Font = bodyFont;
            _btnDeleteError.Font = bodyFont;
            _lblStatus.Font = new Font(ThemeManager.BodyFontName, ThemeManager.SmallFontSize);
            _lblStatus.Tag = "muted";
            _lblStatus.AutoEllipsis = true;

            _btnChooseFile.Click += delegate { BrowseAndLoadFile(); };
            _btnTemplate.Click += delegate { _templateMenu.Show(_btnTemplate, new Point(0, _btnTemplate.Height)); };
            _btnMapColumns.Click += delegate { OpenColumnMapDialog(); };
            _btnDeleteError.Click += delegate { DeleteErrorRows(); };

            _templateMenu.AddItem("Xuất mẫu (các cột đang hiển thị)", delegate { ExportTemplateInteractive(false); });
            _templateMenu.AddItem("Xuất mẫu (tất cả cột)", delegate { ExportTemplateInteractive(true); });

            _topBar.Controls.Add(_btnChooseFile);
            _topBar.Controls.Add(_btnTemplate);
            _topBar.Controls.Add(_btnMapColumns);
            _topBar.Controls.Add(_btnDeleteError);
            _topBar.Controls.Add(_lblStatus);
            _topBar.Resize += delegate { LayoutTopBar(); };
            LayoutTopBar();
        }

        private void LayoutTopBar()
        {
            float s = Dpi;
            int h = (int)(30 * s);
            int y = (int)(2 * s);
            int gap = (int)(8 * s);
            int x = 0;

            FlatButton[] buttons = { _btnChooseFile, _btnTemplate, _btnMapColumns, _btnDeleteError };
            for (int i = 0; i < buttons.Length; i++)
            {
                FlatButton b = buttons[i];
                int w = TextRenderer.MeasureText(b.Text, b.Font).Width + (int)(26 * s);
                b.SetBounds(x, y, w, h);
                x = b.Right + gap;
            }
            int remain = Math.Max(0, _topBar.ClientSize.Width - x);
            _lblStatus.SetBounds(x, y, remain, h);
        }

        private void BuildDataTab()
        {
            float s = Dpi;
            Font bodyFont = new Font(ThemeManager.BodyFontName, ThemeManager.BodyFontSize);
            Font headFont = new Font(ThemeManager.HeadingFontName, ThemeManager.BodyFontSize);

            _grid.Dock = DockStyle.Fill;
            _grid.ReadOnly = true;
            _grid.AllowUserToAddRows = false;
            _grid.AllowUserToDeleteRows = false;
            _grid.AllowUserToResizeRows = false;
            _grid.AutoGenerateColumns = false;
            _grid.MultiSelect = false;
            _grid.RowHeadersVisible = true;
            _grid.RowHeadersWidth = (int)(40 * s);
            _grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            _grid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            _grid.ColumnHeadersHeight = (int)(36 * s);
            _grid.RowTemplate.Height = (int)(28 * s);
            _grid.Font = bodyFont;
            _grid.ColumnHeadersDefaultCellStyle.Font = headFont;
            _grid.ColumnHeadersDefaultCellStyle.WrapMode = DataGridViewTriState.True;
            typeof(DataGridView).GetProperty("DoubleBuffered", BindingFlags.Instance | BindingFlags.NonPublic)
                .SetValue(_grid, true, null);
            _grid.RowPostPaint += DrawGridRowNumber;
            _grid.DataError += delegate (object sender, DataGridViewDataErrorEventArgs e) { e.ThrowException = false; };

            _lblSummary.Height = (int)(24 * s);
            _lblSummary.Font = new Font(ThemeManager.BodyFontName, ThemeManager.SmallFontSize);
            _lblSummary.Tag = "muted";
            _lblSummary.AutoEllipsis = true;
            _lblSummary.Padding = new Padding((int)(4 * s), 0, 0, 0);

            _tabData.Controls.Add(_grid);
            _tabData.Controls.Add(_lblSummary);
        }

        private void DrawGridRowNumber(object sender, DataGridViewRowPostPaintEventArgs e)
        {
            if (!_grid.RowHeadersVisible)
                return;
            string text = (e.RowIndex + 1).ToString(CultureInfo.InvariantCulture);
            var bounds = new Rectangle(0, e.RowBounds.Top, _grid.RowHeadersWidth, e.RowBounds.Height);
            TextRenderer.DrawText(e.Graphics, text, _grid.Font, bounds, _grid.RowHeadersDefaultCellStyle.ForeColor,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
        }

        internal static Color ErrorRowBackColor(ThemeTokens t)
        {
            return Draw.Mix(t.Surface, t.Danger, 0.22f);
        }

        internal static Color ErrorRowSelectionBackColor(ThemeTokens t)
        {
            return Draw.Mix(t.Primary, t.Danger, 0.50f);
        }

        protected override void ApplyDialogTheme()
        {
            base.ApplyDialogTheme();
            ThemeTokens t = ThemeManager.Current;
            _tabData.BackColor = t.Background;
            _tabCommon.BackColor = t.Background;
            if (_grid != null)
            {
                ThemeApplier.ApplyGrid(_grid, t);
                ApplyGridRowStyles();
            }
        }
    }
}
