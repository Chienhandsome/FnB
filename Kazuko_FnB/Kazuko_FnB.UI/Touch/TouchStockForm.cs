using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Theme;

namespace Kazuko_FnB.UI.Touch
{
    /// <summary>
    /// Tồn kho bản cảm ứng (docs/specs/pos-cam-ung/man-dot-1.md §3): kho và nhóm hàng bên trái,
    /// lưới mặt hàng bên phải, hàng nút to bên dưới. Dữ liệu và quyền lấy từ <see cref="InventoryService"/>.
    /// </summary>
    internal sealed partial class TouchStockForm : BaseForm
    {
        private readonly InventoryService _service;
        private readonly bool _canViewPrice;
        private readonly bool _built;

        private readonly Label _lblTitle = new Label { Text = "TỒN KHO", TextAlign = ContentAlignment.MiddleCenter };
        private readonly Label _lblWarehouse = new Label { Text = "KHO HÀNG", TextAlign = ContentAlignment.MiddleCenter };
        private readonly Label _lblGroup = new Label { Text = "NHÓM HÀNG", TextAlign = ContentAlignment.MiddleCenter };
        private readonly Label _lblSearch = new Label { TextAlign = ContentAlignment.MiddleLeft, Visible = false };
        private readonly TouchPagedGrid _warehouseGrid = new TouchPagedGrid(1, 4);
        private readonly TouchPagedGrid _groupGrid = new TouchPagedGrid(1, 6);
        private readonly TouchPagedGrid _headerGrid = new TouchPagedGrid(1, 1);
        private readonly TouchPagedGrid _itemGrid = new TouchPagedGrid(1, 9);
        private readonly TouchQwertyKeyboard _keyboard = new TouchQwertyKeyboard { Visible = false };
        private readonly TouchButton _btnOnlyStock = new TouchButton();
        private readonly TouchButton _btnRefresh = new TouchButton { Text = "REFRESH" };
        private readonly TouchButton _btnDetail = new TouchButton { Text = "CHI TIẾT", Enabled = false };
        private readonly TouchButton _btnExcel = new TouchButton { Text = "XUẤT EXCEL" };
        private readonly TouchButton _btnSearch = new TouchButton { Text = "TÌM" };
        private readonly TouchButton _btnClose = new TouchButton { Text = "THOÁT" };

        private readonly Font _titleFont;
        private readonly Font _captionFont;
        private readonly Font _btnFont;

        private List<WarehouseRow> _warehouses = new List<WarehouseRow>();
        private List<ProductGroupRow> _groups = new List<ProductGroupRow>();
        private List<InventoryItemRow> _items = new List<InventoryItemRow>();
        private string _warehouseId = InventoryConstants.AllWarehousesId;
        private string _groupId = "";
        private string _search = "";
        private bool _onlyStock;
        private InventoryItemRow _selected;

        internal TouchButton RefreshButtonForTest { get { return _btnRefresh; } }

        public TouchStockForm(UserSession session)
        {
            _service = new InventoryService(session);
            _canViewPrice = _service.CanViewBuyPrice;

            Text = "Tồn kho";
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            Bounds = Screen.PrimaryScreen.Bounds;
            DoubleBuffered = true;
            BackColor = TouchPalette.MapBackground;

            _titleFont = TouchPalette.CreateHeadingFont(2.5f, FontStyle.Bold);
            _captionFont = TouchPalette.CreateHeadingFont(0.5f, FontStyle.Bold);
            _btnFont = TouchPalette.CreateHeadingFont(1.5f, FontStyle.Bold);

            BuildControls();
            LoadGridConfig();
            _built = true;
            LoadLists();
            Reload();
            PerformLayout();
        }

