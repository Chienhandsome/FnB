using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Infrastructure;
using Kazuko_FnB.Services;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Dialogs;

namespace Kazuko_FnB.UI.Touch
{
    /// <summary>
    /// Hộp "Đang mở" (G10, đúng bố cục và màu gốc goc-dang-mo.jpg):
    /// - Nền xanh thép; tiêu đề đỏ đậm "DANH SÁCH CÁC HÓA ĐƠN CHƯA THANH TOÁN".
    /// - Lưới 2 cột (tên bàn trái, tiền phải; ẩn tiền khi thiếu quyền FuncXemDonGia), chỉ hiện bàn thuộc khu vực user được thấy.
    /// - Nút "ĐÓNG" đỏ ở góc dưới phải.
    /// - Chạm ô kiểm tra trạng thái mới nhất: đã hủy báo "HÓA ĐƠN NÀY ĐÃ BỊ HỦY", đã thanh toán báo "HÓA ĐƠN NÀY ĐÃ THANH TOÁN",
    ///   ngược lại đóng hộp trả bàn để sơ đồ bàn mở qua đúng đường mở bàn.
    /// Hỗ trợ IScreenPreview cho id "cam-ung-dang-mo" và hook không chặn cho selftest.
    /// </summary>
    internal sealed class TouchOpenBillsDialog : BaseForm, IScreenPreview
    {
        public const int DefaultColumns = 2;
        public const int DefaultRows = 5;
        internal const string BillCancelledMessage = "HÓA ĐƠN NÀY ĐÃ BỊ HỦY";
        internal const string BillPaidMessage = "HÓA ĐƠN NÀY ĐÃ THANH TOÁN";

        internal static Func<TableService, ServiceTableInfo> PromptOverrideForTest { get; set; }

        private readonly TableService _service;
        private readonly bool _canViewPrice;
        private readonly bool _built;

        private readonly Panel _header = new Panel();
        private readonly Label _lblTitle = new Label { Text = "DANH SÁCH CÁC HÓA ĐƠN CHƯA THANH TOÁN" };
        private readonly TouchPagedGrid _billGrid = new TouchPagedGrid(DefaultColumns, DefaultRows, 1.5f);
        private readonly TouchButton _btnClose = new TouchButton { Text = "ĐÓNG" };

        private readonly Font _titleFont;
        private readonly Font _btnFont;

        private readonly List<ServiceTableInfo> _openTables = new List<ServiceTableInfo>();

        public ServiceTableInfo SelectedTable { get; private set; }
        internal bool SuppressPopup { get; set; }
        internal string LastWarningForTest { get; private set; }
        internal Label TitleLabelForTest { get { return _lblTitle; } }
        internal TouchPagedGrid BillGridForTest { get { return _billGrid; } }
        internal TouchButton CloseButtonForTest { get { return _btnClose; } }
        internal IList<ServiceTableInfo> OpenTablesForTest { get { return _openTables; } }

        public TouchOpenBillsDialog(TableService service)
        {
            if (service == null)
                throw new ArgumentNullException("service");
            _service = service;
            _canViewPrice = _service.CanViewPrice();

            Text = "Danh sách các hóa đơn chưa thanh toán";
            FormBorderStyle = FormBorderStyle.None;
            WindowState = FormWindowState.Maximized;
            StartPosition = FormStartPosition.Manual;
            DoubleBuffered = true;
            KeyPreview = true;
            BackColor = TouchPalette.MapBackground;

            _titleFont = TouchPalette.CreateHeadingFont(1.5f, FontStyle.Bold);
            _btnFont = TouchPalette.CreateHeadingFont(1.5f, FontStyle.Bold);

            BuildControls();
            ApplySavedGridConfig();
            _built = true;
            ReloadData();
            PerformLayout();
        }

        public static ServiceTableInfo Ask(IWin32Window owner, TableService service, bool suppressPopup = false)
        {
            if (PromptOverrideForTest != null)
                return PromptOverrideForTest(service);
            if (suppressPopup || service == null)
                return null;
            using (var dlg = new TouchOpenBillsDialog(service))
            {
                return dlg.ShowDialog(owner) == DialogResult.OK ? dlg.SelectedTable : null;
            }
        }

        public static TouchOpenBillsDialog CreateForPreview(UserSession session)
        {
            var svc = new TableService(session);
            var dlg = new TouchOpenBillsDialog(svc);
            dlg.SuppressPopup = true;
            dlg.WindowState = FormWindowState.Normal;
            dlg.Size = new Size(1366, 768);
            return dlg;
        }

