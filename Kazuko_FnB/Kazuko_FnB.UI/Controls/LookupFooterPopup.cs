using System;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Theme;

namespace Kazuko_FnB.UI.Controls
{
    /// <summary>
    /// Cửa sổ xổ tùy biến của <see cref="LookupCombo"/> khi có gắn <see cref="LookupCatalogLink"/>:
    /// gồm danh sách mục ở trên (tối đa 8 dòng rồi cuộn, tô mục chọn theo theme) và thanh chân luôn hiện
    /// gồm 3 nút bằng nhau Thêm / Tải / Danh mục (cao tối thiểu 36 px ở 96 DPI, nhân theo DPI).
    /// </summary>
    internal sealed class LookupFooterPopup : Form
    {
        private const int MaxVisibleItems = 8;
        private const int MinButtonHeight96 = 36;
        private const int MinPopupWidth96 = 240;

        private readonly LookupCombo _combo;
        private readonly ListBox _listBox = new ListBox();
        private readonly Panel _divider = new Panel { Dock = DockStyle.Bottom, Height = 1 };
        private readonly Panel _footer = new Panel { Dock = DockStyle.Bottom };
        private readonly FlatButton _btnAdd = new FlatButton { Text = "Thêm" };
        private readonly FlatButton _btnReload = new FlatButton { Text = "Tải" };
        private readonly FlatButton _btnCatalog = new FlatButton { Text = "Danh mục" };
        private readonly ToolTip _toolTip = new ToolTip { ShowAlways = true };
        private readonly Font _font;

        private ThemeTokens _theme = ThemeManager.Current;
        private int _hoverIndex = -1;
        private bool _closing;
        private Control _disabledTipTarget;
        private string _addTipText = "";
        private string _reloadTipText = "";
        private string _catalogTipText = "";

        public event Action<int> ItemPicked;
        public event EventHandler AddClicked;
        public event EventHandler ReloadClicked;
        public event EventHandler CatalogClicked;
        public event Action<bool> PopupClosed;

        public LookupFooterPopup(LookupCombo combo)
        {
            _combo = combo;
            AutoScaleMode = AutoScaleMode.None;
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            KeyPreview = true;
            Padding = new Padding(1);
            _font = new Font(ThemeManager.BodyFontName, ThemeManager.BodyFontSize);
            Font = _font;

            ConfigureListBox();
            ConfigureFooter();

            // Thứ tự thêm quyết định thứ tự dock: Fill trước, Bottom sau; BringToFront để ListBox không bị đè.
            Controls.Add(_listBox);
            Controls.Add(_divider);
            Controls.Add(_footer);
            _listBox.BringToFront();

            ThemeManager.ThemeChanged += OnThemeChanged;
            Deactivate += OnPopupDeactivate;
            ApplyTheme(ThemeManager.Current);
        }

        internal ListBox ListBoxForTest { get { return _listBox; } }
        internal FlatButton AddButtonForTest { get { return _btnAdd; } }
        internal FlatButton ReloadButtonForTest { get { return _btnReload; } }
        internal FlatButton CatalogButtonForTest { get { return _btnCatalog; } }
        internal string GetToolTipForTest(Control ctl) { return _toolTip.GetToolTip(ctl); }

        private float Dpi
        {
            get { return DeviceDpi / 96f; }
        }

        private void ConfigureListBox()
        {
            float s = Dpi;
            _listBox.Dock = DockStyle.Fill;
            _listBox.BorderStyle = BorderStyle.None;
            _listBox.IntegralHeight = false;
            _listBox.DrawMode = DrawMode.OwnerDrawFixed;
            _listBox.Font = _font;
            _listBox.ItemHeight = Math.Max(22, (int)Math.Ceiling(24 * s));
            _listBox.TabIndex = 0;
            _listBox.TabStop = true;
            _listBox.DrawItem += OnListDrawItem;
            _listBox.MouseMove += OnListMouseMove;
            _listBox.MouseLeave += delegate
            {
                if (_hoverIndex != -1)
                {
                    _hoverIndex = -1;
                    _listBox.Invalidate();
                }
            };
            _listBox.MouseClick += OnListMouseClick;
        }

