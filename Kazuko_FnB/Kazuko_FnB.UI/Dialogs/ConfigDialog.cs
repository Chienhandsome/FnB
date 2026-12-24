using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Data;
using Kazuko_FnB.Services;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Controls;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Infrastructure;

namespace Kazuko_FnB.UI.Dialogs
{
    /// <summary>
    /// Quản trị ▸ Cấu hình toàn hệ thống. Nhóm ở bên trái, các ô của nhóm ở bên phải (cuộn dọc khi dài).
    /// Ô tích nằm hai cột; ô số/chữ/combo/ảnh mỗi ô một hàng; ô phụ (Tab = 30) thụt vào sau ô cha.
    /// Ghi dữ liệu chỉ bật khi có thay đổi; Thoát khi chưa ghi thì hỏi.
    /// </summary>
    internal sealed partial class ConfigDialog : ThemedDialog, IScreenPreview
    {
        private readonly UserSession _session;
        private readonly ConfigViewModel _vm;
        private readonly ListBox _groups = new ThemedListBox { BorderStyle = BorderStyle.FixedSingle, IntegralHeight = false };
        private readonly FlowLayoutPanel _flow = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = true,
            AutoScroll = true,
            Tag = "surface"
        };
        private readonly TextBox _search = new TextBox { Dock = DockStyle.Top };
        private readonly FlatButton _save;
        private readonly Dictionary<DocumentNumberKind, TextBox> _numBoxes = new Dictionary<DocumentNumberKind, TextBox>();
        private readonly Dictionary<DocumentNumberKind, FlatButton> _numButtons = new Dictionary<DocumentNumberKind, FlatButton>();
        private readonly List<string> _numLabels = new List<string>();
        private const int EM_SETCUEBANNER = 0x1501;

