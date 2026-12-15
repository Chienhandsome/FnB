using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Controls;
using Kazuko_FnB.UI.Dialogs;

namespace Kazuko_FnB.UI
{
    /// <summary>
    /// Màn danh mục Mục đích đặt (danh sách phẳng) mở trong <see cref="CatalogHostDialog"/>:
    /// Thêm / Sửa / Xóa (vào thùng rác) / Tải lại / Thùng rác (docs/work/yeu-cau-14-12-toi.md).
    /// </summary>
    internal sealed class BookingPurposeCatalogView : Panel
    {
        private readonly UserSession _session;
        private readonly BookingPurposeRepository _repo;
        private readonly FlatButton _btnAdd = new FlatButton { Text = "Thêm (Insert)" };
        private readonly FlatButton _btnEdit = new FlatButton { Text = "Sửa (F4)" };
        private readonly FlatButton _btnRemove = new FlatButton { Text = "Xóa (Del)", Tag = "danger" };
        private readonly FlatButton _btnReload = new FlatButton { Text = "Tải lại (F5)" };
        private readonly FlatButton _btnTrash = new FlatButton { Text = RecycleText.TrashNodeTitle };
        private readonly DataGridView _grid = new DataGridView();
        private readonly ThemedContextMenu _menu = new ThemedContextMenu();

        internal DataGridView GridForTest { get { return _grid; } }
        internal FlatButton RemoveButtonForTest { get { return _btnRemove; } }
        internal FlatButton TrashButtonForTest { get { return _btnTrash; } }
        internal bool SuppressTrashConfirmForTest { get; set; }

