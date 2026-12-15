using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Controls;

namespace Kazuko_FnB.UI
{
    /// <summary>
    /// Tab "Cấu hình" AppFood (chỉ quản trị viên; docs/specs/appfood-polling/giao-dien.md §1):
    /// bảng 4 nền tảng bên trái (Bật, Chế độ, Kết nối), khung tài khoản &amp; polling bên phải.
    /// </summary>
    internal sealed partial class AppFoodConfigPanel : Panel
    {
        private sealed class FieldRow
        {
            public AppFoodProviderField Field;
            public Label Caption;
            public InputBox Box;
        }

        private sealed class StoreOption
        {
            public string Id;
            public string Name;
            public override string ToString() { return Name; }
        }

        private const int MaxExtraFields = 6;

        private readonly AppFoodService _service;
        private readonly Panel _topBar = new Panel { Dock = DockStyle.Top };
        private readonly ComboBox _store = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, FlatStyle = FlatStyle.Flat };
        private readonly Panel _left = new Panel { Dock = DockStyle.Left };
        private readonly DataGridView _grid = new DataGridView { Dock = DockStyle.Fill };
        private readonly Panel _leftFooter = new Panel { Dock = DockStyle.Bottom };
        private readonly ThemedCheckBox _sound = new ThemedCheckBox { Text = "Phát âm báo khi có đơn mới / hãng hủy (lưu theo máy này)", AutoSize = true };
        private readonly Panel _divider = new Panel { Dock = DockStyle.Left, Tag = "border" };
        private readonly Panel _right = new Panel { Dock = DockStyle.Fill, AutoScroll = true };

        private readonly Label _title = new Label { AutoSize = false, UseMnemonic = false, TextAlign = ContentAlignment.MiddleLeft };
        private readonly Label _guide = new Label { AutoSize = false, UseMnemonic = false, Tag = "muted" };
        private readonly ThemedCheckBox _enabled = new ThemedCheckBox { Text = "Bật nền tảng này", AutoSize = true };
        private readonly InputBox _warnMinutes = new InputBox();
        private readonly InputBox _accountName = new InputBox { Placeholder = "Tên cửa hàng hiển thị (tùy chọn)" };
        private readonly InputBox _merchantId = new InputBox { Placeholder = "Mã cửa hàng trên hãng (bắt buộc khi Tự động)" };
        private readonly InputBox _clientId = new InputBox { Placeholder = "Client ID đối tác" };
        private readonly InputBox _clientSecret = new InputBox { IsPassword = true, Placeholder = EInvoiceConfigRules.SecretEmptyPlaceholder };
        private readonly List<FieldRow> _extraFields = new List<FieldRow>();
        private readonly InputBox _pollSeconds = new InputBox();
        private readonly ThemedCheckBox _autoAccept = new ThemedCheckBox { Text = "Tự nhận đơn mới", AutoSize = true };
        private readonly InputBox _autoAcceptSeconds = new InputBox();
        private readonly FlatButton _btnTest = new FlatButton { Text = "Kiểm tra kết nối" };
        private readonly Label _testResult = new Label { AutoSize = false, UseMnemonic = false, AutoEllipsis = true };
        private readonly Panel _modePanel = new Panel();
        private readonly ThemedRadioButton _modeManual = new ThemedRadioButton { Text = "Thủ công", AutoSize = true, Checked = true };
        private readonly ThemedRadioButton _modeAuto = new ThemedRadioButton { Text = "Tự động", AutoSize = true };
        private readonly Label _modeNote = new Label { AutoSize = false, UseMnemonic = false, Tag = "muted" };
        private readonly FlatButton _btnSave = new FlatButton { Text = "Lưu", Tag = "primary" };
        private readonly FlatButton _btnRevert = new FlatButton { Text = "Hủy thay đổi" };
        private readonly ToolTip _toolTip = new ToolTip();

        private readonly Dictionary<Control, int> _belowTops = new Dictionary<Control, int>();
        private readonly List<FieldFrame> _frames = new List<FieldFrame>();
        private readonly List<FlatButton> _buttons = new List<FlatButton>();
        private float _scale = 1f;
        private int _y;

