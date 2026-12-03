using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Controls;
using Kazuko_FnB.UI.Dialogs;

namespace Kazuko_FnB.UI.Printing
{
    /// <summary>
    /// Hộp thoại "Cấu hình trang in" dùng chung cho chức năng "In danh sách" (docs/specs/in-dot-2.md §4.1–§4.2):
    /// Tiêu đề (điền sẵn tên danh sách), Ghi chú, Mẫu in (Mẫu 80, Mẫu A4 nằm ngang, Mẫu A4 thẳng đứng),
    /// danh sách Cột hiển thị cuộn dọc trong khung riêng (không cuộn ngang, mặc định tích hết),
    /// ô tích "In cột số thứ tự" (mặc định tích), nút "Hiển thị" và "Thoát".
    /// </summary>
    internal sealed class ListPrintConfigDialog : ThemedDialog
    {
        private readonly Label _lblTitle = new Label { AutoSize = false, Text = "Tiêu đề", TextAlign = ContentAlignment.MiddleLeft };
        private readonly InputBox _txtTitle = new InputBox();
        private readonly Label _lblNote = new Label { AutoSize = false, Text = "Ghi chú", TextAlign = ContentAlignment.MiddleLeft };
        private readonly InputBox _txtNote = new InputBox();
        private readonly Label _lblTemplate = new Label { AutoSize = false, Text = "Mẫu in", TextAlign = ContentAlignment.MiddleLeft };
        private readonly ComboBox _cboTemplate = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, FlatStyle = FlatStyle.Flat };
        private readonly FieldFrame _templateFrame;

        private readonly Label _lblColumns = new Label { AutoSize = false, Text = "Cột hiển thị", TextAlign = ContentAlignment.MiddleLeft };
        private readonly Panel _colBorderPanel = new Panel { Tag = "surface" };
        private readonly VerticalOnlyScrollPanel _colScrollPanel = new VerticalOnlyScrollPanel { Tag = "surface" };
        private readonly List<ThemedCheckBox> _columnCheckBoxes = new List<ThemedCheckBox>();

        private readonly ThemedCheckBox _chkRowNumber = new ThemedCheckBox
        {
            Text = "In cột số thứ tự",
            Checked = true,
            AutoSize = false
        };

        private readonly Label _lblOverflowWarning = new Label
        {
            AutoSize = false,
            Visible = false,
            TextAlign = ContentAlignment.MiddleLeft
        };

        private readonly Func<ListPrintConfig, bool> _overflowChecker;
        private readonly FlatButton _btnShow;
        private readonly FlatButton _btnClose;
        private readonly Font _bodyFont;
        private readonly Font _headingFont;
        private ThemeTokens _theme = ThemeManager.Current;
        private bool _layingOutColumns;

        public ListPrintConfig Result { get; private set; }
        internal string LastValidationMessageForTest { get; private set; }
        internal string LastWarningMessageForTest { get; private set; }

        public ListPrintConfigDialog(
            string defaultTitle,
            IList<ListPrintColumnSpec> columns,
            Func<ListPrintConfig, bool> overflowChecker = null)
            : base(ListPrintConstants.DialogTitle, ListPrintConstants.DialogSubtitle, 480, 572)
        {
            float s = Dpi;
            _overflowChecker = overflowChecker;
            _bodyFont = new Font(ThemeManager.BodyFontName, ThemeManager.BodyFontSize);
            _headingFont = new Font(ThemeManager.HeadingFontName, ThemeManager.BodyFontSize);
            _templateFrame = new FieldFrame(_cboTemplate, 0);

            _btnClose = AddButton("Thoát", null, delegate
            {
                Result = null;
                DialogResult = DialogResult.Cancel;
                Close();
            });
            _btnShow = AddButton("Hiển thị", "primary", delegate { AcceptConfiguration(); });
            AcceptButton = _btnShow;
            CancelButton = _btnClose;

            Body.AutoScroll = false;
            FitBody(480, 456);

            BuildLayout(s, defaultTitle ?? "");
            PopulateTemplates();
            PopulateColumns(columns);
            _cboTemplate.SelectedIndexChanged += delegate { UpdateOverflowWarning(); };
            _chkRowNumber.CheckedChanged += delegate { UpdateOverflowWarning(); };
            UpdateOverflowWarning();

            Shown += delegate { _txtTitle.Inner.Focus(); };
        }

