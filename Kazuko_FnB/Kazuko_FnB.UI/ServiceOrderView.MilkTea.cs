using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Services.MilkTea;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.MilkTea;
using Kazuko_FnB.UI.Printing;

namespace Kazuko_FnB.UI
{
    /// <summary>
    /// Phần tích hợp Kivaro Trà Sữa cho màn bán hàng Desktop (<see cref="ServiceOrderView"/>):
    /// bọc nạp món qua <see cref="MilkTeaMenuBuilder"/>, mở <see cref="MilkTeaCupDialog"/> khi thêm hoặc sửa ly,
    /// ẩn dòng con topping trên lưới đơn và vẽ 2 dòng (tên size trên, ghi chú nhỏ bên dưới).
    /// Khi không phải bản trà sữa, mọi hàm đều bỏ qua để bản FnB chạy y hệt trước.
    /// </summary>
    internal sealed partial class ServiceOrderView
    {
        private MilkTeaCatalogSnapshot _milkTeaCatalog;
        private bool _milkTeaGridHooked;
        private Font _milkTeaNoteFont;

        internal bool? MilkTeaEnabledOverrideForTest { get; set; }
        internal Func<ServiceOrderLine, IList<ServiceOrderLine>, MilkTeaCupChoice> LoadCupChoiceOverrideForTest { get; set; }
        internal ICupLabelPrinter CupLabelPrinterOverrideForTest { get; set; }

        private bool IsMilkTeaEnabled
        {
            get { return MilkTeaEnabledOverrideForTest ?? MilkTeaService.IsMilkTeaEdition; }
        }

        private List<ServiceMenuItem> LoadMenuItemsWithMilkTea()
        {
            List<ServiceMenuItem> raw = _service.LoadMenuItems();
            if (!IsMilkTeaEnabled)
            {
                _milkTeaCatalog = null;
                return raw;
            }
            _milkTeaCatalog = new MilkTeaService(_session.DatabasePath, isMilkTeaEnabled: true).LoadCatalog(forSale: true);
            return MilkTeaMenuBuilder.Build(raw, _milkTeaCatalog);
        }

        private MilkTeaCatalogSnapshot EnsureMilkTeaCatalogLoaded()
        {
            if (_milkTeaCatalog == null && IsMilkTeaEnabled)
                _milkTeaCatalog = new MilkTeaService(_session.DatabasePath, isMilkTeaEnabled: true).LoadCatalog(forSale: true);
            return _milkTeaCatalog;
        }

        private bool TryAddMilkTeaItem(ServiceMenuItem item)
        {
            if (!IsMilkTeaEnabled || item == null || !item.IsMilkTeaProduct)
                return false;

            if (!IsReadyToAddItem())
            {
                ShowWarning(ServiceOrderConstants.SelectTableFirst);
                return true;
            }
            if (item.TempLocked)
            {
                ShowWarning(ServiceOrderConstants.ProductTempLocked);
                return true;
            }

            MilkTeaCatalogSnapshot catalog = EnsureMilkTeaCatalogLoaded();
            MilkTeaProduct product = catalog != null && catalog.Products != null
                ? catalog.Products.Find(p => p != null && string.Equals(p.Id, item.MilkTeaProductId, StringComparison.Ordinal))
                : null;
            if (product == null)
            {
                ShowWarning(ServiceOrderConstants.ProductDeleted);
                return true;
            }

            string preselectedSizeId = MilkTeaMenuBuilder.MatchExactSizeProductId(item, _menuPicker.SearchText);
            string priceLevelId = ResolveActivePriceLevelId();
            decimal initialQty = _numAddQty.Value > 0m ? _numAddQty.Value : 1m;

            MilkTeaCupChoice choice = MilkTeaCupDialog.Ask(
                this,
                catalog,
                product,
                preselectedSizeId,
                null,
                priceLevelId,
                initialQty,
                SuppressPopup,
                _canViewPrice);
            if (choice == null)
                return true;

            ServiceOpResult res = ExecuteAddOrOpenCounterCup(choice);
            if (!res.Ok)
            {
                ShowWarning(res.ErrorMessage);
                return true;
            }

            _currentBill = res.Bill;
            RenderCurrentBill();
            decimal unitPrice = MilkTeaCupCalculator.CalculateUnitPrice(choice);
            string displayName = choice.Size != null && !string.IsNullOrWhiteSpace(choice.Size.ProductName)
                ? choice.Size.ProductName
                : (product.Name ?? item.Name);
            NotifyPoleDisplayItemAdded(item, choice.CupCount, unitPrice, displayName);
            OnOrderItemsChangedForAutoPrint();
            if (!string.IsNullOrEmpty(res.PromotionWarning))
                ShowWarning(res.PromotionWarning);
            _menuPicker.FocusSearch();
            return true;
        }

