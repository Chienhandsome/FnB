using System;
using System.Collections.Generic;
using System.Drawing;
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
    /// Dialog Thêm/Sửa bàn (spec 1.2: trang "Thông tin bàn" + trang "Bảng giá áp dụng", code tay).
    /// Ô giá theo giờ (Bảng giá/Đơn giá/Tiền mở bàn/Cách tính giờ) CHỈ hiện khi CoTienGio; trang "Bảng giá áp dụng"
    /// chỉ hiện khi CoTienGio + ChoPhepDungNhieuBangGiaTrenBill; hàng IP công tắc chỉ hiện khi CoTienGio +
    /// CoSuDungCongTacDienTu + admin (3.10). Nút Bật/Tắt đèn qua IP chưa hỗ trợ (không có giao thức trong spec).
    /// CACHTINHGIO qua hằng RoomCalc (Q8 chưa xác minh mã số enum — xem RoomCalc).
    /// Đã áp quyết định của Chiến 21/11: bỏ thùng rác (xóa cứng), tiền decimal.
    /// </summary>
    internal sealed partial class RoomEditDialog : ThemedDialog
    {
        private const int ContentWidth96 = 520;
        private const int MinGridHeight96 = 260; // tab phụ là lưới, cần đủ cao khi có hiện
        private const string ShortcutsHint = "(Ctrl+S: Lưu&Mới, Ctrl+L: Lưu, Ctrl+N: Mới, ESC: Đóng)";
        private const string UnsupportedText = "Chức năng chưa hỗ trợ trong phiên bản này.";

        private readonly UserSession _session;
        private readonly string _databasePath;
        private int _infoHeight96;
        private readonly RoomRepository _repo;
        private readonly AreaRepository _areaRepo;
        private readonly FormRepository _formRepo;

        private readonly List<string> _rowIds;
        private int _rowIndex;

        private List<AreaRow> _areas = new List<AreaRow>();
        private List<LookupItem> _groups = new List<LookupItem>();
        private List<LookupItem> _types = new List<LookupItem>();
        private List<LookupItem> _priceLists = new List<LookupItem>();

        private RoomRow _row;
        private bool _isNew;
        private bool _readOnly;
        private bool _loadFailed;
        private bool _loading;
        private string _original = "";

        private readonly bool _canRemove;

        // ---- Tab 1: Thông tin bàn ----
        private readonly TextBox _name = new TextBox();
        private readonly LookupCombo _area = new LookupCombo();
        private readonly LookupCombo _group = new LookupCombo();
        private readonly LookupCombo _type = new LookupCombo();
        private readonly TextBox _note = new TextBox();
        private readonly GroupBox _grpPrice = new ThemedGroupBox { Text = "Giá theo giờ", TabStop = false };
        private readonly RadioButton _rByArea = new ThemedRadioButton { Text = "Theo khu vực" };
        private readonly RadioButton _rByHour = new ThemedRadioButton { Text = "Theo giờ" };
        private readonly RadioButton _rByPriceList = new ThemedRadioButton { Text = "Theo bảng giá" };
        private readonly Label _lblLegacyCalc = new Label { AutoSize = false, Visible = false };
        private readonly NumberBox _unitPrice = new NumberBox();
        private readonly NumberBox _openAmount = new NumberBox();
        private readonly LookupCombo _priceList = new LookupCombo();
        private readonly TextBox _switchIp = new TextBox();
        private readonly FlatButton _btnSwitchOn = new FlatButton { Text = "Bật" };
        private readonly FlatButton _btnSwitchOff = new FlatButton { Text = "Tắt" };
        private readonly Label _lblName = new Label { Text = "Tên bàn *", AutoSize = false };
        private readonly Label _lblArea = new Label { Text = "Khu vực *", AutoSize = false };
        private readonly Label _lblGroup = new Label { Text = "Nhóm hiển thị", AutoSize = false };
        private readonly Label _lblType = new Label { Text = "Loại phòng", AutoSize = false };
        private readonly Label _lblNote = new Label { Text = "Ghi chú", AutoSize = false };
        private readonly Label _lblUnitPrice = new Label { Text = "Đơn giá", AutoSize = false };
        private readonly Label _lblOpenAmount = new Label { Text = "Tiền mở bàn", AutoSize = false };
        private readonly Label _lblPriceList = new Label { Text = "Bảng giá", AutoSize = false };
        private readonly Label _lblSwitchIp = new Label { Text = "IP công tắc điện", AutoSize = false };

        // ---- Tab 2: Bảng giá áp dụng ----
        private readonly DataGridView _priceGrid = new DataGridView();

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
        private readonly TabPage _tabInfo = new TabPage("Thông tin bàn");
        private readonly TabPage _tabPrice = new TabPage("Bảng giá áp dụng");

        /// <summary>ID bàn đã lưu (null nếu chưa lưu lần nào trong phiên dialog).</summary>
        public string SavedId { get; private set; }

        /// <summary>Bản ghi đang sửa đã bị xóa (dialog đóng sau khi xóa).</summary>
        public bool Deleted { get; private set; }

        internal bool SuppressPopup { get; set; }
        internal FlatButton DeleteButtonForTest { get { return _btnDelete; } }

        /// <summary>Dùng cho --selftest: tab "Bảng giá áp dụng" có đang hiện không (chỉ khi CoTienGio + ChoPhepDungNhieuBangGiaTrenBill).</summary>
        internal bool HasPriceTab
        {
            get { return _tabs.TabPages.Contains(_tabPrice); }
        }

        /// <param name="roomId">null = thêm mới.</param>
        /// <param name="presetAreaId">Khu vực chọn sẵn cho bàn mới (null = chưa chọn — người gọi mở hộp chọn khu vực trước).</param>
        /// <param name="rowIds">ID các dòng trên lưới theo thứ tự hiện tại (để F10/F11 chuyển dòng); null = không chuyển được.</param>
        public RoomEditDialog(UserSession session, string roomId, string presetAreaId, List<string> rowIds)
            : base("BÀN - THÊM MỚI", ShortcutsHint, 560, 420)
        {
            _session = session ?? AppSession.Current;
            _databasePath = _session.DatabasePath;
            _repo = new RoomRepository(_databasePath);
            _areaRepo = new AreaRepository(_databasePath);
            _formRepo = new FormRepository(_databasePath);
            _rowIds = rowIds;
            _rowIndex = rowIds == null ? -1 : rowIds.IndexOf(roomId ?? "");
            _isNew = string.IsNullOrEmpty(roomId);

            _canRemove = AppSession.Can(RoomRules.FunctionName, RoleModes.Remove);
            // Chỉ có Xem (không Sửa, không Thêm) → mở dialog ở chế độ chỉ đọc (mục 4, mặc định tạm Q13).
            _readOnly = _isNew
                ? !AppSession.Can(RoomRules.FunctionName, RoleModes.Add)
                : !AppSession.Can(RoomRules.FunctionName, RoleModes.Edit);

            FlatButton exit = AddButton("Đóng", null, delegate { Close(); });
            _btnSaveClose = AddButton("Lưu & thoát", "primary", delegate { SaveAndClose(); });
            _btnSaveNew = AddButton("Lưu & Mới", null, delegate { SaveAndNew(); });
            _btnSave = AddButton("Lưu", null, delegate { SaveStay(); });
            CancelButton = exit;

            BuildToolbar();
            BuildInfoTab();
            BuildPriceTab();
            _tabs.Font = AppFonts.Body(10f);
            _tabs.TabPages.Add(_tabInfo);
            if (SystemConfig.CoTienGio && SystemConfig.ChoPhepDungNhieuBangGiaTrenBill)
                _tabs.TabPages.Add(_tabPrice);
            _tabs.Dock = DockStyle.Fill;
            Body.Controls.Add(_tabs);
            _tabs.BringToFront(); // dock sau thanh công cụ, không thì thanh đè lên dải tab

            LoadLookups();
            AttachCatalogLinks();
            if (_isNew)
                NewRecord(presetAreaId);
            else
                LoadRecord(roomId);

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
                    Msg.Error(this, "Bàn không còn tồn tại.");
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
            FitTabs(_tabs, _tabInfo, ContentWidth96, _tabs.TabPages.Count > 1 ? Math.Max(_infoHeight96, MinGridHeight96) : _infoHeight96);
        }
    }
}
