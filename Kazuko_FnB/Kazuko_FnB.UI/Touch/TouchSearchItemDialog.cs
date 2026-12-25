using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Infrastructure;
using Kazuko_FnB.Services;
using Kazuko_FnB.Services.MilkTea;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Dialogs;

namespace Kazuko_FnB.UI.Touch
{
    /// <summary>
    /// Màn tìm món cảm ứng (G6, giao-dien.md):
    /// - Trên: lưới kết quả 4 cột (tên, giá), màu DMATHANG.MAUSAC, lọc không phân biệt dấu giống desktop.
    /// - Dưới: ô nhập tìm kiếm, nút Xóa, Hủy bỏ và bàn phím QWERTY tự vẽ trong app (có Space, Xóa, Đóng).
    /// Chạm kết quả đóng hộp và trả về ServiceMenuItem để G3 thêm món qua đúng đường HandleItemTapped.
    /// Hỗ trợ IScreenPreview cho id "cam-ung-tim-mon" và hook không chặn cho selftest.
    /// </summary>
    internal sealed class TouchSearchItemDialog : BaseForm, IScreenPreview
    {
        internal static Func<IList<ServiceMenuItem>, ServiceMenuItem> PromptOverrideForTest { get; set; }
        private static string _lastSearchQuery;

        /// <summary>Đọc và xóa chuỗi tìm kiếm vừa dùng để chọn món (nhận diện quét đúng mã size trà sữa).</summary>
        internal static string TakeLastSearchQuery()
        {
            string q = _lastSearchQuery;
            _lastSearchQuery = null;
            return q;
        }

        internal static void SetLastSearchQueryForTest(string query)
        {
            _lastSearchQuery = query;
        }

        public const int ResultColumns = 4;
        public const int ResultRows = 5;

        private readonly List<ServiceMenuItem> _allItems = new List<ServiceMenuItem>();
        private readonly List<ServiceMenuItem> _filtered = new List<ServiceMenuItem>();
        private readonly string _priceLevelId;
        private readonly bool _canViewPrice;

        private readonly TouchPagedGrid _resultGrid = new TouchPagedGrid(ResultColumns, ResultRows, -0.5f);
        private readonly Panel _searchBar = new Panel();
        private readonly Label _lblQuery = new Label { Text = "Tìm món" };
        private readonly TextBox _txtQuery = new TextBox();
        private readonly TouchButton _btnClear = new TouchButton { Text = "Xóa" };
        private readonly TouchButton _btnCancel = new TouchButton { Text = "Hủy bỏ" };
        private readonly TouchQwertyKeyboard _keyboard = new TouchQwertyKeyboard();

        private readonly Font _labelFont;
        private readonly Font _inputFont;
        private readonly Font _btnFont;

        public ServiceMenuItem SelectedItem { get; private set; }
        internal bool SuppressPopup { get; set; }
        internal string LastWarningForTest { get; private set; }

        internal TouchPagedGrid ResultGridForTest { get { return _resultGrid; } }
        internal TextBox SearchBoxForTest { get { return _txtQuery; } }
        internal TouchQwertyKeyboard KeyboardForTest { get { return _keyboard; } }
        internal TouchButton ClearButtonForTest { get { return _btnClear; } }
        internal TouchButton CancelButtonForTest { get { return _btnCancel; } }
        internal IList<ServiceMenuItem> FilteredItemsForTest { get { return _filtered; } }

        public TouchSearchItemDialog(IList<ServiceMenuItem> items, string priceLevelId, bool canViewPrice)
        {
            if (items != null)
                _allItems.AddRange(items);
            _priceLevelId = priceLevelId ?? "1";
            _canViewPrice = canViewPrice;

            Text = "TÌM KIẾM MẶT HÀNG";
            FormBorderStyle = FormBorderStyle.None;
            WindowState = FormWindowState.Maximized;
            StartPosition = FormStartPosition.Manual;
            DoubleBuffered = true;
            KeyPreview = true;
            BackColor = TouchPalette.OrderBackground;

            _labelFont = TouchPalette.CreateHeadingFont(1f, FontStyle.Bold);
            _inputFont = TouchPalette.CreateHeadingFont(3f, FontStyle.Bold);
            _btnFont = TouchPalette.CreateHeadingFont(1.5f, FontStyle.Bold);

            BuildControls();
            ApplySavedGridConfig();
            ApplyFilter();
        }

