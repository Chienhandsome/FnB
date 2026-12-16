using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Controls;

namespace Kazuko_FnB.UI
{
    /// <summary>
    /// Khung ô lọc giữa tiêu đề khung cây và thanh nút của cây; nút bánh răng nằm trên tiêu đề (<see cref="Gear"/>).
    /// Cao tối đa 60% panel cha, quá thì phần ô tự cuộn để cây luôn còn thấy.
    /// </summary>
    internal sealed class CatalogFilterPanel : Panel
    {
        private sealed class Entry
        {
            public CatalogFilterColumn Column;
            public Label Caption;
            public InputBox Text;
            public ComboBox Choice;
            public FieldFrame ChoiceFrame;
            public ThemedCheckBox Flag;
            public DateBox From;
            public DateBox To;
            public Label FromLabel;
            public Label ToLabel;
            public readonly List<Control> Controls = new List<Control>();
        }

        private readonly FlatButton _gear = new FlatButton();
        private readonly ToolTip _tip = new ToolTip();
        private readonly Panel _fields = new Panel { Dock = DockStyle.Fill, AutoScroll = true };
        private readonly List<Entry> _entries = new List<Entry>();
        private CatalogFilterSetup _setup;
        private bool _building;

        public event EventHandler CriteriaChanged;
        public event EventHandler ConfigureClicked;

        public CatalogFilterPanel()
        {
            Dock = DockStyle.Top;
            float s = DeviceDpi / 96f;
            _gear.Size = new Size((int)(28 * s), (int)(24 * s));
            _gear.Icon = IconCatalog.Named("settings");
            _gear.AccessibleName = "Thiết lập bộ lọc";
            _tip.SetToolTip(_gear, "Thiết lập bộ lọc");
            _gear.Click += delegate
            {
                if (ConfigureClicked != null)
                    ConfigureClicked(this, EventArgs.Empty);
            };
            Controls.Add(_fields);
            _fields.Resize += delegate { LayoutRows(); };
        }

        /// <summary>Nút bánh răng, đặt vào dải tiêu đề của khung cây.</summary>
        public FlatButton Gear
        {
            get { return _gear; }
        }

        public bool CanConfigure
        {
            get { return _gear.Enabled; }
            set { _gear.Enabled = value; }
        }

        /// <summary>Dựng lại ô theo cấu hình. Ô đã có giữ giá trị đang gõ; ô mới nhận giá trị ban đầu.</summary>
        public void SetFields(CatalogFilterSetup setup, DateTime today)
        {
            _building = true;
            var old = _entries.ToDictionary(e => e.Column.ColId, StringComparer.OrdinalIgnoreCase);
            _fields.SuspendLayout();
            var dropped = _fields.Controls.Cast<Control>().ToList();
            _tip.RemoveAll();
            _tip.SetToolTip(_gear, "Thiết lập bộ lọc");
            _fields.Controls.Clear();
            _entries.Clear();
            _setup = setup;

            foreach (CatalogFilterItem item in setup.Items)
            {
                CatalogFilterColumn column = setup.Find(item.ColId);
                if (column == null || _entries.Any(x => x.Column.ColId == column.ColId))
                    continue;
                Entry previous;
                old.TryGetValue(column.ColId, out previous);
                Entry entry = Build(column, setup);
                if (previous != null)
                    Copy(previous, entry);
                else if (column.Kind == CatalogFilterKind.Date)
                    ApplyDefault(entry, item.DefaultValue, today);
                _entries.Add(entry);
                _fields.Controls.AddRange(entry.Controls.ToArray());
            }
            foreach (Control c in dropped)
                c.Dispose();
            _fields.ResumeLayout();
            _building = false;
            LayoutRows();
            FitHeight();
        }

        public List<CatalogFilterCriterion> Criteria()
        {
            var list = new List<CatalogFilterCriterion>();
            foreach (Entry e in _entries)
            {
                var c = new CatalogFilterCriterion { Column = e.Column };
                if (e.Text != null)
                {
                    c.Term = CatalogRepository.Fold(e.Text.Text.Trim());
                    if (c.Term.Length == 0)
                        continue;
                }
                else if (e.Choice != null)
                {
                    var choice = e.Choice.SelectedItem as CatalogFilterChoice;
                    if (choice == null || string.IsNullOrEmpty(choice.Id))
                        continue;
                    c.Ids = CatalogFilterService.WithDescendants(_setup.Choices[e.Column.RefTable], choice.Id);
                }
                else if (e.Flag != null)
                {
                    if (e.Flag.CheckState == CheckState.Indeterminate)
                        continue;
                    c.Flag = e.Flag.CheckState == CheckState.Checked;
                }
                else
                {
                    c.From = e.From.NullableValue;
                    c.To = e.To.NullableValue;
                    if (!c.From.HasValue && !c.To.HasValue)
                        continue;
                }
                list.Add(c);
            }
            return list;
        }

        /// <summary>Chiều cao theo nội dung, không quá 60% panel cha.</summary>
        public void FitHeight()
        {
            if (Parent == null)
                return;
            float s = DeviceDpi / 96f;
            int content = _fields.Controls.Count == 0 ? 0
                : _fields.Controls.Cast<Control>().Max(c => c.Bottom - _fields.AutoScrollPosition.Y) + (int)(4 * s);
            Height = Math.Min(content, (int)(Parent.ClientSize.Height * 0.6));
        }

        public void ApplyTheme(ThemeTokens t, Color page)
        {
            BackColor = t.Surface;
            _fields.BackColor = t.Surface;
            ThemeApplier.Apply(_fields, t, t.Surface);
            foreach (Entry e in _entries)
                if (e.ChoiceFrame != null)
                    e.ChoiceFrame.SurfaceColor = t.Surface;
            ThemeApplier.ApplyButton(_gear, t, null);
            _gear.SurfaceColor = Draw.Mix(t.Surface, t.Primary, 0.08f);
            _gear.Invalidate();
        }

