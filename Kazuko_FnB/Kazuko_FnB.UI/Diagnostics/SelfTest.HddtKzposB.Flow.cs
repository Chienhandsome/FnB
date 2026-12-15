using System;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Dialogs;
using Kazuko_FnB.UI.Touch;

namespace Kazuko_FnB.UI.Diagnostics
{
    public static partial class SelfTest
    {
        private static void HddtKzposBAc5bManualSuccessTests(HddtKzposBEnv env)
        {
            HddtKzposBSaveConnection(env, SimulatedEInvoiceProvider.ProviderCode, true, EInvoiceIssueMode.Manual);
            string hddtPath = EInvoiceStore.EnsureCreated(env.TempDb);
            var autoRepo = new EInvoiceAutoRepository(hddtPath);

            // Desktop: Thủ công + mặc định tắt -> bật nút + thanh toán bill có khách đủ thông tin
            ServiceOrderHeader dtBill = HddtKzposBOpenBill(env, "5BD", env.CustValidId);
            PaymentDialogContext dtCtx = env.TableService.PreparePayment(dtBill.Id, dtBill.TableId);
            bool dtVisible = false, dtDefaultOff = false, dtNoteOk = false, dtDialogOk = false;
            using (var dlg = new PaymentDialog(env.TableService, env.Session, dtCtx) { SuppressPopup = true, AutoConfirmPromptsForTest = true })
            {
                ShowFormOffscreen(dlg, dlg.Size);
                try
                {
                    dtVisible = dlg.EInvoiceCheckForTest.Visible;
                    dtDefaultOff = !dlg.EInvoiceCheckForTest.Checked;
                    dtNoteOk = dlg.EInvoiceNoteForTest.Visible && dlg.EInvoiceNoteForTest.Text == EInvoicePaymentCoordinator.ToggleNote;
                    dlg.EInvoiceCheckForTest.Checked = true;
                    Application.DoEvents();
                    dlg.NoPrintButtonForTest.PerformClick();
                    Application.DoEvents();
                    dtDialogOk = dlg.DialogResult == DialogResult.OK && dlg.ExecutionResult != null && dlg.ExecutionResult.Ok;
                }
                finally { if (!dlg.IsDisposed) dlg.Close(); }
            }

            EInvoiceAutoItem dtQueued = autoRepo.GetByBillId(dtBill.Id);
            bool dtQueuedOk = dtQueued != null && dtQueued.Source == EInvoiceAutoSource.PaymentDialog
                && dtQueued.State == EInvoiceAutoState.Waiting;

            // Cảm ứng: Thủ công + mặc định tắt -> bấm nút bật + thanh toán bill có khách đủ thông tin
            ServiceOrderHeader tcBill = HddtKzposBOpenBill(env, "5BT", env.CustValidId);
            PaymentDialogContext tcCtx = env.TableService.PreparePayment(tcBill.Id, tcBill.TableId);
            bool tcVisible = false, tcDefaultOff = false, tcNoteOk = false, tcToggledOn = false, tcDialogOk = false;
            string tcClip = "";
            using (var dlg = new TouchPaymentDialog(env.TableService, env.Session, tcCtx, false) { SuppressPopup = true, AutoConfirmPromptsForTest = true })
            {
                ShowFormOffscreen(dlg, new Size(1366, 768));
                try
                {
                    tcVisible = dlg.EInvoiceToggleForTest.Visible;
                    tcDefaultOff = !dlg.EInvoiceSelectedForTest;
                    tcNoteOk = dlg.EInvoiceNoteForTest.Visible && dlg.EInvoiceNoteForTest.Text == EInvoicePaymentCoordinator.ToggleNote;
                    tcClip = FindClippedControls(dlg);
                    dlg.EInvoiceToggleForTest.PerformClick();
                    Application.DoEvents();
                    tcToggledOn = dlg.EInvoiceSelectedForTest;
                    dlg.CloseNoPrintButtonForTest.PerformClick();
                    Application.DoEvents();
                    tcDialogOk = dlg.DialogResult == DialogResult.OK && dlg.ExecutionResult != null && dlg.ExecutionResult.Ok;
                }
                finally { if (!dlg.IsDisposed) dlg.Close(); }
            }

            EInvoiceAutoItem tcQueued = autoRepo.GetByBillId(tcBill.Id);
            bool tcQueuedOk = tcQueued != null && tcQueued.Source == EInvoiceAutoSource.PaymentDialog
                && tcQueued.State == EInvoiceAutoState.Waiting;

            // Chạy một vòng hàng đợi với SimulatedEInvoiceProvider -> cả 2 bill xuất Thành công
            var queue = new EInvoiceAutoQueue();
            queue.RunOnceFor(env.TempDb, env.Session, DbHelper.Now().AddSeconds(5));

            EInvoiceAutoItem dtAfter = autoRepo.GetByBillId(dtBill.Id);
            EInvoiceAutoItem tcAfter = autoRepo.GetByBillId(tcBill.Id);
            EInvoiceRecord dtRec = EInvoiceService.FindHoldingRecord(env.TempDb, dtBill.Id);
            EInvoiceRecord tcRec = EInvoiceService.FindHoldingRecord(env.TempDb, tcBill.Id);

            bool ok = dtVisible && dtDefaultOff && dtNoteOk && dtDialogOk && dtQueuedOk
                && tcVisible && tcDefaultOff && tcNoteOk && tcToggledOn && tcDialogOk && tcQueuedOk
                && string.IsNullOrEmpty(tcClip)
                && dtAfter != null && dtAfter.State == EInvoiceAutoState.Done
                && tcAfter != null && tcAfter.State == EInvoiceAutoState.Done
                && dtRec != null && dtRec.Status == EInvoiceStatus.Succeeded
                && tcRec != null && tcRec.Status == EInvoiceStatus.Succeeded;

            Check("hddt-kzpos-b AC5b: Thủ công + nút bật + khách đủ thông tin → HDDT_TUDONG NGUON=1, hàng đợi chạy 1 vòng xuất Thành công (desktop & cảm ứng)",
                ok,
                "dt=" + dtVisible + "/" + dtQueuedOk + "/" + (dtRec == null ? "null" : dtRec.Status.ToString())
                + ", tc=" + tcVisible + "/" + tcQueuedOk + "/" + (tcRec == null ? "null" : tcRec.Status.ToString())
                + ", clip=" + SingleLine(tcClip));
        }

