using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Controls;
using Kazuko_FnB.UI.Dialogs;

namespace Kazuko_FnB.UI
{
    /// <summary>
    /// Tab "Cấu hình" AppFood (chỉ quản trị viên; docs/specs/appfood-polling/giao-dien.md §1, hddt-appfood-kzpos §3.3, §3.5):
    /// 4 thẻ nền tảng bên trái (tên, chấm màu, "Đã bật · &lt;tên tài khoản&gt;" / "Chưa bật", công tắc ON/OFF),
    /// cài đặt âm báo &amp; nhắc lặp lưu theo máy ở chân trái, khung tài khoản, cửa hàng nhận đơn &amp; polling bên phải.
    /// </summary>
    internal sealed partial class AppFoodConfigPanel : Panel
    {
        private sealed class FieldRow
        {
            public AppFoodProviderField Field;
            public Label Caption;
            public InputBox Box;
        }

        private const int MaxExtraFields = 6;

        private readonly UserSession _session;
        private readonly AppFoodService _service;
        private readonly bool _multiStore;
        private readonly Panel _topBar = new Panel { Dock = DockStyle.Top };
        private readonly LookupCombo _store = new LookupCombo { DropDownStyle = ComboBoxStyle.DropDownList, FlatStyle = FlatStyle.Flat };
        private readonly Panel _left = new Panel { Dock = DockStyle.Left };
        private readonly Panel _cardHost = new Panel { Dock = DockStyle.Fill };
        private readonly List<AppFoodPlatformCard> _cards = new List<AppFoodPlatformCard>();
        private readonly Panel _leftFooter = new Panel { Dock = DockStyle.Bottom };
        private readonly ThemedCheckBox _sound = new ThemedCheckBox { Text = "Phát âm báo đơn mới / hãng hủy (theo máy)", AutoSize = true };
        private readonly Label _remindCap = new Label { Text = "Nhắc lại đơn Mới sau (giây)", AutoSize = false, TextAlign = ContentAlignment.MiddleLeft, UseMnemonic = false };
        private readonly InputBox _remindSeconds = new InputBox();
        private readonly Label _remindHint = new Label { Text = "0 = 1 lần", AutoSize = false, TextAlign = ContentAlignment.MiddleLeft, UseMnemonic = false, Tag = "muted" };
        private readonly Panel _divider = new Panel { Dock = DockStyle.Left, Tag = "border" };
        private readonly Panel _right = new Panel { Dock = DockStyle.Fill, AutoScroll = false };

        private readonly Label _title = new Label { AutoSize = false, UseMnemonic = false, TextAlign = ContentAlignment.MiddleLeft };
        private readonly Label _guide = new Label { AutoSize = false, UseMnemonic = false, Tag = "muted" };
        private readonly ThemedCheckBox _enabled = new ThemedCheckBox { Text = "Bật nền tảng này", AutoSize = true };
        private readonly InputBox _warnMinutes = new InputBox();
        private readonly InputBox _accountName = new InputBox { Placeholder = "Tên cửa hàng hiển thị (tùy chọn)" };
        private readonly Label _receiveStoreCap = new Label { Text = "Cửa hàng nhận đơn", AutoSize = false, TextAlign = ContentAlignment.MiddleLeft, UseMnemonic = false };
        private readonly LookupCombo _receiveStore = new LookupCombo { DropDownStyle = ComboBoxStyle.DropDownList, FlatStyle = FlatStyle.Flat };
        private readonly FieldFrame _receiveStoreFrame;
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
            _session = session ?? AppSession.Current;
            _service = service;
            _multiStore = session != null && session.Stores != null && session.Stores.Count > 1;
            DoubleBuffered = true;
            float s = DeviceDpi / 96f;
            _scale = s;
            Font font = AppFoodUi.Font();

            _topBar.Height = (int)(40 * s);
            _topBar.Padding = new Padding((int)(12 * s), (int)(2 * s), (int)(12 * s), (int)(2 * s));
            _topBar.Visible = _multiStore;
            _store.Font = font;
            _store.SetItems(BuildSessionStoreItems("Tất cả (dùng chung)"));
            _store.SelectedIndex = 0;
            _store.CatalogLink = CatalogLinks.ForFilter(CatalogLinks.Stores(_session, LoadStoreFilterItems));
            var storeFrame = new FieldFrame(_store, 0);
            _frames.Add(storeFrame);
            Panel grp = AppFoodUi.LabeledField(s, font, "Cửa hàng", storeFrame, 260);
            grp.Location = new Point((int)(4 * s), (int)(1 * s));
            _topBar.Controls.Add(grp);

