using System;
using System.Drawing;
using System.Windows.Forms;

namespace Kazuko_FnB.UI.Controls
{
    /// <summary>
    /// Phần thanh chân bốn nút (Thêm · Sửa · Tải · Danh mục) của <see cref="LookupFooterPopup"/>
    /// (docs/specs/icon-menu-o-nhap-nut-combo/giao-dien.md §4 và nghiep-vu.md §2).
    /// </summary>
    internal sealed partial class LookupFooterPopup
    {
        private readonly FlatButton _btnAdd = new FlatButton { Text = "Thêm", Tag = "add" };
        private readonly FlatButton _btnEdit = new FlatButton { Text = "Sửa", Tag = "edit" };
        private readonly FlatButton _btnReload = new FlatButton { Text = "Tải", Tag = "neutral" };
        private readonly FlatButton _btnCatalog = new FlatButton { Text = "Danh mục", Tag = "primary" };

        private Control _disabledTipTarget;
        private string _addTipText = "";
        private string _editTipText = "";
        private string _reloadTipText = "";
        private string _catalogTipText = "";

        public event EventHandler AddClicked;
        public event EventHandler EditClicked;
        public event EventHandler ReloadClicked;
        public event EventHandler CatalogClicked;

        internal FlatButton AddButtonForTest { get { return _btnAdd; } }
        internal FlatButton EditButtonForTest { get { return _btnEdit; } }
        internal FlatButton ReloadButtonForTest { get { return _btnReload; } }
        internal FlatButton CatalogButtonForTest { get { return _btnCatalog; } }

        private FlatButton[] FooterButtons
        {
            get { return new[] { _btnAdd, _btnEdit, _btnReload, _btnCatalog }; }
        }

        private void ConfigureFooter()
        {
            _footer.TabIndex = 1;
            _footer.TabStop = false;
            _footer.Resize += delegate { LayoutFooterButtons(); };
            _footer.MouseMove += OnFooterMouseMove;
            _footer.MouseLeave += delegate { HideDisabledToolTip(); };

            ConfigureFooterButton(_btnAdd, "plus", 0, delegate
            {
                if (_btnAdd.Enabled && AddClicked != null)
                    AddClicked(this, EventArgs.Empty);
            });
            ConfigureFooterButton(_btnEdit, "view_details", 1, delegate
            {
                if (_btnEdit.Enabled && EditClicked != null)
                    EditClicked(this, EventArgs.Empty);
            });
            ConfigureFooterButton(_btnReload, "refresh", 2, delegate
            {
                if (_btnReload.Enabled && ReloadClicked != null)
                    ReloadClicked(this, EventArgs.Empty);
            });
            ConfigureFooterButton(_btnCatalog, "todo_list", 3, delegate
            {
                if (_btnCatalog.Enabled && CatalogClicked != null)
                    CatalogClicked(this, EventArgs.Empty);
            });

            _footer.Controls.Add(_btnAdd);
            _footer.Controls.Add(_btnEdit);
            _footer.Controls.Add(_btnReload);
            _footer.Controls.Add(_btnCatalog);
            LayoutFooterButtons();
        }

        private void ConfigureFooterButton(FlatButton btn, string iconName, int tabIndex, EventHandler onClick)
        {
            btn.Font = _font;
            btn.Icon = IconCatalog.Named(iconName);
            btn.TabIndex = tabIndex;
            btn.TabStop = true;
            btn.Click += onClick;
        }

