using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Text;
using System.Windows.Forms;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Controls;

namespace Kazuko_FnB.UI.Dialogs
{
    /// <summary>
    /// Dialog Thêm/Sửa khu vực (spec 1.3: trang chính + tối đa 4 trang phụ, code tay).
    /// Trang chính: Tên khu vực, Ảnh, Biểu tượng (xem trước), Tab hiển thị, Giá mặt hàng, Kho hàng,
    /// Mẫu hóa đơn, Ghi chú + nhóm giá theo giờ (chỉ hiện khi CoTienGio).
    /// Trang "Mặt hàng mặc định" chỉ hiện khi SuDungMatHangMacDinh; "Bảng giá áp dụng" chỉ khi CoTienGio +
    /// ChoPhepDungNhieuBangGiaTrenBill; "Truy cập" chỉ khi PhanQuyenTruyCapTheoKhuVuc.
    /// Trang "Mặt hàng theo giờ" (SuDungGiaTheoGio) CHƯA dựng: nội dung chưa có trong spec (Q15) và cấu hình
    /// đang tắt trong DB thật — dựng khi có ảnh chụp/bản ghi của app gốc cho trang này.
    /// Combo "Giá mặt hàng" ẩn Giá 2/3/4 khi SuDungGia2/3/4 tắt (3.5); combo Mẫu hóa đơn lọc theo form
    /// "Hóa đơn bán hàng" (3.4). Lưu khu vực + 3 bảng con trong MỘT transaction (5.2).
    /// Đã áp quyết định của Chiến 21/11: bỏ thùng rác (xóa cứng), tiền decimal.
    /// </summary>
    internal sealed partial class AreaEditDialog : ThemedDialog
    {
        private const int ContentWidth96 = 600;
        private const int MinGridHeight96 = 260; // tab phụ là lưới, cần đủ cao khi có hiện
        private const string ShortcutsHint = "(Ctrl+S: Lưu&Mới, Ctrl+L: Lưu, Ctrl+N: Mới, ESC: Thoát)";

        private readonly UserSession _session;
        private readonly string _databasePath;
        private int _mainHeight96;
        private readonly AreaRepository _repo;
        private readonly FormRepository _formRepo;
        private readonly ProductRepository _productRepo;

        private readonly List<string> _rowIds;
        private int _rowIndex;

        private List<LookupItem> _warehouses = new List<LookupItem>();
        private List<LookupItem> _priceLevels = new List<LookupItem>();
        private List<LookupItem> _hourlyPrices = new List<LookupItem>();
        private List<LookupItem> _priceLists = new List<LookupItem>();
        private List<AreaIconRow> _icons = new List<AreaIconRow>();
        private List<ProductRow> _products = new List<ProductRow>();
        private List<LookupItem> _users = new List<LookupItem>();

        private AreaRow _row;
        private bool _isNew;
        private bool _readOnly;
        private bool _loadFailed;
        private bool _loading;
        private string _original = "";

        private readonly bool _canRemove;