        private void BuildLayout(float s, string defaultTitle)
        {
            int padX = (int)(16 * s);
            int fullW = (int)(448 * s);
            int lblW = Math.Max((int)(86 * s), TextRenderer.MeasureText("Ghi chú", _bodyFont).Width + (int)(16 * s));
            int gap = (int)(8 * s);
            int fieldX = padX + lblW + gap;
            int fieldW = fullW - lblW - gap;
            int rowH = Math.Max((int)(34 * s), TextRenderer.MeasureText("Ág", _bodyFont).Height + (int)(14 * s));
            int y = (int)(12 * s);

            _lblTitle.Font = _bodyFont;
            _lblTitle.SetBounds(padX, y, lblW, rowH);
            _txtTitle.Inner.Font = _bodyFont;
            _txtTitle.Text = defaultTitle;
            _txtTitle.SetBounds(fieldX, y, fieldW, rowH);
            y += rowH + (int)(8 * s);

            _lblNote.Font = _bodyFont;
            _lblNote.SetBounds(padX, y, lblW, rowH);
            _txtNote.Inner.Font = _bodyFont;
            _txtNote.Text = "";
            _txtNote.SetBounds(fieldX, y, fieldW, rowH);
            y += rowH + (int)(8 * s);

            _lblTemplate.Font = _bodyFont;
            _lblTemplate.SetBounds(padX, y, lblW, rowH);
            _cboTemplate.Font = _bodyFont;
            _templateFrame.SetBounds(fieldX, y, fieldW, rowH);
            y += rowH + (int)(12 * s);

            int headingH = Math.Max((int)(22 * s), TextRenderer.MeasureText("Cột hiển thị", _headingFont).Height + (int)(4 * s));
            _lblColumns.Font = _headingFont;
            _lblColumns.SetBounds(padX, y, fullW, headingH);
            y += headingH + (int)(6 * s);

            int chkRowH = Math.Max((int)(28 * s), TextRenderer.MeasureText("In cột số thứ tự", _bodyFont).Height + (int)(8 * s));
            int warnH = Math.Max((int)(34 * s), TextRenderer.MeasureText("Ág", _bodyFont).Height * 2 + (int)(6 * s));
            int bottomPad = (int)(8 * s);
            int bodyH = (int)(456 * s);
            int colFrameH = Math.Max((int)(140 * s), bodyH - y - chkRowH - warnH - bottomPad - (int)(14 * s));

            _colBorderPanel.SetBounds(padX, y, fullW, colFrameH);
            _colBorderPanel.Paint += DrawColumnBorder;

            _colScrollPanel.AutoScroll = true;
            _colScrollPanel.HorizontalScroll.Enabled = false;
            _colScrollPanel.HorizontalScroll.Visible = false;
            _colScrollPanel.SetBounds(1, 1, Math.Max(10, fullW - 2), Math.Max(10, colFrameH - 2));
            _colScrollPanel.Resize += delegate { LayoutColumnCheckBoxes(); };
            _colBorderPanel.Controls.Add(_colScrollPanel);
            y += colFrameH + (int)(8 * s);

            _chkRowNumber.Font = _bodyFont;
            _chkRowNumber.SetBounds(padX, y, fullW, chkRowH);
            y += chkRowH + (int)(4 * s);

            _lblOverflowWarning.Font = _bodyFont;
            _lblOverflowWarning.SetBounds(padX, y, fullW, warnH);

            Body.Controls.Add(_lblTitle);
            Body.Controls.Add(_txtTitle);
            Body.Controls.Add(_lblNote);
            Body.Controls.Add(_txtNote);
            Body.Controls.Add(_lblTemplate);
            Body.Controls.Add(_templateFrame);
            Body.Controls.Add(_lblColumns);
            Body.Controls.Add(_colBorderPanel);
            Body.Controls.Add(_chkRowNumber);
            Body.Controls.Add(_lblOverflowWarning);
        }

