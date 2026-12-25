using System;
using System.Collections.Generic;
using System.Drawing;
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
    /// Màn hình xem báo cáo tự sinh dùng chung (đợt B5 và tái dùng cho B6/B7):
    /// - Dải lọc dựng động từ SREPORT.FILTERCONFIG (ô khoảng ngày có nút chọn nhanh, ô khóa ngoại, ô cột chữ).
    /// - Ô chọn mẫu hiển thị từ SREPORTTEMPLATE (mặc định LASTTEMPLATEID); đổi mẫu đổi cột và dựng lại bản in.
    /// - Lưới DataGridView hiển thị đúng CONFIG mẫu (nhóm 1/2, tổng nhóm, tổng cộng, định dạng số/ngày).
    /// - Xem trước và In bằng mẫu FastReport dựng bằng code (<see cref="AutoReportPrintBuilder"/>), Xuất Excel, F5, Sao chép.
    /// Không chứa SQL hay tham chiếu tầng Data/Firebird; màu và cỡ chữ từ ThemeTokens / ThemeManager.
    /// </summary>
    internal sealed partial class AutoReportView : Panel
    {
        private readonly UserSession _session;
        private readonly string _reportId;
        private readonly string _reportTitle;
        private readonly AutoReportService _service;

        private readonly FlowLayoutPanel _topBar = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, WrapContents = true };
        private readonly Panel _noteBar = new Panel { Dock = DockStyle.Top, Visible = false };
        private readonly Label _noteLabel = new Label { Dock = DockStyle.Fill, AutoSize = false, TextAlign = ContentAlignment.MiddleLeft };
        private readonly Panel _contentHost = new Panel { Dock = DockStyle.Fill };
        private readonly PreviewControl _previewControl = new PreviewControl { Dock = DockStyle.Fill };
        private readonly DataGridView _grid = new DataGridView();
        private readonly Label _deniedLabel = new Label { Dock = DockStyle.Fill, AutoSize = false, TextAlign = ContentAlignment.MiddleCenter, Visible = false };

        private readonly FlatButton _btnLoad = new FlatButton { Text = "Tải dữ liệu (F5)", Tag = "primary" };
        private readonly FlatButton _btnPreview = new FlatButton { Text = "Xem trước" };
        private readonly FlatButton _btnGrid = new FlatButton { Text = "Bảng dữ liệu" };
        private readonly FlatButton _btnPrint = new FlatButton { Text = "In" };
        private readonly FlatButton _btnExcel = new FlatButton { Text = "Xuất Excel" };

        private readonly Font _bodyFont;
        private readonly Font _boldFont;
        private readonly Font _noteFont;
        private readonly float _scale;

        private ThemeTokens _theme = ThemeManager.Current;
        private AutoReportContext _context;
        private AutoReportResult _loadedResult;
        private Report _currentReport;
        private PrintJobData _currentPrintJob;
        private ThemedContextMenu _gridMenu;

        private Label _lblTemplate;
        private ComboBox _cboTemplate;
        private FieldFrame _templateFrame;
        private bool _suppressTemplateChange;
        private bool _showingGrid;
        private bool _isLoading;
        private bool _accessDenied;
        private string _lastErrorMessage;

        internal bool SuppressErrorPopup { get; set; }
        internal string LastMessageForTest { get; private set; }
        internal string LastErrorMessageForTest { get { return _lastErrorMessage; } }
        internal int LoadCountForTest { get; private set; }
        internal IGridExportOutput GridExportOutputForTest { get; set; }
        internal Action<Report> PrintActionForTest { get; set; }

        public AutoReportView(UserSession session, string reportId, string reportTitle, bool autoLoad = true)
        {
            _autoLoad = autoLoad;
            if (session == null)
                throw new ArgumentNullException("session");

            _session = session;
            _reportId = (reportId ?? "").Trim();
            _reportTitle = (reportTitle ?? "").Trim();
            _service = new AutoReportService(session.DatabasePath);

            DoubleBuffered = true;
            _scale = DeviceDpi / 96f;
            _bodyFont = new Font(ThemeManager.BodyFontName, ThemeManager.BodyFontSize);
            _boldFont = new Font(ThemeManager.BodyFontName, ThemeManager.BodyFontSize, FontStyle.Bold);
            _noteFont = new Font(ThemeManager.BodyFontName, ThemeManager.SmallFontSize, FontStyle.Italic);

            _accessDenied = !AutoReportService.CanViewReport(_session, _reportId);
            LoadContextSafe();

            ConfigureGrid();
            BuildTopBar();
            ApplyButtonRolesAndSizes();
            BuildNoteBar();

            _contentHost.Controls.Add(_previewControl);
            _contentHost.Controls.Add(_grid);
            _contentHost.Controls.Add(_deniedLabel);
            _grid.Visible = false;
            _previewControl.Visible = !_accessDenied;
            if (!_accessDenied)
                _previewControl.BringToFront();

            Controls.Add(_contentHost);
            Controls.Add(_noteBar);
            Controls.Add(_topBar);
            _contentHost.BringToFront();

            ThemeManager.ThemeChanged += OnThemeChanged;
            ApplyTheme(ThemeManager.Current);

            InitializeData();
        }

        private void LoadContextSafe()
        {
            try
            {
                _context = _service.LoadContext(_reportId);
            }
            catch (Exception ex)
            {
                _lastErrorMessage = "Không đọc được cấu hình báo cáo: " + UserError.Text(ex);
                _context = new AutoReportContext { ServerDate = ServerClock.Today };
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

            BuildFilterControls(s);
            BuildTemplateSelector(s);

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
            string note = (AutoReportRegistry.GetScreenNote(_reportId) ?? "").Trim();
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

        private void BuildTemplateSelector(float s)
        {
            _lblTemplate = MakeFlowLabel("Mẫu", s);
            _cboTemplate = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                FlatStyle = FlatStyle.Flat,
                Font = _bodyFont
            };
            _templateFrame = new FieldFrame(_cboTemplate, 0);
            _templateFrame.Size = new Size((int)(180 * s), (int)(32 * s));
            _templateFrame.Margin = new Padding((int)(2 * s), (int)(3 * s), (int)(10 * s), (int)(3 * s));

            _lblTemplate.Visible = false;
            _templateFrame.Visible = false;

            _cboTemplate.SelectedIndexChanged += delegate
            {
                if (_suppressTemplateChange)
                    return;
                ReloadAll();
            };

            FilterGroup.Add(_topBar, _lblTemplate, _templateFrame);
        }

        private void LoadTemplateSelector()
        {
            if (_cboTemplate == null || _context == null || _context.Definition == null)
                return;

            _suppressTemplateChange = true;
            try
            {
                _cboTemplate.Items.Clear();
                List<AutoReportTemplateInfo> templates = _context.Definition.Templates;
                string lastId = (_context.Definition.LastTemplateId ?? "").Trim();
                int defaultIdx = -1;

                for (int i = 0; i < templates.Count; i++)
                {
                    _cboTemplate.Items.Add(templates[i]);
                    if (lastId.Length > 0 && string.Equals(templates[i].Id, lastId, StringComparison.OrdinalIgnoreCase))
                        defaultIdx = i;
                }

                if (_cboTemplate.Items.Count > 0)
                    _cboTemplate.SelectedIndex = defaultIdx >= 0 ? defaultIdx : 0;

                bool showSelector = _cboTemplate.Items.Count > 1;
                _lblTemplate.Visible = showSelector;
                _templateFrame.Visible = showSelector;
            }
            finally
            {
                _suppressTemplateChange = false;
            }
        }

        private AutoReportTemplateInfo GetSelectedTemplate()
        {
            var selected = _cboTemplate != null ? (_cboTemplate.SelectedItem as AutoReportTemplateInfo) : null;
            if (selected != null)
                return selected;
            return _context != null && _context.Definition != null ? _context.Definition.DefaultTemplate : null;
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
                InitializeFilterDefaults();
                LoadTemplateSelector();
            }
            catch (Exception ex)
            {
                _lastErrorMessage = "Không khởi tạo được bộ lọc báo cáo: " + UserError.Text(ex);
                if (!SuppressErrorPopup)
                    Msg.Error(this, _lastErrorMessage);
                return;
            }

            if (_autoLoad)
                ReloadAll();
        }

        public void ReloadAll()
        {
            if (_parametersOnly || _holdReload)
                return;
            if (_accessDenied)
            {
                ApplyAccessDeniedState(true);
                return;
            }
            if (_isLoading)
                return;

            _isLoading = true;
            bool oldEnabled = _btnLoad.Enabled;
            Cursor oldCursor = Cursor;
            try
            {
                _btnLoad.Enabled = false;
                Cursor = Cursors.WaitCursor;
                _lastErrorMessage = null;

                RefreshLookupFilterLists();
                Dictionary<string, AutoReportFilterValue> filterValues = CollectFilterValues();
                string effectiveTitle = !string.IsNullOrWhiteSpace(_reportTitle)
                    ? _reportTitle
                    : (_context != null && _context.Definition != null ? _context.Definition.ReportName : "");

                AutoReportResult result = _service.Execute(
                    _context,
                    GetSelectedTemplate(),
                    filterValues,
                    effectiveTitle,
                    _session);

                if (result.AccessDenied)
                {
                    result.Dispose();
                    ApplyAccessDeniedState(true);
                    return;
                }
                if (!string.IsNullOrEmpty(result.ErrorMessage))
                {
                    _lastErrorMessage = result.ErrorMessage;
                    result.Dispose();
                    if (!SuppressErrorPopup)
                        Msg.Error(this, _lastErrorMessage);
                    return;
                }

                ReplaceLoadedResult(result);
                PopulateGrid(result);
                PrepareEmbeddedPreview(result);
                LoadCountForTest++;
            }
            catch (Exception ex)
            {
                _lastErrorMessage = "Không tải được dữ liệu báo cáo: " + UserError.Text(ex);
                if (!SuppressErrorPopup)
                    Msg.Error(this, _lastErrorMessage);
            }
            finally
            {
                if (!IsDisposed)
                {
                    _btnLoad.Enabled = oldEnabled;
                    Cursor = oldCursor;
                }
                _isLoading = false;
            }
        }

        private void PrepareEmbeddedPreview(AutoReportResult result)
        {
            CompanyPrintInfo company = FormPrintCoordinator.LoadCompanyInfoSafe(_session.DatabasePath);
            string printedBy = string.IsNullOrWhiteSpace(_session.DisplayName)
                ? (_session.UserName ?? "")
                : _session.DisplayName;

            Report prepared;
            PrintJobData job;
            string prepErr;
            if (!AutoReportPrintBuilder.TryBuildAndPrepare(result, company, printedBy, out prepared, out job, out prepErr))
            {
                _lastErrorMessage = prepErr;
                ReplaceCurrentReport(null, null);
                if (!SuppressErrorPopup)
                    Msg.Error(this, prepErr);
                return;
            }

            ReplaceCurrentReport(prepared, job);
        }

        private void ReplaceCurrentReport(Report nextReport, PrintJobData nextJob)
        {
            Report oldReport = _currentReport;
            PrintJobData oldJob = _currentPrintJob;
            _currentReport = null;
            _currentPrintJob = null;

            if (oldReport != null)
            {
                if (ReferenceEquals(oldReport.Preview, _previewControl))
                    oldReport.Preview = null;
                try { oldReport.Dispose(); } catch { }
            }
            if (oldJob != null)
            {
                try { oldJob.Dispose(); } catch { }
            }

            _currentReport = nextReport;
            _currentPrintJob = nextJob;

            if (nextReport != null && !_previewControl.IsDisposed)
            {
                nextReport.Preview = _previewControl;
                nextReport.ShowPrepared();
            }
        }

        private void ReplaceLoadedResult(AutoReportResult next)
        {
            AutoReportResult old = _loadedResult;
            _loadedResult = next;
            if (old != null && !ReferenceEquals(old, next))
                old.Dispose();
        }
    }
}
