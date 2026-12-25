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
    /// <summary>Nạp dữ liệu, cấu hình/quyền, trạng thái bẩn.</summary>
    internal sealed partial class AreaEditDialog
    {
        // ------------------------------------------------------------------ Nạp dữ liệu

        private void LoadLookups()
        {
            float s = Dpi;
            IList<LookupItem> warehouses = LoadWarehouseLookupItems();
            _priceLists = _formRepo.LoadAll("DBANGGIA");
            _hourlyPrices = _formRepo.LoadAll("DGIAMATHANG");
            _icons = _repo.LoadIcons();
            _products = _productRepo.LoadProducts();
            _users = _repo.LoadUsersForAccess();

            var iconItems = new List<LookupItem>();
            foreach (AreaIconRow i in _icons)
                iconItems.Add(new LookupItem { Id = i.Id, Name = i.Name });
            _icon.SetItems(iconItems);
            _warehouse.SetItems(warehouses);
            _priceList.SetItems(_priceLists);
            _hourlyPrice.SetItems(_hourlyPrices);
            _image.Load(new ImageRepository(_databasePath).LoadAll(), (int)(20 * s));

            var colProduct = _defaultsGrid.Columns["colProduct"] as DataGridViewComboBoxColumn;
            if (colProduct != null)
                colProduct.DataSource = _products;
        }

        private void NewRecord()
        {
            _row = AreaRow.NewDefault();
            _isNew = true;
            // Ảnh 05: Kho hàng mặc định là "KHO BÁN HÀNG"; không có kho đó thì lấy kho đầu danh sách.
            if (_warehouses.Count > 0)
            {
                LookupItem def = _warehouses.Find(w => string.Equals(
                    ProductText.NormalizeName(w.Name), "KHO BÁN HÀNG", StringComparison.OrdinalIgnoreCase));
                _row.WarehouseId = (def ?? _warehouses[0]).Id;
            }
            SetTitle("KHU VỰC - THÊM MỚI");
            FillControls(new List<PriceAssignment>(), new List<string>(), new List<AreaDefaultItem>());
        }

        private void LoadRecord(string areaId)
        {
            _row = _repo.Load(areaId);
            if (_row == null)
            {
                _loadFailed = true;
                _row = AreaRow.NewDefault();
                return;
            }
            _isNew = false;
            SetTitle("KHU VỰC - SỬA");
            FillControls(_repo.LoadPriceAssignments(areaId), _repo.LoadAccessUserIds(areaId),
                _repo.LoadDefaultItems(areaId));
        }

        private void FillControls(List<PriceAssignment> prices, List<string> accessUserIds, List<AreaDefaultItem> defaults)
        {
            _loading = true;
            try
            {
                _name.Text = _row.Name ?? "";
                _image.SelectedId = _row.ImageId;
                _icon.SelectId(string.IsNullOrEmpty(_row.Id) && string.IsNullOrEmpty(_row.IconId) ? DefaultIconIdForNew() : _row.IconId);
                // Giá trị lạ (vd 30 do bản clone cũ đã ghi) hiện mặc định "Trên"; lưu lại sẽ chuẩn hóa về 0.
                _rTabBottom.Checked = _row.ShowTab == 1;
                _rTabTop.Checked = _row.ShowTab != 1;
                _priceLevels = RoomRules.FilterPriceLevels(_formRepo.LoadAll("DGIAMATHANG"),
                    SystemConfig.SuDungGia2, SystemConfig.SuDungGia3, SystemConfig.SuDungGia4, _row.PriceLevelId);
                _priceLevel.SetItems(_priceLevels);
                _priceLevel.SelectId(_row.PriceLevelId);
                _warehouse.SelectId(_row.WarehouseId);
                var templates = new List<LookupItem>();
                templates.Add(new LookupItem { Id = null, Name = "(Dùng mẫu mặc định)" });
                templates.AddRange(_repo.LoadTemplates(_row.TemplateId));
                _template.SetItems(templates);
                _template.SelectId(_row.TemplateId);
                _note.Text = _row.Note ?? "";
                _unitPrice.Value = Clamp(_unitPrice, _row.UnitPrice);
                _openAmount.Value = Clamp(_openAmount, _row.OpenAmount);
                _priceList.SelectId(_row.PriceListId);
                _hourlyPrice.SelectId(_row.HourlyPriceId);
                SetHour(_fromHour, _row.FromHour);
                SetHour(_toHour, _row.ToHour);
                SetCalcRadios(_row.CalcHour);
                BuildCheckGridRows(_priceGrid, _priceLists, AssignedIds(prices));
                BuildCheckGridRows(_accessGrid, _users, new HashSet<string>(accessUserIds ?? new List<string>(), StringComparer.Ordinal));
                BuildDefaultsGridRows(defaults);
                UpdateIconPreview();
                UpdatePriceControls();
            }
            finally
            {
                _loading = false;
            }
        }

        private static void SetHour(TimeBox picker, DateTime? value)
        {
            if (value.HasValue)
            {
                picker.Value = value.Value;
                picker.Checked = true;
            }
            else
            {
                picker.Value = ServerClock.Today;
                picker.Checked = false;
            }
        }

        private static HashSet<string> AssignedIds(List<PriceAssignment> prices)
        {
            var ids = new HashSet<string>(StringComparer.Ordinal);
            if (prices != null)
            {
                foreach (PriceAssignment p in prices)
                    if (!string.IsNullOrEmpty(p.PriceListId))
                        ids.Add(p.PriceListId);
            }
            return ids;
        }

        private static void BuildCheckGridRows(DataGridView grid, List<LookupItem> items, HashSet<string> checkedIds)
        {
            grid.Rows.Clear();
            if (items == null)
                return;
            foreach (LookupItem item in items)
            {
                int i = grid.Rows.Add(checkedIds.Contains(item.Id), item.Name);
                grid.Rows[i].Tag = item.Id;
            }
        }

        private void BuildDefaultsGridRows(List<AreaDefaultItem> defaults)
        {
            _defaultsGrid.Rows.Clear();
            if (defaults == null)
                return;
            foreach (AreaDefaultItem d in defaults)
            {
                if (string.IsNullOrEmpty(d.ProductId))
                    continue;
                int i = _defaultsGrid.Rows.Add();
                _defaultsGrid.Rows[i].Cells["colProduct"].Value = d.ProductId;
                _defaultsGrid.Rows[i].Cells["colQty"].Value = d.Quantity;
            }
        }

        private static decimal Clamp(NumericUpDown box, decimal value)
        {
            if (value < box.Minimum)
                return box.Minimum;
            if (value > box.Maximum)
                return box.Maximum;
            return value;
        }

        /// <summary>
        /// Chọn radio theo CACHTINHGIO của khu vực (chỉ hai giá trị trên dialog). Giá trị lạ thì không tick
        /// radio nào mà hiện nhãn chỉ-xem; khi lưu sẽ giữ nguyên giá trị cũ trừ khi người dùng tick một radio khác.
        /// </summary>
        private void SetCalcRadios(int value)
        {
            string key = RoomRules.CalcModeKey(value);
            _rByHour.Checked = key == "hour";
            _rByPriceList.Checked = key == "pricelist";
            if (key == null)
            {
                _lblLegacyCalc.Text = "Cách tính giờ: " + value + " (chưa rõ — giữ nguyên khi lưu)";
                _lblLegacyCalc.Visible = true;
            }
            else
            {
                _lblLegacyCalc.Visible = false;
            }
        }

        /// <summary>Giá trị CACHTINHGIO sẽ lưu: radio được chọn, hoặc giữ nguyên giá trị đã nạp khi không tick radio nào.</summary>
        private int SelectedCalcValue()
        {
            if (_rByPriceList.Checked)
                return RoomCalc.ByPriceList;
            if (_rByHour.Checked)
                return RoomCalc.ByHour;
            // Không tick radio nào (giá trị lạ, hoặc nhóm giá đang ẩn vì CoTienGio = 0): giữ nguyên.
            return _row == null ? RoomCalc.ByHour : _row.CalcHour;
        }

        private void UpdateIconPreview()
        {
            Image old = _picIcon.Image;
            _picIcon.Image = null;
            if (old != null)
                old.Dispose();
            string iconId = _icon.SelectedId;
            if (string.IsNullOrEmpty(iconId))
                return;
            try
            {
                byte[] data = _repo.GetIconImage(iconId);
                if (data == null || data.Length == 0)
                    return;
                using (var ms = new MemoryStream(data))
                using (Image img = Image.FromStream(ms))
                    _picIcon.Image = new Bitmap(img);
            }
            catch
            {
                _picIcon.Image = null;
            }
        }

        // ------------------------------------------------------------------ Cấu hình + quyền (3.10/mục 4)

        private void ApplyConfigAndPermissions()
        {
            bool ro = _readOnly;
            _grpPrice.Visible = SystemConfig.CoTienGio;
            UpdatePriceControls();

            if (ro)
            {
                foreach (Control c in new Control[] { _name, _image, _icon, _priceLevel, _warehouse, _template, _note, _unitPrice, _openAmount, _priceList, _hourlyPrice, _fromHour, _toHour })
                    c.Enabled = false;
                _rTabTop.Enabled = false;
                _rTabBottom.Enabled = false;
                foreach (RadioButton r in new[] { _rByHour, _rByPriceList })
                    r.Enabled = false;
                _defaultsGrid.ReadOnly = true;
                _priceGrid.ReadOnly = true;
                _accessGrid.ReadOnly = true;
                _btnAddLine.Enabled = false;
                _btnDelLine.Enabled = false;
                SubtitleText = ShortcutsHint + " (chỉ xem — không có quyền sửa)";
            }
            UpdateDefaultsButtons();
        }

        /// <summary>
        /// Ô giá chỉ hiện khi radio tương ứng được chọn (1.3: Bảng giá khi theo bảng giá; Đơn giá, Giá theo giờ,
        /// Từ giờ, Đến giờ khi theo giờ). Giá trị trong ô ẩn vẫn giữ nguyên khi lưu (không xóa).
        /// </summary>
        private void UpdatePriceControls()
        {
            bool byHour = _rByHour.Checked;
            bool byPrice = _rByPriceList.Checked;
            _unitPrice.Visible = byHour;
            _lblUnitPrice.Visible = byHour;
            _hourlyPrice.Visible = byHour;
            _lblHourlyPrice.Visible = byHour;
            _fromHour.Visible = byHour;
            _lblFromHour.Visible = byHour;
            _toHour.Visible = byHour;
            _lblToHour.Visible = byHour;
            _priceList.Visible = byPrice;
            _lblPriceList.Visible = byPrice;
        }

        private void UpdateDefaultsButtons()
        {
            bool hasRow = _defaultsGrid.CurrentRow != null;
            _btnAddLine.Enabled = !_readOnly;
            _btnDelLine.Enabled = !_readOnly && hasRow;
        }

        // ------------------------------------------------------------------ Trạng thái bẩn

        private void OnDirtyChanged()
        {
            if (_loading)
                return;
            UpdateSaveButtons();
            UpdateDefaultsButtons();
        }

        private void UpdateSaveButtons()
        {
            bool dirty = Dirty;
            _btnSave.Enabled = dirty && !_readOnly;
            _btnSaveNew.Enabled = dirty && !_readOnly;
            _btnSaveClose.Enabled = dirty && !_readOnly;
            _btnDelete.Enabled = !_isNew && _canRemove; // Q13: xóa chỉ cần quyền Xóa, như xóa từ lưới.
        }

        private void UpdateNavButtons()
        {
            _btnPrev.Enabled = _rowIds != null && _rowIndex > 0;
            _btnNext.Enabled = _rowIds != null && _rowIndex >= 0 && _rowIndex < _rowIds.Count - 1;
            _btnNew.Enabled = !_readOnly;
        }

        private bool Dirty
        {
            get { return _original == null || Snapshot() != _original || _defaultsGrid.IsCurrentCellDirty; }
        }

        private string Snapshot()
        {
            var sb = new StringBuilder();
            sb.Append(_name.Text).Append('|');
            sb.Append(_image.SelectedId).Append('|');
            sb.Append(_icon.SelectedId).Append('|');
            sb.Append(_rTabBottom.Checked).Append('|');
            sb.Append(_priceLevel.SelectedId).Append('|');
            sb.Append(_warehouse.SelectedId).Append('|');
            sb.Append(_template.SelectedId).Append('|');
            sb.Append(_note.Text).Append('|');
            sb.Append(SelectedCalcValue()).Append('|');
            sb.Append(_unitPrice.Value).Append('|');
            sb.Append(_openAmount.Value).Append('|');
            sb.Append(_priceList.SelectedId).Append('|');
            sb.Append(_hourlyPrice.SelectedId).Append('|');
            sb.Append(_fromHour.Checked ? _fromHour.Value.ToString("HH:mm") : "").Append('|');
            sb.Append(_toHour.Checked ? _toHour.Value.ToString("HH:mm") : "").Append('|');
            sb.Append(CheckGridSnapshot(_priceGrid)).Append('|');
            sb.Append(CheckGridSnapshot(_accessGrid)).Append('|');
            foreach (DataGridViewRow r in _defaultsGrid.Rows)
            {
                object p = r.Cells["colProduct"].Value;
                object q = r.Cells["colQty"].Value;
                if (p != null)
                    sb.Append(p).Append(':').Append(q).Append(';');
            }
            return sb.ToString();
        }

        private static string CheckGridSnapshot(DataGridView grid)
        {
            var sb = new StringBuilder();
            foreach (DataGridViewRow r in grid.Rows)
            {
                if (r.Cells["colSel"].Value is bool && (bool)r.Cells["colSel"].Value)
                    sb.Append(r.Tag).Append(';');
            }
            return sb.ToString();
        }
    }
}
