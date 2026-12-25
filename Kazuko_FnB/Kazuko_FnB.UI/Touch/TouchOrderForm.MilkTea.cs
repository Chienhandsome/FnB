using System;
using System.Collections.Generic;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Services.MilkTea;
using Kazuko_FnB.UI.Printing;

namespace Kazuko_FnB.UI.Touch
{
    /// <summary>
    /// Phần tích hợp Kivaro Trà Sữa cho màn bán hàng cảm ứng (<see cref="TouchOrderForm"/>):
    /// bọc nạp món qua <see cref="MilkTeaMenuBuilder"/>, mở <see cref="TouchMilkTeaCupDialog"/> khi thêm hoặc sửa ly,
    /// ẩn dòng con topping trên lưới đơn (giữ nguyên combo thường).
    /// Khi không phải bản trà sữa, mọi hàm đều bỏ qua để bản FnB chạy y hệt trước.
    /// </summary>
    internal sealed partial class TouchOrderForm
    {
        private MilkTeaCatalogSnapshot _milkTeaCatalog;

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
            string lastSearch = TouchSearchItemDialog.TakeLastSearchQuery();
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

            string preselectedSizeId = MilkTeaMenuBuilder.MatchExactSizeProductId(item, lastSearch);
            string priceLevelId = ResolveActivePriceLevelId();

            MilkTeaCupChoice choice = TouchMilkTeaCupDialog.Ask(
                this,
                catalog,
                product,
                preselectedSizeId,
                null,
                priceLevelId,
                1m,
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

            _bill = res.Bill;
            RenderBill();
            decimal unitPrice = MilkTeaCupCalculator.CalculateUnitPrice(choice);
            string displayName = choice.Size != null && !string.IsNullOrWhiteSpace(choice.Size.ProductName)
                ? choice.Size.ProductName
                : (product.Name ?? item.Name);
            NotifyPoleDisplayItemAdded(item, choice.CupCount, unitPrice, displayName);
            if (!string.IsNullOrEmpty(res.PromotionWarning))
                ShowWarning(res.PromotionWarning);
            return true;
        }

        /// <summary>
        /// Mở hộp chọn ly với lựa chọn cũ rồi gọi <see cref="TableService.EditCup"/>,
        /// hỏi quyền và mật khẩu giảm đồ theo đúng cách các nút giảm/xóa đang hỏi.
        /// </summary>
        internal void EditSelectedCup()
        {
            ServiceOrderLine line = SelectedParentLine();
            if (_bill == null || _table == null || line == null)
            {
                ShowWarning(ServiceOrderConstants.SelectLineToReduce);
                return;
            }
            TryEditMilkTeaCup(line);
        }

        internal bool TryEditSelectedMilkTeaCup()
        {
            ServiceOrderLine line = SelectedParentLine();
            if (_bill == null || _table == null || line == null)
                return false;
            return TryEditMilkTeaCup(line);
        }

        /// <summary>In lại đủ số tem của dòng ly đang chọn (không ghi TINCHEBIEN, không gửi bếp, có lưu vết "In lại tem").</summary>
        internal bool ReprintSelectedCupLabel()
        {
            if (!IsMilkTeaEnabled)
                return false;
            ServiceOrderLine line = SelectedParentLine();
            if (_bill == null || line == null)
            {
                ShowWarning("Mời bạn chọn dòng ly cần in lại tem.");
                return false;
            }
            string err;
            bool ok = KitchenPrintCoordinator.ReprintCupLine(
                _session.DatabasePath,
                _session,
                _bill,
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
            if (!IsMilkTeaEnabled || line == null || _bill == null)
                return false;
            if (!MilkTeaLineRules.IsCupProductType(line.ProductTypeId))
                return false;
            if (MilkTeaLineRules.IsCupWithToppings(line, _bill.Lines))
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
                ? LoadCupChoiceOverrideForTest(line, _bill.Lines)
                : _service.LoadCupChoice(line, _bill.Lines);
            MilkTeaProduct product = existing != null && existing.Product != null
                ? existing.Product
                : MilkTeaMenuBuilder.FindProductBySizeProductId(catalog, line.ProductId);
            if (product == null)
                return false;
            if (existing == null)
                existing = MilkTeaCupEditor.BuildFallbackEditChoice(product, line);

            string priceLevelId = _table != null ? _table.AreaPriceLevelId : "1";
            MilkTeaCupChoice updated = TouchMilkTeaCupDialog.Ask(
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

            ServiceOpResult res = _service.EditCup(_bill.Id, _table.Id, line.Id, updated);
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
                res = _service.EditCup(_bill.Id, _table.Id, line.Id, updated, authSession, password);
            }

            ApplyMutationResult(res, line.Id);
            return true;
        }

        private bool IsHiddenMilkTeaToppingRow(ServiceOrderLine line)
        {
            if (!IsMilkTeaEnabled || _bill == null)
                return false;
            return MilkTeaMenuBuilder.IsHiddenToppingChild(line, _bill.Lines);
        }
    }
}
