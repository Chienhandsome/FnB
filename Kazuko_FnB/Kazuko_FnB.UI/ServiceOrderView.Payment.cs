using System;
using System.Collections.Generic;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.UI.Dialogs;

namespace Kazuko_FnB.UI
{
    internal sealed partial class ServiceOrderView
    {
        internal PaymentDialogContext LastPreparedPaymentForTest { get; private set; }
        internal Func<PaymentDialogContext, PaymentExecutionResult> PaymentDialogOverrideForTest { get; set; }
        internal Func<List<BusyTableForGroupItem>, List<string>> GroupPayPickerOverrideForTest { get; set; }
        internal Func<PaymentDialogContext, PaymentExecutionResult> GroupPayDialogOverrideForTest { get; set; }

        private void DoPay()
        {
            if (!_canViewPrice)
                return;
            if (_currentBill == null || _currentTable == null)
            {
                ShowWarning(ServiceOrderConstants.SelectTableFirst);
                return;
            }

            if (IsCurrentOrderCounter())
            {
                if (!EnsureCounterKitchenSentBeforePay())
                    return;
            }
            else
            {
                FlushAutoKitchenPrintIfPending();
            }

            PaymentDialogContext ctx = _service.PreparePayment(_currentBill.Id, _currentTable.Id);
            if (!ctx.Ok)
            {
                ShowWarning(ctx.ErrorMessage);
                return;
            }
            LastPreparedPaymentForTest = ctx;
            if (!IsCurrentOrderCounter() && !EnsureTableKitchenCancelSentBeforePay(ctx))
                return;
            if (PaymentDialogOverrideForTest != null)
            {
                PaymentExecutionResult overrideRes = PaymentDialogOverrideForTest(ctx);
                if (overrideRes != null && overrideRes.Ok)
                    HandlePaymentCompleted(overrideRes, ctx.BankAccounts);
                return;
            }
            if (SuppressPopup)
                return;

            using (var dlg = new PaymentDialog(_service, _session, ctx))
            using (CustomerDisplay.CustomerDisplayPaymentBinder cd = BindPaymentCustomerDisplay(dlg, ctx, _currentBill))
            {
                dlg.PrintOutputHandlerForTest = PrintOutputHandlerForTest;
                dlg.PrintTemplateLoaderForTest = PrintTemplateLoaderForTest;
                if (dlg.ShowDialog(this) == DialogResult.OK && dlg.ExecutionResult != null && dlg.ExecutionResult.Ok)
                {
                    if (cd != null)
                        cd.MarkPaid(dlg.ExecutionResult);
                    HandlePaymentCompleted(dlg.ExecutionResult, ctx.BankAccounts);
                }
            }
        }

        /// <summary>
        /// Thanh toán chung nhiều bàn (§3.7.3 Q14): chọn >= 2 bàn đang có khách -> gán NHOMGUID -> mở hộp thanh toán.
        /// Nếu đóng hộp thanh toán mà không trả -> gỡ NHOMGUID về như trước.
        /// </summary>
        private void DoGroupPay()
        {
            if (!_canViewPrice)
                return;

            List<BusyTableForGroupItem> busyTables = _service.LoadBusyTablesForGroup();
            if (busyTables.Count < 2)
            {
                ShowWarning(ServicePaymentConstants.GroupMinTables);
                return;
            }
            FlushAutoKitchenPrintIfPending();
            if (SuppressPopup && GroupPayPickerOverrideForTest == null)
                return;

            List<string> selectedBillIds;
            if (GroupPayPickerOverrideForTest != null)
            {
                selectedBillIds = GroupPayPickerOverrideForTest(busyTables);
                if (selectedBillIds == null || selectedBillIds.Count < 2)
                    return;
            }
            else
            {
                using (var picker = new GroupPaymentTablePickerDialog(busyTables, _currentTable != null ? _currentTable.Id : null))
                {
                    if (picker.ShowDialog(this) != DialogResult.OK)
                        return;
                    selectedBillIds = picker.SelectedBillIds;
                }
            }

            GroupAssignResult assign = _service.AssignPaymentGroup(selectedBillIds);
            if (!assign.Ok)
            {
                ShowWarning(assign.ErrorMessage);
                return;
            }

            string primaryBillId = _currentBill != null && selectedBillIds.Contains(_currentBill.Id)
                ? _currentBill.Id
                : selectedBillIds[0];
            BusyTableForGroupItem primaryItem = busyTables.Find(x => string.Equals(x.BillId, primaryBillId, StringComparison.Ordinal));
            string primaryTableId = primaryItem != null ? primaryItem.TableId : (_currentTable != null ? _currentTable.Id : null);

            PaymentDialogContext ctx = _service.PreparePayment(primaryBillId, primaryTableId);
            if (!ctx.Ok)
            {
                _service.RestorePaymentGroup(assign.PreviousGroupGuids);
                ShowWarning(ctx.ErrorMessage);
                return;
            }

            if (!EnsureTableKitchenCancelSentBeforePay(ctx))
            {
                _service.RestorePaymentGroup(assign.PreviousGroupGuids);
                RestoreCurrentOrderAfterGroupPayCancel();
                return;
            }

            if (GroupPayDialogOverrideForTest != null)
            {
                PaymentExecutionResult overrideRes = GroupPayDialogOverrideForTest(ctx);
                if (overrideRes != null && overrideRes.Ok)
                {
                    HandlePaymentCompleted(overrideRes, ctx.BankAccounts);
                }
                else
                {
                    _service.RestorePaymentGroup(assign.PreviousGroupGuids);
                    RestoreCurrentOrderAfterGroupPayCancel();
                }
                return;
            }

            using (var dlg = new PaymentDialog(_service, _session, ctx))
            using (CustomerDisplay.CustomerDisplayPaymentBinder cd = BindPaymentCustomerDisplay(dlg, ctx, _currentBill))
            {
                dlg.PrintOutputHandlerForTest = PrintOutputHandlerForTest;
                dlg.PrintTemplateLoaderForTest = PrintTemplateLoaderForTest;
                if (dlg.ShowDialog(this) == DialogResult.OK && dlg.ExecutionResult != null && dlg.ExecutionResult.Ok)
                {
                    if (cd != null)
                        cd.MarkPaid(dlg.ExecutionResult);
                    HandlePaymentCompleted(dlg.ExecutionResult, ctx.BankAccounts);
                }
                else
                {
                    // §3.7.3: đóng hộp thanh toán không trả -> gỡ NHOMGUID vừa gán, các bàn trở lại như trước.
                    _service.RestorePaymentGroup(assign.PreviousGroupGuids);
                    RestoreCurrentOrderAfterGroupPayCancel();
                }
            }
        }