        private void ConfigureFooter()
        {
            _footer.TabIndex = 1;
            _footer.TabStop = false;
            _footer.Resize += delegate { LayoutFooterButtons(); };
            _footer.MouseMove += OnFooterMouseMove;
            _footer.MouseLeave += delegate { HideDisabledToolTip(); };

            ConfigureFooterButton(_btnAdd, 0, delegate
            {
                if (_btnAdd.Enabled && AddClicked != null)
                    AddClicked(this, EventArgs.Empty);
            });
            ConfigureFooterButton(_btnReload, 1, delegate
            {
                if (_btnReload.Enabled && ReloadClicked != null)
                    ReloadClicked(this, EventArgs.Empty);
            });
            ConfigureFooterButton(_btnCatalog, 2, delegate
            {
                if (_btnCatalog.Enabled && CatalogClicked != null)
                    CatalogClicked(this, EventArgs.Empty);
            });

            _footer.Controls.Add(_btnAdd);
            _footer.Controls.Add(_btnReload);
            _footer.Controls.Add(_btnCatalog);
            LayoutFooterButtons();
        }

        private void ConfigureFooterButton(FlatButton btn, int tabIndex, EventHandler onClick)
        {
            btn.Font = _font;
            btn.TabIndex = tabIndex;
            btn.TabStop = true;
            btn.Click += onClick;
        }

        /// <summary>Đồng bộ danh sách mục, trạng thái quyền nút và kích thước popup theo combo hiện tại.</summary>
        public void SyncFromCombo(LookupCatalogLink link)
        {
            _listBox.BeginUpdate();
            _listBox.Items.Clear();
            foreach (object obj in _combo.Items)
                _listBox.Items.Add(obj);
            if (_combo.SelectedIndex >= 0 && _combo.SelectedIndex < _listBox.Items.Count)
                _listBox.SelectedIndex = _combo.SelectedIndex;
            else
                _listBox.SelectedIndex = -1;
            _listBox.EndUpdate();
            _hoverIndex = -1;

            ApplyPermissions(link);
            UpdatePopupBounds();
            ApplyTheme(ThemeManager.Current);
        }

        private void ApplyPermissions(LookupCatalogLink link)
        {
            string catalogName = link == null || string.IsNullOrWhiteSpace(link.CatalogName)
                ? "danh mục"
                : link.CatalogName.Trim();

            bool canAdd = link != null && link.ResolveCanAdd();
            bool canView = link != null && link.ResolveCanView();

            _btnAdd.Enabled = canAdd;
            _btnReload.Enabled = true;
            _btnCatalog.Enabled = canView;

            _addTipText = canAdd ? ("Thêm mới " + catalogName) : ("Bạn không có quyền thêm " + catalogName);
            _reloadTipText = "Tải lại danh sách " + catalogName;
            _catalogTipText = canView ? ("Mở danh mục " + catalogName) : ("Bạn không có quyền xem " + catalogName);

            _toolTip.SetToolTip(_btnAdd, _addTipText);
            _toolTip.SetToolTip(_btnReload, _reloadTipText);
            _toolTip.SetToolTip(_btnCatalog, _catalogTipText);
            HideDisabledToolTip();
        }

        /// <summary>Tính kích thước (tối đa 8 dòng danh sách + chân 3 nút) và vị trí không tràn màn hình.</summary>
        public void UpdatePopupBounds()
        {
            float s = Dpi;
            _listBox.ItemHeight = Math.Max(22, (int)Math.Ceiling(24 * s));

            int pad = Math.Max(4, (int)Math.Round(4 * s));
            int btnH = Math.Max(MinButtonHeight96, (int)Math.Ceiling(MinButtonHeight96 * s));
            _footer.Height = btnH + pad * 2;

            int visibleRows = Math.Max(1, Math.Min(MaxVisibleItems, _listBox.Items.Count));
            int listHeight = visibleRows * _listBox.ItemHeight;
            int totalHeight = Padding.Vertical + listHeight + _divider.Height + _footer.Height;
            int totalWidth = Math.Max(_combo.Width, (int)Math.Ceiling(MinPopupWidth96 * s));

            Point comboTopLeft = _combo.PointToScreen(Point.Empty);
            Point comboBottomLeft = new Point(comboTopLeft.X, comboTopLeft.Y + _combo.Height);
            Rectangle wa = Screen.FromPoint(comboBottomLeft).WorkingArea;

            int x = comboBottomLeft.X;
            if (x + totalWidth > wa.Right)
                x = wa.Right - totalWidth;
            if (x < wa.Left)
                x = wa.Left;

            int y;
            if (comboBottomLeft.Y + totalHeight <= wa.Bottom)
            {
                y = comboBottomLeft.Y;
            }
            else if (comboTopLeft.Y - totalHeight >= wa.Top)
            {
                // Không đủ chỗ phía dưới: mở lên phía trên ô combo.
                y = comboTopLeft.Y - totalHeight;
            }
            else
            {
                int spaceBelow = wa.Bottom - comboBottomLeft.Y;
                int spaceAbove = comboTopLeft.Y - wa.Top;
                y = spaceAbove > spaceBelow
                    ? Math.Max(wa.Top, comboTopLeft.Y - totalHeight)
                    : Math.Min(wa.Bottom - totalHeight, comboBottomLeft.Y);
            }

            SetBounds(x, y, totalWidth, totalHeight);
            LayoutFooterButtons();
        }

