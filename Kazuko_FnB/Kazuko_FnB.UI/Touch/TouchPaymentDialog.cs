using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Dialogs;
using Kazuko_FnB.UI.Printing;

namespace Kazuko_FnB.UI.Touch
{
    /// <summary>Ô đang được chọn nhập bằng bàn phím số / nút mệnh giá trên màn G8 Thanh toán.</summary>
    internal enum TouchPaymentInputField
    {
        Cash = 0,
        Card = 1
    }

    /// <summary>
    /// Màn xác nhận thanh toán cảm ứng (G8, đúng bố cục và màu gốc goc-thanh-toan.jpg):
    /// - Tiêu đề "XÁC NHẬN THANH TOÁN".
    /// - Cột trái: 7 mệnh giá 10.000 .. 1.000.000.
    /// - Giữa: Nợ cũ, Tiền hóa đơn, Tổng cộng (đỏ), Khách đưa (+ xóa lùi cam), Thẻ ATM/Visa, Thẻ trả trước (mốc 2), Trả lại.
    /// - Phải: bàn phím số (1 2 3 / 4 5 6 / 7 8 9 / 0 000) và 4 nút In tạm tính, Đóng bill và in, Đóng bill không in, Hủy bỏ.
    /// Phần thao tác, kiểm tra, in và gọi TableService.ExecutePayment nằm ở TouchPaymentDialog.Actions.cs.
    /// </summary>
    internal sealed partial class TouchPaymentDialog : BaseForm, IScreenPreview
    {
        private static readonly decimal[] Denominations =
        {
            10000m, 20000m, 50000m, 100000m, 200000m, 500000m, 1000000m
        };

        internal static Func<PaymentDialogContext, PaymentExecutionResult> PromptOverrideForTest { get; set; }

        private readonly TableService _service;
        private readonly UserSession _session;
        private readonly PaymentDialogContext _ctx;
        private readonly ServiceInvoicePrintCoordinator _invoicePrintCoordinator = new ServiceInvoicePrintCoordinator();
        private readonly bool _built;

        // Khung chính
        private readonly Panel _header = new Panel();
        private readonly Label _lblTitle = new Label { Text = "XÁC NHẬN THANH TOÁN" };
        private readonly Panel _leftCol = new Panel();
        private readonly Panel _centerPanel = new Panel();
        private readonly Panel _rightCol = new Panel();

        // 7 nút mệnh giá
        private readonly TouchButton[] _denomButtons = new TouchButton[Denominations.Length];

        // 7 hàng cột giữa
        private readonly Label[] _rowCaptions = new Label[7];
        private readonly Label _lblOldDebtVal = new Label();
        private readonly Label _lblBillAmountVal = new Label();
        private readonly Label _lblTotalVal = new Label();
        private readonly TouchButton _btnCashVal = new TouchButton { RightAlignText = true };
        private readonly TouchButton _btnBackspace = new TouchButton { Text = "", Glyph = TouchGlyphKind.LeftArrow };
        private readonly TouchButton _btnCardVal = new TouchButton { RightAlignText = true };
        private readonly TouchButton _btnBankAccount = new TouchButton { Text = "Chọn TK", Visible = false };
        private readonly TouchButton _btnPrepaidVal = new TouchButton { Text = "0", RightAlignText = true };
        private readonly Label _lblChangeVal = new Label();
        private readonly Label _lblStatus = new Label();

        // Bàn phím số + 4 nút hành động cột phải
        private readonly List<TouchButton> _digitButtons = new List<TouchButton>();
        private readonly Dictionary<string, TouchButton> _keyMap = new Dictionary<string, TouchButton>(StringComparer.Ordinal);
        private TouchButton _btnZero;
        private TouchButton _btn000;
        private readonly TouchButton _btnTempPrint = new TouchButton { Text = "IN TẠM TÍNH" };
        private readonly TouchButton _btnCloseAndPrint = new TouchButton { Text = "ĐÓNG BILL VÀ IN" };
        private readonly TouchButton _btnCloseNoPrint = new TouchButton { Text = "ĐÓNG BILL KHÔNG IN" };
        private readonly TouchButton _btnCancel = new TouchButton { Text = "HỦY BỎ" };

