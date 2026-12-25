using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using FirebirdSql.Data.FirebirdClient;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Controls;
using Kazuko_FnB.UI.Dialogs;

namespace Kazuko_FnB.UI
{
    /// <summary>
    /// Màn "Theo dõi đặt phòng": lưới lịch Gantt (dòng = phòng theo loại phòng, cột = ngày),
    /// kéo thả/co giãn thanh đặt phòng, menu chuột phải, mở dialog đặt phòng dùng chung
    /// với chức năng Khách đặt hàng. Spec: <c>docs/specs/theo-doi-dat-phong.md</c>.
    ///
    /// Bố cục (phương án A, Chiến duyệt 16/12): thanh công cụ riêng phía trên (ngày, /4 /2 [số ngày] 2x 4x, lọc loại phòng);
    /// lưới có 1 cột phòng cố định (loại phòng là dòng nhóm), 1 hàng tiêu đề (thứ + ngày), cột Tổng.
    /// Quyết định của Chiến 23/11: luật giữ y hệt app gốc (§5.1–§5.6) — xem ghi chú ở từng chỗ.
    /// </summary>
    internal sealed partial class BookingCalendarView : Panel
    {
        /// <summary>ID menu trong SMENU ("Theo dõi đặt phòng").</summary>
        public const string MenuId = "a5142f0f-bc85-4b6e-b1da-6c4436e07a3f";

        // Kích thước ở 96 DPI; nhân với DeviceDpi/96 khi dùng.
        private const int LeftColWidth96 = 150;
        private const int TotalColWidth96 = 64;
        private const int HeaderRowHeight96 = 24; // tiêu đề cao 2 hàng
        private const int DataRowHeight96 = 32;

        // Màu lịch lấy từ theme token (style-chung S6), đổi theme thì lịch đổi theo. Màu từng thanh/loại phòng do DB quy định, giữ nguyên.
        private static ThemeTokens Tk { get { return ThemeManager.Current; } }
        private static Color MonthHeaderBack { get { return Draw.Mix(Tk.Surface, Tk.Primary, 0.14f); } }
        private static Color SundayFore { get { return Tk.Danger; } }
        private static Color SundayBack { get { return Draw.Mix(Tk.Surface, Tk.Danger, 0.04f); } }
        private static Color GroupRowBack { get { return Draw.Mix(Tk.Surface, Tk.Primary, 0.09f); } }
        private static Color GroupRowFore { get { return Draw.Darken(Tk.Primary, 0.45f); } }
        private static Color TodayBack { get { return Draw.Mix(Tk.Surface, Tk.Primary, 0.07f); } }
        private static Color RoomNameBack { get { return Tk.Info; } } // màu vùng ô đang chọn

        private readonly string _databasePath;
        private readonly BookingCalendarRepository _repo;
        private readonly BookingRepository _bookingRepo;
        private readonly bool _canAdd;
        private readonly bool _canEdit;
        private readonly bool _canRemove;

        private readonly Panel _toolbar;
        private readonly Panel _gridFrame;
        private readonly FieldFrame _typeFrame;
        private readonly FlatButton _btnDays;
        private readonly List<FlatButton> _stepButtons = new List<FlatButton>();
        private readonly Label _hint;
        private readonly DateBox _dtNgay;
        private readonly LookupCombo _cboType;
        private readonly CalendarGrid _grid;
        private readonly ThemedContextMenu _menu;
        private readonly ThemedContextMenu _dayMenu;
        private readonly ToolStripMenuItem _daySubMenu;

        private DateTime _from = ServerClock.Today;
        private int _days = 7;
        private string _typeId = "";
        private CalendarData _data = new CalendarData();
        private BookingCalendarRules.CalendarTotals _totals;
        private bool _loadingTypeCombo;