            _receiveStore.Font = font;
            _receiveStore.SetItems(BuildSessionStoreItems("(Theo cửa hàng đăng nhập)"));
            _receiveStore.SelectedIndex = 0;
            _receiveStore.CatalogLink = CatalogLinks.ForFilter(CatalogLinks.Stores(_session, LoadReceiveStoreFilterItems));
            _receiveStoreFrame = new FieldFrame(_receiveStore, 0);
            _frames.Add(_receiveStoreFrame);

            _left.Width = (int)(360 * s);
            _left.Padding = new Padding((int)(12 * s), (int)(8 * s), (int)(10 * s), (int)(8 * s));

            _leftFooter.Height = (int)(74 * s);
            _sound.Font = AppFoodUi.Font(9.5f);
            _sound.Checked = AppFoodUi.SoundEnabled;
            _sound.Location = new Point(0, (int)(4 * s));

            _remindCap.Font = AppFoodUi.Font(9.5f);
            _remindCap.SetBounds(0, (int)(34 * s), (int)(192 * s), (int)(30 * s));
            _remindSeconds.Inner.Font = font;
            _remindSeconds.Text = AppFoodUi.RemindNewOrderSeconds.ToString(CultureInfo.InvariantCulture);
            _remindSeconds.SetBounds((int)(196 * s), (int)(34 * s), (int)(62 * s), (int)(30 * s));
            _remindHint.Font = AppFoodUi.Font(8.5f);
            _remindHint.SetBounds((int)(264 * s), (int)(34 * s), (int)(74 * s), (int)(30 * s));

            _leftFooter.Controls.Add(_sound);
            _leftFooter.Controls.Add(_remindCap);
            _leftFooter.Controls.Add(_remindSeconds);
            _leftFooter.Controls.Add(_remindHint);

            _left.Controls.Add(_cardHost);
            _left.Controls.Add(_leftFooter);
            _cardHost.BringToFront();

            _divider.Width = Math.Max(1, (int)s);
            _right.Padding = new Padding((int)(16 * s), (int)(8 * s), (int)(16 * s), (int)(8 * s));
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
            _y = (int)(2 * s);
            _title.Font = AppFoodUi.Font(11.5f, true);
            _title.SetBounds(0, _y, (int)(680 * s), (int)(24 * s));
            _right.Controls.Add(_title);
            _y += (int)(28 * s);

            _enabled.Font = font;
            _enabled.Location = new Point(0, _y + (int)(4 * s));
            var warnCap = new Label { Text = "Cảnh báo đơn mới (phút)", Font = font, AutoSize = false, TextAlign = ContentAlignment.MiddleLeft, UseMnemonic = false };
            warnCap.SetBounds((int)(180 * s), _y, (int)(180 * s), (int)(30 * s));
            _warnMinutes.Inner.Font = font;
            _warnMinutes.SetBounds((int)(364 * s), _y, (int)(72 * s), (int)(30 * s));
            _right.Controls.Add(_enabled);
            _right.Controls.Add(warnCap);
            _right.Controls.Add(_warnMinutes);
            _y += (int)(36 * s);

            // Hàng 2: Tên tài khoản + Cửa hàng nhận đơn (chỉ hiện khi chia cửa hàng và đang sửa kết nối dùng chung; §3.5)
            var accCap = new Label { Text = "Tên tài khoản", Font = font, AutoSize = false, TextAlign = ContentAlignment.MiddleLeft, UseMnemonic = false };
            accCap.SetBounds(0, _y, (int)(116 * s), (int)(30 * s));
            _accountName.Inner.Font = font;
            _accountName.SetBounds((int)(120 * s), _y, (int)((_multiStore ? 220 : 400) * s), (int)(30 * s));
            _right.Controls.Add(accCap);
            _right.Controls.Add(_accountName);

