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
    /// Hộp chọn mức giá bán bản cảm ứng khi khu vực đặt HIENTHILUACHON ('0') và bật giá 2/3/4
    /// (thay thế ServicePriceChoiceDialog của desktop trên màn cảm ứng, spec fb1412-giao-dien G1).
    /// </summary>
    internal sealed class TouchPriceChoiceDialog : BaseForm
    {
        private const int Gap96 = 12;
        private const int Pad96 = 16;
        private const int HeaderH96 = 58;
        private const int CancelH96 = 48;
        private const int MinBtnW96 = 160;
        private const int MaxBtnW96 = 228;
        private const int BtnH96 = 74;
        private const int MinDialogW96 = 340;

        internal static Func<ServiceMenuItem, decimal?> PromptOverrideForTest { get; set; }

        private readonly Panel _header = new Panel();
        private readonly Label _lblTitle = new Label();
        private readonly Label _lblSubtitle = new Label();
        private readonly List<TouchButton> _choiceButtons = new List<TouchButton>();
        private readonly TouchButton _btnCancel = new TouchButton { Text = "Đóng" };

        private readonly Font _titleFont;
        private readonly Font _subFont;
        private readonly Font _labelFont;
        private readonly Font _priceFont;
        private readonly Font _cancelFont;

        private int _cols = 1;
        private int _btnW96 = MinBtnW96;

        public decimal SelectedPrice { get; private set; }
        internal List<TouchButton> ChoiceButtonsForTest { get { return _choiceButtons; } }
        internal TouchButton CancelButtonForTest { get { return _btnCancel; } }

        public TouchPriceChoiceDialog(ServiceMenuItem item)
            : this(item, null)
        {
        }

        public TouchPriceChoiceDialog(ServiceMenuItem item, decimal? defaultPrice)
        {
            string itemName = item != null ? (item.Name ?? "").Trim() : "";
            Text = itemName.Length > 0 ? "CHỌN LOẠI GIÁ — " + itemName : "CHỌN LOẠI GIÁ";
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterParent;
            DoubleBuffered = true;
            KeyPreview = true;
            BackColor = TouchPalette.DialogBackground;

            _titleFont = TouchPalette.CreateHeadingFont(2.5f, FontStyle.Bold);
            _subFont = TouchPalette.CreateBodyFont(0f, FontStyle.Regular);
            _labelFont = TouchPalette.CreateBodyFont(0.5f, FontStyle.Regular);
            _priceFont = TouchPalette.CreateHeadingFont(4f, FontStyle.Bold);
            _cancelFont = TouchPalette.CreateHeadingFont(1.5f, FontStyle.Bold);

            List<ServicePriceOption> choices = ServiceOrderItemRules.BuildPriceChoices(item);
            int defaultIdx = ResolveDefaultIndex(choices, defaultPrice);
            BuildControls(itemName, choices, defaultIdx);

            float s = DeviceDpi / 96f;
            int n = Math.Max(1, _choiceButtons.Count);
            _cols = ServicePriceChoiceDialog.CalcGridColumns(n);
            int rows = (n + _cols - 1) / _cols;
            int gridW96 = _cols * _btnW96 + Math.Max(0, _cols - 1) * Gap96;
            int gridH96 = rows * BtnH96 + Math.Max(0, rows - 1) * Gap96;
            int dialogW96 = Math.Max(MinDialogW96, gridW96 + Pad96 * 2);
            int dialogH96 = HeaderH96 + Pad96 + gridH96 + Pad96 + CancelH96 + Pad96;
            Size = new Size((int)Math.Round(dialogW96 * s), (int)Math.Round(Math.Min(640, dialogH96) * s));
        }

        public static decimal? Ask(IWin32Window owner, ServiceMenuItem item, bool suppressPopup = false)
        {
            return Ask(owner, item, null, suppressPopup);
        }

        public static decimal? Ask(IWin32Window owner, ServiceMenuItem item, decimal? defaultPrice, bool suppressPopup = false)
        {
            if (PromptOverrideForTest != null)
                return PromptOverrideForTest(item);
            if (suppressPopup || item == null)
                return null;
            using (var dlg = new TouchPriceChoiceDialog(item, defaultPrice))
            {
                return dlg.ShowDialog(owner) == DialogResult.OK ? (decimal?)dlg.SelectedPrice : null;
            }
        }

        private static int ResolveDefaultIndex(IList<ServicePriceOption> choices, decimal? defaultPrice)
        {
            if (choices == null || choices.Count == 0)
                return -1;
            if (defaultPrice.HasValue)
            {
                for (int i = 0; i < choices.Count; i++)
                {
                    if (choices[i] != null && choices[i].Price == defaultPrice.Value)
                        return i;
                }
            }
            return 0;
        }

        private void BuildControls(string itemName, List<ServicePriceOption> choices, int defaultIdx)
        {
            _header.BackColor = TouchPalette.DialogHeaderBackground;
            _lblTitle.Text = itemName.Length > 0 ? "CHỌN LOẠI GIÁ — " + itemName : "CHỌN LOẠI GIÁ";
            _lblTitle.Font = _titleFont;
            _lblTitle.ForeColor = TouchPalette.TextLight;
            _lblTitle.BackColor = TouchPalette.DialogHeaderBackground;
            _lblTitle.TextAlign = ContentAlignment.MiddleLeft;
            _lblTitle.AutoEllipsis = true;

            int maxKey = Math.Min(9, choices.Count);
            _lblSubtitle.Text = maxKey > 1
                ? "Phím 1–" + maxKey + " chọn nhanh · Esc đóng"
                : maxKey == 1 ? "Phím 1 chọn nhanh · Esc đóng" : "Esc đóng";
            _lblSubtitle.Font = _subFont;
            _lblSubtitle.ForeColor = TouchPalette.TextLight;
            _lblSubtitle.BackColor = TouchPalette.DialogHeaderBackground;
            _lblSubtitle.TextAlign = ContentAlignment.MiddleLeft;
            _lblSubtitle.AutoEllipsis = true;
            _header.Controls.Add(_lblTitle);
            _header.Controls.Add(_lblSubtitle);
            Controls.Add(_header);

            float s = DeviceDpi / 96f;
            int maxPrefW96 = MinBtnW96;
            for (int i = 0; i < choices.Count; i++)
            {
                ServicePriceOption opt = choices[i];
                decimal capturedPrice = opt.Price;
                bool isDefault = i == defaultIdx;
                string label = string.IsNullOrWhiteSpace(opt.Label) ? "Giá " + (i + 1) : opt.Label.Trim();
                string keyLabel = i < 9 ? (i + 1) + ". " + label : label;
                string priceText = NumberInput.FormatForDisplay(opt.Price, 2, true);
                var btn = new TouchButton
                {
                    Text = keyLabel,
                    SubText = priceText,
                    Font = _labelFont,
                    SubFont = _priceFont,
                    FillColor = isDefault ? TouchPalette.DefaultAreaBack : TouchPalette.PriceChoiceBack,
                    ForeColor = TouchPalette.TextLight,
                    BorderColor = TouchPalette.ButtonLightBorder,
                    SelectedBorderColor = TouchPalette.SelectedAreaBorder,
                    IsSelected = isDefault,
                    Tag = capturedPrice
                };
                btn.Click += delegate
                {
                    SelectedPrice = capturedPrice;
                    DialogResult = DialogResult.OK;
                    Close();
                };

                int lw = TextRenderer.MeasureText(keyLabel, _labelFont).Width;
                int pw = TextRenderer.MeasureText(priceText, _priceFont).Width;
                int need96 = (int)Math.Ceiling(Math.Max(lw, pw) / s) + 28;
                if (need96 > maxPrefW96)
                    maxPrefW96 = need96;

                _choiceButtons.Add(btn);
                Controls.Add(btn);
            }
            _btnW96 = Math.Min(MaxBtnW96, Math.Max(MinBtnW96, maxPrefW96));

            _btnCancel.Font = _cancelFont;
            _btnCancel.FillColor = TouchPalette.NeutralButtonBack;
            _btnCancel.ForeColor = TouchPalette.TextLight;
            _btnCancel.Click += delegate { DialogResult = DialogResult.Cancel; Close(); };
            Controls.Add(_btnCancel);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Escape)
            {
                DialogResult = DialogResult.Cancel;
                Close();
                return;
            }
            if (e.Modifiers == Keys.None)
            {
                int idx = -1;
                if (e.KeyCode >= Keys.D1 && e.KeyCode <= Keys.D9)
                    idx = e.KeyCode - Keys.D1;
                else if (e.KeyCode >= Keys.NumPad1 && e.KeyCode <= Keys.NumPad9)
                    idx = e.KeyCode - Keys.NumPad1;

                if (idx >= 0 && idx < _choiceButtons.Count)
                {
                    _choiceButtons[idx].PerformClick();
                    e.Handled = true;
                }
            }
        }

        protected override void OnLayout(LayoutEventArgs levent)
        {
            base.OnLayout(levent);
            float s = DeviceDpi / 96f;
            int w = ClientSize.Width;
            int h = ClientSize.Height;
            if (w < 200 || h < 160)
                return;

            int pad = (int)Math.Round(Pad96 * s);
            int gap = (int)Math.Round(Gap96 * s);
            int headerH = (int)Math.Round(HeaderH96 * s);
            _header.SetBounds(0, 0, w, headerH);
            _lblTitle.SetBounds(pad, (int)Math.Round(6 * s), w - pad * 2, (int)Math.Round(26 * s));
            _lblSubtitle.SetBounds(pad, (int)Math.Round(32 * s), w - pad * 2, (int)Math.Round(20 * s));

            int cancelH = (int)Math.Round(CancelH96 * s);
            int cancelW = Math.Min(w - pad * 2, (int)Math.Round(160 * s));
            _btnCancel.SetBounds((w - cancelW) / 2, h - pad - cancelH, cancelW, cancelH);

            int n = _choiceButtons.Count;
            if (n == 0)
                return;

            int areaTop = headerH + pad;
            int areaH = Math.Max(48, _btnCancel.Top - areaTop - pad);
            int rows = (n + _cols - 1) / _cols;
            int maxBtnW = Math.Max(80, (w - pad * 2 - Math.Max(0, _cols - 1) * gap) / _cols);
            int btnW = Math.Min((int)Math.Round(_btnW96 * s), maxBtnW);
            int minBtnH = (int)Math.Round(44 * s);
            int prefBtnH = (int)Math.Round(BtnH96 * s);
            int maxBtnH = Math.Max(minBtnH, (areaH - Math.Max(0, rows - 1) * gap) / rows);
            int btnH = Math.Min(prefBtnH, maxBtnH);

            int totalH = rows * btnH + Math.Max(0, rows - 1) * gap;
            int startY = areaTop + Math.Max(0, (areaH - totalH) / 2);

            for (int r = 0; r < rows; r++)
            {
                int rowStart = r * _cols;
                int rowCount = Math.Min(_cols, n - rowStart);
                int rowW = rowCount * btnW + Math.Max(0, rowCount - 1) * gap;
                int startX = Math.Max(pad, (w - rowW) / 2);
                int y = startY + r * (btnH + gap);
                for (int c = 0; c < rowCount; c++)
                    _choiceButtons[rowStart + c].SetBounds(startX + c * (btnW + gap), y, btnW, btnH);
            }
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
                _labelFont.Dispose();
                _priceFont.Dispose();
                _cancelFont.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