        public BookingCalendarView(string databasePath)
        {
            _databasePath = databasePath;
            _repo = new BookingCalendarRepository(databasePath);
            _bookingRepo = new BookingRepository(databasePath);
            // Quyền dùng chung chức năng "Đặt hàng" (spec §4 + Q7 mặc định tạm).
            _canAdd = AppSession.Can(BookingText.FunctionName, RoleModes.Add);
            _canEdit = AppSession.Can(BookingText.FunctionName, RoleModes.Edit);
            _canRemove = AppSession.Can(BookingText.FunctionName, RoleModes.Remove);

            float s = DeviceDpi / 96f;
            Dock = DockStyle.Fill;
            DoubleBuffered = true;

            _grid = new CalendarGrid(this) { Dock = DockStyle.Fill, TabStop = true };
            _gridFrame = new Panel { Dock = DockStyle.Fill, Padding = new Padding(1) };
            _gridFrame.Controls.Add(_grid);
            var body = new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent };
            body.Padding = new Padding((int)(12 * s), 0, (int)(12 * s), (int)(12 * s));
            body.Controls.Add(_gridFrame);
            Controls.Add(body);

            _dtNgay = new DateBox();
            _cboType = new LookupCombo();
            _typeFrame = new FieldFrame(_cboType, 0);
            _btnDays = new FlatButton();
            _hint = new Label();
            _toolbar = BuildToolbar(s);
            Controls.Add(_toolbar);
            AttachTypeCatalogLink();

            // Menu chuột phải trên lưới (spec §2.2.4).
            _menu = new ThemedContextMenu();
            _menu.AddItem("Tạo đặt phòng", Keys.Insert, delegate { CreateBooking(); });
            _menu.AddItem("Sửa đặt phòng", Keys.F4, delegate { EditSelected(); });
            _menu.AddItem("Xóa đặt phòng", Keys.Delete, delegate { DeleteSelected(); });
            _menu.AddSeparator();
            _menu.AddItem("Tìm kiếm đặt trước", delegate { Msg.Warning(this, CalendarText.Unsupported); });
            _menu.AddSeparator();
            _menu.AddItem("Làm mới", Keys.F5, delegate { Reload(); });
            _menu.Opening += Menu_Opening;
            _grid.ContextMenuStrip = _menu;

            // Menu chuột phải trên nút số ngày: "Số ngày xem" (spec §2.1).
            _dayMenu = new ThemedContextMenu();
            _daySubMenu = new ToolStripMenuItem("Số ngày xem") { Font = AppFonts.Body(10f) };
            foreach (int d in new[] { 7, 15, 30, 60, 90 })
            {
                int days = d;
                var item = new ToolStripMenuItem(days.ToString(CultureInfo.InvariantCulture) + " ngày")
                {
                    Font = AppFonts.Body(10f)
                };
                item.Click += delegate { _days = days; Reload(); };
                _daySubMenu.DropDownItems.Add(item);
            }
            _daySubMenu.DropDownItems.Add(new ToolStripSeparator());
            AddMonthItem("Tháng này", 0);
            AddMonthItem("Tháng trước", -1);
            AddMonthItem("Tháng sau", 1);
            _dayMenu.Items.Add(_daySubMenu);
            _dayMenu.Opening += delegate
            {
                _daySubMenu.DropDown.Renderer = new ThemedMenuRenderer(ThemeManager.Current);
                foreach (ToolStripItem item in _daySubMenu.DropDownItems)
                {
                    var menuItem = item as ToolStripMenuItem;
                    if (menuItem != null && menuItem.Text.EndsWith(" ngày", StringComparison.Ordinal))
                    {
                        int d;
                        menuItem.Checked = int.TryParse(menuItem.Text.Replace(" ngày", ""),
                            out d) && d == _days;
                    }
                }
            };

            ThemeManager.ThemeChanged += OnThemeChanged;
            ApplyViewTheme();
            Reload();
        }