        // ---- Tab chính: Khu vực ----
        private readonly TextBox _name = new TextBox();
        private readonly ImageCombo _image = new ImageCombo();
        private readonly LookupCombo _icon = new LookupCombo();
        private readonly PictureBox _picIcon = new PictureBox { SizeMode = PictureBoxSizeMode.Zoom, BorderStyle = BorderStyle.FixedSingle };
        // B2: TABHIENTHI của app gốc là chỉ số dải tab màn bán hàng: 0 = tab trên, 1 = tab dưới (không phải cờ 30/0).
        private readonly Label _lblShowTab = new Label { Text = "Tab hiển thị" };
        private readonly RadioButton _rTabTop = new ThemedRadioButton { Text = "Trên" };
        private readonly RadioButton _rTabBottom = new ThemedRadioButton { Text = "Dưới" };
        private readonly LookupCombo _priceLevel = new LookupCombo();
        private readonly LookupCombo _warehouse = new LookupCombo();
        private readonly LookupCombo _template = new LookupCombo();
        private readonly TextBox _note = new TextBox();
        private readonly GroupBox _grpPrice = new ThemedGroupBox { Text = "Giá theo giờ", TabStop = false };
        private readonly RadioButton _rByHour = new ThemedRadioButton { Text = "Theo giờ" };
        private readonly RadioButton _rByPriceList = new ThemedRadioButton { Text = "Theo bảng giá" };
        private readonly Label _lblLegacyCalc = new Label { AutoSize = false, Visible = false };
        private readonly NumberBox _unitPrice = new NumberBox();
        private readonly NumberBox _openAmount = new NumberBox();
        private readonly LookupCombo _priceList = new LookupCombo();
        private readonly LookupCombo _hourlyPrice = new LookupCombo();
        private readonly TimeBox _fromHour = new TimeBox();
        private readonly TimeBox _toHour = new TimeBox();
        private readonly Label _lblName = new Label { Text = "Tên khu vực *", AutoSize = false };
        private readonly Label _lblImage = new Label { Text = "Ảnh", AutoSize = false };
        private readonly Label _lblIcon = new Label { Text = "Biểu tượng", AutoSize = false };
        private readonly Label _lblPriceLevel = new Label { Text = "Giá mặt hàng", AutoSize = false };
        private readonly Label _lblWarehouse = new Label { Text = "Kho hàng", AutoSize = false };
        private readonly Label _lblTemplate = new Label { Text = "Mẫu hóa đơn", AutoSize = false };
        private readonly Label _lblNote = new Label { Text = "Ghi chú", AutoSize = false };
        private readonly Label _lblUnitPrice = new Label { Text = "Đơn giá", AutoSize = false };
        private readonly Label _lblOpenAmount = new Label { Text = "Tiền mở bàn", AutoSize = false };
        private readonly Label _lblPriceList = new Label { Text = "Bảng giá", AutoSize = false };
        private readonly Label _lblHourlyPrice = new Label { Text = "Giá theo giờ", AutoSize = false };
        private readonly Label _lblFromHour = new Label { Text = "Từ giờ", AutoSize = false };
        private readonly Label _lblToHour = new Label { Text = "Đến giờ", AutoSize = false };

        // ---- Tab Mặt hàng mặc định ----
        private readonly DataGridView _defaultsGrid = new DataGridView();
        private readonly FlatButton _btnAddLine = new FlatButton { Text = "Thêm dòng (F4)" };
        private readonly FlatButton _btnDelLine = new FlatButton { Text = "Xóa dòng (F8)", Tag = "danger" };

        // ---- Tab Bảng giá áp dụng / Truy cập ----
        private readonly DataGridView _priceGrid = new DataGridView();
        private readonly DataGridView _accessGrid = new DataGridView();

        // ---- Thanh công cụ + chân dialog ----
        private readonly FlatButton _btnShortcuts = new FlatButton { Text = "Phím tắt ▾" };
        private readonly FlatButton _btnPrev = new FlatButton { Text = "Trước (F10)" };
        private readonly FlatButton _btnNext = new FlatButton { Text = "Sau (F11)" };
        private readonly FlatButton _btnNew = new FlatButton { Text = "Tạo mới" };
        private readonly FlatButton _btnDelete = new FlatButton { Text = "Xóa", Tag = "danger" };
        private readonly ThemedContextMenu _shortcutsMenu = new ThemedContextMenu();
        private readonly FlatButton _btnSave;
        private readonly FlatButton _btnSaveNew;
        private readonly FlatButton _btnSaveClose;
        private readonly TabControl _tabs = new ThemedTabControl();
        private readonly TabPage _tabMain = new TabPage("Khu vực");
        private readonly TabPage _tabDefaults = new TabPage("Mặt hàng mặc định");
        private readonly TabPage _tabPrice = new TabPage("Bảng giá áp dụng");
        private readonly TabPage _tabAccess = new TabPage("Truy cập");

        /// <summary>ID khu vực đã lưu (null nếu chưa lưu lần nào trong phiên dialog).</summary>
        public string SavedId { get; private set; }

        /// <summary>Bản ghi đang sửa đã bị xóa (dialog đóng sau khi xóa).</summary>
        public bool Deleted { get; private set; }

        /// <summary>Dùng cho --selftest: số tab đang hiện (chỉ tab chính khi mọi cấu hình tắt).</summary>
        internal int TabCount
        {
            get { return _tabs.TabPages.Count; }
        }

