using System;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.UI.Dialogs;
using Kazuko_FnB.UI.Touch;

namespace Kazuko_FnB.UI.Diagnostics
{
    public static partial class SelfTest
    {
        private static void TouchPosStatsUiTests(
            string db,
            ConfigRepository cfgRepo,
            UserSession u1,
            UserSession uNoStats,
            UserSession uNoPrice,
            UserSession uNoReprint,
            TouchStatsFixture fx)
        {
            // 1. Màn Thống kê cảm ứng: ô tổng n0, lưới hóa đơn 2x8, chọn hóa đơn hiện chi tiết và bật In lại,
            //    chuyển tab ẩn khung chi tiết, đổi ngày nạp lại và tắt In lại, in báo cáo kết ca không gửi máy in
            bool titleAndSumsN0Ok = false;
            bool selectBillAndDetailOk = false;
            bool tabsHideDetailOk = false;
            bool changeDateResetsReprintOk = false;
            bool reprintNoSelectWarnOk = false;
            bool shiftPrintOk = false;
            bool reprintPaidOk = false;
            bool noScrollAndClipOk = false;
            string clipInfo = "";

            using (var form = new TouchStatsForm(u1))
            {
                var recorder = new PrintOutputRecorder();
                form.SuppressPopup = true;
                form.PrintOutputHandlerForTest = recorder;
                ShowFormOffscreen(form, new Size(1366, 768));
                try
                {
                    titleAndSumsN0Ok = form.TitleLabelForTest.Text == "THỐNG KÊ - TÀI KHOẢN: TK_U1"
                        && form.TienMatLabelForTest.Text == "180.000"
                        && form.ChuyenKhoanLabelForTest.Text == "70.000"
                        && form.TruTichLuyLabelForTest.Text == "5.000"
                        && form.VoucherLabelForTest.Text == "20.000"
                        && form.ThuChiLabelForTest.Text == "35.000"
                        && form.AtmLabelForTest.Text == "30.000"
                        && form.TheTraTruocLabelForTest.Text == "10.000"
                        && form.CongNoLabelForTest.Text == "15.000"
                        && form.TongLabelForTest.Text == "315.000"
                        && form.ListGridForTest.Columns == 2 && form.ListGridForTest.Rows == 8
                        && !form.ReprintButtonForTest.Enabled;

                    // Gọi In lại khi chưa chọn hóa đơn -> báo đúng thông báo gốc
                    form.TriggerReprintForTest();
                    reprintNoSelectWarnOk = form.LastWarningForTest == TouchStatsConstants.SelectBillFirstMessage;

                    // Chạm hóa đơn BillU1D1A -> hiện đúng chi tiết và bật nút IN LẠI
                    int idxBillA = form.FindBillIndexByIdForTest(fx.BillU1D1AId);
                    form.ListGridForTest.TapItemByIndexForTest(idxBillA);
                    Application.DoEvents();
                    TouchGridTile firstLine = form.DetailLineGridForTest.GetItemAt(0);
                    selectBillAndDetailOk = idxBillA >= 0
                        && form.ReprintButtonForTest.Enabled
                        && form.SelectedBillForTest != null && form.SelectedBillForTest.Id == fx.BillU1D1AId
                        && form.DetailNoLabelForTest.Text.IndexOf("TK-HD01-" + fx.Tag, StringComparison.Ordinal) >= 0
                        && form.DetailGuestsLabelForTest.Text.IndexOf("3", StringComparison.Ordinal) >= 0
                        && form.DetailTableLabelForTest.Text.IndexOf("TK-B1-" + fx.Tag, StringComparison.Ordinal) >= 0
                        && form.DetailTotalLabelForTest.Text == "230.000"
                        && firstLine != null && !string.IsNullOrEmpty(firstLine.RightTopText);

                    // Bấm IN LẠI (có quyền) -> qua đúng đường ServiceInvoicePrintCoordinator (mock recorder, không in thật)
                    form.ReprintButtonForTest.PerformClick();
                    Application.DoEvents();
                    reprintPaidOk = recorder.PrintCount + recorder.PreviewCount == 1
                        && recorder.LastPreparedPageCount > 0
                        && recorder.ErrorMessages.Count == 0;

                    // Bấm IN BÁO CÁO KẾT CA -> qua ShiftClosingPrintCoordinator (mock recorder, không in thật)
                    int beforeShift = recorder.PrintCount + recorder.PreviewCount;
                    form.PrintReportButtonForTest.PerformClick();
                    Application.DoEvents();
                    shiftPrintOk = (recorder.PrintCount + recorder.PreviewCount) == beforeShift + 1
                        && recorder.LastPreparedPageCount > 0
                        && recorder.ErrorMessages.Count == 0;

                    // Kiểm chuyển tab THU CHI / MẶT HÀNG ẩn khung chi tiết & danh sách rộng hết; về HÓA ĐƠN hiện lại
                    int billsListW = form.ListPanelForTest.Width;
                    form.CashFlowTabButtonForTest.PerformClick();
                    Application.DoEvents();
                    bool cfOk = !form.DetailPanelForTest.Visible
                        && form.ListPanelForTest.Width > billsListW + 100
                        && form.ListGridForTest.ItemCount == 2;

                    form.ItemsTabButtonForTest.PerformClick();
                    Application.DoEvents();
                    bool itemsOk = !form.DetailPanelForTest.Visible
                        && form.ListPanelForTest.Width > billsListW + 100
                        && form.ListGridForTest.ItemCount == 2;

                    form.BillsTabButtonForTest.PerformClick();
                    Application.DoEvents();
                    bool backOk = form.DetailPanelForTest.Visible && form.ListPanelForTest.Width == billsListW;
                    tabsHideDetailOk = cfOk && itemsOk && backOk;

                    // Đổi ngày sang Day2 qua TouchDatePickerDialog -> nạp lại dữ liệu Day2 và tắt nút IN LẠI
                    TouchDatePickerDialog.PromptOverrideForTest = cur => fx.Day2;
                    try
                    {
                        form.DateButtonForTest.PerformClick();
                        Application.DoEvents();
                    }
                    finally
                    {
                        TouchDatePickerDialog.PromptOverrideForTest = null;
                    }
                    changeDateResetsReprintOk = form.SelectedDateForTest == fx.Day2
                        && !form.ReprintButtonForTest.Enabled
                        && form.SelectedBillForTest == null
                        && form.TienMatLabelForTest.Text == "70.000"
                        && form.ThuChiLabelForTest.Text == "40.000"
                        && form.TongLabelForTest.Text == "110.000"
                        && form.ListGridForTest.ItemCount == 1;

                    clipInfo = FindClippedControls(form);
                    noScrollAndClipOk = !HasWindowsScrollBar(form) && string.IsNullOrEmpty(clipInfo);
                }
                finally { form.Close(); }
            }

            Check("POS Cảm ứng Mốc 2 Thống kê UI: 9 ô tổng, chọn hóa đơn hiện chi tiết & bật In lại, tab ẩn chi tiết, đổi ngày tắt In lại, in kết ca/in lại",
                titleAndSumsN0Ok && selectBillAndDetailOk && tabsHideDetailOk && changeDateResetsReprintOk
                && reprintNoSelectWarnOk && shiftPrintOk && reprintPaidOk && noScrollAndClipOk,
                "sum=" + titleAndSumsN0Ok + ", detail=" + selectBillAndDetailOk + ", tabs=" + tabsHideDetailOk
                + ", date=" + changeDateResetsReprintOk + ", warn=" + reprintNoSelectWarnOk
                + ", shift=" + shiftPrintOk + ", reprint=" + reprintPaidOk + ", clip=" + OneLine(clipInfo));

            // 2. Cấu hình GiaBanLeUsd = 30 -> ô tổng định dạng n2
            cfgRepo.Save(new[] { new ConfigChange { Name = "GiaBanLeUsd", DataType = 3, IntValue = 30 } }, "selftest");
            SystemConfig.Reload(db);
            bool usdFormatOk = false;
            using (var usdForm = new TouchStatsForm(u1))
            {
                usdForm.SuppressPopup = true;
                ShowFormOffscreen(usdForm, new Size(1366, 768));
                try
                {
                    usdFormatOk = usdForm.TienMatLabelForTest.Text == "180.000,00"
                        && usdForm.TongLabelForTest.Text == "315.000,00";
                }
                finally { usdForm.Close(); }
            }
            cfgRepo.Save(new[] { new ConfigChange { Name = "GiaBanLeUsd", DataType = 3, IntValue = 0 } }, "selftest");
            SystemConfig.Reload(db);

            // 3. Quyền FuncThongKe trên TouchTableMapForm: thiếu quyền tắt nút & chặn khi gọi trực tiếp; đăng nhập quyền cho mở
            bool permBtnDisabledOk = false;
            bool permBlockedOk = false;
            bool permReLoginAllowOk = false;
            using (var mapForm = new TouchTableMapForm(uNoStats))
            {
                mapForm.SuppressPopup = true;
                mapForm.StopAutoRefresh();
                ShowFormOffscreen(mapForm, new Size(1366, 768));
                try
                {
                    permBtnDisabledOk = !mapForm.StatsButtonForTest.Enabled;

                    bool opened = false;
                    TouchStatsForm.PromptOverrideForTest = s => { opened = true; };
                    mapForm.ReLoginOverrideForTest = (fid, title) => null;
                    mapForm.TriggerOpenStatsForTest();
                    permBlockedOk = !opened;

                    string askedFunc = null;
                    mapForm.ReLoginOverrideForTest = (fid, title) => { askedFunc = fid; return u1; };
                    mapForm.TriggerOpenStatsForTest();
                    permReLoginAllowOk = opened && askedFunc == ServiceOrderConstants.FuncThongKe;
                }
                finally
                {
                    TouchStatsForm.PromptOverrideForTest = null;
                    mapForm.Close();
                }
            }

            // 4. Thiếu quyền FuncXemDonGia -> ẩn đơn giá và thành tiền dòng trong chi tiết hóa đơn
            bool hidePriceOk = false;
            using (var npForm = new TouchStatsForm(uNoPrice))
            {
                npForm.SuppressPopup = true;
                ShowFormOffscreen(npForm, new Size(1366, 768));
                try
                {
                    int idx = npForm.FindBillIndexByIdForTest(fx.BillU1D1AId);
                    npForm.ListGridForTest.TapItemByIndexForTest(idx);
                    Application.DoEvents();
                    TouchGridTile l0 = npForm.DetailLineGridForTest.GetItemAt(0);
                    hidePriceOk = l0 != null
                        && string.IsNullOrEmpty(l0.RightTopText)
                        && string.IsNullOrEmpty(l0.RightBottomText)
                        && (l0.Subtitle ?? "").IndexOf("50.000", StringComparison.Ordinal) < 0;
                }
                finally { npForm.Close(); }
            }

            // 5. Thiếu quyền FuncInLaiBill -> chặn in lại (yêu cầu đăng nhập quyền)
            bool reprintPermBlockedOk = false;
            using (var nrForm = new TouchStatsForm(uNoReprint))
            {
                var nrRec = new PrintOutputRecorder();
                nrForm.SuppressPopup = true;
                nrForm.PrintOutputHandlerForTest = nrRec;
                string askedFunc = null;
                nrForm.ReLoginOverrideForTest = (fid, title) => { askedFunc = fid; return null; };
                ShowFormOffscreen(nrForm, new Size(1366, 768));
                try
                {
                    int idx = nrForm.FindBillIndexByIdForTest(fx.BillU1D1AId);
                    nrForm.ListGridForTest.TapItemByIndexForTest(idx);
                    nrForm.ReprintButtonForTest.PerformClick();
                    reprintPermBlockedOk = askedFunc == ServiceOrderConstants.FuncInLaiBill
                        && nrRec.PrintCount == 0 && nrRec.PreviewCount == 0;
                }
                finally { nrForm.Close(); }
            }

            // 6. ScreenFactory cam-ung-thong-ke hỗ trợ size= và TouchDatePickerDialog gọn không cắt chữ
            bool factoryAndPickerOk = false;
            using (Form fStats = ScreenFactory.Create("cam-ung-thong-ke", u1))
            using (var dateDlg = new TouchDatePickerDialog(fx.Day1, fx.Day1))
            {
                var pv = fStats as IScreenPreview;
                if (pv != null) pv.Preview("size=1366x768");
                ShowFormOffscreen(dateDlg, dateDlg.Size);
                try
                {
                    string dateClip = FindClippedControls(dateDlg);
                    factoryAndPickerOk = fStats is TouchStatsForm
                        && fStats.Size == new Size(1366, 768)
                        && !HasWindowsScrollBar(dateDlg)
                        && string.IsNullOrEmpty(dateClip);
                }
                finally { dateDlg.Close(); }
            }

            Check("POS Cảm ứng Mốc 2 Thống kê: định dạng USD n2, quyền ThongKe/InLaiBill chặn đúng, ẩn giá thiếu FuncXemDonGia, ScreenFactory cam-ung-thong-ke",
                usdFormatOk && permBtnDisabledOk && permBlockedOk && permReLoginAllowOk
                && hidePriceOk && reprintPermBlockedOk && factoryAndPickerOk,
                "usd=" + usdFormatOk + ", btnDis=" + permBtnDisabledOk + ", blk=" + permBlockedOk
                + ", relogin=" + permReLoginAllowOk + ", hideP=" + hidePriceOk
                + ", repBlk=" + reprintPermBlockedOk + ", fac=" + factoryAndPickerOk);
        }
    }
}
