using System;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Controls;
using Kazuko_FnB.UI.Dialogs;

namespace Kazuko_FnB.UI
{
    /// <summary>Lựa chọn của thu ngân khi đóng hộp nhập người mua HĐĐT ở hộp Thanh toán.</summary>
    internal enum EInvoiceBuyerDialogChoice
    {
        Back = 0,
        Accept = 1,
        PayAndIssueLater = 2
    }

    /// <summary>Kế hoạch đưa bill vào hàng đợi HĐĐT sau khi thanh toán thành công (chuẩn bị trước khi gọi ExecutePayment).</summary>
    internal sealed class EInvoicePaymentPlan
    {
        public bool Proceed { get; set; }
        public bool ShouldEnqueue { get; set; }
        public EInvoiceBuyer Buyer { get; set; }
        public string NeedsManualReason { get; set; }
    }

    /// <summary>
    /// Hộp nhập người mua nhỏ khi thu ngân bật "Xuất HĐĐT" trong hộp Thanh toán
    /// (docs/specs/hddt-appfood-kzpos §2.5, §4 Q1):
    /// - Bill không gắn khách: hộp trống, 2 nút "Đồng ý" và "Quay lại".
    /// - Bill gắn khách nhưng thiếu thông tin bắt buộc: điền sẵn từ hồ sơ khách (Tên đơn vị = tên khách, MST, Địa chỉ, Email),
    ///   hiện sẵn dòng lỗi ở nhãn lỗi và 3 nút "Đồng ý", "Thanh toán, xuất HĐĐT sau", "Quay lại".
    /// Thông tin nhập thêm chỉ lưu vào file HĐĐT, không ghi ngược vào DKHACHHANG.
    /// </summary>
    internal sealed class EInvoicePaymentBuyerDialog : ThemedDialog
    {
        public const string OkButtonText = "Đồng ý";
        public const string PayLaterButtonText = "Thanh toán, xuất HĐĐT sau";
        public const string BackButtonText = "Quay lại";
        public const string PrefillCheckHint = "Tên đơn vị đang lấy theo tên khách, kiểm lại rồi bấm Đồng ý.";

        private readonly EInvoiceBuyer _prefill;
        private readonly string _initialError;
        private readonly bool _allowPayLater;

        private readonly TableLayoutPanel _grid = new TableLayoutPanel { Dock = DockStyle.Top, ColumnCount = 2 };
        private readonly InputBox _txtCompany = new InputBox();
        private readonly InputBox _txtTaxCode = new InputBox();
        private readonly InputBox _txtAddress = new InputBox();
        private readonly InputBox _txtEmail = new InputBox();
        private readonly Label _lblError = new Label { Dock = DockStyle.Top, AutoSize = false, UseMnemonic = false };
        private readonly FlatButton _btnOk;
        private readonly FlatButton _btnPayLater;
        private readonly FlatButton _btnBack;

        public EInvoiceBuyerDialogChoice Choice { get; private set; }
        public EInvoiceBuyer Buyer { get; private set; }
        public string NeedsManualReason { get; private set; }

        internal InputBox CompanyBoxForTest { get { return _txtCompany; } }
        internal InputBox TaxCodeBoxForTest { get { return _txtTaxCode; } }
        internal InputBox AddressBoxForTest { get { return _txtAddress; } }
        internal InputBox EmailBoxForTest { get { return _txtEmail; } }
        internal Label ErrorLabelForTest { get { return _lblError; } }
        internal FlatButton OkButtonForTest { get { return _btnOk; } }
        internal FlatButton PayLaterButtonForTest { get { return _btnPayLater; } }
        internal FlatButton BackButtonForTest { get { return _btnBack; } }

        public EInvoicePaymentBuyerDialog()
            : this(null, null)
        {
        }

