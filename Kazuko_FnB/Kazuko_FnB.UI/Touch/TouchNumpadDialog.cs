using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Services;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Dialogs;

namespace Kazuko_FnB.UI.Touch
{
    /// <summary>Thông số mở hộp bàn phím số G5 dùng chung (cũng truyền vào hook kiểm thử không chặn).</summary>
    internal sealed class TouchNumpadRequest
    {
        public string Title { get; set; }
        public string Subtitle { get; set; }
        public decimal InitialValue { get; set; }
        public decimal MinValue { get; set; }
        public decimal MaxValue { get; set; }
        public bool AllowDecimal { get; set; }
        public int DecimalPlaces { get; set; }
        public bool ShowNote { get; set; }
        public string InitialNote { get; set; }
        public string DatabasePath { get; set; }
    }

    /// <summary>Kết quả hộp bàn phím số khi bật thêm ô ghi chú lúc chọn món.</summary>
    internal sealed class TouchNumpadResult
    {
        public decimal Value { get; set; }
        public string Note { get; set; }
    }

    /// <summary>
    /// Bàn phím số G5 dùng chung (giao-dien.md): ô giá trị, xóa lùi, 0-9, ".", "000", Đồng ý, Hủy bỏ.
    /// Khi request.ShowNote = true hiện thêm ô ghi chú món (gọi món có NhapSoLuongKhiChonMatHang).
    /// Hỗ trợ IScreenPreview cho id "cam-ung-ban-phim-so" và hook không chặn cho selftest.
    /// </summary>
    internal sealed class TouchNumpadDialog : BaseForm, IScreenPreview
    {
        internal static Func<TouchNumpadRequest, decimal?> PromptOverrideForTest { get; set; }
        internal static Func<TouchNumpadRequest, TouchNumpadResult> PromptWithNoteOverrideForTest { get; set; }

        private readonly decimal _minValue;
        private readonly decimal _maxValue;
        private readonly bool _allowDecimal;
        private readonly int _decimalPlaces;
        private readonly bool _showNote;
        private readonly string _databasePath;
        private readonly string _itemSubtitle;

        private readonly Panel _header = new Panel();
        private readonly Label _lblTitle = new Label();
        private readonly Panel _displayHost = new Panel();
        private readonly Label _lblDisplay = new Label();
        private readonly TouchButton _btnBackspace = new TouchButton { Text = "", Glyph = TouchGlyphKind.LeftArrow };
        private readonly TextBox _txtNote = new TextBox { MaxLength = LineNoteService.MaxNameLength };
        private readonly TouchButton _btnPickNote = new TouchButton { Text = "Ghi chú" };
        private readonly Label _lblError = new Label();
        private readonly TouchButton _btnOk = new TouchButton { Text = "", Glyph = TouchGlyphKind.RightArrow };
        private readonly TouchButton _btnCancel = new TouchButton { Text = "HỦY BỎ" };
        private readonly Dictionary<string, TouchButton> _keys = new Dictionary<string, TouchButton>(StringComparer.Ordinal);
        private readonly List<TouchButton> _digitKeys = new List<TouchButton>();
        private TouchButton _btnZero;
        private TouchButton _btnDot;
        private TouchButton _btn000;
        private readonly bool _built;

        private readonly Font _titleFont;
        private readonly Font _subFont;
        private readonly Font _displayFont;
        private readonly Font _keyFont;
        private readonly Font _errorFont;

        private string _rawText;
        private bool _replaceOnNextInput;

        public decimal Value { get; private set; }
        public string Note { get; private set; }
        internal string DisplayTextForTest { get { return _lblDisplay.Text; } }
        internal string ErrorTextForTest { get { return _lblError.Text; } }
        internal TextBox NoteBoxForTest { get { return _txtNote; } }
        internal TouchButton PickNoteButtonForTest { get { return _btnPickNote; } }
        internal TouchButton OkButtonForTest { get { return _btnOk; } }
        internal TouchButton CancelButtonForTest { get { return _btnCancel; } }
        internal TouchButton BackspaceButtonForTest { get { return _btnBackspace; } }

