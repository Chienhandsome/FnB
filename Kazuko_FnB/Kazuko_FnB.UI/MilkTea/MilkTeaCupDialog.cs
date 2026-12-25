using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Services.MilkTea;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Controls;
using Kazuko_FnB.UI.Dialogs;

namespace Kazuko_FnB.UI.MilkTea
{
    /// <summary>
    /// Hộp chọn ly trà sữa bản Desktop (kế thừa <see cref="ThemedDialog"/>, docs/specs/kivaro-tra-sua/giao-dien.md §1).
    /// Dùng chung trạng thái và luật tính giá/kiểm lựa chọn từ <see cref="MilkTeaCupEditor"/>.
    /// Enter là Thêm/Lưu, Esc là Đóng; nhiều topping chỉ cuộn riêng vùng topping, hàng nút dưới luôn thấy.
    /// Phần dựng vùng topping đặt ở MilkTeaCupDialog.Toppings.cs.
    /// </summary>
    internal sealed partial class MilkTeaCupDialog : ThemedDialog, IScreenPreview
    {
        internal static Func<MilkTeaCupEditor, MilkTeaCupChoice> PromptOverrideForTest { get; set; }

        private readonly MilkTeaCupEditor _editor;
        private readonly bool _canViewPrice;
        private readonly Font _bodyFont;
        private readonly Font _boldFont;
        private readonly Font _smallFont;
        private readonly Font _priceFont;

        private readonly GroupFramePanel _pnlSize = new GroupFramePanel();
        private readonly GroupFramePanel _pnlSugar = new GroupFramePanel();
        private readonly GroupFramePanel _pnlIce = new GroupFramePanel();
        private readonly Panel _pnlToppings = new Panel { Dock = DockStyle.Fill };
        private readonly NoAutoJumpPanel _toppingsScroll = new NoAutoJumpPanel { Dock = DockStyle.Fill, AutoScroll = true };
        private readonly Panel _pnlNote = new Panel { Dock = DockStyle.Bottom };
        private readonly Panel _pnlQty = new Panel { Dock = DockStyle.Bottom };
        private readonly Label _lblError = new Label
        {
            Dock = DockStyle.Bottom,
            AutoSize = false,
            UseMnemonic = false,
            TextAlign = ContentAlignment.MiddleLeft,
            Visible = false
        };

        private readonly Dictionary<string, FlatButton> _sizeButtons = new Dictionary<string, FlatButton>(StringComparer.Ordinal);
        private readonly Dictionary<string, FlatButton> _sugarButtons = new Dictionary<string, FlatButton>(StringComparer.Ordinal);
        private readonly Dictionary<string, FlatButton> _iceButtons = new Dictionary<string, FlatButton>(StringComparer.Ordinal);
        private readonly List<ToppingRowControls> _toppingRows = new List<ToppingRowControls>();

        private readonly InputBox _txtNote = new InputBox { Placeholder = "Ghi chú thêm cho ly..." };
        private readonly FlatButton _btnQtyMinus = new FlatButton { Text = "−" };
        private readonly NumberBox _numQty = new NumberBox { Minimum = 0.01m, Maximum = 99999m, DecimalPlaces = 2, Value = 1m };
        private readonly FlatButton _btnQtyPlus = new FlatButton { Text = "+" };
        private readonly Label _lblUnitPrice = new Label { AutoSize = false, TextAlign = ContentAlignment.MiddleRight, UseMnemonic = false };

        private FlatButton _btnConfirm;
        private FlatButton _btnClose;
        private bool _syncingUi;

        public MilkTeaCupChoice ResultChoice { get; private set; }

        internal MilkTeaCupEditor EditorForTest { get { return _editor; } }
        internal FlatButton ConfirmButtonForTest { get { return _btnConfirm; } }
        internal FlatButton CloseButtonForTest { get { return _btnClose; } }
        internal Label UnitPriceLabelForTest { get { return _lblUnitPrice; } }
        internal InputBox NoteBoxForTest { get { return _txtNote; } }
        internal NumberBox QtyBoxForTest { get { return _numQty; } }
        internal Panel ToppingsScrollPanelForTest { get { return _toppingsScroll; } }
        internal bool IsSizeGroupHighlightedForTest { get { return _pnlSize.HighlightError; } }
        internal bool IsSugarGroupHighlightedForTest { get { return _pnlSugar.HighlightError; } }
        internal bool IsIceGroupHighlightedForTest { get { return _pnlIce.HighlightError; } }

        internal FlatButton FindSizeButtonForTest(string sizeProductId)
        {
            FlatButton b;
            return sizeProductId != null && _sizeButtons.TryGetValue(sizeProductId, out b) ? b : null;
        }

