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
    internal sealed partial class CatalogFilterPanel : Panel
    {
        private sealed class Entry
        {
            public CatalogFilterColumn Column;
            public bool IsBound;
            public bool FullDateLabels;
            public Control BoundField;
            public Control BoundHost;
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
        private readonly Dictionary<string, BoundSlot> _bound = new Dictionary<string, BoundSlot>(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<Control> _persistent = new HashSet<Control>();
        private CatalogFilterSetup _setup;
        private bool _building;

        public event EventHandler CriteriaChanged;
        public event EventHandler ConfigureClicked;
        public event KeyEventHandler FilterKeyDown;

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

        /// <summary>Dùng màu nền trang (t.Background) thay vì t.Surface — cho các màn chứng từ không bọc trong CardPanel.</summary>
        public bool UsePageBackground { get; set; }

        /// <summary>Phần bề rộng dành cho cột nhãn.</summary>
        public float LabelRatio { get; set; } = 0.48f;

        /// <summary>Chiều cao tối thiểu cần chừa cho các phần khác trong cùng cột (tiêu đề, tìm kiếm, cây) khi tính FitHeight.</summary>
        public int ReservedSiblingHeight { get; set; }

        public bool IsBuilding
        {
            get { return _building; }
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
                BoundSlot slot = null;
                if (!column.IsChild)
                    _bound.TryGetValue(column.ColumnName, out slot);

                Entry entry = slot != null ? BuildBound(column, slot) : Build(column, setup);
                if (previous != null)
                {
                    if (!entry.IsBound)
                        Copy(previous, entry);
                }
                else if (column.Kind == CatalogFilterKind.Date)
                {
                    ApplyDefault(entry, item.DefaultValue, today);
                }
                _entries.Add(entry);
                _fields.Controls.AddRange(entry.Controls.ToArray());
            }

            ResetUnusedBound();

            foreach (Control c in dropped)
                if (!_persistent.Contains(c))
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
                if (e.IsBound)
                    continue;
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
                    List<CatalogFilterChoice> choices;
                    c.Ids = _setup.Choices.TryGetValue(e.Column.RefTable, out choices)
                        ? CatalogFilterService.WithDescendants(choices, choice.Id)
                        : new HashSet<string>(StringComparer.OrdinalIgnoreCase) { choice.Id };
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

        /// <summary>Chiều cao vừa đủ cho mọi ô đang hiện.</summary>
        public int ContentHeight()
        {
            if (_fields.Controls.Count == 0)
                return 0;
            float s = DeviceDpi / 96f;
            return _fields.Controls.Cast<Control>().Max(c => c.Bottom - _fields.AutoScrollPosition.Y) + (int)(4 * s);
        }

        /// <summary>Chiều cao theo nội dung, không quá 60% panel cha (và chừa chỗ cho cây nếu có).</summary>
        public void FitHeight()
        {
            if (Parent == null || Dock == DockStyle.Fill)
                return;
            int content = ContentHeight();
            int maxByRatio = (int)(Parent.ClientSize.Height * 0.6);
            if (ReservedSiblingHeight > 0)
            {
                int avail = Math.Max(0, Parent.ClientSize.Height - ReservedSiblingHeight);
                maxByRatio = Math.Min(maxByRatio, avail);
            }
            Height = Math.Min(content, maxByRatio);
            // Cột bị thấp đi thì thanh cuộn dọc hiện ra, bề rộng hẹp lại mà Resize không báo: xếp lại rồi tính lại vùng cuộn.
            LayoutRows();
            _fields.PerformLayout();
        }

        public void ApplyTheme(ThemeTokens t, Color page)
        {
            Color surface = UsePageBackground ? page : t.Surface;
            BackColor = surface;
            _fields.BackColor = surface;
            ThemeApplier.Apply(_fields, t, surface);
            foreach (Entry e in _entries)
            {
                if (e.ChoiceFrame != null)
                    e.ChoiceFrame.ApplyTheme(t, surface);
                if (e.BoundHost is FieldFrame)
                    ((FieldFrame)e.BoundHost).ApplyTheme(t, surface);
                if (e.From != null)
                    e.From.ApplyTheme(t, surface);
                if (e.To != null)
                    e.To.ApplyTheme(t, surface);
            }
            foreach (BoundSlot slot in _bound.Values)
            {
                if (slot.Host is FieldFrame)
                    ((FieldFrame)slot.Host).ApplyTheme(t, surface);
                if (slot.From != null)
                    slot.From.ApplyTheme(t, surface);
                if (slot.To != null)
                    slot.To.ApplyTheme(t, surface);
            }
            ThemeApplier.ApplyButton(_gear, t, null);
            _gear.SurfaceColor = UsePageBackground ? surface : Draw.Mix(t.Surface, t.Primary, 0.08f);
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
                entry.Text.Inner.KeyDown += OnFilterKeyDown;
                entry.Controls.Add(entry.Text);
            }
            else if (column.Kind == CatalogFilterKind.Choice)
            {
                entry.Choice = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, FlatStyle = FlatStyle.Flat, Font = font };
                entry.Choice.Items.Add(new CatalogFilterChoice { Id = "", Name = "" });
                List<CatalogFilterChoice> choices;
                if (setup.Choices.TryGetValue(column.RefTable, out choices))
                    foreach (CatalogFilterChoice c in choices)
                        entry.Choice.Items.Add(c);
                entry.Choice.SelectedIndex = 0;
                entry.Choice.SelectedIndexChanged += changed;
                entry.Choice.KeyDown += OnFilterKeyDown;
                entry.ChoiceFrame = new FieldFrame(entry.Choice, 0) { Height = (int)(30 * s) };
                entry.Controls.Add(entry.ChoiceFrame);
            }
            else if (column.Kind == CatalogFilterKind.Flag)
            {
                entry.Flag = new ThemedCheckBox { ThreeState = true, CheckState = CheckState.Indeterminate, AutoSize = false, Size = new Size((int)(34 * s), (int)(30 * s)) };
                entry.Flag.CheckStateChanged += changed;
                entry.Flag.KeyDown += OnFilterKeyDown;
                entry.Controls.Add(entry.Flag);
            }
            else
            {
                entry.From = MakeDate(font, s, changed);
                entry.To = MakeDate(font, s, changed);
                entry.From.Inner.KeyDown += OnFilterKeyDown;
                entry.To.Inner.KeyDown += OnFilterKeyDown;
                entry.FromLabel = MakeLabel("Từ", font);
                entry.ToLabel = MakeLabel("Đến", font);
                entry.Controls.AddRange(new Control[] { entry.FromLabel, entry.From, entry.ToLabel, entry.To });
            }
            return entry;
        }

        private void OnFilterKeyDown(object sender, KeyEventArgs e)
        {
            if (FilterKeyDown != null)
                FilterKeyDown(sender, e);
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
            {
                entry.From.NullableValue = null;
                entry.To.NullableValue = null;
                return; // trống = không điền
            }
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
            int labelW = (int)(width * LabelRatio);
            int x = pad + labelW;
            int w = width - x - pad;
            int y = (int)(4 * s) + _fields.AutoScrollPosition.Y;
            _fields.SuspendLayout();
            foreach (Entry e in _entries)
            {
                if (e.BoundHost != null && e.Caption == null)
                {
                    e.BoundHost.SetBounds(pad, y, width - 2 * pad, e.BoundHost.Height);
                }
                else if (e.BoundHost != null)
                {
                    e.Caption.SetBounds(pad, y, labelW - pad, row - (int)(4 * s));
                    e.BoundHost.SetBounds(x, y, w, e.BoundHost.Height);
                }
                else if (e.Text != null)
                {
                    e.Caption.SetBounds(pad, y, labelW - pad, row - (int)(4 * s));
                    e.Text.SetBounds(x, y, w, e.Text.Height);
                }
                else if (e.Choice != null)
                {
                    e.Caption.SetBounds(pad, y, labelW - pad, row - (int)(4 * s));
                    e.ChoiceFrame.SetBounds(x, y, w, e.ChoiceFrame.Height);
                }
                else if (e.Flag != null)
                {
                    e.Caption.SetBounds(pad, y, labelW - pad, row - (int)(4 * s));
                    e.Flag.SetBounds(x, y, e.Flag.Width, e.Flag.Height);
                }
                else if (e.FullDateLabels)
                {
                    e.FromLabel.SetBounds(pad, y, labelW - pad, row - (int)(4 * s));
                    e.From.SetBounds(x, y, w, e.From.Height);
                    y += row;
                    e.ToLabel.SetBounds(pad, y, labelW - pad, row - (int)(4 * s));
                    e.To.SetBounds(x, y, w, e.To.Height);
                }
                else
                {
                    // "Từ"/"Đến" nằm cuối cột nhãn để ô ngày đủ rộng cho dd/MM/yyyy.
                    int small = (int)(34 * s);
                    e.Caption.SetBounds(pad, y, labelW - pad - small, row - (int)(4 * s));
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
