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
using Kazuko_FnB.UI.Dialogs;
using Kazuko_FnB.UI.Printing;

namespace Kazuko_FnB.UI
{
    /// <summary>Phần tải dữ liệu, CRUD, xuất Excel, menu ngữ cảnh, phím tắt và theme cho <see cref="VoucherListView"/>.</summary>
    internal sealed partial class VoucherListView
    {
        private void BuildGridMenu()
        {
            _gridMenu = new ThemedContextMenu();
            ToolStripMenuItem add = _gridMenu.AddItem("Thêm mới", Keys.Insert, delegate { AddVoucher(); });
            ToolStripMenuItem edit = _gridMenu.AddItem("Chỉnh sửa", Keys.F4, delegate { EditVoucher(); });
            ToolStripMenuItem viewItem = _gridMenu.AddItem("Xem chi tiết", delegate { ViewVoucherReadOnly(); });
            ToolStripMenuItem del = _gridMenu.AddItem("Xóa", Keys.Delete, delegate { DeleteVoucher(); });
            ToolStripMenuItem restore = _gridMenu.AddItem(RecycleText.RestoreMenu, delegate { RestoreVoucherFromTrash(); });
            ToolStripMenuItem permDel = _gridMenu.AddItem(RecycleText.PermanentDeleteMenu, delegate { DeleteVoucherPermanently(); });
            _gridMenu.AddSeparator();
            _gridMenu.AddItem("Làm mới", delegate { Reload(); });
            ToolStripMenuItem printItem = _gridMenu.AddItem("In danh sách", delegate { PrintList(); });
            _gridMenu.AddItem("Xuất excel", delegate { ExportGridToExcel(); });
            _gridMenu.AddSeparator();
            ToolStripMenuItem copy = _gridMenu.AddItem("Sao chép", null);
            var copyCell = new ToolStripMenuItem("Sao chép ô") { Font = _gridMenu.Font };
            copyCell.Click += delegate { DetailGridMenu.CopyCell(_grid); };
            var copySel = new ToolStripMenuItem("Sao chép vùng chọn") { Font = _gridMenu.Font };
            copySel.Click += delegate { DetailGridMenu.CopySelection(_grid); };
            copy.DropDownItems.Add(copyCell);
            copy.DropDownItems.Add(copySel);
            ToolStripMenuItem columns = _gridMenu.AddItem("Cột hiển thị", null);
            _gridMenu.AddItem("Tự động dãn cột", delegate { DetailGridMenu.AutoFit(_grid); });

            _gridMenu.Opening += delegate
            {
                bool inTrash = IsTrashView;
                bool hasRow = CurrentVoucherRow() != null;
                add.Visible = _service.CanAdd;
                add.Enabled = !inTrash && _service.CanAdd;
                edit.Visible = _service.CanEdit;
                edit.Enabled = !inTrash && _service.CanEdit && hasRow;
                viewItem.Visible = !inTrash && !_service.CanEdit && _service.CanView;
                viewItem.Enabled = !inTrash && hasRow;
                del.Visible = !inTrash && _service.CanRemove;
                del.Enabled = !inTrash && _service.CanRemove && hasRow;
                restore.Visible = inTrash && _service.CanRemove;
                restore.Enabled = inTrash && _service.CanRemove && hasRow;
                permDel.Visible = inTrash && _service.CanRemove;
                permDel.Enabled = inTrash && _service.CanDeletePermanently && hasRow;
                printItem.Enabled = !inTrash;
                copy.Enabled = _grid.CurrentCell != null;
                DetailGridMenu.FillColumnsMenu(columns, _grid, _gridMenu.Font);
            };
        }

        private void GridMouseDown(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Right)
                return;
            DataGridView.HitTestInfo hit = _grid.HitTest(e.X, e.Y);
            if (hit.RowIndex >= 0)
            {
                _grid.ClearSelection();
                int col = hit.ColumnIndex >= 0 ? hit.ColumnIndex : 0;
                _grid.CurrentCell = _grid.Rows[hit.RowIndex].Cells[col];
                _grid.Rows[hit.RowIndex].Selected = true;
            }
            else
            {
                _grid.ClearSelection();
            }
            _gridMenu.Show(_grid, e.Location);
        }

        private void PositionEmpty()
        {
            _empty.SetBounds(0, _grid.Height / 2 - 15, _grid.Width, 30);
        }

        private void DrawRowNumber(object sender, DataGridViewRowPostPaintEventArgs e)
        {
            if (!_grid.RowHeadersVisible)
                return;
            string text = (e.RowIndex + 1).ToString(CultureInfo.InvariantCulture);
            var bounds = new Rectangle(e.RowBounds.Left, e.RowBounds.Top, _grid.RowHeadersWidth, e.RowBounds.Height);
            TextRenderer.DrawText(e.Graphics, text, _grid.Font, bounds, ThemeManager.Current.TextMuted,
                TextFormatFlags.VerticalCenter | TextFormatFlags.Right);
        }