        internal FlatButton FindSugarButtonForTest(string optionId)
        {
            FlatButton b;
            return optionId != null && _sugarButtons.TryGetValue(optionId, out b) ? b : null;
        }

        internal FlatButton FindIceButtonForTest(string optionId)
        {
            FlatButton b;
            return optionId != null && _iceButtons.TryGetValue(optionId, out b) ? b : null;
        }

        public MilkTeaCupDialog(MilkTeaCupEditor editor, bool canViewPrice = true)
            : base(editor != null && editor.Product != null ? editor.Product.Name : "CHỌN LY TRÀ SỮA", "", 640, 520)
        {
            if (editor == null)
                throw new ArgumentNullException("editor");
            _editor = editor;
            _canViewPrice = canViewPrice;
            EnterMovesToNextField = false;

            _bodyFont = AppFonts.Body(ThemeManager.BodyFontSize);
            _boldFont = AppFonts.Bold(ThemeManager.BodyFontSize);
            _smallFont = AppFonts.Body(ThemeManager.SmallFontSize);
            _priceFont = AppFonts.Bold(ThemeManager.BodyFontSize + 2f);

            // Nút đầu tiên thêm vào nằm ngoài cùng bên phải (FlowDirection.RightToLeft).
            _btnConfirm = AddButton(BuildConfirmText(), "primary", delegate { ConfirmAndClose(); });
            _btnClose = AddButton("Đóng", null, delegate { DialogResult = DialogResult.Cancel; Close(); });
            AcceptButton = _btnConfirm;
            CancelButton = _btnClose;

            BuildLayout();
            SyncFromEditor();
            ApplyDialogTheme();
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
            using (var dlg = new MilkTeaCupDialog(editor, canViewPrice))
            {
                return dlg.ShowDialog(owner) == DialogResult.OK ? dlg.ResultChoice : null;
            }
        }

        private void BuildLayout()
        {
            float s = Dpi;
            int labelW = (int)Math.Round(76 * s);

            BuildChoiceGroup(_pnlSize, "Size", labelW, s, BuildSizeButtons(s));
            BuildChoiceGroup(_pnlSugar, "Đường", labelW, s, BuildOptionButtons(_editor.SugarOptions, _sugarButtons, true, s));
            _pnlSugar.Visible = _editor.UsesSugar;
            BuildChoiceGroup(_pnlIce, "Đá", labelW, s, BuildOptionButtons(_editor.IceOptions, _iceButtons, false, s));
            _pnlIce.Visible = _editor.UsesIce;

            BuildToppingSection(labelW, s);
            BuildNoteRow(labelW, s);
            BuildQtyRow(labelW, s);

            _lblError.Height = (int)Math.Round(22 * s);
            _lblError.Font = _smallFont;

            // Thứ tự dock: Fill trước cùng BringToFront, Top từ dưới lên trên, Bottom từ trên xuống dưới.
            Body.Controls.Add(_pnlToppings);
            Body.Controls.Add(_pnlIce);
            Body.Controls.Add(_pnlSugar);
            Body.Controls.Add(_pnlSize);
            Body.Controls.Add(_pnlNote);
            Body.Controls.Add(_pnlQty);
            Body.Controls.Add(_lblError);
            _pnlToppings.BringToFront();
        }

        private List<Control> BuildSizeButtons(float s)
        {
            var list = new List<Control>(_editor.Sizes.Count);
            int btnH = (int)Math.Round(34 * s);
            for (int i = 0; i < _editor.Sizes.Count; i++)
            {
                MilkTeaSize sz = _editor.Sizes[i];
                string badge = _editor.GetSizeStatusBadge(sz);
                string text = badge != null
                    ? sz.SizeName + " (" + badge + ")"
                    : (_canViewPrice ? sz.SizeName + "  " + NumberInput.FormatForDisplay(sz.Price, 0, true) : sz.SizeName);
                int w = Math.Max((int)Math.Round(96 * s), TextRenderer.MeasureText(text, _boldFont).Width + (int)Math.Round(24 * s));
                var btn = new FlatButton
                {
                    Text = text,
                    Font = _boldFont,
                    Size = new Size(w, btnH),
                    Margin = new Padding(0, 0, (int)Math.Round(6 * s), (int)Math.Round(4 * s)),
                    Radius = (int)Math.Round(6 * s),
                    Enabled = badge == null
                };
                string pid = sz.ProductId;
                btn.Click += delegate
                {
                    if (_editor.SelectSize(pid))
                        SyncFromEditor();
                };
                _sizeButtons[pid] = btn;
                list.Add(btn);
            }
            return list;
        }

