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
    /// Danh mục Đơn vị tính (danh sách phẳng) mở trong <see cref="CatalogHostDialog"/> từ ô ĐVT của hộp mặt hàng
    /// (app gốc không có menu riêng, spec docs/specs/danh-muc-don-vi-tinh.md §3): Thêm / Sửa / Xóa (vào thùng rác) /
    /// Tải lại / Thùng rác và "Giá trị mặc định" cho mặt hàng mới. Quyền theo Danh mục mặt hàng.
    /// </summary>
    internal sealed class UnitCatalogView : Panel
    {
        private readonly UserSession _session;
        private readonly UnitRepository _repo;
        private readonly FlatButton _btnAdd = new FlatButton { Text = "Thêm (Insert)" };
        private readonly FlatButton _btnEdit = new FlatButton { Text = "Sửa (F4)" };
        private readonly FlatButton _btnRemove = new FlatButton { Text = "Xóa (Del)", Tag = "danger" };
        private readonly FlatButton _btnReload = new FlatButton { Text = "Tải lại (F5)" };
        private readonly FlatButton _btnTrash = new FlatButton { Text = RecycleText.TrashNodeTitle };
        private readonly ComboBox _default = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
        private readonly DataGridView _grid = new DataGridView();
        private readonly ThemedContextMenu _menu = new ThemedContextMenu();
        private readonly List<Image> _thumbs = new List<Image>();
        private readonly bool _canAdd;
        private readonly bool _canEdit;
        private readonly bool _canRemove;

        internal DataGridView GridForTest { get { return _grid; } }

        public UnitCatalogView(UserSession session)
        {
            _session = session;
            _repo = new UnitRepository(session.DatabasePath);
            _canAdd = AppSession.Can(ProductText.FunctionName, RoleModes.Add);
            _canEdit = AppSession.Can(ProductText.FunctionName, RoleModes.Edit);
            _canRemove = AppSession.Can(ProductText.FunctionName, RoleModes.Remove);
            float s = DeviceDpi / 96f;

            var bar = new FlowLayoutPanel { Dock = DockStyle.Top, Height = (int)(48 * s), WrapContents = false };
            foreach (FlatButton b in Buttons)
            {
                b.Size = new Size((int)(112 * s), (int)(36 * s));
                b.Margin = new Padding((int)(6 * s));
                bar.Controls.Add(b);
            }
            _btnAdd.Visible = _canAdd;
            _btnEdit.Visible = _canEdit;
            _btnRemove.Visible = _btnTrash.Visible = _canRemove;

            var defaultBar = new FlowLayoutPanel { Dock = DockStyle.Top, Height = (int)(40 * s), WrapContents = false };
            var lblDefault = new Label { Text = "Giá trị mặc định:", AutoSize = true };
            lblDefault.Margin = new Padding((int)(6 * s), (int)(10 * s), (int)(6 * s), 0);
            _default.Width = (int)(260 * s);
            _default.Margin = new Padding(0, (int)(6 * s), 0, 0);
            _default.Enabled = _canEdit;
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
            _grid.Columns.Add(new DataGridViewImageColumn
            {
                Name = "colImage",
                HeaderText = "",
                Width = (int)(40 * s),
                ImageLayout = DataGridViewImageCellLayout.Zoom,
                DefaultCellStyle = { NullValue = null }
            });
            _grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "colName", HeaderText = "Tên đơn vị tính", Width = (int)(220 * s) });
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
                    _grid.CurrentCell = _grid.Rows[e.RowIndex].Cells[1];
            };
            if (_canAdd)
                _menu.AddItem("Thêm mới", Keys.Insert, delegate { Add(); });
            if (_canEdit)
                _menu.AddItem("Chỉnh sửa", Keys.F4, delegate { Edit(); });
            if (_canRemove)
                _menu.AddItem("Xóa", Keys.Delete, delegate { Remove(); });
            _menu.AddItem("Tải lại", Keys.F5, delegate { Reload(SelectedId); });
            _grid.ContextMenuStrip = _menu;
            _default.SelectionChangeCommitted += delegate { SaveDefault(); };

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

        private string SelectedName
        {
            get { return _grid.CurrentRow == null ? "" : Convert.ToString(_grid.CurrentRow.Cells[1].Value); }
        }

        /// <summary>Xóa vĩnh viễn: tạm chỉ quản trị (thung-rac-danh-muc §3, như CatalogView).</summary>
        private static bool CanDeletePermanently
        {
            get { return AppSession.Current != null && AppSession.Current.IsAdmin; }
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
                List<UnitRow> rows = _repo.LoadAll();
                string defaultId = _repo.LoadDefaultId();
                Dictionary<string, Image> thumbs = LoadThumbs(rows);
                _grid.Rows.Clear();
                _default.Items.Clear();
                _default.Items.Add(new LookupItem { Id = null, Name = "" });
                int defaultIndex = 0;
                foreach (UnitRow row in rows)
                {
                    Image thumb = null;
                    if (!string.IsNullOrEmpty(row.ImageId))
                        thumbs.TryGetValue(row.ImageId, out thumb);
                    int index = _grid.Rows.Add(thumb, row.Name, row.Note);
                    _grid.Rows[index].Tag = row.Id;
                    if (row.Id == selectId)
                        _grid.CurrentCell = _grid.Rows[index].Cells[1];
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

        private Dictionary<string, Image> LoadThumbs(List<UnitRow> rows)
        {
            DisposeThumbs();
            var result = new Dictionary<string, Image>(StringComparer.Ordinal);
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (UnitRow r in rows)
                if (!string.IsNullOrEmpty(r.ImageId))
                    ids.Add(r.ImageId);
            if (ids.Count == 0)
                return result;
            try
            {
                int px = Math.Max(16, (int)Math.Round(20 * DeviceDpi / 96f));
                foreach (ImageRecord rec in new ImageRepository(_session.DatabasePath).LoadByIds(ids))
                {
                    if (rec.Data == null || rec.Data.Length == 0 || result.ContainsKey(rec.Id))
                        continue;
                    Bitmap thumb = ImageUtil.Thumb(rec.Data, px);
                    if (thumb == null)
                        continue;
                    result[rec.Id] = thumb;
                    _thumbs.Add(thumb);
                }
            }
            catch (Exception)
            {
                // Ảnh hỏng hoặc không đọc được: lưới vẫn hiện chữ.
            }
            return result;
        }

        private void DisposeThumbs()
        {
            foreach (Image img in _thumbs)
                img.Dispose();
            _thumbs.Clear();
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
            if (_canAdd)
                ShowEditor(null);
        }

        private void Edit()
        {
            string id = SelectedId;
            if (id == null || !_canEdit)
                return;
            UnitRow row = _repo.Load(id);
            if (row == null)
            {
                Msg.Warning(this, UnitText.Gone);
                Reload(null);
                return;
            }
            ShowEditor(row);
        }

        private void ShowEditor(UnitRow row)
        {
            using (var dlg = new UnitEditDialog(_session, row))
            {
                if (dlg.ShowDialog(FindForm()) == DialogResult.OK)
                    Reload(dlg.SavedId);
            }
        }

        /// <summary>Xóa = đưa vào thùng rác (không chặn vì đang dùng), như app gốc.</summary>
        private void Remove()
        {
            string id = SelectedId;
            if (id == null || !_canRemove)
                return;
            if (!Msg.Confirm(this, UnitText.MoveConfirm(SelectedName)))
                return;
            try
            {
                string error = _repo.MoveToRecycle(
                    id,
                    AppSession.UserId,
                    deletedName => AuditText.UnitRecycledEntries(_session.DatabasePath, _session, id, deletedName));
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
            if (!_canRemove)
                return;
            using (var dlg = new RecycleBinDialog(
                UnitText.Kind,
                LoadTrashItems,
                id => _repo.Restore(id, AppSession.UserId),
                id => _repo.DeletePermanently(
                    id, name => AuditText.UnitDeletedEntries(_session.DatabasePath, _session, id, name)),
                UnitText.RestoreConfirm,
                UnitText.PermanentConfirm,
                true,
                CanDeletePermanently))
            {
                dlg.ShowDialog(FindForm());
                if (dlg.Changed)
                    Reload(SelectedId);
            }
        }

        private IList<LookupItem> LoadTrashItems()
        {
            var list = new List<LookupItem>();
            foreach (UnitRow row in _repo.LoadRecycled())
                list.Add(new LookupItem { Id = row.Id, Name = row.Name });
            return list;
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == Keys.Insert) { Add(); return true; }
            if (keyData == Keys.F4) { Edit(); return true; }
            if (keyData == Keys.Delete && _grid.ContainsFocus) { Remove(); return true; }
            if (keyData == Keys.F5) { Reload(SelectedId); return true; }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _menu.Dispose();
                DisposeThumbs();
            }
            base.Dispose(disposing);
        }
    }
}
