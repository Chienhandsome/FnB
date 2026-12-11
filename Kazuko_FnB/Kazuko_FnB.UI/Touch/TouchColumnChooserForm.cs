using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Infrastructure;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Dialogs;

namespace Kazuko_FnB.UI.Touch
{
    /// <summary>
    /// Hộp toàn màn hình "Thiết lập cột hiển thị" mở từ nút bánh răng trên 5 lưới POS cảm ứng (banh-rang.md §2).
    /// Phần thao tác cột, định dạng, kiểm tra và CreateForPreview nằm ở TouchColumnChooserForm.Actions.cs.
    /// </summary>
    internal sealed partial class TouchColumnChooserForm : BaseForm, IScreenPreview
    {
        internal static Func<TouchGridConfig, TouchGridConfig> PromptOverrideForTest { get; set; }

        private readonly TouchGridConfig _working;
        private readonly TouchGridTile _sampleTile;
        private readonly List<TouchGridColumnConfig> _unusedCols = new List<TouchGridColumnConfig>();
        private readonly List<TouchGridColumnConfig> _usedCols = new List<TouchGridColumnConfig>();
        private int _selectedUnusedIndex = -1;
        private int _selectedUsedIndex = -1;
        private bool _updatingInputs;
        private readonly bool _built;

        // Đầu form
        private readonly Panel _header = new Panel();
        private readonly Label _lblTitle = new Label();

        // Phần chọn cột (trái / giữa / phải / mép phải)
        private readonly Label _lblUnusedHeader = new Label { Text = "CÁC CỘT KHÔNG SỬ DỤNG" };
        private readonly TouchPagedGrid _unusedGrid = new TouchPagedGrid(1, 6, -0.5f);
        private readonly Label _lblUsedHeader = new Label { Text = "CÁC CỘT SỬ DỤNG" };
        private readonly TouchPagedGrid _usedGrid = new TouchPagedGrid(1, 6, -0.5f);

        private readonly TouchButton _btnAdd = new TouchButton { Text = "THÊM >>" };
        private readonly TouchButton _btnRemove = new TouchButton { Text = "<< XÓA" };
        private readonly TouchButton _btnRemoveAll = new TouchButton { Text = "<< XÓA HẾT" };
        private readonly TouchButton _btnMoveUp = new TouchButton { Text = "LÊN" };
        private readonly TouchButton _btnMoveDown = new TouchButton { Text = "XUỐNG" };

        // Phần Định dạng (ẩn/hiện bởi nút ĐỊNH DẠNG)
        private readonly Panel _formatPanel = new Panel { Visible = false };
        private readonly Label _lblPreviewHeader = new Label { Text = "XEM TRƯỚC" };
        private readonly TouchGridPreviewBox _previewBox = new TouchGridPreviewBox();
        private readonly TouchButton _btnAlignLeft = new TouchButton { Text = "CĂN TRÁI" };
        private readonly TouchButton _btnAlignRight = new TouchButton { Text = "CĂN PHẢI" };
        private readonly TouchButton _btnBold = new TouchButton { Text = "ĐẬM" };
        private readonly TouchButton _btnItalic = new TouchButton { Text = "NGHIÊNG" };
        private readonly TouchButton _btnFontSize = new TouchButton { Text = "CỠ CHỮ: 10" };
        private readonly TouchButton _btnForeColor = new TouchButton { Text = "MÀU CHỮ" };
        private readonly Label _lblShortCaption = new Label { Text = "Tiêu đề viết tắt:" };
        private readonly TextBox _txtShortCaption = new TextBox { MaxLength = 60 };
        private readonly TouchButton _btnShortCaptionKb = new TouchButton { Glyph = TouchGlyphKind.Keyboard, PreventFocus = true };
        private readonly TouchButton _btnColCount = new TouchButton { Text = "SỐ CỘT: 1" };
        private readonly TouchButton _btnRowCount = new TouchButton { Text = "SỐ DÒNG: 6" };
        private readonly TouchButton _btnCellColor = new TouchButton { Text = "MÀU Ô" };
        private readonly TouchButton _btnShowHeader = new TouchButton { Text = "HIỆN TIÊU ĐỀ" };

        // Bàn phím chữ cho "Tiêu đề viết tắt"
        private readonly TouchQwertyKeyboard _keyboard = new TouchQwertyKeyboard { Visible = false };

