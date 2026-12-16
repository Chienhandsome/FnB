using System;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Dialogs;
using Kazuko_FnB.UI.Printing;

namespace Kazuko_FnB.UI.Diagnostics
{
    public static partial class SelfTest
    {
        private static void ServicePrintUiTests(string db, ConfigRepository cfgRepo, UserSession admin, ServicePrintFixture fx)
        {
            ThemeTokens savedTheme = ThemeManager.Current;
            var stationSvc = new KitchenStationService(db);
            string stationBepId = null;
            string stationBarId = null;
            try
            {
                var svc = new TableService(admin);
                SetPrintConfigInt(db, cfgRepo, fx, "SoLanInTamTinhToiDa", 5);
                SetPrintConfigInt(db, cfgRepo, fx, "HienThiTruocKhiIn", 0);
                SetPrintConfigInt(db, cfgRepo, fx, "LuaChonMauKhiIn", 0);
                SetPrintConfigInt(db, cfgRepo, fx, "SoLanIn", 1);
                SetPrintConfigInt(db, cfgRepo, fx, "InHoaDonTheoKhuVuc", 0);
                SetPrintConfigInt(db, cfgRepo, fx, "SuDungChucNangInXuongBep", 30);
                SetPrintConfigInt(db, cfgRepo, fx, "InMoiDoRa1To", 0);
                SetPrintConfigInt(db, cfgRepo, fx, "InThem1LienTaiQuay", 0);

                string err;
                stationBepId = stationSvc.SaveStation(new KitchenStation { Name = "Bếp UI " + fx.Tag, PrinterName = "MAY-IN-BEP", Copies = 1, Active = true }, out err);
                stationBarId = stationSvc.SaveStation(new KitchenStation { Name = "Bar UI " + fx.Tag, PrinterName = "MAY-IN-BAR", Copies = 1, Active = true }, out err);
                stationSvc.SaveGroupSetting(fx.GroupFoodId, stationBepId, null);
                stationSvc.SaveGroupSetting(fx.GroupDrinkId, stationBarId, null);

                // Tạo bill đang mở trên Table3 cho kiểm thử giao diện thật (có cả món dịch vụ không thuộc trạm).
                ServiceOpResult open = svc.OpenTable(fx.Table3Id, true, null);
                fx.CreatedBillIds.Add(open.Bill.Id);
                svc.AddItem(open.Bill.Id, fx.Table3Id, fx.ProdFoodId, 1m, 120000m);
                svc.AddItem(open.Bill.Id, fx.Table3Id, fx.ProdDrinkId, 1m, 40000m);
                svc.AddItem(open.Bill.Id, fx.Table3Id, fx.ProdServiceId, 1m, 10000m);

                // 1. KitchenPrintDialog thật: món chưa gán vào trạm mặc định (dùng máy in mặc định Windows MAY-IN-BAR);
                //    khi thiếu MAY-IN-BAR thì Bar và trạm mặc định tô màu cảnh báo, không còn món bỏ qua,
                //    in phần Bếp thành công (ghi TINCHEBIEN cho Bếp); sau đó có đủ máy in thì in tiếp Bar và trạm mặc định.
                var partialRec = new ServicePrintOutputRecorder();
                bool partialWarnColorOk = false;
                bool noSkippedLabelOk = false;
                int rowsAfterPartial = 0;
                using (var kDlg = new KitchenPrintDialog(svc, admin, open.Bill.Id, new[] { "MAY-IN-BEP" }, true, "MAY-IN-BAR"))
                {
                    kDlg.PrintOutputHandlerForTest = partialRec;
                    kDlg.StartPosition = FormStartPosition.Manual;
                    kDlg.Location = new Point(-3000, -3000);
                    kDlg.Show();
                    Application.DoEvents();
                    try
                    {
                        bool barWarn = false;
                        bool defWarn = false;
                        for (int r = 0; r < kDlg.StationGridForTest.Rows.Count; r++)
                        {
                            var b = kDlg.StationGridForTest.Rows[r].Tag as KitchenPrintBatch;
                            if (b != null && b.StationId == stationBarId)
                                barWarn = kDlg.StationGridForTest.Rows[r].DefaultCellStyle.ForeColor == ThemeManager.Current.Danger;
                            if (b != null && b.StationId == KitchenStationConstants.DefaultStationId)
                                defWarn = kDlg.StationGridForTest.Rows[r].DefaultCellStyle.ForeColor == ThemeManager.Current.Danger;
                        }
                        partialWarnColorOk = kDlg.StationGridForTest.Rows.Count == 3 && barWarn && defWarn;
                        noSkippedLabelOk = !kDlg.SkippedLabelForTest.Visible && kDlg.CurrentPlanForTest.SkippedItemCount == 0;

                        kDlg.PrintButtonForTest.PerformClick();
                        Application.DoEvents();
                        rowsAfterPartial = CountKitchenRows(db, open.Bill.Id);
                    }
                    finally { if (!kDlg.IsDisposed) kDlg.Close(); }
                }

                var fullRec = new ServicePrintOutputRecorder();
                bool themeOk = false;
                int rowsAfterFull = 0;
                using (var kDlg2 = new KitchenPrintDialog(svc, admin, open.Bill.Id, new[] { "MAY-IN-BEP", "MAY-IN-BAR" }, true, "MAY-IN-BAR"))
                {
                    kDlg2.PrintOutputHandlerForTest = fullRec;
                    kDlg2.StartPosition = FormStartPosition.Manual;
                    kDlg2.Location = new Point(-3000, -3000);
                    kDlg2.Show();
                    Application.DoEvents();
                    try
                    {
                        ThemeManager.Apply(BuiltInThemes.Ocean);
                        Application.DoEvents();
                        themeOk = kDlg2.BackColor == BuiltInThemes.Ocean.Background && kDlg2.PrintButtonForTest.Height >= 44;

                        kDlg2.PrintButtonForTest.PerformClick();
                        Application.DoEvents();
                        rowsAfterFull = CountKitchenRows(db, open.Bill.Id);
                    }
                    finally { if (!kDlg2.IsDisposed) kDlg2.Close(); }
                }

                Check("SDDV In UI §1 KitchenPrintDialog thật: tô cảnh báo trạm thiếu máy in, hiện số món bỏ qua, chỉ ghi TINCHEBIEN cho trạm in được và in bù phần còn lại",
                    partialWarnColorOk && noSkippedLabelOk && partialRec.PrintCalls.Count == 1 && rowsAfterPartial == 1
                    && themeOk && fullRec.PrintCalls.Count == 2 && rowsAfterFull == 3,
                    "warn=" + partialWarnColorOk + ", noSkip=" + noSkippedLabelOk + ", p1=" + rowsAfterPartial + ", p2=" + rowsAfterFull);

                // 2. PaymentDialog thật: bấm "In thử bill (F8)" gọi ShowPreview, dialog giữ nguyên mở và KHÔNG đổi SOLANINTAMTINH / DATHANHTOAN.
                var previewRec = new ServicePrintOutputRecorder();
                PaymentDialogContext payCtx = svc.PreparePayment(open.Bill.Id, fx.Table3Id);
                string snapBeforePreview = SnapshotSingleBill(db, open.Bill.Id);
                using (var pDlg = new PaymentDialog(svc, admin, payCtx))
                {
                    pDlg.SuppressPopup = true;
                    pDlg.PrintOutputHandlerForTest = previewRec;
                    pDlg.StartPosition = FormStartPosition.Manual;
                    pDlg.Location = new Point(-3000, -3000);
                    pDlg.Show();
                    Application.DoEvents();
                    try
                    {
                        pDlg.TempPrintButtonForTest.PerformClick();
                        Application.DoEvents();
                        string snapAfterPreview = SnapshotSingleBill(db, open.Bill.Id);
                        bool stayedOpen = !pDlg.IsDisposed && pDlg.Visible && pDlg.ExecutionResult == null;
                        Check("SDDV In UI §2 PaymentDialog bấm In thử bill (F8): gọi ShowPreview, giữ dialog mở và không đổi dữ liệu DB",
                            previewRec.PreviewCalls.Count == 1 && stayedOpen && snapBeforePreview == snapAfterPreview,
                            "previews=" + previewRec.PreviewCalls.Count + ", open=" + stayedOpen + ", same=" + (snapBeforePreview == snapAfterPreview));
                    }
                    finally { if (!pDlg.IsDisposed) pDlg.Close(); }
                }

                // 3. ServiceOrderView thật: chọn bàn đang mở -> bấm In tạm tính (đổi trạng thái TempPrinted), thêm món -> bấm In chế biến, và bấm In lại bill (F8).
                svc.AddItem(open.Bill.Id, fx.Table3Id, fx.ProdFoodId, 1m, 120000m);
                var printerStore = new MemoryKitchenPrinterStore("MAY-IN-BEP", "MAY-IN-BAR");
                var viewRec = new ServicePrintOutputRecorder();
                using (var host = MakeOffscreenHost())
                {
                    host.ClientSize = new Size(1360, 760);
                    var view = new ServiceOrderView(admin) { Dock = DockStyle.Fill, SuppressPopup = true };
                    view.TableMapForTest.StopAutoRefresh();
                    view.PrintOutputHandlerForTest = viewRec;
                    view.KitchenPrinterStoreForTest = printerStore;
                    host.Controls.Add(view);
                    host.Show();
                    Application.DoEvents();
                    try
                    {
                        TableTileButton tile3 = view.TableMapForTest.FindTileForTest(fx.Table3Id);
                        if (tile3 != null)
                        {
                            tile3.PerformClick();
                            Application.DoEvents();
                        }

                        bool btnHeightsOk = view.TempPrintButtonForTest.Height >= 28
                            && view.KitchenPrintButtonForTest.Height >= 28
                            && view.ReprintButtonForTest.Height >= 28
                            && view.TempPrintButtonForTest.Enabled;

                        // Bấm In tạm tính.
                        view.TempPrintButtonForTest.RaiseClick();
                        Application.DoEvents();
                        int tempCntAfter = DbHelper.Read(db, conn => DbHelper.Int(DbHelper.Scalar(conn, null,
                            "SELECT SOLANINTAMTINH FROM TDONHANG WHERE ID = @I", "@I", open.Bill.Id)));
                        ServiceTableInfo card3 = view.TableMapForTest.FindTable(fx.Table3Id);

                        // Bấm In chế biến (bổ sung +1 Phở).
                        view.KitchenPrintButtonForTest.PerformClick();
                        Application.DoEvents();
                        int kRowsAfterView = CountKitchenRows(db, open.Bill.Id);

                        // Bấm In lại bill (dùng bill đã thanh toán trước đó trong fixture).
                        string paidBillId = fx.CreatedBillIds.Count > 0 ? fx.CreatedBillIds[0] : "";
                        view.LastPaidBillIdForTest = paidBillId;
                        view.ReprintButtonForTest.RaiseClick();
                        Application.DoEvents();

                        bool allPrintCallsOk = viewRec.PrintCalls.Count == 3
                            && PageTextsContain(viewRec.PrintCalls[0].PageTexts, ServicePrintConstants.InvoiceTitleTemp)
                            && PageTextsContain(viewRec.PrintCalls[1].PageTexts, "Pho Bo PRT " + fx.Tag)
                            && PageTextsContain(viewRec.PrintCalls[2].PageTexts, ServicePrintConstants.InvoiceTitleOfficial);

                        Check("SDDV In UI §3 ServiceOrderView thật: nút In tạm tính/In chế biến/In lại bill >= 28px, thao tác thật cập nhật TempPrinted, TINCHEBIEN và in đúng tiêu đề",
                            btnHeightsOk && tempCntAfter == 1
                            && card3 != null && card3.Status == TableStatus.TempPrinted
                            && kRowsAfterView == 4 && allPrintCallsOk,
                            "btn=" + btnHeightsOk + ", tmp=" + tempCntAfter + ", kRows=" + kRowsAfterView + ", calls=" + viewRec.PrintCalls.Count);
                    }
                    finally { host.Close(); }
                }
            }
            finally
            {
                try { stationSvc.SaveGroupSetting(fx.GroupFoodId, null, null); } catch { }
                try { stationSvc.SaveGroupSetting(fx.GroupDrinkId, null, null); } catch { }
                if (!string.IsNullOrEmpty(stationBepId))
                    try { stationSvc.DeleteStation(stationBepId); } catch { }
                if (!string.IsNullOrEmpty(stationBarId))
                    try { stationSvc.DeleteStation(stationBarId); } catch { }
                KitchenStationCache.Invalidate();
                ThemeManager.Apply(savedTheme);
            }
        }
    }
}
