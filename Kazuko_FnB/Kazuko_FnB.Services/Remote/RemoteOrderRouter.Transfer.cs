using System;
using System.Net;
using Kazuko_FnB.Domain;
using Newtonsoft.Json.Linq;

namespace Kazuko_FnB.Services.Remote
{
    /// <summary>
    /// Các lệnh chuyển bàn, gộp bàn, chuyển món và lấy câu xác nhận chuẩn desktop (đợt 2b):
    /// GET /api/transfer/confirm, POST /api/table/move, POST /api/table/merge, POST /api/line/transfer.
    /// Mọi lệnh ghi đi qua ExecuteIdempotentWrite, kiểm khóa bàn nguồn, kiểm quyền khu vực cả hai bàn,
    /// luôn đối chiếu billId nguồn với ActiveBillId thật của bàn nguồn và không dùng overrideSession.
    /// </summary>
    internal sealed partial class RemoteOrderRouter
    {
        private void HandleTransferConfirm(RemoteSession session, HttpListenerRequest req, HttpListenerResponse res)
        {
            string kind = (req.QueryString["kind"] ?? "").Trim().ToLowerInvariant();
            string tableId = (req.QueryString["tableId"] ?? "").Trim();
            string targetTableId = (req.QueryString["targetTableId"] ?? "").Trim();

            if (kind != "move" && kind != "merge")
            {
                WriteJson(res, 400, false, null, "Loại thao tác chuyển/gộp bàn không hợp lệ.");
                return;
            }
            if (tableId.Length == 0)
            {
                WriteJson(res, 400, false, null, ServiceOrderConstants.SelectTableFirst);
                return;
            }
            if (targetTableId.Length == 0 || string.Equals(tableId, targetTableId, StringComparison.Ordinal))
            {
                WriteJson(res, 200, false, null, ServiceTransferConstants.ChooseDifferentTable);
                return;
            }

            var svc = CreateTableService(session, GetClientIp(req));
            ServiceTableInfo srcTable;
            bool srcForbidden;
            if (!TryLoadAllowedTable(svc, tableId, out srcTable, out srcForbidden))
            {
                WriteJson(res, srcForbidden ? 403 : 200, false, null,
                    srcForbidden ? "Tài khoản của bạn không có quyền truy cập khu vực này." : "Bàn không còn tồn tại.");
                return;
            }

            ServiceTableInfo dstTable;
            bool dstForbidden;
            if (!TryLoadAllowedTable(svc, targetTableId, out dstTable, out dstForbidden))
            {
                WriteJson(res, dstForbidden ? 403 : 200, false, null,
                    dstForbidden ? "Tài khoản của bạn không có quyền truy cập khu vực này." : "Bàn không còn tồn tại.");
                return;
            }

            string confirmText = kind == "move"
                ? ServiceTransferConstants.MoveTableConfirm(srcTable.NameWithArea, dstTable.NameWithArea)
                : ServiceTransferConstants.MergeTableConfirm(srcTable.NameWithArea, dstTable.NameWithArea);

            WriteJson(res, 200, true, new
            {
                kind = kind,
                confirmMessage = confirmText,
                sourceTableName = srcTable.Name ?? "",
                targetTableName = dstTable.Name ?? ""
            }, "");
        }

