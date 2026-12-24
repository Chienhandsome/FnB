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
    /// Hộp "Nhập đơn" (docs/specs/appfood/giao-dien.md §4): nhập tay một đơn của hãng. Tiền hàng tự cộng từ dòng;
    /// ship, giảm giá, hoa hồng, tổng hãng thu hộ nhập tay (hãng quyết định, không làm tròn theo LamTronTien).
    /// </summary>
    internal sealed class AppFoodOrderDialog : ThemedDialog
    {
        private readonly AppFoodService _service;
        private readonly List<AppFoodOrderLine> _lines = new List<AppFoodOrderLine>();
        private readonly HashSet<AppFoodOrderLine> _remember = new HashSet<AppFoodOrderLine>();
        private readonly List<FieldFrame> _frames = new List<FieldFrame>();

        private readonly ComboBox _platform = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, FlatStyle = FlatStyle.Flat };
        private readonly ComboBox _kind = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, FlatStyle = FlatStyle.Flat };
        private readonly InputBox _code = new InputBox { Placeholder = "Mã đơn trên hãng" };
        private readonly InputBox _customer = new InputBox { Placeholder = "Tên khách" };
        private readonly InputBox _phone = new InputBox { Placeholder = "Điện thoại" };
        private readonly InputBox _address = new InputBox { Placeholder = "Địa chỉ giao" };
        private readonly InputBox _note = new InputBox { Placeholder = "Ghi chú của khách" };
        private readonly ComboBox _pick = new ComboBox { DropDownStyle = ComboBoxStyle.DropDown, FlatStyle = FlatStyle.Flat, AutoCompleteMode = AutoCompleteMode.SuggestAppend, AutoCompleteSource = AutoCompleteSource.ListItems };
        private readonly DataGridView _grid = new DataGridView();
        private readonly InputBox _ship = new InputBox();
        private readonly InputBox _discount = new InputBox();
        private readonly InputBox _commission = new InputBox();
        private readonly InputBox _collected = new InputBox();
        private readonly Label _itemsTotal = new Label { AutoSize = false, TextAlign = ContentAlignment.MiddleLeft, UseMnemonic = false };
        private bool _building;

        /// <summary>ID đơn vừa lưu (đơn mới), hoặc đơn cũ khi nhập trùng; null nếu người dùng thôi.</summary>
        public string ResultOrderId { get; private set; }

        private AppFoodOrderDialog(AppFoodService service, AppFoodPlatform? preselect)
            : base("Nhập đơn AppFood", "Nhập đơn nhận từ ứng dụng của hãng. Tổng hãng thu hộ nhập đúng số hãng hiển thị.", 800, 500)
        {
            _service = service;
            float s = Dpi;
            Font font = AppFoodUi.Font();
            FitBody(780, 392);
            Body.Padding = new Padding(0);

            foreach (AppFoodPlatform p in service.EnabledPlatforms())
                _platform.Items.Add(new PlatformItem { Platform = p });
            if (_platform.Items.Count > 0)
            {
                int idx = 0;
                for (int i = 0; i < _platform.Items.Count; i++)
                    if (preselect.HasValue && ((PlatformItem)_platform.Items[i]).Platform == preselect.Value)
                        idx = i;
                _platform.SelectedIndex = idx;
            }
            _kind.Items.AddRange(new object[] { "Giao tận nơi", "Khách tự lấy" });
            _kind.SelectedIndex = 0;
            _pick.Items.AddRange(service.Products().Cast<object>().ToArray());

            Place(s, font, "Hãng", Frame(_platform, font), 0, 0, 50, 150);
            Place(s, font, "Mã đơn", _code, 215, 0, 70, 170);
            Place(s, font, "Hình thức", Frame(_kind, font), 470, 0, 75, 150);
            Place(s, font, "Khách", _customer, 0, 40, 50, 170);
            Place(s, font, "ĐT", _phone, 232, 40, 34, 130);
            Place(s, font, "Địa chỉ", _address, 410, 40, 58, 312);
            Place(s, font, "Ghi chú", _note, 0, 80, 62, 718);

            Place(s, font, "Món", _pick, 0, 124, 42, 380);
            AddAt(s, font, "Thêm món", "primary", 430, 124, 100, delegate { AddPicked(); });
            AddAt(s, font, "Món tự do", null, 538, 124, 100, delegate { AddFree(); });
            AddAt(s, font, "Xóa dòng", "danger", 646, 124, 100, delegate { RemoveSelected(); });

            BuildGrid(s, font);
            _grid.Bounds = new Rectangle(0, (int)(166 * s), (int)(780 * s), (int)(130 * s));
            Body.Controls.Add(_grid);

            Place(s, font, "Tiền hàng", _itemsTotal, 0, 304, 76, 110);
            Place(s, font, "Phí ship", _ship, 200, 304, 62, 110);
            Place(s, font, "Giảm giá hãng", _discount, 390, 304, 100, 110);
            Place(s, font, "Hoa hồng", _commission, 620, 304, 70, 90);
            Place(s, font, "Hãng thu hộ", _collected, 0, 346, 92, 130);
            var hint = new Label
            {
                Text = "Tổng hãng thu hộ = tiền hàng + ship − giảm giá (theo số hãng hiển thị).",
                AutoSize = false,
                Bounds = new Rectangle((int)(240 * s), (int)(346 * s), (int)(540 * s), (int)(34 * s)),
                TextAlign = ContentAlignment.MiddleLeft,
                Font = AppFoodUi.Font(9f),
                UseMnemonic = false
            };
            Body.Controls.Add(hint);
            _itemsTotal.Font = AppFoodUi.Font(10.5f, true);
            foreach (InputBox b in new[] { _ship, _discount, _commission })
            {
                b.Text = "0";
                b.Inner.TextChanged += delegate { SuggestCollected(); };
            }
            _collected.Text = "0";

            AddButton("Lưu đơn", "primary", delegate { Save(); });
            AddButton("Thôi", null, delegate { DialogResult = DialogResult.Cancel; });
            Refill();
        }

        private sealed class PlatformItem
        {
            public AppFoodPlatform Platform;
            public override string ToString() { return AppFoodText.Platform(Platform); }
        }

        /// <summary>Mở hộp; trả ID đơn mới (hoặc đơn cũ khi trùng mã) hoặc null.</summary>
        public static string Run(IWin32Window owner, AppFoodService service, AppFoodPlatform? preselect)
        {
            using (var dlg = new AppFoodOrderDialog(service, preselect))
            {
                if (dlg._platform.Items.Count == 0)
                {
                    Msg.Warning(owner, "Mọi nền tảng đang tắt. Nhờ quản trị viên bật ở tab Cấu hình.");
                    return null;
                }
                dlg.ShowDialog(owner);
                return dlg.ResultOrderId;
            }
        }

        /// <summary>Chỉ cho --render-screen.</summary>
        internal static AppFoodOrderDialog CreateForPreview(UserSession session)
        {
            return new AppFoodOrderDialog(new AppFoodService(session), null);
        }

        private ComboBox Frame(ComboBox combo, Font font)
        {
            combo.Font = font;
            return combo;
        }

        private void Place(float s, Font font, string caption, Control field, int x, int y, int labelW, int fieldW)
        {
            var label = new Label
            {
                Text = caption,
                AutoSize = false,
                Bounds = new Rectangle((int)(x * s), (int)((y + 1) * s), (int)(labelW * s), (int)(32 * s)),
                TextAlign = ContentAlignment.MiddleLeft,
                Font = font,
                UseMnemonic = false
            };
            Body.Controls.Add(label);
            Control host = field;
            if (field is ComboBox)
            {
                var frame = new FieldFrame(field, 0);
                _frames.Add(frame);
                host = frame;
            }
            else if (field is InputBox)
                ((InputBox)field).Inner.Font = font;
            else
                field.Font = font;
            host.Bounds = new Rectangle((int)((x + labelW) * s), (int)(y * s), (int)(fieldW * s), (int)(34 * s));
            Body.Controls.Add(host);
        }

        private void AddAt(float s, Font font, string text, string kind, int x, int y, int w, EventHandler click)
        {
            FlatButton b = AppFoodUi.Button(s, font, text, kind, click);
            b.Margin = new Padding(0);
            b.Bounds = new Rectangle((int)(x * s), (int)(y * s), (int)(w * s), (int)(34 * s));
            Body.Controls.Add(b);
        }

        private void BuildGrid(float s, Font font)
        {
            AppFoodUi.StyleGrid(_grid, s, font);
            _grid.ReadOnly = false;
            _grid.ScrollBars = ScrollBars.Vertical;
            _grid.Columns.Add(AppFoodUi.Column(s, "Tên món hãng", 230, false, true));
            _grid.Columns.Add(AppFoodUi.Column(s, "SL", 60, true));
            _grid.Columns.Add(AppFoodUi.Column(s, "Đơn giá", 100, true));
            _grid.Columns.Add(AppFoodUi.Column(s, "Ghi chú / topping", 150));
            _grid.Columns.Add(AppFoodUi.Column(s, "Mặt hàng POS", 150));
            _grid.Columns[4].ReadOnly = true;
            _grid.CellEndEdit += OnCellEdited;
            _grid.CellDoubleClick += delegate(object sender, DataGridViewCellEventArgs e) { if (e.RowIndex >= 0 && e.ColumnIndex == 4) AssignProduct(e.RowIndex); };
        }

        private void Refill()
        {
            _building = true;
            _grid.Rows.Clear();
            foreach (AppFoodOrderLine l in _lines)
            {
                _grid.Rows.Add(l.PlatformItemName, l.Quantity.ToString("0.###", CultureInfo.CurrentCulture),
                    AppFoodUi.Money(l.UnitPrice), l.Note, l.IsMapped ? ProductText(l.ProductId) : "Chưa ánh xạ (bấm đôi để gán)");
            }
            _building = false;
            decimal total = AppFoodRules.ItemsTotal(_lines);
            _itemsTotal.Text = AppFoodUi.Money(total);
            SuggestCollected();
        }

        private string ProductText(string id)
        {
            AppFoodProduct p = _service.Products().FirstOrDefault(x => x.Id == id);
            return p == null ? "" : p.Name;
        }

        /// <summary>Gợi ý tổng thu hộ khi chưa ai sửa tay: hàng + ship − giảm. Người dùng gõ số của hãng thì giữ nguyên.</summary>
        private bool _collectedEdited;

        private void SuggestCollected()
        {
            if (_building || _collectedEdited)
                return;
            decimal v = AppFoodRules.ItemsTotal(_lines) + Parse(_ship.Text) - Parse(_discount.Text);
            _collected.Text = AppFoodUi.Money(v < 0m ? 0m : v);
        }

        private void OnCellEdited(object sender, DataGridViewCellEventArgs e)
        {
            if (_building || e.RowIndex < 0 || e.RowIndex >= _lines.Count)
                return;
            AppFoodOrderLine l = _lines[e.RowIndex];
            string text = Convert.ToString(_grid.Rows[e.RowIndex].Cells[e.ColumnIndex].Value) ?? "";
            if (e.ColumnIndex == 0) l.PlatformItemName = text.Trim();
            else if (e.ColumnIndex == 1) l.Quantity = Parse(text);
            else if (e.ColumnIndex == 2) l.UnitPrice = Parse(text);
            else if (e.ColumnIndex == 3) l.Note = text.Trim();
            Refill();
        }

        private void AddPicked()
        {
            AppFoodProduct p = _pick.SelectedItem as AppFoodProduct
                ?? _service.Products().FirstOrDefault(x => string.Equals(x.Name, (_pick.Text ?? "").Trim(), StringComparison.OrdinalIgnoreCase));
            if (p == null)
            {
                Msg.Warning(this, "Chọn một mặt hàng trong danh sách, hoặc dùng \"Món tự do\".");
                return;
            }
            var l = new AppFoodOrderLine { Id = DbHelper.NewId(), PlatformItemName = p.Name, Quantity = 1m, UnitPrice = p.Price, Note = "" };
            AppFoodService.Fill(l, p, p.UnitId);
            _lines.Add(l);
            _pick.Text = "";
            Refill();
        }

        private void AddFree()
        {
            _lines.Add(new AppFoodOrderLine { Id = DbHelper.NewId(), PlatformItemName = "", Quantity = 1m, UnitPrice = 0m, Note = "" });
            Refill();
            int last = _grid.Rows.Count - 1;
            _grid.CurrentCell = _grid.Rows[last].Cells[0];
            _grid.BeginEdit(true);
        }

        private void RemoveSelected()
        {
            if (_grid.CurrentRow == null || _grid.CurrentRow.Index >= _lines.Count)
                return;
            _lines.RemoveAt(_grid.CurrentRow.Index);
            Refill();
        }

        /// <summary>Gán mặt hàng POS (đang chọn ở ô "Món") cho dòng; hỏi có ghi nhớ cho lần sau không.</summary>
        private void AssignProduct(int row)
        {
            AppFoodProduct p = _pick.SelectedItem as AppFoodProduct
                ?? _service.Products().FirstOrDefault(x => string.Equals(x.Name, (_pick.Text ?? "").Trim(), StringComparison.OrdinalIgnoreCase));
            if (p == null)
            {
                Msg.Warning(this, "Chọn mặt hàng POS ở ô \"Món\" trước, rồi bấm đôi vào dòng cần gán.");
                return;
            }
            AppFoodOrderLine l = _lines[row];
            AppFoodService.Fill(l, p, p.UnitId);
            DialogResult r = Msg.YesNoCancel(this, "Ghi nhớ \"" + l.PlatformItemName + "\" = \"" + p.Name + "\" cho các đơn sau?");
            if (r == DialogResult.Yes)
                _remember.Add(l);
            Refill();
        }

        private void Save()
        {
            _grid.EndEdit();
            var o = new AppFoodOrder
            {
                Platform = ((PlatformItem)_platform.SelectedItem).Platform,
                PlatformOrderId = _code.Text,
                CustomerName = _customer.Text.Trim(),
                Phone = _phone.Text.Trim(),
                Address = _address.Text.Trim(),
                CustomerNote = _note.Text.Trim(),
                SelfPickup = _kind.SelectedIndex == 1,
                ShipFee = Parse(_ship.Text),
                PlatformDiscount = Parse(_discount.Text),
                Commission = Parse(_commission.Text),
                CollectedTotal = Parse(_collected.Text)
            };
            o.Lines.AddRange(_lines);
            AppFoodResult r = _service.CreateOrder(o);
            if (!r.Ok)
            {
                Msg.Warning(this, r.Message);
                if (r.ExistingOrderId != null)
                {
                    ResultOrderId = r.ExistingOrderId;
                    DialogResult = DialogResult.Cancel;
                }
                return;
            }
            foreach (AppFoodOrderLine l in _remember)
                if (_lines.Contains(l))
                    _service.RememberMapping(o.Platform, l);
            ResultOrderId = r.Order.Id;
            DialogResult = DialogResult.OK;
        }

        private static decimal Parse(string text)
        {
            // Tiền gõ có dấu phẩy hay dấu chấm ngăn nghìn đều là mười lăm nghìn.
            decimal v;
            return QuoteExcelImporter.TryParseExcelNumber(QuoteExcelCell.TextCell((text ?? "").Replace(" ", "")), true, out v) ? v : 0m;
        }

        protected override void ApplyDialogTheme()
        {
            base.ApplyDialogTheme();
            ThemeTokens t = ThemeManager.Current;
            foreach (FieldFrame f in _frames)
                f.ApplyTheme(t, t.Background);
            ThemeApplier.ApplyGrid(_grid, t);
            _itemsTotal.ForeColor = t.Text;
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            _collected.Inner.TextChanged += delegate { if (_collected.Inner.Focused) _collectedEdited = true; };
            _code.Focus();
        }
    }
}
