using System;
using System.Collections.Generic;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.UI.CustomerDisplay;
using Kazuko_FnB.UI.Dialogs;
using Kazuko_FnB.UI.Printing;

namespace Kazuko_FnB.UI.Touch
{
    /// <summary>
    /// Phần Chuyển bàn, Gộp bàn (G9) và Thanh toán (G8) của <see cref="TouchOrderForm"/>.
    /// Mọi kiểm tra, quyền, tính tiền, phân bổ, ghi CSDL, in và khóa bàn đi qua đúng lớp dùng chung với desktop
    /// (TableTransferRules, PaymentAllocationRules, TableService, ServiceInvoicePrintCoordinator).
    /// </summary>
    internal sealed partial class TouchOrderForm
    {
        private readonly ServiceInvoicePrintCoordinator _invoicePrintCoordinator = new ServiceInvoicePrintCoordinator();

        public bool BillPaid { get; private set; }
        internal PaymentDialogContext LastPreparedPaymentForTest { get; private set; }
        internal PaymentExecutionResult LastPaymentResultForTest { get; private set; }
        internal Func<string, List<PrintTemplateRecord>> PrintTemplateLoaderForTest { get; set; }
        internal Func<PaymentDialogContext, bool, PaymentExecutionResult> PaymentDialogOverrideForTest { get; set; }
        internal Action<TouchPaymentDialog> RunPaymentDialogForTest { get; set; }
        internal ServiceTableInfo CurrentTableForTest { get { return _table; } }

        private void DoCheckItems()
        {
            if (_bill == null || string.IsNullOrEmpty(_bill.Id) || _table == null)
            {
                ShowWarning(ServiceOrderConstants.SelectTableFirst);
                return;
            }

            UserSession authSession = ResolvePermissionSession(ServiceOrderConstants.FuncXoaGiamMon, "Kiểm đồ / Trả đồ");
            if (authSession == null)
                return;

            ServiceOrderHeader freshBill = _service.LoadBill(_bill.Id);
            if (freshBill == null)
            {
                ShowWarning("Hóa đơn đã bị hủy hoặc không còn tồn tại.");
                return;
            }
            if (freshBill.PaidFlag != 0)
            {
                ShowWarning(ServiceOrderConstants.BillAlreadyPaid);
                return;
            }
            _bill = freshBill;
            RenderBill();

            List<ReturnableItemRow> groups = ReturnItemRules.BuildReturnableGroups(_bill.Lines);
            if (groups.Count == 0)
            {
                ShowWarning(SalesManageConstants.NoReturnableItems);
                return;
            }

            List<ReturnableItemRow> confirmed = TouchReturnItemsDialog.Ask(
                this, _bill.Name, _table.Name, groups, _canViewPrice, SuppressPopup);
            if (confirmed == null || confirmed.Count == 0)
                return;

            ServiceOpResult res = _service.ReturnItems(_bill.Id, _table.Id, confirmed, authSession);
            ApplyMutationResult(res, null);
            if (res != null && res.Ok && _bill != null && !string.IsNullOrEmpty(_bill.Id))
                SendKitchenCancelAfterReturn(_bill.Id);
        }

        private void DoMoveTable()
        {
            string earlyErr = TableTransferRules.CheckEarlyMoveOrMergeBlock(
                _bill, _table, SystemConfig.ChoPhepThayDoiHoaDonSauKhiInTamTinh);
            if (earlyErr != null)
            {
                ShowWarning(earlyErr);
                return;
            }

            UserSession authSession = ResolvePermissionSession(ServiceOrderConstants.FuncChuyenBan, "Chuyển bàn");
            if (authSession == null)
                return;

            ServiceTableInfo target = TouchTablePickerDialog.Ask(
                this, _service, TableTransferMode.MoveTable, _table.Id, _table.Name, SuppressPopup);
            if (target == null)
                return;

            if (TouchConfirmDialog.ConfirmOverrideForTest != null || !SuppressPopup)
            {
                if (!TouchConfirmDialog.Ask(
                    this,
                    "CHUYỂN BÀN",
                    ServiceTransferConstants.MoveTableConfirm(_table.NameWithArea, target.NameWithArea),
                    SuppressPopup))
                {
                    return;
                }
            }

            TableTransferResult res = _service.MoveTable(new MoveTableRequest
            {
                SourceBillId = _bill.Id,
                SourceTableId = _table.Id,
                TargetTableId = target.Id
            }, authSession);
            LastTransferResultForTest = res;

            if (!res.Ok)
            {
                ShowWarning(res.ErrorMessage);
                return;
            }

            SwitchToTransferredTable(res.TargetTableId, res.TargetBill);
        }