        public void Preview(string option)
        {
            Size sz;
            if (TouchModeRunner.ParsePreviewSize(option, out sz))
            {
                WindowState = FormWindowState.Normal;
                Size = sz;
                PerformLayout();
            }
        }

        private void BuildControls()
        {
            _header.BackColor = TouchPalette.MapBackground;
            _header.Paint += PaintHeaderBanner;

            _lblTitle.Font = _titleFont;
            _lblTitle.ForeColor = TouchPalette.TextLight;
            _lblTitle.BackColor = TouchPalette.DarkRedBannerBack;
            _lblTitle.TextAlign = ContentAlignment.MiddleCenter;
            _lblTitle.AutoEllipsis = true;
            _header.Controls.Add(_lblTitle);

            _billGrid.SurfaceBackColor = TouchPalette.MapBackground;
            _billGrid.CellGap = 6;
            _billGrid.EmptyText = "Hiện không có hóa đơn nào chưa thanh toán.";
            _billGrid.ShowSettingsButton = true;
            _billGrid.TileTapped += OnBillTileTapped;
            _billGrid.SettingsRequested += delegate { OpenGridSettings(); };

            _btnClose.Font = _btnFont;
            _btnClose.FillColor = TouchPalette.OpenBillCloseBack;
            _btnClose.ForeColor = TouchPalette.TextLight;
            _btnClose.Click += delegate { DialogResult = DialogResult.Cancel; Close(); };

            Controls.Add(_header);
            Controls.Add(_billGrid);
            Controls.Add(_btnClose);
        }

        private void PaintHeaderBanner(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float s = DeviceDpi / 96f;
            var rf = new RectangleF(1f, 1f, Math.Max(2f, _header.ClientSize.Width - 2.5f), Math.Max(2f, _header.ClientSize.Height - 2.5f));
            using (GraphicsPath path = Draw.Rounded(rf, 6f * s))
            {
                using (var br = new SolidBrush(TouchPalette.DarkRedBannerBack))
                    g.FillPath(br, path);
                using (var pen = new Pen(TouchPalette.ButtonLightBorder, 1.2f * s))
                    g.DrawPath(pen, path);
            }
        }

        public void ReloadData()
        {
            _openTables.Clear();
            List<ServiceTableInfo> loaded = _service.LoadOpenBillsForCurrentUser();
            if (loaded != null)
                _openTables.AddRange(loaded);

            var tiles = new List<TouchGridTile>(_openTables.Count);
            for (int i = 0; i < _openTables.Count; i++)
            {
                ServiceTableInfo tb = _openTables[i];
                string amountText = _canViewPrice
                    ? NumberInput.FormatForDisplay(tb.BillTotal, 0, true)
                    : "";
                tiles.Add(new TouchGridTile
                {
                    Tag = tb,
                    IsItemRow = true,
                    Title = tb.Name ?? "",
                    RightTopText = amountText,
                    BackColor = TouchPalette.OpenBillTileBack,
                    BorderColor = TouchPalette.TableTileBorder,
                    ColumnValues = BuildBillColumnValues(tb, amountText)
                });
            }
            _billGrid.SetItems(tiles, false);
        }

        private void ApplySavedGridConfig()
        {
            TouchGridConfig saved = TouchGridSettingsStore.Load(
                TouchGridDefaults.KeyOpenBills,
                TouchGridDefaults.CreateOpenBillsDefault());
            if (saved != null)
                _billGrid.ApplyGridConfig(saved);
        }

        private void OpenGridSettings()
        {
            TouchGridConfig defaultTemplate = TouchGridDefaults.CreateOpenBillsDefault();
            TouchGridConfig current = _billGrid.GridConfig != null
                ? _billGrid.GridConfig.Clone()
                : defaultTemplate.Clone();
            current.GridKey = TouchGridDefaults.KeyOpenBills;

            TouchGridConfig updated = TouchColumnChooserForm.Ask(
                this,
                "Đang mở",
                current,
                BuildSampleTile(),
                SuppressPopup);
            if (updated == null)
                return;
            updated.GridKey = TouchGridDefaults.KeyOpenBills;
            try
            {
                TouchGridSettingsStore.Save(updated);
            }
            catch (IOException ex)
            {
                Warn("Không lưu được thiết lập lưới: " + UserError.Text(ex));
            }
            catch (UnauthorizedAccessException ex)
            {
                Warn("Không lưu được thiết lập lưới: " + UserError.Text(ex));
            }
            _billGrid.ApplyGridConfig(updated);
        }

