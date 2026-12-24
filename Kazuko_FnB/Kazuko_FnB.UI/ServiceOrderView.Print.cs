using System;
using System.Collections.Generic;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.UI.Controls;
using Kazuko_FnB.UI.Dialogs;
using Kazuko_FnB.UI.Printing;

namespace Kazuko_FnB.UI
{
    /// <summary>
    /// Phần in hóa đơn thanh toán, in tạm tính, in lại bill và in bếp/chế biến của <see cref="ServiceOrderView"/> (patch sddv-d).
    /// Toàn bộ dữ liệu in đọc lại từ CSDL qua <see cref="TableService"/>; khóa bấm hai lần qua coordinator;
    /// hỗ trợ tiêm IPrintOutputHandler &amp; IKitchenPrinterStore để selftest kiểm đủ hành vi không cần máy in thật.
    /// </summary>
    internal sealed partial class ServiceOrderView
    {
        private readonly FlatButton _btnTempPrint = new FlatButton { Text = "In tạm tính" };
        private readonly ServiceInvoicePrintCoordinator _invoicePrintCoordinator = new ServiceInvoicePrintCoordinator();
        private readonly KitchenPrintCoordinator _kitchenPrintCoordinator = new KitchenPrintCoordinator();
        private string _lastPaidBillId;

        internal FlatButton TempPrintButtonForTest { get { return _btnTempPrint; } }
        internal FlatButton StatsButtonForTest { get { return _btnStats; } }
        internal string LastPaidBillIdForTest
        {
            get { return _lastPaidBillId; }
            set { _lastPaidBillId = value; }
        }
        internal string LastPrintMessageForTest { get; private set; }
        internal IPrintOutputHandler PrintOutputHandlerForTest { get; set; }
        internal Func<IWin32Window, IList<PrintTemplateRecord>, PrintSelectionResult> PrintTemplatePickerForTest { get; set; }
        internal Func<string, List<PrintTemplateRecord>> PrintTemplateLoaderForTest { get; set; }
        internal IKitchenPrinterStore KitchenPrinterStoreForTest { get; set; }
        internal string DefaultWindowsPrinterForTest { get; set; }
        internal Func<PrintTemplateRecord> KitchenTemplateOverrideForTest { get; set; }

        // In tạm tính nằm ở menu "Khác ▾" (ServiceOrderView.ActionColumn.cs); mục ẩn khi thiếu quyền xem giá.
        private void InitPrintControls(float s)
        {
            _btnTempPrint.Visible = _canViewPrice;
        }

        private void DoTempPrint()
        {
            if (!_canViewPrice)
                return;
            if (_currentBill == null || _currentTable == null)
            {
                ShowWarning(ServiceOrderConstants.SelectTableFirst);
                return;
            }
            if (_invoicePrintCoordinator.IsBusy)
                return;

            TempPrintPrepareResult prep = _service.PrepareAndRecordTempPrint(_currentBill.Id, _currentTable.Id, null);
            if (prep.NeedsReLogin && !SuppressPopup)
            {
                using (var dlg = new ServiceReLoginDialog(_session.DatabasePath, prep.RequiredFunctionId, "In tạm tính"))
                {
                    if (dlg.ShowDialog(this) != DialogResult.OK || dlg.VerifiedSession == null)
                        return;
                    prep = _service.PrepareAndRecordTempPrint(_currentBill.Id, _currentTable.Id, dlg.VerifiedSession);
                }
            }
            if (!prep.Ok)
            {
                ShowWarning(prep.ErrorMessage);
                return;
            }

            // Bàn chuyển ngay sang trạng thái "Đã in tạm tính" (ResolveTableStatus theo SOLANINTAMTINH > 0).
            string billId = _currentBill.Id;
            ReloadCurrentBillAndTable();

            IKitchenPrinterStore store = KitchenPrinterStoreForTest ?? KitchenPrintCoordinator.CreateDefaultPrinterStore();
            _invoicePrintCoordinator.PrintTempBill(
                this,
                _btnTempPrint,
                _session.DatabasePath,
                _session,
                prep.Document,
                store,
                PrintOutputHandlerForTest,
                PrintTemplatePickerForTest,
                PrintTemplateLoaderForTest,
                delegate (string msg) { LastPrintMessageForTest = msg; });

            if (_invoicePrintCoordinator.UndoTempPrintIfNoOutput(
                this, _service, billId, prep, PrintOutputHandlerForTest,
                delegate (string msg) { LastPrintMessageForTest = msg; }))
                ReloadCurrentBillAndTable();
        }

