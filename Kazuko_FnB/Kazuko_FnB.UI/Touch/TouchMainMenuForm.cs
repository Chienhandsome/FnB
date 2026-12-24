using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Infrastructure;
using Kazuko_FnB.Services;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Dialogs;

namespace Kazuko_FnB.UI.Touch
{
    /// <summary>
    /// Màn menu chính cảm ứng (docs/specs/pos-cam-ung/menu-chinh.md):
    /// - Thanh tiêu đề trên: tên cửa hàng / thông tin phần mềm như desktop.
    /// - Cột trái: Hệ thống, Quản trị, Báo cáo, Trợ giúp (nút đang chọn đổi màu cam đậm).
    /// - Cột giữa (sát cột trái): mục con của nhóm đang chọn dạng TouchPagedGrid nổi 3D (ban đầu trống, lật trang không thanh cuộn).
    /// - Cột phải: Sử dụng dịch vụ, Tồn kho, Ghi chú, Đăng xuất.
    /// - Thanh dưới: tình trạng bản quyền | tên người dùng | tên CSDL.
    /// Phần điều hướng nhóm/thư mục, mở màn hình và nạp lại đặt ở <c>TouchMainMenuForm.Actions.cs</c>.
    /// </summary>
    internal sealed partial class TouchMainMenuForm : BaseForm, IScreenPreview
    {
        public const int SubGridColumns = 1;
        public const int SubGridRows = 8;

        private static readonly object BackSentinel = new object();

        private readonly UserSession _session;
        private readonly List<MenuNode> _folderStack = new List<MenuNode>();
        private readonly bool _built;

        // Thanh tiêu đề trên
        private readonly Panel _headerPanel = new Panel();
        private readonly Label _lblHeader = new Label();

        // Cột trái: 4 nhóm menu
        private readonly Panel _leftPanel = new Panel();
        private readonly TouchButton _btnGroupSystem = new TouchButton { Text = "Hệ thống" };
        private readonly TouchButton _btnGroupAdmin = new TouchButton { Text = "Quản trị" };
        private readonly TouchButton _btnGroupReports = new TouchButton { Text = "Báo cáo" };
        private readonly TouchButton _btnGroupHelp = new TouchButton { Text = "Trợ giúp" };

        // Cột giữa: danh sách mục con có phân trang (không thanh cuộn)
        private readonly Panel _middlePanel = new Panel();
        private readonly TouchPagedGrid _subGrid = new TouchPagedGrid(SubGridColumns, SubGridRows, 0.5f);

        // Cột phải: 4 nút thao tác nhanh
        private readonly Panel _rightPanel = new Panel();
        private readonly TouchButton _btnService = new TouchButton { Text = "Sử dụng dịch vụ" };
        private readonly TouchButton _btnInventory = new TouchButton { Text = "Tồn kho" };
        private readonly TouchButton _btnQuickNote = new TouchButton { Text = "Ghi chú" };
        private readonly TouchButton _btnLogout = new TouchButton { Text = "Đăng xuất" };

        // Thanh trạng thái dưới
        private readonly Panel _footerPanel = new Panel();
        private readonly Label _lblLicense = new Label();
        private readonly Label _lblUser = new Label();
        private readonly Label _lblDatabase = new Label();

        private readonly Font _headerFont;
        private readonly Font _groupBtnFont;
        private readonly Font _actionBtnFont;
        private readonly Font _footerFont;

        private MenuModel _menuModel;
        private TouchMenuGroup _selectedGroup = TouchMenuGroup.None;
        private bool _previewMode;
        private bool _closingApproved;

        public TouchMainMenuResult ExitResult { get; private set; }

        internal bool SuppressPopup { get; set; }
        internal string LastMessageForTest { get; private set; }
        internal Func<bool> ConfirmExitForTest { get; set; }