        private List<Control> BuildOptionButtons(
            IList<MilkTeaOption> options,
            Dictionary<string, FlatButton> map,
            bool isSugar,
            float s)
        {
            var list = new List<Control>(options.Count);
            int btnH = (int)Math.Round(32 * s);
            for (int i = 0; i < options.Count; i++)
            {
                MilkTeaOption opt = options[i];
                string text = opt.Name ?? "";
                int w = Math.Max((int)Math.Round(64 * s), TextRenderer.MeasureText(text, _bodyFont).Width + (int)Math.Round(20 * s));
                var btn = new FlatButton
                {
                    Text = text,
                    Font = _bodyFont,
                    Size = new Size(w, btnH),
                    Margin = new Padding(0, 0, (int)Math.Round(6 * s), (int)Math.Round(4 * s)),
                    Radius = (int)Math.Round(6 * s)
                };
                string optId = opt.Id;
                btn.Click += delegate
                {
                    bool changed = isSugar ? _editor.SelectSugar(optId) : _editor.SelectIce(optId);
                    if (changed)
                        SyncFromEditor();
                };
                map[optId] = btn;
                list.Add(btn);
            }
            return list;
        }

        private void BuildChoiceGroup(GroupFramePanel host, string caption, int labelW, float s, List<Control> buttons)
        {
            host.Dock = DockStyle.Top;
            host.Padding = new Padding((int)Math.Round(6 * s), (int)Math.Round(5 * s), (int)Math.Round(6 * s), (int)Math.Round(4 * s));
            host.Margin = new Padding(0, 0, 0, (int)Math.Round(4 * s));

            var lbl = new Label
            {
                Text = caption,
                Dock = DockStyle.Left,
                Width = labelW,
                Font = _boldFont,
                TextAlign = ContentAlignment.MiddleLeft,
                UseMnemonic = false
            };

            var flow = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = true,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Margin = new Padding(0),
                Padding = new Padding(0)
            };
            for (int i = 0; i < buttons.Count; i++)
                flow.Controls.Add(buttons[i]);

            host.Controls.Add(flow);
            host.Controls.Add(lbl);
            flow.BringToFront();

            int availW = (int)Math.Round((640 - 44) * s) - labelW;
            int rows = EstimateWrapRows(buttons, Math.Max(160, availW));
            int rowH = buttons.Count > 0 ? buttons[0].Height + (int)Math.Round(5 * s) : (int)Math.Round(34 * s);
            host.Height = rows * rowH + host.Padding.Vertical + (int)Math.Round(4 * s);
        }

        private void BuildNoteRow(int labelW, float s)
        {
            _pnlNote.Height = (int)Math.Round(40 * s);
            _pnlNote.Padding = new Padding(0, (int)Math.Round(4 * s), 0, (int)Math.Round(4 * s));
            var lbl = new Label
            {
                Text = "Ghi chú",
                Dock = DockStyle.Left,
                Width = labelW + (int)Math.Round(6 * s),
                Font = _boldFont,
                TextAlign = ContentAlignment.MiddleLeft,
                UseMnemonic = false
            };
            _txtNote.Dock = DockStyle.Fill;
            _txtNote.Inner.Font = _bodyFont;
            _txtNote.Inner.MaxLength = MilkTeaConstants.MaxNoteLength;
            _txtNote.TextChanged += delegate
            {
                if (_syncingUi)
                    return;
                _editor.CustomerNote = _txtNote.Text;
                SyncFromEditor();
            };
            _pnlNote.Controls.Add(_txtNote);
            _pnlNote.Controls.Add(lbl);
            _txtNote.BringToFront();
        }

        private void BuildQtyRow(int labelW, float s)
        {
            _pnlQty.Height = (int)Math.Round(42 * s);
            _pnlQty.Padding = new Padding(0, (int)Math.Round(4 * s), 0, (int)Math.Round(2 * s));

            var lblQty = new Label
            {
                Text = "Số ly",
                Dock = DockStyle.Left,
                Width = labelW + (int)Math.Round(6 * s),
                Font = _boldFont,
                TextAlign = ContentAlignment.MiddleLeft,
                UseMnemonic = false
            };

            int btnSize = (int)Math.Round(32 * s);
            var qtyHost = new Panel { Dock = DockStyle.Left, Width = (int)Math.Round(152 * s) };
            _btnQtyMinus.Size = new Size(btnSize, btnSize);
            _btnQtyMinus.Location = new Point(0, (int)Math.Round(1 * s));
            _btnQtyMinus.Font = _boldFont;
            _btnQtyMinus.Radius = (int)Math.Round(6 * s);
            _btnQtyMinus.Click += delegate
            {
                if (_editor.DecrementCupCount())
                    SyncFromEditor();
            };

            _numQty.Font = _boldFont;
            _numQty.TextAlign = HorizontalAlignment.Center;
            _numQty.Location = new Point(btnSize + (int)Math.Round(6 * s), (int)Math.Round(4 * s));
            _numQty.Size = new Size((int)Math.Round(72 * s), btnSize - (int)Math.Round(4 * s));
            _numQty.ValueChanged += delegate
            {
                if (_syncingUi)
                    return;
                if (_editor.SetCupCount(_numQty.Value))
                    SyncFromEditor();
            };

            _btnQtyPlus.Size = new Size(btnSize, btnSize);
            _btnQtyPlus.Location = new Point(_numQty.Right + (int)Math.Round(6 * s), (int)Math.Round(1 * s));
            _btnQtyPlus.Font = _boldFont;
            _btnQtyPlus.Radius = (int)Math.Round(6 * s);
            _btnQtyPlus.Click += delegate
            {
                if (_editor.IncrementCupCount())
                    SyncFromEditor();
            };

            qtyHost.Controls.AddRange(new Control[] { _btnQtyMinus, _numQty, _btnQtyPlus });

            _lblUnitPrice.Dock = DockStyle.Fill;
            _lblUnitPrice.Font = _priceFont;

            _pnlQty.Controls.Add(_lblUnitPrice);
            _pnlQty.Controls.Add(qtyHost);
            _pnlQty.Controls.Add(lblQty);
            _lblUnitPrice.BringToFront();
        }