        private void BuildControls()
        {
            foreach (Label label in new[] { _lblTitle, _lblWarehouse, _lblGroup, _lblSearch })
            {
                label.Font = label == _lblTitle ? _titleFont : _captionFont;
                label.BackColor = TouchPalette.PayHeaderBack;
                label.ForeColor = TouchPalette.TextLight;
            }

            foreach (TouchPagedGrid grid in new[] { _headerGrid, _itemGrid })
            {
                grid.SurfaceBackColor = TouchPalette.BillSurface;
                grid.CellGap = 1;
            }
            _itemGrid.ShowSettingsButton = true;
            _itemGrid.EmptyText = InventoryConstants.EmptyNoItems;
            _itemGrid.TileTapped += OnItemTapped;
            _itemGrid.SettingsRequested += delegate { OpenGridSettings(); };

            _warehouseGrid.TileTapped += delegate(object sender, TouchTileTapEventArgs e)
            {
                _warehouseId = (string)e.Tile.Tag;
                RenderWarehouses();
                Reload();
            };
            _groupGrid.TileTapped += delegate(object sender, TouchTileTapEventArgs e)
            {
                _groupId = (string)e.Tile.Tag;
                RenderGroups();
                RenderItems(true);
            };

            StyleButton(_btnOnlyStock, TouchPalette.NeutralButtonBack, delegate
            {
                _onlyStock = !_onlyStock;
                UpdateOnlyStockText();
                RenderItems(true);
            });
            UpdateOnlyStockText();
            StyleButton(_btnRefresh, TouchPalette.NeutralButtonBack, delegate { Reload(); });
            _btnRefresh.Icon = IconCatalog.Named("refresh");
            StyleButton(_btnDetail, TouchPalette.NumpadOkBack, delegate { OpenDetail(); });
            StyleButton(_btnExcel, TouchPalette.NeutralButtonBack, delegate { ExportExcel(); });
            _btnExcel.Visible = _canViewPrice;
            StyleButton(_btnSearch, TouchPalette.NeutralButtonBack, delegate { ShowSearch(!_keyboard.Visible); });
            StyleButton(_btnClose, TouchPalette.NumpadCancelBack, delegate { Close(); });

            _keyboard.KeyTextPressed += delegate(object sender, string text) { SetSearch(_search + text); };
            _keyboard.BackspacePressed += delegate
            {
                if (_search.Length > 0)
                    SetSearch(_search.Substring(0, _search.Length - 1));
            };
            _keyboard.ClearAllPressed += delegate { SetSearch(""); };
            _keyboard.CloseRequested += delegate { ShowSearch(false); };

            Controls.AddRange(new Control[]
            {
                _lblTitle, _lblWarehouse, _warehouseGrid, _lblGroup, _groupGrid, _btnOnlyStock,
                _lblSearch, _headerGrid, _itemGrid, _keyboard,
                _btnRefresh, _btnDetail, _btnExcel, _btnSearch, _btnClose
            });
        }

        private void StyleButton(TouchButton button, Color back, EventHandler click)
        {
            button.Font = _btnFont;
            button.FillColor = back;
            button.ForeColor = TouchPalette.ReadableForeColor(back);
            button.Click += click;
        }

        private void UpdateOnlyStockText()
        {
            _btnOnlyStock.Text = (_onlyStock ? "☑" : "☐") + "  TỒN <> 0";
        }

        private void LoadLists()
        {
            try
            {
                _warehouses = _service.LoadAllowedWarehouses();
                _groups = _service.LoadProductGroups();
            }
            catch (Exception ex)
            {
                Msg.Error(this, "Không nạp được danh sách kho, nhóm hàng: " + UserError.Text(ex));
            }
            RenderWarehouses();
            RenderGroups();
        }

        private void RenderWarehouses()
        {
            var tiles = new List<TouchGridTile> { MakeChoice(InventoryConstants.AllWarehousesId, "Tất cả", _warehouseId) };
            foreach (WarehouseRow w in _warehouses)
                tiles.Add(MakeChoice(w.Id, w.Name, _warehouseId));
            _warehouseGrid.SetItems(tiles, false);
        }

        private void RenderGroups()
        {
            var tiles = new List<TouchGridTile> { MakeChoice("", "Tất cả", _groupId) };
            foreach (ProductGroupRow g in _groups)
                tiles.Add(MakeChoice(g.Id, g.Name, _groupId));
            _groupGrid.SetItems(tiles, false);
        }

        private static TouchGridTile MakeChoice(string id, string title, string selectedId)
        {
            return new TouchGridTile
            {
                Tag = id,
                Title = title ?? "",
                IsSelected = string.Equals(id, selectedId, StringComparison.Ordinal)
            };
        }

