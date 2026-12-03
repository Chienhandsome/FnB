using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.UI.Dialogs;
using Kazuko_FnB.UI.Printing;

namespace Kazuko_FnB.UI.Diagnostics
{
    /// <summary>
    /// Kiểm thử UI thật (mở Form/View ngoài màn hình, bấm nút thật PerformClick &amp; menu chuột phải) cho chức năng in-phieu:
    /// - 4 hộp phiếu (PhieuThuDialog, PurchaseEditDialog, StockDocumentEditDialog, StockTakeEditDialog):
    ///   Lưu &amp; In, Lưu &amp; Xem in, lưu hỏng không in, phiếu đã lưu in thẳng không ghi đè TIMEMODIFIED, Ctrl+P, chế độ chỉ đọc.
    /// - 4 màn danh sách (VoucherListView, PurchaseListView, StockDocumentListView, StockTakeListView):
    ///   nút "In" trên thanh và mục chuột phải "In danh sách", chặn cột tiền khi thiếu quyền Xem giá nhập.
    /// </summary>
    public static partial class SelfTest
    {
        private static void TestVoucherStockPrintUi(string db, UserSession adminSession, VoucherStockPrintFixture fx)
        {
            TestPhieuThuDialogPrintUi(db, adminSession, fx);
            TestPurchaseDialogPrintUi(db, adminSession, fx);
            TestStockDocumentAndStockTakeDialogPrintUi(db, adminSession, fx);
            TestVoucherAndStockListPrintUi(db, adminSession, fx);
            TestVoucherStockPrintR2Ui(db, adminSession, fx);
        }

        private static void TestPhieuThuDialogPrintUi(string db, UserSession adminSession, VoucherStockPrintFixture fx)
        {
            // 1. Tạo mới: số tiền 0 -> lưu thất bại -> không in; nhập đủ -> Lưu & In in thẳng, Lưu & Xem in mở hộp chọn mẫu, hộp vẫn mở.
            bool failBlocked = false, savePrintOk = false, viewPrintOk = false, ctrlPOk = false;
            using (var dlg = new PhieuThuDialog(adminSession, VoucherKind.Income))
            {
                dlg.SuppressPopup = true;
                dlg.StartPosition = FormStartPosition.Manual;
                dlg.Location = new Point(-20000, -20000);
                dlg.Show();
                Application.DoEvents();
                try
                {
                    var rec = new CapturingPrintOutputRecorder();
                    int pickerCalls = 0;
                    dlg.PrintOutputHandlerForTest = rec;
                    dlg.PrintTemplatePickerForTest = delegate (IWin32Window o, IList<PrintTemplateRecord> list)
                    {
                        pickerCalls++;
                        return new PrintSelectionResult { Template = list[0], Action = PrintActionKind.Preview };
                    };

                    // Số tiền 0 -> lưu thất bại -> không in.
                    dlg.AmountBoxForTest.Value = 0m;
                    dlg.SavePrintButtonForTest.PerformClick();
                    Application.DoEvents();
                    failBlocked = rec.PrintCount == 0 && rec.PreviewCount == 0 && !string.IsNullOrEmpty(dlg.LastWarningForTest);

                    // Nhập dữ liệu hợp lệ -> Lưu & In.
                    dlg.NumberBoxForTest.Text = "PT26/IPUI1";
                    dlg.StoreComboForTest.SelectId(fx.StoreId);
                    dlg.ReasonComboForTest.SelectId(fx.ReasonIncomeId);
                    dlg.PartyNameBoxForTest.Text = "Khách UI Thu";
                    dlg.AmountBoxForTest.Value = 75000m;
                    dlg.DescriptionBoxForTest.Text = "Thu UI in";
                    dlg.SavePrintButtonForTest.PerformClick();
                    Application.DoEvents();
                    if (!string.IsNullOrEmpty(dlg.SavedId))
                        fx.ExtraVoucherIds.Add(dlg.SavedId);

                    savePrintOk = !string.IsNullOrEmpty(dlg.SavedId)
                        && pickerCalls == 0 && rec.PrintCount == 1
                        && PageTextsContain(rec.LastPageTexts, "PT26/IPUI1")
                        && PageTextsContain(rec.LastPageTexts, "75")
                        && !dlg.IsDisposed && dlg.Visible;

                    // Ctrl+P in phiếu đã lưu không ghi đè TIMEMODIFIED.
                    object modBefore = DbHelper.Read(db, conn => DbHelper.Scalar(conn, null,
                        "SELECT TIMEMODIFIED FROM TTHUCHI WHERE ID = @I", "@I", dlg.SavedId));
                    bool handled = dlg.DispatchKeyForTest(Keys.Control | Keys.P);
                    Application.DoEvents();
                    object modAfter = DbHelper.Read(db, conn => DbHelper.Scalar(conn, null,
                        "SELECT TIMEMODIFIED FROM TTHUCHI WHERE ID = @I", "@I", dlg.SavedId));
                    ctrlPOk = handled && rec.PrintCount == 2 && object.Equals(modBefore, modAfter);

                    // Lưu & Xem in -> mở hộp chọn mẫu.
                    dlg.SaveViewPrintButtonForTest.PerformClick();
                    Application.DoEvents();
                    viewPrintOk = pickerCalls == 1 && rec.PreviewCount == 1;
                }
                finally { dlg.Close(); }
            }

            // 2. Mở phiếu đã lưu ở chế độ chỉ đọc -> nút Lưu & In / Lưu & Xem in tắt như nút Lưu (giống QuoteEditDialog).
            bool roHiddenOk = false;
            using (var dlgRo = new PhieuThuDialog(adminSession, VoucherKind.Income, fx.IncomeVoucherId, true))
            {
                dlgRo.SuppressPopup = true;
                roHiddenOk = !dlgRo.SavePrintButtonForTest.Visible && !dlgRo.SaveViewPrintButtonForTest.Visible
                    && !dlgRo.SavePrintButtonForTest.Enabled && !dlgRo.SaveViewPrintButtonForTest.Enabled;
            }

            Check("In phiếu UI (PhieuThuDialog): lưu hỏng không in, Lưu & In/Lưu & Xem in/Ctrl+P in đúng số đã lưu, phiếu chưa sửa không ghi đè DB, chỉ đọc tắt nút",
                failBlocked && savePrintOk && ctrlPOk && viewPrintOk && roHiddenOk,
                SingleLineDetail("fail=" + failBlocked + ", sp=" + savePrintOk + ", cp=" + ctrlPOk + ", vp=" + viewPrintOk + ", ro=" + roHiddenOk));
        }

