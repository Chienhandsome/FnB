using System;
using System.Collections.Generic;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.UI.Printing;

namespace Kazuko_FnB.UI.Touch
{
    /// <summary>
    /// Phần thao tác dòng món (G3 dải 4 nút +, -, Xóa, Khác), hộp G4 Khác, G6 Tìm món, G7 Giảm giá nhóm,
    /// Hủy hóa đơn và Chế biến của <see cref="TouchOrderForm"/>.
    /// Gọi cùng hàm TableService và cùng thứ tự kiểm quyền, mật khẩu giảm đồ, NeedsReLogin, lý do, xác nhận, lưu vết như desktop.
    /// </summary>
    internal sealed partial class TouchOrderForm
    {
        public bool BillCancelled { get; private set; }
        internal string LastPrintMessageForTest { get; private set; }
        internal TableTransferResult LastTransferResultForTest { get; private set; }
        internal IPrintOutputHandler PrintOutputHandlerForTest { get; set; }
        internal IKitchenPrinterStore KitchenPrinterStoreForTest { get; set; }
        internal string DefaultWindowsPrinterForTest { get; set; }
        internal Func<PrintTemplateRecord> KitchenTemplateOverrideForTest { get; set; }
        internal Func<string, string, UserSession> ReLoginOverrideForTest { get; set; }
        internal Func<string> CancelReasonOverrideForTest { get; set; }
        internal Action<string, IList<string>> KitchenErrorDialogOverrideForTest { get; set; }
        internal int AutoKitchenErrorDialogCountForTest { get; private set; }
        internal string LastAutoKitchenErrorForTest { get; private set; }

        internal Panel LineActionBarForTest { get { return _lineActionBar; } }
        internal TouchButton LinePlusButtonForTest { get { return _btnLinePlus; } }
        internal TouchButton LineMinusButtonForTest { get { return _btnLineMinus; } }
        internal TouchButton LineDeleteButtonForTest { get { return _btnLineDelete; } }
        internal TouchButton LineMoreButtonForTest { get { return _btnLineMore; } }

        private void SyncLineActionOverlay()
        {
            bool show = _bill != null && !string.IsNullOrEmpty(_selectedLineId);
            _lineActionBar.Visible = show;
            if (show)
                _lineActionBar.BringToFront();
        }

        private void ClearLineSelection()
        {
            if (string.IsNullOrEmpty(_selectedLineId) && !_lineActionBar.Visible)
                return;
            _selectedLineId = null;
            _lineActionBar.Visible = false;
            RenderBill();
        }

        private ServiceOrderLine SelectedParentLine()
        {
            return _bill != null
                ? ServiceOrderItemRules.ResolveEditableParentLineById(_bill.Lines, _selectedLineId)
                : null;
        }

        private void DoIncreaseSelected(decimal delta)
        {
            ServiceOrderLine line = SelectedParentLine();
            if (_bill == null || _table == null || line == null)
                return;
            if (line.Quantity < 0m)
            {
                ShowWarning(ServiceOrderConstants.NegativeReturnLineEditBlocked);
                return;
            }
            ServiceOpResult res = _service.IncreaseLineQty(_bill.Id, _table.Id, line.Id, delta);
            ApplyMutationResult(res, line.Id);
        }

        private void DoReduceSelected(decimal delta, bool keepMinOne)
        {
            ServiceOrderLine line = SelectedParentLine();
            if (_bill == null || _table == null || line == null)
            {
                ShowWarning(ServiceOrderConstants.SelectLineToReduce);
                return;
            }
            if (line.Quantity < 0m)
            {
                ShowWarning(ServiceOrderConstants.NegativeReturnLineEditBlocked);
                return;
            }
            string password;
            if (!TryObtainReducePassword("Giảm món: " + line.ItemName, out password))
                return;
            ServiceOpResult res = ExecuteWithReLogin(
                overrideUser => _service.ReduceLineQty(_bill.Id, _table.Id, line.Id, delta, keepMinOne, overrideUser, password),
                "Xóa giảm món");
            ApplyMutationResult(res, line.Id);
        }

