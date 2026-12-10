using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Printing;

namespace Kazuko_FnB.UI.Touch
{
    /// <summary>
    /// Hộp chọn mẫu in nút to cho chế độ POS cảm ứng (khi bật cấu hình LuaChonMauKhiIn):
    /// danh sách mẫu bằng TouchPagedGrid 1x5, nút IN / XEM TRƯỚC / HỦY BỎ.
    /// Hỗ trợ SuppressPopup và PromptOverrideForTest để selftest không chặn.
    /// </summary>
    internal sealed class TouchPrintTemplatePickerDialog : BaseForm
    {
        internal static Func<IList<PrintTemplateRecord>, PrintSelectionResult> PromptOverrideForTest { get; set; }

        private readonly bool _built;
        private readonly List<PrintTemplateRecord> _templates = new List<PrintTemplateRecord>();
        private PrintTemplateRecord _selectedTemplate;

        private readonly Panel _header = new Panel();
        private readonly Label _lblTitle = new Label { Text = "CHỌN MẪU IN" };
        private readonly TouchPagedGrid _grid = new TouchPagedGrid(1, 5, 1f);
        private readonly TouchButton _btnPrint = new TouchButton { Text = "IN" };
        private readonly TouchButton _btnPreview = new TouchButton { Text = "XEM TRƯỚC" };
        private readonly TouchButton _btnCancel = new TouchButton { Text = "HỦY BỎ" };

        private readonly Font _titleFont;
        private readonly Font _btnFont;

        public PrintSelectionResult Selection { get; private set; }
        internal TouchPagedGrid TemplateGridForTest { get { return _grid; } }
        internal TouchButton PrintButtonForTest { get { return _btnPrint; } }
        internal TouchButton PreviewButtonForTest { get { return _btnPreview; } }
        internal TouchButton CancelButtonForTest { get { return _btnCancel; } }

        public TouchPrintTemplatePickerDialog(IList<PrintTemplateRecord> templates, PrintTemplateRecord defaultTemplate)
        {
            if (templates != null)
            {
                for (int i = 0; i < templates.Count; i++)
                {
                    if (templates[i] != null)
                        _templates.Add(templates[i]);
                }
            }
            _selectedTemplate = defaultTemplate ?? (_templates.Count > 0 ? _templates[0] : null);

            Text = "CHỌN MẪU IN";
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterParent;
            DoubleBuffered = true;
            KeyPreview = true;
            BackColor = TouchPalette.StatsBackground;

            float s = DeviceDpi / 96f;
            Size = new Size((int)(520 * s), (int)(460 * s));

            _titleFont = TouchPalette.CreateHeadingFont(2f, FontStyle.Bold);
            _btnFont = TouchPalette.CreateHeadingFont(1f, FontStyle.Bold);

            BuildControls();
            _built = true;
            RenderTemplates();
            PerformLayout();
        }

        public static PrintSelectionResult Ask(
            IWin32Window owner,
            IList<PrintTemplateRecord> templates,
            PrintTemplateRecord defaultTemplate,
            bool suppressPopup = false)
        {
            if (PromptOverrideForTest != null)
                return PromptOverrideForTest(templates);
            if (suppressPopup || templates == null || templates.Count == 0)
                return null;
            using (var dlg = new TouchPrintTemplatePickerDialog(templates, defaultTemplate))
            {
                return dlg.ShowDialog(owner) == DialogResult.OK ? dlg.Selection : null;
            }
        }