        private void ReloadCurrentBillAndTable()
        {
            if (_currentBill == null || _currentTable == null)
                return;
            _currentBill = _service.LoadBill(_currentBill.Id);
            _tableMap.ReloadAll();
            _currentTable = _tableMap.FindTable(_currentTable.Id);
            if (_currentTable != null)
                _tableMap.SelectTableVisual(_currentTable.Id);
            RenderCurrentBill();
        }

        private void DoReprintBill()
        {
            if (_invoicePrintCoordinator.IsBusy)
                return;

            string targetBillId = !string.IsNullOrEmpty(_lastPaidBillId)
                ? _lastPaidBillId
                : _service.FindLatestPaidBillId(_currentTable != null ? _currentTable.Id : null);

            TempPrintPrepareResult prep = _service.PrepareReprintPaidBill(targetBillId, null);
            if (prep.NeedsReLogin && !SuppressPopup)
            {
                using (var dlg = new ServiceReLoginDialog(_session.DatabasePath, prep.RequiredFunctionId, "In lại bill"))
                {
                    if (dlg.ShowDialog(this) != DialogResult.OK || dlg.VerifiedSession == null)
                        return;
                    prep = _service.PrepareReprintPaidBill(targetBillId, dlg.VerifiedSession);
                }
            }
            if (!prep.Ok)
            {
                ShowWarning(prep.ErrorMessage);
                return;
            }

            IKitchenPrinterStore store = KitchenPrinterStoreForTest ?? KitchenPrintCoordinator.CreateDefaultPrinterStore();
            _invoicePrintCoordinator.ReprintPaidBill(
                this,
                _btnReprint,
                _session.DatabasePath,
                _session,
                prep.Document,
                store,
                PrintOutputHandlerForTest,
                PrintTemplatePickerForTest,
                PrintTemplateLoaderForTest,
                delegate (string msg) { LastPrintMessageForTest = msg; });
        }

        internal bool DoPrintAfterPayment(PaymentExecutionResult result)
        {
            if (result == null || !result.Ok)
                return false;
            if (!string.IsNullOrEmpty(result.PrimaryBillId))
                _lastPaidBillId = result.PrimaryBillId;
            return _invoicePrintCoordinator.PrintPaidBills(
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
        }

        private void DoKitchenPrint(bool autoPrint)
        {
            if (!autoPrint)
                StopAutoKitchenPrint();

            string defPrinter = DefaultWindowsPrinterForTest != null
                ? DefaultWindowsPrinterForTest
                : (KitchenPrinterStoreForTest != null ? "" : null);

            _kitchenPrintCoordinator.RunKitchenPrint(
                this,
                _btnKitchenPrint,
                _service,
                _session,
                _currentBill != null ? _currentBill.Id : null,
                _currentTable != null,
                autoPrint,
                SuppressPopup,
                KitchenPrinterStoreForTest,
                PrintOutputHandlerForTest,
                KitchenTemplateOverrideForTest,
                ShowWarning,
                delegate (string msg) { LastPrintMessageForTest = msg; },
                delegate (KitchenPrintPlan plan, IList<string> installedPrinters)
                {
                    using (var dlg = new KitchenPrintDialog(_service, _session, _currentBill.Id, installedPrinters, false, defPrinter))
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
    }
}