        internal TouchButton KeyForTest(string key)
        {
            TouchButton b;
            return key != null && _keys.TryGetValue(key, out b) ? b : null;
        }

        public TouchNumpadDialog(TouchNumpadRequest request)
        {
            TouchNumpadRequest req = request ?? new TouchNumpadRequest
            {
                Title = "NHẬP SỐ",
                Subtitle = "",
                InitialValue = 1m,
                MinValue = 0m,
                MaxValue = 999999999m,
                AllowDecimal = true,
                DecimalPlaces = 2
            };

            _minValue = req.MinValue;
            _maxValue = req.MaxValue > req.MinValue ? req.MaxValue : 999999999m;
            _allowDecimal = req.AllowDecimal;
            _decimalPlaces = Math.Max(0, Math.Min(4, req.DecimalPlaces));
            _showNote = req.ShowNote;
            _databasePath = req.DatabasePath;
            _itemSubtitle = req.Subtitle ?? "";

            Text = req.Title ?? "NHẬP SỐ";
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterParent;
            DoubleBuffered = true;
            KeyPreview = true;
            BackColor = TouchPalette.OrderBackground;

            float s = DeviceDpi / 96f;
            Size = new Size((int)(410 * s), (int)((_showNote ? 560 : 510) * s));

            _titleFont = TouchPalette.CreateHeadingFont(1.5f, FontStyle.Bold);
            _subFont = TouchPalette.CreateBodyFont(0f, FontStyle.Regular);
            _displayFont = TouchPalette.CreateHeadingFont(14f, FontStyle.Bold);
            _keyFont = TouchPalette.CreateHeadingFont(8f, FontStyle.Bold);
            _errorFont = TouchPalette.CreateBodyFont(-0.5f, FontStyle.Bold);

            _rawText = req.InitialValue == 0m
                ? "0"
                : NumberInput.FormatForDisplay(req.InitialValue, _decimalPlaces, false).Replace(',', '.');
            _replaceOnNextInput = true;
            Value = req.InitialValue;
            _txtNote.Text = req.InitialNote ?? "";

            BuildControls(req.Title ?? "NHẬP SỐ");
            RefreshDisplay();
            _built = true;
            PerformLayout();
        }

        public static decimal? Ask(IWin32Window owner, TouchNumpadRequest request, bool suppressPopup = false)
        {
            if (PromptOverrideForTest != null)
                return PromptOverrideForTest(request);
            if (suppressPopup)
                return null;
            using (var dlg = new TouchNumpadDialog(request))
            {
                return dlg.ShowDialog(owner) == DialogResult.OK ? (decimal?)dlg.Value : null;
            }
        }

        public static TouchNumpadResult AskWithNote(IWin32Window owner, TouchNumpadRequest request, bool suppressPopup = false)
        {
            if (PromptWithNoteOverrideForTest != null)
                return PromptWithNoteOverrideForTest(request);
            if (PromptOverrideForTest != null)
            {
                decimal? v = PromptOverrideForTest(request);
                return v.HasValue ? new TouchNumpadResult { Value = v.Value, Note = "" } : null;
            }
            if (suppressPopup)
                return null;
            using (var dlg = new TouchNumpadDialog(request))
            {
                if (dlg.ShowDialog(owner) != DialogResult.OK)
                    return null;
                return new TouchNumpadResult { Value = dlg.Value, Note = dlg.Note };
            }
        }

        public static TouchNumpadDialog CreateForPreview()
        {
            return new TouchNumpadDialog(new TouchNumpadRequest
            {
                Title = "NHẬP SỐ LƯỢNG / ĐƠN GIÁ",
                Subtitle = "Trà sữa trân châu",
                InitialValue = 35000m,
                MinValue = 0m,
                MaxValue = 999999999m,
                AllowDecimal = true,
                DecimalPlaces = 2
            });
        }

