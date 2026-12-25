using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Services.MilkTea;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Dialogs;
using Kazuko_FnB.UI.MilkTea;

namespace Kazuko_FnB.UI.Touch
{
    /// <summary>
    /// Hộp chọn ly trà sữa bản POS cảm ứng (theo mẫu <see cref="TouchLineNoteDialog"/>, <see cref="TouchNumpadDialog"/>;
    /// dùng <see cref="TouchButton"/>, <see cref="TouchPalette"/>; mọi nút cao tối thiểu 48 px ở 100% nhân theo DPI).
    /// Dùng chung <see cref="MilkTeaCupEditor"/> với bản Desktop. Phần xếp bố cục nằm ở TouchMilkTeaCupDialog.Layout.cs.
    /// </summary>
    internal sealed partial class TouchMilkTeaCupDialog : BaseForm, IScreenPreview
    {
        internal static Func<MilkTeaCupEditor, MilkTeaCupChoice> PromptOverrideForTest { get; set; }

        private readonly MilkTeaCupEditor _editor;
        private readonly bool _canViewPrice;
        private readonly bool _built;

        private readonly Panel _header = new Panel();
        private readonly Label _lblTitle = new Label();

        private readonly TouchGroupPanel _pnlSize = new TouchGroupPanel("Size");
        private readonly TouchGroupPanel _pnlSugar = new TouchGroupPanel("Đường");
        private readonly TouchGroupPanel _pnlIce = new TouchGroupPanel("Đá");
        private readonly Panel _pnlToppingsHost = new Panel();
        private readonly Label _lblToppingsCap = new Label { Text = "Topping" };
        private readonly TouchScrollPanel _toppingsScroll = new TouchScrollPanel { AutoScroll = true };

        private readonly Panel _bottomBar = new Panel();
        private readonly TouchButton _btnNote = new TouchButton();
        private readonly TouchButton _btnQtyMinus = new TouchButton { Text = "−" };
        private readonly TouchButton _btnQtyValue = new TouchButton();
        private readonly TouchButton _btnQtyPlus = new TouchButton { Text = "+" };
        private readonly Label _lblUnitPrice = new Label();
        private readonly Label _lblError = new Label();
        private readonly TouchButton _btnClose = new TouchButton { Text = "Đóng" };
        private readonly TouchButton _btnConfirm = new TouchButton();

        private readonly List<TouchButton> _sizeButtonList = new List<TouchButton>();
        private readonly List<TouchButton> _sugarButtonList = new List<TouchButton>();
        private readonly List<TouchButton> _iceButtonList = new List<TouchButton>();
        private readonly Dictionary<string, TouchButton> _sizeButtons = new Dictionary<string, TouchButton>(StringComparer.Ordinal);
        private readonly Dictionary<string, TouchButton> _sugarButtons = new Dictionary<string, TouchButton>(StringComparer.Ordinal);
        private readonly Dictionary<string, TouchButton> _iceButtons = new Dictionary<string, TouchButton>(StringComparer.Ordinal);
        private readonly List<TouchToppingRow> _toppingRows = new List<TouchToppingRow>();

        private readonly Font _titleFont;
        private readonly Font _capFont;
        private readonly Font _btnFont;
        private readonly Font _smallBtnFont;
        private readonly Font _priceFont;

        public MilkTeaCupChoice ResultChoice { get; private set; }
        internal bool SuppressPopup { get; set; }

        internal MilkTeaCupEditor EditorForTest { get { return _editor; } }
        internal TouchButton ConfirmButtonForTest { get { return _btnConfirm; } }
        internal TouchButton CloseButtonForTest { get { return _btnClose; } }
        internal TouchButton NoteButtonForTest { get { return _btnNote; } }
        internal TouchButton QtyButtonForTest { get { return _btnQtyValue; } }
        internal Label UnitPriceLabelForTest { get { return _lblUnitPrice; } }
        internal bool IsSizeGroupHighlightedForTest { get { return _pnlSize.HighlightError; } }
        internal bool IsSugarGroupHighlightedForTest { get { return _pnlSugar.HighlightError; } }
        internal bool IsIceGroupHighlightedForTest { get { return _pnlIce.HighlightError; } }

        internal TouchButton FindSizeButtonForTest(string sizeProductId)
        {
            TouchButton b;
            return sizeProductId != null && _sizeButtons.TryGetValue(sizeProductId, out b) ? b : null;
        }

        internal TouchButton FindSugarButtonForTest(string optionId)
        {
            TouchButton b;
            return optionId != null && _sugarButtons.TryGetValue(optionId, out b) ? b : null;
        }

