using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Controls;

namespace Kazuko_FnB.UI.MilkTea
{
    /// <summary>Phần dựng vùng Topping và xử lý lưới Size / Topping cho <see cref="MilkTeaConfigDialog"/>.</summary>
    internal sealed partial class MilkTeaConfigDialog
    {
        private void BuildToppingSection(float s)
        {
            var top = new Panel { Dock = DockStyle.Top, Height = (int)Math.Round(34 * s) };
            var lbl = new Label
            {
                Text = "Topping được dùng",
                Dock = DockStyle.Left,
                Width = (int)Math.Round(146 * s),
                Font = _boldFont,
                TextAlign = ContentAlignment.MiddleLeft,
                UseMnemonic = false
            };
            var bar = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                Padding = new Padding(0, (int)Math.Round(2 * s), 0, 0)
            };
            _btnTopAll = MakeSmallButton("Chọn hết", null, s, delegate { CheckAllToppings(true); });
            _btnTopNone = MakeSmallButton("Bỏ chọn", null, s, delegate { CheckAllToppings(false); });
            bar.Controls.AddRange(new Control[] { _btnTopAll, _btnTopNone });
            top.Controls.Add(bar);
            top.Controls.Add(lbl);
            bar.BringToFront();

            ConfigureBaseGrid(_gridToppings, s, readOnly: false);
            _gridToppings.CurrentCellDirtyStateChanged += delegate
            {
                if (_gridToppings.IsCurrentCellDirty && _gridToppings.CurrentCell is DataGridViewCheckBoxCell)
                    _gridToppings.CommitEdit(DataGridViewDataErrorContexts.Commit);
            };
            _gridToppings.Columns.Add(new DataGridViewCheckBoxColumn
            {
                Name = "colTopUse",
                HeaderText = "Dùng",
                Width = (int)Math.Round(54 * s),
                SortMode = DataGridViewColumnSortMode.NotSortable
            });
            _gridToppings.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "colTopName",
                HeaderText = "Tên topping",
                ReadOnly = true,
                AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill,
                SortMode = DataGridViewColumnSortMode.NotSortable
            });
            var colPrice = new DataGridViewTextBoxColumn
            {
                Name = "colTopPrice",
                HeaderText = "Giá bán",
                ReadOnly = true,
                Width = (int)Math.Round(86 * s),
                SortMode = DataGridViewColumnSortMode.NotSortable
            };
            colPrice.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            _gridToppings.Columns.Add(colPrice);
            var colMax = new DataGridViewTextBoxColumn
            {
                Name = "colTopMax",
                HeaderText = "Tối đa / ly",
                ReadOnly = true,
                Width = (int)Math.Round(82 * s),
                SortMode = DataGridViewColumnSortMode.NotSortable
            };
            colMax.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            _gridToppings.Columns.Add(colMax);

            _rightSplit.Panel2.Controls.Add(_gridToppings);
            _rightSplit.Panel2.Controls.Add(top);
            _gridToppings.BringToFront();
        }

        private void RefreshSizesGrid(int selectIndex)
        {
            _bindingUi = true;
            try
            {
                _gridSizes.Rows.Clear();
                ThemeTokens t = ThemeManager.Current;
                bool anyMissingRecipe = false;

                for (int i = 0; i < _editSizes.Count; i++)
                {
                    MilkTeaSize sz = _editSizes[i];
                    if (!sz.HasRecipe)
                        anyMissingRecipe = true;
                    string itemLabel = string.IsNullOrWhiteSpace(sz.ProductName) ? sz.ProductId : sz.ProductName;
                    if (!sz.IsAvailable)
                        itemLabel += " (Ngừng bán)";
                    else if (sz.IsOutOfStock)
                        itemLabel += " (Hết)";

                    int idx = _gridSizes.Rows.Add(
                        sz.SizeName ?? "",
                        itemLabel,
                        sz.Price.ToString("#,##0", AppCulture.Vi),
                        sz.IsDefault,
                        sz.HasRecipe ? "Có" : "Chưa có");
                    _gridSizes.Rows[idx].Tag = sz;
                    if (!sz.HasRecipe)
                        _gridSizes.Rows[idx].Cells["colSizeRecipe"].Style.ForeColor = t.Warning;
                    if (!sz.IsAvailable)
                        _gridSizes.Rows[idx].DefaultCellStyle.ForeColor = t.TextMuted;
                }

                _lblRecipeWarn.Visible = anyMissingRecipe;
                if (_gridSizes.Rows.Count > 0 && selectIndex >= 0)
                {
                    int safe = Math.Max(0, Math.Min(selectIndex, _gridSizes.Rows.Count - 1));
                    _gridSizes.ClearSelection();
                    _gridSizes.Rows[safe].Selected = true;
                    _gridSizes.CurrentCell = _gridSizes.Rows[safe].Cells[0];
                }
            }
            finally
            {
                _bindingUi = false;
            }
        }

        private void RefreshToppingsGrid(IList<string> selectedToppingIds)
        {
            var selected = new HashSet<string>(StringComparer.Ordinal);
            if (selectedToppingIds != null)
            {
                for (int i = 0; i < selectedToppingIds.Count; i++)
                    selected.Add(selectedToppingIds[i]);
            }

            _gridToppings.Rows.Clear();
            ThemeTokens t = ThemeManager.Current;
            for (int i = 0; i < _allToppings.Count; i++)
            {
                MilkTeaTopping top = _allToppings[i];
                string name = string.IsNullOrWhiteSpace(top.ProductName) ? top.ProductId : top.ProductName;
                if (!top.IsAvailable)
                    name += " (Ngừng bán)";
                else if (top.IsOutOfStock)
                    name += " (Hết)";

                int idx = _gridToppings.Rows.Add(
                    selected.Contains(top.ProductId),
                    name,
                    top.Price.ToString("#,##0", AppCulture.Vi),
                    top.MaxPerCup.ToString(CultureInfo.InvariantCulture));
                _gridToppings.Rows[idx].Tag = top;
                if (!top.IsAvailable)
                    _gridToppings.Rows[idx].DefaultCellStyle.ForeColor = t.TextMuted;
            }
        }

        private void OnSizeGridValueChanged(object sender, DataGridViewCellEventArgs e)
        {
            if (_bindingUi || e.RowIndex < 0 || e.RowIndex >= _editSizes.Count)
                return;
            if (e.ColumnIndex == 0)
            {
                _editSizes[e.RowIndex].SizeName = Convert.ToString(_gridSizes.Rows[e.RowIndex].Cells[0].Value ?? "").Trim();
            }
            else if (e.ColumnIndex == 3)
            {
                bool isDef = Convert.ToBoolean(_gridSizes.Rows[e.RowIndex].Cells[3].Value ?? false);
                _editSizes[e.RowIndex].IsDefault = isDef;
                if (isDef)
                {
                    _bindingUi = true;
                    try
                    {
                        for (int i = 0; i < _editSizes.Count; i++)
                        {
                            if (i != e.RowIndex)
                            {
                                _editSizes[i].IsDefault = false;
                                _gridSizes.Rows[i].Cells[3].Value = false;
                            }
                        }
                    }
                    finally
                    {
                        _bindingUi = false;
                    }
                }
            }
        }

        private void AddSizeRow()
        {
            if (!CanEditCurrentForm())
                return;
            List<MilkTeaItemLookup> items = _service.LoadSelectableMainItems();
            var excluded = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < _editSizes.Count; i++)
                excluded.Add(_editSizes[i].ProductId);
            for (int i = 0; i < _allToppings.Count; i++)
                excluded.Add(_allToppings[i].ProductId);
            for (int i = 0; i < _products.Count; i++)
            {
                if (!string.IsNullOrEmpty(_editingProductId) && string.Equals(_products[i].Id, _editingProductId, StringComparison.Ordinal))
                    continue;
                for (int j = 0; j < _products[i].Sizes.Count; j++)
                    excluded.Add(_products[i].Sizes[j].ProductId);
            }

            using (var picker = new MilkTeaItemPickerDialog("CHỌN MẶT HÀNG CHO SIZE", items, excluded))
            {
                if (picker.ShowDialog(this) != DialogResult.OK || picker.SelectedItem == null)
                    return;
                MilkTeaItemLookup picked = picker.SelectedItem;
                _editSizes.Add(new MilkTeaSize
                {
                    ProductId = picked.ProductId,
                    ProductCode = picked.Code,
                    ProductName = picked.Name,
                    SizeName = SuggestSizeName(_editSizes.Count),
                    Price = picked.SellPrice,
                    ProductStatus = picked.Status,
                    ProductExists = true,
                    IsAvailable = true,
                    IsOutOfStock = picked.IsOutOfStock,
                    HasRecipe = picked.HasRecipe,
                    IsDefault = _editSizes.Count == 0,
                    SortOrder = _editSizes.Count + 1
                });
                RefreshSizesGrid(_editSizes.Count - 1);
            }
        }

        private static string SuggestSizeName(int existingCount)
        {
            if (existingCount == 0) return "M";
            if (existingCount == 1) return "L";
            if (existingCount == 2) return "XL";
            return "Size " + (existingCount + 1).ToString(CultureInfo.InvariantCulture);
        }

        private void DeleteSelectedSize()
        {
            if (!CanEditCurrentForm() || _gridSizes.CurrentRow == null)
                return;
            int idx = _gridSizes.CurrentRow.Index;
            if (idx < 0 || idx >= _editSizes.Count)
                return;
            _editSizes.RemoveAt(idx);
            if (_editSizes.Count > 0 && !_editSizes.Exists(x => x.IsDefault))
                _editSizes[0].IsDefault = true;
            RefreshSizesGrid(Math.Min(idx, _editSizes.Count - 1));
        }

        private void MoveSelectedSize(int delta)
        {
            if (!CanEditCurrentForm() || _gridSizes.CurrentRow == null)
                return;
            int idx = _gridSizes.CurrentRow.Index;
            int target = idx + (delta < 0 ? -1 : 1);
            if (idx < 0 || target < 0 || target >= _editSizes.Count)
                return;
            MilkTeaSize tmp = _editSizes[idx];
            _editSizes[idx] = _editSizes[target];
            _editSizes[target] = tmp;
            RefreshSizesGrid(target);
        }

        private void CheckAllToppings(bool check)
        {
            if (!CanEditCurrentForm())
                return;
            for (int i = 0; i < _gridToppings.Rows.Count; i++)
                _gridToppings.Rows[i].Cells[0].Value = check;
        }

        private List<string> CollectSelectedToppingIds()
        {
            var list = new List<string>();
            for (int i = 0; i < _gridToppings.Rows.Count; i++)
            {
                if (!Convert.ToBoolean(_gridToppings.Rows[i].Cells[0].Value ?? false))
                    continue;
                var top = _gridToppings.Rows[i].Tag as MilkTeaTopping;
                if (top != null && !string.IsNullOrEmpty(top.ProductId))
                    list.Add(top.ProductId);
            }
            return list;
        }
    }
}