        public static ServiceMenuItem Ask(
            IWin32Window owner,
            IList<ServiceMenuItem> items,
            string priceLevelId,
            bool canViewPrice,
            bool suppressPopup = false)
        {
            _lastSearchQuery = null;
            if (PromptOverrideForTest != null)
                return PromptOverrideForTest(items);
            if (suppressPopup)
                return null;
            using (var dlg = new TouchSearchItemDialog(items, priceLevelId, canViewPrice))
            {
                if (dlg.ShowDialog(owner) != DialogResult.OK)
                    return null;
                _lastSearchQuery = dlg._txtQuery.Text;
                return dlg.SelectedItem;
            }
        }

        public static TouchSearchItemDialog CreateForPreview(UserSession session)
        {
            var svc = new TableService(session);
            List<ServiceMenuItem> items = svc.LoadMenuItems();
            var form = new TouchSearchItemDialog(items, "1", svc.CanViewPrice());
            form.SuppressPopup = true;
            form.WindowState = FormWindowState.Normal;
            form.Size = new Size(1366, 768);
            return form;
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

        internal int FindResultIndexForTest(string productId)
        {
            for (int i = 0; i < _filtered.Count; i++)
            {
                if (string.Equals(_filtered[i].Id, productId, StringComparison.Ordinal))
                    return i;
            }
            return -1;
        }

        private void BuildControls()
        {
            _resultGrid.SurfaceBackColor = TouchPalette.OrderBackground;
            _resultGrid.CellGap = 5;
            _resultGrid.EmptyText = "Không tìm thấy mặt hàng phù hợp.";
            _resultGrid.ShowSettingsButton = true;
            _resultGrid.TileTapped += OnResultTapped;
            _resultGrid.SettingsRequested += delegate { OpenGridSettings(); };

            _searchBar.BackColor = TouchPalette.OrderBackground;
            _lblQuery.Font = _labelFont;
            _lblQuery.ForeColor = TouchPalette.TextLight;
            _lblQuery.BackColor = TouchPalette.OrderBackground;
            _lblQuery.TextAlign = ContentAlignment.MiddleLeft;

            _txtQuery.Font = _inputFont;
            _txtQuery.BackColor = TouchPalette.InputSurface;
            _txtQuery.ForeColor = TouchPalette.TextDark;
            _txtQuery.TextChanged += delegate { ApplyFilter(); };

            _btnClear.Font = _btnFont;
            _btnClear.FillColor = TouchPalette.WarningButtonBack;
            _btnClear.ForeColor = TouchPalette.TextLight;
            _btnClear.PreventFocus = true;
            _btnClear.Click += delegate
            {
                _txtQuery.Text = "";
                _txtQuery.Focus();
            };

            _btnCancel.Font = _btnFont;
            _btnCancel.FillColor = TouchPalette.NeutralButtonBack;
            _btnCancel.ForeColor = TouchPalette.TextLight;
            _btnCancel.Click += delegate { DialogResult = DialogResult.Cancel; Close(); };

            _searchBar.Controls.AddRange(new Control[] { _lblQuery, _txtQuery, _btnClear, _btnCancel });

            _keyboard.AttachTarget(() => _txtQuery);
            _keyboard.CloseRequested += delegate { DialogResult = DialogResult.Cancel; Close(); };

            Controls.AddRange(new Control[] { _resultGrid, _searchBar, _keyboard });
            Shown += delegate { _txtQuery.Focus(); };
        }

        private void ApplyFilter()
        {
            _filtered.Clear();
            List<ServiceMenuItem> matched = ServiceOrderItemRules.FilterItems(_allItems, null, "", _txtQuery.Text);
            _filtered.AddRange(matched);

            var tiles = new List<TouchGridTile>(_filtered.Count);
            for (int i = 0; i < _filtered.Count; i++)
            {
                ServiceMenuItem item = _filtered[i];
                Color fill = item.TempLocked
                    ? TouchPalette.TempLockedItemBack
                    : TouchPalette.ResolveDataColor(item.ColorArgb, TouchPalette.DefaultItemBack);
                decimal price = OrderCalculator.ResolveAreaPrice(item, _priceLevelId);
                string priceText = item.TempLocked
                    ? "Tạm khóa"
                    : (_canViewPrice
                        ? (item.IsMilkTeaProduct
                            ? MilkTeaMenuBuilder.FormatPriceText(item, _priceLevelId, 0)
                            : NumberInput.FormatForDisplay(price, 0, true))
                        : "");

                tiles.Add(new TouchGridTile
                {
                    Tag = item,
                    IsItemRow = true,
                    Title = item.Name ?? "",
                    RightTopText = priceText,
                    BackColor = fill,
                    IsMuted = item.TempLocked,
                    PreserveBackColor = item.TempLocked || TouchPalette.HasDataColor(item.ColorArgb),
                    ColumnValues = BuildItemColumnValues(item, priceText)
                });
            }
            _resultGrid.SetItems(tiles, true);
        }

        private void ApplySavedGridConfig()
        {
            TouchGridConfig saved = TouchGridSettingsStore.Load(
                TouchGridDefaults.KeySearchItem,
                TouchGridDefaults.CreateSearchItemDefault());
            if (saved != null)
                _resultGrid.ApplyGridConfig(saved);
        }

        private void OpenGridSettings()
        {
            TouchGridConfig defaultTemplate = TouchGridDefaults.CreateSearchItemDefault();
            TouchGridConfig current = _resultGrid.GridConfig != null
                ? _resultGrid.GridConfig.Clone()
                : defaultTemplate.Clone();
            current.GridKey = TouchGridDefaults.KeySearchItem;

            TouchGridConfig updated = TouchColumnChooserForm.Ask(
                this,
                "Tìm món",
                current,
                BuildSampleTile(),
                SuppressPopup);
            if (updated == null)
                return;
            updated.GridKey = TouchGridDefaults.KeySearchItem;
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
            _resultGrid.ApplyGridConfig(updated);
        }

        private static Dictionary<string, string> BuildItemColumnValues(ServiceMenuItem item, string priceText)
        {
            var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            values[TouchGridDefaults.FieldName] = item != null ? (item.Name ?? "") : "";
            values[TouchGridDefaults.FieldGiaBan] = priceText ?? "";
            return values;
        }

        private TouchGridTile BuildSampleTile()
        {
            string sampleName = "Trà đào cam sả";
            string samplePrice = _canViewPrice ? "35,000" : "";
            if (_filtered.Count > 0)
            {
                ServiceMenuItem it = _filtered[0];
                if (!string.IsNullOrEmpty(it.Name))
                    sampleName = it.Name;
                if (it.TempLocked)
                    samplePrice = "Tạm khóa";
                else if (_canViewPrice)
                    samplePrice = it.IsMilkTeaProduct
                        ? MilkTeaMenuBuilder.FormatPriceText(it, _priceLevelId, 0)
                        : NumberInput.FormatForDisplay(OrderCalculator.ResolveAreaPrice(it, _priceLevelId), 0, true);
            }
            var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            values[TouchGridDefaults.FieldName] = sampleName;
            values[TouchGridDefaults.FieldGiaBan] = samplePrice;
            return new TouchGridTile
            {
                IsItemRow = true,
                Title = sampleName,
                RightTopText = samplePrice,
                BackColor = TouchPalette.DefaultItemBack,
                ColumnValues = values
            };
        }

        private void Warn(string message)
        {
            LastWarningForTest = message;
            if (!SuppressPopup)
                Msg.Warning(this, message);
        }

        private void OnResultTapped(object sender, TouchTileTapEventArgs e)
        {
            var item = e.Tile != null ? e.Tile.Tag as ServiceMenuItem : null;
            if (item == null)
                return;
            SelectedItem = item;
            DialogResult = DialogResult.OK;
            Close();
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
            float s = DeviceDpi / 96f;
            int w = ClientSize.Width;
            int h = ClientSize.Height;
            if (w < 400 || h < 300)
                return;

            int pad = Math.Max(6, (int)(8 * s));
            int gap = Math.Max(4, (int)(6 * s));
            int cw = w - pad * 2;

            int barH = Math.Max(44, (int)(48 * s));
            int kbH = Math.Max((int)(220 * s), Math.Min((int)(290 * s), h * 36 / 100));
            int gridH = Math.Max(140, h - pad * 2 - gap * 2 - barH - kbH);

            _resultGrid.SetBounds(pad, pad, cw, gridH);

            int barY = pad + gridH + gap;
            _searchBar.SetBounds(pad, barY, cw, barH);
            int lblW = (int)(92 * s);
            int cancelW = (int)(120 * s);
            int clearW = (int)(96 * s);
            int txtW = Math.Max(120, cw - lblW - cancelW - clearW - gap * 3);
            _lblQuery.SetBounds(0, 0, lblW, barH);
            _txtQuery.SetBounds(lblW + gap, (barH - _txtQuery.PreferredHeight) / 2, txtW, barH);
            _btnClear.SetBounds(lblW + gap + txtW + gap, 0, clearW, barH);
            _btnCancel.SetBounds(cw - cancelW, 0, cancelW, barH);

            int kbY = barY + barH + gap;
            _keyboard.SetBounds(pad, kbY, cw, Math.Max(120, h - kbY - pad));
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _labelFont.Dispose();
                _inputFont.Dispose();
                _btnFont.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
