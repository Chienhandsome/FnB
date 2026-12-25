using System;
using System.Collections.Generic;
using System.Net;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services.MilkTea;
using Newtonsoft.Json.Linq;

namespace Kazuko_FnB.Services.Remote
{
    /// <summary>
    /// Các lệnh thao tác dòng món trên bill: add, inc, reduce, setqty, delete, note.
    /// Mọi lệnh ghi chạy qua ExecuteIdempotentWrite (tuần tự hóa Firebird + chống gửi trùng X-Req-Id).
    /// </summary>
    internal sealed partial class RemoteOrderRouter
    {
        private const string OpenComboCounterOnlyMessage = "Món này chỉ gọi được tại quầy.";

        private void HandleLineAdd(RemoteSession session, string reqId, HttpListenerRequest req, HttpListenerResponse res)
        {
            JObject body = ReadJsonBody(req);
            string clientIp = GetClientIp(req);
            ExecuteIdempotentWrite(session, reqId, res, delegate
            {
                string billId = ReadStr(body, "billId");
                string tableId = ReadStr(body, "tableId");
                string productId = ReadStr(body, "productId");
                decimal qty = ReadDec(body, "qty", 1m);
                string openName = ReadStr(body, "openName");
                decimal? openPrice = ReadNullableDec(body, "openPrice");
                string openUnitId = ReadStr(body, "openUnitId");
                string note = ReadStr(body, "note");

                var svc = CreateTableService(session, clientIp);
                ServiceTableInfo table;
                ApiResponse guardErr = CheckWriteTableGuard(svc, session, tableId, out table);
                if (guardErr != null)
                    return guardErr;

                ServiceMenuItem product = FindMenuItemById(svc, productId);
                decimal? overridePrice = null;
                string overrideName = null;
                string overrideUnitId = null;

                if (product != null && product.ProductTypeId == ProductRules.TypeComboOpen)
                    return ApiResponse.Fail(OpenComboCounterOnlyMessage);

                string milkTeaErr = MilkTeaMenuBuilder.CheckRemoteOrderProductBlocked(
                    _databasePath, productId, MilkTeaService.IsMilkTeaEdition);
                if (milkTeaErr != null)
                    return ApiResponse.Fail(milkTeaErr);

                if (product != null && product.ProductTypeId == ProductRules.TypeOpen)
                {
                    if (!svc.CanEditUnitPrice())
                        return ApiResponse.Fail(FormatNoPermission(ServiceOrderConstants.FuncSuaDonGia), 403);
                    if (openName.Length == 0)
                        return ApiResponse.Fail(ProductText.NameEmpty);
                    if (!openPrice.HasValue || openPrice.Value < 0m)
                        return ApiResponse.Fail("Đơn giá không được âm.");
                    overrideName = openName;
                    overridePrice = openPrice.Value;
                    overrideUnitId = openUnitId.Length > 0 ? openUnitId : null;
                }
                else if (product != null && product.PriceByTime && openPrice.HasValue)
                {
                    if (openPrice.Value < 0m)
                        return ApiResponse.Fail("Đơn giá không được âm.");
                    overridePrice = openPrice.Value;
                }

                ServiceOpResult op = svc.AddItem(
                    billId,
                    tableId,
                    productId,
                    qty,
                    overridePrice,
                    overrideName,
                    overrideUnitId,
                    note);

                return HandleMutationResult(svc, session, table, tableId, op, false);
            });
        }

        private void HandleLineInc(RemoteSession session, string reqId, HttpListenerRequest req, HttpListenerResponse res)
        {
            JObject body = ReadJsonBody(req);
            string clientIp = GetClientIp(req);
            ExecuteIdempotentWrite(session, reqId, res, delegate
            {
                string billId = ReadStr(body, "billId");
                string tableId = ReadStr(body, "tableId");
                string lineId = ReadStr(body, "lineId");
                decimal by = ReadDec(body, "by", 1m);

                var svc = CreateTableService(session, clientIp);
                ServiceTableInfo table;
                ApiResponse guardErr = CheckWriteTableGuard(svc, session, tableId, out table);
                if (guardErr != null)
                    return guardErr;

                ServiceOpResult op = svc.IncreaseLineQty(billId, tableId, lineId, by);
                return HandleMutationResult(svc, session, table, tableId, op, false);
            });
        }

        private void HandleLineReduce(RemoteSession session, string reqId, HttpListenerRequest req, HttpListenerResponse res)
        {
            JObject body = ReadJsonBody(req);
            string clientIp = GetClientIp(req);
            ExecuteIdempotentWrite(session, reqId, res, delegate
            {
                string billId = ReadStr(body, "billId");
                string tableId = ReadStr(body, "tableId");
                string lineId = ReadStr(body, "lineId");
                decimal by = ReadDec(body, "by", 1m);
                string reducePassword = ReadNullableRawStr(body, "reducePassword");

                var svc = CreateTableService(session, clientIp);
                ServiceTableInfo table;
                ApiResponse guardErr = CheckWriteTableGuard(svc, session, tableId, out table);
                if (guardErr != null)
                    return guardErr;

                ServiceOpResult op = svc.ReduceLineQty(billId, tableId, lineId, by, true, null, reducePassword);
                return HandleMutationResult(svc, session, table, tableId, op, reducePassword != null);
            });
        }

