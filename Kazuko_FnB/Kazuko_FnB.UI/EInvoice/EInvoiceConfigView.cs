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
    /// Tab "Cấu hình kết nối" hóa đơn điện tử (giao-dien.md §2, hddt-appfood-kzpos §2.1–§2.4, §3.1), chỉ admin:
    /// cửa hàng 5 trạng thái bên trái; bên phải nhà cung cấp, ba lớp an toàn (Lưu → Kiểm tra → Bật phát hành),
    /// tự đọc dải ký hiệu, chế độ Thủ công/Tự động, cổng chờ MISA/FPT.
    /// </summary>
    internal sealed partial class EInvoiceConfigView : Panel
    {
        private sealed class Item
        {
            public string Text;
            public object Value;
            public override string ToString() { return Text; }
        }

        private sealed class FieldRow
        {
            public EInvoiceProviderField Field;
            public Label Caption;
            public InputBox Box;
        }

        // VNPT cần 6 ô, thêm ô "URL máy thử" khi chạy --hddt-may-thu (hddt-vnpt/index.md, nha-cung-cap.md §5.2).
        private const int MaxFields = 8;

        private float _scale = 1f;
        private readonly UserSession _session;
        private readonly EInvoiceStoreListBox _stores = new EInvoiceStoreListBox { Dock = DockStyle.Left };
        private readonly Panel _right = new Panel { Dock = DockStyle.Fill };

        private readonly Label _providerCap = MakeCaption("Nhà cung cấp");
        private readonly ComboBox _provider = Combo();
        private FieldFrame _providerFrame;
        private readonly Label _placeholderNotice = new Label { AutoSize = false, UseMnemonic = false, Visible = false };

        private readonly List<FieldRow> _fields = new List<FieldRow>();

        private readonly Label _bkavSignCap = MakeCaption("Chế độ ký");
        private readonly Panel _bkavSignPanel = new Panel();
        private readonly ThemedRadioButton _bkavCreateOnly = new ThemedRadioButton { Text = "Tạo hóa đơn", AutoSize = true };
        private readonly Label _bkavCreateOnlyNote = new Label { AutoSize = false, UseMnemonic = false, Tag = "muted", Text = "Đẩy hóa đơn sang Bkav ký" };
        private readonly ThemedRadioButton _bkavCreateSignHsm = new ThemedRadioButton { Text = "Tạo & ký HSM", AutoSize = true, Checked = true };
        private readonly Label _bkavCreateSignHsmNote = new Label { AutoSize = false, UseMnemonic = false, Tag = "muted", Text = "Chỉ khi tài khoản Bkav đã có HSM" };

        private readonly Label _mobifoneTypeCap = MakeCaption("Loại hóa đơn");
        private readonly Label _mobifoneTypeLabel = new Label { AutoSize = false, UseMnemonic = false, TextAlign = ContentAlignment.MiddleLeft, Text = EInvoiceConfigRules.MobifoneInvoiceTypeText };

        private readonly FlatButton _test = new FlatButton { Text = "Kiểm tra kết nối (không phát hành)" };
        private readonly Label _testResult = new Label { AutoSize = false, UseMnemonic = false, AutoEllipsis = true, TextAlign = ContentAlignment.MiddleLeft };

        private readonly Label _bkavSymbolNote = new Label { AutoSize = false, UseMnemonic = false, TextAlign = ContentAlignment.MiddleLeft, Text = EInvoiceConfigRules.BkavAutoSymbolText };
        private readonly Label _symbolCap = MakeCaption("Dải ký hiệu");
        private readonly ComboBox _symbol = Combo();
        private FieldFrame _symbolFrame;
        private readonly FlatButton _getSymbols = new FlatButton { Text = "Lấy danh sách" };
        private readonly Label _templateCap = MakeCaption("Mẫu số");
        private readonly InputBox _templateCodeBox = new InputBox();
        private readonly Label _symbolCodeCap = MakeCaption("Ký hiệu");
        private readonly InputBox _symbolBox = new InputBox();

        private readonly Label _taxCap = MakeCaption("Thuế suất mặc định");
        private readonly ComboBox _tax = Combo();
        private FieldFrame _taxFrame;
        private readonly Label _taxNote = new Label { AutoSize = false, UseMnemonic = false, Tag = "muted", TextAlign = ContentAlignment.MiddleLeft, Text = "Dùng khi bill không cộng thuế; giá bán coi là đã gồm thuế." };

        private readonly ThemedCheckBox _active = new ThemedCheckBox { Text = "Bật phát hành", AutoSize = true };
        private readonly Label _modeCap = MakeCaption("Chế độ phát hành");
        private readonly Panel _modePanel = new Panel();
        private readonly ThemedRadioButton _modeManual = new ThemedRadioButton { Text = "Thủ công", AutoSize = true, Checked = true };
        private readonly Label _modeManualNote = new Label { AutoSize = false, UseMnemonic = false, Tag = "muted", Text = "Thu ngân bấm Xuất HĐĐT cho từng bill trong Danh sách HĐĐT hoặc Quản lý bán hàng." };
        private readonly ThemedRadioButton _modeAuto = new ThemedRadioButton { Text = "Tự động sau thanh toán", AutoSize = true };
        private readonly Label _modeAutoNote = new Label { AutoSize = false, UseMnemonic = false, Tag = "muted", Text = "Bill thanh toán xong tự xuất HĐĐT với người mua mặc định; chỉ áp dụng từ lúc bật." };

        private readonly ToolTip _toolTip = new ToolTip();
        private readonly FlatButton _save = new FlatButton { Text = "Lưu", Tag = "primary" };
        private readonly FlatButton _revert = new FlatButton { Text = "Hủy thay đổi" };
        private readonly Label _denied = new Label { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter, Text = "Chỉ quản trị viên được cấu hình kết nối hóa đơn điện tử." };
        private readonly List<FieldFrame> _frames = new List<FieldFrame>();
        private readonly List<FlatButton> _buttons = new List<FlatButton>();
        private int _contentBottom;

        public EInvoiceConfigView(UserSession session)
        {
            _session = session;
            DoubleBuffered = true;
            if (!session.IsAdmin)
            {
                _denied.Font = EInvoiceUi.Font(11f);
                Controls.Add(_denied);
                ThemeManager.ThemeChanged += OnThemeChanged;
                ApplyTheme(ThemeManager.Current);
                return;
            }
            float s = DeviceDpi / 96f;
            _scale = s;
            Font font = EInvoiceUi.Font();
            _stores.Font = font;
            _stores.ItemHeight = (int)(48 * s);
            _stores.Width = (int)(290 * s);
            _right.Padding = new Padding((int)(16 * s), (int)(8 * s), (int)(16 * s), (int)(8 * s));
            _right.AutoScroll = true;

            BuildRight(s, font);
            Controls.Add(_right);
            Controls.Add(new Panel { Dock = DockStyle.Left, Width = Math.Max(1, (int)s), Tag = "border" });
            Controls.Add(_stores);

            WireEvents();
            ThemeManager.ThemeChanged += OnThemeChanged;
            ApplyTheme(ThemeManager.Current);
            LoadAll();
        }

        private static ComboBox Combo()
        {
            return new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, FlatStyle = FlatStyle.Flat };
        }

        private static Label MakeCaption(string text)
        {
            return new Label { Text = text, AutoSize = false, TextAlign = ContentAlignment.MiddleLeft, UseMnemonic = false };
        }

        // ------------------------------------------------------------------ Dựng giao diện

        private void BuildRight(float s, Font font)
        {
            Font small = EInvoiceUi.Font(9f);
            _providerFrame = Frame(_provider);
            _symbolFrame = Frame(_symbol);
            _taxFrame = Frame(_tax);

            _providerCap.Font = font;
            _placeholderNotice.Font = EInvoiceUi.Font(10.5f);
            _right.Controls.Add(_providerCap);
            _right.Controls.Add(_providerFrame);
            _right.Controls.Add(_placeholderNotice);

            for (int i = 0; i < MaxFields; i++)
            {
                var box = new InputBox();
                box.Inner.Font = font;
                var cap = MakeCaption("");
                cap.Font = font;
                _right.Controls.Add(cap);
                _right.Controls.Add(box);
                _fields.Add(new FieldRow { Caption = cap, Box = box });
            }

            _bkavSignCap.Font = font;
            _bkavCreateOnly.Font = font;
            _bkavCreateOnlyNote.Font = small;
            _bkavCreateSignHsm.Font = font;
            _bkavCreateSignHsmNote.Font = small;
            _bkavCreateOnly.Location = new Point(0, 0);
            _bkavCreateOnlyNote.SetBounds((int)(20 * s), (int)(20 * s), (int)(220 * s), (int)(18 * s));
            _bkavCreateSignHsm.Location = new Point((int)(250 * s), 0);
            _bkavCreateSignHsmNote.SetBounds((int)(270 * s), (int)(20 * s), (int)(260 * s), (int)(18 * s));
            _bkavSignPanel.Controls.Add(_bkavCreateOnly);
            _bkavSignPanel.Controls.Add(_bkavCreateOnlyNote);
            _bkavSignPanel.Controls.Add(_bkavCreateSignHsm);
            _bkavSignPanel.Controls.Add(_bkavCreateSignHsmNote);
            _right.Controls.Add(_bkavSignCap);
            _right.Controls.Add(_bkavSignPanel);

            _mobifoneTypeCap.Font = font;
            _mobifoneTypeLabel.Font = font;
            _right.Controls.Add(_mobifoneTypeCap);
            _right.Controls.Add(_mobifoneTypeLabel);

            _test.Font = font;
            _testResult.Font = EInvoiceUi.Font(9.5f);
            _right.Controls.Add(_test);
            _right.Controls.Add(_testResult);

            _bkavSymbolNote.Font = font;
            _symbolCap.Font = font;
            _getSymbols.Font = font;
            _templateCap.Font = font;
            _templateCodeBox.Inner.Font = font;
            _symbolCodeCap.Font = font;
            _symbolBox.Inner.Font = font;
            _right.Controls.Add(_bkavSymbolNote);
            _right.Controls.Add(_symbolCap);
            _right.Controls.Add(_symbolFrame);
            _right.Controls.Add(_getSymbols);
            _right.Controls.Add(_templateCap);
            _right.Controls.Add(_templateCodeBox);
            _right.Controls.Add(_symbolCodeCap);
            _right.Controls.Add(_symbolBox);

            _taxCap.Font = font;
            _taxNote.Font = small;
            _right.Controls.Add(_taxCap);
            _right.Controls.Add(_taxFrame);
            _right.Controls.Add(_taxNote);

            _active.Font = font;
            _right.Controls.Add(_active);

            _modeCap.Font = font;
            _modeManual.Font = font;
            _modeManualNote.Font = small;
            _modeAuto.Font = font;
            _modeAutoNote.Font = small;
            _modeManual.Location = new Point(0, 0);
            _modeManualNote.SetBounds((int)(20 * s), (int)(19 * s), (int)(540 * s), (int)(17 * s));
            _modeAuto.Location = new Point(0, (int)(38 * s));
            _modeAutoNote.SetBounds((int)(20 * s), (int)(57 * s), (int)(540 * s), (int)(17 * s));
            _modePanel.Controls.Add(_modeManual);
            _modePanel.Controls.Add(_modeManualNote);
            _modePanel.Controls.Add(_modeAuto);
            _modePanel.Controls.Add(_modeAutoNote);
            _right.Controls.Add(_modeCap);
            _right.Controls.Add(_modePanel);

            _save.Font = font;
            _revert.Font = font;
            _right.Controls.Add(_save);
            _right.Controls.Add(_revert);
            _buttons.AddRange(new[] { _test, _getSymbols, _save, _revert });

            foreach (string code in EInvoiceTaxCodes.All)
                _tax.Items.Add(new Item { Text = EInvoiceTaxCodes.Text(code), Value = code });
            foreach (IEInvoiceProvider p in EInvoiceProviderRegistry.All())
                _provider.Items.Add(new Item { Text = EInvoiceConfigRules.ProviderOptionText(p), Value = p });
        }

        private void LayoutRight(IEInvoiceProvider p)
        {
            float s = _scale;
            int padX = _right.Padding.Left;
            int y = _right.Padding.Top;
            int rowH = (int)(28 * s);
            int gap = (int)(4 * s);
            int pitch = rowH + gap;
            int capW = (int)(165 * s);
            int xField = padX + (int)(170 * s);

            _right.SuspendLayout();
            _right.AutoScrollPosition = Point.Empty;

            _providerCap.SetBounds(padX, y, capW, rowH);
            _providerFrame.SetBounds(xField, y, (int)(320 * s), rowH);
            y += pitch;

            bool supported = p != null && p.Supported;
            if (!supported)
            {
                _placeholderNotice.Text = p == null ? "" : EInvoiceConfigRules.PlaceholderNotice(p.DisplayName);
                _placeholderNotice.SetBounds(xField, y + (int)(8 * s), (int)(560 * s), (int)(48 * s));
                _placeholderNotice.Visible = p != null;
                SetSupportedControlsVisible(false);
                _contentBottom = _placeholderNotice.Bottom + (int)(8 * s);
                _right.ResumeLayout(true);
                return;
            }

            _placeholderNotice.Visible = false;

            foreach (FieldRow row in _fields)
            {
                bool show = row.Field != null;
                row.Caption.Visible = show;
                row.Box.Visible = show;
                if (!show)
                    continue;
                row.Caption.SetBounds(padX, y, capW, rowH);
                row.Box.SetBounds(xField, y, (int)(440 * s), rowH);
                y += pitch;
            }

            bool isBkav = EInvoiceConfigRules.IsBkav(p);
            _bkavSignCap.Visible = isBkav;
            _bkavSignPanel.Visible = isBkav;
            if (isBkav)
            {
                _bkavSignCap.SetBounds(padX, y, capW, rowH);
                _bkavSignPanel.SetBounds(xField, y, (int)(560 * s), (int)(40 * s));
                y += (int)(44 * s);
            }

            bool isMobifone = EInvoiceConfigRules.IsMobifone(p);
            _mobifoneTypeCap.Visible = isMobifone;
            _mobifoneTypeLabel.Visible = isMobifone;
            if (isMobifone)
            {
                _mobifoneTypeCap.SetBounds(padX, y, capW, rowH);
                _mobifoneTypeLabel.SetBounds(xField, y, (int)(440 * s), rowH);
                y += pitch;
            }

            _test.Visible = true;
            _testResult.Visible = true;
            _test.SetBounds(xField, y, (int)(280 * s), (int)(30 * s));
            y += (int)(32 * s);
            _testResult.SetBounds(xField, y, (int)(560 * s), (int)(22 * s));
            y += (int)(26 * s);

            _bkavSymbolNote.Visible = isBkav;
            _symbolCap.Visible = !isBkav;
            _symbolFrame.Visible = !isBkav;
            _getSymbols.Visible = !isBkav;
            _templateCap.Visible = !isBkav;
            _templateCodeBox.Visible = !isBkav;
            _symbolCodeCap.Visible = !isBkav;
            _symbolBox.Visible = !isBkav;
            if (isBkav)
            {
                _bkavSymbolNote.SetBounds(xField, y, (int)(440 * s), rowH);
                y += pitch;
            }
            else
            {
                _symbolCap.SetBounds(padX, y, capW, rowH);
                _symbolFrame.SetBounds(xField, y, (int)(290 * s), rowH);
                _getSymbols.SetBounds(xField + (int)(300 * s), y, (int)(140 * s), rowH);
                y += pitch;
                _templateCap.SetBounds(padX, y, capW, rowH);
                _templateCodeBox.SetBounds(xField, y, (int)(215 * s), rowH);
                _symbolCodeCap.SetBounds(xField + (int)(225 * s), y, (int)(55 * s), rowH);
                _symbolBox.SetBounds(xField + (int)(284 * s), y, (int)(215 * s), rowH);
                y += pitch;
            }

            _taxCap.Visible = true;
            _taxFrame.Visible = true;
            _taxNote.Visible = true;
            _taxCap.SetBounds(padX, y, capW, rowH);
            _taxFrame.SetBounds(xField, y, (int)(215 * s), rowH);
            _taxNote.SetBounds(xField + (int)(225 * s), y, (int)(400 * s), rowH);
            y += pitch;

            _active.Visible = true;
            _active.Location = new Point(xField, y + (int)(2 * s));
            y += (int)(26 * s);

            _modeCap.Visible = true;
            _modePanel.Visible = true;
            _modeCap.SetBounds(padX, y, capW, rowH);
            _modePanel.SetBounds(xField, y, (int)(560 * s), (int)(76 * s));
            y += (int)(80 * s);

            _save.Visible = true;
            _revert.Visible = true;
            _save.SetBounds(xField, y, (int)(120 * s), (int)(34 * s));
            _revert.SetBounds(xField + (int)(130 * s), y, (int)(140 * s), (int)(34 * s));
            _contentBottom = _save.Bottom + (int)(8 * s);

            _right.ResumeLayout(true);
        }

        private void SetSupportedControlsVisible(bool visible)
        {
            foreach (FieldRow row in _fields)
            {
                row.Caption.Visible = visible;
                row.Box.Visible = visible;
            }
            _bkavSignCap.Visible = visible;
            _bkavSignPanel.Visible = visible;
            _mobifoneTypeCap.Visible = visible;
            _mobifoneTypeLabel.Visible = visible;
            _test.Visible = visible;
            _testResult.Visible = visible;
            _bkavSymbolNote.Visible = visible;
            _symbolCap.Visible = visible;
            _symbolFrame.Visible = visible;
            _getSymbols.Visible = visible;
            _templateCap.Visible = visible;
            _templateCodeBox.Visible = visible;
            _symbolCodeCap.Visible = visible;
            _symbolBox.Visible = visible;
            _taxCap.Visible = visible;
            _taxFrame.Visible = visible;
            _taxNote.Visible = visible;
            _active.Visible = visible;
            _modeCap.Visible = visible;
            _modePanel.Visible = visible;
            _save.Visible = visible;
            _revert.Visible = visible;
        }

        private FieldFrame Frame(ComboBox combo)
        {
            combo.Font = EInvoiceUi.Font();
            var f = new FieldFrame(combo, 0);
            _frames.Add(f);
            return f;
        }

        // ------------------------------------------------------------------ Giao diện

        private void OnThemeChanged(object sender, EventArgs e)
        {
            ApplyTheme(ThemeManager.Current);
        }

        public void ApplyTheme(ThemeTokens t)
        {
            ThemeApplier.Apply(this, t);
            BackColor = t.Background;
            _right.BackColor = t.Background;
            _modePanel.BackColor = t.Background;
            _bkavSignPanel.BackColor = t.Background;
            foreach (Control c in Controls)
                if (c is Panel && (c.Tag as string) == "border")
                    c.BackColor = Draw.StrongBorder(t);
            _stores.BackColor = t.Surface;
            _stores.ForeColor = t.Text;
            foreach (FieldFrame f in _frames)
                f.ApplyTheme(t, t.Background);
            foreach (FlatButton b in _buttons)
                ThemeApplier.ApplyButton(b, t, b.Tag as string);
            _denied.ForeColor = t.TextMuted;
            _placeholderNotice.ForeColor = t.TextMuted;
            _bkavSymbolNote.ForeColor = t.TextMuted;
            _mobifoneTypeLabel.ForeColor = t.Text;
            PaintTestResult(t);
            _stores.Invalidate();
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
