using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Controls;

namespace Kazuko_FnB.UI
{
    /// <summary>
    /// Màn "Sử dụng dịch vụ" (docs/specs/su-dung-dich-vu.md §2.1, §3.1–§3.6, §4, §6.4–§6.6), bố cục như app gốc,
    /// bốn cột chạy hết chiều cao: sơ đồ bàn | hóa đơn (đầu phiếu, lưới, tổng cộng) | cột nút | chọn món.
    /// Dựng bố cục ở ServiceOrderView.Layout.cs; sự kiện và thao tác nghiệp vụ ở ServiceOrderView.Actions.cs.
    /// Không chứa SQL; mọi màu và cỡ chữ lấy từ ThemeTokens/ThemeManager; nút cảm ứng ≥ 44px.
    /// </summary>
    internal sealed partial class ServiceOrderView : Panel
    {
        public const string MenuId = ServiceOrderConstants.MenuId;

        private readonly UserSession _session;
        private readonly TableService _service;
        private readonly bool _canViewPrice;

        private readonly SplitContainer _mainSplit = new SplitContainer { Dock = DockStyle.Fill };
        private readonly TableMapView _tableMap = new TableMapView { Dock = DockStyle.Fill };
        private readonly MenuPickerView _menuPicker = new MenuPickerView { Dock = DockStyle.Right };

        // ---- Đầu phiếu hóa đơn (§2.1) ----
        private readonly Panel _headerPanel = new Panel { Dock = DockStyle.Top };
        private readonly TextBox _txtStartTime = new TextBox { ReadOnly = true };
        private readonly FlatButton _btnStart = new FlatButton { Text = "Bắt đầu", Tag = "primary" };
        private readonly TextBox _txtDate = new TextBox { ReadOnly = true };
        private readonly TextBox _txtBillNo = new TextBox { ReadOnly = true };
        private readonly NumberBox _numGuests = new NumberBox { Minimum = 1m, Maximum = 999m, DecimalPlaces = 0, Value = 1m };
        private readonly LookupCombo _cboCustomer = new LookupCombo();
        private readonly List<FieldFrame> _fieldFrames = new List<FieldFrame>();
        private readonly TextBox _txtBillNote = new TextBox { Multiline = true, ScrollBars = ScrollBars.Vertical };

        // ---- Thanh công cụ trên lưới chi tiết ----
        private readonly FlowLayoutPanel _lineBar = new FlowLayoutPanel { Dock = DockStyle.Top, WrapContents = true, AutoSize = true };
        private readonly FlatButton _btnPlus = new FlatButton { Text = "+" };
        private readonly FlatButton _btnMinus = new FlatButton { Text = "−" };
        private readonly FlatButton _btnSetQty = new FlatButton { Text = "Đặt SL" };
        private readonly FlatButton _btnPrice = new FlatButton { Text = "Đổi giá" };
        private readonly FlatButton _btnNote = new FlatButton { Text = "Ghi chú (F2)" };
        private readonly FlatButton _btnLineDiscount = new FlatButton { Text = "CK%" };

        // ---- Lưới chi tiết 7 cột: Tên hàng | ĐVT | SL | Đ giá | CK% | T tiền | Ghi chú ----
        private readonly DataGridView _detailGrid = new DataGridView { Dock = DockStyle.Fill };

        // ---- Cột nút thao tác giữa lưới và cột chọn món ----
        private readonly Panel _actionCol = new Panel { Dock = DockStyle.Right };
        private readonly FlatButton _btnMoveTable = new FlatButton { Text = "Chuyển bàn" };
        private readonly FlatButton _btnMergeTable = new FlatButton { Text = "Gộp bàn" };
        private readonly NumberBox _numAddQty = new NumberBox { Minimum = 0.01m, Maximum = 99999m, DecimalPlaces = 2, Value = 1m };
        private readonly FlatButton _btnAdd = new FlatButton { Text = "<< Thêm", Tag = "primary" };
        private readonly FlatButton _btnReduce = new FlatButton { Text = "Giảm >>" };
        private readonly FlatButton _btnDelete = new FlatButton { Text = "Xóa", Tag = "danger" };
        private readonly FlatButton _btnGroupDiscount = new FlatButton { Text = "% theo nhóm" };
        private readonly FlatButton _btnKitchenPrint = new FlatButton { Text = "In chế biến (F10)" };

