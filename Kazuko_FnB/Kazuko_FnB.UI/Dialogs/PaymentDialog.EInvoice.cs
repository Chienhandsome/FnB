using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Controls;

namespace Kazuko_FnB.UI.Dialogs
{
    /// <summary>
    /// Phần nút bật/tắt "Xuất HĐĐT" trong hộp Thanh toán desktop (docs/specs/hddt-appfood-kzpos §2.5, §4 Q1).
    /// Chỉ hiện khi kết nối HĐĐT hiệu lực cho cửa hàng của bill chính đang Bật phát hành và ở chế độ Thủ công.
    /// </summary>
    internal sealed partial class PaymentDialog
    {
        private readonly ThemedCheckBox _chkEInvoice = new ThemedCheckBox
        {
            Text = EInvoicePaymentCoordinator.ToggleCaption,
            AutoSize = true,
            Checked = false,
            Visible = false
        };
        private readonly Label _lblEInvoiceNote = new Label
        {
            Text = EInvoicePaymentCoordinator.ToggleNote,
            AutoSize = false,
            UseMnemonic = false,
            Visible = false
        };
        private readonly Panel _pnlEInvoice = new Panel { Visible = false };
        private bool _showEInvoiceRow;

        internal CheckBox EInvoiceCheckForTest { get { return _chkEInvoice; } }
        internal Label EInvoiceNoteForTest { get { return _lblEInvoiceNote; } }
        internal bool EInvoiceRowVisibleForTest { get { return _showEInvoiceRow; } }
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
            _chkEInvoice.Checked = false;
            _chkEInvoice.Visible = _showEInvoiceRow;
            _lblEInvoiceNote.Visible = _showEInvoiceRow;
            _pnlEInvoice.Visible = _showEInvoiceRow;
        }

        private int AddEInvoiceRowIfVisible(ref int row, float s)
        {
            if (!_showEInvoiceRow)
                return 0;

            int rowH = (int)(44 * s);
            _grid.RowStyles.Add(new RowStyle(SizeType.Absolute, rowH));
            var lbl = new Label
            {
                Text = "Hóa đơn điện tử",
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft,
                UseMnemonic = false,
                Font = new Font(ThemeManager.BodyFontName, ThemeManager.BodyFontSize)
            };

            _chkEInvoice.Font = new Font(ThemeManager.BodyFontName, ThemeManager.BodyFontSize);
            _chkEInvoice.Dock = DockStyle.Top;

            _lblEInvoiceNote.Font = new Font(ThemeManager.BodyFontName, ThemeManager.SmallFontSize);
            _lblEInvoiceNote.Dock = DockStyle.Fill;
            _lblEInvoiceNote.TextAlign = ContentAlignment.MiddleLeft;
            _lblEInvoiceNote.AutoEllipsis = true;

            _pnlEInvoice.Dock = DockStyle.Fill;
            _pnlEInvoice.Margin = new Padding(2, 2, 0, 2);
            _pnlEInvoice.Controls.Clear();
            _pnlEInvoice.Controls.Add(_lblEInvoiceNote);
            _pnlEInvoice.Controls.Add(_chkEInvoice);

            _grid.Controls.Add(lbl, 0, row);
            _grid.Controls.Add(_pnlEInvoice, 1, row);
            _grid.SetColumnSpan(_pnlEInvoice, 2);
            row++;
            return rowH - (int)(36 * s);
        }

        private void ApplyEInvoiceTheme(ThemeTokens t)
        {
            if (_chkEInvoice != null)
                _chkEInvoice.ForeColor = t.Text;
            if (_lblEInvoiceNote != null)
                _lblEInvoiceNote.ForeColor = t.TextMuted;
        }

        private EInvoicePaymentPlan PrepareEInvoiceBeforePayment(string customerId)
        {
            if (!_showEInvoiceRow || !_chkEInvoice.Checked)
                return new EInvoicePaymentPlan { Proceed = true, ShouldEnqueue = false };

            return EInvoicePaymentCoordinator.PrepareBeforePayment(
                this,
                _session.DatabasePath,
                customerId,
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
