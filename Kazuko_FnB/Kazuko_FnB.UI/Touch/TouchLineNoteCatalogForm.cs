using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Dialogs;

namespace Kazuko_FnB.UI.Touch
{
    /// <summary>
    /// Màn toàn màn hình "DANH MỤC GHI CHÚ" cho tài khoản quản trị trên POS cảm ứng (ghi-chu.md §3):
    /// - Cây ghi chú (cha, con) dạng trang nút cảm ứng (không thanh cuộn Windows).
    /// - Mỗi dòng có nút mở/thu (khi có con), "Thêm con", "Sửa", "Xóa" đủ lớn để chạm.
    /// - Đáy có "THÊM" (ghi chú gốc) và "THOÁT".
    /// Phần cây, CRUD qua LineNoteService và preview nằm ở TouchLineNoteCatalogForm.Actions.cs.
    /// </summary>
    internal sealed partial class TouchLineNoteCatalogForm : BaseForm, IScreenPreview
    {
        public const int RowsPerPage = 7;
        internal const string ScreenTitle = "DANH MỤC GHI CHÚ";

        private sealed class VisibleRow
        {
            public LineNoteNode Node;
            public int Depth;
            public bool HasChildren;
            public bool IsCollapsed;
        }

        private sealed class RowSlot
        {
            public Panel Container;
            public TouchButton BtnToggle;
            public Label LblName;
            public TouchButton BtnAddChild;
            public TouchButton BtnRename;
            public TouchButton BtnDelete;
            public VisibleRow Current;
        }

        private readonly UserSession _actor;
        private readonly LineNoteService _service;
        private readonly bool _built;

        private readonly List<LineNoteNode> _allNodes = new List<LineNoteNode>();
        private readonly List<VisibleRow> _visibleRows = new List<VisibleRow>();
        private readonly HashSet<string> _collapsedIds = new HashSet<string>(StringComparer.Ordinal);
        private int _pageIndex;

        private readonly Panel _header = new Panel();
        private readonly Label _lblTitle = new Label { Text = ScreenTitle };
        private readonly Panel _listHost = new Panel();
        private readonly Label _lblEmpty = new Label { Text = "Chưa có ghi chú nào. Chạm THÊM để tạo ghi chú mới." };
        private readonly RowSlot[] _slots = new RowSlot[RowsPerPage];

        private readonly Panel _pagerBar = new Panel();
        private readonly TouchButton _btnPrevPage = new TouchButton { Text = "◀" };
        private readonly Label _lblPage = new Label();
        private readonly TouchButton _btnNextPage = new TouchButton { Text = "▶" };

        private readonly TouchButton _btnAddRoot = new TouchButton { Text = "THÊM" };
        private readonly TouchButton _btnExit = new TouchButton { Text = "THOÁT" };

        private readonly Font _titleFont;
        private readonly Font _rootFont;
        private readonly Font _childFont;
        private readonly Font _rowBtnFont;
        private readonly Font _bottomBtnFont;
        private readonly Font _pagerFont;

        internal bool SuppressPopup { get; set; }
        internal string LastWarningForTest { get; private set; }
        internal string LastConfirmMessageForTest { get; private set; }

        internal Label TitleLabelForTest { get { return _lblTitle; } }
        internal TouchButton AddRootButtonForTest { get { return _btnAddRoot; } }
        internal TouchButton ExitButtonForTest { get { return _btnExit; } }
        internal TouchButton PrevPageButtonForTest { get { return _btnPrevPage; } }
        internal TouchButton NextPageButtonForTest { get { return _btnNextPage; } }
        internal int VisibleRowCountForTest { get { return _visibleRows.Count; } }
        internal int PageCountForTest { get { return PageCount; } }
        internal int PageIndexForTest { get { return _pageIndex; } }

        private int PageCount
        {
            get { return Math.Max(1, (_visibleRows.Count + RowsPerPage - 1) / RowsPerPage); }
        }

        public TouchLineNoteCatalogForm(string databasePath, UserSession actor)
            : this(databasePath, actor, null)
        {
        }

