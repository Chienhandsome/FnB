using System;
using System.Collections.Generic;
using FirebirdSql.Data.FirebirdClient;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services.MilkTea;

namespace Kazuko_FnB.Services
{
    public sealed partial class TableService
    {
        // ------------------------------------------------------------------ Trà sữa: thêm ly, sửa ly, nạp lựa chọn (§2–§5)

        /// <summary>
        /// Thêm ly trà sữa (dòng cha size + các dòng con topping) trong MỘT giao dịch.
        /// Đọc khai báo ở tệp phụ TRƯỚC khi mở giao dịch chính; bên trong giao dịch đọc lại size và topping từ CSDL chính,
        /// tính giá theo khu vực bằng <see cref="OrderCalculator.ResolveAreaPrice"/> và kiểm/dựng ghi chú qua <see cref="MilkTeaCupCalculator"/>.
        /// </summary>
        public ServiceOpResult AddCup(
            string billId,
            string tableId,
            MilkTeaCupChoice choice,
            Action testHookAfterParentInsert = null)
        {
            if (choice == null || choice.Size == null || string.IsNullOrWhiteSpace(choice.Size.ProductId))
                return ServiceOpResult.Fail("Hãy chọn size cho ly.");
            if (choice.CupCount <= 0m)
                return ServiceOpResult.Fail("Số ly phải lớn hơn 0, hãy nhập lại.");

            // Đọc tệp phụ _TRASUA.FDB TRƯỚC khi mở giao dịch CSDL chính.
            MilkTeaCatalogSnapshot catalog = LoadMilkTeaCatalogSnapshot();
            ServiceOpResult outcome = null;

            _repo.RunInTransaction((conn, tx) =>
            {
                outcome = AddCupIn(conn, tx, billId, tableId, choice, catalog, testHookAfterParentInsert);
            });

            return outcome ?? ServiceOpResult.Fail("Không thể thêm ly trà sữa.");
        }