        public BookingPurposeCatalogView(UserSession session)
        {
            _session = session;
            _repo = new BookingPurposeRepository(session.DatabasePath);
            float s = DeviceDpi / 96f;

            var bar = new FlowLayoutPanel { Dock = DockStyle.Top, Height = (int)(48 * s), WrapContents = false };
            foreach (FlatButton b in Buttons)
            {
                b.Size = new Size((int)(112 * s), (int)(36 * s));
                b.Margin = new Padding((int)(6 * s));
                bar.Controls.Add(b);
            }

            _grid.Dock = DockStyle.Fill;
            _grid.ReadOnly = true;
            _grid.AllowUserToAddRows = false;
            _grid.AllowUserToDeleteRows = false;
            _grid.AllowUserToResizeRows = false;
            _grid.MultiSelect = false;
            _grid.RowHeadersVisible = false;
            _grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            _grid.RowTemplate.Height = (int)(34 * s);
            _grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "colName", HeaderText = "Mục đích đặt", Width = (int)(320 * s) });
            _grid.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "colNote",
                HeaderText = "Ghi chú",
                AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill
            });

            Controls.Add(_grid);
            Controls.Add(bar);

            _btnAdd.Click += delegate { Add(); };
            _btnEdit.Click += delegate { Edit(); };
            _btnRemove.Click += delegate { Remove(); };
            _btnReload.Click += delegate { Reload(SelectedId); };
            _btnTrash.Click += delegate { OpenTrash(); };
            _grid.CellDoubleClick += delegate(object sender, DataGridViewCellEventArgs e)
            {
                if (e.RowIndex >= 0)
                    Edit();
            };
            _grid.CellMouseDown += delegate(object sender, DataGridViewCellMouseEventArgs e)
            {
                if (e.Button == MouseButtons.Right && e.RowIndex >= 0)
                    _grid.CurrentCell = _grid.Rows[e.RowIndex].Cells[0];
            };
            _menu.AddItem("Thêm mới", Keys.Insert, delegate { Add(); });
            _menu.AddItem("Chỉnh sửa", Keys.F4, delegate { Edit(); });
            _menu.AddItem("Xóa", Keys.Delete, delegate { Remove(); });
            _menu.AddItem("Tải lại", Keys.F5, delegate { Reload(SelectedId); });
            _grid.ContextMenuStrip = _menu;

            Reload(null);
        }

        private FlatButton[] Buttons
        {
            get { return new[] { _btnAdd, _btnEdit, _btnRemove, _btnReload, _btnTrash }; }
        }

        private string SelectedId
        {
            get { return _grid.CurrentRow == null ? null : _grid.CurrentRow.Tag as string; }
        }

        private static bool CanDeletePermanently
        {
            get { return AppSession.Current != null && AppSession.Current.IsAdmin; }
        }

        private bool ConfirmTrash(string text)
        {
            return SuppressTrashConfirmForTest || Msg.Confirm(this, text);
        }

        public void ApplyTheme(ThemeTokens t)
        {
            ThemeApplier.Apply(this, t);
            foreach (FlatButton b in Buttons)
                ThemeApplier.ApplyButton(b, t, null);
            ThemeApplier.ApplyGrid(_grid, t);
        }

        private void Reload(string selectId)
        {
            try
            {
                var rows = _repo.LoadAll();
                _grid.Rows.Clear();
                foreach (BookingPurposeRow row in rows)
                {
                    int index = _grid.Rows.Add(row.Name, row.Note);
                    _grid.Rows[index].Tag = row.Id;
                    if (row.Id == selectId)
                        _grid.CurrentCell = _grid.Rows[index].Cells[0];
                }
            }
            catch (DataAccessException ex)
            {
                Msg.Error(this, "Không tải được danh mục: " + ex.Message);
            }
            _btnEdit.Enabled = _btnRemove.Enabled = _grid.Rows.Count > 0;
        }

        private void Add()
        {
            ShowEditor(null);
        }

        private void Edit()
        {
            string id = SelectedId;
            if (id == null)
                return;
            BookingPurposeRow row = _repo.Load(id);
            if (row == null)
            {
                Msg.Warning(this, BookingPurposeRepository.Gone);
                Reload(null);
                return;
            }
            ShowEditor(row);
        }

        private void ShowEditor(BookingPurposeRow row)
        {
            using (var dlg = new BookingPurposeEditDialog(_session, row))
            {
                if (dlg.ShowDialog(FindForm()) == DialogResult.OK)
                    Reload(dlg.SavedId);
            }
        }

        /// <summary>Xóa = đưa vào thùng rác (không chặn vì đang dùng).</summary>
        private void Remove()
        {
            string id = SelectedId;
            if (id == null)
                return;
            if (!ConfirmTrash(RecycleText.MoveConfirm(1)))
                return;
            try
            {
                string error = _repo.MoveToRecycle(
                    id,
                    AppSession.UserId,
                    deletedName => AuditText.BookingPurposeRecycledEntries(_session.DatabasePath, _session, id, deletedName));
                if (error != null)
                {
                    Msg.Warning(this, error);
                    return;
                }
            }
            catch (DataAccessException ex)
            {
                Msg.Error(this, "Không xóa được dữ liệu: " + ex.Message);
                return;
            }
            Reload(null);
        }

        private void DeletePermanentlySelected()
        {
            string id = SelectedId;
            if (id == null)
                return;
            if (!CanDeletePermanently)
            {
                Msg.Warning(this, RecycleText.PermanentDeleteAdminOnly);
                return;
            }
            if (!ConfirmTrash(RecycleText.PermanentConfirm(1)))
                return;
            try
            {
                string error = _repo.Delete(
                    id,
                    deletedName => AuditText.BookingPurposeDeletedEntries(_session.DatabasePath, _session, id, deletedName));
                if (error != null)
                {
                    Msg.Warning(this, error);
                    return;
                }
            }
            catch (DataAccessException ex)
            {
                Msg.Error(this, "Không xóa được dữ liệu: " + ex.Message);
                return;
            }
            Reload(null);
        }

        private void OpenTrash()
        {
            using (RecycleBinDialog dlg = CreateTrashDialog())
            {
                dlg.ShowDialog(FindForm());
                if (dlg.Changed)
                    Reload(SelectedId);
            }
        }

        internal RecycleBinDialog CreateTrashDialogForTest()
        {
            return CreateTrashDialog();
        }

        private RecycleBinDialog CreateTrashDialog()
        {
            return new RecycleBinDialog(
                "Mục đích đặt",
                LoadTrashItems,
                id => _repo.Restore(id, AppSession.UserId),
                id => _repo.Delete(
                    id, name => AuditText.BookingPurposeDeletedEntries(_session.DatabasePath, _session, id, name)),
                _ => RecycleText.RestoreConfirm(1),
                _ => RecycleText.PermanentConfirm(1),
                true,
                CanDeletePermanently);
        }

        private IList<LookupItem> LoadTrashItems()
        {
            var list = new List<LookupItem>();
            foreach (BookingPurposeRow row in _repo.LoadRecycled())
                list.Add(new LookupItem { Id = row.Id, Name = row.Name });
            return list;
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == Keys.Insert) { Add(); return true; }
            if (keyData == Keys.F4) { Edit(); return true; }
            if (keyData == (Keys.Shift | Keys.Delete) && _grid.ContainsFocus) { DeletePermanentlySelected(); return true; }
            if (keyData == Keys.Delete && _grid.ContainsFocus) { Remove(); return true; }
            if (keyData == Keys.F5) { Reload(SelectedId); return true; }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
                _menu.Dispose();
            base.Dispose(disposing);
        }
    }
}
