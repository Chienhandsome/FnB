using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Theme;

namespace Kazuko_FnB.UI.Touch
{
    /// <summary>
    /// Phần Thẻ trả trước (Mốc 2), bố cục cột giữa co giãn theo cấu hình SystemConfig.SuDungTheTraTruoc
    /// và chế độ Preview của <see cref="TouchPaymentDialog"/>.
    /// Không tự điền thẻ gắn hồ sơ khách (chỉ trừ khi thu ngân chạm nút/ô thẻ trả trước).
    /// </summary>
    internal sealed partial class TouchPaymentDialog
    {
        private readonly List<string> _billIds = new List<string>();
        private readonly bool _showPrepaidRow;
        private readonly TouchButton _btnPrepaidCaption = new TouchButton { Text = "THẺ TRẢ TRƯỚC" };
        private readonly TouchButton _btnClearPrepaid = new TouchButton { Text = "Bỏ thẻ", Visible = false };

        private string _prepaidCardId;
        private string _prepaidCardCode = "";
        private decimal _prepaidCardBalance;
        private decimal _prepaidAmount;
        private string _rawPrepaid = "0";

        internal TouchButton PrepaidCaptionButtonForTest { get { return _btnPrepaidCaption; } }
        internal TouchButton PrepaidClearButtonForTest { get { return _btnClearPrepaid; } }
        internal bool PrepaidRowVisibleForTest { get { return _showPrepaidRow; } }
        internal decimal PrepaidAmountForTest { get { return _prepaidAmount; } }
        internal string PrepaidCardIdForTest { get { return _prepaidCardId; } }
        internal decimal PrepaidCardBalanceForTest { get { return _prepaidCardBalance; } }

        public static TouchPaymentDialog CreateForPreview(UserSession session)
        {
            var svc = new TableService(session);
            PaymentDialogContext ctx = null;
            List<ServiceTableInfo> tables = svc.LoadTables();
            ServiceTableInfo busy = tables.Find(t => !string.IsNullOrEmpty(t.ActiveBillId));
            if (busy != null)
            {
                PaymentDialogContext prepared = svc.PreparePayment(busy.ActiveBillId, busy.Id);
                if (prepared != null && prepared.Ok)
                    ctx = prepared;
            }
            if (ctx == null)
            {
                ctx = new PaymentDialogContext
                {
                    Ok = true,
                    PrimaryBillId = "",
                    PrimaryTableId = "",
                    TotalBills = 250000m,
                    TotalDeposit = 0m,
                    ServerDate = ServerClock.Today,
                    InitialCustomerState = new CustomerPaymentState { OldDebt = 0m }
                };
            }
            var dlg = new TouchPaymentDialog(svc, session, ctx, false);
            dlg.SuppressPopup = true;
            dlg.WindowState = FormWindowState.Normal;
            dlg.Size = new Size(1366, 768);
            return dlg;
        }

        public void Preview(string option)
        {
            Size sz;
            if (TouchModeRunner.ParsePreviewSize(option, out sz))
            {
                WindowState = FormWindowState.Normal;
                Size = sz;
                PerformLayout();
            }
        }

        internal static string FormatPrepaidOverBalanceMessage(decimal balance)
        {
            return string.Format(
                "THẺ TRẢ TRƯỚC CHỈ CÒN {0}, KHÔNG THỂ TRẢ QUÁ SỐ TIỀN CÒN LẠI",
                NumberInput.FormatForDisplay(balance, 2, true));
        }

        private void InitBillIds()
        {
            if (_ctx.Bills != null && _ctx.Bills.Count > 0)
            {
                for (int i = 0; i < _ctx.Bills.Count; i++)
                {
                    if (_ctx.Bills[i] != null && !string.IsNullOrEmpty(_ctx.Bills[i].BillId))
                        _billIds.Add(_ctx.Bills[i].BillId);
                }
            }
            else if (!string.IsNullOrEmpty(_ctx.PrimaryBillId))
            {
                _billIds.Add(_ctx.PrimaryBillId);
            }
        }

