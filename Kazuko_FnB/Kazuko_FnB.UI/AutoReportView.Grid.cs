using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows.Forms;
using FastReport;
using FastReport.Preview;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Controls;
using Kazuko_FnB.UI.Printing;

namespace Kazuko_FnB.UI
{
    /// <summary>
    /// Phần lưới dữ liệu (cột theo CONFIG mẫu, nhóm 1/2, tổng nhóm, tổng cộng),
    /// chuyển chế độ Xem trước / Bảng dữ liệu, In, Xuất Excel, áp theme và thuộc tính kiểm thử cho <see cref="AutoReportView"/>.
    /// </summary>
    internal sealed partial class AutoReportView
    {
        private static readonly CultureInfo ViCulture = new CultureInfo("vi-VN");

        private void ConfigureGrid()
        {
            _grid.Dock = DockStyle.Fill;
            _grid.ReadOnly = true;
            _grid.AllowUserToAddRows = false;
            _grid.AllowUserToDeleteRows = false;
            _grid.AllowUserToResizeRows = false;
            _grid.AutoGenerateColumns = false;
            _grid.MultiSelect = true;
            _grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            _grid.RowHeadersVisible = false;
            _grid.Font = _bodyFont;
            _grid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            _grid.DataError += delegate (object sender, DataGridViewDataErrorEventArgs e)
            {
                e.ThrowException = false;
            };
            _gridMenu = DetailGridMenu.AttachMenu(_grid, this, ReloadAll);
        }

        private void PopulateGrid(AutoReportResult result)
        {
            _grid.SuspendLayout();
            try
            {
                _grid.Rows.Clear();
                _grid.Columns.Clear();
                if (result == null || result.VisibleColumns.Count == 0)
                    return;

                List<AutoReportTemplateColumn> cols = result.VisibleColumns;
                for (int i = 0; i < cols.Count; i++)
                {
                    AutoReportTemplateColumn c = cols[i];
                    var col = new DataGridViewTextBoxColumn
                    {
                        Name = c.DataField,
                        HeaderText = c.DisplayCaption,
                        Visible = true,
                        ReadOnly = true,
                        SortMode = DataGridViewColumnSortMode.NotSortable
                    };

                    if (c.Width > 0)
                    {
                        int scaledW = (int)(c.Width * _scale);
                        col.Width = Math.Max((int)(60 * _scale), Math.Min(scaledW, (int)(480 * _scale)));
                    }
                    else
                    {
                        col.Width = (int)(120 * _scale);
                    }

                    if (AutoReportGroupingEngine.IsNumericColumn(c, result.Table))
                    {
                        col.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
                        col.DefaultCellStyle.Format = "#,##0.##";
                        col.DefaultCellStyle.FormatProvider = ViCulture;
                    }
                    else if (AutoReportGroupingEngine.IsDateColumn(c, result.Table))
                    {
                        col.DefaultCellStyle.Format = AutoReportGroupingEngine.ResolveDateFormat(c, result.HasGroupBy);
                        col.DefaultCellStyle.FormatProvider = CultureInfo.InvariantCulture;
                    }

                    _grid.Columns.Add(col);
                }

                for (int r = 0; r < result.DisplayRows.Count; r++)
                {
                    AutoReportDisplayRow src = result.DisplayRows[r];
                    int rowIdx = _grid.Rows.Add(src.Values);
                    _grid.Rows[rowIdx].Tag = src.Kind;
                }

                ApplyGridRowStyles(_theme);
            }
            finally
            {
                _grid.ResumeLayout();
            }
        }