        private void DoMergeTable()
        {
            string earlyErr = TableTransferRules.CheckEarlyMoveOrMergeBlock(
                _bill, _table, SystemConfig.ChoPhepThayDoiHoaDonSauKhiInTamTinh);
            if (earlyErr != null)
            {
                ShowWarning(earlyErr);
                return;
            }

            UserSession authSession = ResolvePermissionSession(ServiceOrderConstants.FuncGopBan, "Gộp bàn");
            if (authSession == null)
                return;

            ServiceTableInfo target = TouchTablePickerDialog.Ask(
                this, _service, TableTransferMode.MergeTable, _table.Id, _table.Name, SuppressPopup);
            if (target == null)
                return;

            if (TouchConfirmDialog.ConfirmOverrideForTest != null || !SuppressPopup)
            {
                if (!TouchConfirmDialog.Ask(
                    this,
                    "GỘP BÀN",
                    ServiceTransferConstants.MergeTableConfirm(_table.NameWithArea, target.NameWithArea),
                    SuppressPopup))
                {
                    return;
                }
            }

            TableTransferResult res = _service.MergeTable(new MergeTableRequest
            {
                SourceBillId = _bill.Id,
                SourceTableId = _table.Id,
                TargetTableId = target.Id
            }, authSession);
            LastTransferResultForTest = res;

            if (!res.Ok)
            {
                ShowWarning(res.ErrorMessage);
                return;
            }

            SwitchToTransferredTable(res.TargetTableId, res.TargetBill);
        }

        internal const string ComboTransferBlockedMessage = "MẶT HÀNG COMBO KHÔNG THỂ CHUYỂN SANG HÓA ĐƠN KHÁC";

        private void DoTransferSelectedItem()
        {
            if (_bill == null || _table == null)
            {
                ShowWarning(ServiceOrderConstants.SelectTableFirst);
                return;
            }
            ServiceOrderLine line = SelectedParentLine();
            if (line == null)
            {
                ShowWarning(ServiceTransferConstants.TransferItemSelectLine);
                return;
            }

            // Thứ tự đúng theo bản cảm ứng gốc:
            // 1. Quyền FuncChuyenMatHang; 2. Chặn combo; 3. Mật khẩu giảm đồ; 4. Chặn đã in tạm tính;
            // 5. Hộp chọn số lượng; 6. Chọn bàn đích chế độ TransferItem; 7. Gọi TableService.TransferItem & ở lại bàn nguồn.
            UserSession authSession = ResolvePermissionSession(ServiceOrderConstants.FuncChuyenMatHang, "Chuyển mặt hàng");
            if (authSession == null)
                return;

            if (ServiceOrderItemRules.IsComboLine(_bill.Lines, line))
            {
                ShowWarning(ComboTransferBlockedMessage);
                return;
            }

            string password;
            if (!TryObtainReducePassword("Chuyển món: " + line.ItemName, out password))
                return;

            if (_bill.TempPrintCount > 0 && !SystemConfig.ChoPhepThayDoiHoaDonSauKhiInTamTinh)
            {
                ShowWarning(ServiceTransferConstants.TableTempPrintedBlocked);
                return;
            }

            TouchTransferQtyResult qtyChoice = TouchTransferItemQtyDialog.Ask(this, line, SuppressPopup);
            if (qtyChoice == null || !qtyChoice.Confirmed)
                return;

            ServiceTableInfo target = TouchTablePickerDialog.Ask(
                this, _service, TableTransferMode.TransferItem, _table.Id, _table.Name, SuppressPopup);
            if (target == null)
                return;

            TableTransferResult res = _service.TransferItem(new TransferItemRequest
            {
                SourceBillId = _bill.Id,
                SourceTableId = _table.Id,
                TargetTableId = target.Id,
                LineId = line.Id,
                TransferQty = qtyChoice.TransferQty,
                ReducePassword = password
            }, authSession);
            LastTransferResultForTest = res;

            if (!res.Ok)
            {
                ShowWarning(res.ErrorMessage);
                return;
            }

            _bill = res.SourceBill;
            _selectedLineId = null;
            if (_bill == null)
            {
                StopAndUnlock();
                RenderBill();
                DialogResult = DialogResult.OK;
                Close();
                return;
            }
            RenderBill();
        }

        private void SwitchToTransferredTable(string targetTableId, ServiceOrderHeader targetBill)
        {
            List<ServiceTableInfo> tables = _service.LoadTables();
            ServiceTableInfo nextTable = tables != null
                ? tables.Find(t => string.Equals(t.Id, targetTableId, StringComparison.Ordinal))
                : null;
            if (nextTable == null && IsMilkTeaEnabled && targetBill != null && TableService.IsCounterArea(targetBill.AreaId))
                nextTable = _service.LoadCounterTable(targetTableId);
            if (nextTable != null)
                _table = nextTable;

            _bill = targetBill;
            _selectedLineId = null;
            _unlocked = false;

            if (!_previewMode && _table != null && _bill != null && SystemConfig.HeThongChayNhieuMayTram)
            {
                // Đảm bảo khóa bàn đích gắn đúng phiên hiện tại để StopAndUnlock nhả sạch khi đóng màn.
                _service.RenewLock(_table.Id);
                if (!_lockRenewTimer.Enabled)
                    _lockRenewTimer.Start();
            }

            RenderItems(false);
            RenderBill();
        }

