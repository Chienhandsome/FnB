using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using FastReport;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Controls;
using Kazuko_FnB.UI.Printing;

namespace Kazuko_FnB.UI
{
    /// <summary>
    /// Khung màn xem báo cáo SQL dùng chung (đợt B1):
    /// - Dải lọc dựng động từ SREPORT.PARAMS (DATE, LOOKUP, INT, CHECKBOX; kiểm tra MUSTINPUT).
    /// - Nút Tải dữ liệu (F5), Xem trước, Bảng dữ liệu, In, Xuất Excel (GridExcelExporter).
    /// - Xem trước và In dùng EmbeddedReportPreviewController + mẫu LASTTEMPLATEID qua PrintTemplateRepository.LoadReportTemplate.
    /// - Không chứa SQL; phần khung và lưới dùng ThemeTokens / ThemeManager.
    /// Phần cấu hình lưới, In và Xuất Excel đặt ở <c>ReportSqlView.Grid.cs</c>.
    /// </summary>
    internal sealed partial class ReportSqlView : Panel
    {
        private sealed class FilterFieldEntry
        {
            public SqlReportParamDefinition Definition;
            public Label CaptionLabel;
            public Control InputControl;
            public FieldFrame FrameControl;
        }

        private readonly UserSession _session;
        private readonly string _reportId;
        private readonly string _reportTitle;
        private readonly SqlReportService _service;
        private readonly EmbeddedReportPreviewController _reportController = new EmbeddedReportPreviewController();

        private readonly FlowLayoutPanel _topBar = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, WrapContents = true };
        private readonly Panel _noteBar = new Panel { Dock = DockStyle.Top, Visible = false };
        private readonly Label _noteLabel = new Label { Dock = DockStyle.Fill, AutoSize = false, TextAlign = ContentAlignment.MiddleLeft };
        private readonly Panel _contentHost = new Panel { Dock = DockStyle.Fill };
        private readonly DataGridView _grid = new DataGridView();
        private readonly Label _deniedLabel = new Label { Dock = DockStyle.Fill, AutoSize = false, TextAlign = ContentAlignment.MiddleCenter, Visible = false };

        private readonly FlatButton _btnLoad = new FlatButton { Text = "Tải dữ liệu (F5)", Tag = "primary" };
        private readonly FlatButton _btnPreview = new FlatButton { Text = "Xem trước" };
        private readonly FlatButton _btnGrid = new FlatButton { Text = "Bảng dữ liệu" };
        private readonly FlatButton _btnPrint = new FlatButton { Text = "In" };
        private readonly FlatButton _btnExcel = new FlatButton { Text = "Xuất Excel" };

        private readonly List<FilterFieldEntry> _filterFields = new List<FilterFieldEntry>();
        private readonly Font _bodyFont;
        private readonly Font _noteFont;
        private readonly float _scale;

        private ThemeTokens _theme = ThemeManager.Current;
        private SqlReportMetadata _metadata;
        private SqlReportDefinition _definition;
        private SqlReportResult _loadedResult;
        private string _lastDataErrorMessage;
        private bool _showingGrid;
        private bool _accessDenied;

        internal bool SuppressErrorPopup { get; set; }
        internal string LastWarningMessageForTest { get; private set; }
        internal string LastMessageForTest { get; private set; }
        internal int LoadCountForTest { get; private set; }
        internal IGridExportOutput GridExportOutputForTest { get; set; }
        internal Action<Report> PrintActionForTest { get; set; }

        public ReportSqlView(UserSession session, string reportId, string reportTitle)
        {
            if (session == null)
                throw new ArgumentNullException("session");

            _session = session;
            _reportId = (reportId ?? "").Trim();
            _reportTitle = (reportTitle ?? "").Trim();
            _service = new SqlReportService(session.DatabasePath);

            DoubleBuffered = true;
            _scale = DeviceDpi / 96f;
            _bodyFont = new Font(ThemeManager.BodyFontName, ThemeManager.BodyFontSize);
            _noteFont = new Font(ThemeManager.BodyFontName, ThemeManager.SmallFontSize, FontStyle.Italic);

            SqlReportRegistry.TryResolve(_reportId, out _definition);
            _accessDenied = _definition != null && !SqlReportService.CanAccessReport(_definition, _session);
            LoadMetadataSafe();

            ConfigureGrid();
            BuildTopBar();
            BuildNoteBar();

            _contentHost.Controls.Add(_reportController.PreviewControl);
            _contentHost.Controls.Add(_grid);
            _contentHost.Controls.Add(_deniedLabel);
            _grid.Visible = false;
            _reportController.PreviewControl.Visible = !_accessDenied;
            if (!_accessDenied)
                _reportController.PreviewControl.BringToFront();

            Controls.Add(_contentHost);
            Controls.Add(_noteBar);
            Controls.Add(_topBar);
            _contentHost.BringToFront();

            ThemeManager.ThemeChanged += OnThemeChanged;
            ApplyTheme(ThemeManager.Current);

            InitializeData();
        }