        private void LayoutFooterButtons()
        {
            float s = Dpi;
            int pad = Math.Max(4, (int)Math.Round(4 * s));
            int gap = Math.Max(4, (int)Math.Round(4 * s));
            int btnH = Math.Max(MinButtonHeight96, (int)Math.Ceiling(MinButtonHeight96 * s));
            if (_footer.Height != btnH + pad * 2)
                _footer.Height = btnH + pad * 2;

            int availW = Math.Max(3, _footer.ClientSize.Width - pad * 2 - gap * 2);
            int w1 = availW / 3;
            int w2 = availW / 3;
            int w3 = availW - w1 - w2;

            _btnAdd.SetBounds(pad, pad, w1, btnH);
            _btnReload.SetBounds(pad + w1 + gap, pad, w2, btnH);
            _btnCatalog.SetBounds(pad + w1 + gap + w2 + gap, pad, w3, btnH);
        }

        public void ShowForOwner(Form ownerForm)
        {
            _closing = false;
            if (Visible)
            {
                BringToFront();
                _listBox.Focus();
                return;
            }
            if (ownerForm != null && !ownerForm.IsDisposed && ownerForm != this && Owner != ownerForm)
                Owner = ownerForm;
            Show();
            _listBox.Focus();
        }

        public void ClosePopup(bool byDeactivate)
        {
            if (_closing || IsDisposed)
                return;
            _closing = true;
            HideDisabledToolTip();
            // Ẩn cửa sổ đang kích hoạt thì Windows có thể đưa app khác lên trước: trả kích hoạt về form chủ rồi mới ẩn.
            if (!byDeactivate && ActiveForm == this && Owner != null)
                Owner.Activate();
            Hide();
            if (PopupClosed != null)
                PopupClosed(byDeactivate);
        }

