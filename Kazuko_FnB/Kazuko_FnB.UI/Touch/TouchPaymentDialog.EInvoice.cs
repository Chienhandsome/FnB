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
    /// Phần nút bật/tắt "Xuất HĐĐT" trong hộp Thanh toán cảm ứng (docs/specs/hddt-appfood-kzpos §2.5, §4 Q1).
    /// Chỉ hiện khi kết nối HĐĐT hiệu lực cho cửa hàng của bill chính đang Bật phát hành và ở chế độ Thủ công.
    /// </summary>
    internal sealed partial class TouchPaymentDialog
    {
        private readonly TouchButton _btnEInvoiceToggle = new TouchButton
        {
            Text = EInvoicePaymentCoordinator.ToggleCaption + ": Tắt",
            Visible = false
        };
        private readonly Label _lblEInvoiceNote = new Label
        {
            Text = EInvoicePaymentCoordinator.ToggleNote,
            Visible = false
        };

        private bool _showEInvoiceRow;
        private bool _issueEInvoice;

        internal TouchButton EInvoiceToggleForTest { get { return _btnEInvoiceToggle; } }
        internal Label EInvoiceNoteForTest { get { return _lblEInvoiceNote; } }
        internal bool EInvoiceRowVisibleForTest { get { return _showEInvoiceRow; } }
        internal bool EInvoiceSelectedForTest { get { return _issueEInvoice; } }
        internal Func<EInvoiceBuyer> EInvoiceBuyerPromptForTest { get; set; }
        internal Func<EInvoiceBuyer, string, EInvoicePaymentPlan> EInvoiceIncompleteCustomerPromptForTest { get; set; }
        internal Action<string, IList<string>, string, EInvoiceBuyer, string> EInvoiceEnqueueOverrideForTest { get; set; }

        private string ResolvePrimaryStoreId()
        {
            if (_ctx != null && !string.IsNullOrEmpty(_ctx.PrimaryStoreId))
                return _ctx.PrimaryStoreId;
            return _session != null && _session.CurrentStore != null ? (_session.CurrentStore.Id ?? "") : "";
        }

        private void InitEInvoiceVisibility()
        {
            _showEInvoiceRow = _ctx != null
                && !_ctx.IsEditPaidBill
                && _session != null
                && EInvoicePaymentService.CanOfferAtPayment(_session.DatabasePath, ResolvePrimaryStoreId());
            _issueEInvoice = false;
        }

        private void BuildEInvoiceControls()
        {
            _btnEInvoiceToggle.Font = _capFont;
            _btnEInvoiceToggle.SelectedBorderColor = TouchPalette.SelectedAreaBorder;
            _btnEInvoiceToggle.ForeColor = TouchPalette.TextLight;
            _btnEInvoiceToggle.Visible = _showEInvoiceRow;
            _btnEInvoiceToggle.Click += delegate { ToggleEInvoice(); };

            _lblEInvoiceNote.Font = _statusFont;
            _lblEInvoiceNote.ForeColor = TouchPalette.TextLight;
            _lblEInvoiceNote.BackColor = TouchPalette.PayPanelBack;
            _lblEInvoiceNote.TextAlign = ContentAlignment.MiddleLeft;
            _lblEInvoiceNote.AutoEllipsis = true;
            _lblEInvoiceNote.Visible = _showEInvoiceRow;

            ApplyEInvoiceToggleVisual();
            _centerPanel.Controls.Add(_btnEInvoiceToggle);
            _centerPanel.Controls.Add(_lblEInvoiceNote);
        }

        private void ToggleEInvoice()
        {
            if (!_showEInvoiceRow || _submitting || _completed)
                return;
            _issueEInvoice = !_issueEInvoice;
            ApplyEInvoiceToggleVisual();
        }

        private void ApplyEInvoiceToggleVisual()
        {
            _btnEInvoiceToggle.IsSelected = _issueEInvoice;
            _btnEInvoiceToggle.FillColor = _issueEInvoice ? TouchPalette.SuccessButtonBack : TouchPalette.NeutralButtonBack;
            _btnEInvoiceToggle.ForeColor = TouchPalette.TextLight;
            _btnEInvoiceToggle.Text = _issueEInvoice
                ? EInvoicePaymentCoordinator.ToggleCaption + ": Bật"
                : EInvoicePaymentCoordinator.ToggleCaption + ": Tắt";
            _btnEInvoiceToggle.Invalidate();
        }

        private int ReserveEInvoiceRowHeight(float s, int gap)
        {
            if (!_showEInvoiceRow)
                return 0;
            return Math.Max(36, (int)(42 * s)) + Math.Max(4, gap / 2);
        }

        private void LayoutEInvoiceRow(int inPad, int y, int innerW, int colGap, float s)
        {
            if (!_showEInvoiceRow)
                return;
            int rowH = Math.Max(36, (int)(42 * s));
            int toggleW = Math.Min(Math.Max((int)(180 * s), innerW * 42 / 100), innerW * 50 / 100);
            _btnEInvoiceToggle.SetBounds(inPad, y, toggleW, rowH);
            int noteX = inPad + toggleW + colGap;
            _lblEInvoiceNote.SetBounds(noteX, y, Math.Max(60, innerW - toggleW - colGap), rowH);
        }

        private EInvoicePaymentPlan PrepareEInvoiceBeforePayment()
        {
            if (!_showEInvoiceRow || !_issueEInvoice)
                return new EInvoicePaymentPlan { Proceed = true, ShouldEnqueue = false };

            return EInvoicePaymentCoordinator.PrepareBeforePayment(
                this,
                _session.DatabasePath,
                _ctx.InitialCustomerId,
                SuppressPopup,
                AutoConfirmPromptsForTest,
                EInvoiceBuyerPromptForTest,
                EInvoiceIncompleteCustomerPromptForTest);
        }

        private void EnqueueEInvoiceAfterPayment(PaymentExecutionResult res, EInvoicePaymentPlan plan)
        {
            if (res == null || !res.Ok || plan == null || !plan.ShouldEnqueue)
                return;
            try
            {
                string storeId = !string.IsNullOrEmpty(res.StoreId) ? res.StoreId : ResolvePrimaryStoreId();
                if (EInvoiceEnqueueOverrideForTest != null)
                {
                    EInvoiceEnqueueOverrideForTest(_session.DatabasePath, res.PaidBillIds, storeId, plan.Buyer, plan.NeedsManualReason);
                }
                else
                {
                    EInvoicePaymentService.EnqueueFromPayment(
                        _session.DatabasePath, res.PaidBillIds, storeId, plan.Buyer, plan.NeedsManualReason);
                }
            }
            catch (Exception ex)
            {
                Warn(EInvoicePaymentCoordinator.FormatEnqueueFailureWarning(UserError.Text(ex)));
            }
        }
    }
}