        internal void EditSelectedCup()
        {
            ServiceOrderLine line = SelectedParentLine();
            if (_currentBill == null || _currentTable == null || line == null)
            {
                ShowWarning(ServiceOrderConstants.SelectLineToReduce);
                return;
            }
            TryEditMilkTeaCup(line);
        }

        private bool CanEditSelectedMilkTeaCup()
        {
            if (!IsMilkTeaEnabled || _currentBill == null || _currentBill.PaidFlag != 0)
                return false;
            ServiceOrderLine line = SelectedParentLine();
            return IsMilkTeaCupLine(line);
        }

        private bool CanReprintSelectedMilkTeaLabel()
        {
            if (!IsMilkTeaEnabled || _currentBill == null)
                return false;
            ServiceOrderLine line = SelectedParentLine();
            return line != null && line.Quantity > 0m && IsMilkTeaCupLine(line);
        }

        /// <summary>In lại đủ số tem của dòng ly đang chọn (không ghi TINCHEBIEN, không gửi bếp, có lưu vết "In lại tem").</summary>
        internal bool ReprintSelectedCupLabel()
        {
            if (!IsMilkTeaEnabled)
                return false;
            ServiceOrderLine line = SelectedParentLine();
            if (_currentBill == null || line == null)
            {
                ShowWarning("Mời bạn chọn dòng ly cần in lại tem.");
                return false;
            }
            string err;
            bool ok = KitchenPrintCoordinator.ReprintCupLine(
                _session.DatabasePath,
                _session,
                _currentBill,
                line,
                out err,
                CupLabelPrinterOverrideForTest,
                null,
                IsMilkTeaEnabled);
            if (!ok)
            {
                ShowWarning(err);
                return false;
            }
            return true;
        }

        private bool IsMilkTeaCupLine(ServiceOrderLine line)
        {
            if (!IsMilkTeaEnabled || line == null || _currentBill == null)
                return false;
            if (!MilkTeaLineRules.IsCupProductType(line.ProductTypeId))
                return false;
            if (MilkTeaLineRules.IsCupWithToppings(line, _currentBill.Lines))
                return true;
            MilkTeaCatalogSnapshot catalog = EnsureMilkTeaCatalogLoaded();
            return MilkTeaMenuBuilder.FindProductBySizeProductId(catalog, line.ProductId) != null;
        }

        private bool TryEditMilkTeaCup(ServiceOrderLine line)
        {
            if (!IsMilkTeaCupLine(line))
                return false;

            MilkTeaCatalogSnapshot catalog = EnsureMilkTeaCatalogLoaded();
            MilkTeaCupChoice existing = LoadCupChoiceOverrideForTest != null
                ? LoadCupChoiceOverrideForTest(line, _currentBill.Lines)
                : _service.LoadCupChoice(line, _currentBill.Lines);
            MilkTeaProduct product = existing != null && existing.Product != null
                ? existing.Product
                : MilkTeaMenuBuilder.FindProductBySizeProductId(catalog, line.ProductId);
            if (product == null)
                return false;
            if (existing == null)
                existing = MilkTeaCupEditor.BuildFallbackEditChoice(product, line);

            string priceLevelId = _currentTable != null ? _currentTable.AreaPriceLevelId : "1";
            MilkTeaCupChoice updated = MilkTeaCupDialog.Ask(
                this,
                catalog,
                product,
                null,
                existing,
                priceLevelId,
                line.Quantity,
                SuppressPopup,
                _canViewPrice);
            if (updated == null)
                return true;

            ServiceOpResult res = _service.EditCup(_currentBill.Id, _currentTable.Id, line.Id, updated);
            if (!res.Ok && (res.NeedsReLogin || string.Equals(res.ErrorMessage, ServiceOrderConstants.WrongReducePassword, StringComparison.Ordinal)))
            {
                UserSession authSession = res.NeedsReLogin
                    ? ResolvePermissionSession(res.RequiredFunctionId ?? ServiceOrderConstants.FuncXoaGiamMon, "Xóa giảm món")
                    : null;
                if (res.NeedsReLogin && authSession == null)
                    return true;

                string password = null;
                if (TableService.RequiresReducePassword)
                {
                    if (!TryObtainReducePassword("Sửa ly: " + line.ItemName, out password))
                        return true;
                }
                res = _service.EditCup(_currentBill.Id, _currentTable.Id, line.Id, updated, authSession, password);
            }

            ApplyMutationResult(res, line.Id, true);
            return true;
        }