        private void ApplyPermissions(LookupCatalogLink link)
        {
            string catalogName = link == null || string.IsNullOrWhiteSpace(link.CatalogName)
                ? "danh mục"
                : link.CatalogName.Trim();

            bool canAdd = link != null && link.ResolveCanAdd();
            bool hasSelection = !string.IsNullOrWhiteSpace(_combo.SelectedId);
            bool canEditPerm = link != null && link.ResolveCanEdit();
            bool editableItem = !hasSelection || link == null || link.IsEditableItem(_combo.SelectedId);
            bool canEdit = hasSelection && canEditPerm && editableItem;
            bool canView = link != null && link.ResolveCanView();

            _btnAdd.Enabled = canAdd;
            _btnEdit.Enabled = canEdit;
            _btnReload.Enabled = true;
            _btnCatalog.Enabled = canView;

            _addTipText = canAdd ? ("Thêm mới " + catalogName) : ("Bạn không có quyền thêm " + catalogName);
            _editTipText = !canEditPerm
                ? ("Bạn không có quyền sửa " + catalogName)
                : (!hasSelection || !editableItem ? ("Chưa chọn " + catalogName + " để sửa") : ("Sửa " + catalogName + " đang chọn"));
            _reloadTipText = "Tải lại danh sách " + catalogName;
            _catalogTipText = canView ? ("Mở danh mục " + catalogName) : ("Bạn không có quyền xem " + catalogName);

            _toolTip.SetToolTip(_btnAdd, _addTipText);
            _toolTip.SetToolTip(_btnEdit, _editTipText);
            _toolTip.SetToolTip(_btnReload, _reloadTipText);
            _toolTip.SetToolTip(_btnCatalog, _catalogTipText);
            HideDisabledToolTip();
        }

        /// <summary>Độ rộng tối thiểu để 4 nút bằng nhau không bị cắt chữ (gồm icon) ở mọi mức DPI.</summary>
        private int MeasureMinFooterWidth(float s)
        {
            int pad = Math.Max(4, (int)Math.Round(4 * s));
            int gap = Math.Max(4, (int)Math.Round(4 * s));
            int maxBtnW = 0;
            foreach (FlatButton btn in FooterButtons)
            {
                int textW = TextRenderer.MeasureText(btn.Text ?? "", _font, Size.Empty,
                    TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding).Width
                    + (int)Math.Ceiling(4 * s);
                int iconW = btn.Icon != null ? (int)Math.Round(btn.IconSize * s) + (int)Math.Round(6 * s) : 0;
                int innerPad = (int)Math.Round(8 * s) * 2;
                int borderInset = (int)Math.Ceiling(3 * s);
                int need = textW + iconW + innerPad + borderInset;
                if (need > maxBtnW)
                    maxBtnW = need;
            }
            return pad * 2 + gap * 3 + maxBtnW * 4;
        }

        private void LayoutFooterButtons()
        {
            float s = Dpi;
            int pad = Math.Max(4, (int)Math.Round(4 * s));
            int gap = Math.Max(4, (int)Math.Round(4 * s));
            int btnH = Math.Max(MinButtonHeight96, (int)Math.Ceiling(MinButtonHeight96 * s));
            if (_footer.Height != btnH + pad * 2)
                _footer.Height = btnH + pad * 2;

            int availW = Math.Max(4, _footer.ClientSize.Width - pad * 2 - gap * 3);
            int w = availW / 4;
            int rem = availW - w * 4;
            int w0 = w + (rem > 0 ? 1 : 0);
            int w1 = w + (rem > 1 ? 1 : 0);
            int w2 = w + (rem > 2 ? 1 : 0);
            int w3 = w;

            int x = pad;
            _btnAdd.SetBounds(x, pad, w0, btnH);
            x += w0 + gap;
            _btnEdit.SetBounds(x, pad, w1, btnH);
            x += w1 + gap;
            _btnReload.SetBounds(x, pad, w2, btnH);
            x += w2 + gap;
            _btnCatalog.SetBounds(x, pad, w3, btnH);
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
            else if (!_btnEdit.Enabled && _btnEdit.Bounds.Contains(e.Location))
            {
                target = _btnEdit;
                tip = _editTipText;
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

        private void ApplyFooterTheme(Color footerBg)
        {
            int radius = Math.Max(4, (int)Math.Round(6 * Dpi));
            foreach (FlatButton btn in FooterButtons)
            {
                ThemeApplier.ApplyButton(btn, _theme, btn.Tag as string);
                btn.SurfaceColor = footerBg;
                btn.Radius = radius;
                btn.Invalidate();
            }
        }
    }
}