        // Hàng nút đáy
        private readonly TouchButton _btnFormat = new TouchButton { Text = "ĐỊNH DẠNG" };
        private readonly TouchButton _btnUpdate = new TouchButton { Text = "CẬP NHẬT" };
        private readonly TouchButton _btnExit = new TouchButton { Text = "THOÁT" };

        private readonly Font _titleFont;
        private readonly Font _sectionFont;
        private readonly Font _btnFont;
        private readonly Font _formatBtnFont;
        private readonly Font _inputFont;

        public TouchGridConfig ResultConfig { get; private set; }
        internal bool SuppressPopup { get; set; }
        internal string LastWarningForTest { get; private set; }

        public TouchColumnChooserForm(
            string gridTitle,
            TouchGridConfig initialConfig,
            TouchGridTile sampleTile,
            bool openFormatInitially = false)
        {
            _working = initialConfig != null ? initialConfig.Clone() : TouchGridDefaults.CreateOrderLineDefault();
            _working.RowCount = TouchGridConfig.ClampDimension(_working.RowCount);
            _working.ColumnCount = TouchGridConfig.ClampDimension(_working.ColumnCount);
            _sampleTile = sampleTile ?? TouchGridCellRenderer.CreateOrderLinePreviewSampleTile();

            Text = "THIẾT LẬP CỘT HIỂN THỊ";
            FormBorderStyle = FormBorderStyle.None;
            WindowState = FormWindowState.Maximized;
            StartPosition = FormStartPosition.Manual;
            DoubleBuffered = true;
            KeyPreview = true;
            BackColor = TouchPalette.ChooserBackground;

            _titleFont = TouchPalette.CreateHeadingFont(2.5f, FontStyle.Bold);
            _sectionFont = TouchPalette.CreateHeadingFont(0f, FontStyle.Bold);
            _btnFont = TouchPalette.CreateHeadingFont(0.5f, FontStyle.Bold);
            _formatBtnFont = TouchPalette.CreateHeadingFont(-0.5f, FontStyle.Bold);
            _inputFont = TouchPalette.CreateBodyFont(2f, FontStyle.Regular);

            SplitInitialColumns();
            BuildControls(gridTitle);
            WireEvents();

            _formatPanel.Visible = openFormatInitially;
            _built = true;
            RefreshColumnGrids();
            RefreshFormatControls();
            PerformLayout();
        }

        public static TouchGridConfig Ask(
            IWin32Window owner,
            string gridTitle,
            TouchGridConfig currentConfig,
            TouchGridTile sampleTile,
            bool suppressPopup = false)
        {
            if (PromptOverrideForTest != null)
                return PromptOverrideForTest(currentConfig);
            if (suppressPopup)
                return null;
            using (var dlg = new TouchColumnChooserForm(gridTitle, currentConfig, sampleTile, false))
            {
                return dlg.ShowDialog(owner) == DialogResult.OK ? dlg.ResultConfig : null;
            }
        }

