using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Controls;

namespace Kazuko_FnB.UI.Dialogs
{
    /// <summary>Nạp danh mục, phân bổ, sự kiện lưới, lưu và theme cho <see cref="SupplierDebtPayDialog"/>.</summary>
    internal sealed partial class SupplierDebtPayDialog
    {
        private void AttachCatalogLinks()
        {
            _store.CatalogLink = CatalogLinks.Stores(_session, LoadStoreLookupItems);
            _reason.CatalogLink = CatalogLinks.CashReasons(_session, LoadReasonLookupItems);
            _bank.CatalogLink = CatalogLinks.BankAccounts(_session, LoadBankAccountLookupItems);
        }

        private IList<LookupItem> LoadStoreLookupItems()
        {
            IList<LookupItem> stores = _session.IsAdmin
                ? _formRepo.LoadAll(StoreText.TableName)
                : _formRepo.LoadStoresOfUser(_session.UserId);
            if (!_session.IsAdmin && stores.Count == 0)
            {
                IList<LookupItem> all = _formRepo.LoadAll(StoreText.TableName);
                if (all.Count == 1)
                    stores = all;
            }
            return stores;
        }

        private IList<LookupItem> LoadReasonLookupItems()
        {
            return _formRepo.LoadExpenseReasons();
        }

        private IList<LookupItem> LoadBankAccountLookupItems()
        {
            return _formRepo.LoadAll(CatalogKeys.BankAccount);
        }

        private void LoadLookups()
        {
            _syncing = true;
            try
            {
                _dtDate.Value = ServerClock.Today;
                try { _txtNumber.Text = _service.GenerateSupplierPayNumber(ServerClock.Today); }
                catch (DataAccessException) { _txtNumber.Text = ""; }
                _lastAutoNumber = _txtNumber.Text;

                IList<LookupItem> stores;
                try { stores = LoadStoreLookupItems(); }
                catch (DataAccessException) { stores = new List<LookupItem>(); }
                _store.SetItems(stores);
                if (_session.CurrentStore != null)
                    _store.SelectId(_session.CurrentStore.Id);
                if (_store.SelectedIndex < 0 && _store.Items.Count > 0)
                    _store.SelectedIndex = 0;

                IList<LookupItem> reasons;
                try { reasons = LoadReasonLookupItems(); }
                catch (DataAccessException) { reasons = new List<LookupItem>(); }
                _reason.SetItems(reasons);
                try
                {
                    string defReason = _service.FindDefaultSupplierPayReasonId();
                    if (!string.IsNullOrEmpty(defReason))
                        _reason.SelectId(defReason);
                }
                catch (DataAccessException) { }

                IList<LookupItem> banks;
                try { banks = LoadBankAccountLookupItems(); }
                catch (DataAccessException) { banks = new List<LookupItem>(); }
                _bank.SetItems(banks);
                _chkTransfer.Checked = false;
                _bank.SelectId(null);
                _txtDescription.Text = DebtConstants.ClipText("Chi trả nợ nhà cung cấp " + (_supplier.Name ?? "").Trim());
            }
            finally
            {
                _syncing = false;
            }
        }

        private void OnDateChanged()
        {
            if (_syncing)
                return;
            string current = (_txtNumber.Text ?? "").Trim();
            if (current.Length > 0 && !string.Equals(current, _lastAutoNumber, StringComparison.Ordinal))
                return;
            try
            {
                string next = _service.GenerateSupplierPayNumber(_dtDate.Value.Date);
                if (!string.IsNullOrEmpty(next))
                {
                    _txtNumber.Text = next;
                    _lastAutoNumber = next;
                }
            }
            catch (DataAccessException) { }
        }