        private void LoadMetadataSafe()
        {
            try
            {
                _metadata = _service.LoadMetadata(_reportId);
            }
            catch (Exception ex)
            {
                _lastDataErrorMessage = "Không đọc được cấu hình tham số báo cáo: " + ex.Message;
                _metadata = new SqlReportMetadata
                {
                    ReportId = _reportId,
                    ReportName = _reportTitle,
                    Code = _definition != null ? _definition.Code : SqlReportCode.None
                };
                if (_definition != null)
                {
                    for (int i = 0; i < _definition.FallbackParams.Count; i++)
                        _metadata.Parameters.Add(_definition.FallbackParams[i].Clone());
                }
            }
        }

        private void BuildTopBar()
        {
            float s = _scale;
            _topBar.Padding = new Padding((int)(10 * s), (int)(6 * s), (int)(10 * s), (int)(6 * s));
            _topBar.Paint += delegate (object sender, PaintEventArgs e)
            {
                using (var pen = new Pen(Draw.StrongBorder(_theme)))
                    e.Graphics.DrawLine(pen, 0, _topBar.Height - 1, _topBar.Width, _topBar.Height - 1);
            };

            if (_metadata != null)
            {
                for (int i = 0; i < _metadata.Parameters.Count; i++)
                    AddFilterField(_metadata.Parameters[i], s);
            }

            ConfigureActionButton(_btnLoad, 128, s, delegate { ReloadAll(); });
            ConfigureActionButton(_btnPreview, 96, s, delegate { ShowPreviewMode(); });
            ConfigureActionButton(_btnGrid, 108, s, delegate { ShowGridMode(); });
            ConfigureActionButton(_btnPrint, 68, s, delegate { PrintCurrentReport(); });
            ConfigureActionButton(_btnExcel, 100, s, delegate { ExportExcel(); });

            _topBar.Controls.Add(_btnLoad);
            _topBar.Controls.Add(_btnPreview);
            _topBar.Controls.Add(_btnGrid);
            _topBar.Controls.Add(_btnPrint);
            _topBar.Controls.Add(_btnExcel);
        }

        private void BuildNoteBar()
        {
            float s = _scale;
            string note = _definition != null ? (_definition.ScreenNote ?? "").Trim() : "";
            _noteBar.Height = (int)(26 * s);
            _noteBar.Padding = new Padding((int)(12 * s), (int)(2 * s), (int)(12 * s), (int)(2 * s));
            _noteLabel.Font = _noteFont;
            _noteLabel.Tag = "muted";
            _noteLabel.Text = note;
            _noteBar.Controls.Add(_noteLabel);
            _noteBar.Visible = note.Length > 0;
            _noteBar.SizeChanged += delegate { UpdateNoteBarHeight(); };
            UpdateNoteBarHeight();
        }

