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
    /// Danh mục Loại mặt hàng (danh sách phẳng có icon) mở trong <see cref="CatalogHostDialog"/> từ ô "Khác"
    /// của hộp mặt hàng (app gốc không có menu riêng, spec docs/specs/loai-mat-hang-khac.md §2):
    /// hiện đủ 8 loại có sẵn (0..7) + loại tự thêm; Thêm mới / Chỉnh sửa / Xóa (vào thùng rác) / Làm mới / Thùng rác
    /// và "Giá trị mặc định" lưu STABLEDESC.DEFAULTID. Quyền theo Danh mục mặt hàng.
    /// </summary>
    internal sealed class ProductTypeCatalogView : Panel
    {
        private readonly UserSession _session;
        private readonly ProductTypeRepository _repo;
        private readonly FlatButton _btnAdd = new FlatButton { Text = "Thêm mới (Insert)", Tag = "add" };
        private readonly FlatButton _btnEdit = new FlatButton { Text = "Chỉnh sửa (F4)", Tag = "edit" };
        private readonly FlatButton _btnRemove = new FlatButton { Text = "Xóa (Del)", Tag = "danger" };
        private readonly FlatButton _btnReload = new FlatButton { Text = "Làm mới (F5)" };
        private readonly FlatButton _btnTrash = new FlatButton { Text = RecycleText.TrashNodeTitle };
        private readonly ComboBox _default = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
        private readonly DataGridView _grid = new DataGridView();
        private readonly ThemedContextMenu _menu = new ThemedContextMenu();
        private readonly List<Image> _thumbs = new List<Image>();
        private readonly bool _canAdd;
        private readonly bool _canEdit;
        private readonly bool _canRemove;

        internal DataGridView GridForTest { get { return _grid; } }
        internal ComboBox DefaultComboForTest { get { return _default; } }
        internal FlatButton AddButtonForTest { get { return _btnAdd; } }
        internal FlatButton EditButtonForTest { get { return _btnEdit; } }
        internal FlatButton RemoveButtonForTest { get { return _btnRemove; } }
        internal FlatButton ReloadButtonForTest { get { return _btnReload; } }
        internal FlatButton TrashButtonForTest { get { return _btnTrash; } }
        internal bool SuppressTrashConfirmForTest { get; set; }

        public ProductTypeCatalogView(UserSession session)
        {
            _session = session;
            _repo = new ProductTypeRepository(session.DatabasePath);
            _canAdd = AppSession.Can(ProductText.FunctionName, RoleModes.Add);
            _canEdit = AppSession.Can(ProductText.FunctionName, RoleModes.Edit);
            _canRemove = AppSession.Can(ProductText.FunctionName, RoleModes.Remove);
            float s = DeviceDpi / 96f;

            ApplyToolbarButtonRoles();
            var bar = new FlowLayoutPanel { Dock = DockStyle.Top, Height = (int)(48 * s), WrapContents = false };
            FlatButton[] buttons = Buttons;
            for (int i = 0; i < buttons.Length; i++)
            {
                buttons[i].Margin = new Padding((int)(6 * s));
                bar.Controls.Add(buttons[i]);
            }
            SizeToolbarButtons();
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
            _grid.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "colName",
                HeaderText = "Tên loại mặt hàng",
                AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill
            });
            _grid.Columns.Add(new DataGridViewCheckBoxColumn
            {
                Name = "colCanSell",
                HeaderText = "Có bán hàng",
                Width = (int)(104 * s)
            });
            _grid.Columns.Add(new DataGridViewCheckBoxColumn
            {
                Name = "colHasStock",
                HeaderText = "Có tồn kho",
                Width = (int)(98 * s)
            });
            _grid.Columns.Add(new DataGridViewCheckBoxColumn
            {
                Name = "colHasRecipe",
                HeaderText = "Có định lượng",
                Width = (int)(114 * s)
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
            _menu.AddItem("Làm mới", Keys.F5, delegate { Reload(SelectedId); });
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

        private string SelectedName
        {
            get { return _grid.CurrentRow == null ? "" : Convert.ToString(_grid.CurrentRow.Cells[1].Value); }
        }

        /// <summary>Xóa vĩnh viễn: tạm chỉ quản trị (thung-rac-danh-muc §3, như UnitCatalogView).</summary>
        private static bool CanDeletePermanently
        {
            get { return AppSession.Current != null && AppSession.Current.IsAdmin; }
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
            int[] minWidths = { 138, 122, 98, 116, 104 };
            int h = (int)(36 * s);
            FlatButton[] buttons = Buttons;
            for (int i = 0; i < buttons.Length; i++)
            {
                FlatButton b = buttons[i];
                if (b == null)
                    continue;
                int w = MeasureButtonWidth(b, (int)(minWidths[i] * s), s);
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

        internal void Reload(string selectId)
        {
            try
            {
                List<ProductTypeRow> rows = _repo.LoadAll();
                string defaultId = _repo.LoadDefaultId();
                Dictionary<string, Image> thumbs = LoadThumbs(rows);
                _grid.Rows.Clear();
                _default.Items.Clear();
                _default.Items.Add(new LookupItem { Id = null, Name = "" });
                int defaultIndex = 0;
                foreach (ProductTypeRow row in rows)
                {
                    Image thumb = null;
                    if (!string.IsNullOrEmpty(row.ImageId))
                        thumbs.TryGetValue(row.ImageId, out thumb);
                    int index = _grid.Rows.Add(thumb, row.Name, row.CanSell, row.HasStock, row.HasRecipe);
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

        internal void CommitDefaultSelectionForTest(string id)
        {
            for (int i = 0; i < _default.Items.Count; i++)
            {
                var item = _default.Items[i] as LookupItem;
                if (item != null && string.Equals(item.Id ?? "", id ?? "", StringComparison.Ordinal))
                {
                    _default.SelectedIndex = i;
                    SaveDefault();
                    return;
                }
            }
        }

        internal RecycleBinDialog CreateTrashDialogForTest()
        {
            return CreateTrashDialog();
        }

        private Dictionary<string, Image> LoadThumbs(List<ProductTypeRow> rows)
        {
            DisposeThumbs();
            var result = new Dictionary<string, Image>(StringComparer.Ordinal);
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (ProductTypeRow r in rows)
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
            ProductTypeRow row = _repo.Load(id);
            if (row == null)
            {
                Msg.Warning(this, ProductTypeText.Gone);
                Reload(null);
                return;
            }
            ShowEditor(row);
        }

        private void ShowEditor(ProductTypeRow row)
        {
            using (var dlg = new ProductTypeEditDialog(_session, row))
            {
                if (dlg.ShowDialog(FindForm()) == DialogResult.OK)
                    Reload(dlg.SavedId);
            }
        }

        /// <summary>Xóa = đưa vào thùng rác (không chặn vì đang dùng), như ĐVT và app gốc.</summary>
        private void Remove()
        {
            string id = SelectedId;
            if (id == null || !_canRemove)
                return;
            if (!SuppressTrashConfirmForTest && !Msg.Confirm(this, ProductTypeText.MoveConfirm(SelectedName)))
                return;
            try
            {
                string error = _repo.MoveToRecycle(
                    id,
                    AppSession.UserId,
                    deletedName => AuditText.ProductTypeRecycledEntries(_session.DatabasePath, _session, id, deletedName));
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

        private RecycleBinDialog CreateTrashDialog()
        {
            return new RecycleBinDialog(
                ProductTypeText.Kind,
                LoadTrashItems,
                id => _repo.Restore(id, AppSession.UserId),
                id => _repo.DeletePermanently(
                    id, name => AuditText.ProductTypeDeletedEntries(_session.DatabasePath, _session, id, name)),
                ProductTypeText.RestoreConfirm,
                ProductTypeText.PermanentConfirm,
                true,
                CanDeletePermanently);
        }

        private void OpenTrash()
        {
            if (!_canRemove)
                return;
            using (RecycleBinDialog dlg = CreateTrashDialog())
            {
                dlg.ShowDialog(FindForm());
                if (dlg.Changed)
                    Reload(SelectedId);
            }
        }

        private IList<LookupItem> LoadTrashItems()
        {
            var list = new List<LookupItem>();
            foreach (ProductTypeRow row in _repo.LoadRecycled())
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
                ThemeManager.ThemeChanged -= OnThemeChanged;
                _menu.Dispose();
                DisposeThumbs();
            }
            base.Dispose(disposing);
        }
    }
}