        private void PopulateTemplates()
        {
            _cboTemplate.Items.Clear();
            int defaultIdx = 0;
            for (int i = 0; i < ListPrintConstants.AllTemplateNames.Length; i++)
            {
                string name = ListPrintConstants.AllTemplateNames[i];
                _cboTemplate.Items.Add(name);
                if (string.Equals(name, ListPrintConstants.DefaultTemplateName, StringComparison.Ordinal))
                    defaultIdx = i;
            }
            if (_cboTemplate.Items.Count > 0)
                _cboTemplate.SelectedIndex = defaultIdx;
        }

        private void PopulateColumns(IList<ListPrintColumnSpec> columns)
        {
            _colScrollPanel.SuspendLayout();
            try
            {
                _colScrollPanel.Controls.Clear();
                _columnCheckBoxes.Clear();

                if (columns != null)
                {
                    for (int i = 0; i < columns.Count; i++)
                    {
                        ListPrintColumnSpec spec = columns[i];
                        if (spec == null)
                            continue;

                        var chk = new ThemedCheckBox
                        {
                            Text = spec.HeaderText ?? "",
                            Checked = spec.Selected,
                            AutoSize = false,
                            Font = _bodyFont,
                            Tag = spec
                        };
                        chk.CheckedChanged += delegate { UpdateOverflowWarning(); };
                        _columnCheckBoxes.Add(chk);
                        _colScrollPanel.Controls.Add(chk);
                    }
                }
            }
            finally
            {
                _colScrollPanel.ResumeLayout(false);
            }

            LayoutColumnCheckBoxes();
        }

        private void LayoutColumnCheckBoxes()
        {
            if (_layingOutColumns)
                return;
            _layingOutColumns = true;
            try
            {
                float s = Dpi;
                int padX = (int)(10 * s);
                int padY = (int)(6 * s);
                int itemH = Math.Max((int)(28 * s), TextRenderer.MeasureText("Ág", _bodyFont).Height + (int)(8 * s));
                int scrollReserve = SystemInformation.VerticalScrollBarWidth + (int)(6 * s);
                int availW = Math.Max((int)(120 * s), _colScrollPanel.Width - padX * 2 - scrollReserve);

                int y = padY;
                for (int i = 0; i < _columnCheckBoxes.Count; i++)
                {
                    ThemedCheckBox chk = _columnCheckBoxes[i];
                    chk.SetBounds(padX, y, availW, itemH);
                    y += itemH;
                }

                int totalH = y + padY;
                _colScrollPanel.HorizontalScroll.Maximum = 0;
                _colScrollPanel.HorizontalScroll.Enabled = false;
                _colScrollPanel.HorizontalScroll.Visible = false;
                _colScrollPanel.AutoScrollMinSize = new Size(0, totalH);
            }
            finally
            {
                _layingOutColumns = false;
            }
        }

        private ListPrintConfig BuildCurrentConfig()
        {
            var selected = new List<ListPrintColumnSpec>();
            for (int i = 0; i < _columnCheckBoxes.Count; i++)
            {
                ThemedCheckBox chk = _columnCheckBoxes[i];
                var spec = chk.Tag as ListPrintColumnSpec;
                if (chk.Checked && spec != null)
                {
                    selected.Add(new ListPrintColumnSpec
                    {
                        GridColumnIndex = spec.GridColumnIndex,
                        ColumnName = spec.ColumnName,
                        HeaderText = spec.HeaderText,
                        GridWidth = spec.GridWidth,
                        HorzAlign = spec.HorzAlign,
                        IsBoolean = spec.IsBoolean,
                        Selected = true
                    });
                }
            }

            string templateName = _cboTemplate.SelectedItem as string;
            if (string.IsNullOrWhiteSpace(templateName))
                templateName = ListPrintConstants.DefaultTemplateName;

            return new ListPrintConfig
            {
                Title = _txtTitle.Text ?? "",
                Note = _txtNote.Text ?? "",
                TemplateName = templateName,
                IncludeRowNumber = _chkRowNumber.Checked,
                SelectedColumns = selected
            };
        }

