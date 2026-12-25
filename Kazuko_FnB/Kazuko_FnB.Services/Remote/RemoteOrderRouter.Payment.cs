using System;
using System.Collections.Generic;
using System.Globalization;
using System.Net;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Newtonsoft.Json.Linq;

namespace Kazuko_FnB.Services.Remote
{
    /// <summary>
    /// Các lệnh thanh toán đợt 3 (docs/specs/order-tu-xa/nghiep-vu.md §2, §8, §9, §10):
    /// GET /api/pay/prepare, GET /api/pay/vietqr, GET /api/pay/vietqr.png, POST /api/pay/execute.
    /// Mọi phép tính tiền, phân bổ, trả lại, quỹ, kho, điểm do TableService.PreparePayment / ExecutePayment thực hiện.
    /// </summary>
    internal sealed partial class RemoteOrderRouter
    {
        private const string CounterReasonGroup = "thuộc nhóm thanh toán chung";
        private const string CounterReasonExcessDeposit = "đặt trước dư, cần phiếu chi trả lại";
        private const string CounterReasonOrderControl = "cần nhập số order";
        private const string CounterReasonOldDate = "bill ngày cũ cần xác nhận chuyển ngày";

        private static bool HasPayPermission(TableService svc)
        {
            return svc != null && svc.CanPay() && svc.CanViewPrice();
        }

        private static string FormatCounterOnlyMessage(string reason)
        {
            return "Hóa đơn này cần thanh toán tại quầy (" + reason + ").";
        }

        private static string FormatShortfallMessage(decimal shortfall)
        {
            return "Khách trả thiếu " + NumberInput.FormatForDisplay(shortfall, 2, true) + (FeatureGate.Has(FeaturePart.CongNo) ? ". Ghi nợ chỉ làm tại quầy." : ". Khách phải trả đủ.");
        }

        private DateTime GetPaymentServerDate()
        {
            try
            {
                return new InvoiceNumberRepository(_databasePath).GetServerTimestamp().Date;
            }
            catch
            {
                return ServerClock.Today;
            }
        }

        private string CheckCounterOnlyReason(PaymentDialogContext ctx, DateTime currentDate)
        {
            if (ctx == null)
                return null;
            if (!string.IsNullOrEmpty(ctx.GroupGuid) || (ctx.Bills != null && ctx.Bills.Count > 1))
                return CounterReasonGroup;
            if (ctx.TotalDeposit > ctx.TotalBills)
                return CounterReasonExcessDeposit;
            if (SystemConfig.BatChucNangKiemSoatOrder)
                return CounterReasonOrderControl;

            if (ctx.Bills != null)
            {
                int mode = SystemConfig.CachChonNgayGiaoDich;
                for (int i = 0; i < ctx.Bills.Count; i++)
                {
                    bool warn;
                    OrderCalculator.ResolveBusinessDateForPayment(mode, ctx.Bills[i].OpenDate, currentDate, out warn);
                    if (warn)
                        return CounterReasonOldDate;
                }
            }
            return null;
        }