        public void Preview(string option)
        {
            Size sz;
            if (TouchModeRunner.ParsePreviewSize(option, out sz))
            {
                WindowState = FormWindowState.Normal;
                Size = sz;
                PerformLayout();
            }
        }

        private void BuildControls(string title)
        {
            _header.BackColor = TouchPalette.NumpadHeaderBack;
            _lblTitle.Text = (title ?? "NHẬP SỐ").ToUpper();
            _lblTitle.Font = _titleFont;
            _lblTitle.ForeColor = TouchPalette.TextLight;
            _lblTitle.BackColor = TouchPalette.NumpadHeaderBack;
            _lblTitle.TextAlign = ContentAlignment.MiddleCenter;
            _lblTitle.AutoEllipsis = true;
            _header.Controls.Add(_lblTitle);

            _displayHost.BackColor = TouchPalette.InputSurface;
            _lblDisplay.Font = _displayFont;
            _lblDisplay.ForeColor = TouchPalette.TextDark;
            _lblDisplay.BackColor = TouchPalette.InputSurface;
            _lblDisplay.TextAlign = ContentAlignment.MiddleCenter;
            _lblDisplay.AutoEllipsis = true;
            _displayHost.Controls.Add(_lblDisplay);

            _btnBackspace.Font = _keyFont;
            _btnBackspace.FillColor = TouchPalette.NumpadBackspaceBack;
            _btnBackspace.ForeColor = TouchPalette.TextLight;
            _btnBackspace.BorderColor = TouchPalette.ButtonLightBorder;
            _btnBackspace.CornerRadius = 6;
            _btnBackspace.Click += delegate { PressBackspace(); };

            _txtNote.Font = _subFont;
            _txtNote.BackColor = TouchPalette.InputSurface;
            _txtNote.ForeColor = TouchPalette.TextDark;
            _txtNote.Visible = _showNote;

            _btnPickNote.Font = _errorFont;
            _btnPickNote.FillColor = TouchPalette.PrimaryButtonBack;
            _btnPickNote.ForeColor = TouchPalette.TextLight;
            _btnPickNote.Visible = _showNote;
            _btnPickNote.Click += delegate
            {
                string picked = TouchLineNoteDialog.Ask(this, _databasePath, _itemSubtitle, _txtNote.Text);
                if (picked != null)
                    _txtNote.Text = picked;
            };

            _lblError.Font = _errorFont;
            _lblError.ForeColor = TouchPalette.LoginErrorFore;
            _lblError.BackColor = TouchPalette.OrderBackground;
            _lblError.TextAlign = ContentAlignment.MiddleLeft;
            _lblError.AutoEllipsis = true;

            // Bố cục đúng goc-ban-phim-so.jpg: 1 2 3 / 4 5 6 / 7 8 9 / 0 . [Đồng ý] / 000 [Hủy bỏ]
            string[] digits = { "1", "2", "3", "4", "5", "6", "7", "8", "9" };
            for (int i = 0; i < digits.Length; i++)
            {
                TouchButton btn = CreateNumKey(digits[i], true);
                _digitKeys.Add(btn);
            }
            _btnZero = CreateNumKey("0", true);
            _btnDot = CreateNumKey(".", _allowDecimal);
            _btn000 = CreateNumKey("000", true);

            _btnOk.Font = _titleFont;
            _btnOk.FillColor = TouchPalette.NumpadOkBack;
            _btnOk.ForeColor = TouchPalette.TextLight;
            _btnOk.BorderColor = TouchPalette.ButtonLightBorder;
            _btnOk.CornerRadius = 6;
            _btnOk.Click += delegate { TryConfirm(); };

            _btnCancel.Font = _titleFont;
            _btnCancel.FillColor = TouchPalette.NumpadCancelBack;
            _btnCancel.ForeColor = TouchPalette.TextLight;
            _btnCancel.BorderColor = TouchPalette.ButtonLightBorder;
            _btnCancel.CornerRadius = 6;
            _btnCancel.Click += delegate { DialogResult = DialogResult.Cancel; Close(); };

            Controls.Add(_header);
            Controls.Add(_displayHost);
            Controls.Add(_btnBackspace);
            Controls.Add(_txtNote);
            Controls.Add(_btnPickNote);
            Controls.Add(_lblError);
            Controls.Add(_btnOk);
            Controls.Add(_btnCancel);
        }