        // ---- Phần dưới: Tổng cộng + nút thanh toán/thống kê/in lại ----
        private readonly Panel _bottomPanel = new Panel { Dock = DockStyle.Bottom };
        private readonly TableLayoutPanel _totalsGrid = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 5 };
        private readonly NumberBox _numTienHang = new NumberBox { ReadOnly = true, Maximum = 9999999999m, DecimalPlaces = 2 };
        private readonly NumberBox _numTileGiam = new NumberBox { Minimum = 0m, Maximum = 100m, DecimalPlaces = 2 };
        private readonly NumberBox _numTienGiam = new NumberBox { Minimum = 0m, Maximum = 9999999999m, DecimalPlaces = 2 };
        private readonly NumberBox _numTilePhi = new NumberBox { Minimum = 0m, Maximum = 100m, DecimalPlaces = 2 };
        private readonly NumberBox _numPhiDichVu = new NumberBox { Minimum = 0m, Maximum = 9999999999m, DecimalPlaces = 2 };
        private readonly NumberBox _numTileThue = new NumberBox { Minimum = 0m, Maximum = 100m, DecimalPlaces = 2 };
        private readonly NumberBox _numTienThue = new NumberBox { ReadOnly = true, Maximum = 9999999999m, DecimalPlaces = 2 };
        private readonly NumberBox _numTongCong = new NumberBox { ReadOnly = true, Maximum = 9999999999m, DecimalPlaces = 2 };

        private readonly FlatButton _btnPay = new FlatButton { Text = "Thanh toán (F11)", Tag = "primary" };
        private readonly FlatButton _btnGroupPay = new FlatButton { Text = "TT chung" };
        private readonly FlatButton _btnStats = new FlatButton { Text = "Thống kê (F9)" };
        private readonly FlatButton _btnReprint = new FlatButton { Text = "In lại bill (F8)" };

        private readonly Timer _lockRenewTimer = new Timer();
        private readonly Font _bodyFont;
        private readonly Font _headingFont;

        private ServiceTableInfo _currentTable;
        private ServiceOrderHeader _currentBill;
        private List<ServiceOrderLine> _displayedLines = new List<ServiceOrderLine>();
        private bool _updatingUi;
        private bool _splitPlaced;
        private ThemeTokens _theme = ThemeManager.Current;

        internal bool SuppressPopup { get; set; }
        internal string LastWarningForTest { get; private set; }
        internal string LastInfoForTest { get; private set; }
        internal int DetailDataErrorCountForTest { get; private set; }
        internal TableMapView TableMapForTest { get { return _tableMap; } }
        internal MenuPickerView MenuPickerForTest { get { return _menuPicker; } }
        internal DataGridView DetailGridForTest { get { return _detailGrid; } }
        internal FlatButton StartButtonForTest { get { return _btnStart; } }
        internal FlatButton AddButtonForTest { get { return _btnAdd; } }
        internal FlatButton PlusButtonForTest { get { return _btnPlus; } }
        internal FlatButton MinusButtonForTest { get { return _btnMinus; } }
        internal FlatButton ReduceButtonForTest { get { return _btnReduce; } }
        internal FlatButton DeleteButtonForTest { get { return _btnDelete; } }
        internal FlatButton PayButtonForTest { get { return _btnPay; } }
        internal FlatButton GroupPayButtonForTest { get { return _btnGroupPay; } }
        internal FlatButton KitchenPrintButtonForTest { get { return _btnKitchenPrint; } }
        internal FlatButton MoveTableButtonForTest { get { return _btnMoveTable; } }
        internal NumberBox AddQtyBoxForTest { get { return _numAddQty; } }
        internal NumberBox GuestsBoxForTest { get { return _numGuests; } }
        internal NumberBox TongCongBoxForTest { get { return _numTongCong; } }
        internal NumberBox TileGiamBoxForTest { get { return _numTileGiam; } }
        internal NumberBox TienGiamBoxForTest { get { return _numTienGiam; } }
        internal Panel TotalsHostForTest { get { return _totalsGrid; } }
        internal ServiceOrderHeader CurrentBillForTest { get { return _currentBill; } }
        internal Timer LockRenewTimerForTest { get { return _lockRenewTimer; } }

