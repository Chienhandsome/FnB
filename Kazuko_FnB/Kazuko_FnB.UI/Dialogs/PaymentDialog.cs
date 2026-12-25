using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Services.MilkTea;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Controls;
using Kazuko_FnB.UI.Printing;

namespace Kazuko_FnB.UI.Dialogs
{
    /// <summary>
    /// Hộp "Xác nhận thanh toán" (docs/specs/su-dung-dich-vu.md §3.7, §3.7.1–§3.7.3, §6.5, §6.6).
    /// Dùng chung cho bill đơn và nhóm bill (Thanh toán chung). Mọi ô số dùng NumberBox; màu/cỡ chữ từ ThemeTokens/ThemeManager.
    /// Phần sự kiện, hộp con và thực thi thanh toán ở PaymentDialog.Actions.cs.
    /// </summary>
    internal sealed partial class PaymentDialog : ThemedDialog
    {
        private readonly TableService _service;
        private readonly UserSession _session;
        private readonly PaymentDialogContext _ctx;
        private readonly Func<PaymentRequest, UserSession, PaymentExecutionResult> _customSubmit;
        private readonly List<string> _billIds = new List<string>();
        private readonly ServiceInvoicePrintCoordinator _invoicePrintCoordinator = new ServiceInvoicePrintCoordinator();

        private readonly TableLayoutPanel _grid = new TableLayoutPanel { Dock = DockStyle.Top, ColumnCount = 3 };
        private readonly LookupCombo _cboCustomer = new LookupCombo();
        private readonly NumberBox _numTotalBills = new NumberBox { ReadOnly = true, Maximum = 9999999999m, DecimalPlaces = 2 };
        private readonly NumberBox _numDeposit = new NumberBox { ReadOnly = true, Maximum = 9999999999m, DecimalPlaces = 2 };
        private readonly NumberBox _numOldDebt = new NumberBox { ReadOnly = true, Minimum = -9999999999m, Maximum = 9999999999m, DecimalPlaces = 2 };
        private readonly NumberBox _numNetDue = new NumberBox { ReadOnly = true, Minimum = -9999999999m, Maximum = 9999999999m, DecimalPlaces = 2 };

        private readonly NumberBox _numVoucher = new NumberBox { Minimum = 0m, Maximum = 9999999999m, DecimalPlaces = 2 };
        private readonly FlatButton _btnVoucher = new FlatButton { Text = "Mã voucher" };
        private readonly NumberBox _numPrepaid = new NumberBox { Minimum = 0m, Maximum = 9999999999m, DecimalPlaces = 2 };
        private readonly FlatButton _btnPrepaid = new FlatButton { Text = "Chọn thẻ" };
        private readonly NumberBox _numPoints = new NumberBox { Minimum = 0m, Maximum = 9999999999m, DecimalPlaces = 2 };
        private readonly FlatButton _btnPoints = new FlatButton { Text = "Dùng điểm" };

        private readonly NumberBox _numCard = new NumberBox { Minimum = 0m, Maximum = 9999999999m, DecimalPlaces = 2 };
        private readonly NumberBox _numTransfer = new NumberBox { Minimum = 0m, Maximum = 9999999999m, DecimalPlaces = 2 };
        private readonly LookupCombo _cboBank = new LookupCombo();
        private readonly NumberBox _numCash = new NumberBox { Minimum = 0m, Maximum = 9999999999m, DecimalPlaces = 2 };
        private readonly CheckBox _chkDebt = new ThemedCheckBox { Text = "Khách nợ", AutoSize = true };
        private readonly NumberBox _numChange = new NumberBox { ReadOnly = true, Maximum = 9999999999m, DecimalPlaces = 2 };
        private readonly TextBox _txtOrderNumbers = new TextBox();
        private readonly LookupCombo _cboEmployee = new LookupCombo();
        private readonly Label _lblStatus = new Label { Dock = DockStyle.Top, AutoSize = false };

