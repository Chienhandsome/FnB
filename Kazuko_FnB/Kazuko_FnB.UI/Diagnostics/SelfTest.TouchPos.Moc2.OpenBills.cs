using System;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.UI.Touch;

namespace Kazuko_FnB.UI.Diagnostics
{
    public static partial class SelfTest
    {
        private static void TouchPosMoc2OpenBillsTests(
            string db,
            ConfigRepository cfgRepo,
            UserSession admin,
            UserSession area1Staff,
            UserSession noPriceUser,
            UserSession otherUser,
            TouchMoc2Fixture fx)
        {
            var svc = new TableService(admin);
            var otherSvc = new TableService(otherUser);

            // Mở hóa đơn trên 5 bàn: Area1 (100k), Area2 (60k), Cancel (30k), Paid (50k), Locked (30k giữ bởi otherUser)
            ServiceOrderHeader bA1 = OpenMoc2Bill(svc, fx, fx.TableOpenA1Id, fx.ProdFoodId, 2m);
            OpenMoc2Bill(svc, fx, fx.TableOpenA2Id, fx.ProdDrinkId, 2m);
            ServiceOrderHeader bCancel = OpenMoc2Bill(svc, fx, fx.TableOpenCancelId, fx.ProdDrinkId, 1m);
            ServiceOrderHeader bPaid = OpenMoc2Bill(svc, fx, fx.TableOpenPaidId, fx.ProdFoodId, 1m);
            OpenMoc2Bill(otherSvc, fx, fx.TableOpenLockedId, fx.ProdDrinkId, 1m);
            svc.UnlockTable(fx.TableOpenA1Id);
            svc.UnlockTable(fx.TableOpenA2Id);
            svc.UnlockTable(fx.TableOpenCancelId);
            svc.UnlockTable(fx.TableOpenPaidId);

            // 1. Admin thấy cả Area1 và Area2 với đúng số tiền; kiểm lưới 2 cột, tiêu đề, màu ô
            bool adminListsAllOk = false;
            bool cancelledWarnOk = false;
            bool paidWarnOk = false;
            bool tapValidReturnsTableOk = false;

            using (var dlg = new TouchOpenBillsDialog(svc))
            {
                dlg.SuppressPopup = true;
                ShowFormOffscreen(dlg, new Size(1366, 768));
                try
                {
                    int idxA1 = dlg.FindBillIndexByTableIdForTest(fx.TableOpenA1Id);
                    int idxA2 = dlg.FindBillIndexByTableIdForTest(fx.TableOpenA2Id);
                    int idxCancel = dlg.FindBillIndexByTableIdForTest(fx.TableOpenCancelId);
                    int idxPaid = dlg.FindBillIndexByTableIdForTest(fx.TableOpenPaidId);
                    TouchGridTile tA1 = dlg.BillGridForTest.GetItemAt(idxA1);
                    TouchGridTile tA2 = dlg.BillGridForTest.GetItemAt(idxA2);

                    adminListsAllOk = dlg.BillGridForTest.Columns == 2
                        && idxA1 >= 0 && idxA2 >= 0 && idxCancel >= 0 && idxPaid >= 0
                        && tA1 != null && tA1.RightTopText == "100.000"
                        && tA2 != null && tA2.RightTopText == "60.000";

                    // Hủy hóa đơn bCancel sau khi hộp Đang mở đã nạp danh sách -> chạm ô phải báo đúng "HÓA ĐƠN NÀY ĐÃ BỊ HỦY"
                    TableTransferResult cr = svc.CancelBill(new CancelBillRequest
                    {
                        BillId = bCancel.Id, TableId = fx.TableOpenCancelId, Reason = "Hủy test M2"
                    });
                    if (cr != null && !string.IsNullOrEmpty(cr.CancelledBillHuyId))
                        fx.CreatedCancelIds.Add(cr.CancelledBillHuyId);
                    dlg.BillGridForTest.TapItemByIndexForTest(idxCancel);
                    cancelledWarnOk = dlg.LastWarningForTest == TouchOpenBillsDialog.BillCancelledMessage
                        && !dlg.IsDisposed && dlg.Visible
                        && dlg.FindBillIndexByTableIdForTest(fx.TableOpenCancelId) < 0;

                    // Thanh toán hóa đơn bPaid sau khi hộp Đang mở đang hiển thị -> chạm ô phải báo đúng "HÓA ĐƠN NÀY ĐÃ THANH TOÁN"
                    int idxPaidNow = dlg.FindBillIndexByTableIdForTest(fx.TableOpenPaidId);
                    PaymentExecutionResult pr = svc.ExecutePayment(new PaymentRequest
                    {
                        PrimaryBillId = bPaid.Id, PrimaryTableId = fx.TableOpenPaidId,
                        CashTendered = 50000m, PrintAfterClose = false, ConfirmDateTransfer = true
                    });
                    dlg.BillGridForTest.TapItemByIndexForTest(idxPaidNow);
                    paidWarnOk = pr.Ok && dlg.LastWarningForTest == TouchOpenBillsDialog.BillPaidMessage
                        && !dlg.IsDisposed && dlg.Visible
                        && dlg.FindBillIndexByTableIdForTest(fx.TableOpenPaidId) < 0;

                    // Chạm ô hợp lệ (Area1) -> đóng hộp OK và trả đúng bàn
                    int idxValidNow = dlg.FindBillIndexByTableIdForTest(fx.TableOpenA1Id);
                    dlg.BillGridForTest.TapItemByIndexForTest(idxValidNow);
                    tapValidReturnsTableOk = dlg.DialogResult == DialogResult.OK
                        && dlg.SelectedTable != null && dlg.SelectedTable.Id == fx.TableOpenA1Id;
                }
                finally { if (!dlg.IsDisposed) dlg.Close(); }
            }

            // 2. Phân quyền khu vực (PhanQuyenTruyCapTheoKhuVuc = 30): staff chỉ thấy Area1, ẩn Area2; user không có FuncXemDonGia ẩn tiền
            cfgRepo.Save(new[] { new ConfigChange { Name = "PhanQuyenTruyCapTheoKhuVuc", DataType = 3, IntValue = 30 } }, "selftest");
            SystemConfig.Reload(db);

            bool areaPermFilterOk = false;
            using (var staffDlg = new TouchOpenBillsDialog(new TableService(area1Staff)))
            {
                staffDlg.SuppressPopup = true;
                ShowFormOffscreen(staffDlg, new Size(1366, 768));
                try
                {
                    int a1 = staffDlg.FindBillIndexByTableIdForTest(fx.TableOpenA1Id);
                    int a2 = staffDlg.FindBillIndexByTableIdForTest(fx.TableOpenA2Id);
                    TouchGridTile tA1 = staffDlg.BillGridForTest.GetItemAt(a1);
                    areaPermFilterOk = a1 >= 0 && a2 < 0 && tA1 != null && tA1.RightTopText == "100.000";
                }
                finally { staffDlg.Close(); }
            }

            cfgRepo.Save(new[] { new ConfigChange { Name = "PhanQuyenTruyCapTheoKhuVuc", DataType = 3, IntValue = 0 } }, "selftest");
            SystemConfig.Reload(db);

            bool hideMoneyNoPricePermOk = false;
            using (var npDlg = new TouchOpenBillsDialog(new TableService(noPriceUser)))
            {
                npDlg.SuppressPopup = true;
                ShowFormOffscreen(npDlg, new Size(1366, 768));
                try
                {
                    int a1 = npDlg.FindBillIndexByTableIdForTest(fx.TableOpenA1Id);
                    TouchGridTile tA1 = npDlg.BillGridForTest.GetItemAt(a1);
                    hideMoneyNoPricePermOk = a1 >= 0 && tA1 != null && string.IsNullOrEmpty(tA1.RightTopText);
                }
                finally { npDlg.Close(); }
            }

            // 3. Từ nút "Đang mở" trên TouchTableMapForm đi qua ĐÚNG đường mở bàn của sơ đồ bàn (mở bàn hợp lệ + chặn bàn đang bị người khác giữ)
            bool mapOpenValidOk = false;
            bool mapOpenLockedBlockedOk = false;
            ServiceTableInfo tbValid = svc.LoadTables().Find(t => t.Id == fx.TableOpenA1Id);
            ServiceTableInfo tbLocked = svc.LoadTables().Find(t => t.Id == fx.TableOpenLockedId);

            using (var mapForm = new TouchTableMapForm(admin))
            {
                mapForm.SuppressPopup = true;
                mapForm.StopAutoRefresh();
                ShowFormOffscreen(mapForm, new Size(1366, 768));
                try
                {
                    string openedTableId = null;
                    string openedBillId = null;
                    mapForm.OrderOpenedOverrideForTest = (t, b) =>
                    {
                        openedTableId = t != null ? t.Id : null;
                        openedBillId = b != null ? b.Id : null;
                    };

                    // Mở bàn hợp lệ qua nút Đang mở
                    TouchOpenBillsDialog.PromptOverrideForTest = s => tbValid;
                    mapForm.OpenBillsButtonForTest.PerformClick();
                    mapOpenValidOk = openedTableId == fx.TableOpenA1Id && openedBillId == bA1.Id;
                    svc.UnlockTable(fx.TableOpenA1Id);

                    // Mở bàn đang bị otherUser giữ qua nút Đang mở -> chặn và báo tên người giữ
                    openedTableId = null;
                    TouchOpenBillsDialog.PromptOverrideForTest = s => tbLocked;
                    mapForm.OpenBillsButtonForTest.PerformClick();
                    string lockedMsg = mapForm.LastMessageForTest ?? "";
                    mapOpenLockedBlockedOk = openedTableId == null
                        && lockedMsg.IndexOf(otherUser.UserName, StringComparison.OrdinalIgnoreCase) >= 0;
                }
                finally
                {
                    TouchOpenBillsDialog.PromptOverrideForTest = null;
                    mapForm.Close();
                }
            }
            otherSvc.UnlockTable(fx.TableOpenLockedId);

            Check("POS Cảm ứng Mốc 2 G10 Đang mở: đúng 2 cột bàn/tiền theo phân quyền khu vực, ẩn tiền khi thiếu FuncXemDonGia, báo đúng bill hủy/đã thanh toán, chạm mở qua đúng đường sơ đồ bàn",
                adminListsAllOk && cancelledWarnOk && paidWarnOk && tapValidReturnsTableOk
                && areaPermFilterOk && hideMoneyNoPricePermOk && mapOpenValidOk && mapOpenLockedBlockedOk,
                "all=" + adminListsAllOk + ", cancel=" + cancelledWarnOk + ", paid=" + paidWarnOk + ", pick=" + tapValidReturnsTableOk
                + ", area=" + areaPermFilterOk + ", hideMoney=" + hideMoneyNoPricePermOk
                + ", mapOk=" + mapOpenValidOk + ", mapLock=" + mapOpenLockedBlockedOk);
        }
    }
}