        private void BuildPrepaidControls()
        {
            _btnPrepaidCaption.Font = _capFont;
            _btnPrepaidCaption.FillColor = TouchPalette.PayPrepaidCaptionBack;
            _btnPrepaidCaption.ForeColor = TouchPalette.TextLight;
            _btnPrepaidCaption.MultiLine = true;
            _btnPrepaidCaption.Visible = _showPrepaidRow;
            _btnPrepaidCaption.Click += delegate { PickPrepaidCard(); };

            _btnPrepaidVal.Font = _valFont;
            _btnPrepaidVal.FillColor = TouchPalette.PayPrepaidBoxBack;
            _btnPrepaidVal.ForeColor = TouchPalette.TextLight;
            _btnPrepaidVal.SelectedBorderColor = TouchPalette.SelectedAreaBorder;
            _btnPrepaidVal.Visible = _showPrepaidRow;
            _btnPrepaidVal.Click += delegate { OnPrepaidFieldTapped(); };

            _btnClearPrepaid.Font = _statusFont;
            _btnClearPrepaid.FillColor = TouchPalette.PayPrepaidClearBack;
            _btnClearPrepaid.ForeColor = TouchPalette.TextLight;
            _btnClearPrepaid.Visible = false;
            _btnClearPrepaid.Click += delegate { ClearPrepaidCard(); };

            _centerPanel.Controls.Add(_btnPrepaidCaption);
            _centerPanel.Controls.Add(_btnClearPrepaid);
        }

        private void ResetPrepaidState()
        {
            _prepaidCardId = null;
            _prepaidCardCode = "";
            _prepaidCardBalance = 0m;
            _prepaidAmount = 0m;
            _rawPrepaid = "0";
            SyncPrepaidButtonVisibility();
        }

        private void OnPrepaidFieldTapped()
        {
            if (!_showPrepaidRow || _submitting || _completed)
                return;
            if (string.IsNullOrEmpty(_prepaidCardId))
            {
                PickPrepaidCard();
                return;
            }
            SelectInputField(TouchPaymentInputField.Prepaid);
        }

        private void PickPrepaidCard()
        {
            if (!_showPrepaidRow || _submitting || _completed)
                return;
            PrepaidCardInfo card = TouchPrepaidCardDialog.Ask(
                this,
                code => _service.ValidatePrepaidCardCode(code, _billIds),
                SuppressPopup);
            if (card == null)
                return;
            if (!card.IsValid)
            {
                Warn(card.Error);
                return;
            }

            _prepaidCardId = card.Id;
            _prepaidCardCode = card.Code ?? "";
            _prepaidCardBalance = card.Balance;
            decimal applied = PaymentAllocationRules.CalcPrepaidCardDefaultAmount(_prepaidCardBalance, CurrentNetDue());
            ApplyPrepaidAmountCore(applied);
            SelectInputField(TouchPaymentInputField.Cash);
        }

        private void ClearPrepaidCard()
        {
            if (_submitting || _completed)
                return;
            ResetPrepaidState();
            RecalcDefaultCash();
            if (_activeField == TouchPaymentInputField.Prepaid)
                SelectInputField(TouchPaymentInputField.Cash);
            RefreshEditableDisplays();
            UpdateChangeAndStatus();
        }

        private bool TrySetPrepaidAmount(decimal candidate)
        {
            if (!_showPrepaidRow || string.IsNullOrEmpty(_prepaidCardId))
                return false;
            if (candidate < 0m)
                candidate = 0m;
            if (candidate > _prepaidCardBalance)
            {
                Warn(FormatPrepaidOverBalanceMessage(_prepaidCardBalance));
                return false;
            }
            ApplyPrepaidAmountCore(candidate);
            return true;
        }

        private void ApplyPrepaidAmountCore(decimal amount)
        {
            _prepaidAmount = amount < 0m ? 0m : amount;
            _rawPrepaid = FormatRaw(_prepaidAmount);
            RecalcDefaultCash();
            SyncPrepaidButtonVisibility();
            RefreshEditableDisplays();
            UpdateChangeAndStatus();
        }

        private void SyncPrepaidButtonVisibility()
        {
            _btnClearPrepaid.Visible = _showPrepaidRow && !string.IsNullOrEmpty(_prepaidCardId);
        }

        private void StylePrepaidSelection(bool selected)
        {
            _btnPrepaidVal.IsSelected = selected;
            _btnPrepaidVal.FillColor = selected ? TouchPalette.ActiveInputBack : TouchPalette.PayPrepaidBoxBack;
            _btnPrepaidVal.ForeColor = selected ? TouchPalette.TextDark : TouchPalette.TextLight;
            _btnPrepaidVal.Invalidate();
        }

