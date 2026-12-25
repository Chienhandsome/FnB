using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Controls;
using Kazuko_FnB.UI.MilkTea;
using Kazuko_FnB.UI.Printing;

namespace Kazuko_FnB.UI
{
    /// <summary>
    /// Chế độ "Bán tại quầy" trên màn Desktop (<see cref="ServiceOrderView"/>, docs/specs/kivaro-tra-sua/giao-dien.md §2, nghiep-vu.md §7):
    /// - Nút "Bán tại quầy" / "Đơn mới" và "Đơn đang chờ (n)" đặt cạnh sơ đồ bàn (chỉ hiện trên bản trà sữa).
    /// - Vào đơn mới CHƯA tạo hóa đơn (D5); chọn món đầu tiên mới gọi <see cref="TableService.OpenCounterOrderWithItem"/>.
    /// - Tiêu đề đơn hiện "Đơn #027" thay tên bàn; thanh toán gửi bếp &amp; in tem phần chưa gửi trước (lỗi hỏi mặc định Không), xong tự về đơn mới.
    /// </summary>
    internal sealed partial class ServiceOrderView
    {
        public const string CounterMenuId = CounterOrderConstants.CounterMenuId;

        private Panel _counterBar;
        private FlatButton _btnCounterNew;
        private FlatButton _btnCounterWaiting;
        private Label _lblCounterBanner;
        private bool _counterMode;
        private int _counterWaitingCount;
        private int _baseHeaderHeight;
        private bool _counterBannerShown;
        private bool _hadBillOnLastRender;
        private bool _hadCounterBillOnLastRender;

        internal bool IsCounterModeForTest { get { return _counterMode; } }
        internal ServiceTableInfo CurrentTableForTest { get { return _currentTable; } }
        internal FlatButton CounterNewButtonForTest { get { return _btnCounterNew; } }
        internal FlatButton CounterWaitingButtonForTest { get { return _btnCounterWaiting; } }
        internal Label CounterBannerLabelForTest { get { return _lblCounterBanner; } }
        internal TextBox BillNoBoxForTest { get { return _txtBillNo; } }
        internal Func<string, bool> ConfirmPayAfterKitchenErrorOverrideForTest { get; set; }
        internal void OpenPaidBillFromStatsForTest(string billId) { OpenPaidBillFromStats(billId); }
        internal void ApplyRemoteTableChangedForTest(string tableId) { ApplyRemoteTableChanged(tableId); }

        /// <summary>Tạo sẵn màn Sử dụng dịch vụ mở thẳng chế độ Bán tại quầy (chưa sinh hóa đơn).</summary>
        public static ServiceOrderView CreateInCounterMode(UserSession session)
        {
            var view = new ServiceOrderView(session);
            view.EnterCounterMode();
            return view;
        }

        private void InitCounterBar(float s)
        {
            _counterBar = new Panel
            {
                Dock = DockStyle.Top,
                Height = (int)(42 * s),
                Padding = new Padding((int)(6 * s), (int)(5 * s), (int)(6 * s), (int)(5 * s)),
                Visible = IsMilkTeaEnabled
            };

            _btnCounterNew = new FlatButton
            {
                Text = "Bán tại quầy",
                Tag = "primary",
                Font = _headingFont,
                Height = (int)(32 * s),
                Radius = (int)(6 * s)
            };
            _btnCounterNew.Click += delegate { EnterCounterMode(); };

            _btnCounterWaiting = new FlatButton
            {
                Text = "Đơn đang chờ (0)",
                Font = _bodyFont,
                Height = (int)(32 * s),
                Radius = (int)(6 * s)
            };
            _btnCounterWaiting.Click += delegate { OpenCounterWaitingOrders(); };

            _counterBar.Controls.Add(_btnCounterNew);
            _counterBar.Controls.Add(_btnCounterWaiting);
            _counterBar.SizeChanged += delegate { LayoutCounterBarButtons(); };
            _mainSplit.Panel1.Controls.Add(_counterBar);
            _tableMap.BringToFront();

            _baseHeaderHeight = _headerPanel.Height;
            _lblCounterBanner = new Label
            {
                Dock = DockStyle.Top,
                Height = (int)(26 * s),
                Font = _headingFont,
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding((int)(8 * s), 0, (int)(8 * s), 0),
                UseMnemonic = false,
                Visible = false
            };
            _headerPanel.Controls.Add(_lblCounterBanner);
            if (_headerGrid != null)
                _headerGrid.BringToFront();

            LayoutCounterBarButtons();
        }

