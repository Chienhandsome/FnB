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
    /// Danh mục Loại phòng (DLOAIPHONG, docs/specs/danh-muc-loai-phong/): tab HOẠT ĐỘNG > Danh mục loại phòng
    /// và hộp "Danh mục" của các ô chọn loại phòng. Quyền dùng chức năng "Danh mục bàn khu vực" (Q2).
    /// </summary>
    internal sealed class RoomTypeCatalogView : Panel
    {
        private readonly UserSession _session;
        private readonly RoomTypeRepository _repo;
        private readonly FlatButton _btnAdd = new FlatButton { Text = "Thêm (Insert)", Tag = "add" };
        private readonly FlatButton _btnEdit = new FlatButton { Text = "Sửa (F4)", Tag = "edit" };
        private readonly FlatButton _btnRemove = new FlatButton { Text = "Xóa (Del)", Tag = "danger" };
        private readonly FlatButton _btnReload = new FlatButton { Text = "Làm mới (F5)" };
        private readonly FlatButton _btnTrash = new FlatButton { Text = RecycleText.TrashNodeTitle };
        private readonly InputBox _search = new InputBox { Placeholder = "Tìm tên loại phòng (F3)" };
        private readonly DataGridView _grid = new DataGridView();
        private readonly ThemedContextMenu _menu = new ThemedContextMenu();
        private List<RoomTypeRow> _rows = new List<RoomTypeRow>();

        public RoomTypeCatalogView(UserSession session)
        {
            _session = session;
            _repo = new RoomTypeRepository(session.DatabasePath);
            float s = DeviceDpi / 96f;

            ApplyToolbarButtonRoles();
            var bar = new FlowLayoutPanel { Dock = DockStyle.Top, Height = (int)(48 * s), WrapContents = false };
            foreach (FlatButton b in Buttons)
            {
                b.Margin = new Padding((int)(6 * s));
                bar.Controls.Add(b);
            }
            SizeToolbarButtons();
            _search.Size = new Size((int)(240 * s), (int)(36 * s));
            _search.Margin = new Padding((int)(12 * s), (int)(6 * s), (int)(6 * s), (int)(6 * s));
            bar.Controls.Add(_search);

            _grid.Dock = DockStyle.Fill;
            _grid.ReadOnly = true;
            _grid.AllowUserToAddRows = false;
            _grid.AllowUserToDeleteRows = false;
            _grid.AllowUserToResizeRows = false;
            _grid.MultiSelect = false;
            _grid.RowHeadersVisible = false;
            _grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            _grid.RowTemplate.Height = (int)(34 * s);
            _grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "colName", HeaderText = "Tên loại phòng", Width = (int)(280 * s) });
            _grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "colFore", HeaderText = "Màu chữ", Width = (int)(110 * s) });
            _grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "colBack", HeaderText = "Màu nền", Width = (int)(110 * s) });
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
            _search.TextChanged += delegate { Fill(SelectedId); };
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
            _grid.CellPainting += OnCellPainting;
            _grid.SelectionChanged += delegate { UpdateButtons(); };
            _menu.AddItem("Thêm mới", Keys.Insert, delegate { Add(); });
            _menu.AddItem("Chỉnh sửa", Keys.F4, delegate { Edit(); });
            _menu.AddItem("Xóa", Keys.Delete, delegate { Remove(); });
            _menu.AddItem("Làm mới", Keys.F5, delegate { Reload(SelectedId); });
            _grid.ContextMenuStrip = _menu;

            ThemeManager.ThemeChanged += OnThemeChanged;
            ApplyTheme(ThemeManager.Current);
            Reload(null);
        }

        internal DataGridView GridForTest { get { return _grid; } }
        internal FlatButton AddButtonForTest { get { return _btnAdd; } }
        internal FlatButton EditButtonForTest { get { return _btnEdit; } }
        internal FlatButton RemoveButtonForTest { get { return _btnRemove; } }
        internal FlatButton ReloadButtonForTest { get { return _btnReload; } }
        internal FlatButton TrashButtonForTest { get { return _btnTrash; } }
        internal bool SuppressTrashConfirmForTest { get; set; }

        private FlatButton[] Buttons
        {
            get { return new[] { _btnAdd, _btnEdit, _btnRemove, _btnReload, _btnTrash }; }
        }

        private static bool Can(int mode)
        {
            return AppSession.Can(RoomRules.FunctionName, mode);
        }

        private static bool CanDeletePermanently
        {
            get { return AppSession.Current != null && AppSession.Current.IsAdmin; }
        }

        private bool ConfirmTrash(string text)
        {
            return SuppressTrashConfirmForTest || Msg.Confirm(this, text);
        }

        private string SelectedId
        {
            get { return _grid.CurrentRow == null ? null : _grid.CurrentRow.Tag as string; }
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
            _grid.Invalidate();
        }

        private void Reload(string selectId)
        {
            if (!Can(RoleModes.View))
            {
                _rows = new List<RoomTypeRow>();
                Fill(null);
                return;
            }
            try
            {
                _rows = _repo.LoadAll();
            }
            catch (DataAccessException ex)
            {
                _rows = new List<RoomTypeRow>();
                Msg.Error(this, "Không tải được danh mục: " + ex.Message);
            }
            Fill(selectId);
        }

        private void Fill(string selectId)
        {
            string key = CatalogRepository.Fold((_search.Text ?? "").Trim());
            _grid.Rows.Clear();
            foreach (RoomTypeRow row in _rows)
            {
                if (key.Length > 0 && CatalogRepository.Fold(row.Name).IndexOf(key, StringComparison.Ordinal) < 0)
                    continue;
                int index = _grid.Rows.Add(row.Name, "", "", row.Note);
                DataGridViewRow gr = _grid.Rows[index];
                gr.Tag = row.Id;
                gr.Cells[1].Tag = row.ForeArgb;
                gr.Cells[2].Tag = row.BackArgb;
                if (row.Id == selectId)
                    _grid.CurrentCell = gr.Cells[0];
            }
            UpdateButtons();
        }

        // Ô Màu chữ / Màu nền: ô màu đúng màu đã lưu (dữ liệu người dùng chọn), viền theo token.
        private void OnCellPainting(object sender, DataGridViewCellPaintingEventArgs e)
        {
            if (e.RowIndex < 0 || (e.ColumnIndex != 1 && e.ColumnIndex != 2))
                return;
            object tag = _grid.Rows[e.RowIndex].Cells[e.ColumnIndex].Tag;
            if (!(tag is int))
                return;
            int argb = (int)tag;
            e.Paint(e.CellBounds, DataGridViewPaintParts.Background | DataGridViewPaintParts.Border | DataGridViewPaintParts.SelectionBackground);
            if (argb != 0)
            {
                float s = DeviceDpi / 96f;
                var box = new Rectangle(e.CellBounds.X + (int)(10 * s), e.CellBounds.Y + (int)(7 * s),
                    e.CellBounds.Width - (int)(20 * s), e.CellBounds.Height - (int)(14 * s));
                using (var fill = new SolidBrush(DataColor.FromArgbOr(argb, argb)))
                    e.Graphics.FillRectangle(fill, box);
                using (var pen = new Pen(ThemeManager.Current.Border))
                    e.Graphics.DrawRectangle(pen, box);
            }
            e.Handled = true;
        }

        private void UpdateButtons()
        {
            bool has = SelectedId != null;
            _btnAdd.Enabled = Can(RoleModes.Add);
            _btnEdit.Enabled = has && (Can(RoleModes.Edit) || Can(RoleModes.View));
            _btnEdit.Text = has && !Can(RoleModes.Edit) ? "Xem (F4)" : "Sửa (F4)";
            _btnRemove.Enabled = has && Can(RoleModes.Remove);
            _btnTrash.Enabled = Can(RoleModes.View);
        }

        private void Add()
        {
            if (!Can(RoleModes.Add))
                return;
            ShowEditor(null, false);
        }

        private void Edit()
        {
            string id = SelectedId;
            if (id == null || !(Can(RoleModes.Edit) || Can(RoleModes.View)))
                return;
            RoomTypeRow row;
            try
            {
                row = _repo.Load(id);
            }
            catch (DataAccessException ex)
            {
                Msg.Error(this, "Không tải được dữ liệu: " + ex.Message);
                return;
            }
            if (row == null)
            {
                Msg.Warning(this, RoomTypeRepository.Gone);
                Reload(null);
                return;
            }
            ShowEditor(row, !Can(RoleModes.Edit));
        }

        private void ShowEditor(RoomTypeRow row, bool readOnly)
        {
            using (var dlg = new RoomTypeEditDialog(_session, row, readOnly))
            {
                if (dlg.ShowDialog(FindForm()) == DialogResult.OK)
                    Reload(dlg.SavedId);
            }
        }

        /// <summary>Xóa = đưa vào thùng rác (không chặn vì đang dùng).</summary>
        private void Remove()
        {
            string id = SelectedId;
            if (id == null || !Can(RoleModes.Remove))
                return;
            if (!ConfirmTrash(RecycleText.MoveConfirm(1)))
                return;
            try
            {
                string error = _repo.MoveToRecycle(
                    id,
                    AppSession.UserId,
                    deletedName => AuditText.RoomTypeRecycledEntries(_session.DatabasePath, _session, id, deletedName));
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
            if (id == null || !Can(RoleModes.Remove))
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
                    deletedName => AuditText.RoomTypeDeletedEntries(_session.DatabasePath, _session, id, deletedName));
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
            if (!Can(RoleModes.View))
                return;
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
            bool canRemove = Can(RoleModes.Remove);
            return new RecycleBinDialog(
                "Loại phòng",
                LoadTrashItems,
                id => _repo.Restore(id, AppSession.UserId),
                id => _repo.Delete(
                    id, name => AuditText.RoomTypeDeletedEntries(_session.DatabasePath, _session, id, name)),
                _ => RecycleText.RestoreConfirm(1),
                _ => RecycleText.PermanentConfirm(1),
                canRemove,
                canRemove && CanDeletePermanently);
        }

        private IList<LookupItem> LoadTrashItems()
        {
            var list = new List<LookupItem>();
            foreach (RoomTypeRow row in _repo.LoadRecycled())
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
            if (keyData == Keys.F3) { _search.Inner.Focus(); _search.Inner.SelectAll(); return true; }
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
