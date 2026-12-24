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
    /// <summary>Lưu, xóa, chuyển dòng, phím tắt.</summary>
    internal sealed partial class AreaEditDialog
    {
        // ------------------------------------------------------------------ Lưu / Xóa

        private void SaveStay()
        {
            DoSave();
        }

        private void SaveAndNew()
        {
            if (!DoSave())
                return;
            NewRecord();
            AfterRecordLoaded();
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
            if (_readOnly)
                return false;
            _defaultsGrid.EndEdit();
            CollectRow();

            string error = RoomRules.ValidateArea(_row.Name, SystemConfig.CoTienGio, _row.CalcHour,
                _row.PriceListId, _row.UnitPrice, _row.OpenAmount);
            if (error != null)
            {
                Msg.Warning(this, error);
                _tabs.SelectedTab = _tabMain;
                if (error == RoomText.AreaNameEmpty)
                {
                    _name.Focus();
                    _name.SelectAll();
                }
                else if (error == RoomText.PriceListRequired)
                    _priceList.Focus();
                else
                    _unitPrice.Focus();
                return false;
            }

            AreaSaveResult result;
            bool isNew = _isNew;
            try
            {
                result = _repo.Save(
                    _row,
                    CollectPriceAssignments(),
                    CollectAccessUserIds(),
                    CollectDefaultItems(),
                    AppSession.UserId,
                    id => AuditText.AreaSavedEntries(_databasePath, _session, isNew, id, _row.Name));
            }
            catch (DataAccessException ex)
            {
                Msg.Error(this, "Không ghi được dữ liệu: " + UserError.Text(ex));
                return false;
            }
            if (!result.Ok)
            {
                Msg.Warning(this, result.ErrorMessage);
                _tabs.SelectedTab = _tabMain;
                _name.Focus();
                _name.SelectAll();
                return false;
            }

            SavedId = result.SavedId;
            _row.Id = result.SavedId;
            bool wasNew = _isNew;
            _isNew = false;
            if (wasNew)
            {
                SetTitle("KHU VỰC - SỬA");
                ApplyConfigAndPermissions();
            }
            // Đồng bộ chữ đã chuẩn hóa (tên đã cắt khoảng trắng) về ô nhập.
            _loading = true;
            try
            {
                _name.Text = _row.Name ?? "";
            }
            finally
            {
                _loading = false;
            }
            _original = Snapshot();
            UpdateSaveButtons();
            UpdateNavButtons();
            RaiseSaved();
            return true;
        }

        private void CollectRow()
        {
            _row.Name = _name.Text;
            _row.ImageId = _image.SelectedId;
            _row.IconId = _icon.SelectedId;
            _row.ShowTab = _rTabBottom.Checked ? 1 : 0;
            _row.PriceLevelId = _priceLevel.SelectedId;
            _row.WarehouseId = _warehouse.SelectedId;
            _row.TemplateId = _template.SelectedId;
            _row.Note = _note.Text;
            _row.CalcHour = SelectedCalcValue();
            _row.UnitPrice = _unitPrice.Value;
            _row.OpenAmount = _openAmount.Value;
            _row.PriceListId = _priceList.SelectedId;
            _row.HourlyPriceId = _hourlyPrice.SelectedId;
            _row.FromHour = _fromHour.Checked ? (DateTime?)_fromHour.Value : null;
            _row.ToHour = _toHour.Checked ? (DateTime?)_toHour.Value : null;
        }

        private List<PriceAssignment> CollectPriceAssignments()
        {
            var list = new List<PriceAssignment>();
            foreach (DataGridViewRow r in _priceGrid.Rows)
            {
                if (r.Cells["colSel"].Value is bool && (bool)r.Cells["colSel"].Value && r.Tag is string)
                    list.Add(new PriceAssignment { PriceListId = (string)r.Tag });
            }
            return list;
        }

        private List<string> CollectAccessUserIds()
        {
            var list = new List<string>();
            foreach (DataGridViewRow r in _accessGrid.Rows)
            {
                if (r.Cells["colSel"].Value is bool && (bool)r.Cells["colSel"].Value && r.Tag is string)
                    list.Add((string)r.Tag);
            }
            return list;
        }

        private List<AreaDefaultItem> CollectDefaultItems()
        {
            var list = new List<AreaDefaultItem>();
            foreach (DataGridViewRow r in _defaultsGrid.Rows)
            {
                object p = r.Cells["colProduct"].Value;
                if (p == null || string.IsNullOrEmpty(Convert.ToString(p)))
                    continue;
                decimal qty;
                if (!NumberInput.TryParse(r.Cells["colQty"].Value, out qty) || qty <= 0m)
                    continue;
                list.Add(new AreaDefaultItem { ProductId = Convert.ToString(p), Quantity = qty });
            }
            return list;
        }

        private void DeleteCurrent()
        {
            if (_isNew || !_canRemove)
                return;
            if (!SuppressPopup && !Msg.Confirm(this, RecycleText.MoveConfirm(1)))
                return;
            string error;
            try
            {
                string actorId = _session == null ? null : _session.UserId;
                error = _repo.MoveToRecycle(
                    _row.Id,
                    actorId,
                    name => AuditText.AreaRecycledEntries(_databasePath, _session, _row.Id, name));
            }
            catch (DataAccessException ex)
            {
                Msg.Error(this, "Không xóa được dữ liệu: " + UserError.Text(ex));
                return;
            }
            if (error != null)
            {
                Msg.Warning(this, error);
                return;
            }
            Deleted = true;
            DialogResult = DialogResult.OK;
            Close();
        }

        // ------------------------------------------------------------------ Dòng mặt hàng mặc định

        private void AddDefaultLine()
        {
            if (_readOnly)
                return;
            _defaultsGrid.EndEdit();
            int i = _defaultsGrid.Rows.Add();
            _defaultsGrid.Rows[i].Cells["colQty"].Value = 1m;
            _defaultsGrid.ClearSelection();
            _defaultsGrid.Rows[i].Selected = true;
            _defaultsGrid.CurrentCell = _defaultsGrid.Rows[i].Cells["colProduct"];
            _defaultsGrid.BeginEdit(true);
            OnDirtyChanged();
        }

        private void DeleteDefaultLine()
        {
            if (_readOnly || _defaultsGrid.CurrentRow == null)
                return;
            _defaultsGrid.EndEdit();
            _defaultsGrid.Rows.Remove(_defaultsGrid.CurrentRow);
            OnDirtyChanged();
        }

        // ------------------------------------------------------------------ Tạo mới / chuyển dòng

        private void NewBlank()
        {
            if (_readOnly)
                return;
            if (_isNew)
                return;
            if (!ConfirmDiscardOrSave("Dữ liệu đã thay đổi. Bạn có muốn lưu trước khi tạo khu vực mới không?"))
                return;
            NewRecord();
            AfterRecordLoaded();
        }

        private void Navigate(int dir)
        {
            if (_rowIds == null || _rowIds.Count == 0)
                return;
            int target = _rowIndex + dir;
            if (target < 0 || target >= _rowIds.Count)
                return;
            if (!ConfirmDiscardOrSave("Dữ liệu đã thay đổi. Bạn có muốn lưu trước khi chuyển sang khu vực khác không?"))
                return;
            string id = _rowIds[target];
            _rowIndex = target;
            LoadRecord(id);
            AfterRecordLoaded();
        }

        /// <summary>Làm mới trạng thái sau khi nạp xong một bản ghi (mới hoặc chuyển dòng).</summary>
        private void AfterRecordLoaded()
        {
            ApplyConfigAndPermissions();
            UpdateSaveButtons();
            UpdateNavButtons();
            _original = Snapshot();
        }

        /// <summary>Hỏi lưu khi có thay đổi chưa lưu (Yes/No/Cancel). Trả false nếu phải dừng thao tác đang làm.</summary>
        private bool ConfirmDiscardOrSave(string text)
        {
            if (!Dirty)
                return true;
            DialogResult answer = Msg.YesNoCancel(this, text);
            if (answer == DialogResult.Cancel)
                return false;
            if (answer == DialogResult.Yes)
                return DoSave();
            return true;
        }

        private void OnFormClosing(object sender, FormClosingEventArgs e)
        {
            if (DialogResult == DialogResult.OK || _loadFailed || !Dirty || SuppressPopup)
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

        // ------------------------------------------------------------------ Phím tắt

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            // F10 là phím hệ thống (kích hoạt menu) nên KeyDown có thể không nhận được — chặn ở đây cho chắc.
            if (keyData == Keys.F10)
            {
                Navigate(-1);
                return true;
            }
            if (keyData == Keys.F11)
            {
                Navigate(1);
                return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        private void OnKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Control && e.KeyCode == Keys.L)
            {
                SaveStay();
                e.Handled = true;
                e.SuppressKeyPress = true;
            }
            else if (e.Control && e.KeyCode == Keys.S)
            {
                SaveAndNew();
                e.Handled = true;
                e.SuppressKeyPress = true;
            }
            else if (e.Control && e.KeyCode == Keys.N)
            {
                NewBlank();
                e.Handled = true;
                e.SuppressKeyPress = true;
            }
            else if (e.Alt && e.KeyCode == Keys.O)
            {
                SaveAndClose();
                e.Handled = true;
                e.SuppressKeyPress = true;
            }
            else if (e.KeyCode == Keys.F4 && _tabs.SelectedTab == _tabDefaults)
            {
                AddDefaultLine();
                e.Handled = true;
                e.SuppressKeyPress = true;
            }
            else if (e.KeyCode == Keys.F8 && _tabs.SelectedTab == _tabDefaults)
            {
                DeleteDefaultLine();
                e.Handled = true;
                e.SuppressKeyPress = true;
            }
            else if (e.KeyCode == Keys.Enter)
            {
                // Enter = Lưu & thoát, trừ khi focus đang ở nút, link, combo (chọn mục) hoặc lưới.
                Control active = ActiveControl;
                if (active is ButtonBase || active is LinkLabel || active is ComboBox
                    || active == _defaultsGrid || _defaultsGrid.ContainsFocus
                    || active == _priceGrid || active == _accessGrid)
                    return;
                SaveAndClose();
                e.Handled = true;
                e.SuppressKeyPress = true;
            }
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
            {
                if (_picIcon.Image != null)
                {
                    _picIcon.Image.Dispose();
                    _picIcon.Image = null;
                }
                _lblName.Font.Dispose();
                _btnDelete.Font.Dispose();
                _shortcutsMenu.Dispose();
                _defaultsGrid.Font.Dispose();
                _defaultsGrid.ColumnHeadersDefaultCellStyle.Font.Dispose();
                _priceGrid.Font.Dispose();
                _priceGrid.ColumnHeadersDefaultCellStyle.Font.Dispose();
                _accessGrid.Font.Dispose();
                _accessGrid.ColumnHeadersDefaultCellStyle.Font.Dispose();
                _tabs.Font.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