        private void LayoutCounterBarButtons()
        {
            if (_counterBar == null || _btnCounterNew == null || _btnCounterWaiting == null)
                return;
            float s = DeviceDpi / 96f;
            int padX = _counterBar.Padding.Left;
            int padY = _counterBar.Padding.Top;
            int gap = (int)(6 * s);
            int availW = Math.Max(120, _counterBar.ClientSize.Width - padX * 2 - gap);
            int h = Math.Max(26, _counterBar.ClientSize.Height - padY * 2);
            int leftW = availW * 48 / 100;
            int rightW = Math.Max(60, availW - leftW);
            _btnCounterNew.SetBounds(padX, padY, leftW, h);
            _btnCounterWaiting.SetBounds(padX + leftW + gap, padY, rightW, h);
        }

        /// <summary>Vào chế độ Bán tại quầy — đơn mới trống (KHÔNG sinh hóa đơn trong CSDL).</summary>
        public void EnterCounterMode()
        {
            if (!IsMilkTeaEnabled)
                return;

            FlushAutoKitchenPrintIfPending();
            StopAutoKitchenPrint();
            _lockRenewTimer.Stop();

            if (_currentTable != null)
            {
                try { _service.UnlockTable(_currentTable.Id); } catch { }
            }

            _counterMode = true;
            _currentTable = null;
            _currentBill = null;
            _tableMap.SelectTableVisual(null);
            _menuPicker.SetPriceLevel(ResolveActivePriceLevelId());

            if (_counterBar != null)
                _counterBar.Visible = true;
            RefreshCounterWaitingCount();
            RenderCurrentBill();
            _menuPicker.FocusSearch();
        }

        private void ExitCounterMode()
        {
            if (!_counterMode)
                return;
            _counterMode = false;
            UpdateCounterHeaderDisplay();
        }

        /// <summary>
        /// Đồng bộ trạng thái quầy ở đầu <see cref="RenderCurrentBill"/>:
        /// cập nhật _counterMode theo đơn đang hiện, nạp lại _currentTable cho đơn quầy khi bị FindTable trả null,
        /// và làm mới số đơn chờ khi đơn vừa mất/rời quầy (không đọc CSDL thừa ở mỗi lần vẽ).
        /// </summary>
        private void SyncCounterContext()
        {
            if (!IsMilkTeaEnabled)
                return;

            bool hadBill = _hadBillOnLastRender;
            bool hadCounterBill = _hadCounterBillOnLastRender;

            if (_currentBill != null)
            {
                bool isOpenCounter = _currentBill.PaidFlag == 0 && TableService.IsCounterArea(_currentBill.AreaId);
                _counterMode = isOpenCounter;
                if (isOpenCounter
                    && !string.IsNullOrEmpty(_currentBill.TableId)
                    && (_currentTable == null || !string.Equals(_currentTable.Id, _currentBill.TableId, StringComparison.Ordinal)))
                {
                    _currentTable = _service.LoadCounterTable(_currentBill.TableId);
                }
                _hadBillOnLastRender = true;
                _hadCounterBillOnLastRender = isOpenCounter;
                if (hadCounterBill && !isOpenCounter)
                    RefreshCounterWaitingCount();
            }
            else
            {
                if (_counterMode && _currentTable != null && TableService.IsCounterArea(_currentTable.AreaId))
                {
                    _currentTable = null;
                    _lockRenewTimer.Stop();
                }
                _hadBillOnLastRender = false;
                _hadCounterBillOnLastRender = false;
                if (hadBill || hadCounterBill)
                    RefreshCounterWaitingCount();
            }
        }

        private bool IsReadyToAddItem()
        {
            if (_currentBill != null)
                return _currentBill.PaidFlag == 0 && _currentTable != null;
            return _counterMode && IsMilkTeaEnabled;
        }

        private bool IsCurrentOrderCounter()
        {
            if (!IsMilkTeaEnabled)
                return false;
            if (_currentBill != null)
                return _currentBill.PaidFlag == 0 && TableService.IsCounterArea(_currentBill.AreaId);
            return _counterMode;
        }