        private readonly Font _titleFont;
        private readonly Font _denomFont;
        private readonly Font _capFont;
        private readonly Font _valFont;
        private readonly Font _keyFont;
        private readonly Font _actionFont;
        private readonly Font _statusFont;

        private TouchPaymentInputField _activeField = TouchPaymentInputField.Cash;
        private decimal _cashTendered;
        private decimal _cardAmount;
        private string _rawCash = "0";
        private string _rawCard = "0";
        private bool _replaceOnNext = true;
        private string _selectedAccountId = "";
        private bool _dateTransferConfirmed;
        private bool _submitting;
        private bool _completed;

        public PaymentExecutionResult ExecutionResult { get; private set; }
        public bool TempPrinted { get; private set; }

        internal bool SuppressPopup { get; set; }
        internal string LastWarningForTest { get; private set; }
        internal string LastInfoForTest { get; private set; }
        internal string LastPrintMessageForTest { get; private set; }
        internal int ExecuteAttemptsForTest { get; private set; }
        internal IPrintOutputHandler PrintOutputHandlerForTest { get; set; }
        internal IKitchenPrinterStore KitchenPrinterStoreForTest { get; set; }
        internal Func<string, List<PrintTemplateRecord>> PrintTemplateLoaderForTest { get; set; }
        internal Func<string, string, UserSession> ReLoginOverrideForTest { get; set; }
        internal Func<DateTime, DateTime, bool> ConfirmDateTransferOverrideForTest { get; set; }
        internal Func<string, bool> ConfirmDebtOverrideForTest { get; set; }
        internal bool AutoConfirmPromptsForTest { get; set; }

        internal TouchButton DenomButtonForTest(decimal amount)
        {
            for (int i = 0; i < Denominations.Length; i++)
            {
                if (Denominations[i] == amount)
                    return _denomButtons[i];
            }
            return null;
        }
        internal TouchButton KeyForTest(string k) { TouchButton b; return k != null && _keyMap.TryGetValue(k, out b) ? b : null; }
        internal TouchButton BackspaceButtonForTest { get { return _btnBackspace; } }
        internal TouchButton CashFieldForTest { get { return _btnCashVal; } }
        internal TouchButton CardFieldForTest { get { return _btnCardVal; } }
        internal TouchButton PrepaidFieldForTest { get { return _btnPrepaidVal; } }
        internal TouchButton BankAccountButtonForTest { get { return _btnBankAccount; } }
        internal TouchButton TempPrintButtonForTest { get { return _btnTempPrint; } }
        internal TouchButton CloseAndPrintButtonForTest { get { return _btnCloseAndPrint; } }
        internal TouchButton CloseNoPrintButtonForTest { get { return _btnCloseNoPrint; } }
        internal TouchButton CancelButtonForTest { get { return _btnCancel; } }
        internal Label OldDebtLabelForTest { get { return _lblOldDebtVal; } }
        internal Label BillAmountLabelForTest { get { return _lblBillAmountVal; } }
        internal Label TotalLabelForTest { get { return _lblTotalVal; } }
        internal Label ChangeLabelForTest { get { return _lblChangeVal; } }
        internal Label StatusLabelForTest { get { return _lblStatus; } }
        internal decimal CashTenderedForTest { get { return _cashTendered; } }
        internal decimal CardAmountForTest { get { return _cardAmount; } }