        private void LoadOpenDocs()
        {
            _syncing = true;
            try
            {
                try { _data = _service.LoadSupplierPayData(_supplier.Id); }
                catch (DataAccessException) { _data = new SupplierPayData(); }

                _lblCurrentDebt.Text = DebtConstants.FormatMoneyVi(_data.TotalDebt) + " đ";
                bool showUnlinked = _data.UnlinkedReturns != 0m;
                _lblUnlinkedCaption.Visible = showUnlinked;
                _lblUnlinked.Visible = showUnlinked;
                _lblUnlinked.Text = DebtConstants.FormatMoneyVi(_data.UnlinkedReturns) + " đ";

                _allocations = new List<DebtAllocationLine>(_data.Docs.Count);
                _docGrid.Rows.Clear();
                decimal sumOpen = 0m;
                foreach (SupplierOpenDocRow d in _data.Docs)
                {
                    var line = new DebtAllocationLine
                    {
                        BillId = d.Id,
                        BillNumber = d.Number,
                        BillDate = d.Date,
                        BillTotal = d.Total,
                        BillRemaining = d.Remaining,
                        PayAmount = 0m,
                        Note = ""
                    };
                    _allocations.Add(line);
                    sumOpen += d.Remaining;
                    int idx = _docGrid.Rows.Add(
                        d.Loai == 98 ? "Nợ đầu kỳ" : d.Number, d.Date, d.WarehouseName,
                        d.Total, d.PaidOnEntry, d.Returned, d.AllocatedPaid, d.Remaining, 0m);
                    _docGrid.Rows[idx].Tag = line;
                }

                decimal defaultAmount = Math.Max(0m, Math.Min(_data.TotalDebt, sumOpen));
                SetAmountValue(DebtRules.AllocateOldestFirst(_allocations, defaultAmount));
                for (int i = 0; i < _allocations.Count; i++)
                    _docGrid.Rows[i].Cells["d_pay"].Value = _allocations[i].PayAmount;

                PlaceEmptyDocs();
                _emptyDocs.Visible = _allocations.Count == 0;
                UpdateAllocSummary();
            }
            finally
            {
                _syncing = false;
            }
        }

        private void ApplyModeState()
        {
            bool editable = _allocations.Count > 0;
            _dtDate.Enabled = _service.CanChangeVoucherDate;
            _numAmount.ReadOnly = !editable;
            _numAmount.Enabled = editable;
            _btnAutoAlloc.Enabled = editable;
            _chkTransfer.Enabled = editable;
            _bank.Enabled = editable && _chkTransfer.Checked;
            _docGrid.Columns["d_pay"].ReadOnly = !editable;
            _btnSave.Enabled = editable;
        }

        private void ApplyAutoAllocate(decimal targetAmount)
        {
            if (_allocations.Count == 0)
                return;
            _syncing = true;
            try
            {
                DebtRules.AllocateOldestFirst(_allocations, targetAmount);
                for (int i = 0; i < _allocations.Count && i < _docGrid.Rows.Count; i++)
                    _docGrid.Rows[i].Cells["d_pay"].Value = _allocations[i].PayAmount;
                UpdateAllocSummary();
            }
            finally
            {
                _syncing = false;
            }
        }

        private void OnDocCellParsing(object sender, DataGridViewCellParsingEventArgs e)
        {
            if (e.RowIndex < 0 || e.RowIndex >= _allocations.Count || e.ColumnIndex < 0)
                return;
            if (!NumericEditGridCell.IsNumericCell(_docGrid, e.RowIndex, e.ColumnIndex))
                return;
            _cellParseFailed = !NumericEditGridCell.ParseCell(_docGrid, e, 0m);
        }

        private void OnDocCellEndEdit(object sender, DataGridViewCellEventArgs e)
        {
            bool parseFailed = _cellParseFailed;
            _cellParseFailed = false;
            if (_syncing || e.RowIndex < 0 || e.RowIndex >= _allocations.Count || e.ColumnIndex < 0)
                return;
            if (_docGrid.Columns[e.ColumnIndex].Name != "d_pay")
                return;

            DebtAllocationLine line = _allocations[e.RowIndex];
            decimal val;
            if (parseFailed || !NumberInput.TryParse(_docGrid.Rows[e.RowIndex].Cells["d_pay"].Value, out val))
            {
                SyncDocRow(e.RowIndex);
                return;
            }
            if (val < 0m)
            {
                SyncDocRow(e.RowIndex);
                ShowWarning(DebtConstants.AllocationNegative);
                return;
            }
            if (val > line.BillRemaining)
            {
                SyncDocRow(e.RowIndex);
                ShowWarning(SupplierPayText.AllocationExceedsDoc(line.BillNumber, line.BillRemaining, val));
                return;
            }

            line.PayAmount = val;
            SyncDocRow(e.RowIndex);
            _syncing = true;
            try
            {
                SetAmountValue(DebtRules.SumAllocations(_allocations));
                UpdateAllocSummary();
            }
            finally
            {
                _syncing = false;
            }
        }

        private void SyncDocRow(int rowIndex)
        {
            if (rowIndex < 0 || rowIndex >= _allocations.Count || rowIndex >= _docGrid.Rows.Count)
                return;
            _syncing = true;
            try { _docGrid.Rows[rowIndex].Cells["d_pay"].Value = _allocations[rowIndex].PayAmount; }
            finally { _syncing = false; }
        }

        private void SetAmountValue(decimal val)
        {
            if (val < _numAmount.Minimum) val = _numAmount.Minimum;
            if (val > _numAmount.Maximum) val = _numAmount.Maximum;
            _numAmount.Value = val;
        }