        public AppFoodConfigPanel(UserSession session, AppFoodService service)
        {
            _service = service;
            DoubleBuffered = true;
            float s = DeviceDpi / 96f;
            _scale = s;
            Font font = AppFoodUi.Font();

            bool multiStore = session != null && session.Stores != null && session.Stores.Count > 1;
            _topBar.Height = (int)(44 * s);
            _topBar.Padding = new Padding((int)(12 * s), (int)(4 * s), (int)(12 * s), (int)(4 * s));
            _topBar.Visible = multiStore;
            if (multiStore)
            {
                _store.Font = font;
                _store.Items.Add(new StoreOption { Id = "", Name = "Tất cả (dùng chung)" });
                foreach (StoreRecord st in session.Stores)
                    _store.Items.Add(new StoreOption { Id = st.Id, Name = st.Name });
                _store.SelectedIndex = 0;
                var storeFrame = new FieldFrame(_store, 0);
                _frames.Add(storeFrame);
                Panel grp = AppFoodUi.LabeledField(s, font, "Cửa hàng", storeFrame, 260);
                grp.Location = new Point((int)(4 * s), (int)(3 * s));
                _topBar.Controls.Add(grp);
            }

            _left.Width = (int)(440 * s);
            _left.Padding = new Padding((int)(12 * s), (int)(12 * s), (int)(8 * s), (int)(12 * s));
            AppFoodUi.StyleGrid(_grid, s, font);
            _grid.Columns.Add(AppFoodUi.Column(s, "Hãng", 115, false, true));
            _grid.Columns.Add(AppFoodUi.Column(s, "Bật", 58));
            _grid.Columns.Add(AppFoodUi.Column(s, "Chế độ", 92));
            _grid.Columns.Add(AppFoodUi.Column(s, "Kết nối", 130));

            _leftFooter.Height = (int)(42 * s);
            _sound.Font = AppFoodUi.Font(9.5f);
            _sound.Checked = AppFoodUi.SoundEnabled;
            _sound.Location = new Point(0, (int)(10 * s));
            _leftFooter.Controls.Add(_sound);

            _left.Controls.Add(_grid);
            _left.Controls.Add(_leftFooter);
            _grid.BringToFront();

            _divider.Width = Math.Max(1, (int)s);
            _right.Padding = new Padding((int)(18 * s), (int)(12 * s), (int)(18 * s), (int)(18 * s));
            BuildRight(s, font);

            Controls.Add(_right);
            Controls.Add(_divider);
            Controls.Add(_left);
            Controls.Add(_topBar);
            _right.BringToFront();

            WireEvents();
            ThemeManager.ThemeChanged += OnThemeChanged;
            ApplyTheme(ThemeManager.Current);
            LoadConnections(false);
        }