        private void DoSetQtySelected()
        {
            ServiceOrderLine line = SelectedParentLine();
            if (_bill == null || _table == null || line == null)
            {
                ShowWarning(ServiceOrderConstants.SelectLineToReduce);
                return;
            }
            decimal? val = TouchNumpadDialog.Ask(this, new TouchNumpadRequest
            {
                Title = "ĐẶT SỐ LƯỢNG",
                Subtitle = line.ItemName ?? "",
                InitialValue = line.Quantity,
                MinValue = 0.01m,
                MaxValue = 99999m,
                AllowDecimal = true,
                DecimalPlaces = 2
            }, SuppressPopup);
            if (!val.HasValue)
                return;
            if (ServiceOrderItemRules.RequiresReducePasswordForSetQty(line.Quantity, val.Value))
            {
                SetLowerQtyWithPassword(line, val.Value);
                return;
            }
            ServiceOpResult res = ExecuteWithReLogin(
                overrideUser => _service.SetLineQty(_bill.Id, _table.Id, line.Id, val.Value, overrideUser),
                "Xóa giảm món");
            ApplyMutationResult(res, line.Id);
        }

        // Đặt số lượng nhỏ hơn khi bật mật khẩu giảm đồ: quyền trước, mật khẩu sau (giống ServiceOrderView.ReducePassword.cs).
        private void SetLowerQtyWithPassword(ServiceOrderLine line, decimal newQty)
        {
            UserSession authSession = ResolvePermissionSession(ServiceOrderConstants.FuncXoaGiamMon, "Xóa giảm món");
            if (authSession == null)
                return;
            string password;
            if (!TryObtainReducePassword("Đặt số lượng: " + line.ItemName, out password))
                return;
            ApplyMutationResult(_service.SetLineQty(_bill.Id, _table.Id, line.Id, newQty, authSession, password), line.Id);
        }

        private void DoChangePriceSelected()
        {
            ServiceOrderLine line = SelectedParentLine();
            if (_bill == null || _table == null || line == null)
                return;
            decimal? val = TouchNumpadDialog.Ask(this, new TouchNumpadRequest
            {
                Title = "THAY ĐỔI ĐƠN GIÁ - " + (line.ItemName ?? "").Trim().ToUpper(),
                Subtitle = line.ItemName ?? "",
                InitialValue = line.UnitPrice,
                MinValue = 0m,
                MaxValue = 999999999m,
                AllowDecimal = true,
                DecimalPlaces = 2
            }, SuppressPopup);
            if (!val.HasValue)
                return;
            ServiceOpResult res = ExecuteWithReLogin(
                overrideUser => _service.ChangeLinePrice(_bill.Id, _table.Id, line.Id, val.Value, overrideUser),
                "Sửa đơn giá");
            ApplyMutationResult(res, line.Id);
        }

        private void DoChangeNoteSelected()
        {
            ServiceOrderLine line = SelectedParentLine();
            if (_bill == null || _table == null || line == null)
                return;
            if (TryEditSelectedMilkTeaCup())
                return;
            string text = TouchLineNoteDialog.Ask(this, _session.DatabasePath, line.ItemName, line.Note ?? "", SuppressPopup);
            if (text == null)
                return;
            ServiceOpResult res = _service.ChangeLineNote(_bill.Id, _table.Id, line.Id, text);
            ApplyMutationResult(res, line.Id);
        }

        private void DoChangeLineDiscountSelected()
        {
            ServiceOrderLine line = SelectedParentLine();
            if (_bill == null || _table == null || line == null)
                return;
            decimal? rate = TouchLineDiscountDialog.Ask(this, line, SuppressPopup);
            if (!rate.HasValue)
                return;
            ServiceOpResult res = ExecuteWithReLogin(
                overrideUser => _service.ChangeLineDiscount(_bill.Id, _table.Id, line.Id, rate.Value, 0m, false, overrideUser),
                "Giảm giá mặt hàng");
            ApplyMutationResult(res, line.Id);
        }