        private void HandlePayPrepare(RemoteSession session, HttpListenerRequest req, HttpListenerResponse res)
        {
            string tableId = (req.QueryString["tableId"] ?? "").Trim();
            if (tableId.Length == 0)
            {
                WriteJson(res, 400, false, null, ServiceOrderConstants.SelectTableFirst);
                return;
            }

            var svc = CreateTableService(session, GetClientIp(req));
            if (!HasPayPermission(svc))
            {
                WriteJson(res, 403, false, null, FormatNoPermission(ServiceOrderConstants.FuncThanhToan));
                return;
            }

            ServiceTableInfo table;
            ApiResponse guardErr = CheckWriteTableGuard(svc, session, tableId, out table);
            if (guardErr != null)
            {
                WriteJson(res, guardErr.StatusCode, false, guardErr.Data, guardErr.Message);
                return;
            }

            if (string.IsNullOrEmpty(table.ActiveBillId))
            {
                ClearHeldIfMatches(session, tableId);
                WriteJson(res, 200, false, new { billClosed = true }, ServiceOrderConstants.BillAlreadyPaid);
                return;
            }

            PaymentDialogContext ctx = svc.PreparePayment(table.ActiveBillId, tableId);
            if (ctx == null || !ctx.Ok)
            {
                string err = ctx != null ? (ctx.ErrorMessage ?? "Không thể chuẩn bị thanh toán.") : "Không thể chuẩn bị thanh toán.";
                if (string.Equals(err, ServiceOrderConstants.BillAlreadyPaid, StringComparison.Ordinal))
                {
                    ClearHeldIfMatches(session, tableId);
                    WriteJson(res, 200, false, new { billClosed = true }, err);
                    return;
                }
                WriteJson(res, 200, false, null, err);
                return;
            }

            string counterReason = CheckCounterOnlyReason(ctx, GetPaymentServerDate());
            if (counterReason != null)
            {
                WriteJson(res, 200, false, new { counterOnly = true, reason = counterReason }, FormatCounterOnlyMessage(counterReason));
                return;
            }

            decimal amountDue = Math.Max(0m, ctx.TotalBills - ctx.TotalDeposit);
            Dictionary<string, VietQrAccountConfig> qrMap = new VietQrAccountStore(_databasePath).LoadMap();

            var bankDtos = new List<object>(ctx.BankAccounts.Count);
            for (int i = 0; i < ctx.BankAccounts.Count; i++)
            {
                LookupItem acc = ctx.BankAccounts[i];
                VietQrAccountConfig qr;
                bool hasQr = qrMap.TryGetValue(acc.Id ?? "", out qr) && qr != null && qr.IsConfigured;
                bankDtos.Add(new
                {
                    id = acc.Id ?? "",
                    name = acc.Name ?? "",
                    vietQr = hasQr,
                    bin = hasQr ? qr.Bin : "",
                    accountNo = hasQr ? qr.AccountNo : ""
                });
            }

            bool requireEmployee = SystemConfig.BatBuocNhapNhanVienBanHang;
            var empDtos = new List<object>();
            if (requireEmployee && ctx.Employees != null)
            {
                for (int i = 0; i < ctx.Employees.Count; i++)
                {
                    LookupItem e = ctx.Employees[i];
                    empDtos.Add(new { id = e.Id ?? "", name = e.Name ?? "" });
                }
            }

            PaymentBillSlice primary = ctx.Bills.Count > 0 ? ctx.Bills[0] : null;
            string billName = primary != null ? (primary.BillName ?? "") : "";
            string tableName = (primary != null && !string.IsNullOrEmpty(primary.TableName)) ? primary.TableName : (table.Name ?? "");
            string customerName = ctx.InitialCustomerState != null ? (ctx.InitialCustomerState.CustomerName ?? "") : "";

            WriteJson(res, 200, true, new
            {
                billId = ctx.PrimaryBillId ?? table.ActiveBillId,
                billName = billName,
                tableId = tableId,
                tableName = tableName,
                customerName = customerName,
                totalBills = ctx.TotalBills,
                totalDeposit = ctx.TotalDeposit,
                amountDue = amountDue,
                debtAtCounter = FeatureGate.Has(FeaturePart.CongNo),
                allowTransfer = SystemConfig.CoThanhToanChuyenKhoan,
                bankAccounts = bankDtos,
                requirePrint = SystemConfig.BatBuocInKhiThanhToan,
                requireEmployee = requireEmployee,
                employees = empDtos,
                qrContent = VietQrPayload.SanitizeContent(billName)
            }, "");
        }

        private sealed class VietQrPreparedInfo
        {
            public string Payload;
            public string Bin;
            public string AccountNo;
            public string AccountName;
            public long AmountVnd;
            public string Content;
        }