        private static void TestPurchaseDialogPrintUi(string db, UserSession adminSession, VoucherStockPrintFixture fx)
        {
            bool failNoPrint = false, savedReprintOk = false, roHiddenOk = false;

            // 1. Phiếu mới chưa có dòng -> sửa số phiếu thành dirty, bấm Lưu & In -> lưu thất bại -> không in.
            using (var dlg = new PurchaseEditDialog(adminSession, null, false))
            {
                dlg.SuppressPopup = true;
                dlg.WindowState = FormWindowState.Normal;
                dlg.StartPosition = FormStartPosition.Manual;
                dlg.Location = new Point(-20000, -20000);
                dlg.Show();
                Application.DoEvents();
                try
                {
                    var rec = new CapturingPrintOutputRecorder();
                    dlg.PrintOutputHandlerForTest = rec;
                    bool cleanOff = !dlg.SavePrintButtonForTest.Enabled && !dlg.SaveViewPrintButtonForTest.Enabled;
                    dlg.NoteBoxForTest.Text = "Chưa có dòng hàng";
                    bool dirtyOn = dlg.SavePrintButtonForTest.Enabled && dlg.SaveViewPrintButtonForTest.Enabled;
                    dlg.SavePrintButtonForTest.PerformClick();
                    Application.DoEvents();
                    failNoPrint = cleanOff && dirtyOn && rec.PrintCount == 0 && dlg.LastWarningMessageForTest == PurchaseConstants.LinesRequired;
                }
                finally { dlg.Close(); }
            }

            // 2. Mở phiếu nhập đã lưu chưa sửa -> 2 nút bật, in thẳng không cập nhật TIMEMODIFIED.
            using (var dlgSaved = new PurchaseEditDialog(adminSession, fx.PurchaseId, false))
            {
                dlgSaved.SuppressPopup = true;
                dlgSaved.WindowState = FormWindowState.Normal;
                dlgSaved.StartPosition = FormStartPosition.Manual;
                dlgSaved.Location = new Point(-20000, -20000);
                dlgSaved.Show();
                Application.DoEvents();
                try
                {
                    var rec = new CapturingPrintOutputRecorder();
                    int pickCalls = 0;
                    dlgSaved.PrintOutputHandlerForTest = rec;
                    dlgSaved.PrintTemplatePickerForTest = delegate (IWin32Window o, IList<PrintTemplateRecord> list)
                    {
                        pickCalls++;
                        return new PrintSelectionResult { Template = list[0], Action = PrintActionKind.Preview };
                    };
                    object modBefore = DbHelper.Read(db, conn => DbHelper.Scalar(conn, null,
                        "SELECT TIMEMODIFIED FROM TDONHANG WHERE ID = @I", "@I", fx.PurchaseId));
                    bool btnsReady = !dlgSaved.DirtyForTest && !dlgSaved.SaveButtonForTest.Enabled
                        && dlgSaved.SavePrintButtonForTest.Enabled && dlgSaved.SaveViewPrintButtonForTest.Enabled;
                    dlgSaved.SavePrintButtonForTest.PerformClick();
                    dlgSaved.SaveViewPrintButtonForTest.PerformClick();
                    Application.DoEvents();
                    object modAfter = DbHelper.Read(db, conn => DbHelper.Scalar(conn, null,
                        "SELECT TIMEMODIFIED FROM TDONHANG WHERE ID = @I", "@I", fx.PurchaseId));
                    savedReprintOk = btnsReady && object.Equals(modBefore, modAfter)
                        && rec.PrintCount == 1 && pickCalls == 1 && rec.PreviewCount == 1
                        && PageTextsContain(rec.LastPageTexts, "PN26/IP001");
                }
                finally { dlgSaved.Close(); }
            }

            // 3. Chế độ chỉ đọc: ẩn/tắt nút in như nút Lưu.
            using (var dlgRo = new PurchaseEditDialog(adminSession, fx.PurchaseId, true))
            {
                dlgRo.SuppressPopup = true;
                roHiddenOk = !dlgRo.SavePrintButtonForTest.Visible && !dlgRo.SaveViewPrintButtonForTest.Visible;
            }

            Check("In phiếu UI (PurchaseEditDialog): lưu hỏng không in, phiếu đã lưu in thẳng không ghi DB, chỉ đọc tắt nút",
                failNoPrint && savedReprintOk && roHiddenOk,
                SingleLineDetail("fail=" + failNoPrint + ", saved=" + savedReprintOk + ", ro=" + roHiddenOk));
        }