        private void BuildControls()
        {
            _header.BackColor = TouchPalette.StatsHeaderBack;
            _lblTitle.Font = _titleFont;
            _lblTitle.ForeColor = TouchPalette.TextLight;
            _lblTitle.BackColor = TouchPalette.StatsHeaderBack;
            _lblTitle.TextAlign = ContentAlignment.MiddleCenter;
            _header.Controls.Add(_lblTitle);

            _grid.SurfaceBackColor = TouchPalette.StatsBackground;
            _grid.EmptyText = PrintConstants.NoTemplateFoundMessage;
            _grid.TileTapped += OnTemplateTapped;

            SetupBtn(_btnPrint, TouchPalette.SuccessButtonBack, delegate { ConfirmAction(PrintActionKind.Print); });
            SetupBtn(_btnPreview, TouchPalette.PrimaryButtonBack, delegate { ConfirmAction(PrintActionKind.Preview); });
            SetupBtn(_btnCancel, TouchPalette.StatsExitBack, delegate { DialogResult = DialogResult.Cancel; Close(); });

            Controls.AddRange(new Control[] { _header, _grid, _btnPrint, _btnPreview, _btnCancel });
        }

        private void SetupBtn(TouchButton btn, Color fill, EventHandler onClick)
        {
            btn.Font = _btnFont;
            btn.FillColor = fill;
            btn.ForeColor = TouchPalette.TextLight;
            btn.BorderColor = TouchPalette.ButtonLightBorder;
            btn.CornerRadius = 8;
            btn.Click += onClick;
        }

        private void RenderTemplates()
        {
            var tiles = new List<TouchGridTile>(_templates.Count);
            for (int i = 0; i < _templates.Count; i++)
            {
                PrintTemplateRecord tpl = _templates[i];
                bool selected = _selectedTemplate != null
                    && string.Equals(tpl.Id, _selectedTemplate.Id, StringComparison.OrdinalIgnoreCase);
                tiles.Add(new TouchGridTile
                {
                    Tag = tpl,
                    Title = tpl.Name ?? "",
                    BackColor = selected ? TouchPalette.StatsBillSelectedBack : TouchPalette.NumpadKeyBack,
                    ForeColor = TouchPalette.TextLight,
                    IsSelected = selected
                });
            }
            _grid.SetItems(tiles, false);
        }

        private void OnTemplateTapped(object sender, TouchTileTapEventArgs e)
        {
            var tpl = e.Tile != null ? e.Tile.Tag as PrintTemplateRecord : null;
            if (tpl == null)
                return;
            _selectedTemplate = tpl;
            RenderTemplates();
        }

        private void ConfirmAction(PrintActionKind action)
        {
            if (_selectedTemplate == null)
                return;
            Selection = new PrintSelectionResult
            {
                Template = _selectedTemplate,
                Action = action,
                PrinterName = action == PrintActionKind.Print
                    ? ServiceInvoicePrintCoordinator.GetDefaultWindowsPrinter()
                    : null
            };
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
        }

        protected override void OnLayout(LayoutEventArgs levent)
        {
            base.OnLayout(levent);
            if (!_built || ClientSize.Width < 240 || ClientSize.Height < 220)
                return;

            float s = DeviceDpi / 96f;
            int pad = Math.Max(8, (int)(10 * s));
            int gap = Math.Max(6, (int)(8 * s));
            int innerW = ClientSize.Width - pad * 2;
            int headerH = (int)(44 * s);
            int btnH = (int)(50 * s);

            _header.SetBounds(pad, pad, innerW, headerH);
            _lblTitle.SetBounds(pad, 0, innerW - pad * 2, headerH);

            int btnY = ClientSize.Height - pad - btnH;
            int bw = (innerW - gap * 2) / 3;
            _btnPrint.SetBounds(pad, btnY, bw, btnH);
            _btnPreview.SetBounds(_btnPrint.Right + gap, btnY, bw, btnH);
            _btnCancel.SetBounds(_btnPreview.Right + gap, btnY, pad + innerW - (_btnPreview.Right + gap), btnH);

            _grid.SetBounds(pad, _header.Bottom + gap, innerW, Math.Max(80, btnY - _header.Bottom - gap * 2));
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            using (var pen = new Pen(TouchPalette.StatsHeaderBack, 2f))
                e.Graphics.DrawRectangle(pen, 1, 1, ClientSize.Width - 2, ClientSize.Height - 2);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _titleFont.Dispose();
                _btnFont.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
