using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Dialogs;

namespace Kazuko_FnB.UI.Touch
{
    /// <summary>
    /// Hộp giảm giá theo nhóm bản cảm ứng (G7, giao-dien.md):
    /// bốn ô % Đồ ăn, Đồ uống, Dịch vụ, Đồ khác; bàn phím số tự vẽ; nút Thực hiện và Hủy bỏ.
    /// Hỗ trợ IScreenPreview cho id "cam-ung-giam-gia-nhom" và hook không chặn cho selftest.
    /// </summary>
    internal sealed class TouchGroupDiscountDialog : BaseForm, IScreenPreview
    {
        internal static Func<GroupDiscountInput> PromptOverrideForTest { get; set; }

        private readonly Panel _header = new Panel();
        private readonly Label _lblTitle = new Label();
        private readonly Label _lblSubtitle = new Label();

        private readonly Label[] _fieldLabels = new Label[4];
        private readonly TouchButton[] _fieldButtons = new TouchButton[4];
        private readonly decimal[] _rates = new decimal[4];
        private readonly string[] _rawInputs = { "0", "0", "0", "0" };
        private readonly Label _lblError = new Label();

        private readonly List<TouchButton> _numKeys = new List<TouchButton>();
        private readonly Dictionary<string, TouchButton> _keyMap = new Dictionary<string, TouchButton>(StringComparer.Ordinal);
        private readonly TouchButton _btnApply = new TouchButton { Text = "Thực hiện" };
        private readonly TouchButton _btnCancel = new TouchButton { Text = "Hủy bỏ" };

        private readonly Font _titleFont;
        private readonly Font _subFont;
        private readonly Font _valFont;
        private readonly Font _keyFont;

        private int _activeIndex;
        private bool _replaceOnNext = true;

        public GroupDiscountInput Result
        {
            get
            {
                return new GroupDiscountInput
                {
                    FoodRate = _rates[0],
                    DrinkRate = _rates[1],
                    ServiceRate = _rates[2],
                    OtherRate = _rates[3]
                };
            }
        }

        internal TouchButton FieldButtonForTest(int idx) { return idx >= 0 && idx < 4 ? _fieldButtons[idx] : null; }
        internal TouchButton ApplyButtonForTest { get { return _btnApply; } }
        internal TouchButton CancelButtonForTest { get { return _btnCancel; } }
        internal TouchButton KeyForTest(string k) { TouchButton b; return _keyMap.TryGetValue(k, out b) ? b : null; }

        public TouchGroupDiscountDialog()
        {
            Text = "GIẢM GIÁ THEO NHÓM";
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterParent;
            DoubleBuffered = true;
            KeyPreview = true;
            BackColor = TouchPalette.DialogBackground;

            float s = DeviceDpi / 96f;
            Size = new Size((int)(740 * s), (int)(480 * s));

            _titleFont = TouchPalette.CreateHeadingFont(3f, FontStyle.Bold);
            _subFont = TouchPalette.CreateBodyFont(0.5f, FontStyle.Regular);
            _valFont = TouchPalette.CreateHeadingFont(2.5f, FontStyle.Bold);
            _keyFont = TouchPalette.CreateHeadingFont(3f, FontStyle.Bold);

            BuildControls();
            SelectField(0);
            RefreshFields();
            _built = true;
            PerformLayout();
        }

        // Đặt Size trong constructor gọi OnLayout khi nút chưa được tạo; chỉ xếp bố cục sau khi dựng xong.
        private readonly bool _built;

        public static GroupDiscountInput Ask(IWin32Window owner, bool suppressPopup = false)
        {
            if (PromptOverrideForTest != null)
                return PromptOverrideForTest();
            if (suppressPopup)
                return null;
            using (var dlg = new TouchGroupDiscountDialog())
            {
                return dlg.ShowDialog(owner) == DialogResult.OK ? dlg.Result : null;
            }
        }