        public ServiceOrderView(UserSession session)
        {
            if (session == null)
                throw new ArgumentNullException("session");
            _session = session;
            _service = new TableService(session);
            _canViewPrice = _service.CanViewPrice();

            DoubleBuffered = true;
            float s = DeviceDpi / 96f;
            _bodyFont = new Font(ThemeManager.BodyFontName, ThemeManager.BodyFontSize);
            _headingFont = new Font(ThemeManager.HeadingFontName, ThemeManager.BodyFontSize, FontStyle.Bold);

            BuildHeader(s);
            BuildLineToolbar(s);
            BuildDetailGrid(s);
            BuildActionColumn(s);
            InitTransferControls(s);
            BuildBottomPanel(s);
            InitAutoKitchenPrint(s);
            ComposeLayout(s);
            AttachDetailGridMenu();
            AttachPickerMenus();

            WireEvents();

            _lockRenewTimer.Interval = ServiceOrderConstants.TableLockRenewSeconds * 1000;
            _lockRenewTimer.Tick += OnRenewHoldTick;
            _service.TableHoldLost += OnTableHoldLost;
            SharedShopUi.Reconnected += OnReconnected;

            ThemeManager.ThemeChanged += OnThemeChanged;
            ApplyTheme(ThemeManager.Current);

            _tableMap.SetCanViewPrice(_canViewPrice);
            _menuPicker.SetCanViewPrice(_canViewPrice);
            _totalsGrid.Visible = _canViewPrice;
            _btnPay.Visible = _canViewPrice;
            _btnGroupPay.Visible = _canViewPrice;

            ReloadAll();
            AttachCatalogLinks();
            AttachRemoteSync();
            _tableMap.StartAutoRefresh();
            UpdateControlStates();
        }

        private void PlaceMainSplit()
        {
            if (_splitPlaced || _mainSplit.Width < 500)
                return;
            float s = DeviceDpi / 96f;
            // Cột nút giữa gọn (icon trên chữ) nên tăng bề rộng ban đầu cho sơ đồ bàn bên trái.
            double share = _mainSplit.Width < 1400 * s ? 0 : 0.33;
            // Sơ đồ bàn rộng thêm khi bên phải còn đủ 1030 cho lưới món, cột nút gọn và cột chọn món.
            int want = Math.Max((int)((_compact ? 284 : 368) * s),
                Math.Min((int)(_mainSplit.Width * share), _mainSplit.Width - (int)(1030 * s)));
            if (_mainSplit.Width > want + 320)
            {
                _mainSplit.SplitterDistance = want;
                _splitPlaced = true;
            }
        }

        private void BuildLineToolbar(float s)
        {
            _lineBar.Padding = new Padding((int)(4 * s), (int)(3 * s), (int)(4 * s), (int)(3 * s));
            int h = BarHeight(s);
            // Nút +/− rộng gần gấp đôi trước (dễ chạm, Chiến chốt 12/12, SM2), dấu vẽ cỡ chữ lớn hơn; không rộng bằng
            // "Đặt SL" để khung hẹp (Quản lý bán hàng ở 1366) không đẩy CK% xuống dòng.
            int pmW = Math.Max(h, (int)(52 * s));
            SetupBarButton(_btnPlus, pmW, h, s);
            SetupBarButton(_btnMinus, pmW, h, s);
            _btnPlus.Font = _btnMinus.Font = new Font(_bodyFont.FontFamily, _bodyFont.Size + 3f, FontStyle.Bold);
            foreach (FlatButton b in new[] { _btnSetQty, _btnPrice, _btnNote, _btnLineDiscount })
                SetupBarButton(b, Math.Max(h, TextRenderer.MeasureText(b.Text, _bodyFont).Width + (int)(20 * s)), h, s);
            _lineBar.Controls.AddRange(new Control[] { _btnPlus, _btnMinus, _btnSetQty, _btnPrice, _btnNote, _btnLineDiscount });
        }

        private void SetupBarButton(FlatButton btn, int w, int h, float s)
        {
            btn.Size = new Size(w, h);
            btn.Font = _bodyFont;
            btn.Margin = new Padding(0, 0, (int)(4 * s), 0);
        }

        private void BuildDetailGrid(float s)
        {
            _detailGrid.ReadOnly = true;
            _detailGrid.AllowUserToAddRows = false;
            _detailGrid.AllowUserToDeleteRows = false;
            _detailGrid.AllowUserToResizeRows = false;
            _detailGrid.MultiSelect = false;
            _detailGrid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            _detailGrid.RowHeadersVisible = false;
            _detailGrid.AutoGenerateColumns = false;
            _detailGrid.Font = _bodyFont;
            _detailGrid.RowTemplate.Height = Math.Max((int)(36 * s), 34);
            _detailGrid.ColumnHeadersHeight = (int)(34 * s);
            _detailGrid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            _detailGrid.DataError += delegate(object sender, DataGridViewDataErrorEventArgs e)
            {
                DetailDataErrorCountForTest++;
                e.ThrowException = false;
            };

            AddCol("colItemName", "Tên hàng", (int)(160 * s), DataGridViewContentAlignment.MiddleLeft, true);
            _detailGrid.Columns["colItemName"].MinimumWidth = (int)(96 * s);
            AddCol("colUnit", "ĐVT", (int)(62 * s), DataGridViewContentAlignment.MiddleCenter, false);
            AddCol("colQty", "SL", (int)(56 * s), DataGridViewContentAlignment.MiddleRight, false);
            AddCol("colPrice", "Đơn giá", (int)(86 * s), DataGridViewContentAlignment.MiddleRight, false);
            AddCol("colDisc", "CK%", (int)(54 * s), DataGridViewContentAlignment.MiddleRight, false);
            AddCol("colAmount", "Thành tiền", (int)(96 * s), DataGridViewContentAlignment.MiddleRight, false);
            AddCol("colNote", "Ghi chú", (int)(100 * s), DataGridViewContentAlignment.MiddleLeft, false);

            if (!_canViewPrice)
            {
                _detailGrid.Columns["colPrice"].Visible = false;
                _detailGrid.Columns["colDisc"].Visible = false;
                _detailGrid.Columns["colAmount"].Visible = false;
            }
        }