        private void SyncFromEditor()
        {
            _syncingUi = true;
            try
            {
                _pnlSize.HighlightError = _editor.IsMissingRequired(MilkTeaRequiredGroup.Size);
                _pnlSugar.HighlightError = _editor.IsMissingRequired(MilkTeaRequiredGroup.Sugar);
                _pnlIce.HighlightError = _editor.IsMissingRequired(MilkTeaRequiredGroup.Ice);

                if (_txtNote.Text != _editor.CustomerNote)
                    _txtNote.Text = _editor.CustomerNote;

                decimal safeQty = Math.Max(_numQty.Minimum, Math.Min(_numQty.Maximum, _editor.CupCount));
                if (_numQty.Value != safeQty)
                    _numQty.Value = safeQty;
                _btnQtyMinus.Enabled = _editor.CupCount > 1m;

                _lblUnitPrice.Visible = _canViewPrice;
                _lblUnitPrice.Text = _canViewPrice
                    ? "Một ly  " + NumberInput.FormatForDisplay(_editor.UnitPrice, 0, true)
                    : "";
                _btnConfirm.Text = BuildConfirmText();
                _btnConfirm.Enabled = _editor.CanSubmit;
                UpdateConfirmButtonWidth();

                bool showErr = !_editor.CanSubmit && !string.IsNullOrEmpty(_editor.ValidationError);
                _lblError.Visible = showErr;
                _lblError.Text = showErr ? _editor.ValidationError : "";

                SyncToppingsState();
                ApplyChipStyles(ThemeManager.Current);
            }
            finally
            {
                _syncingUi = false;
            }
        }

        private string BuildConfirmText()
        {
            if (_editor.IsEditMode)
                return "Lưu";
            if (!_canViewPrice)
                return "Thêm vào đơn";
            return "Thêm vào đơn " + NumberInput.FormatForDisplay(_editor.LineTotal, 0, true);
        }

        private void UpdateConfirmButtonWidth()
        {
            if (_btnConfirm == null)
                return;
            float s = Dpi;
            int extra = _btnConfirm.Icon != null ? 52 : 32;
            int minW = _editor.IsEditMode ? 110 : 185;
            int needed = TextRenderer.MeasureText(_btnConfirm.Text ?? "", _btnConfirm.Font).Width + (int)Math.Round(extra * s);
            int target = Math.Max((int)Math.Round(minW * s), needed);
            if (_btnConfirm.Width != target)
                _btnConfirm.Width = target;
        }

        private void ConfirmAndClose()
        {
            if (!_editor.CanSubmit)
                return;
            ResultChoice = _editor.BuildChoice();
            DialogResult = DialogResult.OK;
            Close();
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == Keys.Escape)
            {
                DialogResult = DialogResult.Cancel;
                Close();
                return true;
            }
            if (keyData == Keys.Enter)
            {
                if (_numQty.Focused)
                    _editor.SetCupCount(_numQty.Value);
                SyncFromEditor();
                if (_btnConfirm.Enabled)
                    ConfirmAndClose();
                return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        protected override void ApplyDialogTheme()
        {
            base.ApplyDialogTheme();
            ThemeTokens t = ThemeManager.Current;
            _lblUnitPrice.ForeColor = t.Primary;
            _lblError.ForeColor = t.Danger;
            ApplyChipStyles(t);
            ApplyToppingTheme(t);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _bodyFont.Dispose();
                _boldFont.Dispose();
                _smallFont.Dispose();
                _priceFont.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
