using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Services.MilkTea;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Controls;

namespace Kazuko_FnB.UI.MilkTea
{
    /// <summary>Phần dựng và cập nhật danh sách topping (tự chia 1–2 cột, chỉ cuộn riêng vùng topping) cho <see cref="MilkTeaCupDialog"/>.</summary>
    internal sealed partial class MilkTeaCupDialog
    {
        internal static MilkTeaCupDialog CreateForPreview(UserSession session)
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
            return new MilkTeaCupDialog(editor);
        }

        public void Preview(string option)
        {
        }

        private sealed class ToppingRowControls
        {
            public MilkTeaTopping Topping;
            public Panel RowPanel;
            public Label NameLabel;
            public FlatButton MinusButton;
            public Label QtyLabel;
            public FlatButton PlusButton;
        }

        internal FlatButton FindToppingPlusButtonForTest(string toppingProductId)
        {
            ToppingRowControls row = FindToppingRow(toppingProductId);
            return row != null ? row.PlusButton : null;
        }

        internal FlatButton FindToppingMinusButtonForTest(string toppingProductId)
        {
            ToppingRowControls row = FindToppingRow(toppingProductId);
            return row != null ? row.MinusButton : null;
        }

        internal Label FindToppingQtyLabelForTest(string toppingProductId)
        {
            ToppingRowControls row = FindToppingRow(toppingProductId);
            return row != null ? row.QtyLabel : null;
        }

        internal Label FindToppingNameLabelForTest(string toppingProductId)
        {
            ToppingRowControls row = FindToppingRow(toppingProductId);
            return row != null ? row.NameLabel : null;
        }

        internal Panel FindToppingRowPanelForTest(string toppingProductId)
        {
            ToppingRowControls row = FindToppingRow(toppingProductId);
            return row != null ? row.RowPanel : null;
        }

        private static int EstimateWrapRows(List<Control> buttons, int availW)
        {
            if (buttons == null || buttons.Count == 0)
                return 1;
            int rows = 1;
            int x = 0;
            for (int i = 0; i < buttons.Count; i++)
            {
                int w = buttons[i].Width + buttons[i].Margin.Horizontal;
                if (x > 0 && x + w > availW)
                {
                    rows++;
                    x = w;
                }
                else
                {
                    x += w;
                }
            }
            return rows;
        }

        private ToppingRowControls FindToppingRow(string toppingProductId)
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

        private void BuildToppingSection(int labelW, float s)
        {
            _pnlToppings.Visible = _editor.Toppings.Count > 0;
            _pnlToppings.Padding = new Padding((int)Math.Round(6 * s), (int)Math.Round(4 * s), (int)Math.Round(2 * s), (int)Math.Round(4 * s));

            var lbl = new Label
            {
                Text = "Topping",
                Dock = DockStyle.Left,
                Width = labelW,
                Font = _boldFont,
                TextAlign = ContentAlignment.TopLeft,
                Padding = new Padding(0, (int)Math.Round(8 * s), 0, 0),
                UseMnemonic = false
            };

            _toppingsScroll.Padding = new Padding(0, 0, (int)Math.Round(4 * s), 0);
            _toppingsScroll.SizeChanged += delegate { LayoutToppingRows(); };

            for (int i = 0; i < _editor.Toppings.Count; i++)
            {
                MilkTeaTopping top = _editor.Toppings[i];
                ToppingRowControls ctrl = CreateToppingRow(top, s);
                _toppingRows.Add(ctrl);
                _toppingsScroll.Controls.Add(ctrl.RowPanel);
            }

            _pnlToppings.Controls.Add(_toppingsScroll);
            _pnlToppings.Controls.Add(lbl);
            _toppingsScroll.BringToFront();
            LayoutToppingRows();
        }

