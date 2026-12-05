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
    /// Tab "Cấu hình kết nối" hóa đơn điện tử (giao-dien.md §2), chỉ admin: cửa hàng bên trái,
    /// bên phải nhà cung cấp, môi trường, ô riêng theo nhà cung cấp, kiểm tra kết nối, dải ký hiệu, thuế suất, Đang dùng.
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

        private const int MaxFields = 4;

        private readonly UserSession _session;
        private readonly ThemedListBox _stores = new ThemedListBox { Dock = DockStyle.Left, IntegralHeight = false, BorderStyle = BorderStyle.None };
        private readonly Panel _right = new Panel { Dock = DockStyle.Fill };
        private readonly ComboBox _provider = Combo();
        private readonly ComboBox _env = Combo();
        private readonly Label _envWarn = new Label { AutoSize = false, UseMnemonic = false };
        private readonly Label _guide = new Label { AutoSize = false, UseMnemonic = false, Tag = "muted" };
        private readonly List<FieldRow> _fields = new List<FieldRow>();
        private readonly FlatButton _test = new FlatButton { Text = "Kiểm tra kết nối" };
        private readonly Label _testResult = new Label { AutoSize = false, UseMnemonic = false, AutoEllipsis = true };
        private readonly ComboBox _symbol = Combo();
        private readonly FlatButton _getSymbols = new FlatButton { Text = "Lấy danh sách" };
        private readonly ComboBox _tax = Combo();
        private readonly Label _taxNote = new Label { AutoSize = false, UseMnemonic = false, Tag = "muted", Text = "Dùng khi bill không cộng thuế; giá bán coi là đã gồm thuế." };
        private readonly ThemedCheckBox _active = new ThemedCheckBox { Text = "Đang dùng", AutoSize = true };
        private readonly FlatButton _save = new FlatButton { Text = "Lưu", Tag = "primary" };
        private readonly FlatButton _revert = new FlatButton { Text = "Hủy thay đổi" };
        private readonly Label _denied = new Label { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter, Text = "Chỉ quản trị viên được cấu hình kết nối hóa đơn điện tử." };
        private readonly List<FieldFrame> _frames = new List<FieldFrame>();
        private readonly List<FlatButton> _buttons = new List<FlatButton>();

        private int _row;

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
            Font font = EInvoiceUi.Font();
            _stores.Font = font;
            _stores.ItemHeight = (int)(32 * s);
            _right.Padding = new Padding((int)(16 * s), (int)(10 * s), (int)(16 * s), 0);
            BuildRight(s, font);
            Controls.Add(_right);
            Controls.Add(new Panel { Dock = DockStyle.Left, Width = Math.Max(1, (int)s), Tag = "border" });
            BuildLeft(s, font);
            Controls.Add(_left);

            WireEvents();
            ThemeManager.ThemeChanged += OnThemeChanged;
            ApplyTheme(ThemeManager.Current);
            LoadAll();
            LoadGroups();
        }

        private static ComboBox Combo()
        {
            return new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, FlatStyle = FlatStyle.Flat };
        }

        // ------------------------------------------------------------------ Dựng giao diện

        private void BuildRight(float s, Font font)
        {
            AddRow(s, font, "Nhà cung cấp", Frame(_provider), 300, null, 0);
            _envWarn.Text = "Hóa đơn phát hành thật, gửi cơ quan thuế";
            _envWarn.Font = EInvoiceUi.Font(10f, true);
            AddRow(s, font, "Môi trường", Frame(_env), 160, _envWarn, 380);
            _guide.Font = EInvoiceUi.Font(9.5f);
            _guide.SetBounds(Left0(s), Y(s), (int)(720 * s), (int)(26 * s));
            _right.Controls.Add(_guide);
            _row++;
            for (int i = 0; i < MaxFields; i++)
            {
                var box = new InputBox();
                box.Inner.Font = font;
                var cap = new Label { Font = font, AutoSize = false, TextAlign = ContentAlignment.MiddleLeft, UseMnemonic = false };
                cap.SetBounds(Left0(s), Y(s), (int)(170 * s), (int)(32 * s));
                box.SetBounds(Left0(s) + (int)(175 * s), Y(s), (int)(420 * s), (int)(32 * s));
                _right.Controls.Add(cap);
                _right.Controls.Add(box);
                _fields.Add(new FieldRow { Caption = cap, Box = box });
                _row++;
            }
            _testResult.Font = font;
            AddButtonRow(s, font, _test, 170, _testResult);
            _getSymbols.Font = font;
            AddRow(s, font, "Dải ký hiệu", Frame(_symbol), 300, _getSymbols, 140);
            _taxNote.Font = EInvoiceUi.Font(9.5f);
            AddRow(s, font, "Thuế suất mặc định", Frame(_tax), 220, _taxNote, 420);
            _active.Font = font;
            _active.Location = new Point(Left0(s) + (int)(175 * s), Y(s) + (int)(6 * s));
            _right.Controls.Add(_active);
            _row++;
            _save.Font = font;
            _revert.Font = font;
            _save.SetBounds(Left0(s) + (int)(175 * s), Y(s) + (int)(8 * s), (int)(120 * s), (int)(38 * s));
            _revert.SetBounds(Left0(s) + (int)(305 * s), Y(s) + (int)(8 * s), (int)(140 * s), (int)(38 * s));
            _right.Controls.Add(_save);
            _right.Controls.Add(_revert);
            _buttons.AddRange(new[] { _test, _getSymbols, _save, _revert });

            foreach (Item it in EnvItems())
                _env.Items.Add(it);
            foreach (string code in EInvoiceTaxCodes.All)
                _tax.Items.Add(new Item { Text = EInvoiceTaxCodes.Text(code), Value = code });
            foreach (IEInvoiceProvider p in EInvoiceProviderRegistry.All())
                _provider.Items.Add(new Item { Text = p.DisplayName + (p.Supported ? "" : " (chưa hỗ trợ)"), Value = p });
        }

        private static IEnumerable<Item> EnvItems()
        {
            yield return new Item { Text = "Thử", Value = EInvoiceEnvironment.Test };
            yield return new Item { Text = "Thật", Value = EInvoiceEnvironment.Production };
        }

        private FieldFrame Frame(ComboBox combo)
        {
            combo.Font = EInvoiceUi.Font();
            var f = new FieldFrame(combo, 0);
            _frames.Add(f);
            return f;
        }

        private static int Left0(float s)
        {
            return 0;
        }

        private int Y(float s)
        {
            return (int)(_row * 40 * s);
        }

        private void AddRow(float s, Font font, string caption, Control field, int width, Control extra, int extraWidth)
        {
            var cap = new Label { Text = caption, Font = font, AutoSize = false, TextAlign = ContentAlignment.MiddleLeft, UseMnemonic = false };
            cap.SetBounds(Left0(s), Y(s), (int)(170 * s), (int)(32 * s));
            field.SetBounds(Left0(s) + (int)(175 * s), Y(s), (int)(width * s), (int)(32 * s));
            _right.Controls.Add(cap);
            _right.Controls.Add(field);
            if (extra != null)
            {
                extra.SetBounds(field.Right + (int)(10 * s), Y(s), (int)(extraWidth * s), (int)(32 * s));
                _right.Controls.Add(extra);
            }
            _row++;
        }

        private void AddButtonRow(float s, Font font, FlatButton button, int width, Label result)
        {
            button.Font = font;
            button.SetBounds(Left0(s) + (int)(175 * s), Y(s), (int)(width * s), (int)(34 * s));
            result.SetBounds(button.Right + (int)(10 * s), Y(s), (int)(560 * s), (int)(34 * s));
            result.TextAlign = ContentAlignment.MiddleLeft;
            _right.Controls.Add(button);
            _right.Controls.Add(result);
            _row++;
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
            foreach (Control c in Controls)
                if (c is Panel && (c.Tag as string) == "border")
                    c.BackColor = Draw.StrongBorder(t);
            _stores.BackColor = t.Surface;
            ApplyLeftTheme(t);
            foreach (FieldFrame f in _frames)
                f.ApplyTheme(t, t.Background);
            foreach (FlatButton b in _buttons)
                ThemeApplier.ApplyButton(b, t, b.Tag as string);
            _envWarn.ForeColor = t.Danger;
            _denied.ForeColor = t.TextMuted;
            PaintTestResult(t);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
                ThemeManager.ThemeChanged -= OnThemeChanged;
            base.Dispose(disposing);
        }
    }
}