        private string ResolveActivePriceLevelId()
        {
            if (_currentTable != null && !string.IsNullOrEmpty(_currentTable.AreaPriceLevelId))
                return _currentTable.AreaPriceLevelId;
            if (_counterMode && IsMilkTeaEnabled)
                return _service.GetCounterPriceLevelId();
            return "1";
        }

        private ServiceOpResult ExecuteAddOrOpenCounterNormalItem(
            string productId,
            decimal qty,
            decimal? customPrice,
            string customName,
            string customUnitId)
        {
            if (_counterMode && IsMilkTeaEnabled && _currentBill == null)
            {
                ServiceOpResult res = _service.OpenCounterOrderWithItem(productId, qty, customPrice, customName, customUnitId);
                if (res != null && res.Ok && res.Bill != null)
                {
                    _currentTable = _service.LoadCounterTable(res.Bill.TableId);
                    if (SystemConfig.HeThongChayNhieuMayTram)
                        _lockRenewTimer.Start();
                    RefreshCounterWaitingCount();
                }
                return res;
            }
            if (_currentBill == null || _currentBill.PaidFlag != 0 || _currentTable == null)
                return ServiceOpResult.Fail(ServiceOrderConstants.SelectTableFirst);
            return _service.AddItem(_currentBill.Id, _currentTable.Id, productId, qty, customPrice, customName, customUnitId);
        }

        private ServiceOpResult ExecuteAddOrOpenCounterCup(MilkTeaCupChoice choice)
        {
            if (_counterMode && IsMilkTeaEnabled && _currentBill == null)
            {
                ServiceOpResult res = _service.OpenCounterOrderWithItem(choice);
                if (res != null && res.Ok && res.Bill != null)
                {
                    _currentTable = _service.LoadCounterTable(res.Bill.TableId);
                    if (SystemConfig.HeThongChayNhieuMayTram)
                        _lockRenewTimer.Start();
                    RefreshCounterWaitingCount();
                }
                return res;
            }
            if (_currentBill == null || _currentBill.PaidFlag != 0 || _currentTable == null)
                return ServiceOpResult.Fail(ServiceOrderConstants.SelectTableFirst);
            return _service.AddCup(_currentBill.Id, _currentTable.Id, choice);
        }

        internal void RefreshCounterWaitingCount()
        {
            if (_counterBar != null)
                _counterBar.Visible = IsMilkTeaEnabled;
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

            CounterOpenOrder picked = CounterWaitingOrdersDialog.Ask(this, _service, SuppressPopup);
            if (picked == null)
            {
                RefreshCounterWaitingCount();
                return;
            }

            FlushAutoKitchenPrintIfPending();
            string prevId = _currentTable != null ? _currentTable.Id : null;
            ServiceOpResult sel = _service.SelectTable(picked.TableId, prevId);
            if (!sel.Ok)
            {
                ShowWarning(sel.ErrorMessage);
                RefreshCounterWaitingCount();
                return;
            }
            if (sel.Bill == null)
            {
                ShowWarning("Đơn này đã thanh toán hoặc đã bị hủy.");
                RefreshCounterWaitingCount();
                return;
            }

            _counterMode = true;
            _currentTable = _service.LoadCounterTable(picked.TableId);
            _currentBill = sel.Bill;
            _tableMap.SelectTableVisual(null);
            _menuPicker.SetPriceLevel(ResolveActivePriceLevelId());

            if (SystemConfig.HeThongChayNhieuMayTram)
                _lockRenewTimer.Start();
            else
                _lockRenewTimer.Stop();

            RefreshCounterWaitingCount();
            RenderCurrentBill();
            if (!string.IsNullOrEmpty(sel.PromotionWarning))
                ShowWarning(sel.PromotionWarning);
        }