        internal TouchLineNoteCatalogForm(string databasePath, UserSession actor, IList<LineNoteNode> initialNodes)
        {
            _actor = actor;
            _service = string.IsNullOrEmpty(databasePath) ? null : new LineNoteService(databasePath);

            Text = ScreenTitle;
            FormBorderStyle = FormBorderStyle.None;
            WindowState = FormWindowState.Maximized;
            StartPosition = FormStartPosition.Manual;
            DoubleBuffered = true;
            KeyPreview = true;
            BackColor = TouchPalette.OrderBackground;

            _titleFont = TouchPalette.CreateHeadingFont(2f, FontStyle.Bold);
            _rootFont = TouchPalette.CreateHeadingFont(1f, FontStyle.Bold);
            _childFont = TouchPalette.CreateBodyFont(1f, FontStyle.Regular);
            _rowBtnFont = TouchPalette.CreateHeadingFont(0f, FontStyle.Bold);
            _bottomBtnFont = TouchPalette.CreateHeadingFont(1.5f, FontStyle.Bold);
            _pagerFont = TouchPalette.CreateHeadingFont(0.5f, FontStyle.Bold);

            BuildControls();
            _built = true;

            if (initialNodes != null)
            {
                _allNodes.AddRange(initialNodes);
                RebuildVisibleRows();
                RenderPage();
            }
            else
            {
                ReloadFromDatabase(null);
            }
            PerformLayout();
        }

        private void BuildControls()
        {
            _header.BackColor = TouchPalette.OrderBackground;
            _header.Paint += PaintHeaderBanner;

            _lblTitle.Font = _titleFont;
            _lblTitle.ForeColor = TouchPalette.TextLight;
            _lblTitle.BackColor = TouchPalette.DarkRedBannerBack;
            _lblTitle.TextAlign = ContentAlignment.MiddleCenter;
            _lblTitle.AutoEllipsis = true;
            _header.Controls.Add(_lblTitle);

            _listHost.BackColor = TouchPalette.OrderBackground;

            _lblEmpty.Font = _rootFont;
            _lblEmpty.ForeColor = TouchPalette.TextLight;
            _lblEmpty.BackColor = TouchPalette.OrderBackground;
            _lblEmpty.TextAlign = ContentAlignment.MiddleCenter;
            _lblEmpty.AutoEllipsis = true;
            _lblEmpty.Visible = false;
            _listHost.Controls.Add(_lblEmpty);

            for (int i = 0; i < RowsPerPage; i++)
            {
                RowSlot slot = CreateRowSlot(i);
                _slots[i] = slot;
                _listHost.Controls.Add(slot.Container);
            }

            _pagerBar.BackColor = TouchPalette.OrderBackground;
            _btnPrevPage.Font = _pagerFont;
            _btnPrevPage.FillColor = TouchPalette.PagerButtonBack;
            _btnPrevPage.ForeColor = TouchPalette.TextLight;
            _btnPrevPage.Click += delegate { GoToPage(_pageIndex - 1); };

            _lblPage.Font = _pagerFont;
            _lblPage.ForeColor = TouchPalette.TextLight;
            _lblPage.BackColor = TouchPalette.OrderBackground;
            _lblPage.TextAlign = ContentAlignment.MiddleCenter;
            _lblPage.AutoEllipsis = true;

            _btnNextPage.Font = _pagerFont;
            _btnNextPage.FillColor = TouchPalette.PagerButtonBack;
            _btnNextPage.ForeColor = TouchPalette.TextLight;
            _btnNextPage.Click += delegate { GoToPage(_pageIndex + 1); };

            _pagerBar.Controls.AddRange(new Control[] { _btnPrevPage, _lblPage, _btnNextPage });

            _btnAddRoot.Font = _bottomBtnFont;
            _btnAddRoot.FillColor = TouchPalette.LineEditPlusBack;
            _btnAddRoot.ForeColor = TouchPalette.TextLight;
            _btnAddRoot.Click += delegate { DoAddNode(null); };

            _btnExit.Font = _bottomBtnFont;
            _btnExit.FillColor = TouchPalette.OpenBillCloseBack;
            _btnExit.ForeColor = TouchPalette.TextLight;
            _btnExit.Click += delegate { DialogResult = DialogResult.OK; Close(); };

            Controls.AddRange(new Control[]
            {
                _header, _listHost, _pagerBar, _btnAddRoot, _btnExit
            });
        }