        private ServiceOpResult AddCupIn(
            FbConnection conn,
            FbTransaction tx,
            string billId,
            string tableId,
            MilkTeaCupChoice choice,
            MilkTeaCatalogSnapshot catalog,
            Action testHookAfterParentInsert)
        {
            decimal roundStep = SystemConfig.LamTronTien;
            bool allowNegativeStock = false; // am-kho-theo-kho: xét cờ từng kho trong hàm kiểm tồn

            ServiceOpResult blocked;
            if (IsBillBlockedIn(conn, tx, billId, tableId, out blocked))
                return blocked;
            int tempPrint;
            if (!ServiceOrderRepository.IsBillEditableIn(conn, tx, billId, tableId, out tempPrint))
                return ServiceOpResult.Fail(ServiceOrderConstants.BillAlreadyPaid);

            ServiceOrderHeader header = ServiceOrderRepository.LoadBillIn(conn, tx, billId);
            if (header == null)
                return ServiceOpResult.Fail(ServiceOrderConstants.BillAlreadyPaid);

            ResolvedCupData resolved;
            string resolveErr = ResolveCupChoiceFromDbIn(conn, tx, header, catalog, choice, out resolved);
            if (resolveErr != null)
                return ServiceOpResult.Fail(resolveErr);

            string warehouseId = ServiceOrderRepository.ResolveWarehouseIdIn(conn, tx, header.WarehouseId);
            if (!allowNegativeStock)
            {
                string stockErr = CheckStockForCupAdditionIn(
                    conn, tx, header, resolved.SizeItem, choice.CupCount, resolved.Toppings, warehouseId);
                if (stockErr != null)
                    return ServiceOpResult.Fail(stockErr);
            }

            DateTime now = InvoiceNumberRepository.GetServerTimestamp(conn, tx);
            string cleanNote = (resolved.Summary.Note ?? "").Trim();
            decimal unitPrice = resolved.Summary.UnitPrice;
            string itemName = resolved.SizeItem.Name;
            bool isOpenItem = resolved.SizeItem.ProductTypeId == ProductRules.TypeOpen;
            bool isCombo = resolved.SizeItem.ProductTypeId == ProductRules.TypeCombo;
            bool isComboOpen = resolved.SizeItem.ProductTypeId == ProductRules.TypeComboOpen;
            bool allowMerge = !SystemConfig.NhapMotMatHangNhieuLanTrongPhieu
                && !isOpenItem && !isComboOpen && choice.CupCount > 0m;

            string newTopSig = MilkTeaLineRules.ToppingSignature(resolved.ServerChoice.Toppings);
            ServiceOrderLine match = allowMerge
                ? header.Lines.Find(l =>
                    !l.IsComboChild && !l.IsMaterialExport && !l.IsPromoGift
                    && l.Quantity > 0m
                    && string.Equals(l.ProductId, resolved.SizeItem.Id, StringComparison.Ordinal)
                    && (l.IsPromoDiscounted || (l.DiscountRate == 0m && !l.DiscountByMoney))
                    && string.Equals(l.Note ?? "", cleanNote, StringComparison.Ordinal)
                    && (resolved.SizeItem.PriceByTime || l.UnitPrice == unitPrice)
                    && string.Equals(MilkTeaLineRules.ToppingSignature(l, header.Lines), newTopSig, StringComparison.Ordinal))
                : null;

            if (match != null)
            {
                match.Quantity += choice.CupCount;
                if (resolved.SizeItem.PriceByTime)
                    match.UnitPrice = unitPrice;
                OrderCalculator.RecalcLine(match);
                ServiceOrderRepository.UpdateLineIn(conn, tx, match, _session.UserId, now);
                if (!string.IsNullOrEmpty(match.ComboId) && (resolved.Toppings.Count > 0 || isCombo))
                {
                    ServiceOrderRepository.UpdateComboChildrenQtyIn(
                        conn, tx, header.Id, match.ComboId, match.Quantity, _session.UserId, now);
                    UpdateChildrenQtyInMemory(header.Lines, match.ComboId, match.Quantity);
                }
            }
            else
            {
                string comboId = DbHelper.NewId();
                var newLine = new ServiceOrderLine
                {
                    Id = DbHelper.NewId(),
                    OrderId = header.Id,
                    ProductId = resolved.SizeItem.Id,
                    ProductGroupId = resolved.SizeItem.GroupId,
                    ProductTypeId = resolved.SizeItem.ProductTypeId,
                    DrinkTypeId = resolved.SizeItem.DrinkTypeId,
                    ItemName = itemName,
                    UnitId = resolved.SizeItem.UnitId,
                    WarehouseId = warehouseId,
                    Quantity = choice.CupCount,
                    UnitPrice = unitPrice,
                    CostPrice = resolved.UnitCost,
                    DiscountRate = 0m,
                    DiscountAmount = 0m,
                    DiscountByMoney = false,
                    Note = cleanNote,
                    ComboId = comboId,
                    ComboParentId = "",
                    ComboQty = 0m
                };
                OrderCalculator.RecalcLine(newLine);
                ServiceOrderRepository.InsertLineIn(conn, tx, newLine, _session.UserId, now);
                header.Lines.Add(newLine);

                if (testHookAfterParentInsert != null)
                    testHookAfterParentInsert();

                InsertCupToppingChildrenIn(
                    conn, tx, header, comboId, warehouseId, choice.CupCount, resolved.Toppings, _session.UserId, now);
            }

            string promoWarning = ApplyPromotionsAndRecalcIn(conn, tx, header, roundStep, now, allowNegativeStock);

            _activityLogger.WriteBatch(conn, tx, new[]
            {
                new ActivityLogRequest
                {
                    FunctionName = ActivityConstants.FuncSuDungDichVu,
                    Kind = ActivityKind.ThemMon,
                    BillId = header.Id,
                    TableName = header.TableName,
                    Note = ClipAudit("Thêm " + itemName),
                    ItemName = itemName,
                    Quantity = choice.CupCount,
                    UnitPrice = unitPrice,
                    Amount = choice.CupCount * unitPrice,
                    Time = now
                }
            });

            ServiceOrderHeader loaded = ServiceOrderRepository.LoadBillIn(conn, tx, billId);
            PopulatePromotionLabelsIn(conn, tx, loaded, roundStep);
            return ServiceOpResult.Success(loaded, promoWarning);
        }