        public static TouchGroupDiscountDialog CreateForPreview()
        {
            var dlg = new TouchGroupDiscountDialog();
            dlg._rates[0] = 10m;
            dlg._rates[1] = 15m;
            dlg._rawInputs[0] = "10";
            dlg._rawInputs[1] = "15";
            dlg.RefreshFields();
            return dlg;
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

        private void BuildControls()
        {
            _header.BackColor = TouchPalette.DialogHeaderBackground;
            _lblTitle.Text = "GIẢM GIÁ THEO NHÓM";
            _lblTitle.Font = _titleFont;
            _lblTitle.ForeColor = TouchPalette.TextLight;
            _lblTitle.BackColor = TouchPalette.DialogHeaderBackground;
            _lblTitle.TextAlign = ContentAlignment.MiddleLeft;

            _lblSubtitle.Text = "Nhập tỉ lệ % giảm giá cho từng loại đồ";
            _lblSubtitle.Font = _subFont;
            _lblSubtitle.ForeColor = TouchPalette.TextLight;
            _lblSubtitle.BackColor = TouchPalette.DialogHeaderBackground;
            _lblSubtitle.TextAlign = ContentAlignment.MiddleLeft;
            _header.Controls.Add(_lblTitle);
            _header.Controls.Add(_lblSubtitle);
            Controls.Add(_header);

            string[] captions = { "Đồ ăn (%):", "Đồ uống (%):", "Dịch vụ (%):", "Đồ khác (%):" };
            for (int i = 0; i < 4; i++)
            {
                var lbl = new Label
                {
                    Text = captions[i],
                    Font = _subFont,
                    ForeColor = TouchPalette.TextDark,
                    BackColor = TouchPalette.DialogBackground,
                    TextAlign = ContentAlignment.MiddleLeft
                };
                var btn = new TouchButton
                {
                    Font = _valFont,
                    FillColor = TouchPalette.InputSurface,
                    ForeColor = TouchPalette.TextDark,
                    BorderColor = TouchPalette.PrimaryButtonBack,
                    SelectedBorderColor = TouchPalette.WarningButtonBack
                };
                int captured = i;
                btn.Click += delegate { SelectField(captured); };
                _fieldLabels[i] = lbl;
                _fieldButtons[i] = btn;
                Controls.Add(lbl);
                Controls.Add(btn);
            }

            _lblError.Font = _subFont;
            _lblError.ForeColor = TouchPalette.TotalHighlightFore;
            _lblError.BackColor = TouchPalette.DialogBackground;
            _lblError.TextAlign = ContentAlignment.MiddleLeft;
            Controls.Add(_lblError);

            string[] keys = { "7", "8", "9", "4", "5", "6", "1", "2", "3", "0", ".", "⌫", "Xóa ô", "Xóa hết" };
            for (int i = 0; i < keys.Length; i++)
            {
                string k = keys[i];
                bool isWarn = k == "⌫" || k == "Xóa ô" || k == "Xóa hết";
                var btn = new TouchButton
                {
                    Text = k,
                    Font = k.Length > 3 ? _subFont : _keyFont,
                    FillColor = isWarn
                        ? TouchPalette.WarningButtonBack
                        : (k == "." ? TouchPalette.KeyAccentBack : TouchPalette.KeyButtonBack),
                    ForeColor = isWarn ? TouchPalette.TextLight : TouchPalette.TextDark
                };
                string captured = k;
                btn.Click += delegate { HandleKey(captured); };
                _numKeys.Add(btn);
                _keyMap[k] = btn;
                Controls.Add(btn);
            }

            _btnApply.Font = _titleFont;
            _btnApply.FillColor = TouchPalette.SuccessButtonBack;
            _btnApply.ForeColor = TouchPalette.TextLight;
            _btnApply.Click += delegate { TryConfirm(); };

            _btnCancel.Font = _titleFont;
            _btnCancel.FillColor = TouchPalette.DangerButtonBack;
            _btnCancel.ForeColor = TouchPalette.TextLight;
            _btnCancel.Click += delegate { DialogResult = DialogResult.Cancel; Close(); };

            Controls.Add(_btnApply);
            Controls.Add(_btnCancel);
        }

        private void SelectField(int idx)
        {
            _activeIndex = Math.Max(0, Math.Min(3, idx));
            _replaceOnNext = true;
            _lblError.Text = "";
            for (int i = 0; i < 4; i++)
            {
                bool active = i == _activeIndex;
                _fieldButtons[i].IsSelected = active;
                _fieldButtons[i].FillColor = active ? TouchPalette.ActiveInputBack : TouchPalette.InputSurface;
                _fieldButtons[i].Invalidate();
            }
        }

        private void HandleKey(string key)
        {
            _lblError.Text = "";
            if (key == "Xóa hết")
            {
                for (int i = 0; i < 4; i++)
                {
                    _rates[i] = 0m;
                    _rawInputs[i] = "0";
                }
                _replaceOnNext = true;
                RefreshFields();
                return;
            }
            if (key == "Xóa ô")
            {
                _rates[_activeIndex] = 0m;
                _rawInputs[_activeIndex] = "0";
                _replaceOnNext = true;
                RefreshFields();
                return;
            }

            string raw = _rawInputs[_activeIndex];
            if (key == "⌫")
            {
                _replaceOnNext = false;
                raw = raw.Length <= 1 ? "0" : raw.Substring(0, raw.Length - 1);
            }
            else if (key == ".")
            {
                if (_replaceOnNext)
                {
                    raw = "0.";
                    _replaceOnNext = false;
                }
                else if (raw.IndexOf('.') < 0)
                {
                    raw += ".";
                }
            }
            else
            {
                if (_replaceOnNext || raw == "0")
                {
                    raw = key;
                    _replaceOnNext = false;
                }
                else if (raw.Length < 6)
                {
                    raw += key;
                }
            }

            decimal parsed;
            if (!NumberInput.TryParseForBox(raw, 2, false, out parsed))
                parsed = 0m;
            if (parsed > 100m)
            {
                _lblError.Text = "Tỉ lệ giảm giá chỉ từ 0 đến 100%.";
                parsed = 100m;
                raw = "100";
            }
            _rawInputs[_activeIndex] = raw;
            _rates[_activeIndex] = Math.Max(0m, Math.Min(100m, parsed));
            RefreshFields();
        }

        private void RefreshFields()
        {
            for (int i = 0; i < 4; i++)
            {
                string text = i == _activeIndex && _rawInputs[i].EndsWith(".", StringComparison.Ordinal)
                    ? _rawInputs[i] + " %"
                    : NumberInput.FormatForDisplay(_rates[i], 2, true) + " %";
                _fieldButtons[i].Text = text;
            }
        }

        private void TryConfirm()
        {
            for (int i = 0; i < 4; i++)
            {
                if (_rates[i] < 0m || _rates[i] > 100m)
                {
                    _lblError.Text = "Tỉ lệ giảm giá phải từ 0 đến 100%.";
                    return;
                }
            }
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
        }

        protected override void OnLayout(LayoutEventArgs levent)
        {
            base.OnLayout(levent);
            float s = DeviceDpi / 96f;
            int w = ClientSize.Width;
            int h = ClientSize.Height;
            if (!_built || w < 300 || h < 240)
                return;

            int pad = (int)(12 * s);
            int gap = (int)(8 * s);
            int headerH = (int)(58 * s);
            _header.SetBounds(0, 0, w, headerH);
            _lblTitle.SetBounds(pad, (int)(6 * s), w - pad * 2, (int)(26 * s));
            _lblSubtitle.SetBounds(pad, (int)(32 * s), w - pad * 2, (int)(22 * s));

            int bottomH = (int)(52 * s);
            int y = headerH + pad;
            int contentH = Math.Max(180, h - y - bottomH - pad * 2);
            int cw = w - pad * 2;
            int leftW = (cw - gap * 2) * 52 / 100;
            int rightX = pad + leftW + gap * 2;
            int rightW = Math.Max(140, cw - leftW - gap * 2);

            int rowH = (int)(50 * s);
            int capW = (int)(116 * s);
            int valW = Math.Max(80, leftW - capW - gap);
            for (int i = 0; i < 4; i++)
            {
                int ry = y + i * (rowH + gap);
                _fieldLabels[i].SetBounds(pad, ry, capW, rowH);
                _fieldButtons[i].SetBounds(pad + capW + gap, ry, valW, rowH);
            }
            _lblError.SetBounds(pad, y + 4 * (rowH + gap), leftW, Math.Max(22, contentH - 4 * (rowH + gap)));

            float krh = (contentH - gap * 4) / 5f;
            float kcw = (rightW - gap * 2) / 3f;
            for (int r = 0; r < 4; r++)
            {
                int ry1 = y + (int)Math.Round(r * (krh + gap));
                int ry2 = y + (int)Math.Round(r * (krh + gap) + krh);
                for (int c = 0; c < 3; c++)
                {
                    int rx1 = rightX + (int)Math.Round(c * (kcw + gap));
                    int rx2 = c == 2 ? rightX + rightW : rightX + (int)Math.Round(c * (kcw + gap) + kcw);
                    _numKeys[r * 3 + c].SetBounds(rx1, ry1, Math.Max(20, rx2 - rx1), Math.Max(24, ry2 - ry1));
                }
            }
            int r5Y = y + (int)Math.Round(4 * (krh + gap));
            int r5H = Math.Max(28, y + contentH - r5Y);
            int halfR = (rightW - gap) / 2;
            _numKeys[12].SetBounds(rightX, r5Y, halfR, r5H);
            _numKeys[13].SetBounds(rightX + halfR + gap, r5Y, rightW - halfR - gap, r5H);

            int by = h - pad - bottomH;
            int bw = (cw - gap) / 2;
            _btnApply.SetBounds(pad, by, bw, bottomH);
            _btnCancel.SetBounds(pad + bw + gap, by, cw - bw - gap, bottomH);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            using (var pen = new Pen(TouchPalette.DialogHeaderBackground, 2f))
                e.Graphics.DrawRectangle(pen, 1, 1, ClientSize.Width - 2, ClientSize.Height - 2);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _titleFont.Dispose();
                _subFont.Dispose();
                _valFont.Dispose();
                _keyFont.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
