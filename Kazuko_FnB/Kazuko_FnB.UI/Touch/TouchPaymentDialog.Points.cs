using System;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Theme;

namespace Kazuko_FnB.UI.Touch
{
    /// <summary>
    /// Phần "TRỪ TÍCH LŨY" của <see cref="TouchPaymentDialog"/> (khach-hang-tru-diem.md §4):
    /// chỉ hiện khi SystemConfig.SuDungDiemTichLuyDeThanhToan = 30; khi tắt cấu hình hộp thanh toán
    /// giữ nguyên y như trước. Chạm khi chưa có khách báo "Vui lòng chọn khách hàng trước".
    /// </summary>
    internal sealed partial class TouchPaymentDialog
    {
        internal const string PointsRequireCustomerMessage = "Vui lòng chọn khách hàng trước";

        private readonly bool _showPointsRow;
        private readonly Label _lblPointsCaption = new Label { Text = "TRỪ TÍCH LŨY" };
        private readonly TouchButton _btnPointsVal = new TouchButton { Text = "0", RightAlignText = true };
        private readonly TouchButton _btnClearPoints = new TouchButton { Text = "Bỏ điểm", Visible = false };

        private decimal _pointsMoney;

        internal Label PointsCaptionLabelForTest { get { return _lblPointsCaption; } }
        internal TouchButton PointsFieldForTest { get { return _btnPointsVal; } }
        internal TouchButton PointsClearButtonForTest { get { return _btnClearPoints; } }
        internal bool PointsRowVisibleForTest { get { return _showPointsRow; } }
        internal decimal PointsMoneyForTest { get { return _pointsMoney; } }

        private void BuildPointsControls()
        {
            _lblPointsCaption.Font = _capFont;
            _lblPointsCaption.ForeColor = TouchPalette.TextLight;
            _lblPointsCaption.BackColor = TouchPalette.PayPanelBack;
            _lblPointsCaption.TextAlign = ContentAlignment.MiddleLeft;
            _lblPointsCaption.Cursor = Cursors.Hand;
            _lblPointsCaption.Visible = _showPointsRow;
            _lblPointsCaption.Click += delegate { OnPointsFieldTapped(); };

            _btnPointsVal.Font = _valFont;
            _btnPointsVal.FillColor = TouchPalette.PayPrepaidBoxBack;
            _btnPointsVal.ForeColor = TouchPalette.TextLight;
            _btnPointsVal.SelectedBorderColor = TouchPalette.SelectedAreaBorder;
            _btnPointsVal.Visible = _showPointsRow;
            _btnPointsVal.Click += delegate { OnPointsFieldTapped(); };

            _btnClearPoints.Font = _statusFont;
            _btnClearPoints.FillColor = TouchPalette.PayPrepaidClearBack;
            _btnClearPoints.ForeColor = TouchPalette.TextLight;
            _btnClearPoints.Visible = false;
            _btnClearPoints.Click += delegate { ClearPoints(); };

            _centerPanel.Controls.Add(_lblPointsCaption);
            _centerPanel.Controls.Add(_btnPointsVal);
            _centerPanel.Controls.Add(_btnClearPoints);
        }

        private void ResetPointsState()
        {
            _pointsMoney = 0m;
            SyncPointsButtonVisibility();
        }

        private void RefreshPointsDisplay()
        {
            _btnPointsVal.Text = NumberInput.FormatForDisplay(_pointsMoney, 0, true);
        }

        private decimal CurrentPointsForCalc()
        {
            return _showPointsRow ? _pointsMoney : 0m;
        }

        private decimal CurrentNonCashForCalc()
        {
            return CurrentPrepaidForCalc() + CurrentPointsForCalc();
        }

        private void SyncPointsButtonVisibility()
        {
            _btnClearPoints.Visible = _showPointsRow && _pointsMoney > 0m;
        }

        private void OnPointsFieldTapped()
        {
            if (!_showPointsRow || _submitting || _completed)
                return;

            string custId = _ctx.InitialCustomerId ?? "";
            if (custId.Length == 0)
            {
                Warn(PointsRequireCustomerMessage);
                return;
            }

            CustomerPaymentState state = _ctx.InitialCustomerState;
            string customerName = state != null ? (state.CustomerName ?? "") : "";
            decimal availPoints = state != null ? state.AvailablePoints : 0m;
            decimal pointRate = SystemConfig.QuyDoi1DiemSangTien;

            TouchRedeemPointsResult redeemed = TouchRedeemPointsDialog.Ask(
                this,
                customerName,
                availPoints,
                CurrentNetDue(),
                pointRate,
                _pointsMoney,
                SuppressPopup);
            if (redeemed == null)
                return;

            _pointsMoney = redeemed.UsedMoney < 0m ? 0m : redeemed.UsedMoney;
            RecalcCashAfterPointsChange();
        }

        private void ClearPoints()
        {
            if (_submitting || _completed)
                return;
            _pointsMoney = 0m;
            RecalcCashAfterPointsChange();
        }

        private void RecalcCashAfterPointsChange()
        {
            decimal cardForCalc = SystemConfig.CoThanhToanThe ? _cardAmount : 0m;
            _cashTendered = PaymentAllocationRules.CalcDefaultCash(
                CurrentNetDue(),
                CurrentNonCashForCalc(),
                cardForCalc,
                0m,
                false);
            _rawCash = FormatRaw(_cashTendered);
            SyncPointsButtonVisibility();
            RefreshEditableDisplays();
            UpdateChangeAndStatus();
            SelectInputField(TouchPaymentInputField.Cash);
        }
    }
}
