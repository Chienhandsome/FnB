using System;
using System.Collections.Generic;
using System.Net;
using Kazuko_FnB.Domain;
using Newtonsoft.Json.Linq;

namespace Kazuko_FnB.Services.Remote
{
    /// <summary>
    /// Định tuyến các lệnh đợt 2a và xử lý bàn/bill/khách/gửi bếp:
    /// select, open, renew, leave, get bill, update guests, send kitchen.
    /// </summary>
    internal sealed partial class RemoteOrderRouter
    {
        private bool TryHandleOrderApi(
            string method,
            string path,
            RemoteSession session,
            string reqId,
            HttpListenerRequest req,
            HttpListenerResponse res)
        {
            if (method == "GET")
            {
                if (path == "/api/menu") { HandleGetMenu(session, req, res); return true; }
                if (path == "/api/img") { HandleGetImage(session, req, res); return true; }
                if (path == "/api/notes") { HandleGetNotes(res); return true; }
                if (path == "/api/bill") { HandleGetBill(session, req, res); return true; }
                if (path == "/api/transfer/confirm") { HandleTransferConfirm(session, req, res); return true; }
                if (path == "/api/pay/prepare") { HandlePayPrepare(session, req, res); return true; }
                if (path == "/api/pay/vietqr") { HandlePayVietQr(session, req, res); return true; }
                if (path == "/api/pay/vietqr.png") { HandlePayVietQrPng(session, req, res); return true; }
                return false;
            }

            if (method == "POST")
            {
                if (path == "/api/table/select") { HandleTableSelect(session, reqId, req, res); return true; }
                if (path == "/api/table/open") { HandleTableOpen(session, reqId, req, res); return true; }
                if (path == "/api/table/renew") { HandleTableRenew(session, reqId, req, res); return true; }
                if (path == "/api/table/leave") { HandleTableLeave(session, reqId, req, res); return true; }
                if (path == "/api/bill/guests") { HandleBillGuests(session, reqId, req, res); return true; }
                if (path == "/api/kitchen/send") { HandleKitchenSend(session, reqId, req, res); return true; }
                if (path == "/api/line/add") { HandleLineAdd(session, reqId, req, res); return true; }
                if (path == "/api/line/inc") { HandleLineInc(session, reqId, req, res); return true; }
                if (path == "/api/line/reduce") { HandleLineReduce(session, reqId, req, res); return true; }
                if (path == "/api/line/setqty") { HandleLineSetQty(session, reqId, req, res); return true; }
                if (path == "/api/line/delete") { HandleLineDelete(session, reqId, req, res); return true; }
                if (path == "/api/line/note") { HandleLineNote(session, reqId, req, res); return true; }
                if (path == "/api/table/move") { HandleTableMove(session, reqId, req, res); return true; }
                if (path == "/api/table/merge") { HandleTableMerge(session, reqId, req, res); return true; }
                if (path == "/api/line/transfer") { HandleLineTransfer(session, reqId, req, res); return true; }
                if (path == "/api/pay/execute") { HandlePayExecute(session, reqId, req, res); return true; }
            }

            return false;
        }

        private void HandleGetBill(RemoteSession session, HttpListenerRequest req, HttpListenerResponse res)
        {
            string tableId = (req.QueryString["tableId"] ?? "").Trim();
            if (tableId.Length == 0)
            {
                WriteJson(res, 400, false, null, ServiceOrderConstants.SelectTableFirst);
                return;
            }

            var svc = CreateTableService(session, GetClientIp(req));
            ServiceTableInfo table;
            bool forbidden;
            if (!TryLoadAllowedTable(svc, tableId, out table, out forbidden))
            {
                if (forbidden)
                    WriteJson(res, 403, false, null, "Tài khoản của bạn không có quyền truy cập khu vực này.");
                else
                    WriteJson(res, 200, false, null, "Bàn không còn tồn tại.");
                return;
            }

            if (string.IsNullOrEmpty(table.ActiveBillId))
            {
                WriteJson(res, 200, true, BuildEmptyTablePayload(svc, table), "");
                return;
            }

            ServiceOrderHeader bill = svc.LoadBill(table.ActiveBillId);
            if (bill == null || bill.PaidFlag != 0)
            {
                WriteJson(res, 200, true, BuildEmptyTablePayload(svc, table), "");
                return;
            }

            WriteJson(res, 200, true, BuildBillPayload(svc, table, bill, ""), "");
        }