        private readonly FlatButton _btnOk;
        private readonly FlatButton _btnNoPrint;
        private readonly FlatButton _btnTempPrint;
        private readonly FlatButton _btnCancel;

        private CustomerPaymentState _customerState;
        private string _voucherId;
        private string _prepaidCardId;
        private decimal _prepaidCardBalance;
        private bool _updating;
        private bool _showBankRow;
        private bool _showCardRow;
        private bool _showTransferRow;
        private bool _showVoucherRow;
        private bool _showPrepaidRow;
        private bool _showPointsRow;
        private bool _showDebtCheck;
        private bool _showOrderRow;
        private bool _showEmployeeRow;

        public PaymentExecutionResult ExecutionResult { get; private set; }

        internal bool SuppressPopup { get; set; }
        internal string LastWarningForTest { get; private set; }
        internal string LastInfoForTest { get; private set; }
        internal string LastPrintMessageForTest { get; private set; }
        internal IPrintOutputHandler PrintOutputHandlerForTest { get; set; }
        internal Func<string, List<PrintTemplateRecord>> PrintTemplateLoaderForTest { get; set; }
        internal bool AutoConfirmPromptsForTest { get; set; }
        internal LookupCombo CustomerComboForTest { get { return _cboCustomer; } }
        internal LookupCombo BankComboForTest { get { return _cboBank; } }
        internal bool BankRowVisibleForTest { get { return _showBankRow; } }
        internal NumberBox NetDueBoxForTest { get { return _numNetDue; } }
        internal NumberBox CashBoxForTest { get { return _numCash; } }
        internal NumberBox TransferBoxForTest { get { return _numTransfer; } }
        internal NumberBox CardBoxForTest { get { return _numCard; } }
        internal NumberBox VoucherBoxForTest { get { return _numVoucher; } }
        internal NumberBox PrepaidBoxForTest { get { return _numPrepaid; } }
        internal NumberBox PointsBoxForTest { get { return _numPoints; } }
        internal NumberBox ChangeBoxForTest { get { return _numChange; } }
        internal CheckBox DebtCheckForTest { get { return _chkDebt; } }
        internal FlatButton OkButtonForTest { get { return _btnOk; } }
        internal FlatButton NoPrintButtonForTest { get { return _btnNoPrint; } }
        internal FlatButton TempPrintButtonForTest { get { return _btnTempPrint; } }
        internal Label StatusLabelForTest { get { return _lblStatus; } }