        private static void HddtKzposBAc5cMissingBuyerInfoTests(HddtKzposBEnv env)
        {
            HddtKzposBSaveConnection(env, SimulatedEInvoiceProvider.ProviderCode, true, EInvoiceIssueMode.Manual);
            string hddtPath = EInvoiceStore.EnsureCreated(env.TempDb);
            var autoRepo = new EInvoiceAutoRepository(hddtPath);

            // Desktop: khách có MST thiếu địa chỉ -> mở hộp EInvoicePaymentBuyerDialog điền sẵn từ khách (3 nút + dòng lỗi sẵn):
            // 1) Quay lại -> bill chưa thanh toán, không vào hàng đợi
            // 2) Nhập thêm Địa chỉ rồi Đồng ý -> bill thanh toán, NGUON=1, lưu đúng NGUOIMUA, hàng đợi xuất Thành công, KHÔNG ghi ngược DKHACHHANG
            ServiceOrderHeader dtBill = HddtKzposBOpenBill(env, "5CD", env.CustMissingAddrId);
            PaymentDialogContext dtCtx = env.TableService.PreparePayment(dtBill.Id, dtBill.TableId);
            bool prefillOk = false, stayOpenOnEmptyAddr = false, dtUnpaidOnBack = false, dtNoQueueOnBack = false, dtPaidOnAccept = false;
            using (var dlg = new PaymentDialog(env.TableService, env.Session, dtCtx) { SuppressPopup = true })
            {
                ShowFormOffscreen(dlg, dlg.Size);
                try
                {
                    dlg.EInvoiceCheckForTest.Checked = true;

                    // Nhánh 1: Quay lại trên hộp thật điền sẵn từ khách
                    dlg.EInvoiceIncompleteCustomerPromptForTest = (prefill, err) =>
                    {
                        using (var bDlg = new EInvoicePaymentBuyerDialog(prefill, err))
                        {
                            ShowFormOffscreen(bDlg, bDlg.Size);
                            try
                            {
                                prefillOk = bDlg.CompanyBoxForTest.Text == env.CustMissingAddrName
                                    && bDlg.TaxCodeBoxForTest.Text == "0101234567"
                                    && bDlg.AddressBoxForTest.Text == ""
                                    && bDlg.EmailBoxForTest.Text == "thieudc@example.com"
                                    && bDlg.ErrorLabelForTest.Text.IndexOf("Địa chỉ", StringComparison.Ordinal) >= 0
                                    && bDlg.ErrorLabelForTest.ForeColor == ThemeManager.Current.Danger
                                    && bDlg.OkButtonForTest.Text == EInvoicePaymentBuyerDialog.OkButtonText
                                    && bDlg.PayLaterButtonForTest != null
                                    && bDlg.PayLaterButtonForTest.Visible
                                    && bDlg.PayLaterButtonForTest.Text == EInvoicePaymentBuyerDialog.PayLaterButtonText
                                    && bDlg.BackButtonForTest.Text == EInvoicePaymentBuyerDialog.BackButtonText;
                                bDlg.BackButtonForTest.PerformClick();
                                Application.DoEvents();
                                return new EInvoicePaymentPlan { Proceed = bDlg.DialogResult == DialogResult.OK };
                            }
                            finally { if (!bDlg.IsDisposed) bDlg.Close(); }
                        }
                    };
                    dlg.NoPrintButtonForTest.PerformClick();
                    Application.DoEvents();
                    dtUnpaidOnBack = !HddtKzposBIsBillPaid(env.TempDb, dtBill.Id) && dlg.DialogResult != DialogResult.OK;
                    dtNoQueueOnBack = autoRepo.GetByBillId(dtBill.Id) == null;

                    // Nhánh 2: Bấm Đồng ý khi còn thiếu Địa chỉ -> giữ hộp mở; nhập Địa chỉ rồi Đồng ý -> thanh toán + lưu NGUOIMUA
                    dlg.EInvoiceIncompleteCustomerPromptForTest = (prefill, err) =>
                    {
                        using (var bDlg = new EInvoicePaymentBuyerDialog(prefill, err))
                        {
                            ShowFormOffscreen(bDlg, bDlg.Size);
                            try
                            {
                                bDlg.OkButtonForTest.PerformClick();
                                Application.DoEvents();
                                stayOpenOnEmptyAddr = !bDlg.IsDisposed && bDlg.Visible && bDlg.DialogResult == DialogResult.None;

                                bDlg.AddressBoxForTest.Text = "88 Hai Ba Trung, Q1";
                                bDlg.OkButtonForTest.PerformClick();
                                Application.DoEvents();
                                return new EInvoicePaymentPlan
                                {
                                    Proceed = bDlg.DialogResult == DialogResult.OK && bDlg.Choice == EInvoiceBuyerDialogChoice.Accept,
                                    ShouldEnqueue = true,
                                    Buyer = bDlg.Buyer
                                };
                            }
                            finally { if (!bDlg.IsDisposed) bDlg.Close(); }
                        }
                    };
                    dlg.NoPrintButtonForTest.PerformClick();
                    Application.DoEvents();
                    dtPaidOnAccept = dlg.DialogResult == DialogResult.OK && HddtKzposBIsBillPaid(env.TempDb, dtBill.Id);
                }
                finally { if (!dlg.IsDisposed) dlg.Close(); }
            }

            EInvoiceAutoItem dtQueued = autoRepo.GetByBillId(dtBill.Id);
            EInvoiceBuyer dtSavedBuyer = dtQueued == null ? null : EInvoiceBuyerRules.Decode(dtQueued.BuyerData);
            bool dtQueuedBuyerOk = dtQueued != null && dtQueued.Source == EInvoiceAutoSource.PaymentDialog
                && dtQueued.State == EInvoiceAutoState.Waiting
                && dtSavedBuyer != null && !dtSavedBuyer.IsWalkIn
                && dtSavedBuyer.CompanyName == env.CustMissingAddrName
                && dtSavedBuyer.TaxCode == "0101234567"
                && dtSavedBuyer.Address == "88 Hai Ba Trung, Q1"
                && dtSavedBuyer.Email == "thieudc@example.com";

            var queue = new EInvoiceAutoQueue();
            queue.RunOnceFor(env.TempDb, env.Session, DbHelper.Now().AddSeconds(5));
            EInvoiceRecord dtIssued = EInvoiceService.FindHoldingRecord(env.TempDb, dtBill.Id);
            bool dtIssuedOk = dtIssued != null && dtIssued.Status == EInvoiceStatus.Succeeded
                && dtIssued.Buyer != null
                && dtIssued.Buyer.CompanyName == env.CustMissingAddrName
                && dtIssued.Buyer.TaxCode == "0101234567"
                && dtIssued.Buyer.Address == "88 Hai Ba Trung, Q1"
                && dtIssued.Buyer.Email == "thieudc@example.com";
            CustomerRow custAfter = new CustomerRepository(env.TempDb).LoadCustomer(env.CustMissingAddrId);
            bool custUntouched = custAfter != null && string.IsNullOrEmpty(custAfter.Address);

            // Cảm ứng: nhánh Quay lại chưa trả; nhánh "Thanh toán, xuất HĐĐT sau" trên hộp thật -> đã thanh toán & Cần xuất tay
            ServiceOrderHeader tcBill = HddtKzposBOpenBill(env, "5CT", env.CustMissingAddrId);
            PaymentDialogContext tcCtx = env.TableService.PreparePayment(tcBill.Id, tcBill.TableId);
            string tcCapturedReason = null;
            bool tcUnpaidOnBack = false, tcPaidOnPayLater = false;
            using (var dlg = new TouchPaymentDialog(env.TableService, env.Session, tcCtx, false) { SuppressPopup = true })
            {
                ShowFormOffscreen(dlg, new Size(1366, 768));
                try
                {
                    dlg.EInvoiceToggleForTest.PerformClick();
                    dlg.EInvoiceIncompleteCustomerPromptForTest = (prefill, err) => new EInvoicePaymentPlan { Proceed = false };
                    dlg.CloseNoPrintButtonForTest.PerformClick();
                    Application.DoEvents();
                    tcUnpaidOnBack = !HddtKzposBIsBillPaid(env.TempDb, tcBill.Id) && dlg.ExecuteAttemptsForTest == 0;

                    dlg.EInvoiceIncompleteCustomerPromptForTest = (prefill, err) =>
                    {
                        using (var bDlg = new EInvoicePaymentBuyerDialog(prefill, err))
                        {
                            ShowFormOffscreen(bDlg, bDlg.Size);
                            try
                            {
                                bDlg.PayLaterButtonForTest.PerformClick();
                                Application.DoEvents();
                                tcCapturedReason = bDlg.NeedsManualReason;
                                return new EInvoicePaymentPlan
                                {
                                    Proceed = bDlg.DialogResult == DialogResult.OK && bDlg.Choice == EInvoiceBuyerDialogChoice.PayAndIssueLater,
                                    ShouldEnqueue = true,
                                    Buyer = null,
                                    NeedsManualReason = bDlg.NeedsManualReason
                                };
                            }
                            finally { if (!bDlg.IsDisposed) bDlg.Close(); }
                        }
                    };
                    dlg.CloseNoPrintButtonForTest.PerformClick();
                    Application.DoEvents();
                    tcPaidOnPayLater = dlg.DialogResult == DialogResult.OK && HddtKzposBIsBillPaid(env.TempDb, tcBill.Id);
                }
                finally { if (!dlg.IsDisposed) dlg.Close(); }
            }
            EInvoiceAutoItem tcItem = autoRepo.GetByBillId(tcBill.Id);
            bool tcManualOk = tcItem != null && tcItem.Source == EInvoiceAutoSource.PaymentDialog
                && tcItem.State == EInvoiceAutoState.NeedsManual && !string.IsNullOrEmpty(tcCapturedReason)
                && tcItem.Reason == tcCapturedReason;

            Check("hddt-kzpos-b AC5c: khách thiếu thông tin mở hộp người mua điền sẵn (3 nút), bổ sung Địa chỉ → xuất Thành công không sửa DKHACHHANG; Thanh toán sau → Cần xuất tay; Quay lại chưa trả",
                prefillOk && stayOpenOnEmptyAddr && dtUnpaidOnBack && dtNoQueueOnBack && dtPaidOnAccept
                && dtQueuedBuyerOk && dtIssuedOk && custUntouched
                && tcUnpaidOnBack && tcPaidOnPayLater && tcManualOk,
                "prefill=" + prefillOk + ", stay=" + stayOpenOnEmptyAddr + ", dtBack=" + dtUnpaidOnBack + "/" + dtNoQueueOnBack
                + ", dtOk=" + dtQueuedBuyerOk + "/" + dtIssuedOk + ", custUntouched=" + custUntouched
                + ", tcBack=" + tcUnpaidOnBack + ", tcManual=" + tcManualOk);
        }