        public EInvoicePaymentBuyerDialog(EInvoiceBuyer prefill, string initialError)
            : base(
                "Thông tin người mua HĐĐT",
                "Chỉ lưu vào hóa đơn điện tử, không ghi ngược vào hồ sơ khách hàng.",
                prefill != null || !string.IsNullOrWhiteSpace(initialError) ? 540 : 480,
                320)
        {
            _prefill = prefill;
            _allowPayLater = prefill != null || !string.IsNullOrWhiteSpace(initialError);
            _initialError = ComputeInitialError(prefill, initialError);

            float s = Dpi;
            _btnOk = AddButton(OkButtonText, "primary", delegate { TryAccept(); });
            if (_allowPayLater)
                _btnPayLater = AddButton(PayLaterButtonText, null, delegate { ChoosePayLater(); });
            _btnBack = AddButton(BackButtonText, null, delegate
            {
                Choice = EInvoiceBuyerDialogChoice.Back;
                DialogResult = DialogResult.Cancel;
                Close();
            });
            AcceptButton = _btnOk;
            CancelButton = _btnBack;

            BuildBody(s);
            CompactFooter();
            ApplyPrefill();
            ApplyDialogTheme();
            Shown += delegate { FocusInitialField(); };
        }

        /// <summary>Tạo bản điền sẵn từ khách gắn bill: Tên đơn vị = tên khách, giữ MST/Địa chỉ/Email/SĐT/Mã khách.</summary>
        public static EInvoiceBuyer BuildPrefillFromCustomer(EInvoiceBuyer customerBuyer)
        {
            if (customerBuyer == null)
                return null;
            string company = !string.IsNullOrWhiteSpace(customerBuyer.CompanyName)
                ? customerBuyer.CompanyName
                : customerBuyer.BuyerName;
            return new EInvoiceBuyer
            {
                IsWalkIn = false,
                CustomerCode = customerBuyer.CustomerCode,
                BuyerName = customerBuyer.BuyerName,
                CompanyName = company,
                TaxCode = customerBuyer.TaxCode,
                CitizenId = customerBuyer.CitizenId,
                Address = customerBuyer.Address,
                Email = customerBuyer.Email,
                Phone = customerBuyer.Phone,
                BudgetUnitCode = customerBuyer.BudgetUnitCode
            };
        }

        private static string ComputeInitialError(EInvoiceBuyer prefill, string initialError)
        {
            if (prefill != null)
            {
                string prefilledErr = EInvoiceBuyerRules.Validate(EInvoiceBuyerRules.Normalize(prefill));
                if (!string.IsNullOrWhiteSpace(prefilledErr))
                    return prefilledErr;
                // Bản điền sẵn đã đủ (thường chỉ thiếu Tên đơn vị, đã lấy theo tên khách): nhắc kiểm lại, không báo lỗi cũ.
                return PrefillCheckHint;
            }
            return string.IsNullOrWhiteSpace(initialError) ? "" : initialError.Trim();
        }