        private void HandleLineSetQty(RemoteSession session, string reqId, HttpListenerRequest req, HttpListenerResponse res)
        {
            JObject body = ReadJsonBody(req);
            string clientIp = GetClientIp(req);
            ExecuteIdempotentWrite(session, reqId, res, delegate
            {
                string billId = ReadStr(body, "billId");
                string tableId = ReadStr(body, "tableId");
                string lineId = ReadStr(body, "lineId");
                decimal qty = ReadDec(body, "qty", 0m);
                string reducePassword = ReadNullableRawStr(body, "reducePassword");

                var svc = CreateTableService(session, clientIp);
                ServiceTableInfo table;
                ApiResponse guardErr = CheckWriteTableGuard(svc, session, tableId, out table);
                if (guardErr != null)
                    return guardErr;

                ServiceOpResult op = svc.SetLineQty(billId, tableId, lineId, qty, null, reducePassword);
                return HandleMutationResult(svc, session, table, tableId, op, reducePassword != null);
            });
        }

        private void HandleLineDelete(RemoteSession session, string reqId, HttpListenerRequest req, HttpListenerResponse res)
        {
            JObject body = ReadJsonBody(req);
            string clientIp = GetClientIp(req);
            ExecuteIdempotentWrite(session, reqId, res, delegate
            {
                string billId = ReadStr(body, "billId");
                string tableId = ReadStr(body, "tableId");
                string lineId = ReadStr(body, "lineId");
                string reason = ReadStr(body, "reason");
                string reducePassword = ReadNullableRawStr(body, "reducePassword");

                var svc = CreateTableService(session, clientIp);
                ServiceTableInfo table;
                ApiResponse guardErr = CheckWriteTableGuard(svc, session, tableId, out table);
                if (guardErr != null)
                    return guardErr;

                ServiceOpResult op = svc.DeleteLine(billId, tableId, lineId, reason, null, reducePassword);
                return HandleMutationResult(svc, session, table, tableId, op, reducePassword != null);
            });
        }

        private void HandleLineNote(RemoteSession session, string reqId, HttpListenerRequest req, HttpListenerResponse res)
        {
            JObject body = ReadJsonBody(req);
            string clientIp = GetClientIp(req);
            ExecuteIdempotentWrite(session, reqId, res, delegate
            {
                string billId = ReadStr(body, "billId");
                string tableId = ReadStr(body, "tableId");
                string lineId = ReadStr(body, "lineId");
                string note = ReadStr(body, "note");

                var svc = CreateTableService(session, clientIp);
                ServiceTableInfo table;
                ApiResponse guardErr = CheckWriteTableGuard(svc, session, tableId, out table);
                if (guardErr != null)
                    return guardErr;

                ServiceOpResult op = svc.ChangeLineNote(billId, tableId, lineId, note);
                return HandleMutationResult(svc, session, table, tableId, op, false);
            });
        }

        private ApiResponse HandleMutationResult(
            TableService svc,
            RemoteSession session,
            ServiceTableInfo table,
            string tableId,
            ServiceOpResult op,
            bool hadPassword)
        {
            if (op == null)
                return ApiResponse.Fail("Thao tác không thành công.");

            if (op.Ok)
            {
                NotifyTableChanged(tableId);
                return ApiResponse.Success(BuildBillPayload(svc, table, op.Bill, op.PromotionWarning));
            }

            if (op.NeedsReLogin)
                return ApiResponse.Fail(FormatNoPermission(op.RequiredFunctionId), 403);

            if (string.Equals(op.ErrorMessage, ServiceOrderConstants.BillAlreadyPaid, StringComparison.Ordinal))
            {
                ClearHeldIfMatches(session, tableId);
                return ApiResponse.Fail(op.ErrorMessage, 200, new { billClosed = true });
            }

            if (string.Equals(op.ErrorMessage, ServiceOrderConstants.WrongReducePassword, StringComparison.Ordinal))
            {
                return ApiResponse.Fail(
                    op.ErrorMessage,
                    200,
                    new { needsReducePassword = true, wrongPassword = hadPassword });
            }

            if (string.Equals(op.ErrorMessage, ServiceOrderConstants.DeleteReasonRequired, StringComparison.Ordinal))
                return ApiResponse.Fail(op.ErrorMessage, 200, new { needsReason = true });

            return ApiResponse.Fail(op.ErrorMessage ?? "Thao tác không thành công.");
        }

        private static ServiceMenuItem FindMenuItemById(TableService svc, string productId)
        {
            if (string.IsNullOrEmpty(productId))
                return null;
            List<ServiceMenuItem> items = svc.LoadMenuItems();
            for (int i = 0; i < items.Count; i++)
            {
                if (string.Equals(items[i].Id, productId, StringComparison.Ordinal))
                    return items[i];
            }
            return null;
        }
    }
}