        public PaymentDialog(
            TableService service,
            UserSession session,
            PaymentDialogContext context,
            Func<PaymentRequest, UserSession, PaymentExecutionResult> customSubmit = null)
            : base(
                context != null && context.IsEditPaidBill
                    ? "CẬP NHẬT THANH TOÁN HÓA ĐƠN"
                    : (context != null && context.IsGroupPayment ? "XÁC NHẬN THANH TOÁN CHUNG" : "XÁC NHẬN THANH TOÁN"),
                BuildSubtitle(context), 580, 620)
        {
            if (service == null) throw new ArgumentNullException("service");
            if (session == null) throw new ArgumentNullException("session");
            if (context == null) throw new ArgumentNullException("context");

            _service = service;
            _session = session;
            _ctx = context;
            _customSubmit = customSubmit;
            _customerState = context.InitialCustomerState ?? new CustomerPaymentState { PointRate = SystemConfig.QuyDoi1DiemSangTien };
            foreach (PaymentBillSlice b in context.Bills)
                _billIds.Add(b.BillId);

            ExistingPaymentSnapshot initPay = context.IsEditPaidBill ? context.ExistingPayment : null;
            _showCardRow = SystemConfig.CoThanhToanThe || (initPay != null && initPay.Card != 0m);
            _showTransferRow = SystemConfig.CoThanhToanChuyenKhoan || (initPay != null && initPay.Transfer != 0m);
            // §3.7 & §7: ô Tài khoản hiện khi có ô thẻ HOẶC ô chuyển khoản (khác gốc chỉ hiện theo cờ chuyển khoản).
            _showBankRow = _showCardRow || _showTransferRow || (initPay != null && !string.IsNullOrEmpty(initPay.AccountId));
            _showVoucherRow = _service.ShowsVoucher(_billIds) || (initPay != null && (initPay.Voucher != 0m || !string.IsNullOrEmpty(initPay.VoucherId)));
            _showPrepaidRow = _service.ShowsPrepaidCard() || (initPay != null && (initPay.PrepaidCard != 0m || !string.IsNullOrEmpty(initPay.PrepaidCardId)));
            _showPointsRow = SystemConfig.SuDungDiemTichLuyDeThanhToan || (initPay != null && initPay.PointsMoney != 0m);
            _showDebtCheck = SystemConfig.ChoPhepKhachNo;
            _showOrderRow = SystemConfig.BatChucNangKiemSoatOrder || (initPay != null && !string.IsNullOrEmpty(initPay.OrderNumbers));
            _showEmployeeRow = SystemConfig.BatBuocNhapNhanVienBanHang || (initPay != null && !string.IsNullOrEmpty(initPay.EmployeeId));
            InitEInvoiceVisibility();

            float s = Dpi;
            int btnH = Math.Max((int)(44 * s), 44);
            _btnCancel = AddButton("Hủy", null, delegate { DialogResult = DialogResult.Cancel; Close(); });
            _btnTempPrint = AddButton("In thử bill (F8)", null, delegate { DoTempPrint(); });
            _btnNoPrint = AddButton("Đóng bill không in (F9)", null, delegate { SubmitPayment(false); });
            _btnOk = AddButton(context.IsEditPaidBill ? "Cập nhật & In" : "Thanh toán & In", "primary", delegate { SubmitPayment(true); });
            foreach (FlatButton b in new[] { _btnCancel, _btnTempPrint, _btnNoPrint, _btnOk })
                b.Height = btnH;
            CompactFooter();

            _btnNoPrint.Enabled = !SystemConfig.BatBuocInKhiThanhToan;
            _btnTempPrint.Visible = !context.IsEditPaidBill && _service.CanTempPrint();
            CancelButton = _btnCancel;
            AcceptButton = _btnOk;

            BuildBody(s);
            BindData();
            AttachCatalogLinks();
            WireEvents();
            if (initPay == null)
            {
                ApplyCustomerLinkedCardIfAny();
                ResetDefaultCash();
            }
            else
            {
                RestoreExistingCash(initPay);
            }
            UpdateChangeAndStatus();
            ApplyDialogTheme();
            Shown += delegate { if (_numCash.Enabled) _numCash.Focus(); };
        }

        internal static bool? MilkTeaEnabledOverrideForTest { get; set; }

        private static bool IsMilkTeaEnabled()
        {
            return MilkTeaEnabledOverrideForTest ?? MilkTeaService.IsMilkTeaEdition;
        }

        private static string BillDisplayCaption(PaymentBillSlice bill)
        {
            if (bill == null)
                return "";
            if (IsMilkTeaEnabled() && TableService.IsCounterArea(bill.AreaId))
                return TableService.FormatCounterOrderTitle(bill.BillName);
            return TableCaption(bill.TableName);
        }

        private static string BuildSubtitle(PaymentDialogContext ctx)
        {
            if (ctx == null || ctx.Bills == null || ctx.Bills.Count == 0)
                return "";
            if (ctx.Bills.Count == 1)
                return string.Format("{0} — Hóa đơn {1}", BillDisplayCaption(ctx.Bills[0]), ctx.Bills[0].BillName);
            var parts = new List<string>(ctx.Bills.Count);
            foreach (PaymentBillSlice b in ctx.Bills)
            {
                parts.Add(IsMilkTeaEnabled() && TableService.IsCounterArea(b.AreaId)
                    ? TableService.FormatCounterOrderTitle(b.BillName)
                    : b.TableName);
            }
            return string.Format("Thanh toán chung {0} bàn: {1}", ctx.Bills.Count, string.Join(", ", parts.ToArray()));
        }

