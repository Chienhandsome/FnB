using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Controls;

namespace Kazuko_FnB.UI
{
    /// <summary>
    /// Tab "Ánh xạ món" (docs/specs/appfood/giao-dien.md §2): món hãng ↔ mặt hàng POS. Món đã xuất hiện trong đơn mà chưa
    /// gán đứng đầu. Gán, xóa (admin), thêm tay (admin). Sửa ánh xạ không đổi dòng của đơn cũ.
    /// </summary>
    internal sealed class AppFoodMappingPanel : Panel
    {
        private readonly UserSession _session;
        private readonly AppFoodService _service;
        private readonly ComboBox _platform = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, FlatStyle = FlatStyle.Flat };
        private readonly ComboBox _product = new ComboBox { DropDownStyle = ComboBoxStyle.DropDown, FlatStyle = FlatStyle.Flat, AutoCompleteMode = AutoCompleteMode.SuggestAppend, AutoCompleteSource = AutoCompleteSource.ListItems };
        private readonly InputBox _manualCode = new InputBox { Placeholder = "Mã món hãng" };
        private readonly InputBox _manualName = new InputBox { Placeholder = "Tên món hãng" };
        private readonly FlowLayoutPanel _bar = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, WrapContents = true };
        private readonly Label _note = new Label { Dock = DockStyle.Top, AutoSize = false, UseMnemonic = false };
        private readonly DataGridView _grid = new DataGridView { Dock = DockStyle.Fill };
        private readonly List<FieldFrame> _frames = new List<FieldFrame>();
        private readonly List<FlatButton> _buttons = new List<FlatButton>();
        private readonly FlatButton _btnDelete;
        private readonly FlatButton _btnAddManual;
        private List<AppFoodMapping> _rows = new List<AppFoodMapping>();
        private bool _loading = true;

        public AppFoodMappingPanel(UserSession session, AppFoodService service)
        {
            _session = session;
            _service = service;
            float s = DeviceDpi / 96f;
            Font font = AppFoodUi.Font();
            _platform.Font = font;
            _product.Font = font;
            _manualCode.Inner.Font = font;
            _manualName.Inner.Font = font;
            _platform.Items.Add(new PlatformOption { Text = "Tất cả" });
            foreach (AppFoodPlatform p in Enum.GetValues(typeof(AppFoodPlatform)))
                _platform.Items.Add(new PlatformOption { Text = AppFoodText.Platform(p), Platform = p });
            _platform.SelectedIndex = 0;
            _product.Items.AddRange(service.Products().Cast<object>().ToArray());
            var platformFrame = new FieldFrame(_platform, 0);
            var productFrame = new FieldFrame(_product, 0);
            _frames.Add(platformFrame);
            _frames.Add(productFrame);

            _bar.Padding = new Padding((int)(8 * s), (int)(6 * s), (int)(8 * s), (int)(4 * s));
            _bar.Controls.Add(AppFoodUi.LabeledField(s, font, "Hãng", platformFrame, 140));
            _bar.Controls.Add(AppFoodUi.LabeledField(s, font, "Mặt hàng POS", productFrame, 240));
            Add(s, font, "Gán cho dòng đã chọn", "primary", delegate { DoAssign(); });
            _btnDelete = Add(s, font, "Xóa ánh xạ", "danger", delegate { DoDelete(); });
            _btnDelete.Visible = session.IsAdmin;
            if (session.IsAdmin)
            {
                _bar.Controls.Add(AppFoodUi.LabeledField(s, font, "Mã món hãng", _manualCode, 140));
                _bar.Controls.Add(AppFoodUi.LabeledField(s, font, "Tên món hãng", _manualName, 180));
                _btnAddManual = Add(s, font, "Thêm tay", null, delegate { DoAddManual(); });
            }
            _note.Height = (int)(26 * s);
            _note.Font = font;
            _note.Padding = new Padding((int)(10 * s), 0, 0, 0);
            _note.Text = "Dòng đỏ: món đã có trong đơn nhưng chưa gán mặt hàng POS. Loại Món/Combo suy từ mặt hàng POS; combo tách dòng con khi in chế biến.";

            AppFoodUi.StyleGrid(_grid, s, font);
            _grid.Columns.Add(AppFoodUi.Column(s, "Hãng", 105));
            _grid.Columns.Add(AppFoodUi.Column(s, "Món hãng (tên)", 200, false, true));
            _grid.Columns.Add(AppFoodUi.Column(s, "Mã / khóa", 125));
            _grid.Columns.Add(AppFoodUi.Column(s, "Loại", 78));
            _grid.Columns.Add(AppFoodUi.Column(s, "Mặt hàng POS", 210));
            _grid.Columns.Add(AppFoodUi.Column(s, "Số dòng đơn", 105, true));
            Controls.Add(_grid);
            Controls.Add(_note);
            Controls.Add(_bar);
            _grid.BringToFront();

            _platform.SelectedIndexChanged += delegate { if (!_loading) Reload(); };
            ThemeManager.ThemeChanged += OnThemeChanged;
            ApplyTheme(ThemeManager.Current);
            _loading = false;
            Reload();
        }

        private sealed class PlatformOption
        {
            public string Text;
            public AppFoodPlatform? Platform;
            public override string ToString() { return Text; }
        }

        private FlatButton Add(float s, Font font, string text, string kind, EventHandler click)
        {
            FlatButton b = AppFoodUi.Button(s, font, text, kind, click);
            _bar.Controls.Add(b);
            _buttons.Add(b);
            return b;
        }

        private AppFoodPlatform? SelectedPlatform()
        {
            var o = _platform.SelectedItem as PlatformOption;
            return o == null ? null : o.Platform;
        }

        public void Reload()
        {
            _rows = new List<AppFoodMapping>();
            try
            {
                _rows.AddRange(_service.ListUnmapped(SelectedPlatform()));
                _rows.AddRange(_service.ListMappings(SelectedPlatform()));
            }
            catch (Exception ex)
            {
                Msg.Error(FindForm(), "Không tải được ánh xạ: " + UserError.Text(ex));
            }
            _grid.Rows.Clear();
            foreach (AppFoodMapping m in _rows)
            {
                bool mapped = !string.IsNullOrEmpty(m.ProductId);
                string kindText = mapped ? (m.IsCombo ? "Combo" : "Món") : "";
                int i = _grid.Rows.Add(
                    AppFoodText.Platform(m.Platform),
                    m.PlatformItemName,
                    m.PlatformItemCode,
                    kindText,
                    mapped ? m.ProductName : "Chưa gán",
                    m.UsedCount > 0 ? m.UsedCount.ToString() : "");
                _grid.Rows[i].Tag = m;
            }
            PaintRows(ThemeManager.Current);
        }

        private AppFoodMapping Selected()
        {
            return _grid.SelectedRows.Count == 0 ? null : _grid.SelectedRows[0].Tag as AppFoodMapping;
        }

        private AppFoodProduct PickedProduct()
        {
            return _product.SelectedItem as AppFoodProduct
                ?? _service.Products().FirstOrDefault(x => string.Equals(x.Name, (_product.Text ?? "").Trim(), StringComparison.OrdinalIgnoreCase));
        }

        private void DoAssign()
        {
            AppFoodMapping m = Selected();
            AppFoodProduct p = PickedProduct();
            if (m == null || p == null)
            {
                Msg.Warning(FindForm(), "Chọn một dòng ở lưới và một mặt hàng POS ở ô \"Mặt hàng POS\".");
                return;
            }
            m.ProductId = p.Id;
            m.UnitId = p.UnitId;
            AppFoodResult r = _service.SaveMapping(m);
            if (!r.Ok)
                Msg.Warning(FindForm(), r.Message);
            Reload();
        }

        private void DoDelete()
        {
            AppFoodMapping m = Selected();
            if (m == null || string.IsNullOrEmpty(m.Id))
            {
                Msg.Warning(FindForm(), "Chọn một dòng đã gán để xóa.");
                return;
            }
            if (!Msg.Confirm(FindForm(), "Xóa ánh xạ \"" + m.PlatformItemName + "\"? Các đơn đã nhập không đổi."))
                return;
            AppFoodResult r = _service.DeleteMapping(m.Id);
            if (!r.Ok)
                Msg.Warning(FindForm(), r.Message);
            Reload();
        }

        private void DoAddManual()
        {
            AppFoodPlatform? plat = SelectedPlatform();
            AppFoodProduct p = PickedProduct();
            string code = (_manualCode.Text ?? "").Trim();
            string name = (_manualName.Text ?? "").Trim();
            if (!plat.HasValue || p == null || (code.Length == 0 && name.Length == 0))
            {
                Msg.Warning(FindForm(), "Chọn một hãng, một mặt hàng POS và nhập mã hoặc tên món hãng.");
                return;
            }
            AppFoodResult r = _service.SaveMapping(new AppFoodMapping
            {
                Platform = plat.Value,
                PlatformItemCode = code.Length > 0 ? code : name,
                PlatformItemName = name.Length > 0 ? name : code,
                ProductId = p.Id,
                UnitId = p.UnitId
            });
            if (!r.Ok)
                Msg.Warning(FindForm(), r.Message);
            _manualCode.Text = "";
            _manualName.Text = "";
            Reload();
        }

        private void OnThemeChanged(object sender, EventArgs e)
        {
            ApplyTheme(ThemeManager.Current);
        }

        public void ApplyTheme(ThemeTokens t)
        {
            ThemeApplier.Apply(this, t);
            BackColor = t.Background;
            _bar.BackColor = t.Background;
            foreach (FieldFrame f in _frames)
                f.ApplyTheme(t, t.Background);
            foreach (FlatButton b in _buttons)
                ThemeApplier.ApplyButton(b, t, b.Tag as string);
            ThemeApplier.ApplyGrid(_grid, t);
            _note.ForeColor = t.Text;
            PaintRows(t);
        }

        private void PaintRows(ThemeTokens t)
        {
            foreach (DataGridViewRow row in _grid.Rows)
            {
                var m = row.Tag as AppFoodMapping;
                if (m == null)
                    continue;
                if (string.IsNullOrEmpty(m.ProductId))
                    row.Cells[4].Style.ForeColor = t.Danger;
                else if (m.IsCombo)
                    row.Cells[3].Style.ForeColor = t.Primary;
            }
        }

        internal ComboBox PlatformComboForTest { get { return _platform; } }
        internal ComboBox ProductComboForTest { get { return _product; } }
        internal InputBox ManualCodeBoxForTest { get { return _manualCode; } }
        internal InputBox ManualNameBoxForTest { get { return _manualName; } }
        internal FlatButton AddManualButtonForTest { get { return _btnAddManual; } }
        internal FlatButton DeleteButtonForTest { get { return _btnDelete; } }
        internal DataGridView GridForTest { get { return _grid; } }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
                ThemeManager.ThemeChanged -= OnThemeChanged;
            base.Dispose(disposing);
        }
    }
}