        private RowSlot CreateRowSlot(int index)
        {
            Color rowBg = (index % 2 == 1) ? TouchPalette.AlternateLineBack : TouchPalette.BillSurface;
            var container = new Panel
            {
                BackColor = rowBg,
                Visible = false
            };
            container.Paint += delegate(object sender, PaintEventArgs e)
            {
                var p = (Panel)sender;
                using (var pen = new Pen(TouchPalette.LineSeparator, 1f))
                    e.Graphics.DrawRectangle(pen, 0, 0, Math.Max(1, p.ClientSize.Width - 1), Math.Max(1, p.ClientSize.Height - 1));
            };

            var btnToggle = new TouchButton
            {
                Text = "▼",
                Font = _rowBtnFont,
                FillColor = TouchPalette.PagerButtonBack,
                ForeColor = TouchPalette.TextLight,
                Visible = false
            };

            var lblName = new Label
            {
                Font = _rootFont,
                ForeColor = TouchPalette.TextDark,
                BackColor = rowBg,
                TextAlign = ContentAlignment.MiddleLeft,
                AutoEllipsis = true
            };

            var btnAddChild = new TouchButton
            {
                Text = "Thêm con",
                Font = _rowBtnFont,
                FillColor = TouchPalette.LineEditPlusBack,
                ForeColor = TouchPalette.TextLight
            };

            var btnRename = new TouchButton
            {
                Text = "Sửa",
                Font = _rowBtnFont,
                FillColor = TouchPalette.PrimaryButtonBack,
                ForeColor = TouchPalette.TextLight
            };

            var btnDelete = new TouchButton
            {
                Text = "Xóa",
                Font = _rowBtnFont,
                FillColor = TouchPalette.DangerButtonBack,
                ForeColor = TouchPalette.TextLight
            };

            var slot = new RowSlot
            {
                Container = container,
                BtnToggle = btnToggle,
                LblName = lblName,
                BtnAddChild = btnAddChild,
                BtnRename = btnRename,
                BtnDelete = btnDelete
            };

            btnToggle.Click += delegate { if (slot.Current != null) ToggleExpand(slot.Current.Node.Id); };
            btnAddChild.Click += delegate { if (slot.Current != null) DoAddNode(slot.Current.Node); };
            btnRename.Click += delegate { if (slot.Current != null) DoRenameNode(slot.Current.Node); };
            btnDelete.Click += delegate { if (slot.Current != null) DoDeleteNode(slot.Current.Node); };

            container.Controls.AddRange(new Control[]
            {
                btnToggle, lblName, btnAddChild, btnRename, btnDelete
            });
            return slot;
        }

        private void PaintHeaderBanner(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float s = DeviceDpi / 96f;
            var rf = new RectangleF(1f, 1f, Math.Max(2f, _header.ClientSize.Width - 2.5f), Math.Max(2f, _header.ClientSize.Height - 2.5f));
            using (GraphicsPath path = Draw.Rounded(rf, 6f * s))
            {
                using (var br = new SolidBrush(TouchPalette.DarkRedBannerBack))
                    g.FillPath(br, path);
                using (var pen = new Pen(TouchPalette.ButtonLightBorder, 1.2f * s))
                    g.DrawPath(pen, path);
            }
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Escape)
            {
                DialogResult = DialogResult.OK;
                Close();
            }
        }