        internal TouchButton SystemGroupButtonForTest { get { return _btnGroupSystem; } }
        internal TouchButton AdminGroupButtonForTest { get { return _btnGroupAdmin; } }
        internal TouchButton ReportsGroupButtonForTest { get { return _btnGroupReports; } }
        internal TouchButton HelpGroupButtonForTest { get { return _btnGroupHelp; } }
        internal TouchPagedGrid SubItemsGridForTest { get { return _subGrid; } }
        internal TouchButton ServiceButtonForTest { get { return _btnService; } }
        internal TouchButton InventoryButtonForTest { get { return _btnInventory; } }
        internal TouchButton QuickNoteButtonForTest { get { return _btnQuickNote; } }
        internal TouchButton LogoutButtonForTest { get { return _btnLogout; } }
        internal TouchMenuGroup SelectedGroupForTest { get { return _selectedGroup; } }

        public TouchMainMenuForm(UserSession session)
        {
            if (session == null)
                throw new ArgumentNullException("session");
            _session = session;
            AppSession.Current = session;
            if (_session.Permissions == null)
                TouchMenuCatalog.RefreshPermissions(_session);

            ExitResult = TouchMainMenuResult.ExitApplication;

            Text = AppBrand.Name + " - Menu chính cảm ứng";
            FormBorderStyle = FormBorderStyle.None;
            WindowState = FormWindowState.Maximized;
            StartPosition = FormStartPosition.Manual;
            DoubleBuffered = true;
            KeyPreview = true;
            BackColor = TouchPalette.MenuBackground;

            _headerFont = TouchPalette.CreateHeadingFont(2f, FontStyle.Bold);
            _groupBtnFont = TouchPalette.CreateHeadingFont(1.5f, FontStyle.Bold);
            _actionBtnFont = TouchPalette.CreateHeadingFont(1.5f, FontStyle.Bold);
            _footerFont = TouchPalette.CreateBodyFont(-0.5f, FontStyle.Regular);

            BuildControls();
            WireEvents();
            _built = true;

            _menuModel = TouchMenuCatalog.Build(_session);
            RefreshChromeTexts();
            UpdateGroupButtonVisuals();
            RenderSubItems(true);
            PerformLayout();
        }

        public static TouchMainMenuForm CreateForPreview(UserSession session)
        {
            var form = new TouchMainMenuForm(session);
            form._previewMode = true;
            form.SuppressPopup = true;
            form.WindowState = FormWindowState.Normal;
            form.Size = new Size(1366, 768);
            form.SelectGroup(TouchMenuGroup.Reports);
            form.PerformLayout();
            return form;
        }

        public void Preview(string option)
        {
            Size sz;
            if (TouchModeRunner.ParsePreviewSize(option, out sz))
            {
                WindowState = FormWindowState.Normal;
                Size = sz;
                PerformLayout();
                return;
            }
            if (string.IsNullOrEmpty(option) || !option.StartsWith("group=", StringComparison.OrdinalIgnoreCase))
                return;

            string key = option.Substring(6).Trim();
            if (string.Equals(key, "sys", StringComparison.OrdinalIgnoreCase))
                SelectGroup(TouchMenuGroup.System);
            else if (string.Equals(key, "admin", StringComparison.OrdinalIgnoreCase))
                SelectGroup(TouchMenuGroup.Admin);
            else if (string.Equals(key, "reports", StringComparison.OrdinalIgnoreCase))
                SelectGroup(TouchMenuGroup.Reports);
            else if (string.Equals(key, "help", StringComparison.OrdinalIgnoreCase))
                SelectGroup(TouchMenuGroup.Help);
            else if (string.Equals(key, "none", StringComparison.OrdinalIgnoreCase))
                SelectGroup(TouchMenuGroup.None);
        }

        protected override void ApplyFormTheme()
        {
            // Giữ bảng màu POS cảm ứng ổn định ngay cả khi ThemeManager đổi bảng màu desktop.
            BackColor = TouchPalette.MenuBackground;
            ForeColor = TouchPalette.TextLight;
        }