        private decimal CurrentPrepaidForCalc()
        {
            return _showPrepaidRow ? _prepaidAmount : 0m;
        }

        private void LayoutCenterFields(int colW, int colH, int gap, float s)
        {
            int inPad = Math.Max(8, (int)(12 * s));
            int statusH = Math.Max(20, (int)(22 * s));
            int einvReserve = ReserveEInvoiceRowHeight(s, gap);
            int rowsAreaH = Math.Max(200, colH - inPad * 2 - statusH - einvReserve - (int)(4 * s));

            int innerW = Math.Max(200, colW - inPad * 2);
            int colGap = innerW < (int)(460 * s) ? Math.Max(4, gap - 2) : gap;
            int capW = Math.Min(Math.Max((int)(145 * s), innerW * 31 / 100), innerW * 38 / 100);
            int sideBtnW = Math.Min(Math.Max((int)(96 * s), innerW * 21 / 100), innerW * 24 / 100);
            int valW = Math.Max(80, innerW - capW - sideBtnW - colGap * 2);
            int valX = inPad + capW + colGap;
            int sideX = valX + valW + colGap;

            var captions = new List<Control>(10)
            {
                _rowCaptions[0], _rowCaptions[1], _rowCaptions[2], _rowCaptions[3], _rowCaptions[4]
            };
            var vals = new List<Control>(10)
            {
                _lblOldDebtVal, _lblBillAmountVal, _lblTotalVal, _btnCashVal, _btnCardVal
            };
            var sides = new List<Control>(10)
            {
                null, null, null, _btnBackspace, _showTransferRow ? null : (Control)_btnBankAccount
            };

            // Gói không có Công nợ: nợ cũ luôn là 0, bỏ cả hàng.
            bool showOldDebt = FeatureGate.Has(FeaturePart.CongNo);
            _rowCaptions[0].Visible = showOldDebt;
            _lblOldDebtVal.Visible = showOldDebt;
            if (!showOldDebt)
            {
                captions.RemoveAt(0);
                vals.RemoveAt(0);
                sides.RemoveAt(0);
            }

            if (_showTransferRow)
            {
                captions.Add(_lblTransferCaption);
                vals.Add(_btnTransferVal);
                sides.Add(_btnBankAccount);
            }
            if (_showCouponRow)
            {
                captions.Add(_lblCouponCaption);
                vals.Add(_btnCouponVal);
                sides.Add(_btnClearCoupon);
            }
            if (_showPrepaidRow)
            {
                captions.Add(_btnPrepaidCaption);
                vals.Add(_btnPrepaidVal);
                sides.Add(_btnClearPrepaid);
            }
            if (_showPointsRow)
            {
                captions.Add(_lblPointsCaption);
                vals.Add(_btnPointsVal);
                sides.Add(_btnClearPoints);
            }
            captions.Add(_rowCaptions[5]);
            vals.Add(_lblChangeVal);
            sides.Add(null);

            int count = captions.Count;
            int rowGap = count >= 7 ? Math.Max(4, (int)(6 * s)) : Math.Max(8, (int)(10 * s));
            float rowH = (rowsAreaH - rowGap * (count - 1)) / (float)count;
            for (int i = 0; i < count; i++)
            {
                int y1 = inPad + (int)Math.Round(i * (rowH + rowGap));
                int y2 = i == count - 1 ? inPad + rowsAreaH : inPad + (int)Math.Round(i * (rowH + rowGap) + rowH);
                int bh = Math.Max(32, y2 - y1);
                captions[i].SetBounds(inPad, y1, capW, bh);
                vals[i].SetBounds(valX, y1, valW, bh);
                if (sides[i] != null)
                    sides[i].SetBounds(sideX, y1, sideBtnW, bh);
            }

            if (_showEInvoiceRow)
                LayoutEInvoiceRow(inPad, inPad + rowsAreaH + Math.Max(4, gap / 2), innerW, colGap, s);
            _lblStatus.SetBounds(inPad, colH - statusH - (int)(4 * s), innerW, statusH);
        }
    }
}
