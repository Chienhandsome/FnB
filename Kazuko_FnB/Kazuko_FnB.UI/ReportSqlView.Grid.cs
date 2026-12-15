using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.Windows.Forms;
using FastReport;
using FastReport.Preview;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Controls;
using Kazuko_FnB.UI.Printing;

namespace Kazuko_FnB.UI
{
    /// <summary>
    /// Phần cấu hình lưới dữ liệu, chuyển chế độ Xem trước / Bảng dữ liệu, In, Xuất Excel
    /// và các thuộc tính hỗ trợ selftest của <see cref="ReportSqlView"/>.
    /// </summary>
    internal sealed partial class ReportSqlView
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
        }

        private void PopulateGrid(SqlReportResult result)
        {
            _grid.SuspendLayout();
            try
            {
                _grid.Rows.Clear();
                _grid.Columns.Clear();
                if (result == null || result.Table == null)
                    return;

                DataTable table = result.Table;
                var orderedCols = new List<SqlReportColumnMeta>();
                var added = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                if (result.Columns != null)
                {
                    for (int i = 0; i < result.Columns.Count; i++)
                    {
                        SqlReportColumnMeta m = result.Columns[i];
                        if (m != null && table.Columns.Contains(m.ColumnName) && added.Add(m.ColumnName) && !m.ExcludeFromGrid)
                            orderedCols.Add(m);
                    }
                }
                for (int i = 0; i < table.Columns.Count; i++)
                {
                    DataColumn dc = table.Columns[i];
                    if (added.Add(dc.ColumnName))
                    {
                        orderedCols.Add(new SqlReportColumnMeta
                        {
                            ColumnName = dc.ColumnName,
                            HeaderText = dc.ColumnName,
                            IsDecimal = dc.DataType == typeof(decimal),
                            IsDate = dc.DataType == typeof(DateTime)
                        });
                    }
                }

                for (int i = 0; i < orderedCols.Count; i++)
                {
                    SqlReportColumnMeta m = orderedCols[i];
                    var col = new DataGridViewTextBoxColumn
                    {
                        Name = m.ColumnName,
                        HeaderText = string.IsNullOrWhiteSpace(m.HeaderText) ? m.ColumnName : m.HeaderText,
                        Visible = !m.IsHidden,
                        ReadOnly = true,
                        SortMode = DataGridViewColumnSortMode.NotSortable
                    };
                    if (m.IsDecimal)
                    {
                        col.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
                        col.DefaultCellStyle.Format = "#,##0.##";
                        col.DefaultCellStyle.FormatProvider = ViCulture;
                    }
                    else if (m.IsDateTime)
                    {
                        col.DefaultCellStyle.Format = "dd/MM/yyyy HH:mm";
                        col.DefaultCellStyle.FormatProvider = CultureInfo.InvariantCulture;
                    }
                    else if (m.IsDate)
                    {
                        col.DefaultCellStyle.Format = "dd/MM/yyyy";
                        col.DefaultCellStyle.FormatProvider = CultureInfo.InvariantCulture;
                    }
                    _grid.Columns.Add(col);
                }

                for (int r = 0; r < table.Rows.Count; r++)
                {
                    DataRow srcRow = table.Rows[r];
                    var values = new object[orderedCols.Count];
                    for (int c = 0; c < orderedCols.Count; c++)
                    {
                        object v = srcRow[orderedCols[c].ColumnName];
                        values[c] = v is DBNull ? null : v;
                    }
                    _grid.Rows.Add(values);
                }

                _grid.AutoResizeColumns(DataGridViewAutoSizeColumnsMode.DisplayedCells);
            }
            finally
            {
                _grid.ResumeLayout();
            }
        }

        private void CollectParamValues(
            out Dictionary<string, object> values,
            out Dictionary<string, string> displays)
        {
            values = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);
            displays = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

            for (int i = 0; i < _filterFields.Count; i++)
            {
                FilterFieldEntry f = _filterFields[i];
                string name = f.Definition.Name;
                if (string.IsNullOrWhiteSpace(name))
                    continue;

                switch (f.Definition.ControlType)
                {
                    case SqlReportParamControl.Date:
                        {
                            var dtBox = f.InputControl as DateBox;
                            DateTime? v = dtBox == null ? null : dtBox.NullableValue;
                            values[name] = v.HasValue ? (object)v.Value.Date : null;
                            displays[name] = v.HasValue ? v.Value.Date.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture) : "";
                            break;
                        }

                    case SqlReportParamControl.Lookup:
                        {
                            var cbo = f.InputControl as ComboBox;
                            var selected = cbo == null ? null : (cbo.SelectedItem as SqlReportLookupItem);
                            string id = selected == null ? "" : (selected.Id ?? "");
                            string text = selected == null ? "" : (selected.Name ?? "");
                            values[name] = id;
                            displays[name] = id.Length == 0 ? SqlReportRegistry.AllLookupLabel : text;
                            break;
                        }

                    case SqlReportParamControl.Int:
                        {
                            var num = f.InputControl as NumberBox;
                            int intVal = num == null ? 0 : Convert.ToInt32(num.Value, CultureInfo.InvariantCulture);
                            values[name] = intVal;
                            displays[name] = intVal.ToString(CultureInfo.InvariantCulture);
                            break;
                        }

                    case SqlReportParamControl.Checkbox:
                        {
                            var chk = f.InputControl as CheckBox;
                            bool b = chk != null && chk.Checked;
                            values[name] = b;
                            displays[name] = b ? "Có" : "Không";
                            break;
                        }

                    default:
                        {
                            var box = f.InputControl as InputBox;
                            string s = box == null ? "" : (box.Text ?? "").Trim();
                            values[name] = s;
                            displays[name] = s;
                            break;
                        }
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
            _reportController.PreviewControl.Visible = true;
            _reportController.PreviewControl.BringToFront();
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
            _reportController.PreviewControl.Visible = false;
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
            if (_reportController.CurrentReport == null)
                ReloadAll();

            Report report = _reportController.CurrentReport;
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
                _lastDataErrorMessage = "Không thể in báo cáo: " + ex.Message;
                if (!SuppressErrorPopup)
                    Msg.Error(this, _lastDataErrorMessage);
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
            string defaultFile = _definition != null && !string.IsNullOrWhiteSpace(_definition.DefaultFileName)
                ? _definition.DefaultFileName
                : "BaoCao";
            return GridExcelExporter.Export(
                this,
                _grid,
                defaultFile,
                GridExportOutputForTest,
                msg => LastMessageForTest = msg);
        }

        private void ApplyAccessDeniedState(bool showPopup)
        {
            _accessDenied = true;
            _grid.Rows.Clear();
            _grid.Columns.Clear();
            ReplaceLoadedResult(null);
            _grid.Visible = false;
            _reportController.PreviewControl.Visible = false;
            _deniedLabel.Font = _bodyFont;
            _deniedLabel.Text = SqlReportRegistry.NoViewCostPermissionMessage;
            _deniedLabel.Visible = true;
            _deniedLabel.BringToFront();
            LastWarningMessageForTest = SqlReportRegistry.NoViewCostPermissionMessage;
            LastMessageForTest = SqlReportRegistry.NoViewCostPermissionMessage;
            if (showPopup && !SuppressErrorPopup)
                Msg.Warning(this, SqlReportRegistry.NoViewCostPermissionMessage);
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

        private void ReplaceLoadedResult(SqlReportResult next)
        {
            SqlReportResult old = _loadedResult;
            _loadedResult = next;
            if (old != null && !ReferenceEquals(old, next))
                old.Dispose();
        }

        // ------------------------------------------------------------------ Hỗ trợ selftest

        internal string ReportIdForTest { get { return _reportId; } }
        internal SqlReportMetadata MetadataForTest { get { return _metadata; } }
        internal SqlReportResult LoadedResultForTest { get { return _loadedResult; } }
        internal PreviewControl PreviewControlForTest { get { return _reportController.PreviewControl; } }
        internal Report CurrentReportForTest { get { return _reportController.CurrentReport; } }
        internal DataGridView GridForTest { get { return _grid; } }
        internal FlatButton LoadButtonForTest { get { return _btnLoad; } }
        internal FlatButton PreviewButtonForTest { get { return _btnPreview; } }
        internal FlatButton GridButtonForTest { get { return _btnGrid; } }
        internal FlatButton PrintButtonForTest { get { return _btnPrint; } }
        internal FlatButton ExportExcelButtonForTest { get { return _btnExcel; } }
        internal string LastErrorMessageForTest { get { return _reportController.LastErrorMessage ?? _lastDataErrorMessage; } }
        internal bool NoteVisibleForTest { get { return _noteBar.Visible; } }
        internal string NoteTextForTest { get { return _noteLabel.Text; } }
        internal bool IsAccessDeniedForTest { get { return _accessDenied; } }
        internal Label AccessDeniedLabelForTest { get { return _deniedLabel; } }

        internal EmbeddedReportTemplateLoader TemplateLoaderForTest
        {
            get { return _reportController.TemplateLoaderForTest; }
            set { _reportController.TemplateLoaderForTest = value; }
        }

        internal List<string> GetFilterParamNamesForTest()
        {
            var names = new List<string>(_filterFields.Count);
            for (int i = 0; i < _filterFields.Count; i++)
                names.Add(_filterFields[i].Definition.Name);
            return names;
        }

        internal List<string> GetFilterLabelsForTest()
        {
            var labels = new List<string>(_filterFields.Count);
            for (int i = 0; i < _filterFields.Count; i++)
            {
                FilterFieldEntry f = _filterFields[i];
                if (f.CaptionLabel != null)
                    labels.Add(f.CaptionLabel.Text ?? "");
                else if (f.InputControl != null)
                    labels.Add(f.InputControl.Text ?? "");
            }
            return labels;
        }

        internal Control FindFilterControlForTest(string paramName)
        {
            for (int i = 0; i < _filterFields.Count; i++)
            {
                if (string.Equals(_filterFields[i].Definition.Name, paramName, StringComparison.OrdinalIgnoreCase))
                    return _filterFields[i].InputControl;
            }
            return null;
        }

        internal bool SelectLookupByIdForTest(string paramName, string id)
        {
            var combo = FindFilterControlForTest(paramName) as ComboBox;
            if (combo == null)
                return false;
            string target = (id ?? "").Trim();
            for (int i = 0; i < combo.Items.Count; i++)
            {
                var item = combo.Items[i] as SqlReportLookupItem;
                if (item != null && string.Equals(item.Id ?? "", target, StringComparison.OrdinalIgnoreCase))
                {
                    combo.SelectedIndex = i;
                    return true;
                }
            }
            return false;
        }

        internal bool DispatchCmdKeyForTest(Keys keyData)
        {
            var m = new Message();
            return ProcessCmdKey(ref m, keyData);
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
            for (int i = 0; i < _filterFields.Count; i++)
            {
                FilterFieldEntry f = _filterFields[i];
                if (f.FrameControl != null)
                    f.FrameControl.ApplyTheme(t, t.Background);
                else if (f.InputControl is InputBox)
                    ThemeApplier.ApplyInput((InputBox)f.InputControl, t, t.Background, Draw.StrongBorder(t));
            }
            ApplyDateRangeMenuTheme(t);
            ApplyTemplateSelectorTheme(t);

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
            _topBar.Invalidate();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                ThemeManager.ThemeChanged -= OnThemeChanged;
                _reportController.Dispose();
                ReplaceLoadedResult(null);
                _bodyFont.Dispose();
                _noteFont.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