        /// <summary>"Bàn " + tên bàn, trừ khi tên đã bắt đầu bằng "Bàn"/"Ban" (tránh "Bàn Bàn 2").</summary>
        private static string TableCaption(string tableName)
        {
            string t = (tableName ?? "").Trim();
            bool hasPrefix = t.StartsWith("Bàn", StringComparison.OrdinalIgnoreCase) || t.StartsWith("Ban", StringComparison.OrdinalIgnoreCase);
            return hasPrefix ? t : "Bàn " + t;
        }

        private void BuildBody(float s)
        {
            _grid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 146 * s));
            _grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            _grid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 114 * s));

            int row = 0;
            AddRow(ref row, "Khách hàng:", _cboCustomer, null, s);
            AddRow(ref row, "Tiền hóa đơn:", _numTotalBills, null, s);
            if (_ctx.TotalDeposit != 0m)
                AddRow(ref row, "Đặt trước:", _numDeposit, null, s);
            if (FeatureGate.Has(FeaturePart.CongNo) || _customerState.OldDebt != 0m)
                AddRow(ref row, "Nợ cũ:", _numOldDebt, null, s);

            _numNetDue.Font = new Font(ThemeManager.HeadingFontName, ThemeManager.BodyFontSize + 1f, FontStyle.Bold);
            AddRow(ref row, "Phải thanh toán", _numNetDue, null, s).Font = new Font(ThemeManager.HeadingFontName, ThemeManager.BodyFontSize, FontStyle.Bold);

            if (_showVoucherRow)
            {
                _numVoucher.ReadOnly = SystemConfig.LuaChonVoucherTuDanhSach;
                AddRow(ref row, "Voucher:", _numVoucher, _btnVoucher, s);
            }
            if (_showPrepaidRow)
                AddRow(ref row, "Thẻ trả trước:", _numPrepaid, _btnPrepaid, s);
            if (_showPointsRow)
                AddRow(ref row, "Trừ tích lũy:", _numPoints, _btnPoints, s);
            if (_showCardRow)
                AddRow(ref row, "Thẻ ATM:", _numCard, null, s);
            if (_showTransferRow)
                AddRow(ref row, "Chuyển khoản:", _numTransfer, null, s);
            if (_showBankRow)
                AddRow(ref row, "Tài khoản:", _cboBank, null, s);

            AddRow(ref row, "Khách đưa:", _numCash, _showDebtCheck ? (Control)_chkDebt : null, s);
            AddRow(ref row, "Trả lại:", _numChange, null, s);

            if (_showOrderRow)
                AddRow(ref row, "Số order:", _txtOrderNumbers, null, s);
            if (_showEmployeeRow)
                AddRow(ref row, "Nhân viên:", _cboEmployee, null, s);
            int extraEInvoiceH = AddEInvoiceRowIfVisible(ref row, s);

            _grid.RowCount = row;
            int gridH = row * (int)(36 * s) + extraEInvoiceH + (int)(6 * s);
            _grid.Height = gridH;

            _lblStatus.Height = (int)(26 * s);
            _lblStatus.TextAlign = ContentAlignment.MiddleLeft;
            _lblStatus.Font = new Font(ThemeManager.BodyFontName, ThemeManager.SmallFontSize, FontStyle.Bold);

            Body.Controls.Add(_lblStatus);
            Body.Controls.Add(_grid);

            int bodyH = gridH + _lblStatus.Height + (int)(8 * s); // trước 28: thừa một dải trống trên hàng nút
            FitBody(560, Math.Max(280, (int)(bodyH / s)));
        }

        private Label AddRow(ref int row, string caption, Control main, Control extra, float s)
        {
            _grid.RowStyles.Add(new RowStyle(SizeType.Absolute, 36 * s));
            var lbl = new Label
            {
                Text = caption.TrimEnd(':'), // nhãn không dấu hai chấm như các hộp khác
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft,
                Font = new Font(ThemeManager.BodyFontName, ThemeManager.BodyFontSize)
            };
            main.Dock = DockStyle.Fill;
            main.Margin = new Padding(2, 4, 4, 4);
            if (main is NumberBox)
                ((NumberBox)main).TextAlign = HorizontalAlignment.Right;

            _grid.Controls.Add(lbl, 0, row);
            _grid.Controls.Add(main, 1, row);
            if (extra != null)
            {
                extra.Dock = DockStyle.Fill;
                extra.Margin = new Padding(4, 3, 0, 3);
                _grid.Controls.Add(extra, 2, row);
            }
            else
            {
                _grid.SetColumnSpan(main, 2);
            }
            row++;
            return lbl;
        }

        private void BindData()
        {
            _updating = true;
            try
            {
                var custItems = new List<LookupItem> { new LookupItem { Id = "", Name = "" } };
                foreach (CustomerLookupItem c in _ctx.Customers)
                    custItems.Add(new LookupItem { Id = c.Id, Name = c.Name });
                _cboCustomer.SetItems(custItems);
                _cboCustomer.SelectId(_ctx.InitialCustomerId ?? "");

                var bankItems = new List<LookupItem> { new LookupItem { Id = "", Name = "" } };
                bankItems.AddRange(_ctx.BankAccounts);
                _cboBank.SetItems(bankItems);
                _cboBank.SelectId("");

                if (_showEmployeeRow)
                {
                    var empItems = new List<LookupItem> { new LookupItem { Id = "", Name = "" } };
                    empItems.AddRange(_ctx.Employees);
                    _cboEmployee.SetItems(empItems);
                    _cboEmployee.SelectId("");
                }

                _numTotalBills.Value = _ctx.TotalBills;
                _numDeposit.Value = _ctx.TotalDeposit;
                _numOldDebt.Value = _customerState.OldDebt;
                _numNetDue.Value = CurrentNetDue();

                // §2.2 Quản lý bán hàng / Điều chỉnh hóa đơn: nạp lại giá trị thanh toán cũ của bill.
                if (_ctx.IsEditPaidBill && _ctx.ExistingPayment != null)
                {
                    ExistingPaymentSnapshot p = _ctx.ExistingPayment;
                    _voucherId = p.VoucherId ?? "";
                    _prepaidCardId = p.PrepaidCardId ?? "";
                    _numVoucher.Value = Math.Max(0m, Math.Min(_numVoucher.Maximum, p.Voucher));
                    _numPrepaid.Value = Math.Max(0m, Math.Min(_numPrepaid.Maximum, p.PrepaidCard));
                    _numPoints.Value = Math.Max(0m, Math.Min(_numPoints.Maximum, p.PointsMoney));
                    _numCard.Value = Math.Max(0m, Math.Min(_numCard.Maximum, p.Card));
                    _numTransfer.Value = Math.Max(0m, Math.Min(_numTransfer.Maximum, p.Transfer));
                    if (!string.IsNullOrEmpty(p.AccountId))
                        _cboBank.SelectId(p.AccountId);
                    if (_showOrderRow)
                        _txtOrderNumbers.Text = p.OrderNumbers ?? "";
                    if (_showEmployeeRow && !string.IsNullOrEmpty(p.EmployeeId))
                        _cboEmployee.SelectId(p.EmployeeId);
                }
            }
            finally { _updating = false; }
        }

        protected override void ApplyDialogTheme()
        {
            base.ApplyDialogTheme();
            ThemeTokens t = ThemeManager.Current;
            if (_numNetDue != null)
                _numNetDue.ForeColor = t.Primary;
            if (_lblStatus != null)
                _lblStatus.ForeColor = t.Danger;
            ApplyEInvoiceTheme(t);
        }
    }
}