        public TouchPaymentDialog(
            TableService service,
            UserSession session,
            PaymentDialogContext context,
            bool dateTransferConfirmed = false)
        {
            if (service == null) throw new ArgumentNullException("service");
            if (session == null) throw new ArgumentNullException("session");
            if (context == null) throw new ArgumentNullException("context");

            _service = service;
            _session = session;
            _ctx = context;
            _dateTransferConfirmed = dateTransferConfirmed;

            Text = "XÁC NHẬN THANH TOÁN";
            FormBorderStyle = FormBorderStyle.None;
            WindowState = FormWindowState.Maximized;
            StartPosition = FormStartPosition.Manual;
            DoubleBuffered = true;
            KeyPreview = true;
            BackColor = TouchPalette.PayBackground;

            _titleFont = TouchPalette.CreateHeadingFont(2f, FontStyle.Bold);
            _denomFont = TouchPalette.CreateHeadingFont(3f, FontStyle.Bold);
            _capFont = TouchPalette.CreateHeadingFont(0f, FontStyle.Bold);
            _valFont = TouchPalette.CreateHeadingFont(5f, FontStyle.Bold);
            _keyFont = TouchPalette.CreateHeadingFont(10f, FontStyle.Bold);
            _actionFont = TouchPalette.CreateHeadingFont(1.5f, FontStyle.Bold);
            _statusFont = TouchPalette.CreateBodyFont(-0.5f, FontStyle.Bold);

            BuildControls();
            InitAmounts();
            _built = true;
            PerformLayout();
        }