        private bool TryPrepareVietQr(
            RemoteSession session,
            HttpListenerRequest req,
            out VietQrPreparedInfo info,
            out int errorStatus,
            out string errorMessage)
        {
            info = null;
            errorStatus = 400;
            errorMessage = "";

            string tableId = (req.QueryString["tableId"] ?? "").Trim();
            string accountId = (req.QueryString["accountId"] ?? "").Trim();
            string amountRaw = (req.QueryString["amount"] ?? "").Trim();

            var svc = CreateTableService(session, GetClientIp(req));
            if (!HasPayPermission(svc))
            {
                errorStatus = 403;
                errorMessage = FormatNoPermission(ServiceOrderConstants.FuncThanhToan);
                return false;
            }
            if (!SystemConfig.CoThanhToanChuyenKhoan) { errorMessage = "Hệ thống chưa bật thanh toán chuyển khoản."; return false; }
            if (tableId.Length == 0) { errorMessage = ServiceOrderConstants.SelectTableFirst; return false; }
            if (accountId.Length == 0) { errorMessage = FundText.AccountRequired; return false; }

            decimal amount;
            if (!decimal.TryParse(amountRaw, NumberStyles.Number, CultureInfo.InvariantCulture, out amount) || amount <= 0m)
            {
                errorMessage = "Số tiền chuyển khoản không hợp lệ.";
                return false;
            }

            ServiceTableInfo table;
            bool forbidden;
            if (!TryLoadAllowedTable(svc, tableId, out table, out forbidden))
            {
                errorStatus = forbidden ? 403 : 404;
                errorMessage = forbidden ? "Tài khoản của bạn không có quyền truy cập khu vực này." : "Bàn không còn tồn tại.";
                return false;
            }
            if (string.IsNullOrEmpty(table.ActiveBillId)) { errorMessage = ServiceOrderConstants.BillAlreadyPaid; return false; }

            PaymentDialogContext ctx = svc.PreparePayment(table.ActiveBillId, tableId);
            if (ctx == null || !ctx.Ok)
            {
                errorMessage = ctx != null ? (ctx.ErrorMessage ?? "Không thể đọc thông tin hóa đơn.") : "Không thể đọc thông tin hóa đơn.";
                return false;
            }

            decimal amountDue = Math.Max(0m, ctx.TotalBills - ctx.TotalDeposit);
            if (amount <= 0m || amount > amountDue)
            {
                errorMessage = "Số tiền VietQR phải lớn hơn 0 và không vượt quá số phải trả hiện tại.";
                return false;
            }

            LookupItem bankAcc = ctx.BankAccounts.Find(a => string.Equals(a.Id, accountId, StringComparison.Ordinal));
            if (bankAcc == null) { errorMessage = FundText.AccountRequired; return false; }

            VietQrAccountConfig qrCfg = new VietQrAccountStore(_databasePath).FindConfigured(accountId);
            if (qrCfg == null)
            {
                errorStatus = 404;
                errorMessage = "Tài khoản chưa được cấu hình VietQR.";
                return false;
            }

            string billName = ctx.Bills.Count > 0 ? (ctx.Bills[0].BillName ?? "") : "";
            string content = VietQrPayload.SanitizeContent(billName);
            info = new VietQrPreparedInfo
            {
                Payload = VietQrPayload.Build(qrCfg.Bin, qrCfg.AccountNo, amount, content),
                Bin = qrCfg.Bin,
                AccountNo = qrCfg.AccountNo,
                AccountName = bankAcc.Name ?? "",
                AmountVnd = VietQrPayload.RoundUpVnd(amount),
                Content = content
            };
            errorStatus = 200;
            return true;
        }

        private void HandlePayVietQr(RemoteSession session, HttpListenerRequest req, HttpListenerResponse res)
        {
            VietQrPreparedInfo info;
            int status;
            string err;
            if (!TryPrepareVietQr(session, req, out info, out status, out err))
            {
                WriteJson(res, status, false, null, err);
                return;
            }
            WriteJson(res, 200, true, new
            {
                payload = info.Payload,
                bin = info.Bin,
                accountNo = info.AccountNo,
                accountName = info.AccountName,
                amount = info.AmountVnd,
                content = info.Content
            }, "");
        }

        private void HandlePayVietQrPng(RemoteSession session, HttpListenerRequest req, HttpListenerResponse res)
        {
            VietQrPreparedInfo info;
            int status;
            string err;
            if (!TryPrepareVietQr(session, req, out info, out status, out err))
            {
                WriteJson(res, status, false, null, err);
                return;
            }
            WriteBytes(res, 200, "image/png", QrPngEncoder.RenderPng(info.Payload, 320, 4), "no-store, no-cache");
        }