        internal bool SuppressPopup { get; set; }
        internal int DefaultsDataErrorCountForTest { get; private set; }
        internal string DefaultsDataErrorDetailForTest { get; private set; }
        internal DataGridView DefaultsGridForTest { get { return _defaultsGrid; } }
        internal TabControl TabsForTest { get { return _tabs; } }
        internal TabPage DefaultsTabForTest { get { return _tabDefaults; } }
        internal FlatButton SaveButtonForTest { get { return _btnSave; } }
        internal FlatButton AddDefaultLineButtonForTest { get { return _btnAddLine; } }
        internal FlatButton DeleteDefaultLineButtonForTest { get { return _btnDelLine; } }
        internal bool DirtyForTest { get { return Dirty; } }

        /// <param name="areaId">null = thêm mới.</param>
        /// <param name="rowIds">ID các dòng trên cây theo thứ tự hiện tại (để F10/F11 chuyển dòng); null = không chuyển được.</param>
        public AreaEditDialog(UserSession session, string areaId, List<string> rowIds)
            : base("KHU VỰC - THÊM MỚI", ShortcutsHint, 640, 470)
        {
            _session = session ?? AppSession.Current;
            _databasePath = _session.DatabasePath;
            _repo = new AreaRepository(_databasePath);
            _formRepo = new FormRepository(_databasePath);
            _productRepo = new ProductRepository(_databasePath);
            _rowIds = rowIds;
            _rowIndex = rowIds == null ? -1 : rowIds.IndexOf(areaId ?? "");
            _isNew = string.IsNullOrEmpty(areaId);

            _canRemove = AppSession.Can(RoomRules.FunctionName, RoleModes.Remove);
            // Chỉ có Xem (không Sửa, không Thêm) → mở dialog ở chế độ chỉ đọc (mục 4, mặc định tạm Q13).
            _readOnly = _isNew
                ? !AppSession.Can(RoomRules.FunctionName, RoleModes.Add)
                : !AppSession.Can(RoomRules.FunctionName, RoleModes.Edit);

            FlatButton exit = AddButton("Thoát", null, delegate { Close(); });
            _btnSaveClose = AddButton("Lưu & thoát", "primary", delegate { SaveAndClose(); });
            _btnSaveNew = AddButton("Lưu & Mới", null, delegate { SaveAndNew(); });
            _btnSave = AddButton("Lưu", null, delegate { SaveStay(); });
            CancelButton = exit;

            BuildToolbar();
            BuildMainTab();
            BuildDefaultsTab();
            BuildPriceTab();
            BuildAccessTab();
            _tabs.Font = new Font("Segoe UI", 10f);
            _tabs.TabPages.Add(_tabMain);
            if (SystemConfig.SuDungMatHangMacDinh)
                _tabs.TabPages.Add(_tabDefaults);
            if (SystemConfig.CoTienGio && SystemConfig.ChoPhepDungNhieuBangGiaTrenBill)
                _tabs.TabPages.Add(_tabPrice);
            if (SystemConfig.PhanQuyenTruyCapTheoKhuVuc)
                _tabs.TabPages.Add(_tabAccess);
            _tabs.Dock = DockStyle.Fill;
            Body.Controls.Add(_tabs);
            _tabs.BringToFront(); // dock sau thanh công cụ, không thì thanh đè lên dải tab

            LoadLookups();
            AttachCatalogLinks();
            if (_isNew)
                NewRecord();
            else
                LoadRecord(areaId);

            ApplyConfigAndPermissions();
            UpdateSaveButtons();
            UpdateNavButtons();
            _original = Snapshot();

            KeyDown += OnKeyDown;
            Load += delegate { FitContent(); };
            Shown += delegate
            {
                if (_loadFailed)
                {
                    Msg.Error(this, "Khu vực không còn tồn tại.");
                    Close();
                    return;
                }
                _name.Focus();
                _name.SelectAll();
            };
            FormClosing += OnFormClosing;
        }

        internal ThemedContextMenu ShortcutsMenuForTest { get { return _shortcutsMenu; } }
        internal string SubtitleTextForTest { get { return SubtitleText; } }

        private void FitContent()
        {
            FitTabs(_tabs, _tabMain, ContentWidth96, _tabs.TabPages.Count > 1 ? Math.Max(_mainHeight96, MinGridHeight96) : _mainHeight96);
        }
    }
}