        [System.Runtime.InteropServices.DllImport("user32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, string lParam);
        private bool _building;
        private int _pageWidth;
        private FlatButton _btnPrinterSetup;

        internal ListBox GroupsListForTest { get { return _groups; } }
        internal FlatButton PrinterSetupButtonForTest { get { return _btnPrinterSetup; } }
        internal Func<NumberTemplateDialog, DialogResult> NumberDialogOpenerForTest { get; set; }
        internal Dictionary<DocumentNumberKind, TextBox> NumberTemplateBoxesForTest { get { return _numBoxes; } }
        internal Dictionary<DocumentNumberKind, FlatButton> NumberTemplateButtonsForTest { get { return _numButtons; } }
        internal List<string> NumberTemplateLabelsForTest { get { return _numLabels; } }

        public ConfigDialog(UserSession session)
            : base("CẤU HÌNH TOÀN HỆ THỐNG", "Thông tin cấu hình toàn bộ hệ thống", 840, 680)
        {
            _session = session;
            _vm = new ConfigViewModel(session.DatabasePath);
            float s = Dpi;

            FlatButton exit = AddButton("Đóng", null, delegate { Close(); });
            _save = AddButton("Ghi dữ liệu", "primary", delegate { DoSave(); });
            _save.Enabled = false;
            CancelButton = exit;

            var right = new Panel { Dock = DockStyle.Fill, Padding = new Padding((int)(10 * s), 0, 0, 0) };
            _search.Margin = new Padding(0, 0, 0, (int)(6 * s));
            right.Controls.Add(_flow);
            right.Controls.Add(new Panel { Dock = DockStyle.Top, Height = (int)(6 * s) });
            right.Controls.Add(_search);

            _groups.Dock = DockStyle.Left;
            _groups.Width = (int)(200 * s);
            _groups.ItemHeight = (int)(34 * s);
            _groups.IntegralHeight = false;
            ((ThemedListBox)_groups).ItemIcon = IconCatalog.ForConfigGroup;
            foreach (ConfigGroup g in _vm.Groups)
                _groups.Items.Add(g.Name);
            _groups.SelectedIndexChanged += delegate { if (!_building) ShowCurrent(); };

            Body.Controls.Add(right);
            Body.Controls.Add(_groups);

            InitSearchAndRowCache();
            _search.HandleCreated += delegate { SendMessage(_search.Handle, EM_SETCUEBANNER, (IntPtr)1, "Tìm kiếm (Ctrl + F)"); };
            // Rộng vùng nội dung: tính từ kích thước hộp thoại (ổn định cả khi chưa hiển thị).
            _pageWidth = ClientSize.Width - (int)(200 * s) - (int)(24 * s) - (int)(10 * s) - (int)(24 * s);

            FormClosing += OnFormClosing;
            if (_groups.Items.Count > 0)
                _groups.SelectedIndex = 0;
            ApplyDialogTheme();
            _search.Select();
        }

        // ------------------------------------------------------------------ trang

        /// <summary>Chọn trực tiếp một nhóm cấu hình theo tên (không phân biệt hoa thường).</summary>
        internal bool SelectGroupByName(string groupName)
        {
            if (string.IsNullOrWhiteSpace(groupName)) return false;
            int idx = _vm.Groups.FindIndex(g => string.Equals(g.Name, groupName.Trim(), StringComparison.OrdinalIgnoreCase));
            if (idx < 0 || idx >= _groups.Items.Count) return false;
            SetSearchTextWithoutDebounce("");
            if (_groups.SelectedIndex == idx)
                ShowCurrent();
            else
                _groups.SelectedIndex = idx;
            return true;
        }

        private void ShowCurrent()
        {
            if (_searchTimer != null)
                _searchTimer.Stop();
            _btnPrinterSetup = null;
            if (!string.IsNullOrWhiteSpace(_search.Text))
            {
                SubtitleText = "Kết quả tìm \"" + _search.Text.Trim() + "\" trong mọi nhóm";
                ShowConfigItems(_vm.Search(_search.Text));
                return;
            }
            SubtitleText = "Thông tin cấu hình toàn bộ hệ thống";
            if (_groups.SelectedIndex >= 0 && _groups.SelectedIndex < _vm.Groups.Count)
            {
                ConfigGroup selected = _vm.Groups[_groups.SelectedIndex];
                if (_vm.IsTemplateBrowserGroup(selected))
                    BuildTemplatesPage();
                else if (_vm.IsNumberTemplatesGroup(selected))
                    BuildNumberTemplatesPage();
                else
                    ShowConfigItems(_vm.ItemsOf(selected), _vm.IsInvoicePrintGroup(selected));
            }
            else
                ShowConfigItems(new List<ConfigItem>());
        }

        private void BuildNumberTemplatesPage()
        {
            _building = true;
            _flow.SuspendLayout();
            _flow.AutoScroll = false;
            try
            {
                HideCachedRows();
                ClearTransientPages();

                float s = PageScale;
                int full = _pageWidth - (int)(8 * s);
                int rowH = (int)(36 * s);
                int labelW = (int)(full * 0.40);
                int btnW = (int)(44 * s);
                int gap = (int)(6 * s);
                int inputW = Math.Max((int)(140 * s), full - labelW - btnW - gap - (int)(4 * s));
                ThemeTokens tokens = ThemeManager.Current;

                foreach (NumberTemplateItem item in _vm.NumberTemplates)
                {
                    NumberTemplateItem current = item;
                    var row = new Panel { Width = full, Height = rowH, Margin = new Padding(0, 0, 4, (int)(2 * s)), Tag = "surface" };
                    row.Controls.Add(new Label
                    {
                        Text = current.Label,
                        AutoSize = false,
                        UseMnemonic = false,
                        Left = 0,
                        Top = 0,
                        Width = labelW - gap,
                        Height = rowH,
                        TextAlign = ContentAlignment.MiddleLeft
                    });
                    var tb = new TextBox
                    {
                        ReadOnly = true,
                        Text = current.Template ?? "",
                        Left = labelW,
                        Top = (int)(4 * s),
                        Width = inputW
                    };
                    row.Controls.Add(tb);

                    var btn = new FlatButton
                    {
                        Text = "…",
                        Left = tb.Right + gap,
                        Top = (int)(3 * s),
                        Width = btnW,
                        Height = (int)(28 * s),
                        Radius = (int)(6 * s),
                        Enabled = current.IsEditable
                    };
                    if (current.IsEditable)
                    {
                        btn.Click += delegate
                        {
                            using (var dlg = new NumberTemplateDialog(_vm, current, _session))
                            {
                                ScaleSubDialog(dlg);
                                DialogResult dr = NumberDialogOpenerForTest != null
                                    ? NumberDialogOpenerForTest(dlg)
                                    : dlg.ShowDialog(this);
                                if (dr == DialogResult.OK)
                                {
                                    _vm.ReloadNumberTemplates();
                                    ShowCurrent();
                                }
                            }
                        };
                    }
                    row.Controls.Add(btn);

                    _numLabels.Add(current.Label);
                    _numBoxes[current.Kind] = tb;
                    _numButtons[current.Kind] = btn;
                    _numberTemplateRows.Add(row);
                    _flow.Controls.Add(row);
                    ThemeApplier.Apply(row, tokens, tokens.Surface);
                    HookTouchKeyboard(row);
                }
            }
            finally
            {
                _flow.AutoScroll = true;
                _flow.ResumeLayout(true);
                _building = false;
            }
        }

        private Control BuildPrinterSetupRow(int full, float s)
        {
            var row = new Panel { Width = full, Height = (int)(42 * s), Margin = new Padding(0, 0, 4, (int)(6 * s)), Tag = "surface" };
            int w = Math.Max((int)(150 * s), TextRenderer.MeasureText("Cấu hình máy in…", Font).Width + (int)(28 * s));
            _btnPrinterSetup = new FlatButton { Text = "Cấu hình máy in…", Left = 0, Top = (int)(4 * s), Width = w, Height = (int)(34 * s), Radius = (int)(7 * s) };
            _btnPrinterSetup.Click += delegate { using (var dlg = new PrinterSetupDialog(_session)) { ScaleSubDialog(dlg); dlg.ShowDialog(this); } };
            row.Controls.Add(_btnPrinterSetup);
            row.Controls.Add(new Label { Text = "Chọn máy in hóa đơn theo khu vực và phiếu chế biến theo trạm", AutoSize = false, AutoEllipsis = true, UseMnemonic = false, Tag = "muted", Left = w + (int)(10 * s), Top = 0, Width = Math.Max(0, full - w - (int)(12 * s)), Height = row.Height, TextAlign = ContentAlignment.MiddleLeft });
            AttachCustomerDisplayButton(row, full, s);
            return row;
        }

        // Cột nhãn của trang: vừa nhãn dài nhất (trong khoảng 28%-50% bề ngang), thay vì cố định 50% làm ô bị đẩy ra giữa.
        private int _pageLabelW;

        private int PageLabelWidth(IEnumerable<ConfigItem> items, int full, float s)
        {
            int widest = 0;
            foreach (ConfigItem it in items)
                if (it.Control != ConfigControl.Check)
                    widest = Math.Max(widest, TextRenderer.MeasureText(Caption(it), Font).Width);
            return Math.Max((int)(full * 0.28), Math.Min((int)(full * 0.5), widest + (int)(16 * s)));
        }

        /// <summary>Nhãn không có dấu ":" cuối (lưu trong CSDL lúc có lúc không), đồng nhất với các hộp khác.</summary>
        private static string Caption(ConfigItem it)
        {
            return (it.Caption ?? "").TrimEnd().TrimEnd(':').TrimEnd();
        }

        private Control BuildRow(ConfigItem it, int full, int half, float s)
        {
            int rowH = (int)(34 * s);
            int indent = it.Tab == 30 ? (int)(22 * s) : 0;
            string name = it.Name;

            switch (it.Control)
            {
                case ConfigControl.Check:
                {
                    var cb = new ThemedCheckBox
                    {
                        Text = it.Caption,
                        AutoSize = false,
                        // Caption dài thì chiếm cả hàng (CheckBox không tự xuống dòng).
                        Width = (it.Caption != null && it.Caption.Length > 32 ? full : half) - indent,
                        Height = rowH,
                        Margin = new Padding(indent, 0, 4, 0),
                        Checked = (bool)_vm.Get(name),
                        CheckAlign = ContentAlignment.MiddleLeft,
                        TextAlign = ContentAlignment.MiddleLeft
                    };
                    cb.CheckedChanged += delegate { _vm.Set(name, cb.Checked); UpdateSaveButton(); };
                    return cb;
                }

                case ConfigControl.Image:
                    return BuildImageRow(it, full, s);

                default:
                {
                    bool multi = it.Control == ConfigControl.MultiLine;
                    int h = multi ? (int)(78 * s) : rowH;
                    var row = new Panel { Width = full - indent, Height = h, Margin = new Padding(indent, 0, 4, 0), Tag = "surface" };
                    int labelW = Math.Max(1, _pageLabelW - indent);
                    row.Controls.Add(new Label
                    {
                        Text = Caption(it),
                        AutoSize = false,
                        Left = 0,
                        Top = 0,
                        Width = labelW - 6,
                        Height = multi ? (int)(30 * s) : h,
                        TextAlign = ContentAlignment.MiddleLeft
                    });
                    Control input = BuildInput(it, row.Width - labelW, multi ? h - (int)(6 * s) : h - (int)(8 * s));
                    input.Left = labelW;
                    input.Top = (int)(3 * s);
                    row.Controls.Add(input);
                    return row;
                }
            }
        }

        private Control BuildInput(ConfigItem it, int width, int height)
        {
            string name = it.Name;
            switch (it.Control)
            {
                case ConfigControl.Number:
                {
                    var n = new NumberBox
                    {
                        Minimum = int.MinValue,
                        Maximum = int.MaxValue,
                        DecimalPlaces = 0,
                        ThousandsSeparator = true,
                        Width = Math.Min(width, (int)(PageScale * 170)),
                        Value = Convert.ToDecimal(_vm.Get(name) ?? 0m)
                    };
                    n.ValueChanged += delegate { _vm.Set(name, n.Value); UpdateSaveButton(); };
                    return n;
                }
                case ConfigControl.Combo:
                {
                    var cb = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = width };
                    foreach (string t in it.ComboItems)
                        cb.Items.Add(t);
                    int idx = (int)_vm.Get(name);
                    cb.SelectedIndex = idx >= 0 && idx < cb.Items.Count ? idx : (cb.Items.Count > 0 ? 0 : -1);
                    cb.SelectedIndexChanged += delegate { _vm.Set(name, Math.Max(0, cb.SelectedIndex)); UpdateSaveButton(); };
                    return cb;
                }
                case ConfigControl.Lookup:
                {
                    var cb = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = width };
                    cb.Items.Add(new Choice("", ""));
                    foreach (KeyValuePair<string, string> p in _vm.LookupOf(it))
                        cb.Items.Add(new Choice(p.Key, p.Value));
                    string cur = (string)_vm.Get(name) ?? "";
                    int sel = 0;
                    for (int k = 0; k < cb.Items.Count; k++)
                        if (string.Equals(((Choice)cb.Items[k]).Key, cur, StringComparison.OrdinalIgnoreCase))
                            sel = k;
                    cb.SelectedIndex = sel;
                    cb.SelectedIndexChanged += delegate
                    {
                        var c = cb.SelectedItem as Choice;
                        if (_building || c == null)
                            return;
                        _vm.Set(name, c.Key);
                        UpdateSaveButton();
                    };
                    return cb;
                }
                default:
                {
                    var tb = new TextBox
                    {
                        Width = width,
                        Text = (string)_vm.Get(name) ?? "",
                        Multiline = it.Control == ConfigControl.MultiLine,
                        ScrollBars = it.Control == ConfigControl.MultiLine ? ScrollBars.Vertical : ScrollBars.None,
                        // App gốc che riêng ô mật khẩu giảm đồ (docs/specs/mat-khau-giam-do/giao-dien.md §3).
                        UseSystemPasswordChar = name == "PasswordGiamDo"
                    };
                    if (tb.Multiline)
                        tb.Height = height;
                    tb.TextChanged += delegate { _vm.Set(name, tb.Text); UpdateSaveButton(); };
                    return tb;
                }
            }
        }