        private void DoPay()
        {
            if (!_canViewPrice)
            {
                ShowWarning(ServiceOrderConstants.NoPermission);
                return;
            }
            if (_bill == null || _table == null)
            {
                ShowWarning(ServiceOrderConstants.SelectTableFirst);
                return;
            }

            PaymentDialogContext ctx = _service.PreparePayment(_bill.Id, _table.Id);
            LastPreparedPaymentForTest = ctx;
            if (!ctx.Ok)
            {
                ShowWarning(ctx.ErrorMessage);
                return;
            }

            bool dateTransferConfirmed = false;
            DateTime oldOpenDate;
            if (PaymentAllocationRules.HasDateTransferWarning(
                ctx.Bills,
                SystemConfig.CachChonNgayGiaoDich,
                ctx.ServerDate,
                out oldOpenDate))
            {
                bool proceed = TouchOldDateWarningDialog.Ask(this, oldOpenDate, ctx.ServerDate, SuppressPopup);
                if (!proceed)
                    return;
                dateTransferConfirmed = true;
            }

            if (IsCurrentOrderCounter())
            {
                if (!EnsureCounterKitchenSentBeforePay())
                    return;
            }
            else
            {
                TryAutoKitchenPrint();
                if (!EnsureTableKitchenCancelSentBeforePay(ctx))
                    return;
            }

            PaymentExecutionResult payRes = null;
            bool tempPrinted = false;

            if (PaymentDialogOverrideForTest != null)
            {
                payRes = PaymentDialogOverrideForTest(ctx, dateTransferConfirmed);
            }
            else if (TouchPaymentDialog.PromptOverrideForTest != null)
            {
                payRes = TouchPaymentDialog.PromptOverrideForTest(ctx);
            }
            else if (RunPaymentDialogForTest != null || !SuppressPopup)
            {
                using (var dlg = new TouchPaymentDialog(_service, _session, ctx, dateTransferConfirmed))
                using (CustomerDisplayPaymentBinder cd = BindPaymentCustomerDisplay(dlg, ctx, _bill))
                {
                    dlg.PrintOutputHandlerForTest = PrintOutputHandlerForTest;
                    dlg.KitchenPrinterStoreForTest = KitchenPrinterStoreForTest;
                    dlg.PrintTemplateLoaderForTest = PrintTemplateLoaderForTest;
                    dlg.ReLoginOverrideForTest = ReLoginOverrideForTest;
                    DialogResult dr;
                    if (RunPaymentDialogForTest != null)
                    {
                        dlg.SuppressPopup = true;
                        RunPaymentDialogForTest(dlg);
                        dr = dlg.DialogResult;
                    }
                    else
                    {
                        dr = dlg.ShowDialog(this);
                    }
                    if (dr == DialogResult.OK && dlg.ExecutionResult != null && dlg.ExecutionResult.Ok)
                    {
                        if (cd != null)
                            cd.MarkPaid(dlg.ExecutionResult);
                        payRes = dlg.ExecutionResult;
                    }
                    tempPrinted = dlg.TempPrinted;
                }
            }

            if (payRes == null || !payRes.Ok)
            {
                if (tempPrinted && _bill != null)
                {
                    _bill = _service.LoadBill(_bill.Id);
                    RenderBill();
                }
                return;
            }

            CompletePaymentAndClose(payRes, ctx.BankAccounts);
        }

        private void CompletePaymentAndClose(PaymentExecutionResult result, List<LookupItem> bankAccounts)
        {
            LastPaymentResultForTest = result;
            if (_lockRenewTimer.Enabled)
                _lockRenewTimer.Stop();

            _invoicePrintCoordinator.PrintPaidBills(
                this,
                _btnPay,
                _session.DatabasePath,
                _session,
                _service,
                result,
                KitchenPrinterStoreForTest,
                PrintOutputHandlerForTest,
                PrintTemplateLoaderForTest,
                delegate (string msg) { LastPrintMessageForTest = msg; });

            if (result.ExcessDeposit > 0m && !SuppressPopup)
            {
                using (var refundDlg = new TouchRefundDepositForm(_service, result, bankAccounts))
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

            BillPaid = true;
            _bill = null;
            _selectedLineId = null;
            // ExecutePayment đã nhả khóa bàn trong transaction; vẫn gọi StopAndUnlock để đồng bộ trạng thái cờ.
            StopAndUnlock();
            DialogResult = DialogResult.OK;
            Close();
        }

        private void SendKitchenCancelAfterReturn(string billId)
        {
            _kitchenPrintCoordinator.MilkTeaLabelsEnabledOverrideForTest = IsMilkTeaEnabled;
            _kitchenPrintCoordinator.LabelPrinterOverrideForTest = CupLabelPrinterOverrideForTest;
            string err;
            bool ok = _kitchenPrintCoordinator.SendCancelOnly(
                this,
                _btnCheckItems,
                _service,
                _session,
                billId,
                KitchenPrinterStoreForTest,
                DefaultWindowsPrinterForTest,
                PrintOutputHandlerForTest,
                KitchenTemplateOverrideForTest,
                delegate (string msg) { LastPrintMessageForTest = msg; },
                out err);
            if (!ok)
                ShowWarning("Đã trả món nhưng chưa báo hủy được cho bếp: " + (err ?? ""));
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