        private void HandleTableMove(RemoteSession session, string reqId, HttpListenerRequest req, HttpListenerResponse res)
        {
            JObject body = ReadJsonBody(req);
            string clientIp = GetClientIp(req);
            ExecuteIdempotentWrite(session, reqId, res, delegate
            {
                string billId = ReadStr(body, "billId");
                string tableId = ReadStr(body, "tableId");
                string targetTableId = ReadStr(body, "targetTableId");

                var svc = CreateTableService(session, clientIp);
                ServiceTableInfo srcTable;
                ApiResponse guardErr = CheckWriteTableGuard(svc, session, tableId, out srcTable);
                if (guardErr != null)
                    return guardErr;

                ServiceOrderHeader srcBill;
                ApiResponse billErr = ValidateSourceBillForTransfer(svc, session, srcTable, billId, out srcBill);
                if (billErr != null)
                    return billErr;

                if (!svc.CanMoveTable())
                    return ApiResponse.Fail(FormatNoPermission(ServiceOrderConstants.FuncChuyenBan), 403);

                ServiceTableInfo dstTable;
                ApiResponse targetErr = ValidateTargetTableForTransfer(svc, tableId, targetTableId, false, out dstTable);
                if (targetErr != null)
                    return targetErr;

                TableTransferResult op = svc.MoveTable(new MoveTableRequest
                {
                    SourceBillId = srcBill.Id,
                    SourceTableId = tableId,
                    TargetTableId = targetTableId
                }, null);

                if (op == null || !op.Ok)
                    return HandleTransferError(svc, session, tableId, op, false);

                return CompleteTableSwitch(svc, session, tableId, targetTableId, dstTable, op);
            });
        }

        private void HandleTableMerge(RemoteSession session, string reqId, HttpListenerRequest req, HttpListenerResponse res)
        {
            JObject body = ReadJsonBody(req);
            string clientIp = GetClientIp(req);
            ExecuteIdempotentWrite(session, reqId, res, delegate
            {
                string billId = ReadStr(body, "billId");
                string tableId = ReadStr(body, "tableId");
                string targetTableId = ReadStr(body, "targetTableId");

                var svc = CreateTableService(session, clientIp);
                ServiceTableInfo srcTable;
                ApiResponse guardErr = CheckWriteTableGuard(svc, session, tableId, out srcTable);
                if (guardErr != null)
                    return guardErr;

                ServiceOrderHeader srcBill;
                ApiResponse billErr = ValidateSourceBillForTransfer(svc, session, srcTable, billId, out srcBill);
                if (billErr != null)
                    return billErr;

                if (!svc.CanMergeTable())
                    return ApiResponse.Fail(FormatNoPermission(ServiceOrderConstants.FuncGopBan), 403);

                ServiceTableInfo dstTable;
                ApiResponse targetErr = ValidateTargetTableForTransfer(svc, tableId, targetTableId, true, out dstTable, false);
                if (targetErr != null)
                    return targetErr;

                TableTransferResult op = svc.MergeTable(new MergeTableRequest
                {
                    SourceBillId = srcBill.Id,
                    SourceTableId = tableId,
                    TargetTableId = targetTableId
                }, null);

                if (op == null || !op.Ok)
                    return HandleTransferError(svc, session, tableId, op, false);

                return CompleteTableSwitch(svc, session, tableId, targetTableId, dstTable, op);
            });
        }

