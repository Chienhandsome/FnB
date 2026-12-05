using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Controls;

namespace Kazuko_FnB.UI
{
    /// <summary>
    /// Phần dựng và thu thập các ô lọc động từ SREPORT.FILTERCONFIG cho <see cref="AutoReportView"/>:
    /// khoảng ngày (kèm nút chọn nhanh Hôm nay / Tuần này / Tháng này / Năm nay / 7..90 ngày gần nhất),
    /// khóa ngoại (ID/NAME), cột chữ (DISTINCT NAME) và ô bị tắt khi không tìm thấy bảng trong câu SQL.
    /// </summary>
    internal sealed partial class AutoReportView
    {
        private sealed class FilterUiEntry
        {
            public AutoReportFilterField Field;
            public ComboBox PresetCombo;
            public FieldFrame PresetFrame;
            public DateBox FromBox;
            public DateBox ToBox;
            public ComboBox ChoiceCombo;
            public FieldFrame ChoiceFrame;
            public InputBox TextBox;
            public bool SuppressDateSync;
        }

        private readonly List<FilterUiEntry> _filterEntries = new List<FilterUiEntry>();

        private void BuildFilterControls(float s)
        {
            if (_context == null || _context.Filters.Count == 0)
                return;

            for (int i = 0; i < _context.Filters.Count; i++)
            {
                AutoReportFilterField field = _context.Filters[i];
                var entry = new FilterUiEntry { Field = field };

                if (!field.IsResolved)
                {
                    AddDisabledFilter(entry, s);
                }
                else if (field.Kind == AutoReportFilterKind.DateRange)
                {
                    AddDateRangeFilter(entry, s);
                }
                else if (field.Kind == AutoReportFilterKind.TextInput)
                {
                    AddTextInputFilter(entry, s);
                }
                else
                {
                    AddChoiceFilter(entry, s);
                }

                _filterEntries.Add(entry);
            }
        }

        private void AddDateRangeFilter(FilterUiEntry entry, float s)
        {
            string caption = string.IsNullOrWhiteSpace(entry.Field.Label) ? "Ngày" : entry.Field.Label.Trim();
            Label captionLabel = MakeFlowLabel(caption, s);

            var cboPreset = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                FlatStyle = FlatStyle.Flat,
                Font = _bodyFont
            };
            IList<AutoReportDatePresetOption> options = AutoReportDatePresets.AllOptions;
            for (int i = 0; i < options.Count; i++)
                cboPreset.Items.Add(options[i]);

            var presetFrame = new FieldFrame(cboPreset, 0);
            presetFrame.Size = new Size((int)(148 * s), (int)(32 * s));
            presetFrame.Margin = new Padding((int)(2 * s), (int)(3 * s), (int)(6 * s), (int)(3 * s));

            var fromBox = new DateBox(true);
            fromBox.Inner.Font = _bodyFont;
            fromBox.Size = new Size((int)(126 * s), (int)(32 * s));
            fromBox.Margin = new Padding((int)(2 * s), (int)(3 * s), (int)(6 * s), (int)(3 * s));

            var toBox = new DateBox(true);
            toBox.Inner.Font = _bodyFont;
            toBox.Size = new Size((int)(126 * s), (int)(32 * s));
            toBox.Margin = new Padding((int)(2 * s), (int)(3 * s), (int)(10 * s), (int)(3 * s));

            cboPreset.SelectedIndexChanged += delegate
            {
                if (entry.SuppressDateSync)
                    return;
                var opt = cboPreset.SelectedItem as AutoReportDatePresetOption;
                if (opt == null || opt.Preset == AutoReportDatePreset.Custom)
                    return;

                DateTime refDate = _context != null ? _context.ServerDate : DateTime.Today;
                DateTime fromD, toD;
                AutoReportDatePresets.ComputeRange(opt.Preset, refDate, out fromD, out toD);
                entry.SuppressDateSync = true;
                try
                {
                    fromBox.NullableValue = fromD;
                    toBox.NullableValue = toD;
                }
                finally
                {
                    entry.SuppressDateSync = false;
                }
            };