        private void BuildControls()
        {
            _header.BackColor = TouchPalette.PayHeaderBack;
            _lblTitle.Font = _titleFont;
            _lblTitle.ForeColor = TouchPalette.TextLight;
            _lblTitle.BackColor = TouchPalette.PayHeaderBack;
            _lblTitle.TextAlign = ContentAlignment.MiddleCenter;
            _header.Controls.Add(_lblTitle);

            _leftCol.BackColor = TouchPalette.PayBackground;
            for (int i = 0; i < Denominations.Length; i++)
            {
                decimal denom = Denominations[i];
                var btn = new TouchButton
                {
                    Text = NumberInput.FormatForDisplay(denom, 0, true),
                    Font = _denomFont,
                    FillColor = TouchPalette.PayDenomBack,
                    ForeColor = TouchPalette.TextLight,
                    BorderColor = TouchPalette.ButtonLightBorder,
                    CornerRadius = 8
                };
                decimal captured = denom;
                btn.Click += delegate { ApplyDenomination(captured); };
                _denomButtons[i] = btn;
                _leftCol.Controls.Add(btn);
            }

            _centerPanel.BackColor = TouchPalette.PayPanelBack;
            string[] captions =
            {
                "NỢ CŨ", "TIỀN HÓA ĐƠN", "TỔNG CỘNG", "KHÁCH ĐƯA",
                "THẺ ATM, VISA", "THẺ TRẢ TRƯỚC", "TRẢ LẠI"
            };
            for (int i = 0; i < captions.Length; i++)
            {
                var lbl = new Label
                {
                    Text = captions[i],
                    Font = _capFont,
                    ForeColor = TouchPalette.TextLight,
                    BackColor = TouchPalette.PayPanelBack,
                    TextAlign = ContentAlignment.MiddleLeft
                };
                _rowCaptions[i] = lbl;
                _centerPanel.Controls.Add(lbl);
            }

            SetupValueLabel(_lblOldDebtVal, TouchPalette.PayReadOnlyBoxBack, TouchPalette.TextDark);
            SetupValueLabel(_lblBillAmountVal, TouchPalette.PayReadOnlyBoxBack, TouchPalette.TextDark);
            SetupValueLabel(_lblTotalVal, TouchPalette.PayTotalBoxBack, TouchPalette.TextLight);
            SetupValueLabel(_lblChangeVal, TouchPalette.PayChangeBoxBack, TouchPalette.TextDark);

            SetupEditableField(_btnCashVal);
            _btnCashVal.Click += delegate { SelectInputField(TouchPaymentInputField.Cash); };

            _btnBackspace.FillColor = TouchPalette.PayBackspaceBack;
            _btnBackspace.ForeColor = TouchPalette.TextLight;
            _btnBackspace.BorderColor = TouchPalette.ButtonLightBorder;
            _btnBackspace.CornerRadius = 8;
            _btnBackspace.Click += delegate { HandleBackspace(); };

            SetupEditableField(_btnCardVal);
            _btnCardVal.Click += delegate { OnCardFieldTapped(); };

            _btnBankAccount.Font = _statusFont;
            _btnBankAccount.FillColor = TouchPalette.PrimaryButtonBack;
            _btnBankAccount.ForeColor = TouchPalette.TextLight;
            _btnBankAccount.BorderColor = TouchPalette.ButtonLightBorder;
            _btnBankAccount.CornerRadius = 6;
            _btnBankAccount.MultiLine = true;
            _btnBankAccount.Click += delegate { PickBankAccount(); };

            _btnPrepaidVal.Font = _valFont;
            _btnPrepaidVal.FillColor = TouchPalette.PayPrepaidBoxBack;
            _btnPrepaidVal.ForeColor = TouchPalette.TextLight;
            _btnPrepaidVal.BorderColor = TouchPalette.ButtonLightBorder;
            _btnPrepaidVal.CornerRadius = 8;
            _btnPrepaidVal.Click += delegate { NotifyPrepaidInProgress(); };

            _lblStatus.Font = _statusFont;
            _lblStatus.ForeColor = TouchPalette.LoginErrorFore;
            _lblStatus.BackColor = TouchPalette.PayPanelBack;
            _lblStatus.TextAlign = ContentAlignment.MiddleLeft;
            _lblStatus.AutoEllipsis = true;

            _centerPanel.Controls.AddRange(new Control[]
            {
                _lblOldDebtVal, _lblBillAmountVal, _lblTotalVal,
                _btnCashVal, _btnBackspace, _btnCardVal, _btnBankAccount,
                _btnPrepaidVal, _lblChangeVal, _lblStatus
            });

            _rightCol.BackColor = TouchPalette.PayBackground;
            string[] digits = { "1", "2", "3", "4", "5", "6", "7", "8", "9" };
            for (int i = 0; i < digits.Length; i++)
                _digitButtons.Add(CreateKeypadButton(digits[i]));
            _btnZero = CreateKeypadButton("0");
            _btn000 = CreateKeypadButton("000");

            SetupActionBtn(_btnTempPrint, TouchPalette.PayTempPrintBack);
            _btnTempPrint.Enabled = SystemConfig.ChoPhepInTamTinh;
            _btnTempPrint.Click += delegate { DoTempPrint(); };

            SetupActionBtn(_btnCloseAndPrint, TouchPalette.PayClosePrintBack);
            _btnCloseAndPrint.Click += delegate { SubmitPayment(true); };

            SetupActionBtn(_btnCloseNoPrint, TouchPalette.PayCloseNoPrintBack);
            _btnCloseNoPrint.Enabled = !SystemConfig.BatBuocInKhiThanhToan;
            _btnCloseNoPrint.Click += delegate { SubmitPayment(false); };

            SetupActionBtn(_btnCancel, TouchPalette.PayCancelBack);
            _btnCancel.Click += delegate { DialogResult = DialogResult.Cancel; Close(); };

            _rightCol.Controls.AddRange(new Control[]
            {
                _btnTempPrint, _btnCloseAndPrint, _btnCloseNoPrint, _btnCancel
            });

            Controls.AddRange(new Control[] { _header, _leftCol, _centerPanel, _rightCol });
        }

        private void SetupValueLabel(Label lbl, Color back, Color fore)
        {
            lbl.Font = _valFont;
            lbl.BackColor = back;
            lbl.ForeColor = fore;
            lbl.TextAlign = ContentAlignment.MiddleRight;
            lbl.Padding = new Padding(6, 0, 10, 0);
            lbl.AutoEllipsis = true;
        }