        private void ApplyGridRowStyles(ThemeTokens t)
        {
            if (t == null)
                return;

            System.Drawing.Color g1Bg = Draw.Mix(t.Surface, t.Primary, 0.14f);
            System.Drawing.Color g2Bg = Draw.Mix(t.Surface, t.Primary, 0.08f);
            System.Drawing.Color subTotalBg = Draw.Mix(t.Surface, t.Accent, 0.12f);
            System.Drawing.Color grandBg = Draw.Mix(t.Surface, t.Primary, 0.22f);

            for (int r = 0; r < _grid.Rows.Count; r++)
            {
                DataGridViewRow row = _grid.Rows[r];
                if (!(row.Tag is AutoReportRowKind))
                    continue;

                AutoReportRowKind kind = (AutoReportRowKind)row.Tag;
                switch (kind)
                {
                    case AutoReportRowKind.Group1Header:
                        row.DefaultCellStyle.BackColor = g1Bg;
                        row.DefaultCellStyle.ForeColor = t.Text;
                        row.DefaultCellStyle.Font = _boldFont;
                        break;

                    case AutoReportRowKind.Group2Header:
                        row.DefaultCellStyle.BackColor = g2Bg;
                        row.DefaultCellStyle.ForeColor = t.Text;
                        row.DefaultCellStyle.Font = _boldFont;
                        break;

                    case AutoReportRowKind.Group1Total:
                    case AutoReportRowKind.Group2Total:
                        row.DefaultCellStyle.BackColor = subTotalBg;
                        row.DefaultCellStyle.ForeColor = t.Text;
                        row.DefaultCellStyle.Font = _boldFont;
                        break;

                    case AutoReportRowKind.GrandTotal:
                        row.DefaultCellStyle.BackColor = grandBg;
                        row.DefaultCellStyle.ForeColor = t.Text;
                        row.DefaultCellStyle.Font = _boldFont;
                        break;
                }
            }
        }

        public void ShowPreviewMode()
        {
            if (_accessDenied)
            {
                ApplyAccessDeniedState(true);
                return;
            }
            _showingGrid = false;
            _grid.Visible = false;
            _previewControl.Visible = true;
            _previewControl.BringToFront();
            ApplyTheme(_theme);
            ReloadAll();
        }

        public void ShowGridMode()
        {
            if (_accessDenied)
            {
                ApplyAccessDeniedState(true);
                return;
            }
            _showingGrid = true;
            _previewControl.Visible = false;
            _grid.Visible = true;
            _grid.BringToFront();
            ApplyTheme(_theme);
        }

        public bool PrintCurrentReport()
        {
            if (_accessDenied)
            {
                ApplyAccessDeniedState(true);
                return false;
            }
            if (_currentReport == null)
                ReloadAll();

            Report report = _currentReport;
            if (report == null)
                return false;

            if (PrintActionForTest != null)
            {
                PrintActionForTest(report);
                return true;
            }

            try
            {
                report.PrintSettings.ShowDialog = true;
                report.PrintPrepared();
                return true;
            }
            catch (Exception ex)
            {
                _lastErrorMessage = "Không thể in báo cáo: " + ex.Message;
                if (!SuppressErrorPopup)
                    Msg.Error(this, _lastErrorMessage);
                return false;
            }
        }

        public bool ExportExcel()
        {
            if (_accessDenied)
            {
                ApplyAccessDeniedState(true);
                return false;
            }
            string fileName = !string.IsNullOrWhiteSpace(_reportTitle) ? _reportTitle : "BaoCaoTuSinh";
            foreach (char invalid in System.IO.Path.GetInvalidFileNameChars())
                fileName = fileName.Replace(invalid, '_');
            return GridExcelExporter.Export(
                this,
                _grid,
                fileName,
                GridExportOutputForTest,
                msg => LastMessageForTest = msg);
        }

        private void ApplyAccessDeniedState(bool showPopup)
        {
            _accessDenied = true;
            _grid.Rows.Clear();
            _grid.Columns.Clear();
            ReplaceLoadedResult(null);
            ReplaceCurrentReport(null, null);
            _grid.Visible = false;
            _previewControl.Visible = false;
            _deniedLabel.Font = _bodyFont;
            _deniedLabel.Text = "Bạn không có quyền xem báo cáo này.";
            _deniedLabel.Visible = true;
            _deniedLabel.BringToFront();
            LastMessageForTest = _deniedLabel.Text;
            if (showPopup && !SuppressErrorPopup)
                Msg.Warning(this, _deniedLabel.Text);
        }