        /// <summary>
        /// Sửa dòng ly trà sữa: giữ nguyên Id, ComboId và giảm giá của dòng; thay size, giá, ghi chú, giá vốn, số lượng và bộ dòng con.
        /// Nếu ly đã gửi bếp hoặc tiền dòng giảm so với trước thì đòi đúng quyền, mật khẩu giảm đồ và các bước chặn như DeleteLine.
        /// Kiểm tồn chỉ cho phần tăng thêm.
        /// </summary>
        public ServiceOpResult EditCup(
            string billId,
            string tableId,
            string lineId,
            MilkTeaCupChoice choice,
            UserSession overrideSession = null,
            string reducePassword = null)
        {
            if (string.IsNullOrEmpty(lineId))
                return ServiceOpResult.Fail(ServiceOrderConstants.SelectLineToReduce);
            if (choice == null || choice.Size == null || string.IsNullOrWhiteSpace(choice.Size.ProductId))
                return ServiceOpResult.Fail("Hãy chọn size cho ly.");
            if (choice.CupCount <= 0m)
                return ServiceOpResult.Fail("Số ly phải lớn hơn 0, hãy nhập lại.");

            UserSession actor = overrideSession ?? _session;
            MilkTeaCatalogSnapshot catalog = LoadMilkTeaCatalogSnapshot();
            HashSet<string> milkTeaSizeIds = ExtractDeclaredSizeIds(catalog);
            ServiceOpResult outcome = null;
            decimal roundStep = SystemConfig.LamTronTien;

            _repo.RunInTransaction((conn, tx) =>
            {
                if (IsBillBlockedIn(conn, tx, billId, tableId, out outcome))
                    return;
                int tempPrint;
                if (!ServiceOrderRepository.IsBillEditableIn(conn, tx, billId, tableId, out tempPrint))
                {
                    outcome = ServiceOpResult.Fail(ServiceOrderConstants.BillAlreadyPaid);
                    return;
                }

                ServiceOrderHeader header = ServiceOrderRepository.LoadBillIn(conn, tx, billId);
                string lineErr;
                ServiceOrderLine line = FindEditablePositiveParentLine(header, lineId, out lineErr);
                if (line == null)
                {
                    outcome = ServiceOpResult.Fail(lineErr);
                    return;
                }
                if (!MilkTeaLineRules.IsCupProductType(line.ProductTypeId))
                {
                    outcome = ServiceOpResult.Fail("Dòng này là combo, không sửa được bằng hộp chọn ly.");
                    return;
                }

                ResolvedCupData resolved;
                string resolveErr = ResolveCupChoiceFromDbIn(conn, tx, header, catalog, choice, out resolved);
                if (resolveErr != null)
                {
                    outcome = ServiceOpResult.Fail(resolveErr);
                    return;
                }

                decimal oldAmount = line.Amount;
                decimal outRate;
                decimal outDiscAmt;
                decimal newAmount = OrderCalculator.CalcLineAmount(
                    choice.CupCount,
                    resolved.Summary.UnitPrice,
                    line.DiscountRate,
                    line.DiscountAmount,
                    line.DiscountByMoney,
                    out outRate,
                    out outDiscAmt);

                bool isCupWithToppings = MilkTeaLineRules.IsCupWithToppings(line, header.Lines);
                bool matchByNote = isCupWithToppings
                    || (!string.IsNullOrEmpty(line.ProductId) && milkTeaSizeIds.Contains(line.ProductId));
                decimal printed = matchByNote
                    ? ServiceOrderRepository.GetPrintedKitchenQtyByNoteIn(conn, tx, header.Id, line.ItemName, line.Note)
                    : ServiceOrderRepository.GetPrintedKitchenQtyIn(conn, tx, header.Id, line.ItemName);

                bool needsReduceCheck = printed > 0m || newAmount < oldAmount;
                if (needsReduceCheck)
                {
                    if (!HasFunction(actor, ServiceOrderConstants.FuncXoaGiamMon))
                    {
                        outcome = ServiceOpResult.ReLogin(ServiceOrderConstants.FuncXoaGiamMon);
                        return;
                    }
                    if (!IsReducePasswordAccepted(reducePassword))
                    {
                        outcome = ServiceOpResult.Fail(ServiceOrderConstants.WrongReducePassword);
                        return;
                    }
                    if (tempPrint > 0 && !RequiresReducePassword && !CanModifyAfterTempPrint(actor))
                    {
                        outcome = ServiceOpResult.Fail(ServiceOrderConstants.CannotDeleteTempPrinted);
                        return;
                    }
                    if (printed > 0m)
                    {
                        string kitchenErr = CheckKitchenPrintBeforeReduceIn(
                            conn, tx, header, line, 0m, actor, true, milkTeaSizeIds);
                        if (kitchenErr != null)
                        {
                            outcome = ServiceOpResult.Fail(kitchenErr);
                            return;
                        }
                    }
                }

                string warehouseId = ServiceOrderRepository.ResolveWarehouseIdIn(conn, tx, line.WarehouseId ?? header.WarehouseId);
                string stockErr = CheckStockForCupEditIn(
                    conn, tx, header, line, resolved.SizeItem, choice.CupCount, resolved.Toppings, warehouseId);
                if (stockErr != null)
                {
                    outcome = ServiceOpResult.Fail(stockErr);
                    return;
                }

                DateTime now = InvoiceNumberRepository.GetServerTimestamp(conn, tx);
                string oldName = line.ItemName;
                if (string.IsNullOrEmpty(line.ComboId))
                    line.ComboId = DbHelper.NewId();

                line.ProductId = resolved.SizeItem.Id;
                line.ProductGroupId = resolved.SizeItem.GroupId;
                line.ProductTypeId = resolved.SizeItem.ProductTypeId;
                line.DrinkTypeId = resolved.SizeItem.DrinkTypeId;
                line.ItemName = resolved.SizeItem.Name;
                line.UnitId = resolved.SizeItem.UnitId;
                line.Quantity = choice.CupCount;
                line.UnitPrice = resolved.Summary.UnitPrice;
                line.CostPrice = resolved.UnitCost;
                line.Note = (resolved.Summary.Note ?? "").Trim();
                OrderCalculator.RecalcLine(line);
                ServiceOrderRepository.UpdateCupLineIn(conn, tx, line, actor.UserId, now);

                ServiceOrderRepository.DeleteComboChildrenOnlyIn(conn, tx, header.Id, line.ComboId);
                header.Lines.RemoveAll(x => string.Equals(x.ComboParentId, line.ComboId, StringComparison.Ordinal));
                InsertCupToppingChildrenIn(
                    conn, tx, header, line.ComboId, warehouseId, choice.CupCount, resolved.Toppings, actor.UserId, now);

                string promoWarning = ApplyPromotionsAndRecalcIn(conn, tx, header, roundStep, now, false, actor.UserId);

                _activityLogger.WriteBatch(conn, tx, new[]
                {
                    new ActivityLogRequest
                    {
                        FunctionName = ActivityConstants.FuncSuDungDichVu,
                        Kind = needsReduceCheck ? ActivityKind.GiamMon : ActivityKind.Khac,
                        BillId = header.Id,
                        TableName = header.TableName,
                        Note = ClipAudit("Sửa ly " + oldName + " -> " + line.ItemName),
                        ItemName = line.ItemName,
                        Quantity = line.Quantity,
                        UnitPrice = line.UnitPrice,
                        Amount = line.Amount,
                        Account = actor.UserName,
                        UserId = actor.UserId,
                        Time = now
                    }
                });

                ServiceOrderHeader loaded = ServiceOrderRepository.LoadBillIn(conn, tx, billId);
                PopulatePromotionLabelsIn(conn, tx, loaded, roundStep);
                outcome = ServiceOpResult.Success(loaded, promoWarning);
            });

            return outcome ?? ServiceOpResult.Fail("Không thể sửa ly trà sữa.");
        }

        /// <summary>Dựng lại lựa chọn ly từ dòng hóa đơn để mở hộp sửa ly.</summary>
        public MilkTeaCupChoice LoadCupChoice(ServiceOrderLine line, IList<ServiceOrderLine> lines)
        {
            if (line == null)
                return null;
            MilkTeaCatalogSnapshot catalog = LoadMilkTeaCatalogSnapshot();
            return MilkTeaLineRules.ParseCupChoice(line, lines, catalog, MilkTeaStore.BuildDefaultOptions());
        }
    }
}