            _receiveStoreCap.Font = font;
            _receiveStoreCap.SetBounds((int)(352 * s), _y, (int)(134 * s), (int)(30 * s));
            _receiveStoreFrame.SetBounds((int)(490 * s), _y, (int)(196 * s), (int)(30 * s));
            _receiveStoreCap.Visible = _multiStore;
            _receiveStoreFrame.Visible = _multiStore;
            _right.Controls.Add(_receiveStoreCap);
            _right.Controls.Add(_receiveStoreFrame);
            _y += (int)(36 * s);

            // Hàng 3: Merchant ID + Client ID
            var merCap = new Label { Text = "Merchant ID *", Font = font, AutoSize = false, TextAlign = ContentAlignment.MiddleLeft, UseMnemonic = false };
            merCap.SetBounds(0, _y, (int)(116 * s), (int)(30 * s));
            _merchantId.Inner.Font = font;
            _merchantId.SetBounds((int)(120 * s), _y, (int)(220 * s), (int)(30 * s));
            var cliCap = new Label { Text = "Client ID", Font = font, AutoSize = false, TextAlign = ContentAlignment.MiddleLeft, UseMnemonic = false };
            cliCap.SetBounds((int)(352 * s), _y, (int)(76 * s), (int)(30 * s));
            _clientId.Inner.Font = font;
            _clientId.SetBounds((int)(432 * s), _y, (int)(254 * s), (int)(30 * s));
            _right.Controls.Add(merCap);
            _right.Controls.Add(_merchantId);
            _right.Controls.Add(cliCap);
            _right.Controls.Add(_clientId);
            _y += (int)(36 * s);

            // Hàng 4: Client Secret
            AddInputRow(s, font, "Client Secret", _clientSecret, 400);

            for (int i = 0; i < MaxExtraFields; i++)
            {
                var box = new InputBox();
                box.Inner.Font = font;
                var cap = new Label { Font = font, AutoSize = false, TextAlign = ContentAlignment.MiddleLeft, UseMnemonic = false };
                cap.SetBounds(0, _y, (int)(116 * s), (int)(30 * s));
                box.SetBounds((int)(120 * s), _y, (int)(400 * s), (int)(30 * s));
                _right.Controls.Add(cap);
                _right.Controls.Add(box);
                _extraFields.Add(new FieldRow { Caption = cap, Box = box });
                _y += (int)(36 * s);
            }

            int belowStart = _right.Controls.Count;

            // Hàng 5: Chu kỳ hỏi + Tự nhận đơn
            var pollCap = new Label { Text = "Chu kỳ hỏi (giây)", Font = font, AutoSize = false, TextAlign = ContentAlignment.MiddleLeft, UseMnemonic = false };
            pollCap.SetBounds(0, _y, (int)(116 * s), (int)(30 * s));
            _pollSeconds.Inner.Font = font;
            _pollSeconds.SetBounds((int)(120 * s), _y, (int)(64 * s), (int)(30 * s));
            var pollHint = new Label { Text = "10–120s", Font = AppFoodUi.Font(9f), AutoSize = false, TextAlign = ContentAlignment.MiddleLeft, UseMnemonic = false, Tag = "muted" };
            pollHint.SetBounds((int)(190 * s), _y, (int)(70 * s), (int)(30 * s));
            _autoAccept.Font = font;
            _autoAccept.Location = new Point((int)(270 * s), _y + (int)(4 * s));
            var autoCap = new Label { Text = "sau (giây)", Font = font, AutoSize = false, TextAlign = ContentAlignment.MiddleLeft, UseMnemonic = false };
            autoCap.SetBounds((int)(426 * s), _y, (int)(68 * s), (int)(30 * s));
            _autoAcceptSeconds.Inner.Font = font;
            _autoAcceptSeconds.SetBounds((int)(498 * s), _y, (int)(66 * s), (int)(30 * s));
            _right.Controls.Add(pollCap);
            _right.Controls.Add(_pollSeconds);
            _right.Controls.Add(pollHint);
            _right.Controls.Add(_autoAccept);
            _right.Controls.Add(autoCap);
            _right.Controls.Add(_autoAcceptSeconds);
            _y += (int)(36 * s);

