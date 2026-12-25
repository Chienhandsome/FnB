using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services.MilkTea;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Controls;
using Kazuko_FnB.UI.Dialogs;

namespace Kazuko_FnB.UI.MilkTea
{
    /// <summary>Hộp phụ "Danh sách topping" (docs/specs/kivaro-tra-sua/giao-dien.md §4).</summary>
    internal sealed class MilkTeaToppingsDialog : ThemedDialog
    {
        private readonly UserSession _session;
        private readonly MilkTeaService _service;
        private readonly bool _canEdit;
        private readonly Font _bodyFont;
        private readonly List<MilkTeaTopping> _rows = new List<MilkTeaTopping>();

        private readonly DataGridView _grid = new DataGridView { Dock = DockStyle.Fill };
        private readonly FlowLayoutPanel _bar = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false
        };
        private readonly FlatButton _btnSave;
        private readonly FlatButton _btnClose;

        public MilkTeaToppingsDialog(UserSession session)
            : base("DANH SÁCH TOPPING", "Chọn các mặt hàng làm topping và số phần tối đa mỗi ly", 640, 460)
        {
            if (session == null)
                throw new ArgumentNullException("session");
            _session = session;
            _service = new MilkTeaService(session.DatabasePath);
            _canEdit = MilkTeaService.CanEdit(session);
            _bodyFont = AppFonts.Body(ThemeManager.BodyFontSize);

            AllowResize = true;
            _btnClose = AddButton("Đóng", null, delegate { DialogResult = DialogResult.Cancel; Close(); });
            _btnSave = AddButton("Lưu", "primary", delegate { DoSave(); });
            _btnSave.Enabled = _canEdit;
            CancelButton = _btnClose;
            AcceptButton = _btnSave;

            BuildLayout();
            LoadData();
            ApplyDialogTheme();
        }