        private void BuildBody(float s)
        {
            _grid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 118 * s));
            _grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));

            int row = 0;
            AddFieldRow(ref row, "Tên đơn vị", _txtCompany, s);
            AddFieldRow(ref row, "Mã số thuế", _txtTaxCode, s);
            AddFieldRow(ref row, "Địa chỉ", _txtAddress, s);
            AddFieldRow(ref row, "Email", _txtEmail, s);
            _grid.RowCount = row;
            _grid.Height = row * (int)(38 * s) + (int)(4 * s);

            _lblError.Height = (int)(38 * s);
            _lblError.TextAlign = ContentAlignment.MiddleLeft;
            _lblError.Font = new Font(ThemeManager.BodyFontName, ThemeManager.SmallFontSize, FontStyle.Bold);

            Body.Controls.Add(_lblError);
            Body.Controls.Add(_grid);

            int bodyH = _grid.Height + _lblError.Height + (int)(8 * s);
            FitBody(_allowPayLater ? 520 : 460, Math.Max(190, (int)Math.Ceiling(bodyH / s)));
        }

        private void AddFieldRow(ref int row, string caption, InputBox box, float s)
        {
            _grid.RowStyles.Add(new RowStyle(SizeType.Absolute, 38 * s));
            var lbl = new Label
            {
                Text = caption,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft,
                UseMnemonic = false,
                Font = new Font(ThemeManager.BodyFontName, ThemeManager.BodyFontSize)
            };
            box.Dock = DockStyle.Fill;
            box.Margin = new Padding(2, 4, 0, 4);
            box.Inner.Font = new Font(ThemeManager.BodyFontName, ThemeManager.BodyFontSize);
            _grid.Controls.Add(lbl, 0, row);
            _grid.Controls.Add(box, 1, row);
            row++;
        }

        private void ApplyPrefill()
        {
            if (_prefill != null)
            {
                string company = !string.IsNullOrWhiteSpace(_prefill.CompanyName)
                    ? _prefill.CompanyName
                    : (_prefill.BuyerName ?? "");
                _txtCompany.Text = company;
                _txtTaxCode.Text = _prefill.TaxCode ?? "";
                _txtAddress.Text = _prefill.Address ?? "";
                _txtEmail.Text = _prefill.Email ?? "";
            }
            _lblError.Text = _initialError ?? "";
        }

        private void FocusInitialField()
        {
            if (_prefill != null)
            {
                if (string.IsNullOrWhiteSpace(_txtCompany.Text))
                {
                    _txtCompany.Focus();
                    return;
                }
                if (string.IsNullOrWhiteSpace(_txtAddress.Text))
                {
                    _txtAddress.Focus();
                    return;
                }
            }
            _txtCompany.Focus();
        }

        private void TryAccept()
        {
            EInvoiceBuyer candidate = EInvoiceBuyerRules.Normalize(new EInvoiceBuyer
            {
                IsWalkIn = false,
                CustomerCode = _prefill == null ? null : _prefill.CustomerCode,
                BuyerName = _prefill == null ? null : _prefill.BuyerName,
                CompanyName = _txtCompany.Text,
                TaxCode = _txtTaxCode.Text,
                CitizenId = _prefill == null ? null : _prefill.CitizenId,
                Address = _txtAddress.Text,
                Email = _txtEmail.Text,
                Phone = _prefill == null ? null : _prefill.Phone,
                BudgetUnitCode = _prefill == null ? null : _prefill.BudgetUnitCode
            });
            string err = EInvoiceBuyerRules.Validate(candidate);
            if (err != null)
            {
                _lblError.Text = err;
                return;
            }
            _lblError.Text = "";
            Buyer = candidate;
            NeedsManualReason = null;
            Choice = EInvoiceBuyerDialogChoice.Accept;
            DialogResult = DialogResult.OK;
            Close();
        }

        private void ChoosePayLater()
        {
            Buyer = null;
            string reason = !string.IsNullOrWhiteSpace(_lblError.Text) ? _lblError.Text : _initialError;
            // Câu nhắc không phải lý do: để trống, bên gọi dùng câu lỗi gốc của hồ sơ khách.
            NeedsManualReason = reason == PrefillCheckHint ? null : reason;
            Choice = EInvoiceBuyerDialogChoice.PayAndIssueLater;
            DialogResult = DialogResult.OK;
            Close();
        }

        protected override void ApplyDialogTheme()
        {
            base.ApplyDialogTheme();
            if (_lblError != null)
                _lblError.ForeColor = ThemeManager.Current.Danger;
        }
    }

    /// <summary>Điều phối dùng chung giữa hộp Thanh toán desktop và cảm ứng cho nút "Xuất HĐĐT".</summary>
    internal static class EInvoicePaymentCoordinator
    {
        public const string ToggleCaption = "Xuất HĐĐT";
        public const string ToggleNote = "Chỉ chọn khi khách cần lấy hóa đơn";

        public static string FormatEnqueueFailureWarning(string errorMessage)
        {
            return "Đã thanh toán, chưa đưa được vào hàng đợi HĐĐT: "
                + (string.IsNullOrWhiteSpace(errorMessage) ? "Lỗi không xác định." : errorMessage.Trim())
                + " Xuất tay ở Danh sách HĐĐT.";
        }

        /// <summary>
        /// Kiểm thông tin người mua TRƯỚC khi gọi ExecutePayment.
        /// Trả Proceed = false khi người dùng chọn Quay lại (không thanh toán).
        /// </summary>
        public static EInvoicePaymentPlan PrepareBeforePayment(
            IWin32Window owner,
            string databasePath,
            string customerId,
            bool suppressPopup,
            bool autoConfirmPrompts,
            Func<EInvoiceBuyer> buyerPromptOverride,
            Func<EInvoiceBuyer, string, EInvoicePaymentPlan> incompleteCustomerPromptOverride)
        {
            string cid = (customerId ?? "").Trim();
            if (cid.Length == 0)
            {
                EInvoiceBuyer buyer;
                if (buyerPromptOverride != null)
                {
                    buyer = buyerPromptOverride();
                }
                else if (suppressPopup)
                {
                    buyer = null;
                }
                else
                {
                    using (var dlg = new EInvoicePaymentBuyerDialog())
                        buyer = dlg.ShowDialog(owner) == DialogResult.OK && dlg.Choice == EInvoiceBuyerDialogChoice.Accept
                            ? dlg.Buyer
                            : null;
                }
                if (buyer == null)
                    return new EInvoicePaymentPlan { Proceed = false };
                buyer = EInvoiceBuyerRules.Normalize(buyer);
                if (EInvoiceBuyerRules.Validate(buyer) != null)
                    return new EInvoicePaymentPlan { Proceed = false };
                return new EInvoicePaymentPlan
                {
                    Proceed = true,
                    ShouldEnqueue = true,
                    Buyer = buyer
                };
            }

            EInvoiceBuyer custBuyer;
            string err;
            bool found = EInvoicePaymentService.PrepareBuyerForCustomer(databasePath, cid, out custBuyer, out err);
            if (!found)
                return new EInvoicePaymentPlan { Proceed = true, ShouldEnqueue = false };

            if (err != null)
            {
                EInvoiceBuyer prefill = EInvoicePaymentBuyerDialog.BuildPrefillFromCustomer(custBuyer);
                string prefilledErr = EInvoiceBuyerRules.Validate(EInvoiceBuyerRules.Normalize(prefill));
                string displayErr = !string.IsNullOrWhiteSpace(prefilledErr) ? prefilledErr : err;

                if (incompleteCustomerPromptOverride != null)
                {
                    EInvoicePaymentPlan overridden = incompleteCustomerPromptOverride(prefill, displayErr);
                    return overridden ?? new EInvoicePaymentPlan { Proceed = false };
                }
                if (autoConfirmPrompts)
                {
                    return new EInvoicePaymentPlan
                    {
                        Proceed = true,
                        ShouldEnqueue = true,
                        Buyer = null,
                        NeedsManualReason = displayErr
                    };
                }
                if (suppressPopup)
                    return new EInvoicePaymentPlan { Proceed = false };

                using (var dlg = new EInvoicePaymentBuyerDialog(prefill, displayErr))
                {
                    if (dlg.ShowDialog(owner) != DialogResult.OK)
                        return new EInvoicePaymentPlan { Proceed = false };
                    if (dlg.Choice == EInvoiceBuyerDialogChoice.Accept && dlg.Buyer != null)
                    {
                        return new EInvoicePaymentPlan
                        {
                            Proceed = true,
                            ShouldEnqueue = true,
                            Buyer = dlg.Buyer
                        };
                    }
                    if (dlg.Choice == EInvoiceBuyerDialogChoice.PayAndIssueLater)
                    {
                        return new EInvoicePaymentPlan
                        {
                            Proceed = true,
                            ShouldEnqueue = true,
                            Buyer = null,
                            NeedsManualReason = string.IsNullOrWhiteSpace(dlg.NeedsManualReason) ? displayErr : dlg.NeedsManualReason
                        };
                    }
                    return new EInvoicePaymentPlan { Proceed = false };
                }
            }

            return new EInvoicePaymentPlan
            {
                Proceed = true,
                ShouldEnqueue = true,
                Buyer = custBuyer
            };
        }
    }
}