        private TouchButton CreateNumKey(string key, bool enabled)
        {
            var btn = new TouchButton
            {
                Text = key,
                Font = _keyFont,
                FillColor = TouchPalette.NumpadKeyBack,
                ForeColor = TouchPalette.TextLight,
                BorderColor = TouchPalette.ButtonLightBorder,
                CornerRadius = 6,
                Enabled = enabled
            };
            string captured = key;
            btn.Click += delegate { PressKey(captured); };
            _keys[key] = btn;
            Controls.Add(btn);
            return btn;
        }

        private void PressKey(string key)
        {
            _lblError.Text = "";
            if (key == ".")
            {
                if (!_allowDecimal)
                    return;
                if (_replaceOnNextInput || string.IsNullOrEmpty(_rawText))
                {
                    _rawText = "0.";
                    _replaceOnNextInput = false;
                }
                else if (_rawText.IndexOf('.') < 0)
                {
                    _rawText += ".";
                }
                RefreshDisplay();
                return;
            }

            if (_replaceOnNextInput)
            {
                _rawText = key == "000" ? "0" : key;
                _replaceOnNextInput = false;
            }
            else if (_rawText == "0")
            {
                _rawText = key == "000" ? "0" : key;
            }
            else if (_rawText.Length + key.Length <= 14)
            {
                _rawText += key;
            }
            RefreshDisplay();
        }

        private void PressBackspace()
        {
            _lblError.Text = "";
            _replaceOnNextInput = false;
            if (string.IsNullOrEmpty(_rawText) || _rawText.Length <= 1)
                _rawText = "0";
            else
                _rawText = _rawText.Substring(0, _rawText.Length - 1);
            RefreshDisplay();
        }

        private void RefreshDisplay()
        {
            decimal parsed;
            if (_rawText.IndexOf('.') < 0 && NumberInput.TryParse(_rawText, out parsed))
                _lblDisplay.Text = NumberInput.FormatForDisplay(parsed, 0, true);
            else
                _lblDisplay.Text = _rawText;
        }

        private void TryConfirm()
        {
            decimal parsed;
            if (!NumberInput.TryParseForBox(_rawText, _decimalPlaces, !_allowDecimal, out parsed))
            {
                _lblError.Text = "Giá trị số không hợp lệ.";
                return;
            }
            if (parsed < _minValue || parsed > _maxValue)
            {
                _lblError.Text = string.Format("Giá trị phải từ {0} đến {1}.",
                    NumberInput.FormatForDisplay(_minValue, _decimalPlaces, true),
                    NumberInput.FormatForDisplay(_maxValue, _decimalPlaces, true));
                return;
            }
            Value = parsed;
            Note = (_txtNote.Text ?? "").Trim();
            DialogResult = DialogResult.OK;
            Close();
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Escape)
            {
                DialogResult = DialogResult.Cancel;
                Close();
            }
            else if (e.KeyCode == Keys.Enter)
            {
                TryConfirm();
            }
            else if (e.KeyCode == Keys.Back && !_txtNote.Focused)
            {
                PressBackspace();
            }
        }