        private void BuildControls()
        {
            _headerPanel.BackColor = TouchPalette.MenuHeaderBack;
            _headerPanel.Paint += PaintHeaderBorder;

            _lblHeader.Font = _headerFont;
            _lblHeader.ForeColor = TouchPalette.TextLight;
            _lblHeader.BackColor = TouchPalette.MenuHeaderBack;
            _lblHeader.TextAlign = ContentAlignment.MiddleLeft;
            _lblHeader.AutoEllipsis = true;
            _lblHeader.UseMnemonic = false;
            _headerPanel.Controls.Add(_lblHeader);

            _leftPanel.BackColor = TouchPalette.MenuBackground;
            SetupGroupButton(_btnGroupSystem);
            SetupGroupButton(_btnGroupAdmin);
            SetupGroupButton(_btnGroupReports);
            SetupGroupButton(_btnGroupHelp);
            _leftPanel.Controls.AddRange(new Control[]
            {
                _btnGroupSystem, _btnGroupAdmin, _btnGroupReports, _btnGroupHelp
            });

            _middlePanel.BackColor = TouchPalette.MenuSubPanelBack;
            _middlePanel.Paint += PaintMiddleBorder;
            _subGrid.SurfaceBackColor = TouchPalette.MenuSubPanelBack;
            _subGrid.CellGap = 6;
            _subGrid.EmptyText = "";
            _middlePanel.Controls.Add(_subGrid);

            _rightPanel.BackColor = TouchPalette.MenuBackground;
            SetupActionButton(_btnService, TouchPalette.MenuActionServiceBack);
            SetupActionButton(_btnInventory, TouchPalette.MenuActionInventoryBack);
            SetupActionButton(_btnQuickNote, TouchPalette.MenuActionNoteBack);
            SetupActionButton(_btnLogout, TouchPalette.MenuActionLogoutBack);
            _rightPanel.Controls.AddRange(new Control[]
            {
                _btnService, _btnInventory, _btnQuickNote, _btnLogout
            });

            _footerPanel.BackColor = TouchPalette.MenuFooterBack;
            _footerPanel.Paint += PaintFooterDividers;
            SetupFooterLabel(_lblLicense, ContentAlignment.MiddleLeft);
            SetupFooterLabel(_lblUser, ContentAlignment.MiddleCenter);
            SetupFooterLabel(_lblDatabase, ContentAlignment.MiddleRight);
            _footerPanel.Controls.AddRange(new Control[]
            {
                _lblLicense, _lblUser, _lblDatabase
            });

            Controls.AddRange(new Control[]
            {
                _headerPanel, _leftPanel, _middlePanel, _rightPanel, _footerPanel
            });
        }

        private void SetupGroupButton(TouchButton btn)
        {
            btn.Font = _groupBtnFont;
            btn.FillColor = TouchPalette.MenuGroupBack;
            btn.ForeColor = TouchPalette.TextLight;
            btn.MultiLine = true;
        }

        private void SetupActionButton(TouchButton btn, Color fill)
        {
            btn.Font = _actionBtnFont;
            btn.FillColor = fill;
            btn.ForeColor = TouchPalette.TextLight;
            btn.MultiLine = true;
        }

        private void SetupFooterLabel(Label lbl, ContentAlignment align)
        {
            lbl.Font = _footerFont;
            lbl.ForeColor = TouchPalette.TextLight;
            lbl.BackColor = TouchPalette.MenuFooterBack;
            lbl.TextAlign = align;
            lbl.AutoEllipsis = true;
            lbl.UseMnemonic = false;
        }

        private void PaintHeaderBorder(object sender, PaintEventArgs e)
        {
            int w = _headerPanel.ClientSize.Width;
            int h = _headerPanel.ClientSize.Height;
            if (w <= 0 || h <= 0)
                return;
            using (var pen = new Pen(TouchPalette.MenuFooterDivider, 1f))
                e.Graphics.DrawLine(pen, 0, h - 1, w - 1, h - 1);
        }

        private void PaintMiddleBorder(object sender, PaintEventArgs e)
        {
            int w = _middlePanel.ClientSize.Width;
            int h = _middlePanel.ClientSize.Height;
            if (w < 3 || h < 3)
                return;
            using (var pen = new Pen(TouchPalette.MenuFooterDivider, 1f))
                e.Graphics.DrawRectangle(pen, 0, 0, w - 1, h - 1);
        }