        private static void TestStockDocumentAndStockTakeDialogPrintUi(string db, UserSession adminSession, VoucherStockPrintFixture fx)
        {
            bool expOk = false, trOk = false, kkOk = false;

            using (var dlgExp = new StockDocumentEditDialog(adminSession, StockDocumentKind.Export, fx.ExportId, false))
            {
                dlgExp.SuppressPopup = true;
                dlgExp.WindowState = FormWindowState.Normal;
                dlgExp.StartPosition = FormStartPosition.Manual;
                dlgExp.Location = new Point(-20000, -20000);
                dlgExp.Show();
                Application.DoEvents();
                try
                {
                    var rec = new CapturingPrintOutputRecorder();
                    dlgExp.PrintOutputHandlerForTest = rec;
                    dlgExp.SavePrintButtonForTest.PerformClick();
                    Application.DoEvents();
                    expOk = rec.PrintCount == 1 && PageTextsContain(rec.LastPageTexts, "PX26/IP001");
                }
                finally { dlgExp.Close(); }
            }

            using (var dlgTr = new StockDocumentEditDialog(adminSession, StockDocumentKind.Transfer, fx.TransferId, false))
            {
                dlgTr.SuppressPopup = true;
                dlgTr.WindowState = FormWindowState.Normal;
                dlgTr.StartPosition = FormStartPosition.Manual;
                dlgTr.Location = new Point(-20000, -20000);
                dlgTr.Show();
                Application.DoEvents();
                try
                {
                    var rec = new CapturingPrintOutputRecorder();
                    dlgTr.PrintOutputHandlerForTest = rec;
                    dlgTr.SavePrintButtonForTest.PerformClick();
                    Application.DoEvents();
                    trOk = rec.PrintCount == 1 && PageTextsContain(rec.LastPageTexts, "CK26/IP001");
                }
                finally { dlgTr.Close(); }
            }

            using (var dlgKk = new StockTakeEditDialog(adminSession, fx.StockTakeId, false))
            {
                dlgKk.SuppressPopup = true;
                dlgKk.WindowState = FormWindowState.Normal;
                dlgKk.StartPosition = FormStartPosition.Manual;
                dlgKk.Location = new Point(-20000, -20000);
                dlgKk.Show();
                Application.DoEvents();
                try
                {
                    var rec = new CapturingPrintOutputRecorder();
                    dlgKk.PrintOutputHandlerForTest = rec;
                    dlgKk.SavePrintButtonForTest.PerformClick();
                    Application.DoEvents();
                    kkOk = rec.PrintCount == 1 && PageTextsContain(rec.LastPageTexts, "KK26/IP001");
                }
                finally { dlgKk.Close(); }
            }

            Check("In phiếu UI (Xuất kho, Chuyển kho, Kiểm kê): mở phiếu đã lưu và bấm Lưu & In in đúng số phiếu",
                expOk && trOk && kkOk,
                SingleLineDetail("exp=" + expOk + ", tr=" + trOk + ", kk=" + kkOk));
        }