        private void SetupEditableField(TouchButton btn)
        {
            btn.Font = _valFont;
            btn.FillColor = TouchPalette.InputSurface;
            btn.ForeColor = TouchPalette.TextDark;
            btn.BorderColor = TouchPalette.ButtonLightBorder;
            btn.SelectedBorderColor = TouchPalette.SelectedAreaBorder;
            btn.CornerRadius = 8;
        }

        private TouchButton CreateKeypadButton(string key)
        {
            var btn = new TouchButton
            {
                Text = key,
                Font = _keyFont,
                FillColor = TouchPalette.NumpadKeyBack,
                ForeColor = TouchPalette.TextLight,
                BorderColor = TouchPalette.ButtonLightBorder,
                CornerRadius = 8
            };
            string captured = key;
            btn.Click += delegate { HandleDigitKey(captured); };
            _keyMap[key] = btn;
            _rightCol.Controls.Add(btn);
            return btn;
        }

        private void SetupActionBtn(TouchButton btn, Color fill)
        {
            btn.Font = _actionFont;
            btn.FillColor = fill;
            btn.ForeColor = TouchPalette.TextLight;
            btn.BorderColor = TouchPalette.ButtonLightBorder;
            btn.CornerRadius = 8;
        }

        protected override void OnLayout(LayoutEventArgs levent)
        {
            base.OnLayout(levent);
            int w = ClientSize.Width;
            int h = ClientSize.Height;
            if (!_built || w < 500 || h < 360)
                return;

            float s = DeviceDpi / 96f;
            int pad = Math.Max(6, (int)(8 * s));
            int gap = Math.Max(6, (int)(8 * s));
            int headerH = Math.Max(36, Math.Min((int)(46 * s), h * 6 / 100));
            _header.SetBounds(pad, pad, w - pad * 2, headerH);
            _lblTitle.SetBounds(pad, 0, Math.Max(60, _header.Width - pad * 2), headerH);

            int bodyY = _header.Bottom + gap;
            int bodyH = Math.Max(260, h - bodyY - pad);
            int bodyW = w - pad * 2;

            int leftW = Math.Max((int)(140 * s), bodyW * 14 / 100);
            int rightW = Math.Max((int)(340 * s), bodyW * 38 / 100);
            int centerW = Math.Max(260, bodyW - leftW - rightW - gap * 2);

            _leftCol.SetBounds(pad, bodyY, leftW, bodyH);
            _centerPanel.SetBounds(pad + leftW + gap, bodyY, centerW, bodyH);
            _rightCol.SetBounds(_centerPanel.Right + gap, bodyY, Math.Max(200, w - pad - _centerPanel.Right - gap), bodyH);

            LayoutLeftDenominations(leftW, bodyH, gap);
            LayoutCenterFields(centerW, bodyH, gap, s);
            LayoutRightColumn(_rightCol.Width, bodyH, gap);
        }

        private void LayoutLeftDenominations(int colW, int colH, int gap)
        {
            int count = _denomButtons.Length;
            float rowH = (colH - gap * (count - 1)) / (float)count;
            for (int i = 0; i < count; i++)
            {
                int y1 = (int)Math.Round(i * (rowH + gap));
                int y2 = i == count - 1 ? colH : (int)Math.Round(i * (rowH + gap) + rowH);
                _denomButtons[i].SetBounds(0, y1, colW, Math.Max(32, y2 - y1));
            }
        }