            EventHandler onManualDate = delegate
            {
                if (entry.SuppressDateSync)
                    return;
                entry.SuppressDateSync = true;
                try
                {
                    SelectPresetOption(cboPreset, AutoReportDatePreset.Custom);
                }
                finally
                {
                    entry.SuppressDateSync = false;
                }
            };
            fromBox.ValueChanged += onManualDate;
            toBox.ValueChanged += onManualDate;

            entry.PresetCombo = cboPreset;
            entry.PresetFrame = presetFrame;
            entry.FromBox = fromBox;
            entry.ToBox = toBox;

            FilterGroup.Add(_topBar, captionLabel, presetFrame);
            FilterGroup.Add(_topBar, MakeFlowLabel("Từ", s), fromBox);
            FilterGroup.Add(_topBar, MakeFlowLabel("Đến", s), toBox);
        }

        private void AddChoiceFilter(FilterUiEntry entry, float s)
        {
            string caption = string.IsNullOrWhiteSpace(entry.Field.Label) ? entry.Field.ColumnName : entry.Field.Label.Trim();
            Label captionLabel = MakeFlowLabel(caption, s);

            var combo = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                FlatStyle = FlatStyle.Flat,
                Font = _bodyFont
            };
            var frame = new FieldFrame(combo, 0);
            frame.Size = new Size((int)(185 * s), (int)(32 * s));
            frame.Margin = new Padding((int)(2 * s), (int)(3 * s), (int)(10 * s), (int)(3 * s));

            entry.ChoiceCombo = combo;
            entry.ChoiceFrame = frame;