        internal TouchButton FindIceButtonForTest(string optionId)
        {
            TouchButton b;
            return optionId != null && _iceButtons.TryGetValue(optionId, out b) ? b : null;
        }

        internal TouchButton FindToppingPlusButtonForTest(string toppingProductId)
        {
            TouchToppingRow r = FindToppingRow(toppingProductId);
            return r != null ? r.PlusButton : null;
        }

        internal TouchButton FindToppingMinusButtonForTest(string toppingProductId)
        {
            TouchToppingRow r = FindToppingRow(toppingProductId);
            return r != null ? r.MinusButton : null;
        }

        internal TouchButton FindToppingNameButtonForTest(string toppingProductId)
        {
            TouchToppingRow r = FindToppingRow(toppingProductId);
            return r != null ? r.NameButton : null;
        }

        internal List<TouchButton> CollectVisibleButtonsForTest()
        {
            var result = new List<TouchButton>();
            CollectButtonsRecursive(this, result);
            return result;
        }

        private static void CollectButtonsRecursive(Control parent, List<TouchButton> list)
        {
            foreach (Control c in parent.Controls)
            {
                if (!c.Visible)
                    continue;
                var tb = c as TouchButton;
                if (tb != null)
                    list.Add(tb);
                if (c.Controls.Count > 0)
                    CollectButtonsRecursive(c, list);
            }
        }

        public TouchMilkTeaCupDialog(MilkTeaCupEditor editor, bool canViewPrice = true)
        {
            if (editor == null)
                throw new ArgumentNullException("editor");
            _editor = editor;
            _canViewPrice = canViewPrice;

            string title = editor.Product != null && !string.IsNullOrWhiteSpace(editor.Product.Name)
                ? editor.Product.Name.Trim().ToUpper()
                : "CHỌN LY TRÀ SỮA";

            Text = title;
            FormBorderStyle = FormBorderStyle.None;
            WindowState = FormWindowState.Maximized;
            StartPosition = FormStartPosition.Manual;
            DoubleBuffered = true;
            KeyPreview = true;
            BackColor = TouchPalette.OrderBackground;

            _titleFont = TouchPalette.CreateHeadingFont(2.5f, FontStyle.Bold);
            _capFont = TouchPalette.CreateHeadingFont(0.5f, FontStyle.Bold);
            _btnFont = TouchPalette.CreateHeadingFont(1f, FontStyle.Bold);
            _smallBtnFont = TouchPalette.CreateHeadingFont(0f, FontStyle.Bold);
            _priceFont = TouchPalette.CreateHeadingFont(2f, FontStyle.Bold);

            BuildControls(title);
            SyncFromEditor();
            _built = true;
            PerformLayout();
        }

        public static MilkTeaCupChoice Ask(
            IWin32Window owner,
            MilkTeaCatalogSnapshot catalog,
            MilkTeaProduct product,
            string preselectedSizeProductId = null,
            MilkTeaCupChoice existingChoice = null,
            string areaPriceLevelId = "1",
            decimal initialCupCount = 1m,
            bool suppressPopup = false,
            bool canViewPrice = true)
        {
            var editor = new MilkTeaCupEditor(
                catalog, product, preselectedSizeProductId, existingChoice, areaPriceLevelId, initialCupCount);
            if (PromptOverrideForTest != null)
                return PromptOverrideForTest(editor);
            if (suppressPopup)
                return null;
            using (var dlg = new TouchMilkTeaCupDialog(editor, canViewPrice))
            {
                return dlg.ShowDialog(owner) == DialogResult.OK ? dlg.ResultChoice : null;
            }
        }