        private static Dictionary<string, string> BuildBillColumnValues(ServiceTableInfo tb, string amountText)
        {
            var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            values[TouchGridDefaults.FieldName] = tb != null ? (tb.Name ?? "") : "";
            values[TouchGridDefaults.FieldTongTien] = amountText ?? "";
            return values;
        }

        private TouchGridTile BuildSampleTile()
        {
            string sampleName = "Bàn 01";
            string sampleAmount = _canViewPrice ? "150,000" : "";
            if (_openTables.Count > 0)
            {
                ServiceTableInfo tb = _openTables[0];
                if (!string.IsNullOrEmpty(tb.Name))
                    sampleName = tb.Name;
                if (_canViewPrice)
                    sampleAmount = NumberInput.FormatForDisplay(tb.BillTotal, 0, true);
            }
            var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            values[TouchGridDefaults.FieldName] = sampleName;
            values[TouchGridDefaults.FieldTongTien] = sampleAmount;
            return new TouchGridTile
            {
                IsItemRow = true,
                Title = sampleName,
                RightTopText = sampleAmount,
                BackColor = TouchPalette.OpenBillTileBack,
                ColumnValues = values
            };
        }

        internal int FindBillIndexByTableIdForTest(string tableId)
        {
            for (int i = 0; i < _openTables.Count; i++)
            {
                if (string.Equals(_openTables[i].Id, tableId, StringComparison.Ordinal))
                    return i;
            }
            return -1;
        }

        private void OnBillTileTapped(object sender, TouchTileTapEventArgs e)
        {
            var tb = e.Tile != null ? e.Tile.Tag as ServiceTableInfo : null;
            if (tb == null || string.IsNullOrEmpty(tb.ActiveBillId))
                return;

            ServiceOrderHeader freshBill = _service.LoadBill(tb.ActiveBillId);
            if (freshBill == null)
            {
                Warn(BillCancelledMessage);
                ReloadData();
                return;
            }
            if (freshBill.PaidFlag != 0)
            {
                Warn(BillPaidMessage);
                ReloadData();
                return;
            }

            ServiceTableInfo targetTable = tb;
            if (!string.IsNullOrEmpty(freshBill.TableId)
                && !string.Equals(freshBill.TableId, tb.Id, StringComparison.Ordinal))
            {
                List<ServiceTableInfo> freshOpen = _service.LoadOpenBillsForCurrentUser();
                ServiceTableInfo moved = freshOpen.Find(x => string.Equals(x.Id, freshBill.TableId, StringComparison.Ordinal));
                if (moved != null)
                    targetTable = moved;
            }

            SelectedTable = targetTable;
            DialogResult = DialogResult.OK;
            Close();
        }

        private void Warn(string message)
        {
            LastWarningForTest = message;
            if (!SuppressPopup)
                Msg.Warning(this, message);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Escape)
            {
                DialogResult = DialogResult.Cancel;
                Close();
            }
        }

        protected override void OnLayout(LayoutEventArgs levent)
        {
            base.OnLayout(levent);
            int w = ClientSize.Width;
            int h = ClientSize.Height;
            if (!_built || w < 300 || h < 240)
                return;

            float s = DeviceDpi / 96f;
            int pad = Math.Max(6, (int)(8 * s));
            int gap = Math.Max(6, (int)(8 * s));
            int innerW = Math.Max(160, w - pad * 2);

            int headerH = Math.Max(38, Math.Min((int)(50 * s), h * 7 / 100));
            _header.SetBounds(pad, pad, innerW, headerH);
            int insetY = Math.Max(3, (int)(3 * s));
            _lblTitle.SetBounds(pad, insetY, Math.Max(60, innerW - pad * 2), Math.Max(20, headerH - insetY * 2));

            int btnW = Math.Max((int)(140 * s), Math.Min((int)(190 * s), w * 12 / 100));
            int btnH = Math.Max(46, Math.Min((int)(58 * s), h * 8 / 100));
            int btnY = h - pad - btnH;
            _btnClose.SetBounds(w - pad - btnW, btnY, btnW, btnH);

            int gridY = _header.Bottom + gap;
            int gridH = Math.Max(100, btnY - gridY - gap);
            _billGrid.SetBounds(pad, gridY, innerW, gridH);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _titleFont.Dispose();
                _btnFont.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
