using System;
using System.Collections.Generic;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Services
{
    /// <summary>
    /// Trả nợ nhà cung cấp theo từng phiếu nhập (docs/specs/tra-no-ncc-theo-phieu.md §2, §3):
    /// MỘT phiếu chi + các dòng TCHITIETTHANHTOAN trong một transaction; mỗi phiếu không trả quá Còn nợ;
    /// tổng không vượt nợ tổng của NCC; chi tiền mặt vượt quỹ bị chặn như Phiếu chi của Quỹ.
    /// </summary>
    public sealed partial class DebtService
    {
        public SupplierPayData LoadSupplierPayData(string supplierId)
        {
            if (!CanViewSupplier || string.IsNullOrEmpty(supplierId))
                return new SupplierPayData();
            return _repo.LoadSupplierPayData(supplierId);
        }

        public string GenerateSupplierPayNumber(DateTime? forDate = null)
        {
            return _voucherRepo.GenerateNumber(VoucherKind.Expense, forDate);
        }

        public string FindDefaultSupplierPayReasonId()
        {
            return _repo.FindDefaultSupplierPayReasonId();
        }

        public DebtCollectResult PaySupplierDebt(SupplierPayRequest request, Action testHookAfterWrite = null)
        {
            if (!CanPaySupplier)
                return DebtCollectResult.Fail(DebtConstants.NoPermission);
            if (LicenseGate.IsBlocked)
                return DebtCollectResult.Fail(LicenseGate.BlockedMessage);
            string planErr = FeatureRules.DenyCreate(FeaturePart.CongNo, FeaturePart.Kho);
            if (planErr != null)
                return DebtCollectResult.Fail(planErr);
            if (request == null)
                return DebtCollectResult.Fail(SupplierPayText.SupplierNotFound);

            decimal totalAmount;
            string validationError = DebtRules.ValidateCollectRequest(request.ToCollectShape(), out totalAmount);
            if (validationError == DebtConstants.CustomerNotFound)
                validationError = SupplierPayText.SupplierNotFound;
            else if (validationError == DebtConstants.BillNotFound)
                validationError = SupplierPayText.DocNotFound;
            if (validationError != null)
                return DebtCollectResult.Fail(validationError);

            request.VoucherNumber = (request.VoucherNumber ?? "").Trim();
            request.Description = (request.Description ?? "").Trim();
            request.Note = (request.Note ?? "").Trim();
            if (!request.Transfer)
                request.BankAccountId = null;

            var positiveLines = new List<DebtAllocationLine>();
            foreach (DebtAllocationLine line in request.Allocations)
            {
                if (line != null && line.PayAmount > 0m)
                    positiveLines.Add(line);
            }

            bool link = MainDbUpgrade.HasReturnSourceLink(_session.DatabasePath);
            DebtCollectResult outcome = null;
            _repo.RunInTransaction((conn, tx) =>
            {
                WriteLocks.TakeDocumentsIn(conn, tx);
                string name, address;
                if (!DebtRepository.SupplierActiveExistsIn(conn, tx, request.SupplierId, out name, out address))
                {
                    outcome = DebtCollectResult.Fail(SupplierPayText.SupplierNotFound);
                    return;
                }
                if (string.IsNullOrWhiteSpace(request.SupplierName))
                    request.SupplierName = name;
                if (string.IsNullOrWhiteSpace(request.SupplierAddress))
                    request.SupplierAddress = address;
                if (string.IsNullOrWhiteSpace(request.Description))
                    request.Description = DebtConstants.ClipText("Chi trả nợ nhà cung cấp " + request.SupplierName);

                if (VoucherRepository.IsNumberTakenIn(conn, tx, request.VoucherNumber, ""))
                {
                    if (!(DocumentNumberRepository.WasSuggested("TTHUCHI", request.VoucherNumber)))
                    {
                        outcome = DebtCollectResult.Fail(VoucherConstants.NumberDuplicate(request.VoucherNumber));
                        return;
                    }
                    request.VoucherNumber = VoucherRepository.GenerateNumberIn(conn, tx, VoucherKind.Expense, request.Date);
                }

                DateTime serverNow = InvoiceNumberRepository.GetServerTimestamp(conn, tx);
                if (!CanChangeVoucherDate)
                    request.Date = serverNow.Date;

                // Kiểm lại Còn nợ thực tế từng phiếu trong transaction (dữ liệu có thể đã đổi từ lúc mở hộp).
                List<SupplierOpenDocRow> liveDocs = DebtRepository.LoadSupplierOpenDocsIn(conn, tx, request.SupplierId, link);
                decimal verifiedTotal = 0m;
                foreach (DebtAllocationLine line in positiveLines)
                {
                    SupplierOpenDocRow doc = liveDocs.Find(d => string.Equals(d.Id, line.BillId, StringComparison.Ordinal));
                    if (doc == null)
                    {
                        outcome = DebtCollectResult.Fail(SupplierPayText.DocNotFound);
                        return;
                    }
                    if (line.PayAmount > doc.Remaining)
                    {
                        outcome = DebtCollectResult.Fail(
                            SupplierPayText.AllocationExceedsDoc(doc.Number, doc.Remaining, line.PayAmount));
                        return;
                    }
                    verifiedTotal += line.PayAmount;
                }
                if (verifiedTotal <= 0m)
                {
                    outcome = DebtCollectResult.Fail(DebtConstants.CollectTotalMustBePositive);
                    return;
                }

                decimal totalDebt = DebtRepository.GetSupplierDebtIn(conn, tx, request.SupplierId);
                if (verifiedTotal > totalDebt)
                {
                    outcome = DebtCollectResult.Fail(SupplierPayText.AmountOverTotalDebt(totalDebt, verifiedTotal));
                    return;
                }

                string cashError = VoucherService.CheckCashOverdraftIn(conn, tx, new VoucherRow
                {
                    Kind = VoucherKind.Expense,
                    Transfer = request.Transfer,
                    StoreId = request.StoreId,
                    Amount = verifiedTotal
                }, null);
                if (cashError != null)
                {
                    outcome = DebtCollectResult.Fail(cashError);
                    return;
                }

                string voucherId = DbHelper.NewId();
                UnknownSaves.WatchDocument(tx, "TTHUCHI", voucherId, request.VoucherNumber, null);
                DebtRepository.InsertSupplierPayVoucherIn(conn, tx, voucherId, request, verifiedTotal, _session.UserId, serverNow);
                DebtRepository.InsertAllocationLinesIn(conn, tx, voucherId, request.VoucherNumber, positiveLines, _session.UserId, serverNow);

                _activityLogger.WriteBatch(conn, tx, new[]
                {
                    new ActivityLogRequest
                    {
                        FunctionName = DebtConstants.SupplierDebtFunctionName,
                        Kind = ActivityKind.Khac,
                        BillId = voucherId,
                        TableName = DebtConstants.ClipText(request.VoucherNumber),
                        Note = DebtConstants.ClipText(string.Format(
                            "Thêm mới phiếu chi trả nợ theo phiếu số {0} - NCC: {1} ({2} phiếu, tổng: {3})",
                            request.VoucherNumber, request.SupplierName, positiveLines.Count,
                            DebtConstants.FormatMoneyVi(verifiedTotal))),
                        Amount = verifiedTotal,
                        Account = _session.UserName,
                        UserId = _session.UserId,
                        Time = serverNow
                    }
                });

                if (testHookAfterWrite != null)
                    testHookAfterWrite();

                outcome = new DebtCollectResult
                {
                    Ok = true,
                    SavedVoucherId = voucherId,
                    SavedVoucherNumber = request.VoucherNumber,
                    TotalCollected = verifiedTotal,
                    AllocationCount = positiveLines.Count
                };
            });

            return outcome ?? DebtCollectResult.Fail("Không thể lưu phiếu chi trả nợ.");
        }
    }
}
