using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Theme;

namespace Kazuko_FnB.UI.MilkTea
{
    /// <summary>Phần nạp dữ liệu và xử lý thao tác cho <see cref="MilkTeaConfigDialog"/>.</summary>
    internal sealed partial class MilkTeaConfigDialog
    {
        private void ReloadAll(string selectProductId)
        {
            _bindingUi = true;
            try
            {
                _products = _service.LoadProducts(forSale: false);
                _allToppings = _service.LoadToppings(forSale: false);

                _gridProducts.Rows.Clear();
                int targetRow = -1;
                ThemeTokens t = ThemeManager.Current;
                for (int i = 0; i < _products.Count; i++)
                {
                    MilkTeaProduct p = _products[i];
                    int idx = _gridProducts.Rows.Add(p.Name, p.Sizes.Count.ToString(CultureInfo.InvariantCulture));
                    _gridProducts.Rows[idx].Tag = p;
                    if (!p.IsActive)
                        _gridProducts.Rows[idx].DefaultCellStyle.ForeColor = t.TextMuted;
                    if (!string.IsNullOrEmpty(selectProductId) && string.Equals(p.Id, selectProductId, StringComparison.Ordinal))
                        targetRow = idx;
                }

                if (targetRow >= 0)
                    SelectProductRow(targetRow);
                else if (_gridProducts.Rows.Count > 0)
                    SelectProductRow(0);
            }
            catch (Exception ex)
            {
                Msg.Error(this, "Không đọc được dữ liệu món trà sữa: " + UserError.Text(ex));
            }
            finally
            {
                _bindingUi = false;
            }

            if (_gridProducts.Rows.Count > 0)
                BindSelectedProduct();
            else
                StartNewProduct();
        }

        private void SelectProductRow(int index)
        {
            if (index < 0 || index >= _gridProducts.Rows.Count)
                return;
            _gridProducts.ClearSelection();
            _gridProducts.Rows[index].Selected = true;
            _gridProducts.CurrentCell = _gridProducts.Rows[index].Cells[0];
        }

        private MilkTeaProduct CurrentSelectedProduct()
        {
            if (_gridProducts.CurrentRow == null)
                return null;
            return _gridProducts.CurrentRow.Tag as MilkTeaProduct;
        }

        private void BindSelectedProduct()
        {
            MilkTeaProduct p = CurrentSelectedProduct();
            if (p == null)
            {
                StartNewProduct();
                return;
            }
            _bindingUi = true;
            try
            {
                _isNewDraft = false;
                _editingProductId = p.Id;
                _txtName.Text = p.Name ?? "";
                _chkActive.Checked = p.IsActive;
                _chkSugar.Checked = p.UsesSugar;
                _chkIce.Checked = p.UsesIce;

                _editSizes = new List<MilkTeaSize>(p.Sizes.Count);
                for (int i = 0; i < p.Sizes.Count; i++)
                {
                    MilkTeaSize s = p.Sizes[i];
                    _editSizes.Add(new MilkTeaSize
                    {
                        Id = s.Id,
                        MilkTeaProductId = s.MilkTeaProductId,
                        ProductId = s.ProductId,
                        SizeName = s.SizeName,
                        SortOrder = s.SortOrder,
                        IsDefault = s.IsDefault,
                        ProductCode = s.ProductCode,
                        ProductName = s.ProductName,
                        Price = s.Price,
                        ProductStatus = s.ProductStatus,
                        ProductExists = s.ProductExists,
                        IsAvailable = s.IsAvailable,
                        IsOutOfStock = s.IsOutOfStock,
                        HasRecipe = s.HasRecipe
                    });
                }
                RefreshSizesGrid(0);
                RefreshToppingsGrid(p.ToppingProductIds);
            }
            finally
            {
                _bindingUi = false;
            }
            UpdateButtonsState();
        }

        private void StartNewProduct()
        {
            _bindingUi = true;
            try
            {
                _isNewDraft = true;
                _editingProductId = null;
                _gridProducts.ClearSelection();
                _txtName.Text = "";
                _chkActive.Checked = true;
                _chkSugar.Checked = true;
                _chkIce.Checked = true;
                _editSizes = new List<MilkTeaSize>();
                RefreshSizesGrid(-1);
                RefreshToppingsGrid(null);
            }
            finally
            {
                _bindingUi = false;
            }
            UpdateButtonsState();
            if (_canAdd)
                _txtName.Inner.Focus();
        }

        private void SaveCurrentProduct()
        {
            if (!CanEditCurrentForm())
                return;
            _gridSizes.EndEdit();
            _gridToppings.EndEdit();

            var product = new MilkTeaProduct
            {
                Id = _isNewDraft ? null : _editingProductId,
                Name = (_txtName.Text ?? "").Trim(),
                IsActive = _chkActive.Checked,
                UsesSugar = _chkSugar.Checked,
                UsesIce = _chkIce.Checked,
                Sizes = new List<MilkTeaSize>(_editSizes),
                ToppingProductIds = CollectSelectedToppingIds()
            };

            MilkTeaProductSaveResult res;
            try
            {
                res = _service.SaveProduct(product, _session);
            }
            catch (Exception ex)
            {
                Msg.Error(this, "Không lưu được món trà sữa: " + UserError.Text(ex));
                return;
            }

            if (!res.Ok)
            {
                Msg.Warning(this, res.ErrorMessage ?? "Không lưu được món trà sữa.");
                return;
            }

            if (res.Warnings != null && res.Warnings.Count > 0)
                Msg.Info(this, "Đã lưu món trà sữa." + Environment.NewLine + string.Join(Environment.NewLine, res.Warnings.ToArray()));

            RaiseSaved();
            ReloadAll(res.SavedId);
        }