        private ToppingRowControls CreateToppingRow(MilkTeaTopping top, float s)
        {
            var rowPanel = new Panel { Height = (int)Math.Round(36 * s) };
            string badge = _editor.GetToppingStatusBadge(top);
            string displayName = badge != null
                ? (top.ProductName ?? "") + " — " + badge
                : (_canViewPrice
                    ? (top.ProductName ?? "") + "  " + NumberInput.FormatForDisplay(top.Price, 0, true)
                    : (top.ProductName ?? ""));

            var lblName = new Label
            {
                Text = displayName,
                AutoSize = false,
                Font = _bodyFont,
                TextAlign = ContentAlignment.MiddleLeft,
                AutoEllipsis = true,
                UseMnemonic = false,
                Cursor = badge != null ? Cursors.Default : Cursors.Hand
            };

            int stepSize = (int)Math.Round(28 * s);
            var btnMinus = new FlatButton
            {
                Text = "−",
                Font = _boldFont,
                Size = new Size(stepSize, stepSize),
                Radius = (int)Math.Round(5 * s)
            };
            var lblQty = new Label
            {
                Text = "0",
                AutoSize = false,
                Font = _boldFont,
                TextAlign = ContentAlignment.MiddleCenter,
                UseMnemonic = false
            };
            var btnPlus = new FlatButton
            {
                Text = "+",
                Font = _boldFont,
                Size = new Size(stepSize, stepSize),
                Radius = (int)Math.Round(5 * s)
            };

            string pid = top.ProductId;
            if (badge == null)
            {
                lblName.Click += delegate
                {
                    if (_editor.IncrementTopping(pid))
                        SyncFromEditor();
                };
            }
            btnMinus.Click += delegate
            {
                if (_editor.DecrementTopping(pid))
                    SyncFromEditor();
            };
            btnPlus.Click += delegate
            {
                if (_editor.IncrementTopping(pid))
                    SyncFromEditor();
            };

            rowPanel.Controls.AddRange(new Control[] { lblName, btnMinus, lblQty, btnPlus });
            return new ToppingRowControls
            {
                Topping = top,
                RowPanel = rowPanel,
                NameLabel = lblName,
                MinusButton = btnMinus,
                QtyLabel = lblQty,
                PlusButton = btnPlus
            };
        }

        private void LayoutToppingRows()
        {
            if (_toppingRows.Count == 0)
                return;
            float s = Dpi;
            int gap = (int)Math.Round(6 * s);
            int rowH = (int)Math.Round(36 * s);
            int scrollBarW = SystemInformation.VerticalScrollBarWidth + (int)Math.Round(4 * s);
            int availW = Math.Max((int)Math.Round(220 * s), _toppingsScroll.ClientSize.Width - scrollBarW);
            int cols = (_toppingRows.Count > 4 && availW >= (int)Math.Round(440 * s)) ? 2 : 1;
            int colW = cols == 2 ? (availW - gap) / 2 : availW;

            int stepSize = (int)Math.Round(28 * s);
            int qtyW = (int)Math.Round(26 * s);
            int padX = (int)Math.Round(6 * s);

            _toppingsScroll.SuspendLayout();
            try
            {
                for (int i = 0; i < _toppingRows.Count; i++)
                {
                    ToppingRowControls r = _toppingRows[i];
                    int col = cols == 2 ? (i % 2) : 0;
                    int row = cols == 2 ? (i / 2) : i;
                    int x = col * (colW + gap);
                    int y = row * (rowH + (int)Math.Round(4 * s));
                    r.RowPanel.SetBounds(x, y, colW, rowH);

                    int btnY = (rowH - stepSize) / 2;
                    int plusX = colW - padX - stepSize;
                    int qtyX = plusX - qtyW;
                    int minusX = qtyX - stepSize;
                    int nameW = Math.Max(60, minusX - padX * 2);

                    r.NameLabel.SetBounds(padX, 0, nameW, rowH);
                    r.MinusButton.SetBounds(minusX, btnY, stepSize, stepSize);
                    r.QtyLabel.SetBounds(qtyX, 0, qtyW, rowH);
                    r.PlusButton.SetBounds(plusX, btnY, stepSize, stepSize);
                }
            }
            finally
            {
                _toppingsScroll.ResumeLayout(true);
            }
        }

        private void SyncToppingsState()
        {
            for (int i = 0; i < _toppingRows.Count; i++)
            {
                ToppingRowControls r = _toppingRows[i];
                string pid = r.Topping.ProductId;
                int qty = _editor.GetToppingQuantity(pid);
                r.QtyLabel.Text = qty.ToString();
                r.MinusButton.Enabled = _editor.CanDecreaseTopping(pid);
                r.PlusButton.Enabled = _editor.CanIncreaseTopping(pid);
            }
            ApplyToppingTheme(ThemeManager.Current);
        }

        private void ApplyToppingTheme(ThemeTokens t)
        {
            for (int i = 0; i < _toppingRows.Count; i++)
            {
                ToppingRowControls r = _toppingRows[i];
                int qty = _editor.GetToppingQuantity(r.Topping.ProductId);
                bool muted = _editor.GetToppingStatusBadge(r.Topping) != null;
                r.RowPanel.BackColor = qty > 0 ? Draw.Mix(t.Surface, t.Primary, 0.08f) : t.Background;
                r.NameLabel.ForeColor = muted ? t.TextMuted : t.Text;
                r.QtyLabel.ForeColor = qty > 0 ? t.Primary : t.TextMuted;

                r.MinusButton.SurfaceColor = r.RowPanel.BackColor;
                r.MinusButton.FillColor = r.MinusButton.Enabled ? t.Neutral : t.Surface;
                r.MinusButton.TextColor = r.MinusButton.Enabled ? t.OnPrimary : t.TextMuted;
                r.MinusButton.BorderColor = r.MinusButton.Enabled ? Color.Empty : t.Border;
                r.MinusButton.Invalidate();

                r.PlusButton.SurfaceColor = r.RowPanel.BackColor;
                r.PlusButton.FillColor = r.PlusButton.Enabled ? t.Primary : t.Surface;
                r.PlusButton.TextColor = r.PlusButton.Enabled ? t.OnPrimary : t.TextMuted;
                r.PlusButton.BorderColor = r.PlusButton.Enabled ? Color.Empty : t.Border;
                r.PlusButton.Invalidate();
            }
        }