        private void DoDeleteSelected()
        {
            ServiceOrderLine line = SelectedParentLine();
            if (_bill == null || _table == null || line == null)
            {
                ShowWarning(ServiceOrderConstants.SelectLineToReduce);
                return;
            }
            if (line.Quantity < 0m)
            {
                ShowWarning(ServiceOrderConstants.NegativeReturnLineEditBlocked);
                return;
            }
            string password;
            if (!TryObtainReducePassword("Xóa món: " + line.ItemName, out password))
                return;
            string reason = "";
            if (ServiceOrderItemRules.RequiresDeleteLineReason())
            {
                if (TouchTextPromptDialog.PromptOverrideForTest != null || !SuppressPopup)
                {
                    reason = TouchTextPromptDialog.Ask(
                        this,
                        "LÝ DO XÓA MÓN",
                        "Nhập lý do xóa mặt hàng '" + line.ItemName + "':",
                        "",
                        true,
                        SuppressPopup);
                    if (string.IsNullOrWhiteSpace(reason))
                        return;
                }
            }
            else if (TouchConfirmDialog.ConfirmOverrideForTest != null || !SuppressPopup)
            {
                if (!TouchConfirmDialog.Ask(this, "XÓA MÓN", ServiceOrderConstants.DeleteLineConfirm, SuppressPopup))
                    return;
            }
            ServiceOpResult res = ExecuteWithReLogin(
                overrideUser => _service.DeleteLine(_bill.Id, _table.Id, line.Id, reason, overrideUser, password),
                "Xóa giảm món");
            ApplyMutationResult(res, null);
        }

        private void DoOpenLineMoreDialog()
        {
            ServiceOrderLine line = SelectedParentLine();
            if (_bill == null || _table == null || line == null)
                return;
            if (line.Quantity < 0m)
            {
                ShowWarning(ServiceOrderConstants.NegativeReturnLineEditBlocked);
                return;
            }
            TouchLineEditChoice choice = TouchLineEditDialog.Ask(this, line, _canViewPrice, SuppressPopup, IsMilkTeaCupLine(line));
            if (choice == null || choice.Action == TouchLineEditAction.None)
                return;
            switch (choice.Action)
            {
                case TouchLineEditAction.Increase:
                    DoIncreaseSelected(choice.Delta);
                    break;
                case TouchLineEditAction.Reduce:
                    DoReduceSelected(choice.Delta, false);
                    break;
                case TouchLineEditAction.SetQuantity:
                    DoSetQtySelected();
                    break;
                case TouchLineEditAction.ChangePrice:
                    DoChangePriceSelected();
                    break;
                case TouchLineEditAction.ChangeNote:
                    DoChangeNoteSelected();
                    break;
                case TouchLineEditAction.ChangeDiscount:
                    DoChangeLineDiscountSelected();
                    break;
                case TouchLineEditAction.TransferItem:
                    DoTransferSelectedItem();
                    break;
                case TouchLineEditAction.ReprintCupLabel:
                    ReprintSelectedCupLabel();
                    break;
            }
        }

        private void DoOpenSearchDialog()
        {
            string priceLevelId = _table != null ? _table.AreaPriceLevelId : "1";
            ServiceMenuItem picked = TouchSearchItemDialog.Ask(this, _allItems, priceLevelId, _canViewPrice, SuppressPopup);
            if (picked != null)
                HandleItemTapped(picked);
        }

        private void DoApplyGroupDiscount()
        {
            if (_bill == null || _table == null)
                return;
            if (!_canViewPrice)
            {
                ShowWarning(ServiceOrderConstants.NoPermission);
                return;
            }
            GroupDiscountInput input = TouchGroupDiscountDialog.Ask(this, SuppressPopup);
            if (input == null)
                return;
            ServiceOpResult res = ExecuteWithReLogin(
                overrideUser => _service.ApplyGroupDiscount(_bill.Id, _table.Id, input, overrideUser),
                "Giảm giá mặt hàng");
            ApplyMutationResult(res, null);
        }

