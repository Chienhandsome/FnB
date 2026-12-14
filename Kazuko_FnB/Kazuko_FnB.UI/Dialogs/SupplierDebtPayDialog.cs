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
    /// Hộp "Trả nợ theo phiếu" cho nhà cung cấp (docs/specs/tra-no-ncc-theo-phieu.md §2):
    /// lưới phiếu nhập còn nợ, cột "Lần này" phân bổ từ phiếu cũ nhất, ghi MỘT phiếu chi
    /// (LAPHIEUTHUCONGNO = 30) kèm dòng TCHITIETTHANHTOAN. Cùng khuôn với <see cref="CustomerDebtCollectDialog"/>.
    /// Nạp dữ liệu, phân bổ, sự kiện lưới và lưu ở <c>SupplierDebtPayDialog.Actions.cs</c>.
    /// </summary>
    internal sealed partial class SupplierDebtPayDialog : ThemedDialog
    {
        private readonly UserSession _session;
        private readonly DebtService _service;
        private readonly FormRepository _formRepo;
        private readonly DebtPartnerRow _supplier;

        private readonly Font _bodyFont;
        private readonly Font _headingFont;
        private readonly List<FieldFrame> _frames = new List<FieldFrame>();

        private readonly TextBox _txtSupplier = new TextBox { ReadOnly = true };
        private readonly Label _lblCurrentDebt = new Label { AutoSize = false, TextAlign = ContentAlignment.MiddleRight };
        private readonly Label _lblUnlinkedCaption = new Label { AutoSize = false, TextAlign = ContentAlignment.MiddleLeft, Text = "Trả hàng chưa gắn phiếu" };
        private readonly Label _lblUnlinked = new Label { AutoSize = false, TextAlign = ContentAlignment.MiddleRight };
        private readonly TextBox _txtNumber = new TextBox();
        private readonly DateBox _dtDate = new DateBox();
        private readonly LookupCombo _store = new LookupCombo();
        private readonly LookupCombo _reason = new LookupCombo();
        private readonly NumberBox _numAmount = new NumberBox { DecimalPlaces = 0, Minimum = 0m, Maximum = 1000000000000m, TextAlign = HorizontalAlignment.Right };
        private readonly FlatButton _btnAutoAlloc = new FlatButton { Text = "Phân bổ cũ nhất" };
        private readonly CheckBox _chkTransfer = new ThemedCheckBox { Text = "Chuyển khoản", AutoSize = true };
        private readonly LookupCombo _bank = new LookupCombo();
        private readonly TextBox _txtDescription = new TextBox();
        private readonly TextBox _txtNote = new TextBox();

        private readonly DataGridView _docGrid = new DataGridView();
        private readonly Label _emptyDocs = new Label { AutoSize = false, TextAlign = ContentAlignment.MiddleCenter, Visible = false };
        private readonly Label _lblAllocSummary = new Label { AutoSize = false, Dock = DockStyle.Bottom, TextAlign = ContentAlignment.MiddleRight };

        private readonly FlatButton _btnClose;
        private readonly FlatButton _btnSave;

        private List<DebtAllocationLine> _allocations = new List<DebtAllocationLine>();
        private SupplierPayData _data = new SupplierPayData();
        private bool _syncing;
        private bool _cellParseFailed;
        private string _lastAutoNumber;

        public bool SavedOk { get; private set; }

        internal bool SuppressPopup { get; set; }
        internal string LastWarningForTest { get; private set; }
        internal DataGridView DocGridForTest { get { return _docGrid; } }
        internal NumberBox AmountBoxForTest { get { return _numAmount; } }

        public SupplierDebtPayDialog(UserSession session, DebtPartnerRow supplier)
            : base("TRẢ NỢ NHÀ CUNG CẤP THEO PHIẾU",
                   "Phân bổ tiền trả vào từng phiếu nhập còn nợ (mặc định từ phiếu cũ nhất). Ctrl+L: Lưu, ESC: Đóng.",
                   1100, 640)
        {
            if (supplier == null)
                throw new ArgumentNullException("supplier");
            _session = session ?? AppSession.Current;
            _supplier = supplier;
            _service = new DebtService(_session);
            _formRepo = new FormRepository(_session.DatabasePath);

            _bodyFont = new Font(ThemeManager.BodyFontName, ThemeManager.BodyFontSize);
            _headingFont = new Font(ThemeManager.HeadingFontName, ThemeManager.BodyFontSize);

            float s = Dpi;
            BuildFormLayout(s);
            BuildDocGrid(s);

            _btnClose = AddButton("Đóng", null, delegate { Close(); });
            _btnSave = AddButton("Lưu (Ctrl+L)", "primary", delegate { Save(); });
            CancelButton = _btnClose;

            LoadLookups();
            AttachCatalogLinks();
            LoadOpenDocs();
            ApplyModeState();
            ApplyDialogTheme();

            Shown += delegate
            {
                if (_allocations.Count > 0)
                    _numAmount.Focus();
            };
        }

        private void BuildFormLayout(float s)
        {
            int lbl1W = MeasureMaxWidth(new[] { "Nhà cung cấp", "Số phiếu *", "Cửa hàng *", "Số tiền trả *", "Hình thức", "Diễn giải" }, (int)(16 * s));
            int lbl2W = MeasureMaxWidth(new[] { "Tổng nợ hiện tại", "Ngày", "Lý do chi", "Trả hàng chưa gắn phiếu", "Tài khoản NH", "Ghi chú" }, (int)(16 * s));

            var top = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                ColumnCount = 4,
                RowCount = 6,
                Padding = new Padding(0, 0, 0, (int)(8 * s)),
                Height = (int)(6 * 36 * s + 10 * s)
            };
            top.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, lbl1W));
            top.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 52f));
            top.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, lbl2W));
            top.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 48f));
            for (int r = 0; r < 6; r++)
                top.RowStyles.Add(new RowStyle(SizeType.Absolute, 36 * s));

            _txtSupplier.Font = _bodyFont;
            _txtSupplier.Text = string.IsNullOrEmpty(_supplier.Code)
                ? (_supplier.Name ?? "")
                : string.Format("{0} — {1}", _supplier.Code, _supplier.Name ?? "");
            _lblCurrentDebt.Font = _headingFont;
            _lblCurrentDebt.Dock = DockStyle.Fill;
            AddPair(top, 0, 0, "Nhà cung cấp", _txtSupplier, s);
            AddPair(top, 0, 2, "Tổng nợ hiện tại", _lblCurrentDebt, s);

            _txtNumber.Font = _bodyFont;
            _dtDate.Inner.Font = _bodyFont;
            _dtDate.ValueChanged += delegate { OnDateChanged(); };
            _frames.Add(_dtDate);
            AddPair(top, 1, 0, "Số phiếu *", _txtNumber, s);
            AddPair(top, 1, 2, "Ngày", _dtDate, s);

            _store.Font = _bodyFont;
            _reason.Font = _bodyFont;
            AddPair(top, 2, 0, "Cửa hàng *", _store, s);
            AddPair(top, 2, 2, "Lý do chi", _reason, s);

            _numAmount.Font = _bodyFont;
            _numAmount.ValueChanged += delegate
            {
                if (!_syncing)
                    ApplyAutoAllocate(_numAmount.Value);
            };
            _btnAutoAlloc.Font = _bodyFont;
            _btnAutoAlloc.Height = (int)(30 * s);
            _btnAutoAlloc.Width = TextRenderer.MeasureText(_btnAutoAlloc.Text, _bodyFont).Width + (int)(20 * s);
            _btnAutoAlloc.Click += delegate { ApplyAutoAllocate(_numAmount.Value); };

            var amountHost = new TableLayoutPanel
            {
                ColumnCount = 2,
                RowCount = 1,
                Dock = DockStyle.Fill,
                Margin = new Padding(0, (int)(2 * s), (int)(10 * s), (int)(2 * s))
            };
            amountHost.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            amountHost.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, _btnAutoAlloc.Width + (int)(6 * s)));
            amountHost.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
            _numAmount.Dock = DockStyle.Fill;
            _numAmount.Margin = new Padding(0, (int)(2 * s), (int)(6 * s), 0);
            _btnAutoAlloc.Anchor = AnchorStyles.Right;
            _btnAutoAlloc.Margin = new Padding(0);
            amountHost.Controls.Add(_numAmount, 0, 0);
            amountHost.Controls.Add(_btnAutoAlloc, 1, 0);
            top.Controls.Add(MakeFieldLabel("Số tiền trả *"), 0, 3);
            top.Controls.Add(amountHost, 1, 3);

            _lblUnlinkedCaption.Font = _bodyFont;
            _lblUnlinkedCaption.Dock = DockStyle.Fill;
            _lblUnlinked.Font = _headingFont;
            _lblUnlinked.Dock = DockStyle.Fill;
            top.Controls.Add(_lblUnlinkedCaption, 2, 3);
            top.Controls.Add(_lblUnlinked, 3, 3);

            _chkTransfer.Font = _bodyFont;
            _chkTransfer.Anchor = AnchorStyles.Left;
            _chkTransfer.CheckedChanged += delegate
            {
                _bank.Enabled = _chkTransfer.Checked && _allocations.Count > 0;
                if (!_chkTransfer.Checked)
                    _bank.SelectId(null);
            };
            _bank.Font = _bodyFont;
            AddPair(top, 4, 0, "Hình thức", _chkTransfer, s);
            AddPair(top, 4, 2, "Tài khoản NH", _bank, s);

            _txtDescription.Font = _bodyFont;
            _txtNote.Font = _bodyFont;
            AddPair(top, 5, 0, "Diễn giải", _txtDescription, s);
            AddPair(top, 5, 2, "Ghi chú", _txtNote, s);

            _lblAllocSummary.Font = _headingFont;
            _lblAllocSummary.Height = (int)(28 * s);
            _lblAllocSummary.Padding = new Padding(0, (int)(4 * s), (int)(4 * s), 0);

            var gridHeader = new Label
            {
                Text = "Danh sách phiếu nhập còn nợ (nhập số tiền trả ở cột \"Lần này\")",
                Dock = DockStyle.Top,
                Height = (int)(26 * s),
                TextAlign = ContentAlignment.MiddleLeft,
                Font = _headingFont
            };

            Body.Controls.Add(_docGrid);
            Body.Controls.Add(gridHeader);
            Body.Controls.Add(_lblAllocSummary);
            Body.Controls.Add(top);
            _docGrid.BringToFront();
        }

        private void BuildDocGrid(float s)
        {
            _docGrid.Dock = DockStyle.Fill;
            _docGrid.AllowUserToAddRows = false;
            _docGrid.AllowUserToDeleteRows = false;
            _docGrid.AllowUserToResizeRows = false;
            _docGrid.AutoGenerateColumns = false;
            _docGrid.MultiSelect = false;
            _docGrid.ScrollBars = ScrollBars.Both;
            _docGrid.RowHeadersVisible = true;
            _docGrid.RowHeadersWidth = (int)(40 * s);
            _docGrid.SelectionMode = DataGridViewSelectionMode.CellSelect;
            _docGrid.EditMode = DataGridViewEditMode.EditOnEnter;
            _docGrid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            _docGrid.ColumnHeadersHeight = (int)(34 * s);
            _docGrid.RowTemplate.Height = (int)(30 * s);
            _docGrid.Font = _bodyFont;
            _docGrid.ColumnHeadersDefaultCellStyle.Font = _headingFont;
            _docGrid.ColumnHeadersDefaultCellStyle.WrapMode = DataGridViewTriState.False;
            PropertyInfo prop = typeof(DataGridView).GetProperty("DoubleBuffered", BindingFlags.Instance | BindingFlags.NonPublic);
            if (prop != null)
                prop.SetValue(_docGrid, true, null);

            const DataGridViewContentAlignment R = DataGridViewContentAlignment.MiddleRight;
            AddGridCol("d_num", "Số phiếu", 110, "PN26/00001", typeof(string), null, DataGridViewContentAlignment.MiddleLeft, true, s);
            AddGridCol("d_date", "Ngày", 96, "00/00/0000", typeof(DateTime), "dd/MM/yyyy", DataGridViewContentAlignment.MiddleCenter, true, s);
            AddGridCol("d_wh", "Kho", 90, "Kho chính", typeof(string), null, DataGridViewContentAlignment.MiddleLeft, true, s);
            AddGridCol("d_total", "Tổng cộng", 110, "999.999.999", typeof(decimal), "N0", R, true, s);
            AddGridCol("d_paid", "Trả lúc nhập", 110, "999.999.999", typeof(decimal), "N0", R, true, s);
            AddGridCol("d_ret", "Đã trả hàng", 105, "999.999.999", typeof(decimal), "N0", R, true, s);
            AddGridCol("d_alloc", "Đã trả sau", 105, "999.999.999", typeof(decimal), "N0", R, true, s);
            AddGridCol("d_rem", "Còn nợ", 110, "999.999.999", typeof(decimal), "N0", R, true, s);
            DataGridViewTextBoxColumn payCol = AddGridCol("d_pay", "Lần này", 120, "999.999.999", typeof(decimal), "#,##0", R, false, s);
            NumericEditGridCell.ConfigureColumn(payCol, 0);
            payCol.MinimumWidth = payCol.Width;
            payCol.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;

            _docGrid.CellParsing += OnDocCellParsing;
            _docGrid.CellEndEdit += OnDocCellEndEdit;
            _docGrid.CurrentCellDirtyStateChanged += delegate { NumericEditGridCell.HandleDirtyStateChanged(_docGrid, null); };
            _docGrid.DataError += delegate(object sender, DataGridViewDataErrorEventArgs e)
            {
                e.ThrowException = false;
                if (e.RowIndex >= 0 && e.RowIndex < _allocations.Count)
                    SyncDocRow(e.RowIndex);
            };
            _docGrid.RowPostPaint += DrawDocRowNumber;

            _emptyDocs.Font = _bodyFont;
            _emptyDocs.Text = SupplierPayText.NoOpenDocsMessage;
            _docGrid.Controls.Add(_emptyDocs);
            _docGrid.Resize += delegate { PlaceEmptyDocs(); };
        }

        private void PlaceEmptyDocs()
        {
            int h = (int)(30 * Dpi);
            int y = Math.Max(_docGrid.ColumnHeadersHeight, (_docGrid.Height - h) / 2);
            _emptyDocs.SetBounds(0, y, _docGrid.Width, h);
        }

        private void AddPair(TableLayoutPanel panel, int row, int col, string caption, Control editor, float s)
        {
            panel.Controls.Add(MakeFieldLabel(caption), col, row);
            if (editor is DateBox)
                editor.Height = (int)(30 * s);
            else if (editor is TextBox || editor is ComboBox)
                editor.Height = (int)(28 * s);
            editor.Anchor = editor is CheckBox ? AnchorStyles.Left : (AnchorStyles.Left | AnchorStyles.Right);
            editor.Margin = new Padding(0, (int)(3 * s), col == 0 ? (int)(12 * s) : 0, (int)(3 * s));
            panel.Controls.Add(editor, col + 1, row);
        }

        private Label MakeFieldLabel(string text)
        {
            return new Label { Text = text, AutoSize = false, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, Font = _bodyFont };
        }

        private DataGridViewTextBoxColumn AddGridCol(
            string name, string header, int minWidth96, string sample,
            Type type, string format, DataGridViewContentAlignment align, bool readOnly, float s)
        {
            int w = (int)Math.Ceiling(minWidth96 * s);
            int hdrW = TextRenderer.MeasureText(header, _headingFont).Width + (int)Math.Ceiling(28 * s);
            if (hdrW > w) w = hdrW;
            int sw = TextRenderer.MeasureText(sample, _bodyFont).Width + (int)Math.Ceiling(24 * s);
            if (sw > w) w = sw;
            var col = new DataGridViewTextBoxColumn
            {
                Name = name,
                HeaderText = header,
                Width = w,
                MinimumWidth = w,
                ValueType = type,
                ReadOnly = readOnly,
                SortMode = DataGridViewColumnSortMode.NotSortable
            };
            col.DefaultCellStyle.Alignment = align;
            if (align == DataGridViewContentAlignment.MiddleRight)
                col.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleRight;
            if (format != null)
            {
                col.DefaultCellStyle.Format = format;
                col.DefaultCellStyle.FormatProvider = CultureInfo.GetCultureInfo("vi-VN");
            }
            _docGrid.Columns.Add(col);
            return col;
        }

        private int MeasureMaxWidth(string[] texts, int pad)
        {
            int max = 0;
            foreach (string t in texts)
                max = Math.Max(max, TextRenderer.MeasureText(t, _bodyFont).Width + pad);
            return max;
        }
    }
}