            FilterGroup.Add(_topBar, captionLabel, frame);
        }

        private void AddTextInputFilter(FilterUiEntry entry, float s)
        {
            string caption = string.IsNullOrWhiteSpace(entry.Field.Label) ? entry.Field.ColumnName : entry.Field.Label.Trim();
            Label captionLabel = MakeFlowLabel(caption, s);

            var input = new InputBox
            {
                Size = new Size((int)(160 * s), (int)(32 * s)),
                Margin = new Padding((int)(2 * s), (int)(3 * s), (int)(10 * s), (int)(3 * s))
            };
            input.Inner.Font = _bodyFont;

            entry.TextBox = input;
            FilterGroup.Add(_topBar, captionLabel, input);
        }

        private void AddDisabledFilter(FilterUiEntry entry, float s)
        {
            string caption = string.IsNullOrWhiteSpace(entry.Field.Label) ? entry.Field.ColId : entry.Field.Label.Trim();
            Label captionLabel = MakeFlowLabel(caption, s);

            var combo = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                FlatStyle = FlatStyle.Flat,
                Font = _bodyFont,
                Enabled = false
            };
            var frame = new FieldFrame(combo, 0);
            frame.Size = new Size((int)(160 * s), (int)(32 * s));
            frame.Margin = new Padding((int)(2 * s), (int)(3 * s), (int)(10 * s), (int)(3 * s));
            frame.Enabled = false;

            entry.ChoiceCombo = combo;
            entry.ChoiceFrame = frame;
            FilterGroup.Add(_topBar, captionLabel, frame);
        }

        private void InitializeFilterDefaults()
        {
            DateTime serverDate = _context != null ? _context.ServerDate : DateTime.Today;
            for (int i = 0; i < _filterEntries.Count; i++)
            {
                FilterUiEntry entry = _filterEntries[i];
                if (!entry.Field.IsResolved)
                    continue;

                if (entry.Field.Kind == AutoReportFilterKind.DateRange && entry.PresetCombo != null)
                {
                    AutoReportDatePreset defPreset = AutoReportDatePresets.ParseOrDefault(entry.Field.DefaultValue);
                    DateTime fromD, toD;
                    AutoReportDatePresets.ComputeRange(defPreset, serverDate, out fromD, out toD);
                    entry.SuppressDateSync = true;
                    try
                    {
                        SelectPresetOption(entry.PresetCombo, defPreset);
                        entry.FromBox.NullableValue = fromD;
                        entry.ToBox.NullableValue = toD;
                    }
                    finally
                    {
                        entry.SuppressDateSync = false;
                    }
                }
                else if (entry.ChoiceCombo != null)
                {
                    LoadChoiceCombo(entry, false);
                }
            }
        }

        private void RefreshLookupFilterLists()
        {
            for (int i = 0; i < _filterEntries.Count; i++)
            {
                FilterUiEntry entry = _filterEntries[i];
                if (entry.Field.IsResolved && entry.ChoiceCombo != null)
                    LoadChoiceCombo(entry, true);
            }
        }

        private void LoadChoiceCombo(FilterUiEntry entry, bool preserveSelection)
        {
            ComboBox combo = entry.ChoiceCombo;
            var prev = preserveSelection ? (combo.SelectedItem as SqlReportLookupItem) : null;
            string prevId = prev == null ? "" : (prev.Id ?? "");

            List<SqlReportLookupItem> items = _service.LoadFilterItems(entry.Field);
            combo.Items.Clear();
            combo.Items.Add(new SqlReportLookupItem { Id = "", Name = AutoReportRegistry.AllLookupLabel });
            for (int i = 0; i < items.Count; i++)
                combo.Items.Add(items[i]);

            int selectedIdx = 0;
            if (preserveSelection && prevId.Length > 0)
            {
                for (int i = 1; i < combo.Items.Count; i++)
                {
                    var li = combo.Items[i] as SqlReportLookupItem;
                    if (li != null && string.Equals(li.Id, prevId, StringComparison.OrdinalIgnoreCase))
                    {
                        selectedIdx = i;
                        break;
                    }
                }
            }
            combo.SelectedIndex = selectedIdx;
        }

        private Dictionary<string, AutoReportFilterValue> CollectFilterValues()
        {
            var map = new Dictionary<string, AutoReportFilterValue>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < _filterEntries.Count; i++)
            {
                FilterUiEntry entry = _filterEntries[i];
                if (!entry.Field.IsResolved)
                    continue;

                if (entry.Field.Kind == AutoReportFilterKind.DateRange)
                {
                    DateTime? from = entry.FromBox != null ? entry.FromBox.NullableValue : null;
                    DateTime? to = entry.ToBox != null ? entry.ToBox.NullableValue : null;
                    map[entry.Field.ColId] = new AutoReportFilterValue
                    {
                        ColId = entry.Field.ColId,
                        DateFrom = from,
                        DateTo = to,
                        DisplayText = (from.HasValue ? from.Value.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture) : "")
                            + " - "
                            + (to.HasValue ? to.Value.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture) : "")
                    };
                }
                else if (entry.Field.Kind == AutoReportFilterKind.TextInput && entry.TextBox != null)
                {
                    string txt = (entry.TextBox.Text ?? "").Trim();
                    map[entry.Field.ColId] = new AutoReportFilterValue
                    {
                        ColId = entry.Field.ColId,
                        SelectedValue = txt,
                        DisplayText = txt
                    };
                }
                else if (entry.ChoiceCombo != null)
                {
                    var selected = entry.ChoiceCombo.SelectedItem as SqlReportLookupItem;
                    string id = selected == null ? "" : (selected.Id ?? "");
                    string name = selected == null ? "" : (selected.Name ?? "");
                    map[entry.Field.ColId] = new AutoReportFilterValue
                    {
                        ColId = entry.Field.ColId,
                        SelectedValue = id,
                        DisplayText = id.Length == 0 ? AutoReportRegistry.AllLookupLabel : name
                    };
                }
            }
            return map;
        }

        private void ApplyFiltersTheme(ThemeTokens t)
        {
            for (int i = 0; i < _filterEntries.Count; i++)
            {
                FilterUiEntry e = _filterEntries[i];
                if (e.PresetFrame != null) e.PresetFrame.ApplyTheme(t, t.Background);
                if (e.FromBox != null) e.FromBox.ApplyTheme(t, t.Background);
                if (e.ToBox != null) e.ToBox.ApplyTheme(t, t.Background);
                if (e.ChoiceFrame != null) e.ChoiceFrame.ApplyTheme(t, t.Background);
                if (e.TextBox != null) ThemeApplier.ApplyInput(e.TextBox, t, t.Background, Draw.StrongBorder(t));
            }
        }

        private static void SelectPresetOption(ComboBox combo, AutoReportDatePreset preset)
        {
            if (combo == null)
                return;
            for (int i = 0; i < combo.Items.Count; i++)
            {
                var opt = combo.Items[i] as AutoReportDatePresetOption;
                if (opt != null && opt.Preset == preset)
                {
                    combo.SelectedIndex = i;
                    return;
                }
            }
        }

        // ------------------------------------------------------------------ Hỗ trợ selftest bộ lọc

        internal bool SelectDatePresetForTest(AutoReportDatePreset preset)
        {
            for (int i = 0; i < _filterEntries.Count; i++)
            {
                FilterUiEntry e = _filterEntries[i];
                if (e.Field.Kind == AutoReportFilterKind.DateRange && e.PresetCombo != null)
                {
                    SelectPresetOption(e.PresetCombo, preset);
                    return true;
                }
            }
            return false;
        }

        internal bool SetDateRangeForTest(DateTime? from, DateTime? to)
        {
            for (int i = 0; i < _filterEntries.Count; i++)
            {
                FilterUiEntry e = _filterEntries[i];
                if (e.Field.Kind == AutoReportFilterKind.DateRange && e.FromBox != null && e.ToBox != null)
                {
                    e.FromBox.NullableValue = from;
                    e.ToBox.NullableValue = to;
                    return true;
                }
            }
            return false;
        }

        internal bool GetDateRangeForTest(out DateTime? from, out DateTime? to)
        {
            from = null;
            to = null;
            for (int i = 0; i < _filterEntries.Count; i++)
            {
                FilterUiEntry e = _filterEntries[i];
                if (e.Field.Kind == AutoReportFilterKind.DateRange && e.FromBox != null && e.ToBox != null)
                {
                    from = e.FromBox.NullableValue;
                    to = e.ToBox.NullableValue;
                    return true;
                }
            }
            return false;
        }

        internal bool SelectChoiceFilterByIdForTest(string tableName, string columnName, string targetValue)
        {
            for (int i = 0; i < _filterEntries.Count; i++)
            {
                FilterUiEntry e = _filterEntries[i];
                if (e.ChoiceCombo == null)
                    continue;
                if (!string.Equals(e.Field.TableName, tableName, StringComparison.OrdinalIgnoreCase)
                    || !string.Equals(e.Field.ColumnName, columnName, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }
                string want = (targetValue ?? "").Trim();
                for (int j = 0; j < e.ChoiceCombo.Items.Count; j++)
                {
                    var li = e.ChoiceCombo.Items[j] as SqlReportLookupItem;
                    if (li != null && string.Equals(li.Id ?? "", want, StringComparison.OrdinalIgnoreCase))
                    {
                        e.ChoiceCombo.SelectedIndex = j;
                        return true;
                    }
                }
            }
            return false;
        }

        internal bool SetTextFilterForTest(string tableName, string columnName, string text)
        {
            for (int i = 0; i < _filterEntries.Count; i++)
            {
                FilterUiEntry e = _filterEntries[i];
                if (e.TextBox == null)
                    continue;
                if (string.Equals(e.Field.TableName, tableName, StringComparison.OrdinalIgnoreCase)
                    && string.Equals(e.Field.ColumnName, columnName, StringComparison.OrdinalIgnoreCase))
                {
                    e.TextBox.Text = text ?? "";
                    return true;
                }
            }
            return false;
        }

        internal InputBox FindTextFilterForTest(string tableName, string columnName)
        {
            for (int i = 0; i < _filterEntries.Count; i++)
            {
                FilterUiEntry e = _filterEntries[i];
                if (e.TextBox != null
                    && string.Equals(e.Field.TableName, tableName, StringComparison.OrdinalIgnoreCase)
                    && string.Equals(e.Field.ColumnName, columnName, StringComparison.OrdinalIgnoreCase))
                {
                    return e.TextBox;
                }
            }
            return null;
        }
    }
}