        private void OnPopupDeactivate(object sender, EventArgs e)
        {
            if (_closing || !Visible || !IsHandleCreated)
                return;
            // Không Hide() ngay trong lúc Windows đang chuyển kích hoạt (app sẽ bị lặn xuống sau app khác):
            // đợi chuyển xong rồi mới ẩn, và bỏ qua nếu popup đã được kích hoạt lại.
            BeginInvoke((Action)delegate
            {
                if (!IsDisposed && Visible && ActiveForm != this)
                    ClosePopup(true);
            });
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == Keys.Escape || keyData == Keys.F4
                || keyData == (Keys.Alt | Keys.Up) || keyData == (Keys.Alt | Keys.Down))
            {
                ClosePopup(false);
                if (!_combo.IsDisposed && _combo.CanFocus)
                    _combo.Focus();
                return true;
            }
            if (keyData == Keys.Enter)
            {
                var btn = ActiveControl as FlatButton;
                if (btn != null && btn.Enabled)
                {
                    btn.PerformClick();
                    return true;
                }
                if (ActiveControl == _listBox)
                {
                    PickCurrentListItem();
                    return true;
                }
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        private void OnListMouseMove(object sender, MouseEventArgs e)
        {
            int idx = _listBox.IndexFromPoint(e.Location);
            if (idx != _hoverIndex)
            {
                _hoverIndex = idx;
                _listBox.Invalidate();
            }
        }

        private void OnListMouseClick(object sender, MouseEventArgs e)
        {
            int idx = _listBox.IndexFromPoint(e.Location);
            if (idx >= 0 && idx < _listBox.Items.Count)
            {
                _listBox.SelectedIndex = idx;
                PickCurrentListItem();
            }
        }

        private void PickCurrentListItem()
        {
            int idx = _listBox.SelectedIndex;
            ClosePopup(false);
            if (idx >= 0 && ItemPicked != null)
                ItemPicked(idx);
        }

        private void OnListDrawItem(object sender, DrawItemEventArgs e)
        {
            ThemeTokens t = _theme ?? ThemeManager.Current;
            if (e.Index < 0 || e.Index >= _listBox.Items.Count)
            {
                using (var bg = new SolidBrush(t.Surface))
                    e.Graphics.FillRectangle(bg, e.Bounds);
                return;
            }

            bool selected = (e.State & DrawItemState.Selected) == DrawItemState.Selected;
            bool hovered = !selected && e.Index == _hoverIndex;
            Color back = selected ? t.Primary : hovered ? Draw.Mix(t.Surface, t.Primary, 0.14f) : t.Surface;
            Color fore = selected ? t.OnPrimary : t.Text;

            using (var bg = new SolidBrush(back))
                e.Graphics.FillRectangle(bg, e.Bounds);

            object raw = _listBox.Items[e.Index];
            var lookup = raw as LookupItem;
            string text = lookup != null ? (lookup.Name ?? "") : (raw == null ? "" : raw.ToString());

            int padX = Math.Max(6, (int)Math.Round(6 * Dpi));
            int textX = e.Bounds.X + padX;
            Func<LookupItem, Image> iconResolver = _combo.ItemIconResolver;
            if (iconResolver != null)
            {
                int iconSize = Math.Max(16, (int)Math.Round(16 * Dpi));
                int iconGap = Math.Max(6, (int)Math.Round(6 * Dpi));
                Image icon = lookup != null ? iconResolver(lookup) : null;
                if (icon != null)
                {
                    int iy = e.Bounds.Y + (e.Bounds.Height - iconSize) / 2;
                    e.Graphics.DrawImage(icon, new Rectangle(textX, iy, iconSize, iconSize));
                }
                textX += iconSize + iconGap;
            }
            var textRect = new Rectangle(textX, e.Bounds.Y, Math.Max(1, e.Bounds.Right - textX - padX), e.Bounds.Height);
            TextRenderer.DrawText(e.Graphics, text, e.Font ?? _font, textRect, fore,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }

        // Control Enabled=false không nhận WM_MOUSEMOVE nên panel cha hiện tooltip nêu lý do bị mờ.
        private void OnFooterMouseMove(object sender, MouseEventArgs e)
        {
            FlatButton target = null;
            string tip = null;
            if (!_btnAdd.Enabled && _btnAdd.Bounds.Contains(e.Location))
            {
                target = _btnAdd;
                tip = _addTipText;
            }
            else if (!_btnCatalog.Enabled && _btnCatalog.Bounds.Contains(e.Location))
            {
                target = _btnCatalog;
                tip = _catalogTipText;
            }

            if (target == null)
            {
                HideDisabledToolTip();
                return;
            }
            if (_disabledTipTarget == target)
                return;
            _disabledTipTarget = target;
            _toolTip.Show(tip, _footer, target.Left, Math.Max(0, target.Top - (int)Math.Round(24 * Dpi)));
        }

        private void HideDisabledToolTip()
        {
            if (_disabledTipTarget != null)
            {
                _toolTip.Hide(_footer);
                _disabledTipTarget = null;
            }
        }

        private void OnThemeChanged(object sender, EventArgs e)
        {
            ApplyTheme(ThemeManager.Current);
        }

        public void ApplyTheme(ThemeTokens t)
        {
            _theme = t ?? ThemeManager.Current;
            Color footerBg = Draw.Mix(_theme.Background, _theme.Primary, 0.06f);
            BackColor = _theme.Surface;
            ForeColor = _theme.Text;
            _listBox.BackColor = _theme.Surface;
            _listBox.ForeColor = _theme.Text;
            _divider.BackColor = Draw.FieldBorder(_theme);
            _footer.BackColor = footerBg;

            int radius = Math.Max(4, (int)Math.Round(6 * Dpi));
            foreach (FlatButton btn in new[] { _btnAdd, _btnReload, _btnCatalog })
            {
                ThemeApplier.ApplyButton(btn, _theme, null);
                btn.SurfaceColor = footerBg;
                btn.Radius = radius;
                btn.Invalidate();
            }
            Invalidate(true);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            using (var pen = new Pen(Draw.FieldBorder(_theme ?? ThemeManager.Current), 1f))
                e.Graphics.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                ThemeManager.ThemeChanged -= OnThemeChanged;
                Deactivate -= OnPopupDeactivate;
                _toolTip.Dispose();
                _font.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