        private void AddMonthItem(string text, int offsetMonths)
        {
            var item = new ToolStripMenuItem(text) { Font = AppFonts.Body(10f) };
            item.Click += delegate
            {
                DateTime from;
                int days;
                BookingCalendarRules.MonthViewRange(ServerClock.Today, offsetMonths, out from, out days);
                _from = from;
                _days = days;
                _dtNgay.Value = _from;
                Reload();
            };
            _daySubMenu.DropDownItems.Add(item);
        }

        internal bool CanEditCalendar { get { return _canEdit; } }

        private void OnThemeChanged(object sender, EventArgs e)
        {
            ApplyViewTheme();
            Invalidate(true);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
                ThemeManager.ThemeChanged -= OnThemeChanged;
            base.Dispose(disposing);
        }

        private void DayButton_MouseUp(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Right)
                _dayMenu.Show((Control)sender, e.Location);
        }

        /// <summary>Tải lại lưới, giữ vị trí cuộn (spec §2.1).</summary>
        public void Reload()
        {
            try
            {
                _data = _repo.LoadCalendar(_from, _days, _typeId);
                _totals = BookingCalendarRules.BuildTotals(_data, _from, _days);
                RefreshTypeCombo();
                _grid.SetData(_data, _totals, _from, _days);
                _btnDays.Text = _days.ToString(CultureInfo.InvariantCulture) + " ngày";
            }
            catch (FbException ex)
            {
                Msg.Error(this, "Không thể tải dữ liệu đặt phòng: " + UserError.Text(ex));
            }
        }

        private void RefreshTypeCombo()
        {
            // Mục đầu (Id rỗng) = không lọc.
            var items = new List<LookupItem> { new LookupItem { Id = "", Name = "Tất cả loại phòng" } };
            foreach (CalendarRoomType type in _data.Types)
                items.Add(new LookupItem { Id = type.Id, Name = type.Name });
            // SetItems/SelectId đều bắn ValueChanged — chặn để không Reload đệ quy.
            _loadingTypeCombo = true;
            try
            {
                string selected = _cboType.SelectedId;
                _cboType.SetItems(items);
                _cboType.SelectId(string.IsNullOrEmpty(selected) ? "" : selected);
            }
            finally
            {
                _loadingTypeCombo = false;
            }
        }

        private void Menu_Opening(object sender, System.ComponentModel.CancelEventArgs e)
        {
            bool hasBar = _grid.SelectedBar != null;
            bool hasRegion = _grid.HasRegion;
            _menu.Items[0].Enabled = _canAdd && hasRegion;
            _menu.Items[1].Enabled = _canEdit && hasBar;
            _menu.Items[2].Enabled = _canRemove && hasBar;
            _menu.Items[4].Enabled = true;
            _menu.Items[6].Enabled = true;
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            // F4 trên ô ngày/ComboBox là mở dropdown của chính nó — nhường cho control.
            bool focusOnPicker = _dtNgay.ContainsFocus || _typeFrame.ContainsFocus;
            if (e.KeyCode == Keys.Insert)
            {
                CreateBooking();
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.F4 && !focusOnPicker)
            {
                EditSelected();
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.Delete)
            {
                DeleteSelected();
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.F5)
            {
                Reload();
                e.Handled = true;
            }
            base.OnKeyDown(e);
        }

        private void CreateBooking()
        {
            if (!_canAdd)
                return;
            BookingCalendarPreset preset;
            if (!_grid.TryBuildPreset(out preset))
            {
                Msg.Warning(this, CalendarText.SelectAreaFirst);
                return;
            }
            OpenBookingDialog(null, preset);
        }

        private void EditSelected()
        {
            if (!_canEdit)
                return;
            CalendarBookingBar bar = _grid.SelectedBar;
            if (bar == null)
                return;
            OpenBookingDialog(bar.Id, null);
        }

        private void DeleteSelected()
        {
            if (!_canRemove)
                return;
            CalendarBookingBar bar = _grid.SelectedBar;
            if (bar == null)
                return;
            if (!Msg.Confirm(this, CalendarText.DeleteConfirm))
                return;
            // Xóa cứng cả đoàn, chặn khi đã đặt tiền hoặc đã tạo hóa đơn (giống Khách đặt hàng).
            BookingDeleteResult result = _bookingRepo.DeleteBooking(
                bar.Id,
                (number, custName) => AuditText.BookingCancelledEntries(_databasePath, AppSession.Current, bar.Id, number, custName));
            if (!result.Ok)
            {
                // Thông báo của repo dùng chữ "đặt hàng"; màn lịch dùng chữ "đặt phòng" (§5.6).
                string text = result.ErrorMessage == BookingText.DeleteBlocked
                    ? CalendarText.DeleteBlocked
                    : result.ErrorMessage;
                Msg.Warning(this, text);
                return;
            }
            Reload();
        }

        /// <summary>
        /// Mở dialog đặt phòng dùng chung với Khách đặt hàng, ở chế độ "từ lịch":
        /// không có thanh công cụ Trước/Sau (spec §1.4).
        /// </summary>
        private void OpenBookingDialog(string bookingId, BookingCalendarPreset preset)
        {
            using (var dlg = new BookingEditDialog(AppSession.Current, bookingId, null, true, preset))
            {
                dlg.Saved += delegate { if (!IsDisposed) Reload(); };
                dlg.ShowDialog(this);
                if (dlg.Deleted)
                    Reload();
            }
        }

        /// <summary>Nhấp vào thanh vượt ngoài cửa sổ: hỏi mở dialog sửa (spec §2.2.3).</summary>
        internal void AskOpenOutOfWindowBar(CalendarBookingBar bar)
        {
            if (Msg.Confirm(this, CalendarText.OutOfWindow))
                OpenBookingDialog(bar.Id, null);
        }

        /// <summary>Kéo thả xong: xác nhận rồi ghi 1 transaction (spec §2.2.2, §3.4).</summary>
        internal void CommitDrag(CalendarBookingBar bar, string newRoomId, string newRoomName,
            DateTime newTuNgay, DateTime newDenNgay)
        {
            List<string> changes = BookingCalendarRules.BuildDragChanges(
                bar.RoomName, newRoomName, bar.TuNgay, bar.DenNgay, newTuNgay, newDenNgay);
            if (changes.Count == 0)
                return;
            string message = BookingCalendarRules.BuildDragConfirmMessage(bar.TenKhach, changes);
            if (!Msg.Confirm(this, message))
            {
                _grid.Invalidate();
                return;
            }
            BookingCalendarMoveResult result = _repo.ApplyDragMove(
                bar.Id, newRoomId, newTuNgay.Date, newDenNgay.Date, AppSession.UserId ?? "",
                (number, custName, targetRoom) => AuditText.BookingDragMovedEntries(
                    _databasePath, AppSession.Current, bar.Id, number, custName, targetRoom));
            if (!result.Ok)
            {
                Msg.Error(this, result.ErrorMessage);
            }
            Reload();
        }

        /// <summary>Tooltip của một thanh (spec §2.2.1): tên khách, từ/đến ngày, mục đích, yêu cầu khác.</summary>
        internal static string BuildBarTooltip(CalendarBookingBar bar)
        {
            return bar.TenKhach +
                   "\nTừ ngày: " + bar.TuNgay.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture) +
                   "\nĐến ngày: " + bar.DenNgay.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture) +
                   "\nMục đích: " + bar.PurposeName +
                   "\nYêu cầu khác: " + bar.Note;
        }

        internal static Color ColorFromArgbOr(int argb, Color fallback)
        {
            // ARGB 0 = không đặt màu: dùng màu mặc định. (Màu có alpha = 0 nhưng RGB khác 0
            // không xảy ra trong dữ liệu thật; coi như không đặt.)
            if (argb == 0)
                return fallback;
            Color c = Color.FromArgb(argb);
            return c.A == 0 ? fallback : c;
        }
    }
}