        private void DoCancelBill()
        {
            if (_bill == null || _table == null)
            {
                ShowWarning(ServiceOrderConstants.SelectTableFirst);
                return;
            }

            UserSession authSession = ResolvePermissionSession(ServiceOrderConstants.FuncHuyHoaDon, "Hủy hóa đơn");
            if (authSession == null)
                return;

            string earlyBlock = TableTransferRules.CheckEarlyCancelBillBlock(
                _bill, ServerClock.Now, SystemConfig.ThoiGianChoPhepHuyBill);
            if (earlyBlock != null)
            {
                ShowWarning(earlyBlock);
                return;
            }

            string reason = "";
            if (CancelReasonOverrideForTest != null)
            {
                string r = CancelReasonOverrideForTest();
                if (r == null)
                    return;
                reason = r;
            }
            else if (ServiceOrderItemRules.RequiresCancelBillReason())
            {
                if (TouchTextPromptDialog.PromptOverrideForTest != null || !SuppressPopup)
                {
                    reason = TouchTextPromptDialog.Ask(
                        this,
                        "LÝ DO HỦY HÓA ĐƠN",
                        "Nhập lý do hủy hóa đơn trên bàn '" + _table.Name + "':",
                        "",
                        true,
                        SuppressPopup);
                    if (string.IsNullOrWhiteSpace(reason))
                        return;
                }
            }
            else if (TouchConfirmDialog.ConfirmOverrideForTest != null || !SuppressPopup)
            {
                if (!TouchConfirmDialog.Ask(this, "HỦY HÓA ĐƠN", ServiceTransferConstants.CancelTableConfirm(_table.Name), SuppressPopup))
                    return;
                reason = ServiceTransferConstants.CancelDefaultReason;
            }
            else
            {
                reason = ServiceTransferConstants.CancelDefaultReason;
            }

            TableTransferResult res = _service.CancelBill(new CancelBillRequest
            {
                BillId = _bill.Id,
                TableId = _table.Id,
                Reason = reason
            }, authSession);
            LastTransferResultForTest = res;

            if (!res.Ok)
            {
                ShowWarning(res.ErrorMessage);
                return;
            }

            string kitchenError = _kitchenPrintCoordinator.PrintCancelledBill(
                this, _service, _session, res.KitchenSnapshot, KitchenPrinterStoreForTest,
                DefaultWindowsPrinterForTest, PrintOutputHandlerForTest, KitchenTemplateOverrideForTest);
            if (kitchenError != null)
                ShowWarning(kitchenError);

            if (TryReturnToCounterAfterCancel())
                return;

            BillCancelled = true;
            _bill = null;
            _selectedLineId = null;
            StopAndUnlock();
            DialogResult = DialogResult.OK;
            Close();
        }

        private void DoKitchenPrint(bool autoPrint)
        {
            string defPrinter = DefaultWindowsPrinterForTest != null
                ? DefaultWindowsPrinterForTest
                : (KitchenPrinterStoreForTest != null ? "" : null);
            _kitchenPrintCoordinator.RunKitchenPrint(
                this, _btnKitchen, _service, _session, _bill != null ? _bill.Id : null, _table != null,
                autoPrint, SuppressPopup, KitchenPrinterStoreForTest, PrintOutputHandlerForTest,
                KitchenTemplateOverrideForTest, ShowWarning, delegate (string msg) { LastPrintMessageForTest = msg; },
                delegate (KitchenPrintPlan plan, IList<string> installedPrinters)
                {
                    using (var dlg = new TouchKitchenPrintDialog(_service, _session, _bill.Id, installedPrinters, SuppressPopup, defPrinter))
                    {
                        dlg.PrintOutputHandlerForTest = PrintOutputHandlerForTest;
                        dlg.TemplateOverrideForTest = KitchenTemplateOverrideForTest;
                        dlg.ShowDialog(this);
                        return dlg.PrintedSuccessfully;
                    }
                },
                null,
                DefaultWindowsPrinterForTest);
        }