        // ------------------------------------------------------------------ lưu / thoát

        private void UpdateSaveButton()
        {
            _save.Enabled = _vm.IsDirty;
        }

        private void DoSave()
        {
            try
            {
                _vm.Save(AppSession.UserId);
            }
            catch (DataAccessException ex)
            {
                Msg.Error(this, "Không ghi được dữ liệu: " + UserError.Text(ex));
                return;
            }
            UpdateSaveButton();
            NotifyCustomerDisplayConfigSaved();
            DialogResult = DialogResult.OK;
            Close();
        }

        private void OnFormClosing(object sender, FormClosingEventArgs e)
        {
            if (e.CloseReason == CloseReason.UserClosing && _vm.IsDirty &&
                !Msg.Confirm(this, "Dữ liệu của bạn đã thay đổi, bạn có muốn hủy bỏ các thay đổi để thực hiện tiếp không?"))
                e.Cancel = true;
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            DisposeSearchTimer();
            base.OnFormClosed(e);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
                DisposeSearchTimer();
            base.Dispose(disposing);
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == (Keys.Control | Keys.F))
            {
                _search.Focus();
                _search.SelectAll();
                return true;
            }
            if (keyData == Keys.Enter && _search.Focused)
            {
                ApplySearchImmediately();
                return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        protected override void ApplyDialogTheme()
        {
            base.ApplyDialogTheme();
            _groups.BackColor = Theme.ThemeManager.Current.Surface;
            _groups.ForeColor = Theme.ThemeManager.Current.Text;
        }

        // ------------------------------------------------------------------ lệnh --render-screen

        public void Preview(string option)
        {
            if (option.StartsWith("group=", StringComparison.Ordinal))
            {
                int i = _groups.Items.IndexOf(option.Substring(6));
                if (i >= 0)
                    _groups.SelectedIndex = i;
            }
            else if (option.StartsWith("search=", StringComparison.Ordinal))
            {
                SetSearchTextWithoutDebounce(option.Substring(7));
                ShowCurrent();
            }
        }
    }
}