        private void AddFilterField(SqlReportParamDefinition param, float s)
        {
            if (param == null)
                return;

            var entry = new FilterFieldEntry { Definition = param };
            string caption = (param.Label ?? param.Name ?? "").Trim();
            if (param.MustInput && caption.Length > 0 && !caption.EndsWith("*", StringComparison.Ordinal))
                caption += " *";

            if (param.ControlType == SqlReportParamControl.Checkbox)
            {
                var chk = new CheckBox
                {
                    Text = caption,
                    AutoSize = true,
                    Font = _bodyFont,
                    Margin = new Padding((int)(6 * s), (int)(7 * s), (int)(10 * s), (int)(3 * s))
                };
                entry.InputControl = chk;
                _topBar.Controls.Add(chk);
                _filterFields.Add(entry);
                return;
            }

            Label lbl = MakeFlowLabel(caption, s);
            entry.CaptionLabel = lbl;
            _topBar.Controls.Add(lbl);

            switch (param.ControlType)
            {
                case SqlReportParamControl.Date:
                    {
                        var dtBox = new DateBox(true);
                        dtBox.Inner.Font = _bodyFont;
                        dtBox.Size = new Size((int)(134 * s), (int)(32 * s));
                        dtBox.Margin = new Padding((int)(2 * s), (int)(3 * s), (int)(10 * s), (int)(3 * s));
                        entry.InputControl = dtBox;
                        entry.FrameControl = dtBox;
                        _topBar.Controls.Add(dtBox);
                        break;
                    }

                case SqlReportParamControl.Lookup:
                    {
                        var combo = new ComboBox
                        {
                            DropDownStyle = ComboBoxStyle.DropDownList,
                            FlatStyle = FlatStyle.Flat,
                            Font = _bodyFont
                        };
                        var frame = new FieldFrame(combo, 0);
                        frame.Size = new Size((int)(200 * s), (int)(32 * s));
                        frame.Margin = new Padding((int)(2 * s), (int)(3 * s), (int)(10 * s), (int)(3 * s));
                        entry.InputControl = combo;
                        entry.FrameControl = frame;
                        _topBar.Controls.Add(frame);
                        break;
                    }

                case SqlReportParamControl.Int:
                    {
                        var num = new NumberBox
                        {
                            DecimalPlaces = 0,
                            Minimum = -999999999m,
                            Maximum = 999999999m,
                            Font = _bodyFont,
                            Size = new Size((int)(110 * s), (int)(30 * s)),
                            Margin = new Padding((int)(2 * s), (int)(4 * s), (int)(10 * s), (int)(3 * s))
                        };
                        entry.InputControl = num;
                        _topBar.Controls.Add(num);
                        break;
                    }

                default:
                    {
                        var input = new InputBox
                        {
                            Size = new Size((int)(160 * s), (int)(32 * s)),
                            Margin = new Padding((int)(2 * s), (int)(3 * s), (int)(10 * s), (int)(3 * s))
                        };
                        input.Inner.Font = _bodyFont;
                        entry.InputControl = input;
                        _topBar.Controls.Add(input);
                        break;
                    }
            }

            _filterFields.Add(entry);
        }

        private void ConfigureActionButton(FlatButton btn, int minWidth, float s, EventHandler onClick)
        {
            btn.Font = _bodyFont;
            int w = Math.Max((int)(minWidth * s), TextRenderer.MeasureText(btn.Text, _bodyFont).Width + (int)(22 * s));
            btn.Size = new Size(w, (int)(32 * s));
            btn.Margin = new Padding((int)(2 * s), (int)(3 * s), (int)(6 * s), (int)(3 * s));
            btn.Click += onClick;
        }