        private void TryAutoKitchenPrint()
        {
            if (_previewMode || !KitchenPrintCoordinator.IsAutoPrintEnabled())
                return;
            if (_bill == null || _table == null || string.IsNullOrEmpty(_bill.Id) || _bill.PaidFlag != 0)
                return;

            IList<string> errors = null;
            _kitchenPrintCoordinator.RunKitchenPrint(
                this, _btnKitchen, _service, _session, _bill.Id, true, true, SuppressPopup,
                KitchenPrinterStoreForTest, PrintOutputHandlerForTest, KitchenTemplateOverrideForTest,
                null, delegate (string msg) { LastPrintMessageForTest = msg; }, null,
                delegate (IList<string> errs) { errors = errs; }, DefaultWindowsPrinterForTest);

            if (errors == null || errors.Count == 0)
                return;

            LastAutoKitchenErrorForTest = string.Join(Environment.NewLine, new List<string>(errors).ToArray());
            AutoKitchenErrorDialogCountForTest++;
            IList<string> installed = KitchenPrinterStoreForTest != null
                ? KitchenPrinterStoreForTest.GetInstalledPrinters()
                : KitchenPrintCoordinator.LoadInstalledPrinters();
            if (KitchenErrorDialogOverrideForTest != null)
            {
                KitchenErrorDialogOverrideForTest(_bill.Id, installed);
                return;
            }
            if (SuppressPopup)
                return;
            string defPrn = DefaultWindowsPrinterForTest != null ? DefaultWindowsPrinterForTest : (KitchenPrinterStoreForTest != null ? "" : null);
            using (var dlg = new TouchKitchenPrintDialog(_service, _session, _bill.Id, installed, SuppressPopup, defPrn))
            {
                dlg.PrintOutputHandlerForTest = PrintOutputHandlerForTest;
                dlg.TemplateOverrideForTest = KitchenTemplateOverrideForTest;
                dlg.ShowDialog(this);
            }
        }

        private bool TryObtainReducePassword(string subtitle, out string password)
        {
            return TouchReducePasswordDialog.TryObtain(this, subtitle, SuppressPopup, ShowWarning, out password);
        }

        private ServiceOpResult ExecuteWithReLogin(Func<UserSession, ServiceOpResult> action, string title)
        {
            ServiceOpResult res = action(null);
            if (res.NeedsReLogin)
            {
                UserSession verified = ReLoginOverrideForTest != null
                    ? ReLoginOverrideForTest(res.RequiredFunctionId, title)
                    : TouchReLoginDialog.Ask(this, _session.DatabasePath, res.RequiredFunctionId, title, SuppressPopup);
                if (verified != null)
                    res = action(verified);
            }
            return res;
        }

        private UserSession ResolvePermissionSession(string functionId, string actionTitle)
        {
            if (TableService.HasFunction(_session, functionId))
                return _session;
            UserSession verified = ReLoginOverrideForTest != null
                ? ReLoginOverrideForTest(functionId, actionTitle)
                : TouchReLoginDialog.Ask(this, _session.DatabasePath, functionId, actionTitle, SuppressPopup);
            if (verified != null)
                return verified;
            if (SuppressPopup && ReLoginOverrideForTest == null)
                ShowWarning(ServiceOrderConstants.NoPermission);
            return null;
        }

        private void ApplyMutationResult(ServiceOpResult res, string keepSelectedLineId)
        {
            if (res == null)
                return;
            if (!res.Ok)
            {
                ShowWarning(res.ErrorMessage);
                return;
            }
            _bill = res.Bill;
            _selectedLineId = keepSelectedLineId;
            RenderBill();
            NotifyPoleDisplayBillTotal();
            if (!string.IsNullOrEmpty(res.PromotionWarning))
                ShowWarning(res.PromotionWarning);
        }
    }
}