        private static void HddtKzposBWalkInBuyerTests(HddtKzposBEnv env)
        {
            HddtKzposBSaveConnection(env, SimulatedEInvoiceProvider.ProviderCode, true, EInvoiceIssueMode.Manual);
            string hddtPath = EInvoiceStore.EnsureCreated(env.TempDb);
            var autoRepo = new EInvoiceAutoRepository(hddtPath);

            // Hộp người mua khi bill không gắn khách: hộp trống, chỉ 2 nút (Đồng ý, Quay lại), báo lỗi tại chỗ không đóng
            bool twoButtonsOnly = false, buyerDlgErrStaysOpen = false, buyerDlgBackCancel = false, buyerDlgOk = false;
            EInvoiceBuyer capturedBuyer = null;
            using (var dlg = new EInvoicePaymentBuyerDialog())
            {
                ShowFormOffscreen(dlg, dlg.Size);
                try
                {
                    twoButtonsOnly = dlg.PayLaterButtonForTest == null
                        && dlg.CompanyBoxForTest.Text == ""
                        && dlg.ErrorLabelForTest.Text == "";
                    dlg.CompanyBoxForTest.Text = "Cong Ty TNHH Kazuko";
                    dlg.TaxCodeBoxForTest.Text = "0312345678";
                    dlg.AddressBoxForTest.Text = "";
                    dlg.OkButtonForTest.PerformClick();
                    Application.DoEvents();
                    buyerDlgErrStaysOpen = !dlg.IsDisposed && dlg.Visible
                        && dlg.DialogResult == DialogResult.None
                        && !string.IsNullOrEmpty(dlg.ErrorLabelForTest.Text)
                        && dlg.ErrorLabelForTest.ForeColor == ThemeManager.Current.Danger;

                    dlg.AddressBoxForTest.Text = "99 Nguyen Hue, Q1";
                    dlg.EmailBoxForTest.Text = "ketoan@kazuko.vn";
                    dlg.OkButtonForTest.PerformClick();
                    Application.DoEvents();
                    buyerDlgOk = dlg.DialogResult == DialogResult.OK && dlg.Choice == EInvoiceBuyerDialogChoice.Accept
                        && dlg.Buyer != null && !dlg.Buyer.IsWalkIn
                        && dlg.Buyer.CompanyName == "Cong Ty TNHH Kazuko"
                        && dlg.Buyer.TaxCode == "0312345678"
                        && dlg.Buyer.Address == "99 Nguyen Hue, Q1"
                        && dlg.Buyer.Email == "ketoan@kazuko.vn";
                    capturedBuyer = dlg.Buyer;
                }
                finally { if (!dlg.IsDisposed) dlg.Close(); }
            }
            using (var dlgCancel = new EInvoicePaymentBuyerDialog())
            {
                ShowFormOffscreen(dlgCancel, dlgCancel.Size);
                try
                {
                    dlgCancel.BackButtonForTest.PerformClick();
                    Application.DoEvents();
                    buyerDlgBackCancel = dlgCancel.DialogResult == DialogResult.Cancel
                        && dlgCancel.Choice == EInvoiceBuyerDialogChoice.Back
                        && dlgCancel.Buyer == null;
                }
                finally { if (!dlgCancel.IsDisposed) dlgCancel.Close(); }
            }

            // Bill không gắn khách: Quay lại không thanh toán; nhập đủ -> lưu NGUOIMUA đúng và hàng đợi xuất đúng người mua đó
            ServiceOrderHeader bill = HddtKzposBOpenBill(env, "WALK", null);
            PaymentDialogContext ctx = env.TableService.PreparePayment(bill.Id, bill.TableId);
            bool unpaidOnCancel = false, paidOnOk = false;
            using (var pay = new PaymentDialog(env.TableService, env.Session, ctx) { SuppressPopup = true })
            {
                ShowFormOffscreen(pay, pay.Size);
                try
                {
                    pay.EInvoiceCheckForTest.Checked = true;
                    pay.EInvoiceBuyerPromptForTest = () => null;
                    pay.NoPrintButtonForTest.PerformClick();
                    Application.DoEvents();
                    unpaidOnCancel = !HddtKzposBIsBillPaid(env.TempDb, bill.Id);

                    pay.EInvoiceBuyerPromptForTest = () => capturedBuyer;
                    pay.NoPrintButtonForTest.PerformClick();
                    Application.DoEvents();
                    paidOnOk = pay.DialogResult == DialogResult.OK && HddtKzposBIsBillPaid(env.TempDb, bill.Id);
                }
                finally { if (!pay.IsDisposed) pay.Close(); }
            }

            EInvoiceAutoItem queued = autoRepo.GetByBillId(bill.Id);
            EInvoiceBuyer decoded = queued == null ? null : EInvoiceBuyerRules.Decode(queued.BuyerData);
            bool savedOk = queued != null && queued.Source == EInvoiceAutoSource.PaymentDialog
                && decoded != null && !decoded.IsWalkIn
                && decoded.CompanyName == "Cong Ty TNHH Kazuko"
                && decoded.TaxCode == "0312345678"
                && decoded.Address == "99 Nguyen Hue, Q1"
                && decoded.Email == "ketoan@kazuko.vn";

            var queue = new EInvoiceAutoQueue();
            queue.RunOnceFor(env.TempDb, env.Session, DbHelper.Now().AddSeconds(5));
            EInvoiceRecord rec = EInvoiceService.FindHoldingRecord(env.TempDb, bill.Id);
            bool issuedWithSameBuyer = rec != null && rec.Status == EInvoiceStatus.Succeeded
                && rec.Buyer != null && !rec.Buyer.IsWalkIn
                && rec.Buyer.CompanyName == "Cong Ty TNHH Kazuko"
                && rec.Buyer.TaxCode == "0312345678"
                && rec.Buyer.Address == "99 Nguyen Hue, Q1"
                && rec.Buyer.Email == "ketoan@kazuko.vn";

            Check("hddt-kzpos-b bill không gắn khách: hộp người mua 2 nút kiểm lỗi tại chỗ, Quay lại không trả, nhập đủ lưu đúng NGUOIMUA và hàng đợi dùng đúng người mua",
                twoButtonsOnly && buyerDlgErrStaysOpen && buyerDlgBackCancel && buyerDlgOk && unpaidOnCancel && paidOnOk && savedOk && issuedWithSameBuyer,
                "2btn=" + twoButtonsOnly + ", errStay=" + buyerDlgErrStaysOpen + ", back=" + buyerDlgBackCancel + ", ok=" + buyerDlgOk
                + ", unpaid=" + unpaidOnCancel + ", saved=" + savedOk + ", issued=" + issuedWithSameBuyer);
        }