        private Label MakeFlowLabel(string text, float s)
        {
            return new Label
            {
                Text = text,
                AutoSize = false,
                Size = new Size(TextRenderer.MeasureText(text, _bodyFont).Width + (int)(8 * s), (int)(34 * s)),
                TextAlign = ContentAlignment.MiddleLeft,
                Font = _bodyFont,
                Margin = new Padding((int)(4 * s), (int)(2 * s), 0, (int)(2 * s))
            };
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == Keys.F5)
            {
                ReloadAll();
                return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        private void InitializeData()
        {
            if (_accessDenied)
            {
                ApplyAccessDeniedState(false);
                return;
            }
            try
            {
                DateTime dbToday = _service.GetServerDate();
                DateTime firstOfMonth = new DateTime(dbToday.Year, dbToday.Month, 1);

                for (int i = 0; i < _filterFields.Count; i++)
                {
                    FilterFieldEntry f = _filterFields[i];
                    if (f.Definition.ControlType == SqlReportParamControl.Date)
                    {
                        var dtBox = f.InputControl as DateBox;
                        if (dtBox != null)
                        {
                            bool isFrom = (f.Definition.Name ?? "").IndexOf("From", StringComparison.OrdinalIgnoreCase) >= 0
                                || (f.Definition.Name ?? "").IndexOf("TuNgay", StringComparison.OrdinalIgnoreCase) >= 0;
                            dtBox.NullableValue = isFrom ? firstOfMonth : dbToday;
                        }
                    }
                    else if (f.Definition.ControlType == SqlReportParamControl.Lookup)
                    {
                        LoadLookupCombo(f, false);
                    }
                }
            }
            catch (Exception ex)
            {
                _lastDataErrorMessage = "Không khởi tạo được bộ lọc báo cáo: " + ex.Message;
                if (!SuppressErrorPopup)
                    Msg.Error(this, _lastDataErrorMessage);
                return;
            }

            // Chỉ tự tải lúc mở màn khi đủ tham số bắt buộc; màn cần chọn đối tượng (DC-KH / DC-NCC) chờ người dùng chọn.
            Dictionary<string, object> values;
            Dictionary<string, string> displays;
            CollectParamValues(out values, out displays);
            string missingErr;
            if (SqlReportService.ValidateRequiredParams(_metadata.Parameters, values, out missingErr))
                LoadReportDataCore(values, displays);
        }

        public void ReloadAll()
        {
            if (_accessDenied)
            {
                ApplyAccessDeniedState(true);
                return;
            }
            if (_reportController.IsBusy)
                return;

            try
            {
                for (int i = 0; i < _filterFields.Count; i++)
                {
                    if (_filterFields[i].Definition.ControlType == SqlReportParamControl.Lookup)
                        LoadLookupCombo(_filterFields[i], true);
                }
            }
            catch (Exception ex)
            {
                _lastDataErrorMessage = "Không làm mới được danh mục bộ lọc: " + ex.Message;
                if (!SuppressErrorPopup)
                    Msg.Error(this, _lastDataErrorMessage);
            }

            Dictionary<string, object> values;
            Dictionary<string, string> displays;
            CollectParamValues(out values, out displays);
            string validationError;
            if (!SqlReportService.ValidateRequiredParams(_metadata.Parameters, values, out validationError))
            {
                LastWarningMessageForTest = validationError;
                if (!SuppressErrorPopup)
                    Msg.Warning(this, validationError);
                return;
            }

            LastWarningMessageForTest = null;
            LoadReportDataCore(values, displays);
        }

        private void LoadLookupCombo(FilterFieldEntry field, bool preserveSelection)
        {
            var combo = field.InputControl as ComboBox;
            if (combo == null)
                return;

            var prev = preserveSelection ? (combo.SelectedItem as SqlReportLookupItem) : null;
            string prevId = prev == null ? "" : (prev.Id ?? "");

            List<SqlReportLookupItem> items = _service.LoadLookupItems(field.Definition.LookupTable);
            combo.Items.Clear();
            combo.Items.Add(new SqlReportLookupItem
            {
                Id = "",
                Name = field.Definition.MustInput ? "" : SqlReportRegistry.AllLookupLabel
            });
            for (int i = 0; i < items.Count; i++)
                combo.Items.Add(items[i]);

            int selectedIndex = 0;
            if (preserveSelection && prevId.Length > 0)
            {
                for (int i = 1; i < combo.Items.Count; i++)
                {
                    var item = combo.Items[i] as SqlReportLookupItem;
                    if (item != null && string.Equals(item.Id, prevId, StringComparison.OrdinalIgnoreCase))
                    {
                        selectedIndex = i;
                        break;
                    }
                }
            }
            combo.SelectedIndex = selectedIndex;
        }

        private void LoadReportDataCore(
            Dictionary<string, object> values,
            Dictionary<string, string> displays)
        {
            _lastDataErrorMessage = null;
            string displayTitle = !string.IsNullOrWhiteSpace(_reportTitle)
                ? _reportTitle
                : (_metadata != null ? _metadata.ReportName : "");

            var request = new SqlReportRequest
            {
                ReportId = _reportId,
                Code = _metadata != null ? _metadata.Code : SqlReportCode.None,
                ReportTitle = displayTitle
            };
            foreach (KeyValuePair<string, object> kv in values)
                request.ParamValues[kv.Key] = kv.Value;
            foreach (KeyValuePair<string, string> kv in displays)
                request.ParamDisplayTexts[kv.Key] = kv.Value;

            _reportController.RunLoad(
                this,
                _btnLoad,
                _session.DatabasePath,
                _reportId,
                displayTitle,
                delegate
                {
                    try
                    {
                        SqlReportResult next = _service.Execute(request, _session);
                        if (next.AccessDenied)
                        {
                            next.Dispose();
                            ApplyAccessDeniedState(true);
                            return null;
                        }
                        ReplaceLoadedResult(next);
                        PopulateGrid(next);
                        LoadCountForTest++;

                        CompanyPrintInfo company = FormPrintCoordinator.LoadCompanyInfoSafe(_session.DatabasePath);
                        string printedBy = string.IsNullOrWhiteSpace(_session.DisplayName)
                            ? (_session.UserName ?? "")
                            : _session.DisplayName;
                        return SqlReportPrintDataBuilder.Build(
                            next,
                            _metadata != null ? _metadata.Parameters : null,
                            values,
                            displays,
                            company,
                            printedBy);
                    }
                    catch (Exception ex)
                    {
                        _lastDataErrorMessage = "Không đọc được dữ liệu báo cáo: " + ex.Message;
                        if (!SuppressErrorPopup)
                            Msg.Error(this, _lastDataErrorMessage);
                        return null;
                    }
                },
                SuppressErrorPopup);
        }
    }
}
