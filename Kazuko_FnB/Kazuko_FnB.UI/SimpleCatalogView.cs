using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Controls;
using Kazuko_FnB.UI.Dialogs;

namespace Kazuko_FnB.UI
{
    /// <summary>Một dòng hiển thị trên lưới ảnh + tên của hộp danh mục gọn <see cref="SimpleCatalogView"/>.</summary>
    internal sealed class SimpleCatalogItem
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public string ImageId { get; set; }
        /// <summary>Cấp thụt lề (0 cho danh sách phẳng; dùng lại cho nhóm cây thụt lề ở Đợt 4).</summary>
        public int IndentLevel { get; set; }
    }

    /// <summary>
    /// Lớp nền dùng chung cho các danh mục mở dạng hộp thoại gọn (spec docs/specs/danh-muc-hop-thoai/index.md):
    /// thanh 5 nút (Thêm mới, Xóa, Chỉnh sửa, Làm mới, Thùng rác), ô "Giá trị mặc định" (STABLEDESC.DEFAULTID),
    /// lưới 2 cột ảnh + tên, menu chuột phải, phím tắt Insert/F4/Del/F5, đổi bảng màu trực tiếp và Thùng rác.
    /// Phần nạp dữ liệu và thao tác CRUD/thùng rác đặt tại <c>SimpleCatalogView.Actions.cs</c>.
    /// </summary>
    internal abstract partial class SimpleCatalogView : Panel
    {
        protected const int CompactWidth96 = 520;
        protected const int CompactHeight96 = 580;
        protected const int MinWidth96 = 460;
        protected const int MinHeight96 = 380;

        private readonly UserSession _session;
        private readonly FlowLayoutPanel _bar = new FlowLayoutPanel { Dock = DockStyle.Top, WrapContents = false };
        private readonly Panel _defaultBar = new Panel { Dock = DockStyle.Top };
        private readonly Label _lblDefault = new Label { Text = "Giá trị mặc định:", AutoSize = true, UseMnemonic = false };
        private readonly ComboBox _default = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
        private readonly FlatButton _btnAdd = new FlatButton { Text = "Thêm mới", Tag = "add" };
        private readonly FlatButton _btnRemove = new FlatButton { Text = "Xóa", Tag = "danger" };
        private readonly FlatButton _btnEdit = new FlatButton { Text = "Chỉnh sửa", Tag = "edit" };
        private readonly FlatButton _btnReload = new FlatButton { Text = "Làm mới" };
        private readonly FlatButton _btnTrash = new FlatButton { Text = RecycleText.TrashNodeTitle };
        private readonly DataGridView _grid = new DataGridView();
        private readonly ThemedContextMenu _menu = new ThemedContextMenu();
        private readonly List<Image> _thumbs = new List<Image>();

        private bool _canView;
        private bool _canAdd;
        private bool _canEdit;
        private bool _canRemove;
        private bool _initialized;

        internal DataGridView GridForTest { get { return _grid; } }
        internal ComboBox DefaultComboForTest { get { return _default; } }
        internal FlatButton AddButtonForTest { get { return _btnAdd; } }
        internal FlatButton EditButtonForTest { get { return _btnEdit; } }
        internal FlatButton RemoveButtonForTest { get { return _btnRemove; } }
        internal FlatButton ReloadButtonForTest { get { return _btnReload; } }
        internal FlatButton TrashButtonForTest { get { return _btnTrash; } }
        internal ThemedContextMenu ContextMenuForTest { get { return _menu; } }
        internal bool SuppressPopupForTest { get; set; }
        internal string LastMessageForTest { get; private set; }

        protected UserSession Session { get { return _session; } }
        protected DataGridView Grid { get { return _grid; } }

        protected abstract string CatalogKindName { get; }
        protected abstract string NameColumnHeader { get; }
        protected abstract bool CanView { get; }
        protected abstract bool CanAdd { get; }
        protected abstract bool CanEdit { get; }
        protected abstract bool CanRemove { get; }
        protected virtual bool ShowDefaultBar { get { return true; } }
        protected virtual bool SupportsReadOnlyOpen { get { return true; } }

        protected SimpleCatalogView(UserSession session)
        {
            _session = session ?? AppSession.Current;
            AutoScroll = false;
            float s = DeviceDpi / 96f;

            ApplyToolbarButtonRoles();
            _bar.Height = (int)Math.Round(46 * s);
            _bar.Padding = new Padding((int)Math.Round(4 * s), 0, (int)Math.Round(4 * s), 0);
            foreach (FlatButton b in Buttons)
            {
                b.Margin = new Padding(0, (int)Math.Round(5 * s), (int)Math.Round(4 * s), (int)Math.Round(5 * s));
                _bar.Controls.Add(b);
            }
            _bar.Resize += delegate { FitToolbarToWidth(); };

            _defaultBar.Height = (int)Math.Round(38 * s);
            _defaultBar.Controls.Add(_lblDefault);
            _defaultBar.Controls.Add(_default);
            _defaultBar.Resize += delegate { LayoutDefaultBar(); };
            LayoutDefaultBar();

            _grid.Dock = DockStyle.Fill;
            _grid.ReadOnly = true;
            _grid.AllowUserToAddRows = false;
            _grid.AllowUserToDeleteRows = false;
            _grid.AllowUserToResizeRows = false;
            _grid.MultiSelect = false;
            _grid.RowHeadersVisible = false;
            _grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            _grid.RowTemplate.Height = (int)Math.Round(34 * s);
            _grid.Columns.Add(new DataGridViewImageColumn
            {
                Name = "colImage",
                HeaderText = "",
                Width = (int)Math.Round(40 * s),
                ImageLayout = DataGridViewImageCellLayout.Zoom,
                DefaultCellStyle = { NullValue = null }
            });
            _grid.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "colName",
                HeaderText = "Tên",
                AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill
            });

            Controls.Add(_grid);
            Controls.Add(_defaultBar);
            Controls.Add(_bar);

            _btnAdd.Click += delegate { Add(); };
            _btnRemove.Click += delegate { Remove(); };
            _btnEdit.Click += delegate { Edit(); };
            _btnReload.Click += delegate { Reload(SelectedId); };
            _btnTrash.Click += delegate { OpenTrash(); };
            _grid.SelectionChanged += delegate { UpdateButtons(); };
            _grid.CellDoubleClick += delegate(object sender, DataGridViewCellEventArgs e)
            {
                if (e.RowIndex >= 0)
                    OpenSelected();
            };
            _grid.CellMouseDown += delegate(object sender, DataGridViewCellMouseEventArgs e)
            {
                if (e.Button == MouseButtons.Right && e.RowIndex >= 0)
                    _grid.CurrentCell = _grid.Rows[e.RowIndex].Cells[1];
            };

            _grid.ContextMenuStrip = _menu;
            _default.SelectionChangeCommitted += delegate { SaveDefault(); };
            ThemeManager.ThemeChanged += OnThemeChanged;
        }

        /// <summary>Gọi ở cuối constructor lớp con sau khi đã khởi tạo repository/service.</summary>
        protected void InitializeCatalog()
        {
            if (_initialized)
                return;
            _initialized = true;

            _canView = CanView;
            _canAdd = CanAdd;
            _canEdit = CanEdit;
            _canRemove = CanRemove;

            if (_grid.Columns.Count > 1)
                _grid.Columns[1].HeaderText = NameColumnHeader ?? "Tên";

            _btnAdd.Visible = _canAdd;
            _btnRemove.Visible = _btnTrash.Visible = _canRemove;
            _btnEdit.Visible = _canEdit;
            _btnReload.Visible = true;

            _defaultBar.Visible = ShowDefaultBar;
            _default.Enabled = _canEdit;

            BuildContextMenu();
            SizeToolbarButtons();
            LayoutDefaultBar();
            ApplyTheme(ThemeManager.Current);
            Reload(null);
        }

        protected static CatalogHostDialog CreateHostDialogForView(
            SimpleCatalogView view,
            string title,
            string subtitle,
            IWin32Window owner)
        {
            var host = new CatalogHostDialog(
                view,
                title,
                delegate(ThemeTokens t) { view.ApplyTheme(t); },
                owner,
                subtitle,
                new Size(CompactWidth96, CompactHeight96),
                new Size(MinWidth96, MinHeight96));
            int chromeW = host.Padding.Horizontal + host.BodyForTest.Padding.Horizontal + (int)Math.Ceiling(4 * host.DeviceDpi / 96f);
            int neededW = view.RequiredToolbarWidth() + chromeW;
            Rectangle wa = Screen.PrimaryScreen.WorkingArea;
            var ownerCtl = owner as Control;
            if (ownerCtl != null && !ownerCtl.IsDisposed)
                wa = Screen.FromControl(ownerCtl).WorkingArea;
            if (neededW > host.Width && wa.Width > 0)
                host.Width = Math.Min(neededW, wa.Width);
            return host;
        }

        protected static void ShowCatalogDialogForView(
            IWin32Window owner,
            UserSession session,
            Func<UserSession, IWin32Window, CatalogHostDialog> createDialog,
            Func<IWin32Window, CatalogHostDialog, DialogResult> testOpener)
        {
            if (session == null || string.IsNullOrEmpty(session.DatabasePath))
                return;
            try
            {
                using (CatalogHostDialog dlg = createDialog(session, owner))
                {
                    if (testOpener != null)
                        testOpener(owner, dlg);
                    else
                        dlg.ShowDialog(owner);
                }
            }
            catch (Exception ex)
            {
                Msg.Error(owner, "Không mở được danh mục: " + UserError.Text(ex));
            }
        }

        private FlatButton[] Buttons
        {
            get { return new[] { _btnAdd, _btnRemove, _btnEdit, _btnReload, _btnTrash }; }
        }

        protected string SelectedId
        {
            get { return _grid.CurrentRow == null ? null : _grid.CurrentRow.Tag as string; }
        }

        protected bool CanDeletePermanently
        {
            get
            {
                if (_session != null)
                    return _session.IsAdmin;
                return AppSession.Current != null && AppSession.Current.IsAdmin;
            }
        }

        protected virtual void BuildExtraContextMenuItems(ThemedContextMenu menu)
        {
        }

        protected virtual void UpdateExtraContextMenuItems(ThemedContextMenu menu, bool hasSelectedRow)
        {
        }

        private void BuildContextMenu()
        {
            _menu.Items.Clear();
            if (_canAdd)
                _menu.AddItem("Thêm mới", Keys.Insert, delegate { Add(); });
            BuildExtraContextMenuItems(_menu);
            if (_canEdit)
                _menu.AddItem("Chỉnh sửa", Keys.F4, delegate { Edit(); });
            else if (_canView && SupportsReadOnlyOpen)
                _menu.AddItem("Xem chi tiết", Keys.F4, delegate { OpenSelected(); });
            if (_canRemove)
                _menu.AddItem("Xóa", Keys.Delete, delegate { Remove(); });
            _menu.AddItem("Tải lại", Keys.F5, delegate { Reload(SelectedId); });
            _menu.Opening += delegate
            {
                bool hasRow = SelectedId != null;
                foreach (ToolStripItem item in _menu.Items)
                {
                    var mi = item as ToolStripMenuItem;
                    if (mi == null)
                        continue;
                    if (mi.Text == "Chỉnh sửa" || mi.Text == "Xem chi tiết" || mi.Text == "Xóa")
                        mi.Enabled = hasRow;
                }
                UpdateExtraContextMenuItems(_menu, hasRow);
            };
        }

        private void ApplyToolbarButtonRoles()
        {
            _btnAdd.Icon = IconCatalog.Named("plus");
            _btnAdd.Tag = "add";
            _btnRemove.Icon = IconCatalog.Named("delete_row");
            _btnRemove.Tag = "danger";
            _btnEdit.Icon = IconCatalog.Named("view_details");
            _btnEdit.Tag = "edit";
            _btnReload.Icon = IconCatalog.Named("refresh");
            _btnTrash.Icon = IconCatalog.Named("empty_trash");
        }

        private bool IsButtonShown(FlatButton b)
        {
            if (b == _btnAdd) return _canAdd;
            if (b == _btnEdit) return _canEdit;
            if (b == _btnRemove || b == _btnTrash) return _canRemove;
            return true;
        }

        internal int RequiredToolbarWidth()
        {
            float s = DeviceDpi / 96f;
            int total = _bar.Padding.Horizontal;
            int minW = (int)Math.Round(66 * s);
            foreach (FlatButton b in Buttons)
            {
                if (!IsButtonShown(b))
                    continue;
                total += MeasureButtonWidth(b, minW, s) + b.Margin.Horizontal;
            }
            return total;
        }

        private void SizeToolbarButtons()
        {
            float s = DeviceDpi / 96f;
            int minW = (int)Math.Round(66 * s);
            int h = (int)Math.Round(36 * s);
            foreach (FlatButton b in Buttons)
            {
                if (b == null)
                    continue;
                int w = MeasureButtonWidth(b, minW, s);
                if (b.Width != w || b.Height != h)
                    b.Size = new Size(w, h);
            }
            FitToolbarToWidth();
        }

        private void FitToolbarToWidth()
        {
            int avail = _bar.ClientSize.Width - _bar.Padding.Horizontal;
            if (avail <= 0)
                return;
            float s = DeviceDpi / 96f;
            int minW = (int)Math.Round(66 * s);
            int gap = (int)Math.Round(4 * s);
            var shown = new List<FlatButton>(5);
            var natural = new List<int>(5);
            int sum = 0;
            foreach (FlatButton b in Buttons)
            {
                if (!IsButtonShown(b))
                    continue;
                int nw = MeasureButtonWidth(b, minW, s);
                shown.Add(b);
                natural.Add(nw);
                sum += nw + gap;
            }
            if (shown.Count == 0)
                return;
            int excess = sum - avail;
            int curGap = gap;
            if (excess > 0 && shown.Count > 1)
            {
                int minGap = Math.Max(1, (int)Math.Round(2 * s));
                int maxShrinkGap = (curGap - minGap) * shown.Count;
                int take = Math.Min(excess, maxShrinkGap);
                curGap -= take / shown.Count;
                excess -= (gap - curGap) * shown.Count;
            }
            int trimEach = excess > 0 ? (int)Math.Ceiling((double)excess / shown.Count) : 0;
            int floorW = (int)Math.Round(52 * s);
            int padV = (int)Math.Round(5 * s);
            _bar.SuspendLayout();
            for (int i = 0; i < shown.Count; i++)
            {
                int w = Math.Max(floorW, natural[i] - trimEach);
                if (shown[i].Width != w)
                    shown[i].Width = w;
                shown[i].Margin = new Padding(0, padV, curGap, padV);
            }
            _bar.ResumeLayout();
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
                    textW = TextRenderer.MeasureText(b.Text ?? "", bf, Size.Empty,
                        TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding).Width;
            }
            else
            {
                textW = TextRenderer.MeasureText(b.Text ?? "", f, Size.Empty,
                    TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding).Width;
            }
            int iconW = b.Icon != null ? (int)Math.Round((b.IconSize + 6) * s) : 0;
            int pad = (int)Math.Ceiling((b.Icon != null ? 24 : 20) * s);
            return Math.Max(minWidth, textW + iconW + pad);
        }

        private void LayoutDefaultBar()
        {
            float s = DeviceDpi / 96f;
            int padX = (int)Math.Round(6 * s);
            int lblY = Math.Max(0, (_defaultBar.Height - _lblDefault.Height) / 2);
            _lblDefault.Location = new Point(padX, lblY);
            int cx = _lblDefault.Right + (int)Math.Round(8 * s);
            int cw = Math.Max((int)Math.Round(140 * s), _defaultBar.ClientSize.Width - cx - padX);
            int cy = Math.Max(0, (_defaultBar.Height - _default.Height) / 2);
            _default.SetBounds(cx, cy, cw, _default.Height);
        }

        protected override void OnFontChanged(EventArgs e)
        {
            base.OnFontChanged(e);
            SizeToolbarButtons();
            LayoutDefaultBar();
        }

        private void OnThemeChanged(object sender, EventArgs e)
        {
            if (!IsDisposed)
                ApplyTheme(ThemeManager.Current);
        }

        public virtual void ApplyTheme(ThemeTokens t)
        {
            if (t == null)
                return;
            ThemeApplier.Apply(this, t);
            foreach (FlatButton b in Buttons)
                ThemeApplier.ApplyButton(b, t, b.Tag as string);
            ThemeApplier.ApplyGrid(_grid, t);
            SizeToolbarButtons();
            LayoutDefaultBar();
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == Keys.Insert) { Add(); return true; }
            if (keyData == Keys.F4) { OpenSelected(); return true; }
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