        private void HandleTableSelect(RemoteSession session, string reqId, HttpListenerRequest req, HttpListenerResponse res)
        {
            JObject body = ReadJsonBody(req);
            string clientIp = GetClientIp(req);
            ExecuteIdempotentWrite(session, reqId, res, delegate
            {
                string tableId = ReadStr(body, "tableId");
                if (tableId.Length == 0)
                    return ApiResponse.Fail(ServiceOrderConstants.SelectTableFirst, 400);

                var svc = CreateTableService(session, clientIp);
                ServiceTableInfo table;
                bool forbidden;
                if (!TryLoadAllowedTable(svc, tableId, out table, out forbidden))
                {
                    return forbidden
                        ? ApiResponse.Fail("Tài khoản của bạn không có quyền truy cập khu vực này.", 403)
                        : ApiResponse.Fail("Bàn không còn tồn tại.");
                }

                string prevTableId = _sessions.GetHeldTableId(session);
                ServiceOpResult op = svc.SelectTable(tableId, prevTableId);
                // Bàn mới đang của máy khác thì điện thoại về sơ đồ, nên vẫn nhả bàn cũ.
                if (!op.Ok && !string.IsNullOrEmpty(prevTableId) && !string.Equals(prevTableId, tableId, StringComparison.Ordinal))
                    svc.UnlockTable(prevTableId);

                if (!string.IsNullOrEmpty(prevTableId) && !string.Equals(prevTableId, tableId, StringComparison.Ordinal))
                {
                    _sessions.SetHeldTable(session, "", "");
                    NotifyTableChanged(prevTableId);
                }

                if (!op.Ok)
                    return ApiResponse.Fail(op.ErrorMessage);

                if (op.Bill != null)
                {
                    _sessions.SetHeldTable(session, tableId, !string.IsNullOrEmpty(op.Bill.TableName) ? op.Bill.TableName : table.Name);
                    NotifyTableChanged(tableId);
                    return ApiResponse.Success(BuildBillPayload(svc, table, op.Bill, op.PromotionWarning));
                }

                _sessions.SetHeldTable(session, "", "");
                return ApiResponse.Success(BuildEmptyTablePayload(svc, table));
            });
        }

        private void HandleTableOpen(RemoteSession session, string reqId, HttpListenerRequest req, HttpListenerResponse res)
        {
            JObject body = ReadJsonBody(req);
            string clientIp = GetClientIp(req);
            ExecuteIdempotentWrite(session, reqId, res, delegate
            {
                string tableId = ReadStr(body, "tableId");
                bool confirmRepair = ReadBool(body, "confirmRepair");
                if (tableId.Length == 0)
                    return ApiResponse.Fail(ServiceOrderConstants.SelectTableFirst, 400);

                var svc = CreateTableService(session, clientIp);
                ServiceTableInfo table;
                bool forbidden;
                if (!TryLoadAllowedTable(svc, tableId, out table, out forbidden))
                {
                    return forbidden
                        ? ApiResponse.Fail("Tài khoản của bạn không có quyền truy cập khu vực này.", 403)
                        : ApiResponse.Fail("Bàn không còn tồn tại.");
                }

                string prevTableId = _sessions.GetHeldTableId(session);
                if (!string.IsNullOrEmpty(prevTableId) && !string.Equals(prevTableId, tableId, StringComparison.Ordinal))
                {
                    svc.UnlockTable(prevTableId);
                    _sessions.SetHeldTable(session, "", "");
                    NotifyTableChanged(prevTableId);
                }

                ServiceOpResult op = svc.OpenTable(tableId, confirmRepair);
                if (op.NeedsConfirmation)
                    return ApiResponse.Fail(op.ErrorMessage, 200, new { needsConfirm = true });
                if (!op.Ok)
                    return ApiResponse.Fail(op.ErrorMessage);

                string tableName = (op.Bill != null && !string.IsNullOrEmpty(op.Bill.TableName)) ? op.Bill.TableName : table.Name;
                _sessions.SetHeldTable(session, tableId, tableName);
                NotifyTableChanged(tableId);
                return ApiResponse.Success(BuildBillPayload(svc, table, op.Bill, op.PromotionWarning));
            });
        }

