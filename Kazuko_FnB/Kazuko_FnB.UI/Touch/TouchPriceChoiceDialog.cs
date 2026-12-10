using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Theme;

namespace Kazuko_FnB.UI.Touch
{
    /// <summary>
    /// Hộp chọn mức giá bán bản cảm ứng khi khu vực đặt HIENTHILUACHON ('0') và bật giá 2/3/4
    /// (thay thế ServicePriceChoiceDialog của desktop trên màn cảm ứng).
    /// </summary>
    internal sealed class TouchPriceChoiceDialog : BaseForm
    {
        internal static Func<ServiceMenuItem, decimal?> PromptOverrideForTest { get; set; }

        private readonly Panel _header = new Panel();
        private readonly Label _lblTitle = new Label();
        private readonly Label _lblSubtitle = new Label();
        private readonly List<TouchButton> _choiceButtons = new List<TouchButton>();
        private readonly TouchButton _btnCancel = new TouchButton { Text = "Hủy bỏ" };

        private readonly Font _titleFont;
        private readonly Font _subFont;
        private readonly Font _btnFont;

        public decimal SelectedPrice { get; private set; }
        internal List<TouchButton> ChoiceButtonsForTest { get { return _choiceButtons; } }
        internal TouchButton CancelButtonForTest { get { return _btnCancel; } }

        public TouchPriceChoiceDialog(ServiceMenuItem item)
        {
            Text = "CHỌN LOẠI GIÁ";
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterParent;
            DoubleBuffered = true;
            KeyPreview = true;
            BackColor = TouchPalette.DialogBackground;

            _titleFont = TouchPalette.CreateHeadingFont(3f, FontStyle.Bold);
            _subFont = TouchPalette.CreateBodyFont(0.5f, FontStyle.Regular);
            _btnFont = TouchPalette.CreateHeadingFont(2f, FontStyle.Bold);

            List<ServicePriceOption> choices = ServiceOrderItemRules.BuildPriceChoices(item);
            float s = DeviceDpi / 96f;
            int calcH = 148 + Math.Max(1, choices.Count) * 66;
            Size = new Size((int)(460 * s), (int)(Math.Min(540, calcH) * s));

            BuildControls(item != null ? (item.Name ?? "") : "", choices);
        }

        public static decimal? Ask(IWin32Window owner, ServiceMenuItem item, bool suppressPopup = false)
        {
            if (PromptOverrideForTest != null)
                return PromptOverrideForTest(item);
            if (suppressPopup || item == null)
                return null;
            using (var dlg = new TouchPriceChoiceDialog(item))
            {
                return dlg.ShowDialog(owner) == DialogResult.OK ? (decimal?)dlg.SelectedPrice : null;
            }
        }

        private void BuildControls(string itemName, List<ServicePriceOption> choices)
        {
            _header.BackColor = TouchPalette.DialogHeaderBackground;
            _lblTitle.Text = "CHỌN LOẠI GIÁ";
            _lblTitle.Font = _titleFont;
            _lblTitle.ForeColor = TouchPalette.TextLight;
            _lblTitle.BackColor = TouchPalette.DialogHeaderBackground;
            _lblTitle.TextAlign = ContentAlignment.MiddleLeft;

            _lblSubtitle.Text = itemName;
            _lblSubtitle.Font = _subFont;
            _lblSubtitle.ForeColor = TouchPalette.TextLight;
            _lblSubtitle.BackColor = TouchPalette.DialogHeaderBackground;
            _lblSubtitle.TextAlign = ContentAlignment.MiddleLeft;
            _lblSubtitle.AutoEllipsis = true;
            _header.Controls.Add(_lblTitle);
            _header.Controls.Add(_lblSubtitle);
            Controls.Add(_header);

            for (int i = 0; i < choices.Count; i++)
            {
                ServicePriceOption opt = choices[i];
                decimal capturedPrice = opt.Price;
                var btn = new TouchButton
                {
                    Text = opt.Label + "  —  " + NumberInput.FormatForDisplay(opt.Price, 0, true),
                    Font = _btnFont,
                    FillColor = TouchPalette.PriceChoiceBack,
                    ForeColor = TouchPalette.TextLight,
                    BorderColor = TouchPalette.ButtonLightBorder,
                    Tag = capturedPrice
                };
                btn.Click += delegate
                {
                    SelectedPrice = capturedPrice;
                    DialogResult = DialogResult.OK;
                    Close();
                };
                _choiceButtons.Add(btn);
                Controls.Add(btn);
            }

            _btnCancel.Font = _btnFont;
            _btnCancel.FillColor = TouchPalette.DangerButtonBack;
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

            int pad = (int)(12 * s);
            int gap = (int)(8 * s);
            int headerH = (int)(58 * s);
            _header.SetBounds(0, 0, w, headerH);
            _lblTitle.SetBounds(pad, (int)(6 * s), w - pad * 2, (int)(26 * s));
            _lblSubtitle.SetBounds(pad, (int)(32 * s), w - pad * 2, (int)(22 * s));

            int cw = w - pad * 2;
            int cancelH = (int)(50 * s);
            _btnCancel.SetBounds(pad, h - pad - cancelH, cw, cancelH);

            int listY = headerH + pad;
            int listH = Math.Max(48, _btnCancel.Top - listY - pad);
            if (_choiceButtons.Count > 0)
            {
                int bh = Math.Min((int)(56 * s), Math.Max(36, (listH - gap * (_choiceButtons.Count - 1)) / _choiceButtons.Count));
                for (int i = 0; i < _choiceButtons.Count; i++)
                    _choiceButtons[i].SetBounds(pad, listY + i * (bh + gap), cw, bh);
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
                _btnFont.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