        private void DeleteSelectedProduct()
        {
            if (!_canRemove)
                return;
            MilkTeaProduct p = CurrentSelectedProduct();
            if (p == null)
                return;
            if (!Msg.Confirm(this, "Bạn có chắc chắn muốn xóa món \"" + p.Name + "\" không?"))
                return;

            string err;
            try
            {
                err = _service.DeleteProduct(p.Id, _session);
            }
            catch (Exception ex)
            {
                Msg.Error(this, "Không xóa được món trà sữa: " + UserError.Text(ex));
                return;
            }
            if (err != null)
            {
                Msg.Warning(this, err);
                return;
            }
            RaiseSaved();
            ReloadAll(null);
        }

        private void MoveSelectedProduct(int delta)
        {
            if (!_canEdit)
                return;
            MilkTeaProduct p = CurrentSelectedProduct();
            if (p == null)
                return;
            string err;
            try
            {
                if (_service.MoveProduct(p.Id, delta, out err, _session))
                    ReloadAll(p.Id);
                else if (err != null)
                    Msg.Warning(this, err);
            }
            catch (Exception ex)
            {
                Msg.Error(this, "Không đổi được thứ tự món: " + UserError.Text(ex));
            }
        }

        private void OpenOptionsDialog()
        {
            using (var dlg = new MilkTeaOptionsDialog(_session))
            {
                dlg.ShowDialog(this);
            }
        }

        private void OpenToppingsDialog()
        {
            using (var dlg = new MilkTeaToppingsDialog(_session))
            {
                if (dlg.ShowDialog(this) != DialogResult.OK)
                    return;
                _gridToppings.EndEdit();
                List<string> checkedIds = CollectSelectedToppingIds();
                try
                {
                    _allToppings = _service.LoadToppings(forSale: false);
                    RefreshToppingsGrid(checkedIds);
                }
                catch (Exception ex)
                {
                    Msg.Error(this, "Không đọc lại được danh sách topping: " + UserError.Text(ex));
                }
            }
        }

        private void OpenCopyConfigDialog()
        {
            if (!_canEdit)
                return;
            MilkTeaProduct source = CurrentSelectedProduct();
            if (source == null || _products.Count < 2)
            {
                Msg.Warning(this, "Cần ít nhất hai món gốc đã lưu để chép cách khai báo.");
                return;
            }
            using (var dlg = new MilkTeaCopyConfigDialog(source, _products))
            {
                if (dlg.ShowDialog(this) != DialogResult.OK || dlg.SelectedTargetIds.Count == 0)
                    return;
                string err;
                int copied;
                try
                {
                    copied = _service.CopyConfigToProducts(source.Id, dlg.SelectedTargetIds, out err, _session);
                }
                catch (Exception ex)
                {
                    Msg.Error(this, "Không chép được cách khai báo: " + UserError.Text(ex));
                    return;
                }
                if (err != null)
                {
                    Msg.Warning(this, err);
                    return;
                }
                Msg.Info(this, "Đã chép cách khai báo sang " + copied + " món gốc.");
                ReloadAll(source.Id);
            }
        }

        private bool CanEditCurrentForm()
        {
            return _isNewDraft ? _canAdd : _canEdit;
        }

        private void UpdateButtonsState()
        {
            int count = _gridProducts.Rows.Count;
            int idx = _gridProducts.CurrentRow != null ? _gridProducts.CurrentRow.Index : -1;
            bool hasSelected = !_isNewDraft && idx >= 0 && idx < count;
            bool canEditForm = CanEditCurrentForm();

            _btnAddProd.Enabled = _canAdd;
            _btnDelProd.Enabled = _canRemove && hasSelected;
            _btnUpProd.Enabled = _canEdit && hasSelected && idx > 0;
            _btnDownProd.Enabled = _canEdit && hasSelected && idx < count - 1;
            _btnCopy.Enabled = _canEdit && hasSelected && count >= 2;

            _txtName.Enabled = canEditForm;
            _chkActive.Enabled = canEditForm;
            _chkSugar.Enabled = canEditForm;
            _chkIce.Enabled = canEditForm;
            _gridSizes.ReadOnly = !canEditForm;
            _gridToppings.ReadOnly = !canEditForm;
            ApplyGridReadOnlyColumns();
            _btnAddSize.Enabled = canEditForm;
            _btnDelSize.Enabled = canEditForm;
            _btnUpSize.Enabled = canEditForm;
            _btnDownSize.Enabled = canEditForm;
            _btnTopAll.Enabled = canEditForm;
            _btnTopNone.Enabled = canEditForm;
            _btnSave.Enabled = canEditForm;
        }

        private void ApplyGridReadOnlyColumns()
        {
            SetColumnReadOnly(_gridSizes, "colSizeItem", true);
            SetColumnReadOnly(_gridSizes, "colSizePrice", true);
            SetColumnReadOnly(_gridSizes, "colSizeRecipe", true);
            SetColumnReadOnly(_gridToppings, "colTopName", true);
            SetColumnReadOnly(_gridToppings, "colTopPrice", true);
            SetColumnReadOnly(_gridToppings, "colTopMax", true);
        }

        private static void SetColumnReadOnly(DataGridView grid, string colName, bool readOnly)
        {
            if (grid != null && grid.Columns.Contains(colName))
                grid.Columns[colName].ReadOnly = readOnly;
        }
    }
}