        private void BuildControls(string gridTitle)
        {
            _header.BackColor = TouchPalette.ChooserHeaderBack;
            _lblTitle.Text = string.IsNullOrWhiteSpace(gridTitle)
                ? "THIẾT LẬP CỘT HIỂN THỊ"
                : ("THIẾT LẬP CỘT HIỂN THỊ - " + gridTitle.Trim().ToUpper());
            _lblTitle.Font = _titleFont;
            _lblTitle.ForeColor = TouchPalette.TextLight;
            _lblTitle.BackColor = TouchPalette.ChooserHeaderBack;
            _lblTitle.TextAlign = ContentAlignment.MiddleCenter;
            _lblTitle.AutoEllipsis = true;
            _header.Controls.Add(_lblTitle);

            SetupSectionHeader(_lblUnusedHeader);
            SetupSectionHeader(_lblUsedHeader);
            SetupSectionHeader(_lblPreviewHeader);

            _unusedGrid.SurfaceBackColor = TouchPalette.ChooserListSurface;
            _unusedGrid.ShowSettingsButton = false;
            _unusedGrid.CellGap = 4;
            _unusedGrid.EmptyText = "(Trống)";

            _usedGrid.SurfaceBackColor = TouchPalette.ChooserListSurface;
            _usedGrid.ShowSettingsButton = false;
            _usedGrid.CellGap = 4;
            _usedGrid.EmptyText = "(Chưa chọn cột)";

            SetupButton(_btnAdd, TouchPalette.ChooserActionBack, _btnFont);
            SetupButton(_btnRemove, TouchPalette.ChooserRemoveBack, _btnFont);
            SetupButton(_btnRemoveAll, TouchPalette.ChooserRemoveAllBack, _btnFont);
            SetupButton(_btnMoveUp, TouchPalette.ChooserActionBack, _btnFont);
            SetupButton(_btnMoveDown, TouchPalette.ChooserActionBack, _btnFont);

            _formatPanel.BackColor = TouchPalette.ChooserFormatPanelBack;
            _previewBox.SurfaceBackColor = TouchPalette.ChooserPreviewSurface;

            SetupButton(_btnAlignLeft, TouchPalette.ChooserActionBack, _formatBtnFont);
            SetupButton(_btnAlignRight, TouchPalette.ChooserActionBack, _formatBtnFont);
            SetupButton(_btnBold, TouchPalette.ChooserActionBack, _formatBtnFont);
            SetupButton(_btnItalic, TouchPalette.ChooserActionBack, _formatBtnFont);
            SetupButton(_btnFontSize, TouchPalette.ChooserActionBack, _formatBtnFont);
            SetupButton(_btnForeColor, TouchPalette.ChooserActionBack, _formatBtnFont);

            _lblShortCaption.Font = _sectionFont;
            _lblShortCaption.ForeColor = TouchPalette.TextLight;
            _lblShortCaption.BackColor = TouchPalette.ChooserFormatPanelBack;
            _lblShortCaption.TextAlign = ContentAlignment.MiddleLeft;
            _lblShortCaption.AutoEllipsis = true;

            _txtShortCaption.Font = _inputFont;
            _txtShortCaption.BackColor = TouchPalette.InputSurface;
            _txtShortCaption.ForeColor = TouchPalette.TextDark;
            _txtShortCaption.BorderStyle = BorderStyle.FixedSingle;

            _btnShortCaptionKb.FillColor = TouchPalette.ChooserActionBack;
            _btnShortCaptionKb.ForeColor = TouchPalette.TextLight;

            SetupButton(_btnColCount, TouchPalette.ChooserActionBack, _formatBtnFont);
            SetupButton(_btnRowCount, TouchPalette.ChooserActionBack, _formatBtnFont);
            SetupButton(_btnCellColor, TouchPalette.ChooserActionBack, _formatBtnFont);
            SetupButton(_btnShowHeader, TouchPalette.NeutralButtonBack, _formatBtnFont);

            _formatPanel.Controls.AddRange(new Control[]
            {
                _lblPreviewHeader, _previewBox,
                _btnAlignLeft, _btnAlignRight, _btnBold, _btnItalic, _btnFontSize, _btnForeColor,
                _lblShortCaption, _txtShortCaption, _btnShortCaptionKb,
                _btnColCount, _btnRowCount, _btnCellColor, _btnShowHeader
            });

            SetupButton(_btnFormat, TouchPalette.ChooserFormatBtnBack, _btnFont);
            SetupButton(_btnUpdate, TouchPalette.ChooserUpdateBack, _btnFont);
            SetupButton(_btnExit, TouchPalette.ChooserExitBack, _btnFont);

            Controls.AddRange(new Control[]
            {
                _header,
                _lblUnusedHeader, _unusedGrid,
                _btnAdd, _btnRemove, _btnRemoveAll,
                _lblUsedHeader, _usedGrid,
                _btnMoveUp, _btnMoveDown,
                _formatPanel,
                _btnFormat, _btnUpdate, _btnExit,
                _keyboard
            });
            _keyboard.BringToFront();
        }

        private void SetupSectionHeader(Label lbl)
        {
            lbl.Font = _sectionFont;
            lbl.ForeColor = TouchPalette.TextLight;
            lbl.BackColor = TouchPalette.ChooserListHeaderBack;
            lbl.TextAlign = ContentAlignment.MiddleCenter;
            lbl.AutoEllipsis = true;
        }

        private static void SetupButton(TouchButton btn, Color fill, Font font)
        {
            btn.Font = font;
            btn.FillColor = fill;
            btn.ForeColor = TouchPalette.TextLight;
            btn.MultiLine = true;
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Escape)
            {
                if (_keyboard.Visible)
                {
                    _keyboard.Visible = false;
                    PerformLayout();
                }
                else
                {
                    DialogResult = DialogResult.Cancel;
                    Close();
                }
            }
        }