        private void HandleTableRenew(RemoteSession session, string reqId, HttpListenerRequest req, HttpListenerResponse res)
        {
            JObject body = ReadJsonBody(req);
            string clientIp = GetClientIp(req);
            ExecuteIdempotentWrite(session, reqId, res, delegate
            {
                string tableId = ReadStr(body, "tableId");
                if (tableId.Length == 0)
                    tableId = _sessions.GetHeldTableId(session);
                if (tableId.Length == 0)
                    return ApiResponse.Success(new { renewed = false });

                var svc = CreateTableService(session, clientIp);
                ServiceTableInfo table;
                bool forbidden;
                if (!TryLoadAllowedTable(svc, tableId, out table, out forbidden))
                {
                    _sessions.SetHeldTable(session, "", "");
                    return forbidden
                        ? ApiResponse.Fail("Tài khoản của bạn không có quyền truy cập khu vực này.", 403)
                        : ApiResponse.Fail("Bàn không còn tồn tại.", 200, new { billClosed = true });
                }

                if (string.IsNullOrEmpty(table.ActiveBillId))
                {
                    _sessions.SetHeldTable(session, "", "");
                    return ApiResponse.Fail(ServiceOrderConstants.BillAlreadyPaid, 200, new { billClosed = true });
                }
                string lostMessage = null;
                svc.TableHoldLost += delegate (object sender, TableHoldLostEventArgs lost) { lostMessage = lost.Message; };
                if (!svc.RenewLock(tableId))
                {
                    _sessions.SetHeldTable(session, "", "");
                    return ApiResponse.Fail(lostMessage, 200, new { lockedByOther = true });
                }
                _sessions.SetHeldTable(session, tableId, table.Name);
                return ApiResponse.Success(new { renewed = true });
            });
        }

        private void HandleTableLeave(RemoteSession session, string reqId, HttpListenerRequest req, HttpListenerResponse res)
        {
            JObject body = ReadJsonBody(req);
            string clientIp = GetClientIp(req);
            ExecuteIdempotentWrite(session, reqId, res, delegate
            {
                string tableId = ReadStr(body, "tableId");
                string prevTableId = _sessions.GetHeldTableId(session);
                var svc = CreateTableService(session, clientIp);

                if (tableId.Length > 0)
                    svc.UnlockTable(tableId);
                if (!string.IsNullOrEmpty(prevTableId) && !string.Equals(prevTableId, tableId, StringComparison.Ordinal))
                    svc.UnlockTable(prevTableId);

                _sessions.SetHeldTable(session, "", "");
                if (tableId.Length > 0)
                    NotifyTableChanged(tableId);
                if (!string.IsNullOrEmpty(prevTableId) && !string.Equals(prevTableId, tableId, StringComparison.Ordinal))
                    NotifyTableChanged(prevTableId);

                return ApiResponse.Success(new { left = true });
            });
        }

        private void HandleBillGuests(RemoteSession session, string reqId, HttpListenerRequest req, HttpListenerResponse res)
        {
            JObject body = ReadJsonBody(req);
            string clientIp = GetClientIp(req);
            ExecuteIdempotentWrite(session, reqId, res, delegate
            {
                string billId = ReadStr(body, "billId");
                string tableId = ReadStr(body, "tableId");
                int guests = ReadInt(body, "guests", 1);
                if (guests < 1) guests = 1;
                if (guests > 999) guests = 999;

                var svc = CreateTableService(session, clientIp);
                ServiceTableInfo table;
                ApiResponse guardErr = CheckWriteTableGuard(svc, session, tableId, out table);
                if (guardErr != null)
                    return guardErr;

                ServiceOrderHeader existing = svc.LoadBill(billId);
                if (existing == null || existing.PaidFlag != 0)
                {
                    ClearHeldIfMatches(session, tableId);
                    return ApiResponse.Fail(ServiceOrderConstants.BillAlreadyPaid, 200, new { billClosed = true });
                }

                ServiceOpResult op = svc.UpdateBillMeta(billId, tableId, existing.CustomerId, guests, existing.Note ?? "");
                return HandleMutationResult(svc, session, table, tableId, op, false);
            });
        }