        private void ApplyChipStyles(ThemeTokens t)
        {
            string selSizeId = _editor.SelectedSize != null ? _editor.SelectedSize.ProductId : null;
            foreach (KeyValuePair<string, FlatButton> kv in _sizeButtons)
                StyleChoiceButton(kv.Value, string.Equals(kv.Key, selSizeId, StringComparison.Ordinal), t);

            string selSugarId = _editor.SelectedSugar != null ? _editor.SelectedSugar.Id : null;
            foreach (KeyValuePair<string, FlatButton> kv in _sugarButtons)
                StyleChoiceButton(kv.Value, string.Equals(kv.Key, selSugarId, StringComparison.Ordinal), t);

            string selIceId = _editor.SelectedIce != null ? _editor.SelectedIce.Id : null;
            foreach (KeyValuePair<string, FlatButton> kv in _iceButtons)
                StyleChoiceButton(kv.Value, string.Equals(kv.Key, selIceId, StringComparison.Ordinal), t);

            StyleSmallStepButton(_btnQtyMinus, t);
            StyleSmallStepButton(_btnQtyPlus, t);

            _pnlSize.ApplyTheme(t);
            _pnlSugar.ApplyTheme(t);
            _pnlIce.ApplyTheme(t);
        }

        private static void StyleChoiceButton(FlatButton btn, bool selected, ThemeTokens t)
        {
            btn.SurfaceColor = t.Surface;
            btn.Selected = selected && btn.Enabled;
            if (!btn.Enabled)
            {
                btn.FillColor = t.Background;
                btn.TextColor = t.TextMuted;
                btn.BorderColor = selected ? t.Danger : t.Border;
            }
            else if (selected)
            {
                btn.FillColor = t.Primary;
                btn.TextColor = t.OnPrimary;
                btn.BorderColor = t.Primary;
            }
            else
            {
                btn.FillColor = t.Surface;
                btn.TextColor = t.Text;
                btn.BorderColor = Draw.StrongBorder(t);
            }
            btn.Invalidate();
        }

        private static void StyleSmallStepButton(FlatButton btn, ThemeTokens t)
        {
            btn.SurfaceColor = t.Surface;
            btn.FillColor = btn.Enabled ? t.Primary : t.Background;
            btn.TextColor = btn.Enabled ? t.OnPrimary : t.TextMuted;
            btn.BorderColor = btn.Enabled ? Color.Empty : t.Border;
            btn.Invalidate();
        }

        /// <summary>Khung nhóm lựa chọn tự vẽ viền đỏ khi thiếu nhóm bắt buộc.</summary>
        private sealed class GroupFramePanel : Panel
        {
            private bool _highlightError;
            private Color _errorColor;

            public GroupFramePanel()
            {
                DoubleBuffered = true;
                ResizeRedraw = true;
            }

            public bool HighlightError
            {
                get { return _highlightError; }
                set
                {
                    if (_highlightError == value)
                        return;
                    _highlightError = value;
                    Invalidate();
                }
            }

            public void ApplyTheme(ThemeTokens t)
            {
                _errorColor = t.Danger;
                Invalidate();
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                base.OnPaint(e);
                if (!_highlightError)
                    return;
                float s = DeviceDpi / 96f;
                var rect = new RectangleF(1f, 1f, Math.Max(2f, Width - 3f), Math.Max(2f, Height - 3f));
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using (GraphicsPath path = Draw.Rounded(rect, 6f * s))
                using (var pen = new Pen(_errorColor.IsEmpty ? ThemeManager.Current.Danger : _errorColor, 2f * s))
                    e.Graphics.DrawPath(pen, path);
            }
        }

        /// <summary>Panel cuộn không tự nhảy khi bấm nút con bên trong (docs/kinh-nghiem/winforms.md).</summary>
        private sealed class NoAutoJumpPanel : Panel
        {
            protected override Point ScrollToControl(Control activeControl)
            {
                return DisplayRectangle.Location;
            }
        }
    }
}