        private void UpdateOverflowWarning()
        {
            if (_overflowChecker == null)
            {
                _lblOverflowWarning.Visible = false;
                _lblOverflowWarning.Text = "";
                return;
            }
            ListPrintConfig current = BuildCurrentConfig();
            bool overflow = current.SelectedColumns.Count > 0 && _overflowChecker(current);
            _lblOverflowWarning.Text = overflow ? ListPrintConstants.TooManyNumericColumnsWarning : "";
            _lblOverflowWarning.Visible = overflow;
        }

        private void AcceptConfiguration()
        {
            ListPrintConfig cfg = BuildCurrentConfig();
            if (cfg.SelectedColumns.Count == 0)
            {
                LastValidationMessageForTest = ListPrintConstants.NoColumnSelectedMessage;
                Msg.Warning(this, ListPrintConstants.NoColumnSelectedMessage);
                return;
            }

            if (_overflowChecker != null && _overflowChecker(cfg))
            {
                LastWarningMessageForTest = ListPrintConstants.TooManyNumericColumnsWarning;
                _lblOverflowWarning.Text = ListPrintConstants.TooManyNumericColumnsWarning;
                _lblOverflowWarning.Visible = true;
                Msg.Warning(this, ListPrintConstants.TooManyNumericColumnsWarning);
            }
            else
            {
                LastWarningMessageForTest = null;
            }

            Result = cfg;
            DialogResult = DialogResult.OK;
            Close();
        }

        private void DrawColumnBorder(object sender, PaintEventArgs e)
        {
            using (var pen = new Pen(Draw.StrongBorder(_theme)))
                e.Graphics.DrawRectangle(pen, 0, 0, _colBorderPanel.Width - 1, _colBorderPanel.Height - 1);
        }

        protected override void ApplyDialogTheme()
        {
            base.ApplyDialogTheme();
            _theme = ThemeManager.Current;
            _lblColumns.ForeColor = _theme.Primary;
            ThemeApplier.ApplyInput(_txtTitle, _theme, Body.BackColor, Draw.StrongBorder(_theme));
            ThemeApplier.ApplyInput(_txtNote, _theme, Body.BackColor, Draw.StrongBorder(_theme));
            _templateFrame.ApplyTheme(_theme, Body.BackColor);
            _colBorderPanel.BackColor = _theme.Surface;
            _colScrollPanel.BackColor = _theme.Surface;
            for (int i = 0; i < _columnCheckBoxes.Count; i++)
            {
                _columnCheckBoxes[i].BackColor = _theme.Surface;
                _columnCheckBoxes[i].ForeColor = _theme.Text;
                _columnCheckBoxes[i].Invalidate();
            }
            _chkRowNumber.BackColor = Body.BackColor;
            _chkRowNumber.ForeColor = _theme.Text;
            _chkRowNumber.Invalidate();
            _lblOverflowWarning.BackColor = Body.BackColor;
            _lblOverflowWarning.ForeColor = _theme.Danger;
            _colBorderPanel.Invalidate();
        }

        /// <summary>Khung cuộn dọc giữ nguyên vị trí cuộn khi focus đổi control con (tránh tự nhảy cuộn).</summary>
        private sealed class VerticalOnlyScrollPanel : Panel
        {
            protected override Point ScrollToControl(Control activeControl)
            {
                return DisplayRectangle.Location;
            }
        }

        // ---- Thuộc tính nội bộ cho selftest ----
        internal InputBox TitleBoxForTest { get { return _txtTitle; } }
        internal InputBox NoteBoxForTest { get { return _txtNote; } }
        internal ComboBox TemplateComboForTest { get { return _cboTemplate; } }
        internal IList<ThemedCheckBox> ColumnCheckBoxesForTest { get { return _columnCheckBoxes; } }
        internal Panel ColumnScrollPanelForTest { get { return _colScrollPanel; } }
        internal ThemedCheckBox IncludeRowNumberCheckBoxForTest { get { return _chkRowNumber; } }
        internal FlatButton ShowButtonForTest { get { return _btnShow; } }
        internal FlatButton CloseButtonForTest { get { return _btnClose; } }
        internal Label OverflowWarningLabelForTest { get { return _lblOverflowWarning; } }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _bodyFont.Dispose();
                _headingFont.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