            // Hàng 6: Kiểm tra kết nối + kết quả bền ngay cạnh
            _btnTest.Font = font;
            _btnTest.SetBounds((int)(120 * s), _y, (int)(160 * s), (int)(34 * s));
            _testResult.Font = AppFoodUi.Font(9.5f);
            _testResult.TextAlign = ContentAlignment.MiddleLeft;
            _testResult.SetBounds((int)(290 * s), _y, (int)(396 * s), (int)(34 * s));
            _right.Controls.Add(_btnTest);
            _right.Controls.Add(_testResult);
            _y += (int)(38 * s);

            // Hàng 7: Chế độ
            var modeCap = new Label { Text = "Chế độ", Font = font, AutoSize = false, TextAlign = ContentAlignment.MiddleLeft, UseMnemonic = false };
            modeCap.SetBounds(0, _y, (int)(116 * s), (int)(26 * s));
            _modeManual.Font = font;
            _modeAuto.Font = font;
            _modePanel.SetBounds((int)(120 * s), _y, (int)(340 * s), (int)(26 * s));
            _modeManual.Location = new Point(0, (int)(2 * s));
            _modeAuto.Location = new Point((int)(130 * s), (int)(2 * s));
            _modePanel.Controls.Add(_modeManual);
            _modePanel.Controls.Add(_modeAuto);
            _right.Controls.Add(modeCap);
            _right.Controls.Add(_modePanel);
            _y += (int)(26 * s);

            _modeNote.Font = AppFoodUi.Font(9f);
            _modeNote.SetBounds((int)(120 * s), _y, (int)(560 * s), (int)(20 * s));
            _right.Controls.Add(_modeNote);
            _y += (int)(24 * s);

            // Hàng 8: Lưu / Hủy thay đổi
            _btnSave.Font = font;
            _btnRevert.Font = font;
            _btnSave.SetBounds((int)(120 * s), _y, (int)(116 * s), (int)(34 * s));
            _btnRevert.SetBounds((int)(246 * s), _y, (int)(136 * s), (int)(34 * s));
            _right.Controls.Add(_btnSave);
            _right.Controls.Add(_btnRevert);
            _y += (int)(40 * s);

            _guide.Font = AppFoodUi.Font(8.5f);
            _guide.SetBounds(0, _y, (int)(686 * s), (int)(92 * s));
            _right.Controls.Add(_guide);

            _buttons.AddRange(new[] { _btnTest, _btnSave, _btnRevert });
            for (int i = belowStart; i < _right.Controls.Count; i++)
                _belowTops[_right.Controls[i]] = _right.Controls[i].Top;
        }

        private void AddInputRow(float s, Font font, string caption, InputBox box, int width)
        {
            var cap = new Label { Text = caption, Font = font, AutoSize = false, TextAlign = ContentAlignment.MiddleLeft, UseMnemonic = false };
            cap.SetBounds(0, _y, (int)(116 * s), (int)(30 * s));
            box.Inner.Font = font;
            box.SetBounds((int)(120 * s), _y, (int)(width * s), (int)(30 * s));
            _right.Controls.Add(cap);
            _right.Controls.Add(box);
            _y += (int)(36 * s);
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
            _cardHost.BackColor = t.Background;
            _leftFooter.BackColor = t.Background;
            _right.BackColor = t.Background;
            _modePanel.BackColor = t.Background;
            _divider.BackColor = Draw.StrongBorder(t);
            foreach (FieldFrame f in _frames)
                f.ApplyTheme(t, t.Background);
            foreach (FlatButton b in _buttons)
                ThemeApplier.ApplyButton(b, t, b.Tag as string);
            foreach (AppFoodPlatformCard card in _cards)
                card.ApplyCardTheme(t);
            _title.ForeColor = t.Text;
            _remindCap.ForeColor = t.Text;
            _remindHint.ForeColor = t.TextMuted;
            PaintTestResult(t);
        }

        private void RebuildCards()
        {
            _cardHost.SuspendLayout();
            try
            {
                foreach (AppFoodPlatformCard old in _cards)
                    old.Dispose();
                _cards.Clear();
                _cardHost.Controls.Clear();

                int cardH = (int)(58 * _scale);
                int gap = (int)(6 * _scale);
                int cardW = Math.Max((int)(280 * _scale), _left.Width - _left.Padding.Horizontal);

                for (int i = 0; i < _connections.Count; i++)
                {
                    int index = i;
                    AppFoodConnection conn = _connections[i];
                    var card = new AppFoodPlatformCard(conn, _scale)
                    {
                        Location = new Point(0, i * (cardH + gap)),
                        Size = new Size(cardW, cardH),
                        Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
                    };
                    card.CardSelected += delegate { SelectPlatformIndex(index); };
                    card.ToggleRequested += delegate { TogglePlatformCard(index); };
                    _cardHost.Controls.Add(card);
                    _cards.Add(card);
                }
            }
            finally
            {
                _cardHost.ResumeLayout();
            }
        }