        public static TouchMilkTeaCupDialog CreateForPreview(UserSession session)
        {
            MilkTeaCatalogSnapshot catalog = MilkTeaPreviewSample.LoadOrSample(session);
            MilkTeaProduct prod = catalog.Products[0];
            var editor = new MilkTeaCupEditor(catalog, prod, null, null, "1", 1m);
            MilkTeaCupChoice sampleChoice = MilkTeaPreviewSample.CreatePreviewSelection(catalog, prod);
            if (sampleChoice != null)
            {
                if (sampleChoice.Size != null)
                    editor.SelectSize(sampleChoice.Size.ProductId);
                if (sampleChoice.SugarOption != null)
                    editor.SelectSugar(sampleChoice.SugarOption.Id);
                if (sampleChoice.IceOption != null)
                    editor.SelectIce(sampleChoice.IceOption.Id);
                for (int i = 0; i < sampleChoice.Toppings.Count; i++)
                    editor.SetToppingQuantity(sampleChoice.Toppings[i].Topping.ProductId, sampleChoice.Toppings[i].Quantity);
                editor.CustomerNote = sampleChoice.CustomerNote;
            }
            var dlg = new TouchMilkTeaCupDialog(editor);
            dlg.SuppressPopup = true;
            dlg.WindowState = FormWindowState.Normal;
            dlg.Size = new Size(1366, 768);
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

        private void BuildControls(string title)
        {
            _header.BackColor = TouchPalette.DialogBannerBack;
            _lblTitle.Text = title;
            _lblTitle.Font = _titleFont;
            _lblTitle.ForeColor = TouchPalette.TextLight;
            _lblTitle.BackColor = TouchPalette.DialogBannerBack;
            _lblTitle.TextAlign = ContentAlignment.MiddleCenter;
            _lblTitle.AutoEllipsis = true;
            _header.Controls.Add(_lblTitle);

            BuildSizeButtons();
            BuildOptionButtons(_editor.SugarOptions, _pnlSugar, _sugarButtonList, _sugarButtons, true);
            _pnlSugar.Visible = _editor.UsesSugar;
            BuildOptionButtons(_editor.IceOptions, _pnlIce, _iceButtonList, _iceButtons, false);
            _pnlIce.Visible = _editor.UsesIce;
            BuildToppingsSection();
            BuildBottomControls();

            Controls.AddRange(new Control[]
            {
                _header, _pnlSize, _pnlSugar, _pnlIce, _pnlToppingsHost, _bottomBar
            });
        }

        private void BuildSizeButtons()
        {
            _pnlSize.CaptionFont = _capFont;
            for (int i = 0; i < _editor.Sizes.Count; i++)
            {
                MilkTeaSize sz = _editor.Sizes[i];
                string badge = _editor.GetSizeStatusBadge(sz);
                string text = badge != null
                    ? sz.SizeName + " (" + badge + ")"
                    : (_canViewPrice ? sz.SizeName + "  " + NumberInput.FormatForDisplay(sz.Price, 0, true) : sz.SizeName);
                var btn = new TouchButton
                {
                    Text = text,
                    Font = _btnFont,
                    Enabled = badge == null,
                    MultiLine = false
                };
                string pid = sz.ProductId;
                btn.Click += delegate
                {
                    if (_editor.SelectSize(pid))
                        SyncFromEditor();
                };
                _sizeButtons[pid] = btn;
                _sizeButtonList.Add(btn);
                _pnlSize.Controls.Add(btn);
            }
        }

        private void BuildOptionButtons(
            IList<MilkTeaOption> options,
            TouchGroupPanel host,
            List<TouchButton> btnList,
            Dictionary<string, TouchButton> map,
            bool isSugar)
        {
            host.CaptionFont = _capFont;
            for (int i = 0; i < options.Count; i++)
            {
                MilkTeaOption opt = options[i];
                var btn = new TouchButton
                {
                    Text = opt.Name ?? "",
                    Font = _btnFont,
                    MultiLine = false
                };
                string optId = opt.Id;
                btn.Click += delegate
                {
                    bool changed = isSugar ? _editor.SelectSugar(optId) : _editor.SelectIce(optId);
                    if (changed)
                        SyncFromEditor();
                };
                map[optId] = btn;
                btnList.Add(btn);
                host.Controls.Add(btn);
            }
        }

        private void PromptNote()
        {
            string title = "GHI CHÚ LY";
            string prompt = _editor.Product != null ? (_editor.Product.Name ?? "") : "";
            string entered = TouchTextPromptDialog.Ask(this, title, prompt, _editor.CustomerNote ?? "", false, SuppressPopup);
            if (entered == null)
                return;
            _editor.CustomerNote = entered;
            SyncFromEditor();
        }

        private void PromptCupCount()
        {
            decimal? entered = TouchNumpadDialog.Ask(this, new TouchNumpadRequest
            {
                Title = "NHẬP SỐ LY",
                Subtitle = _editor.Product != null ? (_editor.Product.Name ?? "") : "",
                InitialValue = _editor.CupCount,
                MinValue = 0.01m,
                MaxValue = 99999m,
                AllowDecimal = true,
                DecimalPlaces = 2
            }, SuppressPopup);
            if (entered.HasValue && _editor.SetCupCount(entered.Value))
                SyncFromEditor();
        }

        private void SyncFromEditor()
        {
            _pnlSize.HighlightError = _editor.IsMissingRequired(MilkTeaRequiredGroup.Size);
            _pnlSugar.HighlightError = _editor.IsMissingRequired(MilkTeaRequiredGroup.Sugar);
            _pnlIce.HighlightError = _editor.IsMissingRequired(MilkTeaRequiredGroup.Ice);

            string selSizeId = _editor.SelectedSize != null ? _editor.SelectedSize.ProductId : null;
            foreach (KeyValuePair<string, TouchButton> kv in _sizeButtons)
                StyleOptionButton(kv.Value, string.Equals(kv.Key, selSizeId, StringComparison.Ordinal));

            string selSugarId = _editor.SelectedSugar != null ? _editor.SelectedSugar.Id : null;
            foreach (KeyValuePair<string, TouchButton> kv in _sugarButtons)
                StyleOptionButton(kv.Value, string.Equals(kv.Key, selSugarId, StringComparison.Ordinal));

            string selIceId = _editor.SelectedIce != null ? _editor.SelectedIce.Id : null;
            foreach (KeyValuePair<string, TouchButton> kv in _iceButtons)
                StyleOptionButton(kv.Value, string.Equals(kv.Key, selIceId, StringComparison.Ordinal));

            for (int i = 0; i < _toppingRows.Count; i++)
            {
                TouchToppingRow r = _toppingRows[i];
                string pid = r.Topping.ProductId;
                int qty = _editor.GetToppingQuantity(pid);
                r.QtyLabel.Text = qty.ToString();
                r.MinusButton.Enabled = _editor.CanDecreaseTopping(pid);
                r.PlusButton.Enabled = _editor.CanIncreaseTopping(pid);
                r.NameButton.IsSelected = qty > 0 && r.NameButton.Enabled;
                r.NameButton.FillColor = qty > 0 ? TouchPalette.PrimaryButtonBack : TouchPalette.NumpadKeyBack;
                r.NameButton.Invalidate();
            }

            string note = (_editor.CustomerNote ?? "").Trim();
            _btnNote.Text = note.Length > 0 ? "Ghi chú: " + note : "Ghi chú (chạm để nhập)";
            _btnQtyValue.Text = "Số ly: " + NumberInput.FormatForDisplay(_editor.CupCount, 2, true);
            _btnQtyMinus.Enabled = _editor.CupCount > 1m;
            _lblUnitPrice.Visible = _canViewPrice;
            _lblUnitPrice.Text = _canViewPrice
                ? "Một ly: " + NumberInput.FormatForDisplay(_editor.UnitPrice, 0, true)
                : "";

            _btnConfirm.Text = _editor.IsEditMode
                ? "Lưu"
                : (_canViewPrice
                    ? "Thêm vào đơn " + NumberInput.FormatForDisplay(_editor.LineTotal, 0, true)
                    : "Thêm vào đơn");
            _btnConfirm.Enabled = _editor.CanSubmit;

            bool showErr = !_editor.CanSubmit && !string.IsNullOrEmpty(_editor.ValidationError);
            _lblError.Visible = showErr;
            _lblError.Text = showErr ? _editor.ValidationError : "";
        }

        private static void StyleOptionButton(TouchButton btn, bool selected)
        {
            btn.IsSelected = selected;
            btn.FillColor = selected && btn.Enabled ? TouchPalette.SuccessButtonBack : TouchPalette.NumpadKeyBack;
            btn.ForeColor = TouchPalette.TextLight;
            btn.SelectedBorderColor = !btn.Enabled && selected ? TouchPalette.TotalHighlightFore : TouchPalette.SelectedAreaBorder;
            btn.Invalidate();
        }

        private void ConfirmAndClose()
        {
            if (!_editor.CanSubmit)
                return;
            ResultChoice = _editor.BuildChoice();
            DialogResult = DialogResult.OK;
            Close();
        }

        private TouchToppingRow FindToppingRow(string toppingProductId)
        {
            if (string.IsNullOrEmpty(toppingProductId))
                return null;
            for (int i = 0; i < _toppingRows.Count; i++)
            {
                if (string.Equals(_toppingRows[i].Topping.ProductId, toppingProductId, StringComparison.Ordinal))
                    return _toppingRows[i];
            }
            return null;
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Escape)
            {
                e.Handled = true;
                DialogResult = DialogResult.Cancel;
                Close();
            }
            else if (e.KeyCode == Keys.Enter && _btnConfirm.Enabled)
            {
                e.Handled = true;
                ConfirmAndClose();
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _titleFont.Dispose();
                _capFont.Dispose();
                _btnFont.Dispose();
                _smallBtnFont.Dispose();
                _priceFont.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