        private bool IsHiddenMilkTeaToppingRow(ServiceOrderLine line)
        {
            if (!IsMilkTeaEnabled || _currentBill == null)
                return false;
            return MilkTeaMenuBuilder.IsHiddenToppingChild(line, _currentBill.Lines);
        }

        private void EnsureMilkTeaGridHook()
        {
            if (_milkTeaGridHooked || !IsMilkTeaEnabled)
                return;
            _milkTeaGridHooked = true;
            _milkTeaNoteFont = AppFonts.Body(ThemeManager.SmallFontSize);
            _detailGrid.CellPainting += DetailGrid_MilkTeaCellPainting;
            _detailGrid.Disposed += delegate
            {
                if (_milkTeaNoteFont != null)
                {
                    _milkTeaNoteFont.Dispose();
                    _milkTeaNoteFont = null;
                }
            };
        }

        private void ApplyMilkTeaCupRowLayout(DataGridViewRow row, ServiceOrderLine line)
        {
            if (!IsMilkTeaEnabled || row == null || line == null)
                return;
            float s = DeviceDpi / 96f;
            bool twoLine = IsMilkTeaCupLine(line) && !string.IsNullOrWhiteSpace(ServiceOrderItemRules.FormatLineNote(line));
            row.Height = twoLine
                ? Math.Max((int)Math.Round(48 * s), 44)
                : Math.Max((int)Math.Round(36 * s), 34);
        }

        private void DetailGrid_MilkTeaCellPainting(object sender, DataGridViewCellPaintingEventArgs e)
        {
            if (!IsMilkTeaEnabled || e.RowIndex < 0 || e.RowIndex >= _displayedLines.Count)
                return;
            if (e.ColumnIndex < 0 || !string.Equals(_detailGrid.Columns[e.ColumnIndex].Name, "colItemName", StringComparison.Ordinal))
                return;

            ServiceOrderLine line = _displayedLines[e.RowIndex];
            if (!IsMilkTeaCupLine(line))
                return;
            string note = ServiceOrderItemRules.FormatLineNote(line);
            if (string.IsNullOrWhiteSpace(note))
                return;

            e.PaintBackground(e.CellBounds, true);
            bool selected = (e.State & DataGridViewElementStates.Selected) != 0;
            Color topFore = selected ? e.CellStyle.SelectionForeColor : (e.CellStyle.ForeColor.IsEmpty ? _theme.Text : e.CellStyle.ForeColor);
            Color subFore = selected ? e.CellStyle.SelectionForeColor : _theme.TextMuted;
            Font topFont = e.CellStyle.Font ?? _bodyFont;
            Font subFont = _milkTeaNoteFont ?? _bodyFont;

            float s = DeviceDpi / 96f;
            int padX = Math.Max(4, (int)Math.Round(4 * s));
            int padY = Math.Max(2, (int)Math.Round(2 * s));
            int topH = Math.Max(16, (e.CellBounds.Height - padY * 2) * 54 / 100);
            var topRect = new Rectangle(e.CellBounds.X + padX, e.CellBounds.Y + padY, Math.Max(4, e.CellBounds.Width - padX * 2), topH);
            var subRect = new Rectangle(e.CellBounds.X + padX, topRect.Bottom, Math.Max(4, e.CellBounds.Width - padX * 2), Math.Max(12, e.CellBounds.Bottom - topRect.Bottom - padY));

            const TextFormatFlags flags = TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix;
            TextRenderer.DrawText(e.Graphics, ServiceOrderItemRules.FormatLineDisplayName(line), topFont, topRect, topFore, flags);
            TextRenderer.DrawText(e.Graphics, note.Trim(), subFont, subRect, subFore, flags);
            e.Handled = true;
        }
    }
}
