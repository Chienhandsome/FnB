using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Services.MilkTea;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Printing;

namespace Kazuko_FnB.UI.Touch
{
    /// <summary>Hành động thoát của màn bán tại quầy cảm ứng để bộ điều phối mở Sơ đồ bàn hoặc Menu chính.</summary>
    internal enum TouchCounterExitAction
    {
        None = 0,
        Close = 1,
        OpenTableMap = 2,
        Logout = 3
    }

    /// <summary>
    /// Chế độ "Bán tại quầy" trên màn gọi món cảm ứng (<see cref="TouchOrderForm"/>, Kivaro Trà Sữa đợt 4):
    /// - Tách hai khái niệm: "_counterSession" (màn mở từ quầy: giữ dải nút trên, thanh toán/hủy xong về đơn mới)
    ///   và <see cref="IsCurrentOrderCounter"/> (đơn đang hiện là đơn quầy: tiêu đề "Đơn #...", gửi bếp &amp; tem trước trả tiền).
    /// - Vào đơn mới CHƯA tạo hóa đơn (D5); chạm món đầu tiên mới mở đơn + thêm món trong một giao dịch.
    /// </summary>
    internal sealed partial class TouchOrderForm
    {
        private bool _counterSession;
        private int _counterWaitingCount;
        private bool _adjustingCounterLayout;
        private bool _hadBillOnLastRender;
        private bool _hadCounterBillOnLastRender;
        private Panel _counterTopBar;
        private TouchButton _btnCounterNew;
        private TouchButton _btnCounterWaiting;
        private TouchButton _btnCounterTableMap;
        private Label _lblCounterTitle;
        private Font _counterBarFont;

        public TouchCounterExitAction CounterExitAction { get; private set; }

        internal bool IsCounterModeForTest { get { return _counterSession; } }
        internal bool IsCurrentOrderCounterForTest { get { return IsCurrentOrderCounter(); } }
        internal Panel CounterTopBarForTest { get { return _counterTopBar; } }
        internal TouchButton CounterNewButtonForTest { get { return _btnCounterNew; } }
        internal TouchButton CounterWaitingButtonForTest { get { return _btnCounterWaiting; } }
        internal TouchButton CounterTableMapButtonForTest { get { return _btnCounterTableMap; } }
        internal Label CounterTitleLabelForTest { get { return _lblCounterTitle; } }
        internal Label TableHeaderLabelForTest { get { return _lblTable; } }
        internal Label BillNoHeaderLabelForTest { get { return _lblBillNo; } }
        internal Panel TotalsPanelForTest { get { return _totalsPanel; } }
        internal Control[] CounterBodyColumnsForTest { get { return new Control[] { _leftCol, _billCol, _groupCol, _itemCol }; } }
        internal Func<string, bool> ConfirmPayAfterKitchenErrorOverrideForTest { get; set; }
        internal void ClearTableAndRenderForTest() { _table = null; RenderBill(); }

        /// <summary>Mở thẳng màn gọi món cảm ứng ở chế độ Bán tại quầy — chưa tạo hóa đơn (D5).</summary>
        public static TouchOrderForm CreateCounterOrderForm(
            UserSession session,
            TableService service = null,
            bool? milkTeaEnabledOverride = null)
        {
            var form = new TouchOrderForm(session, service ?? new TableService(session), null, null);
            if (milkTeaEnabledOverride.HasValue)
            {
                form.MilkTeaEnabledOverrideForTest = milkTeaEnabledOverride.Value;
                if (milkTeaEnabledOverride.Value != MilkTeaService.IsMilkTeaEdition)
                    form.LoadCatalog();
            }
            form.EnterCounterMode();
            return form;
        }

        /// <summary>Vào đơn mới trống tại quầy — KHÔNG tạo hóa đơn trong CSDL.</summary>
        public void EnterCounterMode()
        {
            if (!IsMilkTeaEnabled)
                return;

            if (_bill != null && _table != null)
                TryAutoKitchenPrint();

            StopAndUnlock();
            _counterSession = true;
            _table = null;
            _bill = null;
            _selectedLineId = null;
            _unlocked = false;
            BillPaid = false;

            EnsureCounterTopBarBuilt();
            _counterTopBar.Visible = true;
            RefreshCounterWaitingCount();
            RenderItems(false);
            RenderBill();
        }

        private void SwitchCounterToTableMap()
        {
            ClearLineSelection();
            TryAutoKitchenPrint();
            CounterExitAction = TouchCounterExitAction.OpenTableMap;
            DialogResult = DialogResult.Cancel;
            Close();
        }

