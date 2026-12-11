using System;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Dialogs;

namespace Kazuko_FnB.UI.Touch
{
    /// <summary>
    /// Phần xử lý nhập liệu, đồng bộ 2 chiều điểm ↔ tiền (qua PaymentAllocationRules),
    /// Sử dụng hết và kiểm tra hợp lệ của <see cref="TouchRedeemPointsDialog"/>.
    /// </summary>
    internal sealed partial class TouchRedeemPointsDialog
    {
        private void SetupInputBox(TextBox box, bool isPoints)
        {
            box.Font = _valFont;
            box.ForeColor = TouchPalette.TextDark;
            box.BackColor = TouchPalette.InputSurface;
            box.Enter += delegate { SetActiveInput(isPoints); };
            box.Click += delegate { SetActiveInput(isPoints); };
            box.TextChanged += delegate
            {
                if (_syncing)
                    return;
                _lblError.Text = "";
                if (isPoints)
                    SyncFromPointsText();
                else
                    SyncFromMoneyText();
            };
        }

        private void InitValues(decimal initialUsedMoney)
        {
            _lblAvailPointsVal.Text = NumberInput.FormatForDisplay(_availablePoints, 2, true);
            decimal availMoney = PaymentAllocationRules.CalcMoneyFromPoints(_availablePoints, _pointRate);
            _lblAvailMoneyVal.Text = NumberInput.FormatForDisplay(availMoney, 2, true);

            _syncing = true;
            try
            {
                if (initialUsedMoney > 0m && _pointRate > 0m)
                {
                    _usedMoney = initialUsedMoney;
                    _usedPoints = PaymentAllocationRules.CalcPointsFromMoney(initialUsedMoney, _pointRate);
                }
                else
                {
                    _usedPoints = 0m;
                    _usedMoney = 0m;
                }
                _txtUsePoints.Text = NumberInput.FormatForEdit(_usedPoints, 2);
                _txtUseMoney.Text = NumberInput.FormatForEdit(_usedMoney, 2);
            }
            finally
            {
                _syncing = false;
            }
            SetActiveInput(true);
        }

        private void SetActiveInput(bool isPoints)
        {
            _activePoints = isPoints;
            _replaceOnNext = true;
            _txtUsePoints.BackColor = isPoints ? TouchPalette.ActiveInputBack : TouchPalette.InputSurface;
            _txtUseMoney.BackColor = !isPoints ? TouchPalette.ActiveInputBack : TouchPalette.InputSurface;
            if (_btnDot != null)
                _btnDot.Enabled = isPoints;
        }

        private void PressKeypadKey(string key)
        {
            TextBox target = _activePoints ? _txtUsePoints : _txtUseMoney;
            _lblError.Text = "";

            if (key == "C")
            {
                _replaceOnNext = true;
                target.Text = "0";
                return;
            }
            if (key == "⌫")
            {
                _replaceOnNext = false;
                string cur = target.Text ?? "";
                target.Text = cur.Length <= 1 ? "0" : cur.Substring(0, cur.Length - 1);
                return;
            }
            if (key == ".")
            {
                if (!_activePoints)
                    return;
                string cur = target.Text ?? "";
                if (_replaceOnNext || cur.Length == 0)
                {
                    _replaceOnNext = false;
                    target.Text = "0,";
                    return;
                }
                if (cur.IndexOf(',') < 0 && cur.IndexOf('.') < 0)
                    target.Text = cur + ",";
                return;
            }

            string text = target.Text ?? "";
            if (_replaceOnNext || text == "0")
            {
                _replaceOnNext = false;
                target.Text = key == "000" ? "0" : key;
                return;
            }

            // §4: tối đa 2 số lẻ điểm.
            if (_activePoints)
            {
                int sep = text.IndexOf(',');
                if (sep < 0) sep = text.IndexOf('.');
                if (sep >= 0)
                {
                    int fracLen = text.Length - sep - 1;
                    if (fracLen >= 2)
                        return;
                    if (fracLen + key.Length > 2)
                        key = key.Substring(0, 2 - fracLen);
                }
            }

            if (text.Length + key.Length <= 14)
                target.Text = text + key;
        }

        private void SyncFromPointsText()
        {
            decimal parsed;
            if (!NumberInput.TryParseForBox(_txtUsePoints.Text, 2, false, out parsed) || parsed < 0m)
                parsed = 0m;
            _usedPoints = parsed;
            _usedMoney = PaymentAllocationRules.CalcMoneyFromPoints(_usedPoints, _pointRate);
            _syncing = true;
            try
            {
                _txtUseMoney.Text = NumberInput.FormatForEdit(_usedMoney, 2);
            }
            finally
            {
                _syncing = false;
            }
        }

        private void SyncFromMoneyText()
        {
            decimal parsed;
            if (!NumberInput.TryParseForBox(_txtUseMoney.Text, 2, false, out parsed) || parsed < 0m)
                parsed = 0m;
            _usedMoney = parsed;
            _usedPoints = PaymentAllocationRules.CalcPointsFromMoney(_usedMoney, _pointRate);
            _syncing = true;
            try
            {
                _txtUsePoints.Text = NumberInput.FormatForEdit(_usedPoints, 2);
            }
            finally
            {
                _syncing = false;
            }
        }

        private void UseAll()
        {
            if (_pointRate <= 0m)
            {
                Warn(ServicePaymentConstants.PointRateNotConfigured);
                return;
            }
            decimal maxPts = PaymentAllocationRules.CalcMaxRedeemablePoints(_availablePoints, _netDue, _pointRate);
            decimal maxMoney = Math.Min(_netDue, PaymentAllocationRules.CalcMoneyFromPoints(maxPts, _pointRate));
            _usedPoints = maxPts;
            _usedMoney = maxMoney;
            _syncing = true;
            try
            {
                _txtUsePoints.Text = NumberInput.FormatForEdit(_usedPoints, 2);
                _txtUseMoney.Text = NumberInput.FormatForEdit(_usedMoney, 2);
            }
            finally
            {
                _syncing = false;
            }
            AcceptPoints();
        }

        private void AcceptPoints()
        {
            if (_pointRate <= 0m)
            {
                Warn(ServicePaymentConstants.PointRateNotConfigured);
                return;
            }
            if (_usedPoints <= 0m || _usedPoints > _availablePoints)
            {
                Warn(ServicePaymentConstants.PointsRangeWarning(_availablePoints));
                return;
            }
            if (_usedMoney > _netDue)
            {
                Warn(ServicePaymentConstants.PointsOverDue);
                return;
            }
            DialogResult = DialogResult.OK;
            Close();
        }

        private void Warn(string message)
        {
            LastWarningForTest = message;
            _lblError.Text = message ?? "";
            if (!SuppressPopup)
                Msg.Warning(this, message);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Escape)
            {
                DialogResult = DialogResult.Cancel;
                Close();
            }
            else if (e.KeyCode == Keys.Enter)
            {
                AcceptPoints();
            }
        }
    }
}