        protected override void OnLayout(LayoutEventArgs levent)
        {
            base.OnLayout(levent);
            int w = ClientSize.Width;
            int h = ClientSize.Height;
            if (!_built || w < 360 || h < 280)
                return;

            float s = DeviceDpi / 96f;
            int pad = Math.Max(6, (int)(8 * s));
            int gap = Math.Max(6, (int)(8 * s));
            int innerW = Math.Max(200, w - pad * 2);

            int headerH = Math.Max(40, Math.Min((int)(52 * s), h * 7 / 100));
            _header.SetBounds(pad, pad, innerW, headerH);
            int insetY = Math.Max(3, (int)(3 * s));
            _lblTitle.SetBounds(pad, insetY, Math.Max(60, innerW - pad * 2), Math.Max(20, headerH - insetY * 2));

            int bottomH = Math.Max(48, Math.Min((int)(58 * s), h * 8 / 100));
            int bottomY = h - pad - bottomH;
            int addW = Math.Max((int)(180 * s), w * 16 / 100);
            int exitW = Math.Max((int)(180 * s), w * 16 / 100);
            _btnAddRoot.SetBounds(pad, bottomY, addW, bottomH);
            _btnExit.SetBounds(w - pad - exitW, bottomY, exitW, bottomH);

            bool showPager = PageCount > 1;
            int pagerH = showPager ? Math.Max(38, (int)(42 * s)) : 0;
            _pagerBar.Visible = showPager;
            if (showPager)
            {
                int pagerY = bottomY - gap - pagerH;
                _pagerBar.SetBounds(pad, pagerY, innerW, pagerH);
                int navW = Math.Max((int)(72 * s), Math.Min((int)(120 * s), innerW / 5));
                _btnPrevPage.SetBounds(0, 0, navW, pagerH);
                _btnNextPage.SetBounds(innerW - navW, 0, navW, pagerH);
                _lblPage.SetBounds(navW + gap, 0, Math.Max(40, innerW - navW * 2 - gap * 2), pagerH);
            }

            int listTop = _header.Bottom + gap;
            int listBottom = showPager ? (_pagerBar.Top - gap) : (bottomY - gap);
            int listH = Math.Max(140, listBottom - listTop);
            _listHost.SetBounds(pad, listTop, innerW, listH);
            _lblEmpty.SetBounds(pad, pad, Math.Max(40, innerW - pad * 2), Math.Max(40, listH - pad * 2));

            LayoutRowSlots(s);
        }

        private void LayoutRowSlots(float s)
        {
            int hostW = _listHost.ClientSize.Width;
            int hostH = _listHost.ClientSize.Height;
            if (hostW < 120 || hostH < 100)
                return;

            int rowGap = Math.Max(4, (int)(5 * s));
            float rowH = (hostH - rowGap * (RowsPerPage - 1)) / (float)RowsPerPage;

            for (int i = 0; i < RowsPerPage; i++)
            {
                int y1 = (int)Math.Round(i * (rowH + rowGap));
                int y2 = i == RowsPerPage - 1 ? hostH : (int)Math.Round(i * (rowH + rowGap) + rowH);
                int bh = Math.Max(34, y2 - y1);
                _slots[i].Container.SetBounds(0, y1, hostW, bh);
                LayoutRowContent(_slots[i], s);
            }
        }

        private void LayoutRowContent(RowSlot slot, float s)
        {
            int rw = slot.Container.ClientSize.Width;
            int rh = slot.Container.ClientSize.Height;
            if (rw < 120 || rh < 24)
                return;

            int pad = Math.Max(4, (int)(6 * s));
            int gap = Math.Max(4, (int)(6 * s));
            int btnH = Math.Max(26, rh - pad * 2);

            int delW = Math.Max(72, (int)(84 * s));
            int renW = Math.Max(72, (int)(84 * s));
            int addW = Math.Max(108, (int)(122 * s));

            int xDel = rw - pad - delW;
            int xRen = xDel - gap - renW;
            int xAdd = xRen - gap - addW;

            slot.BtnDelete.SetBounds(xDel, pad, delW, btnH);
            slot.BtnRename.SetBounds(xRen, pad, renW, btnH);
            slot.BtnAddChild.SetBounds(xAdd, pad, addW, btnH);

            int depth = slot.Current != null ? Math.Min(slot.Current.Depth, 5) : 0;
            int indent = depth * (int)(28 * s);
            int toggleW = Math.Max(38, (int)(44 * s));
            int xLeft = pad + indent;
            slot.BtnToggle.SetBounds(xLeft, pad, toggleW, btnH);

            int xName = xLeft + toggleW + gap;
            int nameW = Math.Max(40, xAdd - gap - xName);
            slot.LblName.SetBounds(xName, pad, nameW, btnH);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _titleFont.Dispose();
                _rootFont.Dispose();
                _childFont.Dispose();
                _rowBtnFont.Dispose();
                _bottomBtnFont.Dispose();
                _pagerFont.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