        private static void TestVoucherAndStockListPrintUi(string db, UserSession adminSession, VoucherStockPrintFixture fx)
        {
            // 1. VoucherListView (Thu & Chi): nút In và mục chuột phải "In danh sách" đều hoạt động.
            bool vIncOk = VerifyListPrintOnView(
                new VoucherListView(adminSession, VoucherKind.Income) { Dock = DockStyle.Fill, SuppressPopup = true },
                v => v.PrintButtonForTest, v => v.GridMenuForTest,
                (v, h) => v.ListPrintOutputForTest = h, (v, o) => v.ListPrintDialogOpenerForTest = o,
                "Danh mục phiếu thu", "PT26/IP001");
            bool vExpOk = VerifyListPrintOnView(
                new VoucherListView(adminSession, VoucherKind.Expense) { Dock = DockStyle.Fill, SuppressPopup = true },
                v => v.PrintButtonForTest, v => v.GridMenuForTest,
                (v, h) => v.ListPrintOutputForTest = h, (v, o) => v.ListPrintDialogOpenerForTest = o,
                "Danh mục phiếu chi", "PC26/IP001");

            // 2. StockDocumentListView (Xuất & Chuyển) & StockTakeListView (Kiểm kê).
            bool sExpOk = VerifyListPrintOnView(
                new StockDocumentListView(adminSession, StockDocumentKind.Export) { Dock = DockStyle.Fill, SuppressPopup = true },
                v => v.PrintButtonForTest, v => v.GridMenuForTest,
                (v, h) => v.ListPrintOutputForTest = h, (v, o) => v.ListPrintDialogOpenerForTest = o,
                "Quản lý xuất kho", "PX26/IP001");
            bool sTrOk = VerifyListPrintOnView(
                new StockDocumentListView(adminSession, StockDocumentKind.Transfer) { Dock = DockStyle.Fill, SuppressPopup = true },
                v => v.PrintButtonForTest, v => v.GridMenuForTest,
                (v, h) => v.ListPrintOutputForTest = h, (v, o) => v.ListPrintDialogOpenerForTest = o,
                "Quản lý chuyển kho", "CK26/IP001");
            bool sKkOk = VerifyListPrintOnView(
                new StockTakeListView(adminSession) { Dock = DockStyle.Fill, SuppressPopup = true },
                v => v.PrintButtonForTest, v => v.GridMenuForTest,
                (v, h) => v.ListPrintOutputForTest = h, (v, o) => v.ListPrintDialogOpenerForTest = o,
                "Quản lý kiểm kê", "KK26/IP001");

            // 3. PurchaseListView: admin in được đủ; user không có quyền Xem giá nhập không thấy 5 cột tiền trong hộp và bản in.
            bool pAdminOk = VerifyListPrintOnView(
                new PurchaseListView(adminSession) { Dock = DockStyle.Fill, SuppressPopup = true },
                v => v.PrintButtonForTest, v => v.GridMenuForTest,
                (v, h) => v.ListPrintOutputForTest = h, (v, o) => v.ListPrintDialogOpenerForTest = o,
                "Quản lý nhập kho", "PN26/IP001");

            bool pNoBuyBlockedOk = false;
            var noBuyPerms = new FunctionPermissions(false);
            noBuyPerms.Add("fn_pn_list", PurchaseConstants.FunctionName, RoleModes.View);
            var noBuySess = new UserSession
            {
                UserId = "u_nobuy_plist", UserName = "u_nobuy_plist", DisplayName = "Xem kho không giá",
                IsAdmin = false, DatabasePath = db, Permissions = noBuyPerms,
                Stores = new List<StoreRecord> { new StoreRecord { Id = fx.StoreId, Name = "CH In Phiếu" } },
                CurrentStore = new StoreRecord { Id = fx.StoreId, Name = "CH In Phiếu" }
            };
            using (Form host = MakeOffscreenHost())
            {
                var view = new PurchaseListView(noBuySess) { Dock = DockStyle.Fill, SuppressPopup = true };
                host.Controls.Add(view);
                host.Show();
                Application.DoEvents();
                try
                {
                    bool noMoneyInDlg = true;
                    var cap = new ListPrintCapture();
                    view.ListPrintOutputForTest = cap;
                    view.ListPrintDialogOpenerForTest = delegate (ListPrintConfigDialog dlg)
                    {
                        return DriveListPrintDialogOffscreen(dlg, delegate (ListPrintConfigDialog d)
                        {
                            for (int i = 0; i < d.ColumnCheckBoxesForTest.Count; i++)
                            {
                                string txt = d.ColumnCheckBoxesForTest[i].Text;
                                if (txt == "Tổng cộng" || txt == "Tiền hàng" || txt == "Tiền giảm giá" || txt == "Tiền thuế" || txt == "Phí vận chuyển")
                                    noMoneyInDlg = false;
                            }
                            d.ShowButtonForTest.PerformClick();
                        });
                    };
                    view.PrintButtonForTest.PerformClick();
                    Application.DoEvents();
                    // "Tổng cộng" còn là nhãn dòng đếm cuối bảng nên không dùng làm dấu hiệu lộ tiền.
                    bool noMoneyInPrint = !PageTextsContain(cap.LastTexts, "Tiền hàng")
                        && !PageTextsContain(cap.LastTexts, "398,530")
                        && !PageTextsContain(cap.LastTexts, "398.530")
                        && !PageTextsContain(cap.LastTexts, "402,500")
                        && !PageTextsContain(cap.LastTexts, "402.500");
                    pNoBuyBlockedOk = cap.PreviewCount == 1 && noMoneyInDlg && noMoneyInPrint
                        && PageTextsContain(cap.LastTexts, "PN26/IP001");
                }
                finally { host.Close(); }
            }

            Check("In phiếu UI (In danh sách 6 màn & chặn cột theo quyền): nút In + menu In danh sách hoạt động, thiếu quyền Xem giá nhập không vào bản in",
                vIncOk && vExpOk && sExpOk && sTrOk && sKkOk && pAdminOk && pNoBuyBlockedOk,
                SingleLineDetail("thu=" + vIncOk + ", chi=" + vExpOk + ", xuat=" + sExpOk + ", chuyen=" + sTrOk
                    + ", kk=" + sKkOk + ", nhap=" + pAdminOk + ", nobuy=" + pNoBuyBlockedOk));
        }

