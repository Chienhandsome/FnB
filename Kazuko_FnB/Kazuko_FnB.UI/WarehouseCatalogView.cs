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
    /// <summary>
    /// Danh mục Kho hàng (danh sách phẳng ảnh + tên, khuôn <see cref="UnitCatalogView"/>), mở trong
    /// <see cref="CatalogHostDialog"/> cỡ gọn từ menu KHO HÀNG > Danh mục kho hàng và nút "Danh mục" cạnh ô chọn Kho
    /// (spec docs/specs/danh-muc-kho-hang/giao-dien.md). Dùng lại toàn bộ luật, quyền, thùng rác, lưu vết của <see cref="WarehouseService"/>.
    /// </summary>
    internal sealed partial class WarehouseCatalogView : Panel
    {
        private const int CompactWidth96 = 520;
        private const int CompactHeight96 = 580;
        private const int MinWidth96 = 460;
        private const int MinHeight96 = 380;

        private readonly UserSession _session;
        private readonly WarehouseService _service;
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
        private readonly bool _canView;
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
        internal bool SuppressPopupForTest { get; set; }
        internal string LastMessageForTest { get; private set; }
        internal Func<WarehouseEditDialog, DialogResult> EditDialogOpenerForTest { get; set; }
        internal static Func<IWin32Window, CatalogHostDialog, DialogResult> HostDialogOpenerForTest { get; set; }

        public WarehouseCatalogView(UserSession session)
        {
            _session = session ?? AppSession.Current;
            _service = new WarehouseService(_session);
            _canView = _service.CanView;
            _canAdd = _service.CanAdd;
            _canEdit = _service.CanEdit;
            _canRemove = _service.CanRemove;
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
            SizeToolbarButtons();
            _btnAdd.Visible = _canAdd;
            _btnRemove.Visible = _btnTrash.Visible = _canRemove;
            _btnEdit.Visible = _canEdit;
            _btnReload.Visible = true;
            _bar.Resize += delegate { FitToolbarToWidth(); };

            _defaultBar.Height = (int)Math.Round(38 * s);
            _default.Enabled = _canEdit;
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
                HeaderText = "Tên kho hàng",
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

            BuildContextMenu();
            _grid.ContextMenuStrip = _menu;
            _default.SelectionChangeCommitted += delegate { SaveDefault(); };

            ThemeManager.ThemeChanged += OnThemeChanged;
            ApplyTheme(ThemeManager.Current);
            Reload(null);
        }

        internal static CatalogHostDialog CreateHostDialog(UserSession session, IWin32Window owner = null)
        {
            var view = new WarehouseCatalogView(session);
            var host = new CatalogHostDialog(
                view,
                WarehouseText.CatalogTitle,
                delegate(ThemeTokens t) { view.ApplyTheme(t); },
                owner,
                WarehouseText.CatalogSubtitle,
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

        internal static void ShowCatalogDialog(IWin32Window owner, UserSession session)
        {
            if (session == null || string.IsNullOrEmpty(session.DatabasePath))
                return;
            try
            {
                using (CatalogHostDialog dlg = CreateHostDialog(session, owner))
                {
                    if (HostDialogOpenerForTest != null)
                        HostDialogOpenerForTest(owner, dlg);
                    else
                        dlg.ShowDialog(owner);
                }
            }
            catch (Exception ex)
            {
                Msg.Error(owner, "Không mở được danh mục: " + ex.Message);
            }
        }

        private FlatButton[] Buttons
        {
            get { return new[] { _btnAdd, _btnRemove, _btnEdit, _btnReload, _btnTrash }; }
        }

        private string SelectedId
        {
            get { return _grid.CurrentRow == null ? null : _grid.CurrentRow.Tag as string; }
        }

        private bool CanDeletePermanently
        {
            get
            {
                if (_session != null)
                    return _session.IsAdmin;
                return AppSession.Current != null && AppSession.Current.IsAdmin;
            }
        }

        private void BuildContextMenu()
        {
            if (_canAdd)
                _menu.AddItem("Thêm mới", Keys.Insert, delegate { Add(); });
            if (_canEdit)
                _menu.AddItem("Chỉnh sửa", Keys.F4, delegate { Edit(); });
            else if (_canView)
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

        public void ApplyTheme(ThemeTokens t)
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