        /// <summary>
        /// Đồng bộ ở đầu <see cref="RenderBill"/>: nếu _table bị null hoặc lệch bàn trong khi _bill là đơn quầy chưa thanh toán
        /// thì nạp lại chỗ bằng <see cref="TableService.LoadCounterTable"/>; cập nhật số đơn chờ khi đơn vừa rời quầy.
        /// Không xóa _counterSession (màn mở từ quầy vẫn giữ dải nút trên và về đơn mới sau khi trả tiền).
        /// </summary>
        private void SyncCounterContext()
        {
            if (!IsMilkTeaEnabled)
                return;

            bool hadBill = _hadBillOnLastRender;
            bool hadCounterBill = _hadCounterBillOnLastRender;

            if (_bill != null)
            {
                bool isOpenCounter = _bill.PaidFlag == 0 && TableService.IsCounterArea(_bill.AreaId);
                if (isOpenCounter
                    && !string.IsNullOrEmpty(_bill.TableId)
                    && (_table == null || !string.Equals(_table.Id, _bill.TableId, StringComparison.Ordinal)))
                {
                    _table = _service.LoadCounterTable(_bill.TableId);
                }
                _hadBillOnLastRender = true;
                _hadCounterBillOnLastRender = isOpenCounter;
                if (hadCounterBill && !isOpenCounter)
                    RefreshCounterWaitingCount();
            }
            else
            {
                if (_counterSession && _table != null && TableService.IsCounterArea(_table.AreaId))
                    _table = null;
                _hadBillOnLastRender = false;
                _hadCounterBillOnLastRender = false;
                if (hadBill || hadCounterBill)
                    RefreshCounterWaitingCount();
            }
        }

        private bool IsReadyToAddItem()
        {
            if (_bill != null)
                return _bill.PaidFlag == 0 && _table != null;
            return _counterSession && IsMilkTeaEnabled && _table == null;
        }

        private bool IsCurrentOrderCounter()
        {
            if (!IsMilkTeaEnabled)
                return false;
            if (_bill != null)
                return _bill.PaidFlag == 0 && TableService.IsCounterArea(_bill.AreaId);
            return _counterSession && _table == null;
        }

        private string ResolveActivePriceLevelId()
        {
            if (_table != null && !string.IsNullOrEmpty(_table.AreaPriceLevelId))
                return _table.AreaPriceLevelId;
            if (_counterSession && IsMilkTeaEnabled)
                return _service.GetCounterPriceLevelId();
            return "1";
        }

        private ServiceOpResult ExecuteAddOrOpenCounterNormalItem(
            string productId,
            decimal qty,
            decimal? customPrice,
            string customName,
            string customUnitId,
            string itemNote)
        {
            if (_counterSession && IsMilkTeaEnabled && _bill == null && _table == null)
            {
                ServiceOpResult res = _service.OpenCounterOrderWithItem(
                    productId, qty, customPrice, customName, customUnitId, itemNote);
                if (res != null && res.Ok && res.Bill != null)
                {
                    _table = _service.LoadCounterTable(res.Bill.TableId);
                    _unlocked = false;
                    if (!_previewMode && SystemConfig.HeThongChayNhieuMayTram)
                        _lockRenewTimer.Start();
                    RefreshCounterWaitingCount();
                }
                return res;
            }
            if (_bill == null || _bill.PaidFlag != 0 || _table == null)
                return ServiceOpResult.Fail(ServiceOrderConstants.SelectTableFirst);
            return _service.AddItem(_bill.Id, _table.Id, productId, qty, customPrice, customName, customUnitId, itemNote);
        }

        private ServiceOpResult ExecuteAddOrOpenCounterCup(MilkTeaCupChoice choice)
        {
            if (_counterSession && IsMilkTeaEnabled && _bill == null && _table == null)
            {
                ServiceOpResult res = _service.OpenCounterOrderWithItem(choice);
                if (res != null && res.Ok && res.Bill != null)
                {
                    _table = _service.LoadCounterTable(res.Bill.TableId);
                    _unlocked = false;
                    if (!_previewMode && SystemConfig.HeThongChayNhieuMayTram)
                        _lockRenewTimer.Start();
                    RefreshCounterWaitingCount();
                }
                return res;
            }
            if (_bill == null || _bill.PaidFlag != 0 || _table == null)
                return ServiceOpResult.Fail(ServiceOrderConstants.SelectTableFirst);
            return _service.AddCup(_bill.Id, _table.Id, choice);
        }

        internal void RefreshCounterWaitingCount()
        {
            if (!IsMilkTeaEnabled || _btnCounterWaiting == null)
                return;
            try
            {
                List<CounterOpenOrder> open = _service.LoadCounterOpenOrders();
                _counterWaitingCount = open != null ? open.Count : 0;
            }
            catch
            {
                _counterWaitingCount = 0;
            }
            _btnCounterWaiting.Text = "Đơn đang chờ (" + _counterWaitingCount + ")";
        }

