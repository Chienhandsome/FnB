using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Controls;

namespace Kazuko_FnB.UI
{
    /// <summary>
    /// Phần ô chọn mẫu in (chỉ liệt kê mẫu có nội dung TEMPLATE khác rỗng, mặc định LASTTEMPLATEID)
    /// và khởi tạo giá trị mặc định cho bộ lọc DATE không bắt buộc / INT (Tháng, Năm) của <see cref="ReportSqlView"/>.
    /// </summary>
    internal sealed partial class ReportSqlView
    {
        private Label _lblTemplate;
        private ComboBox _cboTemplate;
        private FieldFrame _templateFrame;
        private bool _suppressTemplateChange;
        private bool _templateListHasLastDefault;
        private bool _userSelectedTemplate;
        private readonly List<PrintTemplateRecord> _reportTemplates = new List<PrintTemplateRecord>();

        private void BuildTemplateSelector(float s)
        {
            _lblTemplate = MakeFlowLabel("Mẫu in", s);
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
                _userSelectedTemplate = true;
                ReloadAll();
            };

            _topBar.Controls.Add(_lblTemplate);
            _topBar.Controls.Add(_templateFrame);
        }

        private void LoadTemplateSelector()
        {
            if (_cboTemplate == null)
                return;

            _suppressTemplateChange = true;
            try
            {
                _reportTemplates.Clear();
                _cboTemplate.Items.Clear();
                _templateListHasLastDefault = false;
                _userSelectedTemplate = false;

                List<PrintTemplateRecord> loaded;
                try
                {
                    loaded = _service.LoadReportTemplates(_reportId);
                }
                catch
                {
                    loaded = new List<PrintTemplateRecord>();
                }

                string lastId = _metadata != null ? (_metadata.LastTemplateId ?? "").Trim() : "";
                int defaultIdx = -1;
                for (int i = 0; i < loaded.Count; i++)
                {
                    PrintTemplateRecord tpl = loaded[i];
                    if (tpl == null)
                        continue;
                    _reportTemplates.Add(tpl);
                    _cboTemplate.Items.Add(tpl);
                    if (lastId.Length > 0 && string.Equals(tpl.Id, lastId, StringComparison.OrdinalIgnoreCase))
                    {
                        defaultIdx = _cboTemplate.Items.Count - 1;
                        _templateListHasLastDefault = true;
                    }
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

        private PrintTemplateRecord GetSelectedTemplate()
        {
            if (_cboTemplate == null || _cboTemplate.SelectedItem == null)
                return null;
            if (!_userSelectedTemplate && !_templateListHasLastDefault)
                return null;
            return _cboTemplate.SelectedItem as PrintTemplateRecord;
        }

        private void ConfigureIntFilterControl(NumberBox num, SqlReportParamDefinition param)
        {
            if (num == null || param == null)
                return;
            string name = (param.Name ?? "").Trim();
            if (string.Equals(name, "@MONTH", StringComparison.OrdinalIgnoreCase))
            {
                num.ThousandsSeparator = false;
                num.Minimum = 0m;
                num.Maximum = 12m;
                num.Size = new Size((int)(78 * _scale), (int)(30 * _scale));
            }
            else if (string.Equals(name, "@YEAR", StringComparison.OrdinalIgnoreCase))
            {
                num.ThousandsSeparator = false;
                num.Minimum = 0m;
                num.Maximum = 9999m;
                num.Size = new Size((int)(90 * _scale), (int)(30 * _scale));
            }
        }

        private void InitializeFilterFieldDefaults(DateTime dbToday, DateTime firstOfMonth)
        {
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
                else if (f.Definition.ControlType == SqlReportParamControl.Int)
                {
                    var num = f.InputControl as NumberBox;
                    if (num != null)
                    {
                        string name = (f.Definition.Name ?? "").Trim();
                        if (string.Equals(name, "@MONTH", StringComparison.OrdinalIgnoreCase))
                            num.Value = dbToday.Month;
                        else if (string.Equals(name, "@YEAR", StringComparison.OrdinalIgnoreCase))
                            num.Value = dbToday.Year;
                    }
                }
            }
        }

        private void ApplyTemplateSelectorTheme(ThemeTokens t)
        {
            if (_templateFrame != null)
                _templateFrame.ApplyTheme(t, t.Background);
        }

        // ------------------------------------------------------------------ Hỗ trợ selftest

        internal ComboBox TemplateComboForTest { get { return _cboTemplate; } }
        internal bool TemplateSelectorVisibleForTest { get { return _templateFrame != null && _templateFrame.Visible; } }
        internal IList<PrintTemplateRecord> ReportTemplatesForTest { get { return _reportTemplates.AsReadOnly(); } }
    }
}