        private void AddCol(string name, string header, int width, DataGridViewContentAlignment align, bool fill)
        {
            var col = new DataGridViewTextBoxColumn
            {
                Name = name,
                HeaderText = header,
                Width = width,
                SortMode = DataGridViewColumnSortMode.NotSortable
            };
            col.DefaultCellStyle.Alignment = align;
            if (fill)
                col.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
            _detailGrid.Columns.Add(col);
        }

        private Label MakeLabel(string text)
        {
            return new Label
            {
                Text = text,
                AutoSize = false,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleRight,
                Font = _bodyFont,
                Padding = new Padding(0, 0, 4, 0)
            };
        }

        /// <summary>Ô đầu phiếu bọc khung bo góc (FieldFrame); trả về khung để đặt vào bảng.</summary>
        private Control StyleHeaderBox(Control c)
        {
            c.Font = _bodyFont;
            Control f = Framed(c);
            f.Margin = new Padding(2, 3, 4, 3);
            return f;
        }

        /// <summary>Ô số phần tổng bọc khung bo góc; trả về khung để đặt vào bảng.</summary>
        private Control StyleTotalBox(NumberBox box, bool bold)
        {
            box.Font = bold ? _headingFont : _bodyFont;
            box.TextAlign = HorizontalAlignment.Right;
            Control f = Framed(box);
            f.Margin = new Padding(2, 3, 4, 3);
            return f;
        }

        /// <summary>Bỏ viền gốc của ô, bọc khung bo góc cùng kiểu InputBox; khung đi theo theme ở ApplyTheme.</summary>
        private Control Framed(Control c)
        {
            var text = c as TextBoxBase;
            if (text != null)
                text.BorderStyle = BorderStyle.None;
            var num = c as UpDownBase;
            if (num != null)
                num.BorderStyle = BorderStyle.None;
            var combo = c as ComboBox;
            if (combo != null)
                combo.FlatStyle = FlatStyle.Flat; // ThemeApplier không tô vào trong FieldFrame
            var frame = new FieldFrame(c, 0) { Dock = DockStyle.Fill };
            _fieldFrames.Add(frame);
            return frame;
        }

        public void ApplyTheme(ThemeTokens t)
        {
            _theme = t ?? ThemeManager.Current;
            ThemeApplier.Apply(this, _theme);
            _mainSplit.BackColor = _theme.Border;
            _tableMap.ApplyTheme(_theme);
            _menuPicker.ApplyTheme(_theme);
            _headerPanel.BackColor = _theme.Surface;
            _bottomPanel.BackColor = _theme.Surface;
            _numTongCong.ForeColor = _theme.Primary;
            foreach (FieldFrame f in _fieldFrames)
                f.ApplyTheme(_theme, _theme.Surface);
            ApplyPromotionTheme(_theme);
            ApplyLayoutTheme(_theme);
            ApplyAutoKitchenPrintTheme(_theme);
            Invalidate(true);
        }

        private void OnThemeChanged(object sender, EventArgs e)
        {
            if (!IsDisposed)
                ApplyTheme(ThemeManager.Current);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                DisposeAutoKitchenPrint();
                _lockRenewTimer.Stop();
                _lockRenewTimer.Dispose();
                _service.TableHoldLost -= OnTableHoldLost;
                SharedShopUi.Reconnected -= OnReconnected;
                if (_currentTable != null)
                {
                    try { _service.UnlockTable(_currentTable.Id); } catch { }
                }
                ThemeManager.ThemeChanged -= OnThemeChanged;
                DetachRemoteSync();
                _bodyFont.Dispose();
                DisposeCompactFonts();
                _headingFont.Dispose();
                if (_totalFont != null)
                    _totalFont.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