        private void BuildLayout()
        {
            float s = Dpi;
            _bar.Height = (int)Math.Round(42 * s);
            _bar.Padding = new Padding(0, (int)Math.Round(6 * s), 0, (int)Math.Round(2 * s));

            FlatButton btnAdd = MakeActionButton("Thêm topping", "add", s, delegate { AddTopping(); });
            FlatButton btnDel = MakeActionButton("Xóa", "danger", s, delegate { DeleteSelected(); });
            FlatButton btnUp = MakeActionButton("Lên", null, s, delegate { MoveSelected(-1); });
            FlatButton btnDown = MakeActionButton("Xuống", null, s, delegate { MoveSelected(1); });
            btnAdd.Enabled = _canEdit;
            btnDel.Enabled = _canEdit;
            btnUp.Enabled = _canEdit;
            btnDown.Enabled = _canEdit;
            _bar.Controls.AddRange(new Control[] { btnAdd, btnDel, btnUp, btnDown });

            _grid.AllowUserToAddRows = false;
            _grid.AllowUserToDeleteRows = false;
            _grid.AllowUserToResizeRows = false;
            _grid.MultiSelect = false;
            _grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            _grid.RowHeadersVisible = false;
            _grid.AutoGenerateColumns = false;
            _grid.ReadOnly = !_canEdit;
            _grid.Font = _bodyFont;
            _grid.RowTemplate.Height = Math.Max((int)Math.Round(30 * s), 28);
            _grid.ColumnHeadersHeight = (int)Math.Round(32 * s);
            _grid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            _grid.DataError += delegate (object sender, DataGridViewDataErrorEventArgs e) { e.ThrowException = false; };
            _grid.CellEndEdit += HandleMaxPerCupEdit;

            _grid.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "colName",
                HeaderText = "Tên topping",
                ReadOnly = true,
                AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill,
                SortMode = DataGridViewColumnSortMode.NotSortable
            });
            var colPrice = new DataGridViewTextBoxColumn
            {
                Name = "colPrice",
                HeaderText = "Giá bán",
                ReadOnly = true,
                Width = (int)Math.Round(95 * s),
                SortMode = DataGridViewColumnSortMode.NotSortable
            };
            colPrice.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            _grid.Columns.Add(colPrice);

            var colMax = new DataGridViewTextBoxColumn
            {
                Name = "colMax",
                HeaderText = "Tối đa / ly",
                ReadOnly = !_canEdit,
                Width = (int)Math.Round(90 * s),
                SortMode = DataGridViewColumnSortMode.NotSortable
            };
            colMax.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            _grid.Columns.Add(colMax);

            var colStatus = new DataGridViewTextBoxColumn
            {
                Name = "colStatus",
                HeaderText = "Trạng thái",
                ReadOnly = true,
                Width = (int)Math.Round(96 * s),
                SortMode = DataGridViewColumnSortMode.NotSortable
            };
            colStatus.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
            _grid.Columns.Add(colStatus);

            Body.Controls.Add(_grid);
            Body.Controls.Add(_bar);
            _grid.BringToFront();
        }

        private FlatButton MakeActionButton(string text, string tag, float s, EventHandler onClick)
        {
            int w = Math.Max((int)Math.Round(70 * s), TextRenderer.MeasureText(text, _bodyFont).Width + (int)Math.Round(24 * s));
            var btn = new FlatButton
            {
                Text = text,
                Tag = tag,
                Size = new Size(w, (int)Math.Round(32 * s)),
                Margin = new Padding(0, 0, (int)Math.Round(6 * s), 0),
                Radius = (int)Math.Round(6 * s)
            };
            btn.Click += onClick;
            return btn;
        }

        private void LoadData()
        {
            _rows.Clear();
            List<MilkTeaTopping> loaded = _service.LoadToppings(forSale: false);
            _rows.AddRange(loaded);
            RefreshGrid(0);
        }

        private void RefreshGrid(int selectIndex)
        {
            _grid.Rows.Clear();
            ThemeTokens t = ThemeManager.Current;
            for (int i = 0; i < _rows.Count; i++)
            {
                MilkTeaTopping top = _rows[i];
                string status = !top.IsAvailable ? "Ngừng bán" : (top.IsOutOfStock ? "Hết" : "Đang bán");
                string name = string.IsNullOrWhiteSpace(top.ProductName) ? top.ProductId : top.ProductName;
                int idx = _grid.Rows.Add(
                    name,
                    top.Price.ToString("#,##0", AppCulture.Vi),
                    top.MaxPerCup.ToString(CultureInfo.InvariantCulture),
                    status);
                _grid.Rows[idx].Tag = top;
                if (!top.IsAvailable)
                    _grid.Rows[idx].DefaultCellStyle.ForeColor = t.TextMuted;
                else if (top.IsOutOfStock)
                    _grid.Rows[idx].Cells["colStatus"].Style.ForeColor = t.Warning;
            }
            if (_grid.Rows.Count > 0)
            {
                int safe = Math.Max(0, Math.Min(selectIndex, _grid.Rows.Count - 1));
                _grid.ClearSelection();
                _grid.Rows[safe].Selected = true;
                _grid.CurrentCell = _grid.Rows[safe].Cells[0];
            }
        }

        private void AddTopping()
        {
            if (!_canEdit)
                return;
            List<MilkTeaItemLookup> mainItems = _service.LoadSelectableMainItems();
            var exclude = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < _rows.Count; i++)
                exclude.Add(_rows[i].ProductId);

            // Loại cả các mặt hàng đang là size của món gốc để tránh chọn nhầm.
            List<MilkTeaProduct> products = _service.LoadProducts(forSale: false);
            for (int i = 0; i < products.Count; i++)
            {
                for (int j = 0; j < products[i].Sizes.Count; j++)
                    exclude.Add(products[i].Sizes[j].ProductId);
            }

            using (var picker = new MilkTeaItemPickerDialog("CHỌN MẶT HÀNG TOPPING", mainItems, exclude))
            {
                if (picker.ShowDialog(this) != DialogResult.OK || picker.SelectedItem == null)
                    return;
                MilkTeaItemLookup picked = picker.SelectedItem;
                _rows.Add(new MilkTeaTopping
                {
                    ProductId = picked.ProductId,
                    ProductCode = picked.Code,
                    ProductName = picked.Name,
                    Price = picked.SellPrice,
                    ProductStatus = picked.Status,
                    ProductExists = true,
                    IsAvailable = true,
                    IsOutOfStock = picked.IsOutOfStock,
                    MaxPerCup = MilkTeaConstants.DefaultMaxToppingPerCup,
                    SortOrder = _rows.Count + 1
                });
                RefreshGrid(_rows.Count - 1);
            }
        }

        private void DeleteSelected()
        {
            if (!_canEdit || _grid.CurrentRow == null)
                return;
            int idx = _grid.CurrentRow.Index;
            if (idx < 0 || idx >= _rows.Count)
                return;
            _rows.RemoveAt(idx);
            RefreshGrid(Math.Min(idx, _rows.Count - 1));
        }

        private void MoveSelected(int delta)
        {
            if (!_canEdit || _grid.CurrentRow == null)
                return;
            int idx = _grid.CurrentRow.Index;
            int target = idx + (delta < 0 ? -1 : 1);
            if (idx < 0 || target < 0 || target >= _rows.Count)
                return;
            MilkTeaTopping tmp = _rows[idx];
            _rows[idx] = _rows[target];
            _rows[target] = tmp;
            RefreshGrid(target);
        }

        private void HandleMaxPerCupEdit(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0 || e.RowIndex >= _rows.Count || e.ColumnIndex != 2)
                return;
            string raw = Convert.ToString(_grid.Rows[e.RowIndex].Cells[2].Value ?? "").Trim();
            int parsed;
            if (!int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out parsed) || parsed <= 0)
            {
                parsed = _rows[e.RowIndex].MaxPerCup > 0 ? _rows[e.RowIndex].MaxPerCup : MilkTeaConstants.DefaultMaxToppingPerCup;
                _grid.Rows[e.RowIndex].Cells[2].Value = parsed.ToString(CultureInfo.InvariantCulture);
            }
            else
            {
                _rows[e.RowIndex].MaxPerCup = parsed;
            }
        }

        private void DoSave()
        {
            if (!_canEdit)
                return;
            _grid.EndEdit();
            string err;
            try
            {
                if (!_service.SaveToppings(_rows, out err, _session))
                {
                    Msg.Warning(this, err ?? "Không lưu được danh sách topping.");
                    return;
                }
            }
            catch (Exception ex)
            {
                Msg.Error(this, "Không lưu được danh sách topping: " + UserError.Text(ex));
                return;
            }

            RaiseSaved();
            DialogResult = DialogResult.OK;
            Close();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
                _bodyFont.Dispose();
            base.Dispose(disposing);
        }
    }
}
