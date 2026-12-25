using System;
using System.Collections.Generic;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Services
{
    public sealed partial class TableService
    {
        private sealed class ReturnItemsRollbackException : Exception
        {
            public ReturnItemsRollbackException(string message) : base(message) { }
        }

        /// <summary>
        /// Kiểm đồ / Trả đồ cho hóa đơn đang mở (DATHANHTOAN = 0) trong MỘT transaction duy nhất:
        /// - Kiểm quyền ServiceOrderConstants.FuncXoaGiamMon (thiếu trả NeedsReLogin).
        /// - Đọc lại hóa đơn và toàn bộ dòng từ CSDL, từ chối nếu hóa đơn đã thanh toán hoặc đã hủy.
        /// - Tính lại nhóm bằng ReturnItemRules.BuildReturnableGroups để SL trả không vượt SL còn lại (chống bấm hai lần / hai máy).
        /// - Thêm dòng SL âm bằng ReturnItemRules.CreateReturnLine (giữ đúng đơn giá, % giảm, ĐVT, kho);
        ///   mặt hàng combo thêm dòng vật tư âm theo định lượng DDINHLUONG như ApplyConfirmedReturns.
        /// - Tính lại tổng hóa đơn qua ApplyPromotionsAndRecalcIn, ghi TDONHANG.GIOTRADO = giờ máy chủ,
        ///   và ghi lưu vết ActivityKind.TraDo bằng ReturnItemRules.FormatReturnLogNote trong cùng transaction.
        /// </summary>
        public ServiceOpResult ReturnItems(
            string billId,
            string tableId,
            IList<ReturnableItemRow> returnItems,
            UserSession overrideSession = null,
            Action testHookBeforeCommit = null)
        {
            if (string.IsNullOrEmpty(billId))
                return ServiceOpResult.Fail(ServiceOrderConstants.SelectTableFirst);

            var requestedByKey = new Dictionary<string, decimal>(StringComparer.Ordinal);
            var requestedOrder = new List<string>();
            if (returnItems != null)
            {
                for (int i = 0; i < returnItems.Count; i++)
                {
                    ReturnableItemRow item = returnItems[i];
                    if (item == null)
                        continue;
                    if (item.ReturnQty < 0m)
                        return ServiceOpResult.Fail("Số lượng trả lại không hợp lệ.");
                    if (item.ReturnQty == 0m)
                        continue;

                    string key = !string.IsNullOrEmpty(item.GroupKey)
                        ? item.GroupKey
                        : ReturnItemRules.BuildGroupKey(
                            item.ProductId,
                            item.ProductTypeId,
                            item.ItemName,
                            item.UnitPrice,
                            item.DiscountRate,
                            item.UnitId,
                            item.ToppingSignature);

                    decimal existing;
                    if (requestedByKey.TryGetValue(key, out existing))
                    {
                        requestedByKey[key] = existing + item.ReturnQty;
                    }
                    else
                    {
                        requestedByKey[key] = item.ReturnQty;
                        requestedOrder.Add(key);
                    }
                }
            }

            if (requestedOrder.Count == 0)
                return ServiceOpResult.Fail("Mời bạn nhập số lượng trả lại lớn hơn 0 cho ít nhất một mặt hàng.");

            UserSession actor = overrideSession ?? _session;
            if (!HasFunction(actor, ServiceOrderConstants.FuncXoaGiamMon))
                return ServiceOpResult.ReLogin(ServiceOrderConstants.FuncXoaGiamMon);

            ServiceOpResult outcome = null;
            decimal roundStep = SystemConfig.LamTronTien;

            try
            {
                _repo.RunInTransaction((conn, tx) =>
                {
                    if (IsBillBlockedIn(conn, tx, billId, null, out outcome))
                        return;
                    ServiceOrderHeader header = ServiceOrderRepository.LoadBillIn(conn, tx, billId);
                    if (header == null)
                    {
                        outcome = ServiceOpResult.Fail("Hóa đơn đã bị hủy hoặc không còn tồn tại.");
                        return;
                    }

                    int status = ServiceOrderRepository.GetBillStatusIn(conn, tx, billId);
                    if (status != 30)
                    {
                        outcome = ServiceOpResult.Fail("Hóa đơn đã bị hủy, không thể trả đồ.");
                        return;
                    }

                    if (header.PaidFlag != 0)
                    {
                        outcome = ServiceOpResult.Fail(ServiceOrderConstants.BillAlreadyPaid);
                        return;
                    }

                    string effectiveTableId = !string.IsNullOrEmpty(tableId) ? tableId : header.TableId;
                    int tempPrint;
                    if (!ServiceOrderRepository.IsBillEditableIn(conn, tx, billId, effectiveTableId, out tempPrint))
                    {
                        outcome = ServiceOpResult.Fail(ServiceOrderConstants.BillAlreadyPaid);
                        return;
                    }

                    List<ReturnableItemRow> freshGroups = ReturnItemRules.BuildReturnableGroups(header.Lines);
                    var freshByKey = new Dictionary<string, ReturnableItemRow>(StringComparer.Ordinal);
                    for (int i = 0; i < freshGroups.Count; i++)
                        freshByKey[freshGroups[i].GroupKey] = freshGroups[i];

                    for (int i = 0; i < requestedOrder.Count; i++)
                    {
                        string key = requestedOrder[i];
                        decimal reqQty = requestedByKey[key];
                        ReturnableItemRow fresh;
                        decimal availQty = freshByKey.TryGetValue(key, out fresh) ? fresh.OrderQty : 0m;
                        if (reqQty > availQty)
                        {
                            outcome = ServiceOpResult.Fail(ReturnItemRules.FormatReturnQtyExceeded(reqQty, availQty));
                            return;
                        }
                    }

                    DateTime now = InvoiceNumberRepository.GetServerTimestamp(conn, tx);
                    var logs = new List<ActivityLogRequest>(requestedOrder.Count);

                    for (int i = 0; i < requestedOrder.Count; i++)
                    {
                        string key = requestedOrder[i];
                        ReturnableItemRow fresh = freshByKey[key];
                        decimal reqQty = requestedByKey[key];

                        string comboId = DbHelper.NewId();
                        ServiceOrderLine retLine = ReturnItemRules.CreateReturnLine(header.Id, fresh, reqQty, DbHelper.NewId(), comboId);
                        if (string.IsNullOrEmpty(retLine.WarehouseId))
                            retLine.WarehouseId = ServiceOrderRepository.ResolveWarehouseIdIn(conn, tx, header.WarehouseId);

                        ServiceOrderRepository.InsertLineIn(conn, tx, retLine, actor.UserId, now);
                        header.Lines.Add(retLine);

                        if (string.Equals(fresh.ProductTypeId, ProductRules.TypeCombo, StringComparison.Ordinal))
                        {
                            List<ServiceRecipeComponent> comps = ServiceOrderRepository.LoadRecipeIn(conn, tx, fresh.ProductId);
                            for (int ci = 0; ci < comps.Count; ci++)
                            {
                                ServiceRecipeComponent c = comps[ci];
                                if (string.IsNullOrEmpty(c.MaterialId) || c.Quantity <= 0m)
                                    continue;
                                var child = new ServiceOrderLine
                                {
                                    Id = DbHelper.NewId(),
                                    OrderId = header.Id,
                                    ProductId = c.MaterialId,
                                    ProductTypeId = c.MaterialTypeId,
                                    ItemName = c.MaterialName,
                                    UnitId = c.UnitId,
                                    UnitName = c.UnitName ?? "",
                                    WarehouseId = retLine.WarehouseId,
                                    Quantity = -reqQty * c.Quantity,
                                    UnitPrice = 0m,
                                    CostPrice = 0m,
                                    DiscountRate = 0m,
                                    DiscountAmount = 0m,
                                    DiscountByMoney = false,
                                    Amount = 0m,
                                    Note = "",
                                    ComboId = DbHelper.NewId(),
                                    ComboParentId = comboId,
                                    ComboQty = c.Quantity
                                };
                                ServiceOrderRepository.InsertLineIn(conn, tx, child, actor.UserId, now);
                                header.Lines.Add(child);
                            }
                        }
                        else if (fresh.Toppings != null && fresh.Toppings.Count > 0)
                        {
                            for (int ti = 0; ti < fresh.Toppings.Count; ti++)
                            {
                                ReturnableToppingSpec top = fresh.Toppings[ti];
                                if (top == null || string.IsNullOrEmpty(top.ProductId) || top.ComboQty <= 0m)
                                    continue;
                                var child = new ServiceOrderLine
                                {
                                    Id = DbHelper.NewId(),
                                    OrderId = header.Id,
                                    ProductId = top.ProductId,
                                    ProductTypeId = top.ProductTypeId ?? "0",
                                    DrinkTypeId = top.DrinkTypeId ?? "1",
                                    ItemName = top.ItemName ?? "",
                                    UnitId = top.UnitId,
                                    UnitName = top.UnitName ?? "",
                                    WarehouseId = !string.IsNullOrEmpty(top.WarehouseId) ? top.WarehouseId : retLine.WarehouseId,
                                    Quantity = -reqQty * top.ComboQty,
                                    UnitPrice = 0m,
                                    CostPrice = 0m,
                                    DiscountRate = 0m,
                                    DiscountAmount = 0m,
                                    DiscountByMoney = false,
                                    Amount = 0m,
                                    Note = "",
                                    ComboId = DbHelper.NewId(),
                                    ComboParentId = comboId,
                                    ComboQty = top.ComboQty
                                };
                                ServiceOrderRepository.InsertLineIn(conn, tx, child, actor.UserId, now);
                                header.Lines.Add(child);
                            }
                        }

                        logs.Add(new ActivityLogRequest
                        {
                            FunctionName = ActivityConstants.FuncSuDungDichVu,
                            Kind = ActivityKind.TraDo,
                            BillId = header.Id,
                            TableName = header.TableName,
                            Note = ReturnItemRules.FormatReturnLogNote(fresh.ItemName, reqQty, fresh.UnitPrice),
                            ItemName = fresh.ItemName,
                            Quantity = reqQty,
                            UnitPrice = fresh.UnitPrice,
                            Amount = retLine.Amount,
                            Account = actor.UserName,
                            UserId = actor.UserId,
                            Time = now
                        });
                    }

                    string promoWarning = ApplyPromotionsAndRecalcIn(
                        conn, tx, header, roundStep, now, false, actor.UserId);

                    int updatedTime = ServiceOrderRepository.UpdateOpenBillReturnTimeIn(conn, tx, header.Id, actor.UserId, now);
                    if (updatedTime != 1)
                        throw new ReturnItemsRollbackException(ServiceOrderConstants.BillAlreadyPaid);

                    _activityLogger.WriteBatch(conn, tx, logs);

                    if (testHookBeforeCommit != null)
                        testHookBeforeCommit();

                    ServiceOrderHeader loaded = ServiceOrderRepository.LoadBillIn(conn, tx, billId);
                    PopulatePromotionLabelsIn(conn, tx, loaded, roundStep);
                    outcome = ServiceOpResult.Success(loaded, promoWarning);
                });
            }
            catch (ReturnItemsRollbackException ex)
            {
                return ServiceOpResult.Fail(UserError.Text(ex));
            }

            return outcome ?? ServiceOpResult.Fail("Không thể thực hiện kiểm đồ / trả đồ.");
        }
    }
}