        private void PaintFooterDividers(object sender, PaintEventArgs e)
        {
            int w = _footerPanel.ClientSize.Width;
            int h = _footerPanel.ClientSize.Height;
            if (w <= 0 || h <= 0)
                return;
            using (var pen = new Pen(TouchPalette.MenuFooterDivider, 1f))
            {
                e.Graphics.DrawLine(pen, 0, 0, w - 1, 0);
                int padY = Math.Max(4, h / 5);
                int x1 = (_lblLicense.Right + _lblUser.Left) / 2;
                int x2 = (_lblUser.Right + _lblDatabase.Left) / 2;
                if (x1 > 0 && x1 < w)
                    e.Graphics.DrawLine(pen, x1, padY, x1, h - padY);
                if (x2 > x1 && x2 < w)
                    e.Graphics.DrawLine(pen, x2, padY, x2, h - padY);
            }
        }

        protected override void OnLayout(LayoutEventArgs levent)
        {
            base.OnLayout(levent);
            int w = ClientSize.Width;
            int h = ClientSize.Height;
            if (!_built || w < 480 || h < 360)
                return;

            float s = DeviceDpi / 96f;
            int pad = Math.Max(8, (int)(12 * s));
            int gap = Math.Max(8, (int)(12 * s));

            // 1. Thanh tiêu đề trên
            int headerH = Math.Max(42, (int)(48 * s));
            _headerPanel.SetBounds(0, 0, w, headerH);
            _lblHeader.SetBounds(pad, 0, Math.Max(100, w - pad * 2), headerH - 1);

            // 2. Thanh trạng thái dưới
            int footerH = Math.Max(32, (int)(36 * s));
            _footerPanel.SetBounds(0, h - footerH, w, footerH);
            int footInnerW = Math.Max(120, w - pad * 2);
            int divGap = Math.Max(6, (int)(8 * s));
            int licW = footInnerW * 42 / 100;
            int userW = footInnerW * 29 / 100;
            int dbW = Math.Max(60, footInnerW - licW - userW - divGap * 2);
            _lblLicense.SetBounds(pad, 1, licW, footerH - 2);
            _lblUser.SetBounds(_lblLicense.Right + divGap, 1, userW, footerH - 2);
            _lblDatabase.SetBounds(_lblUser.Right + divGap, 1, dbW, footerH - 2);

            // 3. Ba cột chính: Trái (nhóm) | Giữa (mục con, sát cột trái) | Phải (thao tác nhanh)
            int bodyTop = headerH + pad;
            int bodyH = Math.Max(160, h - headerH - footerH - pad * 2);
            int sideW = Math.Max((int)(200 * s), Math.Min((int)(270 * s), w * 20 / 100));

            _leftPanel.SetBounds(pad, bodyTop, sideW, bodyH);
            _rightPanel.SetBounds(w - pad - sideW, bodyTop, sideW, bodyH);

            int midX = _leftPanel.Right + gap;
            int midW = Math.Max(180, _rightPanel.Left - midX - gap);
            _middlePanel.SetBounds(midX, bodyTop, midW, bodyH);

            int subPad = Math.Max(4, (int)(6 * s));
            _subGrid.SetBounds(subPad, subPad, Math.Max(80, midW - subPad * 2), Math.Max(80, bodyH - subPad * 2));

            LayoutVerticalButtons(
                new[] { _btnGroupSystem, _btnGroupAdmin, _btnGroupReports, _btnGroupHelp },
                sideW, bodyH, gap, s);
            bool hasStock = FeatureGate.Has(FeaturePart.Kho);
            _btnInventory.Visible = hasStock;
            LayoutVerticalButtons(
                hasStock
                    ? new[] { _btnService, _btnInventory, _btnQuickNote, _btnLogout }
                    : new[] { _btnService, _btnQuickNote, _btnLogout },
                sideW, bodyH, gap, s);

            _footerPanel.Invalidate();
            _headerPanel.Invalidate();
            _middlePanel.Invalidate();
        }

        private static void LayoutVerticalButtons(TouchButton[] buttons, int width, int totalHeight, int gap, float s)
        {
            int count = buttons.Length;
            int maxBtnH = Math.Max((int)(62 * s), (int)(96 * s));
            int btnH = Math.Max(44, Math.Min(maxBtnH, (totalHeight - gap * (count - 1)) / count));
            for (int i = 0; i < count; i++)
                buttons[i].SetBounds(0, i * (btnH + gap), width, btnH);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _headerFont.Dispose();
                _groupBtnFont.Dispose();
                _actionBtnFont.Dispose();
                _footerFont.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