        private static bool VerifyListPrintOnView<TView>(
            TView view,
            Func<TView, Control> getPrintBtn,
            Func<TView, ContextMenuStrip> getMenu,
            Action<TView, IPrintOutputHandler> setOutput,
            Action<TView, Func<ListPrintConfigDialog, DialogResult>> setOpener,
            string expectedTitle,
            string expectedDocNumber) where TView : Control
        {
            using (Form host = MakeOffscreenHost())
            {
                host.Controls.Add(view);
                host.Show();
                Application.DoEvents();
                try
                {
                    var cap = new ListPrintCapture();
                    int opens = 0;
                    bool titleOk = false;
                    setOutput(view, cap);
                    setOpener(view, delegate (ListPrintConfigDialog dlg)
                    {
                        opens++;
                        return DriveListPrintDialogOffscreen(dlg, delegate (ListPrintConfigDialog d)
                        {
                            titleOk = d.TitleBoxForTest.Text == expectedTitle;
                            d.ShowButtonForTest.PerformClick();
                        });
                    });

                    var btn = getPrintBtn(view) as Button;
                    if (btn != null)
                        btn.PerformClick();
                    Application.DoEvents();

                    ToolStripMenuItem mi = FindMenuItemByText(getMenu(view), "In danh sách");
                    if (mi != null)
                        mi.PerformClick();
                    Application.DoEvents();

                    return opens == 2 && titleOk && cap.PreviewCount == 2
                        && PageTextsContain(cap.LastTexts, expectedDocNumber);
                }
                finally { host.Close(); }
            }
        }
    }
}