        /// <summary>
        /// Trước khi thanh toán đơn tại quầy: gửi bếp và in tem cho các ly/món chưa gửi bằng đúng luồng in bếp có sẵn.
        /// Nếu in lỗi: hỏi "Chưa in được cho bếp. Vẫn thanh toán?" (mặc định Không).
        /// </summary>
        private bool EnsureCounterKitchenSentBeforePay()
        {
            if (!IsCurrentOrderCounter() || _currentBill == null || string.IsNullOrEmpty(_currentBill.Id))
                return true;

            StopAutoKitchenPrint();

            _kitchenPrintCoordinator.MilkTeaLabelsEnabledOverrideForTest = IsMilkTeaEnabled;
            _kitchenPrintCoordinator.LabelPrinterOverrideForTest = CupLabelPrinterOverrideForTest;

            IList<string> installed = KitchenPrinterStoreForTest != null
                ? KitchenPrinterStoreForTest.GetInstalledPrinters()
                : KitchenPrintCoordinator.LoadInstalledPrinters();
            string defPrinter = DefaultWindowsPrinterForTest != null
                ? DefaultWindowsPrinterForTest
                : (KitchenPrinterStoreForTest != null ? "" : KitchenPrintCoordinator.GetDefaultWindowsPrinter());

            KitchenPrintPlan plan = _service.BuildKitchenPrintPlan(_currentBill.Id, installed, defPrinter);
            if (!plan.Ok)
            {
                if (plan.NoItemsToPrint
                    || string.Equals(plan.ErrorMessage, ServicePrintConstants.KitchenFeatureDisabled, StringComparison.Ordinal))
                    return true;
                LastPrintMessageForTest = plan.ErrorMessage;
                return ConfirmProceedPaymentAfterKitchenError();
            }

            bool allOk = _kitchenPrintCoordinator.ExecuteBatches(
                this,
                _btnPay,
                _service,
                _session.DatabasePath,
                _session,
                plan,
                true,
                PrintOutputHandlerForTest,
                KitchenTemplateOverrideForTest,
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
                return false; // mặc định Không
            return Msg.Confirm(this, text);
        }

        private bool TryResetToNewCounterOrderAfterPayment()
        {
            if (!IsCurrentOrderCounter())
                return false;

            _currentBill = null;
            _currentTable = null;
            _counterMode = true;
            _tableMap.ReloadAll();
            _tableMap.SelectTableVisual(null);
            RefreshCounterWaitingCount();
            RenderCurrentBill();
            _menuPicker.FocusSearch();
            return true;
        }

        private void UpdateCounterHeaderDisplay()
        {
            if (_btnCounterNew != null)
                _btnCounterNew.Text = _counterMode ? "Đơn mới" : "Bán tại quầy";

            bool showCounterTitle = IsCurrentOrderCounter();
            if (_lblCounterBanner != null)
            {
                if (showCounterTitle)
                {
                    _lblCounterBanner.Text = _currentBill == null
                        ? "BÁN TẠI QUẦY  •  Đơn mới (chọn món để mở đơn)"
                        : "BÁN TẠI QUẦY  •  " + TableService.FormatCounterOrderTitle(_currentBill.Name);
                    _lblCounterBanner.Visible = true;
                }
                else
                {
                    _lblCounterBanner.Visible = false;
                }

                if (_baseHeaderHeight > 0 && _counterBannerShown != showCounterTitle)
                {
                    _counterBannerShown = showCounterTitle;
                    _headerPanel.Height = showCounterTitle
                        ? _baseHeaderHeight + _lblCounterBanner.Height
                        : _baseHeaderHeight;
                }
            }

            if (showCounterTitle)
            {
                _txtBillNo.Text = _currentBill == null
                    ? "Đơn mới"
                    : TableService.FormatCounterOrderTitle(_currentBill.Name);
            }
        }

        private void UpdateCounterControlStates()
        {
            if (!_counterMode || !IsMilkTeaEnabled)
                return;
            bool hasBill = _currentBill != null && _currentBill.PaidFlag == 0;
            _btnStart.Enabled = false;
            if (!hasBill && _currentBill == null)
                _btnAdd.Enabled = true;
        }

        private void ApplyCounterTheme(ThemeTokens t)
        {
            if (t == null)
                return;
            if (_counterBar != null)
            {
                _counterBar.BackColor = t.Surface;
                if (_btnCounterNew != null)
                {
                    _btnCounterNew.SurfaceColor = t.Surface;
                    _btnCounterNew.Invalidate();
                }
                if (_btnCounterWaiting != null)
                {
                    _btnCounterWaiting.SurfaceColor = t.Surface;
                    _btnCounterWaiting.Invalidate();
                }
            }
            if (_lblCounterBanner != null)
            {
                _lblCounterBanner.BackColor = Draw.Mix(t.Surface, t.Primary, 0.14f);
                _lblCounterBanner.ForeColor = t.Primary;
            }
        }
    }
}