        private void UpdateNoteBarHeight()
        {
            if (!_noteBar.Visible)
                return;
            float s = _scale;
            int availW = Math.Max((int)(200 * s), (_noteBar.Width > 0 ? _noteBar.Width : 900) - _noteBar.Padding.Horizontal);
            System.Drawing.Size measured = TextRenderer.MeasureText(
                _noteLabel.Text ?? "",
                _noteFont,
                new System.Drawing.Size(availW, int.MaxValue),
                TextFormatFlags.WordBreak | TextFormatFlags.TextBoxControl);
            int desired = Math.Max((int)(26 * s), measured.Height + _noteBar.Padding.Vertical + (int)(4 * s));
            if (_noteBar.Height != desired)
                _noteBar.Height = desired;
        }

        private void OnThemeChanged(object sender, EventArgs e)
        {
            if (!IsDisposed)
                ApplyTheme(ThemeManager.Current);
        }

        public void ApplyTheme(ThemeTokens t)
        {
            if (t == null)
                return;
            _theme = t;
            BackColor = t.Background;
            ForeColor = t.Text;

            ThemeApplier.Apply(_topBar, t);
            _topBar.BackColor = t.Background;
            FilterGroup.Paint(_topBar);
            ApplyFiltersTheme(t);
            if (_templateFrame != null)
                _templateFrame.ApplyTheme(t, t.Background);

            ThemeApplier.ApplyButton(_btnLoad, t, "primary");
            ThemeApplier.ApplyButton(_btnPreview, t, _showingGrid ? null : "selected");
            ThemeApplier.ApplyButton(_btnGrid, t, _showingGrid ? "selected" : null);
            ThemeApplier.ApplyButton(_btnPrint, t, _btnPrint.Tag as string);
            ThemeApplier.ApplyButton(_btnExcel, t, _btnExcel.Tag as string);

            _noteBar.BackColor = t.Surface;
            _noteLabel.BackColor = t.Surface;
            _noteLabel.ForeColor = t.TextMuted;

            _deniedLabel.BackColor = t.Background;
            _deniedLabel.ForeColor = t.Danger;

            _contentHost.BackColor = t.Background;
            ThemeApplier.ApplyGrid(_grid, t);
            ApplyGridRowStyles(t);
            _topBar.Invalidate();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                ThemeManager.ThemeChanged -= OnThemeChanged;
                ReplaceCurrentReport(null, null);
                ReplaceLoadedResult(null);
                _bodyFont.Dispose();
                _boldFont.Dispose();
                _noteFont.Dispose();
                if (_gridMenu != null)
                {
                    _gridMenu.Dispose();
                    _gridMenu = null;
                }
            }
            base.Dispose(disposing);
        }

        // ------------------------------------------------------------------ Hỗ trợ selftest

        internal string ReportIdForTest { get { return _reportId; } }
        internal AutoReportContext ContextForTest { get { return _context; } }
        internal AutoReportResult LoadedResultForTest { get { return _loadedResult; } }
        internal Report CurrentReportForTest { get { return _currentReport; } }
        internal PrintJobData CurrentPrintJobForTest { get { return _currentPrintJob; } }
        internal PreviewControl PreviewControlForTest { get { return _previewControl; } }
        internal DataGridView GridForTest { get { return _grid; } }
        internal ComboBox TemplateComboForTest { get { return _cboTemplate; } }
        internal bool TemplateSelectorVisibleForTest { get { return _templateFrame != null && _templateFrame.Visible; } }
        internal bool NoteVisibleForTest { get { return _noteBar.Visible; } }
        internal string NoteTextForTest { get { return _noteLabel.Text; } }
        internal bool IsAccessDeniedForTest { get { return _accessDenied; } }
        internal int FilterCountForTest { get { return _filterEntries.Count; } }
        internal FlatButton LoadButtonForTest { get { return _btnLoad; } }
        internal FlatButton PreviewButtonForTest { get { return _btnPreview; } }
        internal FlatButton GridButtonForTest { get { return _btnGrid; } }
        internal FlatButton PrintButtonForTest { get { return _btnPrint; } }
        internal FlatButton ExportExcelButtonForTest { get { return _btnExcel; } }

        internal bool DispatchCmdKeyForTest(Keys keyData)
        {
            var m = new Message();
            return ProcessCmdKey(ref m, keyData);
        }
    }
}
