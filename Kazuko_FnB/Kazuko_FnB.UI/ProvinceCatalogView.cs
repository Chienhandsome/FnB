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
    /// Màn danh mục Tỉnh thành (danh sách phẳng) mở trong <see cref="CatalogHostDialog"/>:
    /// Thêm / Sửa / Xóa (vào thùng rác) / Tải lại / Thùng rác và "Giá trị mặc định" cho khách mới.
    /// </summary>
    internal sealed class ProvinceCatalogView : Panel
    {
        private readonly UserSession _session;
        private readonly ProvinceRepository _repo;
        private readonly FlatButton _btnAdd = new FlatButton { Text = "Thêm (Insert)", Tag = "add" };
        private readonly FlatButton _btnEdit = new FlatButton { Text = "Sửa (F4)", Tag = "edit" };
        private readonly FlatButton _btnRemove = new FlatButton { Text = "Xóa (Del)", Tag = "danger" };
        private readonly FlatButton _btnReload = new FlatButton { Text = "Tải lại (F5)" };
        private readonly FlatButton _btnTrash = new FlatButton { Text = RecycleText.TrashNodeTitle };
        private readonly ComboBox _default = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
        private readonly DataGridView _grid = new DataGridView();
        private readonly ThemedContextMenu _menu = new ThemedContextMenu();

        internal DataGridView GridForTest { get { return _grid; } }
        internal FlatButton AddButtonForTest { get { return _btnAdd; } }
        internal FlatButton EditButtonForTest { get { return _btnEdit; } }
        internal FlatButton RemoveButtonForTest { get { return _btnRemove; } }
        internal FlatButton ReloadButtonForTest { get { return _btnReload; } }
        internal FlatButton TrashButtonForTest { get { return _btnTrash; } }
        internal bool SuppressTrashConfirmForTest { get; set; }

        public ProvinceCatalogView(UserSession session)
        {
            _session = session;
            _repo = new ProvinceRepository(session.DatabasePath);
            float s = DeviceDpi / 96f;

            ApplyToolbarButtonRoles();
            var bar = new FlowLayoutPanel { Dock = DockStyle.Top, Height = (int)(48 * s), WrapContents = false };
            foreach (FlatButton b in Buttons)
            {
                b.Margin = new Padding((int)(6 * s));
                bar.Controls.Add(b);
            }
            SizeToolbarButtons();
            var defaultBar = new FlowLayoutPanel { Dock = DockStyle.Top, Height = (int)(40 * s), WrapContents = false };
            var lblDefault = new Label { Text = "Giá trị mặc định:", AutoSize = true };
            lblDefault.Margin = new Padding((int)(6 * s), (int)(10 * s), (int)(6 * s), 0);
            _default.Width = (int)(260 * s);
            _default.Margin = new Padding(0, (int)(6 * s), 0, 0);
            defaultBar.Controls.Add(lblDefault);
            defaultBar.Controls.Add(_default);

            _grid.Dock = DockStyle.Fill;
            _grid.ReadOnly = true;
            _grid.AllowUserToAddRows = false;
            _grid.AllowUserToDeleteRows = false;
            _grid.AllowUserToResizeRows = false;
            _grid.MultiSelect = false;
            _grid.RowHeadersVisible = false;
            _grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            _grid.RowTemplate.Height = (int)(34 * s);
            _grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "colName", HeaderText = "Tên tỉnh thành", Width = (int)(320 * s) });
            _grid.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "colNote",
                HeaderText = "Ghi chú",
                AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill
            });

            Controls.Add(_grid);
            Controls.Add(defaultBar);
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
            _default.SelectionChangeCommitted += delegate { SaveDefault(); };

            ThemeManager.ThemeChanged += OnThemeChanged;
            ApplyTheme(ThemeManager.Current);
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

        private void ApplyToolbarButtonRoles()
        {
            _btnAdd.Icon = IconCatalog.Named("plus");
            _btnAdd.Tag = "add";
            _btnEdit.Icon = IconCatalog.Named("view_details");
            _btnEdit.Tag = "edit";
            _btnRemove.Icon = IconCatalog.Named("delete_row");
            _btnRemove.Tag = "danger";
            _btnReload.Icon = IconCatalog.Named("refresh");
            _btnTrash.Icon = IconCatalog.Named("empty_trash");
        }

        private void SizeToolbarButtons()
        {
            float s = DeviceDpi / 96f;
            int minW = (int)(112 * s);
            int h = (int)(36 * s);
            foreach (FlatButton b in Buttons)
            {
                if (b == null)
                    continue;
                int w = MeasureButtonWidth(b, minW, s);
                if (b.Width != w || b.Height != h)
                    b.Size = new Size(w, h);
            }
        }

        private static int MeasureButtonWidth(FlatButton b, int minWidth, float s)
        {
            Font f = b.Font;
            bool needBold = string.Equals(b.Tag as string, "danger", StringComparison.Ordinal)
                && !f.Bold && f.FontFamily.IsStyleAvailable(f.Style | FontStyle.Bold);
            int textW;
            if (needBold)
            {
                using (var bf = new Font(f, f.Style | FontStyle.Bold))
                    textW = TextRenderer.MeasureText(b.Text ?? "", bf).Width;
            }
            else
            {
                textW = TextRenderer.MeasureText(b.Text ?? "", f).Width;
            }
            int iconW = b.Icon != null ? (int)Math.Round((b.IconSize + 6) * s) : 0;
            int pad = (int)Math.Ceiling((b.Icon != null ? 26 : 22) * s);
            return Math.Max(minWidth, textW + iconW + pad);
        }

        protected override void OnFontChanged(EventArgs e)
        {
            base.OnFontChanged(e);
            SizeToolbarButtons();
        }

        private void OnThemeChanged(object sender, EventArgs e)
        {
            if (!IsDisposed)
                ApplyTheme(ThemeManager.Current);
        }

        public void ApplyTheme(ThemeTokens t)
        {
            if (t == null)
                return;
            ThemeApplier.Apply(this, t);
            foreach (FlatButton b in Buttons)
                ThemeApplier.ApplyButton(b, t, b.Tag as string);
            ThemeApplier.ApplyGrid(_grid, t);
            SizeToolbarButtons();
        }

        private void Reload(string selectId)
        {
            try
            {
                var rows = _repo.LoadAll();
                string defaultId = _repo.LoadDefaultId();
                _grid.Rows.Clear();
                _default.Items.Clear();
                _default.Items.Add(new LookupItem { Id = null, Name = "" });
                int defaultIndex = 0;
                foreach (ProvinceRow row in rows)
                {
                    int index = _grid.Rows.Add(row.Name, row.Note);
                    _grid.Rows[index].Tag = row.Id;
                    if (row.Id == selectId)
                        _grid.CurrentCell = _grid.Rows[index].Cells[0];
                    _default.Items.Add(new LookupItem { Id = row.Id, Name = row.Name });
                    if (row.Id == defaultId)
                        defaultIndex = _default.Items.Count - 1;
                }
                _default.SelectedIndex = defaultIndex;
            }
            catch (DataAccessException ex)
            {
                Msg.Error(this, "Không tải được danh mục: " + ex.Message);
            }
            _btnEdit.Enabled = _btnRemove.Enabled = _grid.Rows.Count > 0;
        }

        private void SaveDefault()
        {
            var item = _default.SelectedItem as LookupItem;
            try
            {
                _repo.SaveDefaultId(item == null ? null : item.Id);
            }
            catch (DataAccessException ex)
            {
                Msg.Error(this, "Không ghi được dữ liệu: " + ex.Message);
                Reload(SelectedId);
            }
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
            ProvinceRow row = _repo.Load(id);
            if (row == null)
            {
                Msg.Warning(this, ProvinceRepository.Gone);
                Reload(null);
                return;
            }
            ShowEditor(row);
        }

        private void ShowEditor(ProvinceRow row)
        {
            using (var dlg = new ProvinceEditDialog(_session, row))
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
                    deletedName => AuditText.ProvinceRecycledEntries(_session.DatabasePath, _session, id, deletedName));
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
                    deletedName => AuditText.ProvinceDeletedEntries(_session.DatabasePath, _session, id, deletedName));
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
                "Tỉnh thành",
                LoadTrashItems,
                id => _repo.Restore(id, AppSession.UserId),
                id => _repo.Delete(
                    id, name => AuditText.ProvinceDeletedEntries(_session.DatabasePath, _session, id, name)),
                _ => RecycleText.RestoreConfirm(1),
                _ => RecycleText.PermanentConfirm(1),
                true,
                CanDeletePermanently);
        }

        private IList<LookupItem> LoadTrashItems()
        {
            var list = new List<LookupItem>();
            foreach (ProvinceRow row in _repo.LoadRecycled())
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
            {
                ThemeManager.ThemeChanged -= OnThemeChanged;
                _menu.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