        protected override void OnLayout(LayoutEventArgs levent)
        {
            base.OnLayout(levent);
            float s = DeviceDpi / 96f;
            int w = ClientSize.Width;
            int h = ClientSize.Height;
            if (!_built || w < 100 || h < 100)
                return;

            int pad = Math.Max(6, (int)(8 * s));
            int gap = Math.Max(4, (int)(6 * s));
            int gridW = w - pad * 2;
            float cw = (gridW - gap * 2) / 3f;
            int col0X = pad;
            int col1X = pad + (int)Math.Round(cw + gap);
            int col2X = pad + (int)Math.Round(2 * (cw + gap));
            int col0W = Math.Max(20, col1X - gap - col0X);
            int col1W = Math.Max(20, col2X - gap - col1X);
            int col2W = Math.Max(20, pad + gridW - col2X);

            int headerH = Math.Max(34, (int)(38 * s));
            _header.SetBounds(pad, pad, gridW, headerH);
            _lblTitle.SetBounds((int)(6 * s), 0, Math.Max(40, gridW - (int)(12 * s)), headerH);

            int y = _header.Bottom + gap;
            int dispH = Math.Max(48, (int)(56 * s));
            int dispW = Math.Max(80, col2X - gap - col0X);
            _displayHost.SetBounds(col0X, y, dispW, dispH);
            _lblDisplay.SetBounds((int)(8 * s), 0, Math.Max(20, dispW - (int)(16 * s)), dispH);
            _btnBackspace.SetBounds(col2X, y, col2W, dispH);
            y += dispH + gap;

            if (_showNote)
            {
                int noteH = (int)(32 * s);
                int pickW = (int)(86 * s);
                int noteW = Math.Max(80, gridW - pickW - gap);
                _txtNote.SetBounds(pad, y + (int)(2 * s), noteW, noteH);
                _btnPickNote.SetBounds(pad + noteW + gap, y, pickW, noteH + (int)(2 * s));
                y += noteH + (int)(6 * s);
            }

            int errH = (int)(20 * s);
            _lblError.SetBounds(pad, y, gridW, errH);
            y += errH + (int)(2 * s);

            // 5 hàng phím đúng goc-ban-phim-so.jpg: 1 2 3 / 4 5 6 / 7 8 9 / 0 . [Đồng ý] / 000 [Hủy bỏ]
            int gridH = Math.Max(180, h - y - pad);
            float rh = (gridH - gap * 4) / 5f;
            int[] colXs = { col0X, col1X, col2X };
            int[] colWs = { col0W, col1W, col2W };

            for (int r = 0; r < 3; r++)
            {
                int ry1 = y + (int)Math.Round(r * (rh + gap));
                int ry2 = y + (int)Math.Round(r * (rh + gap) + rh);
                int bh = Math.Max(26, ry2 - ry1);
                for (int c = 0; c < 3; c++)
                {
                    int idx = r * 3 + c;
                    if (idx < _digitKeys.Count)
                        _digitKeys[idx].SetBounds(colXs[c], ry1, colWs[c], bh);
                }
            }

            int r3Y1 = y + (int)Math.Round(3 * (rh + gap));
            int r3Y2 = y + (int)Math.Round(3 * (rh + gap) + rh);
            int r3H = Math.Max(26, r3Y2 - r3Y1);
            _btnZero.SetBounds(col0X, r3Y1, col0W, r3H);
            _btnDot.SetBounds(col1X, r3Y1, col1W, r3H);
            _btnOk.SetBounds(col2X, r3Y1, col2W, r3H);

            int r4Y1 = y + (int)Math.Round(4 * (rh + gap));
            int r4H = Math.Max(26, y + gridH - r4Y1);
            _btn000.SetBounds(col0X, r4Y1, col0W, r4H);
            _btnCancel.SetBounds(col1X, r4Y1, Math.Max(40, pad + gridW - col1X), r4H);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            using (var pen = new Pen(TouchPalette.ButtonLightBorder, 2f))
                e.Graphics.DrawRectangle(pen, 1, 1, ClientSize.Width - 2, ClientSize.Height - 2);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _titleFont.Dispose();
                _subFont.Dispose();
                _displayFont.Dispose();
                _keyFont.Dispose();
                _errorFont.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
