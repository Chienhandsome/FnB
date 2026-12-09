using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Controls;
using Kazuko_FnB.UI.Printing;

namespace Kazuko_FnB.UI
{
    /// <summary>Tab "Đơn hàng" (docs/specs/appfood/giao-dien.md §2): lọc, lưới đơn, chi tiết và nút đổi trạng thái.</summary>
    internal sealed class AppFoodOrdersPanel : Panel
    {
        private sealed class Option
        {
            public string Text;
            public AppFoodPlatform? Platform;
            public AppFoodStatus? Status;
            public bool Active;
            public override string ToString() { return Text; }
        }

        private readonly UserSession _session;
        private readonly AppFoodService _service;
        private readonly DateBox _from = new DateBox();
        private readonly DateBox _to = new DateBox();
        private readonly ComboBox _platform = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, FlatStyle = FlatStyle.Flat };
        private readonly ComboBox _status = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, FlatStyle = FlatStyle.Flat };
        private readonly InputBox _search = new InputBox { Placeholder = "Mã đơn, khách, điện thoại" };
        private readonly FlowLayoutPanel _filters = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, WrapContents = true };
        private readonly Label _note = new Label { Dock = DockStyle.Top, AutoSize = false, AutoEllipsis = true, UseMnemonic = false, Visible = false };
        private readonly DataGridView _grid = new DataGridView { Dock = DockStyle.Fill };
        private readonly Label _footer = new Label { Dock = DockStyle.Bottom, AutoSize = false, TextAlign = ContentAlignment.MiddleLeft, UseMnemonic = false };
        private readonly Panel _detail = new Panel { Dock = DockStyle.Right };
        private readonly Label _info = new Label { Dock = DockStyle.Top, AutoSize = false, UseMnemonic = false };
        private readonly DataGridView _lines = new DataGridView { Dock = DockStyle.Fill };
        private readonly FlowLayoutPanel _actions = new FlowLayoutPanel { Dock = DockStyle.Bottom, AutoSize = true, WrapContents = true };
        private readonly Splitter _split = new Splitter { Dock = DockStyle.Right, Width = 5 };
        private readonly Timer _refresh = new Timer { Interval = 20000 };
        private readonly List<FieldFrame> _frames = new List<FieldFrame>();
        private readonly List<FlatButton> _buttons = new List<FlatButton>();
        private readonly List<FlatButton> _statusButtons = new List<FlatButton>();
        private readonly Dictionary<FlatButton, AppFoodStatus> _target = new Dictionary<FlatButton, AppFoodStatus>();
        private readonly FlatButton _reload;
        private readonly FlatButton _btnNew;
        private readonly FlatButton _btnSim;
        private readonly FlatButton _btnPrint;
        private readonly FlatButton _btnLog;

        private List<AppFoodOrder> _rows = new List<AppFoodOrder>();
        private AppFoodOrder _current;
        private bool _loading = true;
        private int _lastNew = -1;
        private Dictionary<AppFoodPlatform, int> _warn = new Dictionary<AppFoodPlatform, int>();

        public AppFoodOrdersPanel(UserSession session, AppFoodService service)
        {
            _session = session;
            _service = service;
            DoubleBuffered = true;
            float s = DeviceDpi / 96f;
            Font font = AppFoodUi.Font();

            _from.Value = DateTime.Today;
            _to.Value = DateTime.Today;
            _from.Inner.Font = font;
            _to.Inner.Font = font;
            _platform.Font = font;
            _status.Font = font;
            _search.Inner.Font = font;
            _platform.Items.Add(new Option { Text = "Tất cả" });
            foreach (AppFoodPlatform p in service.EnabledPlatforms())
                _platform.Items.Add(new Option { Text = AppFoodText.Platform(p), Platform = p });
            _platform.SelectedIndex = 0;
            _status.Items.Add(new Option { Text = "Đang xử lý", Active = true });
            _status.Items.Add(new Option { Text = "Tất cả" });
            foreach (AppFoodStatus st in Enum.GetValues(typeof(AppFoodStatus)))
                _status.Items.Add(new Option { Text = AppFoodText.Status(st), Status = st });
            _status.SelectedIndex = 0;
            var platformFrame = new FieldFrame(_platform, 0);
            var statusFrame = new FieldFrame(_status, 0);
            _frames.AddRange(new FieldFrame[] { _from, _to, platformFrame, statusFrame });

            _filters.Padding = new Padding((int)(8 * s), (int)(6 * s), (int)(8 * s), (int)(4 * s));
            _filters.Controls.Add(AppFoodUi.LabeledField(s, font, "Từ ngày", _from, 130));
            _filters.Controls.Add(AppFoodUi.LabeledField(s, font, "Đến ngày", _to, 130));
            _filters.Controls.Add(AppFoodUi.LabeledField(s, font, "Hãng", platformFrame, 150));
            _filters.Controls.Add(AppFoodUi.LabeledField(s, font, "Trạng thái", statusFrame, 150));
            _filters.Controls.Add(AppFoodUi.LabeledField(s, font, "Tìm", _search, 200));
            _btnNew = Add(_filters, s, font, "Nhập đơn", "primary", delegate { DoNew(); });
            _reload = Add(_filters, s, font, "Làm mới (F5)", null, delegate { Reload(); });
            _btnSim = Add(_filters, s, font, "Chạy giả lập", null, delegate { DoSimulate(); });
            _btnSim.Visible = DeveloperGate.IsUnlocked(session);

            _note.Height = (int)(26 * s);
            _note.Font = font;
            _note.Padding = new Padding((int)(10 * s), 0, (int)(10 * s), 0);
            _footer.Height = (int)(30 * s);
            _footer.Padding = new Padding((int)(10 * s), 0, 0, 0);
            _footer.Font = AppFoodUi.Font(10f, true);

            AppFoodUi.StyleGrid(_grid, s, font);
            _grid.Columns.Add(AppFoodUi.Column(s, "Mã ngắn", 76));
            _grid.Columns.Add(AppFoodUi.Column(s, "Hãng", 95));
            _grid.Columns.Add(AppFoodUi.Column(s, "Giờ nhận", 100));
            _grid.Columns.Add(AppFoodUi.Column(s, "Khách", 90, false, true));
            _grid.Columns.Add(AppFoodUi.Column(s, "Hình thức", 90));
            _grid.Columns.Add(AppFoodUi.Column(s, "Số món", 72, true));
            _grid.Columns.Add(AppFoodUi.Column(s, "Hãng thu hộ", 95, true));
            _grid.Columns.Add(AppFoodUi.Column(s, "Trạng thái", 105));
            _grid.SelectionChanged += delegate { ShowDetail(); };

            _detail.Width = (int)(360 * s);
            _info.Height = (int)(190 * s);
            _info.Font = AppFoodUi.Font(9.5f);
            _info.Padding = new Padding((int)(6 * s));
            AppFoodUi.StyleGrid(_lines, s, AppFoodUi.Font(9.5f));
            _lines.Columns.Add(AppFoodUi.Column(s, "Món (hãng)", 100, false, true));
            _lines.Columns.Add(AppFoodUi.Column(s, "SL", 40, true));
            _lines.Columns.Add(AppFoodUi.Column(s, "Giá", 70, true));
            _lines.Columns.Add(AppFoodUi.Column(s, "Mặt hàng POS", 105));
            AddStatus(s, font, "Xác nhận", "primary", AppFoodStatus.Accepted);
            AddStatus(s, font, "Từ chối", "danger", AppFoodStatus.Rejected);
            AddStatus(s, font, "Đang chuẩn bị", null, AppFoodStatus.Preparing);
            AddStatus(s, font, "Sẵn sàng", null, AppFoodStatus.Ready);
            AddStatus(s, font, "Hoàn tất", "primary", AppFoodStatus.Completed);
            AddStatus(s, font, "Hủy đơn", "danger", AppFoodStatus.Cancelled);
            _btnPrint = Add(_actions, s, font, "In lại", null, delegate { DoPrint(false); });
            _btnLog = Add(_actions, s, font, "Nhật ký", null, delegate { DoLog(); });
            _detail.Controls.Add(_lines);
            _detail.Controls.Add(_info);
            _detail.Controls.Add(_actions);
            _detail.Controls.SetChildIndex(_lines, 0);

            Controls.Add(_grid);
            Controls.Add(_split);
            Controls.Add(_detail);
            Controls.Add(_footer);
            Controls.Add(_note);
            Controls.Add(_filters);
            _grid.BringToFront();

            _from.ValueChanged += delegate { if (!_loading) Reload(); };
            _to.ValueChanged += delegate { if (!_loading) Reload(); };
            _platform.SelectedIndexChanged += delegate { if (!_loading) Reload(); };
            _status.SelectedIndexChanged += delegate { if (!_loading) Reload(); };
            _search.TextChanged += delegate { if (!_loading) Reload(); };
            _refresh.Tick += delegate { Reload(); };
            _refresh.Start();

            ThemeManager.ThemeChanged += OnThemeChanged;
            ApplyTheme(ThemeManager.Current);
            _loading = false;
            Reload();
        }

        private FlatButton Add(Control host, float s, Font font, string text, string kind, EventHandler click)
        {
            FlatButton b = AppFoodUi.Button(s, font, text, kind, click);
            host.Controls.Add(b);
            _buttons.Add(b);
            return b;
        }

        private void AddStatus(float s, Font font, string text, string kind, AppFoodStatus target)
        {
            FlatButton b = Add(_actions, s, font, text, kind, delegate { DoChange(target); });
            _statusButtons.Add(b);
            _target[b] = target;
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == Keys.F5)
            {
                Reload();
                return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        // ------------------------------------------------------------------ Dữ liệu

        public void Reload()
        {
            string keep = _current == null ? null : _current.Id;
            var plat = _platform.SelectedItem as Option;
            var stat = _status.SelectedItem as Option;
            try
            {
                _rows = _service.ListOrders(new AppFoodFilter
                {
                    From = _from.Value,
                    To = _to.Value,
                    Platform = plat == null ? null : plat.Platform,
                    Status = stat == null ? null : stat.Status,
                    ActiveOnly = stat != null && stat.Active,
                    Keyword = _search.Text
                });
                _warn = _service.LoadConnections().ToDictionary(c => c.Platform, c => c.NewOrderWarnMinutes);
                _note.Visible = false;
            }
            catch (Exception ex)
            {
                _rows = new List<AppFoodOrder>();
                _note.Text = "Không tải được danh sách đơn: " + ex.Message;
                _note.Visible = true;
            }
            ShowRows(keep);
            NotifyIfNew();
        }

        /// <summary>Mở đơn theo ID (đơn vừa nhập hoặc đơn cũ khi trùng mã): bỏ bộ lọc hẹp rồi chọn dòng.</summary>
        public void ShowOrder(string orderId)
        {
            _loading = true;
            _status.SelectedIndex = 1;
            _platform.SelectedIndex = 0;
            _search.Text = "";
            AppFoodOrder o = _service.GetOrder(orderId);
            if (o != null)
            {
                if (o.ReceivedAt.Date < _from.Value.Date) _from.Value = o.ReceivedAt.Date;
                if (o.ReceivedAt.Date > _to.Value.Date) _to.Value = o.ReceivedAt.Date;
            }
            _loading = false;
            _current = o;
            Reload();
        }

        private void NotifyIfNew()
        {
            int n = _rows.Count(r => r.Status == AppFoodStatus.New);
            if (_lastNew >= 0 && n > _lastNew && AppFoodUi.SoundEnabled)
                System.Media.SystemSounds.Asterisk.Play();
            _lastNew = n;
        }

        private void ShowRows(string keepId)
        {
            _grid.Rows.Clear();
            int active = 0;
            decimal collected = 0m;
            foreach (AppFoodOrder o in _rows)
            {
                int i = _grid.Rows.Add(
                    o.ShortCode,
                    AppFoodText.Platform(o.Platform),
                    o.ReceivedAt.ToString("dd/MM HH:mm", CultureInfo.InvariantCulture),
                    o.CustomerName,
                    o.SelfPickup ? "Khách tự lấy" : "Giao",
                    o.LineCount,
                    AppFoodUi.Money(o.CollectedTotal),
                    AppFoodText.Status(o.Status));
                _grid.Rows[i].Tag = o;
                if (!o.IsFinal)
                {
                    active++;
                    collected += o.CollectedTotal;
                }
                if (keepId != null && o.Id == keepId)
                {
                    _grid.ClearSelection();
                    _grid.Rows[i].Selected = true;
                    _grid.CurrentCell = _grid.Rows[i].Cells[0];
                }
            }
            if (keepId == null && _grid.Rows.Count > 0)
            {
                _grid.ClearSelection();
                _grid.Rows[0].Selected = true;
                _grid.CurrentCell = _grid.Rows[0].Cells[0];
            }
            _footer.Text = "Số đơn: " + _rows.Count + "     Đang xử lý: " + active + "     Hãng thu hộ (đang xử lý): " + AppFoodUi.Money(collected);
            PaintRows(ThemeManager.Current);
            ShowDetail();
        }

        private AppFoodOrder SelectedRow()
        {
            return _grid.SelectedRows.Count == 0 ? null : _grid.SelectedRows[0].Tag as AppFoodOrder;
        }

        private void ShowDetail()
        {
            AppFoodOrder row = SelectedRow();
            _current = row == null ? null : _service.GetOrder(row.Id);
            _lines.Rows.Clear();
            if (_current == null)
            {
                _info.Text = "Chọn một đơn để xem chi tiết.";
                UpdateButtons();
                return;
            }
            AppFoodOrder o = _current;
            _info.Text = AppFoodText.Platform(o.Platform) + " · " + o.PlatformOrderId + " · " + AppFoodText.Status(o.Status) + "\r\n"
                + "Khách: " + o.CustomerName + "  " + o.Phone + "\r\n"
                + (o.SelfPickup ? "Khách tự lấy" : "Giao: " + o.Address) + "\r\n"
                + (string.IsNullOrEmpty(o.CustomerNote) ? "" : "Ghi chú: " + o.CustomerNote + "\r\n")
                + "Hàng " + AppFoodUi.Money(o.ItemsTotal) + " + ship " + AppFoodUi.Money(o.ShipFee)
                + " − giảm " + AppFoodUi.Money(o.PlatformDiscount) + "\r\n"
                + "Hãng thu hộ: " + AppFoodUi.Money(o.CollectedTotal) + "   Hoa hồng: " + AppFoodUi.Money(o.Commission) + "\r\n"
                + "Nguồn: " + AppFoodText.Source(o.Source) + " · " + o.CreatedBy
                + (string.IsNullOrEmpty(o.CancelReason) ? "" : "\r\nLý do (" + o.CancelledBy + "): " + o.CancelReason);
            foreach (AppFoodOrderLine l in o.Lines)
            {
                int i = _lines.Rows.Add(l.PlatformItemName + (string.IsNullOrEmpty(l.Note) ? "" : " (" + l.Note + ")"),
                    l.Quantity.ToString("0.###", CultureInfo.CurrentCulture), AppFoodUi.Money(l.UnitPrice),
                    l.IsMapped ? ProductText(l.ProductId) : "Chưa ánh xạ");
                _lines.Rows[i].Tag = l;
            }
            PaintRows(ThemeManager.Current);
            UpdateButtons();
        }

        private string ProductText(string id)
        {
            AppFoodProduct p = _service.Products().FirstOrDefault(x => x.Id == id);
            return p == null ? "(đã xóa)" : p.Name;
        }

        /// <summary>Chỉ hiện nút hợp lệ với trạng thái hiện tại (AC6).</summary>
        private void UpdateButtons()
        {
            AppFoodStatus[] next = _current == null ? new AppFoodStatus[0] : AppFoodRules.NextStatuses(_current.Status);
            foreach (FlatButton b in _statusButtons)
                b.Visible = Array.IndexOf(next, _target[b]) >= 0;
            _btnPrint.Visible = _current != null && _current.Status != AppFoodStatus.New && _current.Status != AppFoodStatus.Rejected;
            _btnLog.Visible = _current != null;
        }

        // ------------------------------------------------------------------ Thao tác

        private void DoNew()
        {
            var plat = _platform.SelectedItem as Option;
            string id = AppFoodOrderDialog.Run(FindForm(), _service, plat == null ? null : plat.Platform);
            if (id != null)
                ShowOrder(id);
        }

        private void DoSimulate()
        {
            var plat = _platform.SelectedItem as Option;
            AppFoodPlatform p = plat != null && plat.Platform.HasValue ? plat.Platform.Value : AppFoodPlatform.GrabFood;
            AppFoodResult r = _service.CreateSimulated(p);
            if (!r.Ok)
                Msg.Warning(FindForm(), r.Message);
            else
                ShowOrder(r.Order.Id);
        }

        private void DoChange(AppFoodStatus to)
        {
            if (_current == null)
                return;
            string reason = null;
            if (AppFoodRules.NeedsReason(to))
            {
                reason = EInvoiceTextDialog.AskReason(FindForm(), to == AppFoodStatus.Rejected ? "Từ chối đơn" : "Hủy đơn",
                    "Nhập lý do (bắt buộc). Đơn " + _current.ShortCode + " · " + AppFoodText.Platform(_current.Platform));
                if (reason == null)
                    return;
            }
            AppFoodOrder before = _current;
            AppFoodResult r = _service.ChangeStatus(before.Id, to, reason, "Quán");
            if (!r.Ok)
            {
                Msg.Warning(FindForm(), r.Message);
                Reload();
                return;
            }
            if (to == AppFoodStatus.Accepted)
                DoPrint(true);
            ShowOrder(before.Id);
        }

        private void DoPrint(bool auto)
        {
            if (_current == null)
                return;
            string message;
            Dictionary<string, string> groupMap = _service.LoadProductGroupMap();
            bool ok = KitchenPrintCoordinator.PrintExternal(this, _session.DatabasePath, _session,
                AppFoodText.Platform(_current.Platform), AppFoodText.Platform(_current.Platform) + " " + _current.ShortCode,
                AppFoodRules.KitchenItems(_current, groupMap), out message);
            _service.LogPrint(_current, ok ? (string.IsNullOrEmpty(message) ? "In xong" : "In xong (" + message + ")") : (message ?? "Không in được"));
            if (!ok && !string.IsNullOrEmpty(message))
                Msg.Warning(FindForm(), message + (auto ? "\r\nĐơn vẫn được nhận; dùng nút \"In lại\" sau khi cấu hình trạm chế biến." : ""));
            else if (ok && !string.IsNullOrEmpty(message))
                Msg.Info(FindForm(), message + "\r\nVào tab Ánh xạ món hoặc Quản trị ▸ Cấu hình máy in để kiểm tra.");
        }

        private void DoLog()
        {
            if (_current != null)
                AppFoodUi.ShowLogs(FindForm(), AppFoodText.Platform(_current.Platform) + " " + _current.ShortCode, _service.ListLogs(_current.Id));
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
            _filters.BackColor = t.Background;
            _actions.BackColor = t.Background;
            _detail.BackColor = t.Background;
            foreach (FieldFrame frame in _frames)
                frame.ApplyTheme(t, t.Background);
            foreach (FlatButton b in _buttons)
                ThemeApplier.ApplyButton(b, t, b.Tag as string);
            ThemeApplier.ApplyGrid(_grid, t);
            ThemeApplier.ApplyGrid(_lines, t);
            _note.ForeColor = t.Danger;
            _footer.BackColor = t.Surface;
            _footer.ForeColor = t.Text;
            _info.BackColor = t.Surface;
            _info.ForeColor = t.Text;
            PaintRows(t);
        }

        /// <summary>Đơn Mới đậm; đơn Mới quá hạn nền đỏ nhạt; dòng chưa ánh xạ chữ cảnh báo (theo token).</summary>
        private void PaintRows(ThemeTokens t)
        {
            Color late = Draw.Mix(t.Surface, t.Danger, 0.20f);
            Font bold = AppFoodUi.Font(10f, true);
            foreach (DataGridViewRow row in _grid.Rows)
            {
                var o = row.Tag as AppFoodOrder;
                if (o == null)
                    continue;
                bool overdue = AppFoodRules.IsOverdue(o, DateTime.Now, _warn.ContainsKey(o.Platform) ? _warn[o.Platform] : AppFoodRules.DefaultWarnMinutes);
                row.DefaultCellStyle.BackColor = overdue ? late : Color.Empty;
                row.DefaultCellStyle.Font = o.Status == AppFoodStatus.New ? bold : null;
                bool bad = o.Status == AppFoodStatus.Rejected || o.Status == AppFoodStatus.Cancelled;
                row.Cells[7].Style.ForeColor = bad ? t.Danger : o.Status == AppFoodStatus.Completed ? t.Success : Color.Empty;
            }
            foreach (DataGridViewRow row in _lines.Rows)
            {
                var l = row.Tag as AppFoodOrderLine;
                if (l != null && !l.IsMapped)
                    row.Cells[3].Style.ForeColor = t.Danger;
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _refresh.Stop();
                _refresh.Dispose();
                ThemeManager.ThemeChanged -= OnThemeChanged;
            }
            base.Dispose(disposing);
        }
    }
}