        private void HandleLineTransfer(RemoteSession session, string reqId, HttpListenerRequest req, HttpListenerResponse res)
        {
            JObject body = ReadJsonBody(req);
            string clientIp = GetClientIp(req);
            ExecuteIdempotentWrite(session, reqId, res, delegate
            {
                string billId = ReadStr(body, "billId");
                string tableId = ReadStr(body, "tableId");
                string lineId = ReadStr(body, "lineId");
                string targetTableId = ReadStr(body, "targetTableId");
                decimal? qty = ReadNullableDec(body, "qty");
                string reducePassword = ReadNullableRawStr(body, "reducePassword");

                var svc = CreateTableService(session, clientIp);
                ServiceTableInfo srcTable;
                ApiResponse guardErr = CheckWriteTableGuard(svc, session, tableId, out srcTable);
                if (guardErr != null)
                    return guardErr;

                ServiceOrderHeader srcBill;
                ApiResponse billErr = ValidateSourceBillForTransfer(svc, session, srcTable, billId, out srcBill);
                if (billErr != null)
                    return billErr;

                if (!svc.CanTransferItem())
                    return ApiResponse.Fail(FormatNoPermission(ServiceOrderConstants.FuncChuyenMatHang), 403);

                if (lineId.Length == 0)
                    return ApiResponse.Fail(ServiceTransferConstants.TransferItemSelectLine);

                ServiceOrderLine line = srcBill.Lines.Find(l => string.Equals(l.Id, lineId, StringComparison.Ordinal));
                if (line == null || line.IsMaterialExport)
                    return ApiResponse.Fail(ServiceTransferConstants.TransferItemSelectLine);
                if (line.IsComboChild)
                    return ApiResponse.Fail(ServiceTransferConstants.TransferItemChildNotAllowed);
                if (line.IsPromoGift)
                    return ApiResponse.Fail("Không thể chuyển dòng hàng tặng khuyến mại.");

                ServiceTableInfo dstTable;
                ApiResponse targetErr = ValidateTargetTableForTransfer(svc, tableId, targetTableId, true, out dstTable, true);
                if (targetErr != null)
                    return targetErr;

                if (qty.HasValue && (qty.Value <= 0m || qty.Value > line.Quantity))
                    return ApiResponse.Fail(ServiceTransferConstants.TransferItemInvalidQty);

                TableTransferResult op = svc.TransferItem(new TransferItemRequest
                {
                    SourceBillId = srcBill.Id,
                    SourceTableId = tableId,
                    TargetTableId = targetTableId,
                    LineId = lineId,
                    TransferQty = qty,
                    ReducePassword = reducePassword
                }, null);

                if (op == null || !op.Ok)
                    return HandleTransferError(svc, session, tableId, op, reducePassword != null);

                NotifyTableChanged(tableId);
                NotifyTableChanged(targetTableId);

                ServiceTableInfo freshSrc = TryReloadAllowedTable(svc, tableId) ?? srcTable;
                ServiceOrderHeader outSrcBill = op.SourceBill ?? svc.LoadBill(srcBill.Id);
                if (outSrcBill == null)
                    return ApiResponse.Fail("Không tải được hóa đơn sau khi chuyển món.");

                return ApiResponse.Success(BuildBillPayload(svc, freshSrc, outSrcBill, ""));
            });
        }

        private static bool IsTableOccupied(ServiceTableInfo table)
        {
            if (table == null)
                return false;
            return !string.IsNullOrEmpty(table.ActiveBillId)
                || table.Status == TableStatus.InUse
                || table.Status == TableStatus.TempPrinted;
        }

        private ApiResponse ValidateSourceBillForTransfer(
            TableService svc,
            RemoteSession session,
            ServiceTableInfo srcTable,
            string clientBillId,
            out ServiceOrderHeader srcBill)
        {
            srcBill = null;
            if (string.IsNullOrEmpty(clientBillId)
                || string.IsNullOrEmpty(srcTable.ActiveBillId)
                || !string.Equals(srcTable.ActiveBillId, clientBillId, StringComparison.Ordinal))
            {
                ClearHeldIfMatches(session, srcTable.Id);
                return ApiResponse.Fail(ServiceTransferConstants.TableAlreadyPaidBlocked, 200, new { billClosed = true });
            }

            srcBill = svc.LoadBill(srcTable.ActiveBillId);
            if (srcBill == null || srcBill.PaidFlag != 0)
            {
                ClearHeldIfMatches(session, srcTable.Id);
                return ApiResponse.Fail(ServiceTransferConstants.TableAlreadyPaidBlocked, 200, new { billClosed = true });
            }

            if (srcBill.TempPrintCount > 0 && !SystemConfig.ChoPhepThayDoiHoaDonSauKhiInTamTinh)
                return ApiResponse.Fail(ServiceTransferConstants.TableTempPrintedBlocked);

            return null;
        }

