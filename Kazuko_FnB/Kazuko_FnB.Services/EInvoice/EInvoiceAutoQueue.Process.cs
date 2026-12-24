using System;
using System.Collections.Generic;
using System.Diagnostics;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Services
{
    /// <summary>Phần xử lý từng dòng hàng đợi HĐĐT tự động (docs/specs/hddt-tu-dong/nghiep-vu.md §3, §6).</summary>
    public sealed partial class EInvoiceAutoQueue
    {
        private bool ProcessOneItem(
            EInvoiceService svc,
            EInvoiceAutoRepository autoRepo,
            EInvoiceBillRepository billRepo,
            EInvoiceAutoItem item,
            DateTime now,
            List<EInvoiceAutoNeedsManualAlert> alerts,
            HashSet<string> pausedStores,
            string storeKey)
        {
            EInvoiceRecord holding = EInvoiceService.FindHoldingRecord(_databasePath, item.BillId);
            EInvoiceRecord lastRec = string.IsNullOrEmpty(item.RecordId) ? null : svc.GetRecord(item.RecordId);
            EInvoiceAutoDecision decision = EInvoiceAutoRules.DecideBeforeCall(item, holding, lastRec);

            switch (decision.Action)
            {
                case EInvoiceAutoAction.MarkDone:
                    item.State = EInvoiceAutoState.Done;
                    if (!string.IsNullOrEmpty(decision.RecordId))
                        item.RecordId = decision.RecordId;
                    item.NextRetryAt = null;
                    item.Reason = decision.Reason;
                    item.ModifiedAt = now;
                    autoRepo.Update(item);
                    return true;

                case EInvoiceAutoAction.MarkNeedsManual:
                    item.State = EInvoiceAutoState.NeedsManual;
                    if (!string.IsNullOrEmpty(decision.RecordId))
                        item.RecordId = decision.RecordId;
                    item.NextRetryAt = null;
                    item.Reason = decision.Reason;
                    item.ModifiedAt = now;
                    autoRepo.Update(item);
                    alerts.Add(BuildAlert(item.BillId, holding ?? lastRec, billRepo, item.Reason));
                    return true;

                case EInvoiceAutoAction.WaitWithoutCall:
                    ApplyOutcome(autoRepo, billRepo, item,
                        EInvoiceAutoRules.ScheduleRetry(item.Attempts + 1, now, decision.Reason, true),
                        holding, now, alerts, pausedStores, storeKey);
                    return true;

                case EInvoiceAutoAction.CallCheckAgain:
                    item.RecordId = decision.RecordId;
                    item.LastStep = EInvoiceAutoRules.StepCheckAgain;
                    EInvoiceRecord checkedRec = svc.CheckAgain(decision.RecordId, _autoActor);
                    ApplyAfterCall(svc, autoRepo, billRepo, item, EInvoiceAutoRules.StepCheckAgain, checkedRec, now, alerts, pausedStores, storeKey);
                    return true;

                case EInvoiceAutoAction.CallSendPending:
                    item.RecordId = decision.RecordId;
                    item.LastStep = EInvoiceAutoRules.StepSendPending;
                    EInvoiceRecord sentRec = svc.SendPending(decision.RecordId, _autoActor);
                    ApplyAfterCall(svc, autoRepo, billRepo, item, EInvoiceAutoRules.StepSendPending, sentRec, now, alerts, pausedStores, storeKey);
                    return true;

                case EInvoiceAutoAction.CallIssue:
                    return RunIssueStep(svc, autoRepo, billRepo, item, now, alerts, pausedStores, storeKey);

                default:
                    return false;
            }
        }

        private bool RunIssueStep(
            EInvoiceService svc,
            EInvoiceAutoRepository autoRepo,
            EInvoiceBillRepository billRepo,
            EInvoiceAutoItem item,
            DateTime now,
            List<EInvoiceAutoNeedsManualAlert> alerts,
            HashSet<string> pausedStores,
            string storeKey)
        {
            EInvoiceBillInfo bill = billRepo.LoadBill(item.BillId);
            string eligErr = EInvoiceService.CheckEligible(bill);
            EInvoiceBuyer rawBuyer = null;
            if (eligErr == null)
            {
                EInvoiceBuyer savedBuyer = EInvoiceBuyerRules.Decode(item.BuyerData);
                rawBuyer = savedBuyer ?? EInvoiceBuyerRules.DefaultFor(bill);
            }
            EInvoiceBuyer buyer = eligErr == null ? EInvoiceBuyerRules.Normalize(rawBuyer) : null;
            string buyerErr = eligErr == null ? EInvoiceBuyerRules.Validate(buyer) : null;
            EInvoiceAutoDecision pre = EInvoiceAutoRules.DecideBeforeIssue(eligErr, buyerErr);

            if (pre.Action == EInvoiceAutoAction.MarkDone)
            {
                item.State = EInvoiceAutoState.Done;
                item.NextRetryAt = null;
                item.Reason = pre.Reason;
                item.ModifiedAt = now;
                autoRepo.Update(item);
                return true;
            }
            if (pre.Action == EInvoiceAutoAction.MarkNeedsManual)
            {
                item.State = EInvoiceAutoState.NeedsManual;
                item.NextRetryAt = null;
                item.Reason = pre.Reason;
                item.ModifiedAt = now;
                autoRepo.Update(item);
                alerts.Add(new EInvoiceAutoNeedsManualAlert
                {
                    BillId = item.BillId,
                    BillNumber = bill == null ? item.BillId : bill.BillNumber,
                    Reason = item.Reason
                });
                return true;
            }

            item.LastStep = EInvoiceAutoRules.StepIssue;
            try
            {
                EInvoiceRecord issued = svc.Issue(bill.Id, buyer, ResolveStoreName(bill.StoreId), _autoActor);
                item.RecordId = issued.Id;
                ApplyAfterCall(svc, autoRepo, billRepo, item, EInvoiceAutoRules.StepIssue, issued, now, alerts, pausedStores, storeKey);
            }
            catch (EInvoiceException ex)
            {
                if (string.Equals(UserError.Text(ex), EInvoiceService.BusyMessage, StringComparison.Ordinal))
                {
                    EInvoiceRecord existingHolding = EInvoiceService.FindHoldingRecord(_databasePath, item.BillId);
                    item.State = EInvoiceAutoState.Done;
                    item.RecordId = existingHolding == null ? item.RecordId : existingHolding.Id;
                    item.NextRetryAt = null;
                    item.Reason = null;
                    item.ModifiedAt = now;
                    autoRepo.Update(item);
                }
                else
                {
                    item.State = EInvoiceAutoState.NeedsManual;
                    item.Attempts++;
                    item.NextRetryAt = null;
                    item.Reason = UserError.Text(ex);
                    item.ModifiedAt = now;
                    autoRepo.Update(item);
                    alerts.Add(new EInvoiceAutoNeedsManualAlert
                    {
                        BillId = item.BillId,
                        BillNumber = bill.BillNumber,
                        Reason = UserError.Text(ex)
                    });
                }
            }
            return true;
        }

        private void ApplyAfterCall(
            EInvoiceService svc,
            EInvoiceAutoRepository autoRepo,
            EInvoiceBillRepository billRepo,
            EInvoiceAutoItem item,
            string step,
            EInvoiceRecord rec,
            DateTime now,
            List<EInvoiceAutoNeedsManualAlert> alerts,
            HashSet<string> pausedStores,
            string storeKey)
        {
            EInvoiceAutoOutcome outcome = EInvoiceAutoRules.EvaluateResult(step, rec, item.Attempts, now);
            if (outcome.CallSendPendingNow && rec != null)
            {
                item.LastStep = EInvoiceAutoRules.StepSendPending;
                rec = svc.SendPending(rec.Id, _autoActor);
                outcome = EInvoiceAutoRules.EvaluateResult(EInvoiceAutoRules.StepSendPending, rec, item.Attempts, now);
            }
            ApplyOutcome(autoRepo, billRepo, item, outcome, rec, now, alerts, pausedStores, storeKey);
        }

        private void ApplyOutcome(
            EInvoiceAutoRepository autoRepo,
            EInvoiceBillRepository billRepo,
            EInvoiceAutoItem item,
            EInvoiceAutoOutcome outcome,
            EInvoiceRecord rec,
            DateTime now,
            List<EInvoiceAutoNeedsManualAlert> alerts,
            HashSet<string> pausedStores,
            string storeKey)
        {
            item.State = outcome.NextState;
            item.Attempts = outcome.NextAttempts;
            item.NextRetryAt = outcome.NextRetryAt;
            item.Reason = outcome.Reason;
            item.ModifiedAt = now;
            autoRepo.Update(item);

            if (outcome.PauseStoreThisRound)
                pausedStores.Add(storeKey);
            if (outcome.NextState == EInvoiceAutoState.NeedsManual)
                alerts.Add(BuildAlert(item.BillId, rec, billRepo, item.Reason));
        }

        private void HandleUnexpectedItemError(
            EInvoiceAutoRepository autoRepo,
            EInvoiceAutoItem item,
            Exception ex,
            DateTime now,
            List<EInvoiceAutoNeedsManualAlert> alerts)
        {
            string msg = "Lỗi tự động xuất HĐĐT: " + UserError.Text(ex);
            try
            {
                EInvoiceAutoOutcome outcome = EInvoiceAutoRules.ScheduleRetry(item.Attempts + 1, now, msg, false);
                item.State = outcome.NextState;
                item.Attempts = outcome.NextAttempts;
                item.NextRetryAt = outcome.NextRetryAt;
                item.Reason = outcome.Reason;
                item.ModifiedAt = now;
                autoRepo.Update(item);
                if (outcome.NextState == EInvoiceAutoState.NeedsManual)
                {
                    alerts.Add(new EInvoiceAutoNeedsManualAlert
                    {
                        BillId = item.BillId,
                        BillNumber = item.BillId,
                        Reason = msg
                    });
                }
            }
            catch (Exception inner)
            {
                Trace.TraceWarning("Không cập nhật được dòng hàng đợi HĐĐT: " + inner.Message);
            }
        }

        private static EInvoiceAutoNeedsManualAlert BuildAlert(
            string billId,
            EInvoiceRecord rec,
            EInvoiceBillRepository billRepo,
            string reason)
        {
            string number = rec == null ? null : rec.BillNumber;
            if (string.IsNullOrEmpty(number))
            {
                try
                {
                    EInvoiceBillInfo bill = billRepo.LoadBill(billId);
                    if (bill != null && !string.IsNullOrEmpty(bill.BillNumber))
                        number = bill.BillNumber;
                }
                catch
                {
                }
            }
            return new EInvoiceAutoNeedsManualAlert
            {
                BillId = billId,
                BillNumber = string.IsNullOrEmpty(number) ? billId : number,
                Reason = reason ?? ""
            };
        }

        private string ResolveStoreName(string storeId)
        {
            if (_session != null && _session.Stores != null)
            {
                foreach (StoreRecord s in _session.Stores)
                {
                    if (string.Equals(s.Id, storeId, StringComparison.OrdinalIgnoreCase))
                        return s.Name;
                }
            }
            return "";
        }
    }
}