        protected override void OnLayout(LayoutEventArgs levent)
        {
            base.OnLayout(levent);
            if (!_built)
                return;
            int w = ClientSize.Width;
            int h = ClientSize.Height;
            if (w < 480 || h < 360)
                return;

            float s = DeviceDpi / 96f;
            int pad = Math.Max(8, (int)(10 * s));
            int gap = Math.Max(6, (int)(8 * s));
            int headerH = Math.Max(40, (int)(44 * s));
            _header.SetBounds(0, 0, w, headerH);
            _lblTitle.SetBounds(pad, 0, Math.Max(80, w - pad * 2), headerH);

            int bottomBtnH = Math.Max(48, (int)(54 * s));
            int bottomY = h - pad - bottomBtnH;
            int bodyW = Math.Max(300, w - pad * 2);
            int bottomBtnW = Math.Max(140, (bodyW - gap * 2) / 3);
            _btnFormat.SetBounds(pad, bottomY, bottomBtnW, bottomBtnH);
            _btnUpdate.SetBounds(pad + bottomBtnW + gap, bottomY, bottomBtnW, bottomBtnH);
            _btnExit.SetBounds(pad + (bottomBtnW + gap) * 2, bottomY, bodyW - (bottomBtnW + gap) * 2, bottomBtnH);

            int bodyTop = headerH + pad;
            int bodyH = Math.Max(180, bottomY - bodyTop - pad);

            int upperH;
            if (_formatPanel.Visible)
            {
                int fmtH = Math.Max((int)(220 * s), Math.Min((int)(290 * s), bodyH * 48 / 100));
                upperH = Math.Max(120, bodyH - fmtH - gap);
                _formatPanel.SetBounds(pad, bodyTop + upperH + gap, bodyW, Math.Max(140, bodyH - upperH - gap));
                LayoutFormatPanel(s, pad, gap);
            }
            else
            {
                upperH = bodyH;
            }

            LayoutColumnLists(pad, bodyTop, bodyW, upperH, gap, s);

            if (_keyboard.Visible)
            {
                int kbW = Math.Min(bodyW, (int)(920 * s));
                int kbTop = bodyTop;
                int kbBottom = _formatPanel.Visible ? (_formatPanel.Top - gap) : (bottomY - gap);
                int kbH = Math.Max(180, Math.Min((int)(270 * s), kbBottom - kbTop));
                int kbY = Math.Max(headerH + 4, kbBottom - kbH);
                _keyboard.SetBounds((w - kbW) / 2, kbY, kbW, kbH);
                _keyboard.BringToFront();
            }
        }

        private void LayoutColumnLists(int left, int top, int totalW, int totalH, int gap, float s)
        {
            int midW = Math.Max((int)(136 * s), Math.Min((int)(180 * s), totalW * 14 / 100));
            int edgeW = Math.Max((int)(108 * s), Math.Min((int)(146 * s), totalW * 11 / 100));
            int listW = Math.Max(100, (totalW - midW - edgeW - gap * 3) / 2);
            int usedListW = Math.Max(100, totalW - listW - midW - edgeW - gap * 3);

            int secH = Math.Max(28, (int)(32 * s));
            int gridH = Math.Max(80, totalH - secH - 2);

            int xUnused = left;
            int xMid = xUnused + listW + gap;
            int xUsed = xMid + midW + gap;
            int xEdge = xUsed + usedListW + gap;

            _lblUnusedHeader.SetBounds(xUnused, top, listW, secH);
            _unusedGrid.SetBounds(xUnused, top + secH + 2, listW, gridH);

            _lblUsedHeader.SetBounds(xUsed, top, usedListW, secH);
            _usedGrid.SetBounds(xUsed, top + secH + 2, usedListW, gridH);

            int midBtnH = Math.Max(42, Math.Min((int)(56 * s), (gridH - gap * 2) / 3));
            int midTotalH = midBtnH * 3 + gap * 2;
            int midY = top + secH + 2 + Math.Max(0, (gridH - midTotalH) / 2);
            _btnAdd.SetBounds(xMid, midY, midW, midBtnH);
            _btnRemove.SetBounds(xMid, midY + midBtnH + gap, midW, midBtnH);
            _btnRemoveAll.SetBounds(xMid, midY + (midBtnH + gap) * 2, midW, midBtnH);

            int edgeBtnH = Math.Max(44, Math.Min((int)(62 * s), (gridH - gap) / 2));
            int edgeTotalH = edgeBtnH * 2 + gap;
            int edgeY = top + secH + 2 + Math.Max(0, (gridH - edgeTotalH) / 2);
            _btnMoveUp.SetBounds(xEdge, edgeY, edgeW, edgeBtnH);
            _btnMoveDown.SetBounds(xEdge, edgeY + edgeBtnH + gap, edgeW, edgeBtnH);
        }