        private void RestoreCurrentOrderAfterGroupPayCancel()
        {
            if (IsMilkTeaEnabled && IsCurrentOrderCounter())
            {
                string tableId = _currentTable != null ? _currentTable.Id : (_currentBill != null ? _currentBill.TableId : null);
                string billId = _currentBill != null ? _currentBill.Id : null;
                ReloadAll();
                if (!string.IsNullOrEmpty(tableId))
                {
                    ServiceOpResult sel = _service.SelectTable(tableId, null);
                    _currentTable = _service.LoadCounterTable(tableId);
                    if (sel != null && sel.Ok && sel.Bill != null)
                        _currentBill = sel.Bill;
                    else if (!string.IsNullOrEmpty(billId))
                        _currentBill = _service.LoadBill(billId);
                    else
                        _currentBill = null;
                }
                else if (!string.IsNullOrEmpty(billId))
                {
                    _currentBill = _service.LoadBill(billId);
                }
                _counterMode = _currentBill == null || (_currentBill.PaidFlag == 0 && TableService.IsCounterArea(_currentBill.AreaId));
                _tableMap.SelectTableVisual(null);
                _menuPicker.SetPriceLevel(ResolveActivePriceLevelId());
                if (_currentBill != null && _currentBill.PaidFlag == 0 && SystemConfig.HeThongChayNhieuMayTram)
                    _lockRenewTimer.Start();
                else
                    _lockRenewTimer.Stop();
                RefreshCounterWaitingCount();
                RenderCurrentBill();
                return;
            }

            ReloadAll();
            if (_currentTable != null)
                OnTableSelected(_tableMap.FindTable(_currentTable.Id));
        }

        private void HandlePaymentCompleted(PaymentExecutionResult result, List<LookupItem> bankAccounts)
        {
            StopAutoKitchenPrint();
            _lockRenewTimer.Stop();

            // Patch (d): "Thanh toán & In" -> in thẳng hóa đơn sau khi đóng bill thành công (bill vẫn đóng kể cả khi in lỗi).
            DoPrintAfterPayment(result);

            // §3.7.2: nếu đặt trước dư -> mở phiếu chi trả lại tiền đặt trước (ghi thật vào TTHUCHI).
            if (result.ExcessDeposit > 0m && !SuppressPopup)
            {
                using (var refundDlg = new RefundDepositDialog(_service, result, bankAccounts))
                    refundDlg.ShowDialog(this);
            }

            if (!string.IsNullOrEmpty(result.UpgradedGroupName) && !SuppressPopup)
            {
                Msg.Info(this, string.Format(
                    "Khách hàng '{0}' đã được tự động nâng hạng lên nhóm '{1}'.",
                    result.CustomerName ?? "", result.UpgradedGroupName));
            }

            if (TryResetToNewCounterOrderAfterPayment())
                return;

            _currentBill = null;
            _tableMap.ReloadAll();
            if (_currentTable != null)
            {
                _currentTable = _tableMap.FindTable(_currentTable.Id);
                if (_currentTable != null)
                    _tableMap.SelectTableVisual(_currentTable.Id);
            }
            RenderCurrentBill();
        }

        private bool EnsureTableKitchenCancelSentBeforePay(PaymentDialogContext ctx)
        {
            if (ctx == null || ctx.Bills == null || ctx.Bills.Count == 0)
                return true;

            _kitchenPrintCoordinator.MilkTeaLabelsEnabledOverrideForTest = IsMilkTeaEnabled;
            _kitchenPrintCoordinator.LabelPrinterOverrideForTest = CupLabelPrinterOverrideForTest;

            bool anyFailed = false;
            for (int i = 0; i < ctx.Bills.Count; i++)
            {
                PaymentBillSlice slice = ctx.Bills[i];
                if (slice == null || string.IsNullOrEmpty(slice.BillId))
                    continue;

                string err;
                bool ok = _kitchenPrintCoordinator.SendCancelOnly(
                    this,
                    _btnPay,
                    _service,
                    _session,
                    slice.BillId,
                    KitchenPrinterStoreForTest,
                    DefaultWindowsPrinterForTest,
                    PrintOutputHandlerForTest,
                    KitchenTemplateOverrideForTest,
                    delegate (string msg) { LastPrintMessageForTest = msg; },
                    out err);
                if (!ok)
                    anyFailed = true;
            }

            if (!anyFailed)
                return true;

            return ConfirmProceedPaymentAfterKitchenError(CounterOrderConstants.KitchenCancelErrorBeforePayPrompt);
        }
    }
}