        private void UpdateCardSelections()
        {
            for (int i = 0; i < _cards.Count; i++)
                _cards[i].IsSelected = i == _selectedIndex;
        }

        internal ComboBox StoreComboForTest { get { return _store; } }
        internal bool StoreSelectorVisibleForTest { get { return _topBar.Visible; } }
        internal InputBox ClientSecretBoxForTest { get { return _clientSecret; } }
        internal FlatButton SaveButtonForTest { get { return _btnSave; } }
        internal InputBox AccountNameBoxForTest { get { return _accountName; } }
        internal InputBox RemindSecondsBoxForTest { get { return _remindSeconds; } }
        internal ThemedCheckBox EnabledCheckForTest { get { return _enabled; } }
        internal ComboBox ReceiveStoreComboForTest { get { return _receiveStore; } }
        internal bool ReceiveStoreVisibleForTest { get { return _receiveStoreFrame.Visible; } }
        internal IList<AppFoodPlatformCard> PlatformCardsForTest { get { return _cards; } }
        internal void SelectPlatformForTest(int index) { SelectPlatformIndex(index); }

        internal bool SelectStoreForTest(string storeId)
        {
            return SelectStoreOption(_store, storeId);
        }

        internal bool SelectReceiveStoreForTest(string storeId)
        {
            return SelectStoreOption(_receiveStore, storeId);
        }

        private IList<LookupItem> BuildSessionStoreItems(string emptyLabel)
        {
            var items = new List<LookupItem> { new LookupItem { Id = "", Name = emptyLabel } };
            if (_session != null && _session.Stores != null)
            {
                foreach (StoreRecord st in _session.Stores)
                    items.Add(new LookupItem { Id = st.Id, Name = st.Name });
            }
            return items;
        }

        private IList<LookupItem> LoadStoreFilterItems()
        {
            return LoadAllowedStoreItems("Tất cả (dùng chung)");
        }

        private IList<LookupItem> LoadReceiveStoreFilterItems()
        {
            return LoadAllowedStoreItems("(Theo cửa hàng đăng nhập)");
        }

        private IList<LookupItem> LoadAllowedStoreItems(string emptyLabel)
        {
            if (_session == null || string.IsNullOrEmpty(_session.DatabasePath))
                return BuildSessionStoreItems(emptyLabel);
            try
            {
                var repo = new FormRepository(_session.DatabasePath);
                List<LookupItem> allStores = repo.LoadAll("DCUAHANG");
                List<string> userIds = _session.Stores == null
                    ? new List<string>()
                    : _session.Stores.Select(x => x.Id).ToList();
                if (!_session.IsAdmin && userIds.Count == 0 && !string.IsNullOrEmpty(_session.UserId))
                    userIds = repo.LoadStoresOfUser(_session.UserId).Select(x => x.Id).ToList();
                List<string> allowed = FundLedgerRules.AllowedStores(_session.IsAdmin, allStores.Select(x => x.Id).ToList(), userIds);
                var items = new List<LookupItem> { new LookupItem { Id = "", Name = emptyLabel } };
                foreach (LookupItem st in allStores)
                    if (allowed.Contains(st.Id))
                        items.Add(st);
                return items;
            }
            catch (DataAccessException)
            {
                return BuildSessionStoreItems(emptyLabel);
            }
        }

        private static bool SelectStoreOption(ComboBox combo, string storeId)
        {
            for (int i = 0; i < combo.Items.Count; i++)
            {
                var opt = combo.Items[i] as LookupItem;
                if (opt != null && string.Equals(opt.Id ?? "", storeId ?? "", StringComparison.OrdinalIgnoreCase))
                {
                    combo.SelectedIndex = i;
                    return true;
                }
            }
            return false;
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
