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
    /// <summary>Dựng giao diện của dialog khu vực.</summary>
    internal sealed partial class AreaEditDialog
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

        private void Place(Control c, Control parent, int x, int y, int w, int h)
        {
            float s = Dpi;
            c.SetBounds((int)(x * s), (int)(y * s), (int)(w * s), (int)(h * s));
            parent.Controls.Add(c);
        }

        private void PlaceLabel(Label l, Control parent, int x, int y, int w)
        {
            l.TextAlign = ContentAlignment.MiddleLeft;
            l.TabStop = false;
            Place(l, parent, x, y, w, 26);
        }

        private void BuildMainTab()
        {
            _lblName.Font = new Font("Segoe UI", 10f, FontStyle.Bold);
            var form = new FieldLayout(_tabMain, Dpi, ContentWidth96 - 76,
                _lblName, _lblImage, _lblIcon, _lblShowTab, _lblPriceLevel, _lblWarehouse, _lblTemplate, _lblNote);

            form.Row(_lblName, _name);
            form.Pair(_lblImage, _image, _lblIcon, _icon);
            // Ô xem trước biểu tượng đứng riêng bên phải hai hàng đầu.
            form.Place(_picIcon, ContentWidth96 - 66, 12, 54, 54);
            _rTabTop.AutoSize = true;
            _rTabBottom.AutoSize = true;
            form.Options(_lblShowTab, _rTabTop, _rTabBottom);
            form.Row(_lblPriceLevel, _priceLevel);
            form.Row(_lblWarehouse, _warehouse);
            form.Row(_lblTemplate, _template);
            form.Row(_lblNote, _note);
            _mainHeight96 = form.Bottom96;

            // Nhóm giá theo giờ (chỉ hiện khi CoTienGio — xem ApplyConfigAndPermissions).
            if (SystemConfig.CoTienGio)
            {
                form.Place(_grpPrice, 12, form.Bottom96, ContentWidth96 - 24, 168);
                _mainHeight96 = form.Bottom96 + 180;
            }
            Place(_rByHour, _grpPrice, 12, 24, 110, 22);
            Place(_rByPriceList, _grpPrice, 130, 24, 150, 22);
            Place(_lblLegacyCalc, _grpPrice, 12, 48, 550, 18);
            PlaceLabel(_lblUnitPrice, _grpPrice, 12, 70, 100);
            Place(_unitPrice, _grpPrice, 118, 70, 120, 26);
            PlaceLabel(_lblOpenAmount, _grpPrice, 260, 70, 100);
            Place(_openAmount, _grpPrice, 366, 70, 120, 26);
            PlaceLabel(_lblPriceList, _grpPrice, 12, 100, 100);
            Place(_priceList, _grpPrice, 118, 100, 280, 26);
            PlaceLabel(_lblHourlyPrice, _grpPrice, 12, 132, 100);
            Place(_hourlyPrice, _grpPrice, 118, 132, 140, 26);
            PlaceLabel(_lblFromHour, _grpPrice, 268, 132, 55);
            Place(_fromHour, _grpPrice, 325, 132, 90, 26);
            PlaceLabel(_lblToHour, _grpPrice, 421, 132, 65);
            Place(_toHour, _grpPrice, 486, 132, 80, 26);
            // Thứ tự Tab = thứ tự đặt trên màn.
            int tab = 0;
            foreach (Control c in new Control[] { _name, _image, _icon, _rTabTop, _rTabBottom, _priceLevel, _warehouse, _template, _note })
                c.TabIndex = tab++;
            _grpPrice.TabIndex = tab;
            tab = 0;
            foreach (Control c in new Control[] { _rByHour, _rByPriceList, _unitPrice, _openAmount, _priceList, _hourlyPrice, _fromHour, _toHour })
                c.TabIndex = tab++;

            _unitPrice.Minimum = 0m;
            _unitPrice.Maximum = 1000000000000m;
            _unitPrice.DecimalPlaces = 2;
            _unitPrice.ThousandsSeparator = true;
            _openAmount.Minimum = 0m;
            _openAmount.Maximum = 1000000000000m;
            _openAmount.DecimalPlaces = 2;
            _openAmount.ThousandsSeparator = true;
            _fromHour.Format = DateTimePickerFormat.Time;
            _fromHour.ShowUpDown = true;
            _fromHour.ShowCheckBox = true;
            _toHour.Format = DateTimePickerFormat.Time;
            _toHour.ShowUpDown = true;
            _toHour.ShowCheckBox = true;

            _icon.SelectedIndexChanged += delegate { UpdateIconPreview(); OnDirtyChanged(); };
            foreach (RadioButton r in new[] { _rByHour, _rByPriceList })
                r.CheckedChanged += delegate { if (r.Checked) { _lblLegacyCalc.Visible = false; UpdatePriceControls(); OnDirtyChanged(); } };

            foreach (Control c in new Control[] { _name, _note })
                ((TextBox)c).TextChanged += delegate { OnDirtyChanged(); };
            foreach (NumericUpDown n in new[] { _unitPrice, _openAmount })
                n.ValueChanged += delegate { OnDirtyChanged(); };
            _image.SelectedIndexChanged += delegate { OnDirtyChanged(); };
            _rTabTop.CheckedChanged += delegate { OnDirtyChanged(); };
            _rTabBottom.CheckedChanged += delegate { OnDirtyChanged(); };
            _priceLevel.SelectedIndexChanged += delegate { OnDirtyChanged(); };
            _warehouse.SelectedIndexChanged += delegate { OnDirtyChanged(); };
            _template.SelectedIndexChanged += delegate { OnDirtyChanged(); };
            _priceList.SelectedIndexChanged += delegate { OnDirtyChanged(); };
            _hourlyPrice.SelectedIndexChanged += delegate { OnDirtyChanged(); };
            _fromHour.ValueChanged += delegate { OnDirtyChanged(); };
            _toHour.ValueChanged += delegate { OnDirtyChanged(); };
        }

        private void BuildDefaultsTab()
        {
            float s = Dpi;
            var bar = new Panel { Dock = DockStyle.Top, Height = (int)(30 * s) };
            _btnAddLine.Height = (int)(26 * s);
            _btnAddLine.Width = (int)(120 * s);
            _btnAddLine.SetBounds(0, (int)(2 * s), _btnAddLine.Width, _btnAddLine.Height);
            _btnDelLine.Height = (int)(26 * s);
            _btnDelLine.Width = (int)(110 * s);
            _btnDelLine.SetBounds(_btnAddLine.Right + (int)(6 * s), (int)(2 * s), _btnDelLine.Width, _btnDelLine.Height);
            bar.Controls.Add(_btnAddLine);
            bar.Controls.Add(_btnDelLine);
            _btnAddLine.Click += delegate { AddDefaultLine(); };
            _btnDelLine.Click += delegate { DeleteDefaultLine(); };

            _defaultsGrid.Dock = DockStyle.Fill;
            _defaultsGrid.AllowUserToAddRows = false;
            _defaultsGrid.AllowUserToDeleteRows = false;
            _defaultsGrid.AllowUserToResizeRows = false;
            _defaultsGrid.AutoGenerateColumns = false;
            _defaultsGrid.MultiSelect = false;
            _defaultsGrid.RowHeadersVisible = false;
            _defaultsGrid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            _defaultsGrid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            _defaultsGrid.ColumnHeadersHeight = (int)(34 * s);
            _defaultsGrid.RowTemplate.Height = (int)(28 * s);
            _defaultsGrid.Font = new Font("Segoe UI", 10f);
            _defaultsGrid.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI Semibold", 10f);
            var colProduct = new DataGridViewComboBoxColumn
            {
                Name = "colProduct",
                HeaderText = "Mặt hàng",
                AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill,
                DisplayMember = "Name",
                ValueMember = "Id",
                FlatStyle = FlatStyle.Flat
            };
            _defaultsGrid.Columns.Add(colProduct);
            var colQty = new DataGridViewTextBoxColumn
            {
                Name = "colQty",
                HeaderText = "Số lượng",
                Width = (int)(120 * s)
            };
            NumericEditGridCell.ConfigureColumn(colQty, 2);
            _defaultsGrid.Columns.Add(colQty);
            _defaultsGrid.CellParsing += delegate(object sender, DataGridViewCellParsingEventArgs e) { NumericEditGridCell.ParseCell(_defaultsGrid, e, 0m); };
            _defaultsGrid.CellValueChanged += delegate { OnDirtyChanged(); };
            _defaultsGrid.CellEndEdit += delegate { OnDirtyChanged(); };
            _defaultsGrid.CurrentCellDirtyStateChanged += delegate { NumericEditGridCell.HandleDirtyStateChanged(_defaultsGrid, OnDirtyChanged); };
            _defaultsGrid.DataError += delegate(object sender, DataGridViewDataErrorEventArgs e)
            {
                DefaultsDataErrorCountForTest++;
                DefaultsDataErrorDetailForTest = NumericEditGridCell.AppendDataErrorDetail(DefaultsDataErrorDetailForTest, _defaultsGrid, e);
                e.ThrowException = false;
            };

            _tabDefaults.Controls.Add(_defaultsGrid);
            _tabDefaults.Controls.Add(bar);
        }

        private void BuildPriceTab()
        {
            BuildCheckGrid(_priceGrid, "Bảng giá");
            _tabPrice.Controls.Add(_priceGrid);
        }

        private void BuildAccessTab()
        {
            BuildCheckGrid(_accessGrid, "Người dùng");
            _tabAccess.Controls.Add(_accessGrid);
        }

        private void BuildCheckGrid(DataGridView grid, string nameHeader)
        {
            float s = Dpi;
            grid.Dock = DockStyle.Fill;
            grid.AllowUserToAddRows = false;
            grid.AllowUserToDeleteRows = false;
            grid.AllowUserToResizeRows = false;
            grid.AutoGenerateColumns = false;
            grid.MultiSelect = false;
            grid.RowHeadersVisible = false;
            grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            grid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            grid.ColumnHeadersHeight = (int)(34 * s);
            grid.RowTemplate.Height = (int)(28 * s);
            grid.Font = new Font("Segoe UI", 10f);
            grid.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI Semibold", 10f);
            grid.Columns.Add(new DataGridViewCheckBoxColumn
            {
                Name = "colSel",
                HeaderText = "",
                Width = (int)(40 * s),
                ReadOnly = false
            });
            grid.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "colName",
                HeaderText = nameHeader,
                AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill,
                ReadOnly = true
            });
            grid.CurrentCellDirtyStateChanged += delegate
            {
                if (grid.IsCurrentCellDirty)
                    grid.CommitEdit(DataGridViewDataErrorContexts.Commit);
            };
            grid.CellValueChanged += delegate { OnDirtyChanged(); };
        }
    }
}