        private void LayoutFormatPanel(float s, int pad, int gap)
        {
            int w = _formatPanel.ClientSize.Width;
            int h = _formatPanel.ClientSize.Height;
            if (w < 240 || h < 120)
                return;

            int innerPad = Math.Max(6, (int)(8 * s));
            int prevW = Math.Max((int)(200 * s), Math.Min((int)(340 * s), w * 27 / 100));
            int prevHdrH = Math.Max(26, (int)(28 * s));

            _lblPreviewHeader.SetBounds(innerPad, innerPad, prevW, prevHdrH);
            _previewBox.SetBounds(
                innerPad,
                innerPad + prevHdrH + 2,
                prevW,
                Math.Max(60, h - innerPad * 2 - prevHdrH - 2));

            int rx = innerPad + prevW + gap;
            int rw = Math.Max(200, w - rx - innerPad);
            int availH = Math.Max(100, h - innerPad * 2);

            int row2H = Math.Max(36, (int)(42 * s));
            int btnRowH = Math.Max(40, Math.Min((int)(62 * s), (availH - row2H - gap * 2) / 2));
            int totalRowsH = btnRowH * 2 + row2H + gap * 2;
            int y1 = innerPad + Math.Max(0, (availH - totalRowsH) / 2);

            // Hàng 1: CĂN TRÁI | CĂN PHẢI | ĐẬM | NGHIÊNG | CỠ CHỮ: n | MÀU CHỮ
            TouchButton[] row1 = { _btnAlignLeft, _btnAlignRight, _btnBold, _btnItalic, _btnFontSize, _btnForeColor };
            LayoutEqualRow(row1, rx, y1, rw, btnRowH, gap);

            // Hàng 2: Tiêu đề viết tắt + ô nhập + nút bàn phím
            int y2 = y1 + btnRowH + gap;
            int lblW = Math.Max((int)(130 * s), Math.Min((int)(172 * s), rw * 20 / 100));
            int kbBtnW = Math.Max((int)(52 * s), (int)(60 * s));
            int txtW = Math.Max(80, rw - lblW - kbBtnW - gap * 2);
            _lblShortCaption.SetBounds(rx, y2, lblW, row2H);
            _txtShortCaption.SetBounds(rx + lblW + gap, y2 + Math.Max(0, (row2H - _txtShortCaption.Height) / 2), txtW, _txtShortCaption.Height);
            _btnShortCaptionKb.SetBounds(rx + lblW + gap + txtW + gap, y2, kbBtnW, row2H);

            // Hàng 3: SỐ CỘT: n | SỐ DÒNG: n | MÀU Ô | HIỆN TIÊU ĐỀ
            int y3 = y2 + row2H + gap;
            TouchButton[] row3 = { _btnColCount, _btnRowCount, _btnCellColor, _btnShowHeader };
            LayoutEqualRow(row3, rx, y3, rw, btnRowH, gap);
        }

        private static void LayoutEqualRow(TouchButton[] buttons, int x, int y, int totalW, int height, int gap)
        {
            int n = buttons.Length;
            float cw = (totalW - gap * (n - 1)) / (float)n;
            for (int i = 0; i < n; i++)
            {
                int x1 = x + (int)Math.Round(i * (cw + gap));
                int x2 = i == n - 1 ? x + totalW : x + (int)Math.Round(i * (cw + gap) + cw);
                buttons[i].SetBounds(x1, y, Math.Max(40, x2 - x1), height);
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _titleFont.Dispose();
                _sectionFont.Dispose();
                _btnFont.Dispose();
                _formatBtnFont.Dispose();
                _inputFont.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