        internal void OpenCounterWaitingOrders()
        {
            if (!IsMilkTeaEnabled)
                return;

            CounterOpenOrder picked = TouchCounterWaitingOrdersDialog.Ask(this, _service, SuppressPopup);
            if (picked == null)
            {
                RefreshCounterWaitingCount();
                return;
            }

            if (_bill != null && _table != null)
                TryAutoKitchenPrint();

            string prevId = _table != null ? _table.Id : null;
            ServiceOpResult sel = _service.SelectTable(picked.TableId, prevId);
            if (!sel.Ok)
            {
                ShowWarning(sel.ErrorMessage);
                RefreshCounterWaitingCount();
                return;
            }
            if (sel.Bill == null)
            {
                ShowWarning(TouchOpenBillsDialog.BillPaidMessage);
                RefreshCounterWaitingCount();
                return;
            }

            _counterSession = true;
            EnsureCounterTopBarBuilt();
            _counterTopBar.Visible = true;
            _table = _service.LoadCounterTable(picked.TableId);
            _bill = sel.Bill;
            _selectedLineId = null;
            _unlocked = false;
            if (!_previewMode && SystemConfig.HeThongChayNhieuMayTram)
                _lockRenewTimer.Start();

            RefreshCounterWaitingCount();
            RenderItems(false);
            RenderBill();
            if (!string.IsNullOrEmpty(sel.PromotionWarning))
                ShowWarning(sel.PromotionWarning);
        }

        /// <summary>
        /// Trước khi thanh toán đơn tại quầy: gửi bếp &amp; in tem phần chưa gửi bằng đúng luồng in bếp có sẵn.
        /// Nếu in lỗi: hỏi "Chưa in được cho bếp. Vẫn thanh toán?" (mặc định Không).
        /// </summary>
        private bool EnsureCounterKitchenSentBeforePay()
        {
            if (!IsCurrentOrderCounter() || _bill == null || string.IsNullOrEmpty(_bill.Id))
                return true;

            _kitchenPrintCoordinator.MilkTeaLabelsEnabledOverrideForTest = IsMilkTeaEnabled;
            _kitchenPrintCoordinator.LabelPrinterOverrideForTest = CupLabelPrinterOverrideForTest;

            IList<string> installed = KitchenPrinterStoreForTest != null
                ? KitchenPrinterStoreForTest.GetInstalledPrinters()
                : KitchenPrintCoordinator.LoadInstalledPrinters();
            string defPrinter = DefaultWindowsPrinterForTest != null
                ? DefaultWindowsPrinterForTest
                : (KitchenPrinterStoreForTest != null ? "" : KitchenPrintCoordinator.GetDefaultWindowsPrinter());

            KitchenPrintPlan plan = _service.BuildKitchenPrintPlan(_bill.Id, installed, defPrinter);
            if (!plan.Ok)
            {
                if (plan.NoItemsToPrint
                    || string.Equals(plan.ErrorMessage, ServicePrintConstants.KitchenFeatureDisabled, StringComparison.Ordinal))
                    return true;
                LastPrintMessageForTest = plan.ErrorMessage;
                return ConfirmProceedPaymentAfterKitchenError();
            }

            bool allOk = _kitchenPrintCoordinator.ExecuteBatches(
                this, _btnPay, _service, _session.DatabasePath, _session, plan, true,
                PrintOutputHandlerForTest, KitchenTemplateOverrideForTest,
                delegate (string msg) { LastPrintMessageForTest = msg; });

            if (allOk && _kitchenPrintCoordinator.LastErrors.Count == 0)
                return true;

            return ConfirmProceedPaymentAfterKitchenError();
        }

        private bool ConfirmProceedPaymentAfterKitchenError(string prompt = null)
        {
            string text = string.IsNullOrEmpty(prompt) ? CounterOrderConstants.KitchenErrorBeforePayPrompt : prompt;
            if (ConfirmPayAfterKitchenErrorOverrideForTest != null)
                return ConfirmPayAfterKitchenErrorOverrideForTest(text);
            if (SuppressPopup)
                return false;
            return Msg.Confirm(this, text);
        }

        private bool TryResetToNewCounterOrderAfterPayment()
        {
            if (!IsMilkTeaEnabled || (!_counterSession && !IsCurrentOrderCounter()))
                return false;

            BillPaid = true;
            _bill = null;
            _table = null;
            _selectedLineId = null;
            _unlocked = false;
            _counterSession = true;
            EnsureCounterTopBarBuilt();
            _counterTopBar.Visible = true;
            RefreshCounterWaitingCount();
            RenderItems(false);
            RenderBill();
            return true;
        }

        /// <summary>
        /// Sau khi hủy đơn trong màn mở từ quầy (hoặc đơn tại quầy): về "Đơn mới" tại quầy thay vì đóng màn.
        /// </summary>
        internal bool TryReturnToCounterAfterCancel()
        {
            if (!IsMilkTeaEnabled || (!_counterSession && !IsCurrentOrderCounter()))
                return false;

            BillCancelled = true;
            StopAndUnlock();
            _bill = null;
            _table = null;
            _selectedLineId = null;
            _unlocked = false;
            _counterSession = true;
            EnsureCounterTopBarBuilt();
            _counterTopBar.Visible = true;
            RefreshCounterWaitingCount();
            RenderItems(false);
            RenderBill();
            return true;
        }
    }
}
