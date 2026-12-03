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
    /// <summary>Dựng giao diện của dialog bàn.</summary>
    internal sealed partial class RoomEditDialog
    {
        // ------------------------------------------------------------------ Dựng giao diện

        private void BuildToolbar()
        {
            float s = Dpi;
            var bar = new Panel { Dock = DockStyle.Top, Height = (int)(30 * s) };
            var left = new FlowLayoutPanel
            {
                Dock = DockStyle.Left,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                AutoSize = true,
                Padding = new Padding(0),
                Margin = new Padding(0)
            };
            foreach (FlatButton b in new[] { _btnShortcuts, _btnPrev, _btnNext, _btnNew })
            {
                b.Height = (int)(26 * s);
                b.Margin = new Padding(0, (int)(2 * s), (int)(6 * s), 0);
                left.Controls.Add(b);
            }
            _btnShortcuts.Width = (int)(100 * s);
            _btnPrev.Width = (int)(98 * s);
            _btnNext.Width = (int)(92 * s);
            _btnNew.Width = (int)(88 * s);
            _btnShortcuts.Click += delegate { ShowShortcutsMenu(); };
            _btnPrev.Click += delegate { Navigate(-1); };
            _btnNext.Click += delegate { Navigate(1); };
            _btnNew.Click += delegate { NewBlank(); };
            _btnDelete.Click += delegate { DeleteCurrent(); };
            _btnDelete.Height = (int)(26 * s);
            _btnDelete.Width = (int)(70 * s);
            _btnDelete.Font = new Font("Segoe UI", 10f, FontStyle.Bold);
            _btnDelete.Dock = DockStyle.Right;
            _btnDelete.Margin = new Padding(0, (int)(2 * s), 0, 0);
            bar.Controls.Add(left);
            bar.Controls.Add(_btnDelete);
            Body.Controls.Add(bar);

            _shortcutsMenu.AddItem("Lưu (Ctrl+L)", delegate { SaveStay(); });
            _shortcutsMenu.AddItem("Lưu & Mới (Ctrl+S)", delegate { SaveAndNew(); });
            _shortcutsMenu.AddItem("Tạo mới (Ctrl+N)", delegate { NewBlank(); });
            _shortcutsMenu.AddItem("In (Ctrl+P)", delegate { Msg.Info(this, UnsupportedText); });
            _shortcutsMenu.AddSeparator();
            _shortcutsMenu.AddItem("Thoát (Esc)", delegate { Close(); });
        }

        private void ShowShortcutsMenu()
        {
            _shortcutsMenu.Show(_btnShortcuts, new Point(0, _btnShortcuts.Height));
        }

        private void Place(Control c, Control parent, int x, int y, int w, int h, int tabIndex)
        {
            float s = Dpi;
            c.SetBounds((int)(x * s), (int)(y * s), (int)(w * s), (int)(h * s));
            c.TabIndex = tabIndex;
            parent.Controls.Add(c);
        }

        private void PlaceLabel(Label l, Control parent, int x, int y, int w)
        {
            l.TextAlign = ContentAlignment.MiddleLeft;
            l.TabStop = false;
            Place(l, parent, x, y, w, 26, 0);
        }

        private void BuildInfoTab()
        {
            _lblName.Font = new Font("Segoe UI", 10f, FontStyle.Bold);
            _lblArea.Font = new Font("Segoe UI", 10f, FontStyle.Bold);
            var form = new FieldLayout(_tabInfo, Dpi, ContentWidth96 - 12, _lblName, _lblArea, _lblGroup, _lblType, _lblNote);
            form.Row(_lblName, _name);
            form.Row(_lblArea, _area);
            form.Row(_lblGroup, _group);
            form.Row(_lblType, _type);
            form.Row(_lblNote, _note);
            int tab = 0;
            foreach (Control c in new Control[] { _name, _area, _group, _type, _note })
                c.TabIndex = tab++;
            _infoHeight96 = form.Bottom96;

            // Nhóm giá theo giờ (chỉ hiện khi CoTienGio — xem ApplyConfigAndPermissions).
            if (SystemConfig.CoTienGio)
            {
                form.Place(_grpPrice, 12, form.Bottom96, ContentWidth96 - 24, 170);
                _grpPrice.TabIndex = tab;
                _infoHeight96 = form.Bottom96 + 182;
            }
            Place(_rByArea, _grpPrice, 12, 24, 130, 22, 5);
            Place(_rByHour, _grpPrice, 150, 24, 110, 22, 6);
            Place(_rByPriceList, _grpPrice, 268, 24, 150, 22, 7);
            Place(_lblLegacyCalc, _grpPrice, 12, 48, 470, 18, 8);
            PlaceLabel(_lblUnitPrice, _grpPrice, 12, 70, 105);
            Place(_unitPrice, _grpPrice, 130, 70, 115, 26, 9);
            PlaceLabel(_lblOpenAmount, _grpPrice, 257, 70, 100);
            Place(_openAmount, _grpPrice, 362, 70, 120, 26, 10);
            PlaceLabel(_lblPriceList, _grpPrice, 12, 102, 105);
            Place(_priceList, _grpPrice, 130, 102, 280, 26, 11);
            PlaceLabel(_lblSwitchIp, _grpPrice, 12, 134, 115);
            Place(_switchIp, _grpPrice, 130, 134, 180, 26, 12);
            Place(_btnSwitchOn, _grpPrice, 318, 132, 60, 30, 13);
            Place(_btnSwitchOff, _grpPrice, 386, 132, 60, 30, 14);

            _unitPrice.Minimum = 0m;
            _unitPrice.Maximum = 1000000000000m;
            _unitPrice.DecimalPlaces = 2;
            _unitPrice.ThousandsSeparator = true;
            _openAmount.Minimum = 0m;
            _openAmount.Maximum = 1000000000000m;
            _openAmount.DecimalPlaces = 2;
            _openAmount.ThousandsSeparator = true;

            _btnSwitchOn.Click += delegate { Msg.Info(this, UnsupportedText); };
            _btnSwitchOff.Click += delegate { Msg.Info(this, UnsupportedText); };
            foreach (RadioButton r in new[] { _rByArea, _rByHour, _rByPriceList })
                r.CheckedChanged += delegate { if (r.Checked) { _lblLegacyCalc.Visible = false; UpdatePriceControls(); OnDirtyChanged(); } };

            foreach (Control c in new Control[] { _name, _note, _switchIp })
                ((TextBox)c).TextChanged += delegate { OnDirtyChanged(); };
            foreach (NumericUpDown n in new[] { _unitPrice, _openAmount })
                n.ValueChanged += delegate { OnDirtyChanged(); };
            _area.SelectedIndexChanged += delegate { OnDirtyChanged(); };
            _group.SelectedIndexChanged += delegate { OnDirtyChanged(); };
            _type.SelectedIndexChanged += delegate { OnDirtyChanged(); };
            _priceList.SelectedIndexChanged += delegate { OnDirtyChanged(); };
        }

        private void BuildPriceTab()
        {
            float s = Dpi;
            _priceGrid.Dock = DockStyle.Fill;
            _priceGrid.AllowUserToAddRows = false;
            _priceGrid.AllowUserToDeleteRows = false;
            _priceGrid.AllowUserToResizeRows = false;
            _priceGrid.AutoGenerateColumns = false;
            _priceGrid.MultiSelect = false;
            _priceGrid.RowHeadersVisible = false;
            _priceGrid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            _priceGrid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            _priceGrid.ColumnHeadersHeight = (int)(34 * s);
            _priceGrid.RowTemplate.Height = (int)(28 * s);
            _priceGrid.Font = new Font("Segoe UI", 10f);
            _priceGrid.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI Semibold", 10f);
            _priceGrid.Columns.Add(new DataGridViewCheckBoxColumn
            {
                Name = "colSel",
                HeaderText = "",
                Width = (int)(40 * s),
                ReadOnly = false
            });
            _priceGrid.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "colName",
                HeaderText = "Bảng giá",
                AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill,
                ReadOnly = true
            });
            _priceGrid.CurrentCellDirtyStateChanged += delegate
            {
                if (_priceGrid.IsCurrentCellDirty)
                    _priceGrid.CommitEdit(DataGridViewDataErrorContexts.Commit);
            };
            _priceGrid.CellValueChanged += delegate { OnDirtyChanged(); };
            _tabPrice.Controls.Add(_priceGrid);
        }

        // ------------------------------------------------------------------ Nạp dữ liệu

        private void LoadLookups()
        {
            _areas = _areaRepo.LoadAll();
            _groups = _formRepo.LoadAll("DNHOMHIENTHI");
            _types = _formRepo.LoadAll("DLOAIPHONG");
            _priceLists = _formRepo.LoadAll("DBANGGIA");
            var areaItems = new List<LookupItem>();
            foreach (AreaRow a in _areas)
                areaItems.Add(new LookupItem { Id = a.Id, Name = a.Name });
            _area.SetItems(areaItems);
            _group.SetItems(_groups);
            _type.SetItems(_types);
            _priceList.SetItems(_priceLists);
            BuildPriceGridRows(new List<PriceAssignment>());
        }

        private void BuildPriceGridRows(List<PriceAssignment> assigned)
        {
            var ids = new HashSet<string>(StringComparer.Ordinal);
            if (assigned != null)
            {
                foreach (PriceAssignment p in assigned)
                    if (!string.IsNullOrEmpty(p.PriceListId))
                        ids.Add(p.PriceListId);
            }
            _priceGrid.Rows.Clear();
            foreach (LookupItem item in _priceLists)
            {
                int i = _priceGrid.Rows.Add(ids.Contains(item.Id), item.Name);
                _priceGrid.Rows[i].Tag = item.Id;
            }
        }

        private void NewRecord(string presetAreaId)
        {
            _row = RoomRow.NewDefault();
            _isNew = true;
            _row.AreaId = presetAreaId;
            SetTitle("BÀN - THÊM MỚI");
            FillControls(new List<PriceAssignment>());
        }

        private void LoadRecord(string roomId)
        {
            _row = _repo.LoadRoom(roomId);
            if (_row == null)
            {
                _loadFailed = true;
                _row = RoomRow.NewDefault();
                return;
            }
            _isNew = false;
            SetTitle("BÀN - SỬA");
            FillControls(_repo.LoadPriceAssignments(roomId));
        }

        private void FillControls(List<PriceAssignment> prices)
        {
            _loading = true;
            try
            {
                _name.Text = _row.Name ?? "";
                _area.SelectId(_row.AreaId);
                _group.SelectId(_row.DisplayGroupId);
                _type.SelectId(_row.RoomTypeId);
                _note.Text = _row.Note ?? "";
                _unitPrice.Value = Clamp(_unitPrice, _row.UnitPrice);
                _openAmount.Value = Clamp(_openAmount, _row.OpenAmount);
                _priceList.SelectId(_row.PriceListId);
                _switchIp.Text = _row.SwitchIp ?? "";
                SetCalcRadios(_row.CalcHour);
                BuildPriceGridRows(prices);
                UpdatePriceControls();
            }
            finally
            {
                _loading = false;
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
        /// Chọn radio theo CACHTINHGIO. Giá trị lạ (không nằm trong ba hằng RoomCalc) thì không tick radio nào
        /// mà hiện nhãn chỉ-xem; khi lưu sẽ giữ nguyên giá trị cũ trừ khi người dùng tick một radio khác.
        /// </summary>
        private void SetCalcRadios(int value)
        {
            string key = RoomRules.CalcModeKey(value);
            _rByArea.Checked = key == "area";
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
            if (_rByHour.Checked)
                return RoomCalc.ByHour;
            if (_rByPriceList.Checked)
                return RoomCalc.ByPriceList;
            if (_rByArea.Checked)
                return RoomCalc.ByArea;
            // Không tick radio nào (giá trị lạ, hoặc nhóm giá đang ẩn vì CoTienGio = 0): giữ nguyên.
            return _row == null ? RoomCalc.ByArea : _row.CalcHour;
        }

        // ------------------------------------------------------------------ Cấu hình + quyền (3.10/mục 4)

        private void ApplyConfigAndPermissions()
        {
            bool ro = _readOnly;
            bool priceOn = SystemConfig.CoTienGio;
            _grpPrice.Visible = priceOn;
            bool ipOn = priceOn && SystemConfig.CoSuDungCongTacDienTu && AppSession.Current != null && AppSession.Current.IsAdmin;
            _lblSwitchIp.Visible = ipOn;
            _switchIp.Visible = ipOn;
            _btnSwitchOn.Visible = ipOn;
            _btnSwitchOff.Visible = ipOn;
            UpdatePriceControls();

            if (ro)
            {
                foreach (Control c in new Control[] { _name, _area, _group, _type, _note, _unitPrice, _openAmount, _priceList, _switchIp })
                    c.Enabled = false;
                foreach (RadioButton r in new[] { _rByArea, _rByHour, _rByPriceList })
                    r.Enabled = false;
                _btnSwitchOn.Enabled = false;
                _btnSwitchOff.Enabled = false;
                _priceGrid.ReadOnly = true;
                SubtitleText = ShortcutsHint + " (chỉ xem — không có quyền sửa)";
            }
        }

        /// <summary>
        /// Ô giá chỉ hiện khi radio tương ứng được chọn (1.2: Bảng giá ẩn khi không chọn theo bảng giá,
        /// Đơn giá chỉ khi chọn theo giờ). Giá trị trong ô ẩn vẫn giữ nguyên khi lưu (không xóa).
        /// </summary>
        private void UpdatePriceControls()
        {
            _unitPrice.Visible = _rByHour.Checked;
            _lblUnitPrice.Visible = _rByHour.Checked;
            _priceList.Visible = _rByPriceList.Checked;
            _lblPriceList.Visible = _rByPriceList.Checked;
        }

        // ------------------------------------------------------------------ Trạng thái bẩn

        private void OnDirtyChanged()
        {
            if (_loading)
                return;
            UpdateSaveButtons();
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
            get { return _original == null || Snapshot() != _original; }
        }

        private string Snapshot()
        {
            var sb = new StringBuilder();
            sb.Append(_name.Text).Append('|');
            sb.Append(_area.SelectedId).Append('|');
            sb.Append(_group.SelectedId).Append('|');
            sb.Append(_type.SelectedId).Append('|');
            sb.Append(_note.Text).Append('|');
            sb.Append(SelectedCalcValue()).Append('|');
            sb.Append(_unitPrice.Value).Append('|');
            sb.Append(_openAmount.Value).Append('|');
            sb.Append(_priceList.SelectedId).Append('|');
            sb.Append(_switchIp.Text).Append('|');
            foreach (DataGridViewRow r in _priceGrid.Rows)
            {
                if (r.Cells["colSel"].Value is bool && (bool)r.Cells["colSel"].Value)
                    sb.Append(r.Tag).Append(';');
            }
            return sb.ToString();
        }
    }
}