        private void UpdateAllocSummary()
        {
            decimal totalPay = DebtRules.SumAllocations(_allocations);
            decimal totalRem = 0m;
            int selected = 0;
            foreach (DebtAllocationLine l in _allocations)
            {
                totalRem += l.BillRemaining;
                if (l.PayAmount > 0m)
                    selected++;
            }
            _lblAllocSummary.Text = string.Format(
                "Phân bổ: {0} phiếu — Tổng trả lần này: {1} / Tổng còn nợ các phiếu: {2}",
                selected, DebtConstants.FormatMoneyVi(totalPay), DebtConstants.FormatMoneyVi(totalRem));
        }

        private void Save()
        {
            if (_docGrid.IsCurrentCellInEditMode)
                _docGrid.EndEdit();

            string amountError = DebtRules.CheckCollectAmount(_numAmount.Value, _allocations);
            if (amountError != null)
            {
                ShowWarning(amountError);
                _numAmount.Focus();
                return;
            }

            var req = new SupplierPayRequest
            {
                SupplierId = _supplier.Id,
                SupplierName = _supplier.Name,
                SupplierAddress = _supplier.Address,
                VoucherNumber = (_txtNumber.Text ?? "").Trim(),
                Date = _dtDate.Value.Date,
                StoreId = _store.SelectedId,
                ReasonId = _reason.SelectedId,
                Transfer = _chkTransfer.Checked,
                BankAccountId = _bank.SelectedId,
                Description = (_txtDescription.Text ?? "").Trim(),
                Note = (_txtNote.Text ?? "").Trim(),
                Allocations = new List<DebtAllocationLine>(_allocations)
            };

            DebtCollectResult res;
            try
            {
                res = _service.PaySupplierDebt(req);
            }
            catch (DataAccessException ex)
            {
                ShowError("Không ghi được phiếu chi trả nợ: " + UserError.Text(ex));
                return;
            }

            if (!res.Ok)
            {
                ShowWarning(res.ErrorMessage);
                if (res.ErrorMessage == VoucherConstants.BankAccountMissing && _bank.Enabled)
                    _bank.Focus();
                else if (res.ErrorMessage != null && res.ErrorMessage.IndexOf("Số phiếu", StringComparison.OrdinalIgnoreCase) >= 0)
                    _txtNumber.Focus();
                return;
            }

            SavedOk = true;
            SavedNumberNotice.Show(this, _txtNumber, res.SavedVoucherNumber, SuppressPopup);
            DialogResult = DialogResult.OK;
            Close();
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == (Keys.Control | Keys.L) && _btnSave.Enabled)
            {
                Save();
                return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        private void DrawDocRowNumber(object sender, DataGridViewRowPostPaintEventArgs e)
        {
            if (!_docGrid.RowHeadersVisible || e.RowIndex < 0)
                return;
            var bounds = new Rectangle(e.RowBounds.Left, e.RowBounds.Top, _docGrid.RowHeadersWidth, e.RowBounds.Height);
            TextRenderer.DrawText(e.Graphics, (e.RowIndex + 1).ToString(CultureInfo.InvariantCulture),
                _docGrid.Font, bounds, ThemeManager.Current.TextMuted,
                TextFormatFlags.VerticalCenter | TextFormatFlags.Right);
        }

        private void ShowWarning(string message)
        {
            LastWarningForTest = message;
            if (!SuppressPopup)
                Msg.Warning(this, message);
        }

        private void ShowError(string message)
        {
            LastWarningForTest = message;
            if (!SuppressPopup)
                Msg.Error(this, message);
        }

        protected override void ApplyDialogTheme()
        {
            base.ApplyDialogTheme();
            ThemeTokens t = ThemeManager.Current;
            foreach (FieldFrame f in _frames)
                f.ApplyTheme(t, t.Background);
            ThemeApplier.ApplyGrid(_docGrid, t);
            _lblCurrentDebt.ForeColor = t.Primary;
            _lblUnlinked.ForeColor = t.Text;
            _lblUnlinkedCaption.ForeColor = t.Text;
            _lblAllocSummary.ForeColor = t.Text;
            _emptyDocs.BackColor = _docGrid.BackgroundColor;
            _emptyDocs.ForeColor = t.TextMuted;
            if (_docGrid.Columns["d_pay"] != null)
                _docGrid.Columns["d_pay"].DefaultCellStyle.BackColor = Draw.Mix(t.Surface, t.Primary, 0.08f);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                if (_bodyFont != null) _bodyFont.Dispose();
                if (_headingFont != null) _headingFont.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