        private ApiResponse ValidateTargetTableForTransfer(
            TableService svc,
            string sourceTableId,
            string targetTableId,
            bool requireOccupied,
            out ServiceTableInfo dstTable,
            bool isItemTransfer = false)
        {
            dstTable = null;
            if (string.IsNullOrEmpty(targetTableId) || string.Equals(sourceTableId, targetTableId, StringComparison.Ordinal))
                return ApiResponse.Fail(ServiceTransferConstants.ChooseDifferentTable);

            bool dstForbidden;
            if (!TryLoadAllowedTable(svc, targetTableId, out dstTable, out dstForbidden))
            {
                return dstForbidden
                    ? ApiResponse.Fail("Tài khoản của bạn không có quyền truy cập khu vực này.", 403)
                    : ApiResponse.Fail("Bàn không còn tồn tại.");
            }

            bool occupied = IsTableOccupied(dstTable);
            if (!requireOccupied && occupied)
                return ApiResponse.Fail(ServiceTransferConstants.DestTableInUseForMove);
            if (requireOccupied && !occupied)
            {
                return ApiResponse.Fail(isItemTransfer
                    ? ServiceTransferConstants.DestTableEmptyForItemTransfer
                    : ServiceTransferConstants.DestTableEmptyForMerge);
            }

            return null;
        }

        private ApiResponse CompleteTableSwitch(
            TableService svc,
            RemoteSession session,
            string sourceTableId,
            string targetTableId,
            ServiceTableInfo fallbackTargetTable,
            TableTransferResult op)
        {
            svc.UnlockTable(sourceTableId);
            svc.RenewLock(targetTableId);

            ServiceTableInfo freshTarget = TryReloadAllowedTable(svc, targetTableId) ?? fallbackTargetTable;
            ServiceOrderHeader targetBill = op.TargetBill ?? svc.LoadBill(op.TargetBillId);
            string targetName = (targetBill != null && !string.IsNullOrEmpty(targetBill.TableName))
                ? targetBill.TableName
                : (freshTarget != null ? (freshTarget.Name ?? "") : "");

            _sessions.SetHeldTable(session, targetTableId, targetName);
            NotifyTableChanged(sourceTableId);
            NotifyTableChanged(targetTableId);

            if (targetBill == null)
                return ApiResponse.Fail("Không tải được hóa đơn sau khi chuyển bàn.");

            return ApiResponse.Success(BuildBillPayload(svc, freshTarget, targetBill, ""));
        }

        private ServiceTableInfo TryReloadAllowedTable(TableService svc, string tableId)
        {
            ServiceTableInfo table;
            bool forbidden;
            return TryLoadAllowedTable(svc, tableId, out table, out forbidden) && !forbidden ? table : null;
        }

        private ApiResponse HandleTransferError(
            TableService svc,
            RemoteSession session,
            string sourceTableId,
            TableTransferResult op,
            bool hadPassword)
        {
            if (op == null)
                return ApiResponse.Fail("Thao tác không thành công.");

            if (op.NeedsReLogin)
                return ApiResponse.Fail(FormatNoPermission(op.RequiredFunctionId), 403);

            if (string.Equals(op.ErrorMessage, ServiceOrderConstants.WrongReducePassword, StringComparison.Ordinal))
            {
                return ApiResponse.Fail(
                    op.ErrorMessage,
                    200,
                    new { needsReducePassword = true, wrongPassword = hadPassword });
            }

            if (string.Equals(op.ErrorMessage, ServiceTransferConstants.TableAlreadyPaidBlocked, StringComparison.Ordinal)
                || string.Equals(op.ErrorMessage, ServiceOrderConstants.BillAlreadyPaid, StringComparison.Ordinal))
            {
                // Phân biệt bill nguồn đã thanh toán với trường hợp bàn đích vừa thanh toán khi gộp/chuyển món.
                ServiceTableInfo srcCheck = TryReloadAllowedTable(svc, sourceTableId);
                bool srcStillOpen = srcCheck != null && !string.IsNullOrEmpty(srcCheck.ActiveBillId);
                if (!srcStillOpen)
                {
                    ClearHeldIfMatches(session, sourceTableId);
                    return ApiResponse.Fail(op.ErrorMessage, 200, new { billClosed = true });
                }
            }

            return ApiResponse.Fail(op.ErrorMessage ?? "Thao tác không thành công.");
        }
    }
}