        private static void HddtKzposBEnqueueErrorAndThemeTests(HddtKzposBEnv env)
        {
            HddtKzposBSaveConnection(env, SimulatedEInvoiceProvider.ProviderCode, true, EInvoiceIssueMode.Manual);
            ServiceOrderHeader bill = HddtKzposBOpenBill(env, "ERRQ", env.CustValidId);
            PaymentDialogContext ctx = env.TableService.PreparePayment(bill.Id, bill.TableId);

            bool paidDespiteErr = false, warnTextOk = false;
            using (var pay = new PaymentDialog(env.TableService, env.Session, ctx) { SuppressPopup = true })
            {
                ShowFormOffscreen(pay, pay.Size);
                try
                {
                    pay.EInvoiceCheckForTest.Checked = true;
                    pay.EInvoiceEnqueueOverrideForTest = (dbPath, ids, storeId, buyer, reason) =>
                    {
                        throw new InvalidOperationException("File HDDT dang bi khoa");
                    };
                    pay.NoPrintButtonForTest.PerformClick();
                    Application.DoEvents();
                    paidDespiteErr = pay.DialogResult == DialogResult.OK && HddtKzposBIsBillPaid(env.TempDb, bill.Id);
                    warnTextOk = pay.LastWarningForTest != null
                        && pay.LastWarningForTest.IndexOf("Đã thanh toán, chưa đưa được vào hàng đợi HĐĐT:", StringComparison.Ordinal) >= 0
                        && pay.LastWarningForTest.IndexOf("Xuất tay ở Danh sách HĐĐT.", StringComparison.Ordinal) >= 0;
                }
                finally { if (!pay.IsDisposed) pay.Close(); }
            }

            // Kiểm 5 bảng màu trên hộp người mua cả 2 chế độ (2 nút và 3 nút)
            var prefill = new EInvoiceBuyer { IsWalkIn = false, CompanyName = "Cty Mau", TaxCode = "0101234567" };
            bool themesOk = true;
            foreach (ThemeTokens t in BuiltInThemes.All())
            {
                ThemeManager.Apply(t);
                using (var d2 = new EInvoicePaymentBuyerDialog())
                using (var d3 = new EInvoicePaymentBuyerDialog(prefill, "Có mã số thuế thì phải nhập Địa chỉ."))
                {
                    if (d2.ErrorLabelForTest.ForeColor != t.Danger || d3.ErrorLabelForTest.ForeColor != t.Danger)
                        themesOk = false;
                }
            }

            Check("hddt-kzpos-b lỗi đưa hàng đợi vẫn giữ bill đã thanh toán, báo cảnh báo đúng câu và hộp người mua áp đủ 5 bảng màu",
                paidDespiteErr && warnTextOk && themesOk,
                "paid=" + paidDespiteErr + ", warn=" + warnTextOk + ", themes=" + themesOk);
        }
    }
}