        private VoucherFilter CurrentFilter()
        {
            var selStore = _store.SelectedItem as LookupItem;
            string storeId = selStore == null ? "" : (selStore.Id ?? "");
            return new VoucherFilter
            {
                Kind = _kind,
                FromDate = _dtFrom.NullableValue,
                ToDate = _dtTo.NullableValue,
                StoreId = storeId,
                GroupId = _groupTree.GroupId,
                AllowedStoreIds = _session.IsAdmin ? null : new List<string>(_allowedStoreIds),
                SearchText = _txtSearch.Text
            };
        }

        public void Reload()
        {
            _loading = true;
            string error = null;
            try
            {
                _allRows = IsTrashView
                    ? _service.LoadRecycled(
                        _kind,
                        _session.IsAdmin ? null : new List<string>(_allowedStoreIds),
                        _txtSearch.Text)
                    : _service.LoadList(CurrentFilter());
            }
            catch (DataAccessException ex)
            {
                _allRows = new List<VoucherRow>();
                error = "Không đọc được dữ liệu: " + UserError.Text(ex);
            }
            _filter.Invalidate();
            ShowRows();
            if (error != null)
            {
                _empty.Visible = true;
                _empty.Text = error;
            }
        }

        /// <summary>Đổ lưới và tổng từ các dòng đã nạp, sau khi áp các ô lọc thêm (thùng rác không áp).</summary>
        private void ShowRows()
        {
            _loading = true;
            bool inTrash = IsTrashView;
            _rows = inTrash ? _allRows : _filter.Apply(_allRows, r => r.Id);
            _empty.Visible = _rows.Count == 0;
            string label = _kind == VoucherKind.Expense ? "phiếu chi" : "phiếu thu";
            _empty.Text = !_service.CanView
                ? VoucherConstants.NoPermission
                : (inTrash
                    ? "Thùng rác chưa có " + label + " nào."
                    : "Không có " + label + " nào trong khoảng lọc.");

            FillGrid();
            decimal total = 0m;
            foreach (VoucherRow r in _rows)
                total += r.Amount;
            _summary.Text = _rows.Count + " phiếu — Tổng: " + VoucherConstants.FormatMoneyVi(total);

            _loading = false;
            UpdateButtons();
            UpdateInfo();
        }

        private void FillGrid()
        {
            _grid.Rows.Clear();
            foreach (VoucherRow r in _rows)
            {
                string method = r.Transfer ? "Chuyển khoản" : "Tiền mặt";
                int idx = _grid.Rows.Add(
                    r.Date,
                    r.Name,
                    r.ObjectName,
                    r.Address,
                    r.ReasonName,
                    r.Amount,
                    method,
                    r.Transfer ? r.BankAccountName : "",
                    r.StoreName,
                    r.Description,
                    r.OriginalDoc,
                    r.Note);
                _grid.Rows[idx].Tag = r;
            }
            if (_grid.Rows.Count > 0)
            {
                _grid.Rows[0].Selected = true;
                _grid.CurrentCell = _grid.Rows[0].Cells[0];
            }
        }

        private VoucherRow CurrentVoucherRow()
        {
            return _grid.CurrentRow == null ? null : _grid.CurrentRow.Tag as VoucherRow;
        }

        private void UpdateInfo()
        {
            VoucherRow row = CurrentVoucherRow();
            _lblCreated.Text = row == null ? "" : FormatAuditTime(row.CreatedAt);
            _lblCreatedBy.Text = row == null ? "" : (row.CreatedByName ?? "");
            _lblModified.Text = row == null ? "" : FormatAuditTime(row.ModifiedAt);
            _lblModifiedBy.Text = row == null ? "" : (row.ModifiedByName ?? "");
            _detail.ShowMaster(row == null ? null : row.Id);
        }