        private Entry Build(CatalogFilterColumn column, CatalogFilterSetup setup)
        {
            float s = DeviceDpi / 96f;
            Font font = AppFonts.Body(10f);
            var entry = new Entry { Column = column, Caption = MakeLabel(column.Caption, font) };
            _tip.SetToolTip(entry.Caption, column.Caption);
            entry.Controls.Add(entry.Caption);
            EventHandler changed = delegate { OnChanged(); };

            if (column.Kind == CatalogFilterKind.Text)
            {
                entry.Text = new InputBox { Height = (int)(30 * s) };
                entry.Text.Inner.Font = font;
                entry.Text.TextChanged += changed;
                entry.Controls.Add(entry.Text);
            }
            else if (column.Kind == CatalogFilterKind.Choice)
            {
                entry.Choice = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, FlatStyle = FlatStyle.Flat, Font = font };
                entry.Choice.Items.Add(new CatalogFilterChoice { Id = "", Name = "" });
                foreach (CatalogFilterChoice c in setup.Choices[column.RefTable])
                    entry.Choice.Items.Add(c);
                entry.Choice.SelectedIndex = 0;
                entry.Choice.SelectedIndexChanged += changed;
                entry.ChoiceFrame = new FieldFrame(entry.Choice, 0) { Height = (int)(30 * s) };
                entry.Controls.Add(entry.ChoiceFrame);
            }
            else if (column.Kind == CatalogFilterKind.Flag)
            {
                entry.Flag = new ThemedCheckBox { ThreeState = true, CheckState = CheckState.Indeterminate, AutoSize = false, Size = new Size((int)(34 * s), (int)(30 * s)) };
                entry.Flag.CheckStateChanged += changed;
                entry.Controls.Add(entry.Flag);
            }
            else
            {
                entry.From = MakeDate(font, s, changed);
                entry.To = MakeDate(font, s, changed);
                entry.FromLabel = MakeLabel("Từ", font);
                entry.ToLabel = MakeLabel("Đến", font);
                entry.Controls.AddRange(new Control[] { entry.FromLabel, entry.From, entry.ToLabel, entry.To });
            }
            return entry;
        }

        private static DateBox MakeDate(Font font, float s, EventHandler changed)
        {
            var box = new DateBox(true) { Height = (int)(30 * s) };
            box.Inner.Font = font;
            box.ValueChanged += changed;
            return box;
        }

        private static Label MakeLabel(string text, Font font)
        {
            return new Label { Text = text, Font = font, AutoEllipsis = true, AutoSize = false, TextAlign = ContentAlignment.MiddleLeft };
        }

        private static void ApplyDefault(Entry entry, string defaultValue, DateTime today)
        {
            AutoReportDatePreset preset;
            if (!AutoReportDatePresets.TryParse(defaultValue, out preset))
                return; // trống = không điền
            DateTime? from, to;
            AutoReportDatePresets.ComputeRange(preset, today, out from, out to);
            entry.From.NullableValue = from;
            entry.To.NullableValue = to;
        }

        private static void Copy(Entry source, Entry target)
        {
            if (target.Text != null && source.Text != null)
                target.Text.Text = source.Text.Text;
            if (target.Flag != null && source.Flag != null)
                target.Flag.CheckState = source.Flag.CheckState;
            if (target.From != null && source.From != null)
            {
                target.From.NullableValue = source.From.NullableValue;
                target.To.NullableValue = source.To.NullableValue;
            }
            var selected = source.Choice == null ? null : source.Choice.SelectedItem as CatalogFilterChoice;
            if (target.Choice == null || selected == null)
                return;
            for (int i = 0; i < target.Choice.Items.Count; i++)
                if (((CatalogFilterChoice)target.Choice.Items[i]).Id == selected.Id)
                    target.Choice.SelectedIndex = i;
        }

        private void OnChanged()
        {
            if (!_building && CriteriaChanged != null)
                CriteriaChanged(this, EventArgs.Empty);
        }

        private void LayoutRows()
        {
            if (_building || _entries.Count == 0)
                return;
            float s = DeviceDpi / 96f;
            int pad = (int)(8 * s);
            int row = (int)(34 * s);
            int width = Math.Max((int)(160 * s), _fields.ClientSize.Width);
            int labelW = (int)(width * 0.48);
            int x = pad + labelW;
            int w = width - x - pad;
            int y = (int)(4 * s) + _fields.AutoScrollPosition.Y;
            _fields.SuspendLayout();
            foreach (Entry e in _entries)
            {
                e.Caption.SetBounds(pad, y, labelW - pad, row - (int)(4 * s));
                if (e.Text != null)
                    e.Text.SetBounds(x, y, w, e.Text.Height);
                else if (e.Choice != null)
                    e.ChoiceFrame.SetBounds(x, y, w, e.ChoiceFrame.Height);
                else if (e.Flag != null)
                    e.Flag.SetBounds(x, y, e.Flag.Width, e.Flag.Height);
                else
                {
                    // "Từ"/"Đến" nằm cuối cột nhãn để ô ngày đủ rộng cho dd/MM/yyyy.
                    int small = (int)(34 * s);
                    e.Caption.Width = labelW - pad - small;
                    e.FromLabel.SetBounds(x - small, y, small, row - (int)(4 * s));
                    e.From.SetBounds(x, y, w, e.From.Height);
                    y += row;
                    e.ToLabel.SetBounds(x - small, y, small, row - (int)(4 * s));
                    e.To.SetBounds(x, y, w, e.To.Height);
                }
                y += row;
            }
            _fields.ResumeLayout();
        }
    }
}