        private void HandleKitchenSend(RemoteSession session, string reqId, HttpListenerRequest req, HttpListenerResponse res)
        {
            JObject body = ReadJsonBody(req);
            string clientIp = GetClientIp(req);
            ExecuteIdempotentWrite(session, reqId, res, delegate
            {
                string billId = ReadStr(body, "billId");
                string tableId = ReadStr(body, "tableId");

                var svc = CreateTableService(session, clientIp);
                ServiceTableInfo table;
                ApiResponse guardErr = CheckWriteTableGuard(svc, session, tableId, out table);
                if (guardErr != null)
                    return guardErr;

                // Chỉ in bill đang mở của đúng bàn này (không tin billId client gửi lên).
                if (string.IsNullOrEmpty(billId) || !string.Equals(table.ActiveBillId, billId, StringComparison.Ordinal))
                {
                    ClearHeldIfMatches(session, tableId);
                    return ApiResponse.Fail(ServiceOrderConstants.BillAlreadyPaid, 200, new { billClosed = true });
                }

                if (_kitchenPrintHandler == null)
                    return ApiResponse.Fail("Máy quầy chưa sẵn sàng in.");

                RemoteKitchenResult kRes = _kitchenPrintHandler(session.User, billId, tableId, FormatRemoteDevice(session.ClientIp));
                if (kRes == null)
                    return ApiResponse.Fail("Máy quầy chưa sẵn sàng in.");

                if (kRes.Ok || kRes.PrintedBatchCount > 0)
                    NotifyTableChanged(tableId);

                if (string.Equals(kRes.Message, ServicePrintConstants.KitchenBillAlreadyPaid, StringComparison.Ordinal))
                {
                    ClearHeldIfMatches(session, tableId);
                    return ApiResponse.Fail(kRes.Message, 200, new { billClosed = true });
                }

                ServiceOrderHeader freshBill = svc.LoadBill(billId);
                object payload = (freshBill != null && freshBill.PaidFlag == 0)
                    ? BuildBillPayload(svc, table, freshBill, "")
                    : null;

                return new ApiResponse
                {
                    StatusCode = 200,
                    Ok = kRes.Ok,
                    Data = new
                    {
                        billPayload = payload,
                        printedBatchCount = kRes.PrintedBatchCount,
                        skippedItemCount = kRes.SkippedItemCount
                    },
                    Message = kRes.Message ?? ""
                };
            });
        }

        // ------------------------------------------------------------------ Kiểm quyền khu vực, khóa bàn & dựng DTO bill

        private bool TryLoadAllowedTable(TableService svc, string tableId, out ServiceTableInfo table, out bool forbidden)
        {
            table = null;
            forbidden = false;
            if (string.IsNullOrEmpty(tableId))
                return false;

            List<ServiceTableInfo> tables = svc.LoadTables(null);
            for (int i = 0; i < tables.Count; i++)
            {
                if (string.Equals(tables[i].Id, tableId, StringComparison.Ordinal))
                {
                    table = tables[i];
                    break;
                }
            }
            if (table == null)
                return false;

            List<ServiceAreaInfo> allowedAreas = svc.LoadAreas();
            for (int i = 0; i < allowedAreas.Count; i++)
            {
                if (string.Equals(allowedAreas[i].Id, table.AreaId, StringComparison.Ordinal))
                    return true;
            }
            table = null;
            forbidden = true;
            return false;
        }

        private ApiResponse CheckWriteTableGuard(TableService svc, RemoteSession session, string tableId, out ServiceTableInfo table)
        {
            table = null;
            if (string.IsNullOrEmpty(tableId))
                return ApiResponse.Fail(ServiceOrderConstants.SelectTableFirst, 400);

            bool forbidden;
            if (!TryLoadAllowedTable(svc, tableId, out table, out forbidden))
            {
                return forbidden
                    ? ApiResponse.Fail("Tài khoản của bạn không có quyền truy cập khu vực này.", 403)
                    : ApiResponse.Fail("Bàn không còn tồn tại.");
            }

            if (SystemConfig.HeThongChayNhieuMayTram && table.IsLockedByOther)
            {
                ClearHeldIfMatches(session, tableId);
                return ApiResponse.Fail(
                    ServiceOrderConstants.TableLockedByOther(table.Name, table.LockedByAccount),
                    200,
                    new { lockedByOther = true });
            }
            return null;
        }

        private void ClearHeldIfMatches(RemoteSession session, string tableId)
        {
            if (string.Equals(_sessions.GetHeldTableId(session), tableId, StringComparison.Ordinal))
                _sessions.SetHeldTable(session, "", "");
        }
    }
}