        private static string FormatAuditTime(DateTime? t)
        {
            return t.HasValue ? t.Value.ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture) : "";
        }

        private void UpdateButtons()
        {
            bool inTrash = IsTrashView;
            bool hasRow = CurrentVoucherRow() != null;
            _btnAdd.Visible = _service.CanAdd;
            _btnAdd.Enabled = !inTrash && _service.CanAdd;
            _btnEdit.Visible = _service.CanEdit;
            _btnEdit.Enabled = !inTrash && _service.CanEdit && hasRow;
            _btnRemove.Visible = _service.CanRemove;
            _btnRemove.Enabled = (inTrash ? _service.CanDeletePermanently : _service.CanRemove) && hasRow;
            _btnPrint.Enabled = !inTrash;
        }

        // ------------------------------------------------------------------ CRUD & Xuất Excel

        private void AddVoucher()
        {
            if (IsTrashView)
                return;
            if (!_service.CanAdd)
            {
                ShowWarning(VoucherConstants.NoPermission);
                return;
            }
            ShowVoucherDialog(null, false);
        }

        private void OpenCurrentVoucher()
        {
            if (IsTrashView)
                return;
            if (_service.CanEdit)
                EditVoucher();
            else if (_service.CanView)
                ViewVoucherReadOnly();
        }

        private void EditVoucher()
        {
            if (IsTrashView)
                return;
            if (!_service.CanEdit)
            {
                ShowWarning(VoucherConstants.NoPermission);
                return;
            }
            VoucherRow row = CurrentVoucherRow();
            if (row == null || string.IsNullOrEmpty(row.Id))
                return;

            string linkedErr = VoucherRules.GetLinkedBlockMessage(row);
            if (linkedErr != null)
            {
                ShowWarning(linkedErr);
                return;
            }

            ShowVoucherDialog(row.Id, false);
        }

        private void ViewVoucherReadOnly()
        {
            if (IsTrashView || !_service.CanView)
                return;
            VoucherRow row = CurrentVoucherRow();
            if (row == null || string.IsNullOrEmpty(row.Id))
                return;
            ShowVoucherDialog(row.Id, true);
        }

        private void ShowVoucherDialog(string id, bool readOnly)
        {
            using (var dlg = new PhieuThuDialog(_session, _kind, id, readOnly))
            {
                if (!readOnly)
                    dlg.Saved += delegate { if (!IsDisposed) ReloadAndSelect(dlg.SavedId); };
                OpenVoucherDialog(dlg);
            }
        }

        private DialogResult OpenVoucherDialog(PhieuThuDialog dlg)
        {
            if (DialogOpenerForTest != null)
                return DialogOpenerForTest(dlg);
            return dlg.ShowDialog(this);
        }

        private void DeleteVoucher()
        {
            if (IsTrashView)
            {
                DeleteVoucherPermanently();
                return;
            }
            MoveVoucherToTrash();
        }

        internal bool ExportGridToExcel()
        {
            return GridExcelExporter.Export(
                this,
                _grid,
                "",
                GridExportOutputForTest,
                delegate(string msg) { LastExportMessageForTest = msg; });
        }

        internal bool SelectRowByIdForTest(string id)
        {
            if (string.IsNullOrEmpty(id))
                return false;
            foreach (DataGridViewRow r in _grid.Rows)
            {
                var row = r.Tag as VoucherRow;
                if (row != null && string.Equals(row.Id, id, StringComparison.Ordinal))
                {
                    _grid.ClearSelection();
                    r.Selected = true;
                    _grid.CurrentCell = r.Cells[0];
                    UpdateButtons();
                    UpdateInfo();
                    return true;
                }
            }
            return false;
        }

        private void ReloadAndSelect(string id)
        {
            Reload();
            if (!string.IsNullOrEmpty(id))
                SelectRowByIdForTest(id);
        }

        // ------------------------------------------------------------------ Phím tắt & Giao diện

        private void OnKeyDown(object sender, KeyEventArgs e)
        {
            bool inEditor = sender is TextBoxBase || sender is ComboBox;
            if (e.KeyCode == Keys.F3)
            {
                Reload();
                _txtSearch.Inner.Focus();
                _txtSearch.Inner.SelectAll();
                e.Handled = true;
                return;
            }
            if (inEditor)
                return;
            if (IsTrashView && (e.KeyCode == Keys.Insert || e.KeyCode == Keys.F4 || (e.Control && e.KeyCode == Keys.P)))
            {
                e.Handled = true;
                return;
            }
            if (e.KeyCode == Keys.Insert && _service.CanAdd)
            {
                AddVoucher();
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.F4)
            {
                OpenCurrentVoucher();
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.Delete && _service.CanRemove)
            {
                if (e.Shift || IsTrashView)
                    DeleteVoucherPermanently();
                else
                    MoveVoucherToTrash();
                e.Handled = true;
            }
        }

        private void ShowWarning(string message)
        {
            LastWarningMessageForTest = message;
            if (!SuppressPopup)
                Msg.Warning(this, message);
        }

        private void OnThemeChanged(object sender, EventArgs e)
        {
            ApplyTheme(ThemeManager.Current);
        }

        public void ApplyTheme(ThemeTokens t)
        {
            ThemeApplier.Apply(this, t);
            BackColor = t.Background;
            _bar.BackColor = t.Background;
            _summary.BackColor = Color.Transparent;
            _summary.ForeColor = t.TextMuted;
            _empty.BackColor = _grid.BackgroundColor;
            _empty.ForeColor = t.TextMuted;
            _split.BackColor = Draw.StrongBorder(t);
            _split.Panel1.BackColor = t.Background;
            _split.Panel2.BackColor = t.Background;
            _rightSplit.BackColor = Draw.StrongBorder(t);
            _rightSplit.Panel1.BackColor = t.Background;
            _rightSplit.Panel2.BackColor = t.Background;
            ThemeApplier.ApplyInput(_txtSearch, t, t.Background, Draw.StrongBorder(t));
            _filter.Panel.ApplyTheme(t, t.Background);
            _infoTabs.BackColor = t.Background;
            _infoTabs.ForeColor = t.Text;
            foreach (TabPage p in _infoTabs.TabPages)
                p.BackColor = t.Background;
            ThemeApplier.ApplyGrid(_grid, t);
            _detail.ApplyTheme(t);
            _groupTree.ApplyTheme(t);
            UpdateButtons();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                ThemeManager.ThemeChanged -= OnThemeChanged;
                if (_gridMenu != null)
                    _gridMenu.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