        private void BuildRight(float s, Font font)
        {
            _y = (int)(4 * s);
            _title.Font = AppFoodUi.Font(12f, true);
            _title.SetBounds(0, _y, (int)(560 * s), (int)(28 * s));
            _right.Controls.Add(_title);
            _y += (int)(32 * s);

            _enabled.Font = font;
            _enabled.Location = new Point(0, _y + (int)(4 * s));
            var warnCap = new Label { Text = "Cảnh báo đơn mới (phút)", Font = font, AutoSize = false, TextAlign = ContentAlignment.MiddleLeft, UseMnemonic = false };
            warnCap.SetBounds((int)(190 * s), _y, (int)(180 * s), (int)(32 * s));
            _warnMinutes.Inner.Font = font;
            _warnMinutes.SetBounds((int)(374 * s), _y, (int)(74 * s), (int)(32 * s));
            _right.Controls.Add(_enabled);
            _right.Controls.Add(warnCap);
            _right.Controls.Add(_warnMinutes);
            _y += (int)(42 * s);

            AddInputRow(s, font, "Tên tài khoản", _accountName, 400);
            AddInputRow(s, font, "Merchant ID *", _merchantId, 400);
            AddInputRow(s, font, "Client ID", _clientId, 400);
            AddInputRow(s, font, "Client Secret", _clientSecret, 400);

            for (int i = 0; i < MaxExtraFields; i++)
            {
                var box = new InputBox();
                box.Inner.Font = font;
                var cap = new Label { Font = font, AutoSize = false, TextAlign = ContentAlignment.MiddleLeft, UseMnemonic = false };
                cap.SetBounds(0, _y, (int)(160 * s), (int)(32 * s));
                box.SetBounds((int)(166 * s), _y, (int)(400 * s), (int)(32 * s));
                _right.Controls.Add(cap);
                _right.Controls.Add(box);
                _extraFields.Add(new FieldRow { Caption = cap, Box = box });
                _y += (int)(40 * s);
            }

            int belowStart = _right.Controls.Count;

            var pollCap = new Label { Text = "Chu kỳ hỏi (giây)", Font = font, AutoSize = false, TextAlign = ContentAlignment.MiddleLeft, UseMnemonic = false };
            pollCap.SetBounds(0, _y, (int)(160 * s), (int)(32 * s));
            _pollSeconds.Inner.Font = font;
            _pollSeconds.SetBounds((int)(166 * s), _y, (int)(80 * s), (int)(32 * s));
            var pollHint = new Label { Text = "10–120 giây (mặc định 20)", Font = AppFoodUi.Font(9f), AutoSize = false, TextAlign = ContentAlignment.MiddleLeft, UseMnemonic = false, Tag = "muted" };
            pollHint.SetBounds((int)(256 * s), _y, (int)(260 * s), (int)(32 * s));
            _right.Controls.Add(pollCap);
            _right.Controls.Add(_pollSeconds);
            _right.Controls.Add(pollHint);
            _y += (int)(40 * s);

            _autoAccept.Font = font;
            _autoAccept.Location = new Point((int)(166 * s), _y + (int)(4 * s));
            var autoCap = new Label { Text = "sau (giây)", Font = font, AutoSize = false, TextAlign = ContentAlignment.MiddleLeft, UseMnemonic = false };
            autoCap.SetBounds((int)(326 * s), _y, (int)(74 * s), (int)(32 * s));
            _autoAcceptSeconds.Inner.Font = font;
            _autoAcceptSeconds.SetBounds((int)(404 * s), _y, (int)(76 * s), (int)(32 * s));
            _right.Controls.Add(_autoAccept);
            _right.Controls.Add(autoCap);
            _right.Controls.Add(_autoAcceptSeconds);
            _y += (int)(42 * s);

            _btnTest.Font = font;
            _btnTest.SetBounds((int)(166 * s), _y, (int)(165 * s), (int)(36 * s));
            _right.Controls.Add(_btnTest);
            _y += (int)(40 * s);

            _testResult.Font = AppFoodUi.Font(9.5f);
            _testResult.SetBounds((int)(166 * s), _y, (int)(460 * s), (int)(24 * s));
            _right.Controls.Add(_testResult);
            _y += (int)(28 * s);

            var modeCap = new Label { Text = "Chế độ", Font = font, AutoSize = false, TextAlign = ContentAlignment.MiddleLeft, UseMnemonic = false };
            modeCap.SetBounds(0, _y, (int)(160 * s), (int)(30 * s));
            _modeManual.Font = font;
            _modeAuto.Font = font;
            _modePanel.SetBounds((int)(166 * s), _y, (int)(400 * s), (int)(30 * s));
            _modeManual.Location = new Point(0, (int)(3 * s));
            _modeAuto.Location = new Point((int)(130 * s), (int)(3 * s));
            _modePanel.Controls.Add(_modeManual);
            _modePanel.Controls.Add(_modeAuto);
            _right.Controls.Add(modeCap);
            _right.Controls.Add(_modePanel);
            _y += (int)(30 * s);

            _modeNote.Font = AppFoodUi.Font(9f);
            _modeNote.SetBounds((int)(166 * s), _y, (int)(460 * s), (int)(32 * s));
            _right.Controls.Add(_modeNote);
            _y += (int)(38 * s);

            _btnSave.Font = font;
            _btnRevert.Font = font;
            _btnSave.SetBounds((int)(166 * s), _y, (int)(120 * s), (int)(38 * s));
            _btnRevert.SetBounds((int)(296 * s), _y, (int)(140 * s), (int)(38 * s));
            _right.Controls.Add(_btnSave);
            _right.Controls.Add(_btnRevert);
            _y += (int)(48 * s);

            _guide.Font = AppFoodUi.Font(9f);
            _guide.SetBounds(0, _y, (int)(600 * s), (int)(165 * s));
            _right.Controls.Add(_guide);

            _buttons.AddRange(new[] { _btnTest, _btnSave, _btnRevert });
            for (int i = belowStart; i < _right.Controls.Count; i++)
                _belowTops[_right.Controls[i]] = _right.Controls[i].Top;
        }

        private void AddInputRow(float s, Font font, string caption, InputBox box, int width)
        {
            var cap = new Label { Text = caption, Font = font, AutoSize = false, TextAlign = ContentAlignment.MiddleLeft, UseMnemonic = false };
            cap.SetBounds(0, _y, (int)(160 * s), (int)(32 * s));
            box.Inner.Font = font;
            box.SetBounds((int)(166 * s), _y, (int)(width * s), (int)(32 * s));
            _right.Controls.Add(cap);
            _right.Controls.Add(box);
            _y += (int)(40 * s);
        }

        private void OnThemeChanged(object sender, EventArgs e)
        {
            ApplyTheme(ThemeManager.Current);
        }

        public void ApplyTheme(ThemeTokens t)
        {
            ThemeApplier.Apply(this, t);
            BackColor = t.Background;
            _topBar.BackColor = t.Background;
            _left.BackColor = t.Background;
            _leftFooter.BackColor = t.Background;
            _right.BackColor = t.Background;
            _modePanel.BackColor = t.Background;
            _divider.BackColor = Draw.StrongBorder(t);
            foreach (FieldFrame f in _frames)
                f.ApplyTheme(t, t.Background);
            foreach (FlatButton b in _buttons)
                ThemeApplier.ApplyButton(b, t, b.Tag as string);
            ThemeApplier.ApplyGrid(_grid, t);
            _title.ForeColor = t.Text;
            PaintGridRows(t);
            PaintTestResult(t);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                ThemeManager.ThemeChanged -= OnThemeChanged;
                _toolTip.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
