using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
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
    /// Dialog Thêm/Sửa nhóm mặt hàng (spec 1.3 + docs/specs/tram-che-bien/giao-dien.md §2).
    /// Tên nhóm bắt buộc + không trùng; Đánh mã sản phẩm = tiền tố sinh mã; Loại đồ mặc định '1' (Đồ uống).
    /// Bổ sung 2 hàng: Trạm chế biến (kèm thanh Thêm/Tải/Danh mục) và Thuế suất riêng (0–100%, 2 số lẻ).
    /// </summary>
    internal sealed class ProductGroupEditDialog : ThemedDialog
    {
        private const string HintText = "(Ví dụ bạn quy định mã: BIA cho nhóm Bia, hệ thống sẽ tự động sinh các mã trong nhóm này là BIA001, BIA002...)";
        private const string NoStationLabel = "Không đưa vào trạm";

        private readonly UserSession _session;
        private readonly ProductGroupRepository _repo;
        private readonly KitchenStationService _stationService;
        private readonly ProductGroupRow _row;
        private readonly string _parentId;
        private readonly TextBox _name = new TextBox();
        private readonly TextBox _code = new TextBox();
        private readonly LookupCombo _drinkType = new LookupCombo();
        private readonly ImageCombo _image = new ImageCombo();
        private readonly LookupCombo _station = new LookupCombo();
        private readonly ThemedCheckBox _chkCustomTax = new ThemedCheckBox { Text = "Áp dụng", AutoSize = false };
        private readonly NumberBox _numTaxRate = new NumberBox
        {
            Minimum = 0m,
            Maximum = 100m,
            DecimalPlaces = 2,
            ThousandsSeparator = false
        };
        private readonly FlatButton _btnSave;
        private readonly FlatButton _btnSaveNew;
        private readonly FlatButton _btnSaveClose;
        private readonly Label _lblHint = new Label { Text = HintText, AutoSize = false, TabStop = false };
        private KitchenStation _inactiveAssignedStation;
        private string _original = "";
        private bool _loading;

        /// <summary>ID nhóm đã lưu (null nếu chưa lưu).</summary>
        public string SavedId { get; private set; }

        internal LookupCombo StationComboForTest { get { return _station; } }
        internal ThemedCheckBox CustomTaxCheckForTest { get { return _chkCustomTax; } }
        internal NumberBox TaxRateBoxForTest { get { return _numTaxRate; } }

        /// <param name="existing">null = thêm mới.</param>
        /// <param name="parentId">Nhóm cha khi "Thêm con" (null = nhóm gốc).</param>
        public ProductGroupEditDialog(UserSession session, ProductGroupRow existing, string parentId)
            : base(existing == null ? "NHÓM MẶT HÀNG - THÊM MỚI" : "NHÓM MẶT HÀNG - SỬA", "Nhóm mặt hàng", 420, 340)
        {
            FitBody(434, 200); // tăng vừa đủ 2 hàng (Trạm chế biến + Thuế suất riêng), không cuộn dọc
            _session = session;
            _repo = new ProductGroupRepository(session.DatabasePath);
            _stationService = new KitchenStationService(session.DatabasePath);
            _row = existing ?? new ProductGroupRow();
            _parentId = parentId;
            float s = Dpi;
            _lblHint.Font = new Font(ThemeManager.BodyFontName, Math.Max(8f, ThemeManager.BodyFontSize - 1f));

            FlatButton exit = AddButton("Đóng", null, delegate { Close(); });
            _btnSaveClose = AddButton("Lưu & thoát", "primary", delegate { SaveAndClose(); });
            _btnSaveNew = AddButton("Lưu & Mới", null, delegate { SaveAndNew(); });
            _btnSave = AddButton("Lưu", null, delegate { SaveStay(); });
            CancelButton = exit;
            CompactFooter(); // 4 nút phải vừa chân dialog rộng 395

            // Vị trí/kích thước theo bảng 1.3 + 2 hàng mới (96 DPI, tọa độ trong nội dung 434×200).
            var lblName = new Label { Text = "Tên nhóm mặt hàng", AutoSize = false, AutoEllipsis = true, TabStop = false };
            lblName.SetBounds((int)(10 * s), (int)(13 * s), (int)(144 * s), (int)(20 * s));
            var lblCode = new Label { Text = "Đánh mã sản phẩm", AutoSize = false, AutoEllipsis = true, TabStop = false };
            lblCode.SetBounds((int)(10 * s), (int)(39 * s), (int)(144 * s), (int)(20 * s));
            var lblHint = _lblHint;
            lblHint.SetBounds((int)(10 * s), (int)(59 * s), (int)(418 * s), (int)(44 * s));
            var lblDrink = new Label { Text = "Loại đồ", AutoSize = false, AutoEllipsis = true, TabStop = false };
            lblDrink.SetBounds((int)(10 * s), (int)(110 * s), (int)(144 * s), (int)(20 * s));
            var lblImage = new Label { Text = "Ảnh:", AutoSize = false, TabStop = false };
            lblImage.SetBounds((int)(328 * s), (int)(13 * s), (int)(40 * s), (int)(20 * s));
            var lblStation = new Label { Text = "Trạm chế biến", AutoSize = false, AutoEllipsis = true, TabStop = false };
            lblStation.SetBounds((int)(10 * s), (int)(138 * s), (int)(144 * s), (int)(20 * s));
            var lblTax = new Label { Text = "Thuế suất riêng", AutoSize = false, AutoEllipsis = true, TabStop = false };
            lblTax.SetBounds((int)(10 * s), (int)(168 * s), (int)(144 * s), (int)(20 * s));
            var lblPercent = new Label { Text = "%", AutoSize = false, TabStop = false, TextAlign = ContentAlignment.MiddleLeft };
            lblPercent.SetBounds((int)(331 * s), (int)(167 * s), (int)(24 * s), (int)(21 * s));

            _name.SetBounds((int)(156 * s), (int)(10 * s), (int)(147 * s), (int)(20 * s));
            _code.SetBounds((int)(156 * s), (int)(36 * s), (int)(147 * s), (int)(20 * s));
            _drinkType.SetBounds((int)(156 * s), (int)(106 * s), (int)(147 * s), (int)(21 * s));
            _image.SetBounds((int)(374 * s), (int)(10 * s), (int)(44 * s), (int)(44 * s));
            _station.SetBounds((int)(156 * s), (int)(134 * s), (int)(272 * s), (int)(22 * s));
            _chkCustomTax.SetBounds((int)(156 * s), (int)(165 * s), (int)(86 * s), (int)(22 * s));
            _chkCustomTax.CheckAlign = ContentAlignment.MiddleLeft;
            _chkCustomTax.TextAlign = ContentAlignment.MiddleLeft;
            _numTaxRate.SetBounds((int)(247 * s), (int)(165 * s), (int)(80 * s), (int)(22 * s));

            _name.TabIndex = 0;
            _code.TabIndex = 1;
            _drinkType.TabIndex = 2;
            _image.TabIndex = 3;
            _station.TabIndex = 4;
            _chkCustomTax.TabIndex = 5;
            _numTaxRate.TabIndex = 6;

            Body.Controls.Add(lblName);
            Body.Controls.Add(lblCode);
            Body.Controls.Add(lblHint);
            Body.Controls.Add(lblDrink);
            Body.Controls.Add(lblImage);
            Body.Controls.Add(lblStation);
            Body.Controls.Add(lblTax);
            Body.Controls.Add(lblPercent);
            Body.Controls.Add(_name);
            Body.Controls.Add(_code);
            Body.Controls.Add(_drinkType);
            Body.Controls.Add(_image);
            Body.Controls.Add(_station);
            Body.Controls.Add(_chkCustomTax);
            Body.Controls.Add(_numTaxRate);

            ProductGroupStationSetting groupSetting = LoadGroupSettingSafe(_row.Id);
            _inactiveAssignedStation = LoadInactiveStationIfAssigned(groupSetting);

            _drinkType.SetItems(new FormRepository(session.DatabasePath).LoadAll("DLOAIDO"));
            _image.Load(new ImageRepository(session.DatabasePath).LoadAll(), (int)(20 * s));
            _station.SetItems(LoadStationLookupItems());
            AttachStationCatalogLink();

            _loading = true;
            try
            {
                _name.Text = _row.Name ?? "";
                _code.Text = _row.Code ?? "";
                _drinkType.SelectId(string.IsNullOrEmpty(_row.DrinkTypeId) ? "1" : _row.DrinkTypeId);
                _image.SelectedId = _row.ImageId;
                BindStationSetting(groupSetting);
            }
            finally
            {
                _loading = false;
            }
            _original = Snapshot();

            _name.TextChanged += delegate { UpdateSaveButtons(); };
            _code.TextChanged += delegate { UpdateSaveButtons(); };
            _drinkType.SelectedIndexChanged += delegate { UpdateSaveButtons(); };
            _image.SelectedIndexChanged += delegate { UpdateSaveButtons(); };
            _station.SelectedIndexChanged += delegate { UpdateSaveButtons(); };
            _chkCustomTax.CheckedChanged += delegate
            {
                _numTaxRate.Enabled = _chkCustomTax.Checked;
                UpdateSaveButtons();
            };
            _numTaxRate.ValueChanged += delegate { UpdateSaveButtons(); };
            FormClosing += OnFormClosing;
            UpdateSaveButtons();

            Shown += delegate
            {
                _name.Focus();
                _name.SelectAll();
            };
        }

        private IList<LookupItem> LoadStationLookupItems()
        {
            var items = new List<LookupItem>
            {
                new LookupItem { Id = "", Name = NoStationLabel }
            };
            var included = new HashSet<string>(StringComparer.Ordinal);
            try
            {
                List<KitchenStation> active = _stationService.LoadActiveStations();
                for (int i = 0; i < active.Count; i++)
                {
                    items.Add(new LookupItem { Id = active[i].Id, Name = active[i].Name });
                    included.Add(active[i].Id);
                }
                if (_inactiveAssignedStation != null && !included.Contains(_inactiveAssignedStation.Id))
                {
                    // Giữ đúng trạm ngừng dùng đang gán cho chính nhóm này để tránh mất TRAMID khi sửa trường khác.
                    KitchenStation current = _stationService.LoadStation(_inactiveAssignedStation.Id);
                    if (current != null && !current.Active)
                        items.Add(new LookupItem { Id = current.Id, Name = current.Name + " (ngừng dùng)" });
                }
            }
            catch (Exception)
            {
            }
            return items;
        }

        private KitchenStation LoadInactiveStationIfAssigned(ProductGroupStationSetting setting)
        {
            if (setting == null || string.IsNullOrWhiteSpace(setting.StationId))
                return null;
            try
            {
                KitchenStation st = _stationService.LoadStation(setting.StationId.Trim());
                return st != null && !st.Active ? st : null;
            }
            catch (Exception)
            {
                return null;
            }
        }

        private ProductGroupStationSetting LoadGroupSettingSafe(string groupId)
        {
            if (string.IsNullOrEmpty(groupId))
                return null;
            try
            {
                return _stationService.LoadGroupSetting(groupId);
            }
            catch (Exception)
            {
                return null;
            }
        }

        private void BindStationSetting(ProductGroupStationSetting setting)
        {
            string stationId = setting != null && !string.IsNullOrWhiteSpace(setting.StationId) ? setting.StationId.Trim() : "";
            _station.SelectId(stationId);
            if (_station.SelectedIndex < 0 && _station.Items.Count > 0)
                _station.SelectedIndex = 0;

            bool hasTax = setting != null && setting.TaxRate.HasValue;
            _chkCustomTax.Checked = hasTax;
            _numTaxRate.Value = hasTax ? Math.Max(0m, Math.Min(100m, setting.TaxRate.Value)) : 0m;
            _numTaxRate.Enabled = hasTax;
        }

        private void AttachStationCatalogLink()
        {
            Func<bool> canConfig = delegate
            {
                return _session == null || _session.IsAdmin || AppSession.Can(_session, "Cấu hình toàn hệ thống", RoleModes.View);
            };
            _station.CatalogLink = new LookupCatalogLink
            {
                CatalogName = "Trạm chế biến",
                CatalogKey = "TR_TRAM",
                LoadItems = LoadStationLookupItems,
                OpenAdd = delegate (IWin32Window owner)
                {
                    using (var dlg = new KitchenStationEditDialog(_session, null))
                    {
                        return dlg.ShowDialog(owner) == DialogResult.OK ? dlg.SavedId : null;
                    }
                },
                OpenEdit = OpenEditStation,
                OpenCatalog = delegate (IWin32Window owner)
                {
                    using (var dlg = new PrinterSetupDialog(_session, PrinterSetupTab.KitchenStations))
                        dlg.ShowDialog(owner);
                },
                CanAdd = canConfig(),
                CanEdit = canConfig(),
                CanView = canConfig(),
                CanAddEvaluator = canConfig,
                CanEditEvaluator = canConfig,
                CanViewEvaluator = canConfig
            };
        }

        private void OpenEditStation(IWin32Window owner, string stationId)
        {
            if (string.IsNullOrWhiteSpace(stationId))
                return;
            KitchenStation station;
            try
            {
                station = _stationService.LoadStation(stationId);
            }
            catch (Exception ex)
            {
                Msg.Error(owner, "Không tải được trạm chế biến: " + ex.Message);
                return;
            }
            if (station == null)
            {
                Msg.Warning(owner, "Trạm chế biến không còn tồn tại.");
                return;
            }
            using (var dlg = new KitchenStationEditDialog(_session, station))
                dlg.ShowDialog(owner);
        }

        private string Snapshot()
        {
            var sb = new StringBuilder();
            sb.Append(_name.Text).Append('|');
            sb.Append(_code.Text).Append('|');
            sb.Append(_drinkType.SelectedId).Append('|');
            sb.Append(_image.SelectedId).Append('|');
            sb.Append(_station.SelectedId ?? "").Append('|');
            sb.Append(_chkCustomTax.Checked ? "1" : "0").Append('|');
            sb.Append(_chkCustomTax.Checked ? _numTaxRate.Value.ToString("0.00", CultureInfo.InvariantCulture) : "");
            return sb.ToString();
        }

        private bool Dirty
        {
            get { return Snapshot() != _original; }
        }

        private void UpdateSaveButtons()
        {
            if (_loading)
                return;
            bool ok = _name.Text.Trim().Length > 0 && Dirty;
            _btnSave.Enabled = ok;
            _btnSaveNew.Enabled = ok;
            _btnSaveClose.Enabled = ok;
        }

        // M9: phím tắt như dialog mặt hàng (Ctrl+L = Lưu, Ctrl+S = Lưu & Mới). Thanh Trước/Sau/Tạo mới chưa dựng
        // (lệch kích thước nội dung 395×137 của spec 1.3 — chờ Chiến chốt).
        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == (Keys.Control | Keys.L))
            {
                if (_btnSave.Enabled)
                    SaveStay();
                return true;
            }
            if (keyData == (Keys.Control | Keys.S))
            {
                if (_btnSaveNew.Enabled)
                    SaveAndNew();
                return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        private void SaveStay()
        {
            DoSave();
        }

        private void SaveAndNew()
        {
            if (!DoSave())
                return;
            _row.Id = null;
            _row.Name = "";
            _row.Code = "";
            _row.DrinkTypeId = "1";
            _row.ImageId = null;
            _inactiveAssignedStation = null;
            _loading = true;
            try
            {
                _name.Text = "";
                _code.Text = "";
                _drinkType.SelectId("1");
                _image.SelectedId = "";
                _station.SetItems(LoadStationLookupItems());
                BindStationSetting(null);
            }
            finally
            {
                _loading = false;
            }
            SetTitle("NHÓM MẶT HÀNG - THÊM MỚI");
            _original = Snapshot();
            UpdateSaveButtons();
            _name.Focus();
        }

        private void SaveAndClose()
        {
            if (!DoSave())
                return;
            DialogResult = DialogResult.OK;
            Close();
        }

        private bool DoSave()
        {
            if (string.IsNullOrWhiteSpace(_name.Text))
            {
                Msg.Warning(this, "Trường \"Tên nhóm\" không được trống!");
                _name.Focus();
                return false;
            }
            _row.Name = _name.Text.Trim();
            _row.Code = _code.Text.Trim();
            _row.DrinkTypeId = _drinkType.SelectedId ?? "1";
            _row.ImageId = _image.SelectedId;
            if (string.IsNullOrEmpty(_row.Id))
                _row.ParentId = _parentId;
            bool isNew = string.IsNullOrEmpty(_row.Id);
            string error;
            string savedId;
            try
            {
                savedId = _repo.Save(
                    _row,
                    AppSession.UserId,
                    out error,
                    id => AuditText.ProductGroupSavedEntries(_session.DatabasePath, _session, isNew, id, _row.Name));
            }
            catch (DataAccessException ex)
            {
                Msg.Error(this, "Không ghi được dữ liệu: " + ex.Message);
                return false;
            }
            if (error != null)
            {
                Msg.Warning(this, error);
                _name.Focus();
                _name.SelectAll();
                return false;
            }
            SavedId = savedId;
            _row.Id = savedId;
            // DATA.FDB lưu trước, file phụ TR_NHOM lưu sau; lỗi file phụ thì báo nhưng nhóm vẫn đã lưu.
            string stationErr = _stationService.SaveGroupSetting(
                savedId,
                _station.SelectedId,
                _chkCustomTax.Checked ? (decimal?)_numTaxRate.Value : null);
            KitchenStationCache.Invalidate();
            if (stationErr != null)
                Msg.Warning(this, "Đã lưu nhóm mặt hàng, nhưng không lưu được trạm chế biến / thuế suất riêng: " + stationErr);
            else if (_inactiveAssignedStation != null
                && !string.Equals(_station.SelectedId, _inactiveAssignedStation.Id, StringComparison.Ordinal))
                _inactiveAssignedStation = null;
            SetTitle("NHÓM MẶT HÀNG - SỬA");
            _original = Snapshot();
            UpdateSaveButtons();
            RaiseSaved();
            return true;
        }

        private void OnFormClosing(object sender, FormClosingEventArgs e)
        {
            if (DialogResult == DialogResult.OK || !Dirty)
                return;
            DialogResult answer = Msg.YesNoCancel(this, "Dữ liệu đã thay đổi. Bạn có muốn lưu lại không?");
            if (answer == DialogResult.Cancel)
            {
                e.Cancel = true;
                return;
            }
            if (answer == DialogResult.Yes && !DoSave())
                e.Cancel = true;
        }

        protected override void ApplyDialogTheme()
        {
            base.ApplyDialogTheme();
            ThemeTokens t = ThemeManager.Current;
            _image.BackColor = t.Surface;
            _image.ForeColor = t.Text;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
                _lblHint.Font.Dispose();
            base.Dispose(disposing);
        }
    }
}