        private void Reload()
        {
            try
            {
                _items = _service.LoadItems(new InventoryFilter { WarehouseId = _warehouseId });
            }
            catch (Exception ex)
            {
                _items = new List<InventoryItemRow>();
                Msg.Error(this, "Không nạp được tồn kho: " + UserError.Text(ex));
            }
            RenderItems(true);
        }

        private void SetSearch(string text)
        {
            _search = text;
            _lblSearch.Text = "  Tìm: " + _search;
            RenderItems(true);
        }

        private void ShowSearch(bool show)
        {
            _keyboard.Visible = show;
            _lblSearch.Visible = show;
            _btnSearch.IsSelected = show;
            SetSearch(show ? _search : "");
            PerformLayout();
        }

        private void OnItemTapped(object sender, TouchTileTapEventArgs e)
        {
            _selected = e.Tile.Tag as InventoryItemRow;
            for (int i = 0; i < _itemGrid.ItemCount; i++)
            {
                TouchGridTile tile = _itemGrid.GetItemAt(i);
                tile.IsSelected = ReferenceEquals(tile.Tag, _selected);
            }
            _btnDetail.Enabled = _selected != null;
            _itemGrid.Invalidate();
        }

        private void OpenDetail()
        {
            if (_selected == null)
                return;
            try
            {
                List<InventoryLedgerRow> rows = _service.LoadStockLedger(_selected.ProductId, _warehouseId);
                using (var detail = new TouchStockDetailForm(_selected.Name, rows))
                    detail.ShowDialog(this);
            }
            catch (Exception ex)
            {
                Msg.Error(this, "Không nạp được chi tiết tồn kho: " + UserError.Text(ex));
            }
        }

        protected override void OnLayout(LayoutEventArgs levent)
        {
            base.OnLayout(levent);
            if (!_built)
                return;
            float s = DeviceDpi / 96f;
            int w = ClientSize.Width;
            int h = ClientSize.Height;
            int pad = Math.Max(4, (int)(6 * s));
            int titleH = Math.Max(40, (int)(48 * s));
            int captionH = Math.Max(26, (int)(30 * s));
            int buttonH = Math.Max(50, (int)(58 * s));
            int leftW = Math.Max((int)(170 * s), w * 20 / 100);

            _lblTitle.SetBounds(pad, pad, w - pad * 2, titleH);
            int top = pad * 2 + titleH;
            int buttonY = h - pad - buttonH;
            int bodyBottom = buttonY - pad;

            int listH = bodyBottom - top - captionH * 2 - buttonH - pad * 3;
            int warehouseH = listH * 40 / 100;
            _lblWarehouse.SetBounds(pad, top, leftW, captionH);
            _warehouseGrid.SetBounds(pad, _lblWarehouse.Bottom, leftW, warehouseH);
            _lblGroup.SetBounds(pad, _warehouseGrid.Bottom + pad, leftW, captionH);
            _groupGrid.SetBounds(pad, _lblGroup.Bottom, leftW, listH - warehouseH);
            _btnOnlyStock.SetBounds(pad, bodyBottom - buttonH, leftW, buttonH);

            int x = pad * 2 + leftW;
            int rw = w - x - pad;
            int keyboardH = _keyboard.Visible ? Math.Max(220, h * 38 / 100) : 0;
            int y = top;
            if (_lblSearch.Visible)
            {
                _lblSearch.SetBounds(x, y, rw, captionH);
                y += captionH + pad;
            }
            _headerGrid.SetBounds(x, y, rw, captionH);
            y += captionH;
            _itemGrid.SetBounds(x, y, rw, Math.Max(60, bodyBottom - keyboardH - y));
            _keyboard.SetBounds(x, bodyBottom - keyboardH, rw, keyboardH);

            var buttons = new[] { _btnRefresh, _btnDetail, _btnExcel, _btnSearch, _btnClose };
            int count = _canViewPrice ? 5 : 4;
            int bw = (w - pad * (count + 1)) / count;
            int bx = pad;
            foreach (TouchButton b in buttons)
            {
                if (b == _btnExcel && !_canViewPrice)
                    continue;
                b.SetBounds(bx, buttonY, bw, buttonH);
                bx += bw + pad;
            }
        }

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
            if (disposing)
            {
                _titleFont.Dispose();
                _captionFont.Dispose();
                _btnFont.Dispose();
            }
        }
    }
}