        private void HandlePayExecute(RemoteSession session, string reqId, HttpListenerRequest req, HttpListenerResponse res)
        {
            JObject body = ReadJsonBody(req);
            string clientIp = GetClientIp(req);
            ExecuteIdempotentWrite(session, reqId, res, delegate
            {
                string billId = ReadStr(body, "billId");
                string tableId = ReadStr(body, "tableId");
                decimal cash = ReadDec(body, "cash", 0m);
                decimal transfer = ReadDec(body, "transfer", 0m);
                string accountId = ReadStr(body, "accountId");
                string employeeId = ReadStr(body, "employeeId");
                bool reqPrint = ReadBool(body, "print");

                var svc = CreateTableService(session, clientIp);
                if (!HasPayPermission(svc))
                    return ApiResponse.Fail(FormatNoPermission(ServiceOrderConstants.FuncThanhToan), 403);

                ServiceTableInfo table;
                ApiResponse guardErr = CheckWriteTableGuard(svc, session, tableId, out table);
                if (guardErr != null)
                    return guardErr;

                if (string.IsNullOrEmpty(billId)
                    || string.IsNullOrEmpty(table.ActiveBillId)
                    || !string.Equals(table.ActiveBillId, billId, StringComparison.Ordinal))
                {
                    ClearHeldIfMatches(session, tableId);
                    return ApiResponse.Fail(ServiceOrderConstants.BillAlreadyPaid, 200, new { billClosed = true });
                }

                PaymentDialogContext ctx = svc.PreparePayment(table.ActiveBillId, tableId);
                if (ctx == null || !ctx.Ok)
                {
                    string prepErr = ctx != null ? (ctx.ErrorMessage ?? "Không thể thanh toán hóa đơn.") : "Không thể thanh toán hóa đơn.";
                    if (string.Equals(prepErr, ServiceOrderConstants.BillAlreadyPaid, StringComparison.Ordinal))
                    {
                        ClearHeldIfMatches(session, tableId);
                        return ApiResponse.Fail(prepErr, 200, new { billClosed = true });
                    }
                    return ApiResponse.Fail(prepErr);
                }

                string counterReason = CheckCounterOnlyReason(ctx, GetPaymentServerDate());
                if (counterReason != null)
                    return ApiResponse.Fail(FormatCounterOnlyMessage(counterReason), 200, new { counterOnly = true, reason = counterReason });

                if (cash < 0m || transfer < 0m)
                    return ApiResponse.Fail(FundText.NegativeAmount);

                if (transfer > 0m)
                {
                    if (!SystemConfig.CoThanhToanChuyenKhoan)
                        return ApiResponse.Fail("Hệ thống chưa bật thanh toán chuyển khoản.");
                    bool validAcc = accountId.Length > 0 && ctx.BankAccounts.Exists(a => string.Equals(a.Id, accountId, StringComparison.Ordinal));
                    if (!validAcc)
                        return ApiResponse.Fail(FundText.AccountRequired);
                }

                decimal amountDue = Math.Max(0m, ctx.TotalBills - ctx.TotalDeposit);
                if (cash + transfer < amountDue)
                    return ApiResponse.Fail(FormatShortfallMessage(amountDue - (cash + transfer)));

                bool requireEmployee = SystemConfig.BatBuocNhapNhanVienBanHang;
                if (requireEmployee)
                {
                    bool validEmp = employeeId.Length > 0
                        && ctx.Employees != null
                        && ctx.Employees.Exists(e => string.Equals(e.Id, employeeId, StringComparison.Ordinal));
                    if (!validEmp)
                        return ApiResponse.Fail(ServicePaymentConstants.EmployeeRequired);
                }

                bool finalPrint = SystemConfig.BatBuocInKhiThanhToan || reqPrint;
                var payReq = new PaymentRequest
                {
                    PrimaryBillId = ctx.PrimaryBillId,
                    PrimaryTableId = tableId,
                    GroupGuid = ctx.GroupGuid,
                    CustomerId = ctx.InitialCustomerId,
                    EmployeeId = requireEmployee ? employeeId : null,
                    OrderNumbers = null,
                    CashTendered = cash,
                    Transfer = transfer,
                    Card = 0m,
                    AccountId = (transfer > 0m && accountId.Length > 0) ? accountId : null,
                    Voucher = 0m,
                    VoucherId = null,
                    PrepaidCard = 0m,
                    PrepaidCardId = null,
                    PointsMoney = 0m,
                    PrintAfterClose = finalPrint,
                    ConfirmDateTransfer = false,
                    ConfirmDebt = false
                };

                string kitchenWarning = SendKitchenCancelsBeforeRemotePay(svc, session, ctx, clientIp);

                // Tuyệt đối không gửi lại với ConfirmDateTransfer = true hoặc ConfirmDebt = true.
                PaymentExecutionResult result = svc.ExecutePayment(payReq, null);
                if (result == null)
                    return ApiResponse.Fail("Không thể thanh toán hóa đơn.");

                if (!result.Ok)
                {
                    if (result.NeedsReLogin)
                        return ApiResponse.Fail(FormatNoPermission(result.RequiredFunctionId ?? ServiceOrderConstants.FuncThanhToan), 403);
                    if (result.NeedsDateTransferConfirmation)
                        return ApiResponse.Fail(FormatCounterOnlyMessage(CounterReasonOldDate), 200, new { counterOnly = true, reason = CounterReasonOldDate });
                    if (result.NeedsDebtConfirmation)
                        return ApiResponse.Fail(FormatShortfallMessage(result.DebtAmount));
                    if (string.Equals(result.ErrorMessage, ServiceOrderConstants.BillAlreadyPaid, StringComparison.Ordinal))
                    {
                        ClearHeldIfMatches(session, tableId);
                        return ApiResponse.Fail(result.ErrorMessage, 200, new { billClosed = true });
                    }
                    return ApiResponse.Fail(result.ErrorMessage ?? "Không thể thanh toán hóa đơn.");
                }

                // Thanh toán thành công: nhả bàn trong phiên (service đã nhả khóa DB) và báo desktop làm tươi mọi bàn liên quan.
                _sessions.SetHeldTable(session, "", "");
                var notifyTables = new HashSet<string>(StringComparer.Ordinal);
                if (!string.IsNullOrEmpty(tableId))
                    notifyTables.Add(tableId);
                for (int i = 0; i < ctx.Bills.Count; i++)
                {
                    if (!string.IsNullOrEmpty(ctx.Bills[i].TableId))
                        notifyTables.Add(ctx.Bills[i].TableId);
                }
                foreach (string tid in notifyTables)
                    NotifyTableChanged(tid);

                string printError = "";
                if (finalPrint)
                {
                    if (_invoicePrintHandler == null)
                    {
                        printError = "Máy quầy chưa sẵn sàng in.";
                    }
                    else
                    {
                        var billIdsToPrint = (result.PaidBillIds != null && result.PaidBillIds.Count > 0)
                            ? result.PaidBillIds
                            : new List<string> { result.PrimaryBillId ?? ctx.PrimaryBillId };
                        RemoteInvoicePrintResult pRes = _invoicePrintHandler(session.User, billIdsToPrint, FormatRemoteDevice(clientIp));
                        if (pRes == null)
                            printError = "Máy quầy chưa sẵn sàng in.";
                        else if (!pRes.Ok)
                            printError = !string.IsNullOrWhiteSpace(pRes.ErrorMessage) ? pRes.ErrorMessage : "Không thể in hóa đơn.";
                    }
                }

                decimal change = Math.Max(0m, result.Allocation != null ? result.Allocation.Change : (cash + transfer - amountDue));
                string paidTableName = (ctx.Bills.Count > 0 && !string.IsNullOrEmpty(ctx.Bills[0].TableName))
                    ? ctx.Bills[0].TableName
                    : (table.Name ?? "");
                string message = printError.Length > 0
                    ? ("Đã thanh toán nhưng in hóa đơn lỗi: " + printError)
                    : ("Đã thanh toán bàn " + paidTableName);
                if (kitchenWarning.Length > 0)
                    message += " — chưa báo hủy được cho bếp: " + kitchenWarning;

                return ApiResponse.Success(new
                {
                    paidBillNames = result.PaidBillNames ?? "",
                    tableName = paidTableName,
                    change = change,
                    printError = printError,
                    kitchenWarning = kitchenWarning,
                    upgradedGroupName = result.UpgradedGroupName ?? "",
                    customerName = result.CustomerName ?? ""
                }, message);
            });
        }
    }
}