        private void LayoutCenterFields(int colW, int colH, int gap, float s)
        {
            int inPad = Math.Max(10, (int)(12 * s));
            int statusH = Math.Max(20, (int)(22 * s));
            int rowsAreaH = Math.Max(200, colH - inPad * 2 - statusH - (int)(4 * s));
            int rowGap = Math.Max(8, (int)(10 * s));
            float rowH = (rowsAreaH - rowGap * 6) / 7f;

            int innerW = Math.Max(200, colW - inPad * 2);
            int capW = Math.Max((int)(145 * s), innerW * 31 / 100);
            int sideBtnW = Math.Max((int)(96 * s), innerW * 21 / 100);
            int valW = Math.Max(120, innerW - capW - sideBtnW - gap * 2);
            int valX = inPad + capW + gap;
            int sideX = valX + valW + gap;

            Control[] vals =
            {
                _lblOldDebtVal, _lblBillAmountVal, _lblTotalVal,
                _btnCashVal, _btnCardVal, _btnPrepaidVal, _lblChangeVal
            };

            for (int i = 0; i < 7; i++)
            {
                int y1 = inPad + (int)Math.Round(i * (rowH + rowGap));
                int y2 = i == 6 ? inPad + rowsAreaH : inPad + (int)Math.Round(i * (rowH + rowGap) + rowH);
                int bh = Math.Max(32, y2 - y1);
                _rowCaptions[i].SetBounds(inPad, y1, capW, bh);
                vals[i].SetBounds(valX, y1, valW, bh);
                if (i == 3)
                    _btnBackspace.SetBounds(sideX, y1, sideBtnW, bh);
                else if (i == 4)
                    _btnBankAccount.SetBounds(sideX, y1, sideBtnW, bh);
            }

            _lblStatus.SetBounds(inPad, colH - statusH - (int)(4 * s), innerW, statusH);
        }

        private void LayoutRightColumn(int colW, int colH, int gap)
        {
            int padGap = Math.Max(gap, 8);
            int keypadH = (colH - padGap * 2) * 51 / 100;
            int actionsY = keypadH + padGap * 2;
            int actionsH = Math.Max(140, colH - actionsY);

            float cw = (colW - gap * 2) / 3f;
            float krh = (keypadH - gap * 3) / 4f;
            int x0 = 0;
            int x1 = (int)Math.Round(cw + gap);
            int x2 = (int)Math.Round(2 * (cw + gap));
            int w0 = Math.Max(24, x1 - gap);
            int w1 = Math.Max(24, x2 - gap - x1);
            int w2 = Math.Max(24, colW - x2);
            int[] xs = { x0, x1, x2 };
            int[] ws = { w0, w1, w2 };

            for (int r = 0; r < 3; r++)
            {
                int y1 = (int)Math.Round(r * (krh + gap));
                int y2 = (int)Math.Round(r * (krh + gap) + krh);
                int bh = Math.Max(28, y2 - y1);
                for (int c = 0; c < 3; c++)
                    _digitButtons[r * 3 + c].SetBounds(xs[c], y1, ws[c], bh);
            }
            int r3Y = (int)Math.Round(3 * (krh + gap));
            int r3H = Math.Max(28, keypadH - r3Y);
            _btnZero.SetBounds(x0, r3Y, w0, r3H);
            _btn000.SetBounds(x1, r3Y, Math.Max(48, colW - x1), r3H);

            TouchButton[] actionBtns = { _btnTempPrint, _btnCloseAndPrint, _btnCloseNoPrint, _btnCancel };
            float arh = (actionsH - gap * 3) / 4f;
            for (int i = 0; i < actionBtns.Length; i++)
            {
                int y1 = actionsY + (int)Math.Round(i * (arh + gap));
                int y2 = i == actionBtns.Length - 1 ? colH : actionsY + (int)Math.Round(i * (arh + gap) + arh);
                actionBtns[i].SetBounds(0, y1, colW, Math.Max(34, y2 - y1));
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _titleFont.Dispose();
                _denomFont.Dispose();
                _capFont.Dispose();
                _valFont.Dispose();
                _keyFont.Dispose();
                _actionFont.Dispose();
                _statusFont.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
