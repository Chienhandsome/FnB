using System;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Touch;

namespace Kazuko_FnB.UI.Diagnostics
{
    public static partial class SelfTest
    {
        private static void TouchPosMoveMergeParityAndLockTests(
            string db, UserSession admin, UserSession limited, UserSession otherUser, TouchPayFixture fx)
        {
            var svc = new TableService(admin);
            var otherSvc = new TableService(otherUser);

            // Tạo 2 cặp bàn cho Chuyển bàn (Area1 giá 30k -> Area2 giá 40k, GiaMatHangKhiChuyenBan=0 nâng giá)
            ServiceOrderHeader bMoveDt = OpenSeededTouchPayBill(svc, fx, fx.TableMoveSrcDtId, fx.ProdDrinkId, 2m);
            ServiceOrderHeader bMoveTc = OpenSeededTouchPayBill(svc, fx, fx.TableMoveSrcTcId, fx.ProdDrinkId, 2m);

            // 1. Kiểm màn chọn bàn thật G9 (nền tím, chặn bàn trùng/đang dùng khi chuyển, chặn bàn trống khi gộp)
            bool pickerUiOk = false;
            using (var picker = new TouchTablePickerDialog(svc, TableTransferMode.MoveTable, fx.TableMoveSrcTcId, "Src"))
            {
                picker.SuppressPopup = true;
                ShowFormOffscreen(picker, new Size(1366, 768));
                try
                {
                    bool purpleBg = picker.BackColor == TouchPalette.PickTableBackground;
                    int a1Idx = picker.FindAreaIndexForTest(fx.Area1Id);
                    picker.AreaGridForTest.TapItemByIndexForTest(a1Idx);
                    int selfIdx = picker.FindTableVisibleIndexForTest(fx.TableMoveSrcTcId);
                    picker.TableGridForTest.TapItemByIndexForTest(selfIdx);
                    string warnSelf = picker.LastWarningForTest;

                    int busyIdx = picker.FindTableVisibleIndexForTest(fx.TableMoveSrcDtId);
                    picker.TableGridForTest.TapItemByIndexForTest(busyIdx);
                    string warnBusy = picker.LastWarningForTest;

                    int a2Idx = picker.FindAreaIndexForTest(fx.Area2Id);
                    picker.AreaGridForTest.TapItemByIndexForTest(a2Idx);
                    picker.RefreshButtonForTest.PerformClick();
                    int dstIdx = picker.FindTableVisibleIndexForTest(fx.TableMoveDstTcId);
                    picker.TableGridForTest.TapItemByIndexForTest(dstIdx);
                    pickerUiOk = purpleBg
                        && warnSelf == ServiceTransferConstants.ChooseDifferentTable
                        && warnBusy == ServiceTransferConstants.DestTableInUseForMove
                        && picker.Accepted && picker.SelectedTargetTable != null
                        && picker.SelectedTargetTable.Id == fx.TableMoveDstTcId;
                }
                finally { if (!picker.IsDisposed) picker.Close(); }
            }

            // 2. Chuyển bàn Desktop vs Touch + kiểm khóa bàn + hủy giữa chừng + thiếu quyền
            TableTransferResult dtMove = svc.MoveTable(new MoveTableRequest
            {
                SourceBillId = bMoveDt.Id,
                SourceTableId = fx.TableMoveSrcDtId,
                TargetTableId = fx.TableMoveDstDtId
            });
            svc.UnlockTable(fx.TableMoveDstDtId);

            // Kiểm thiếu quyền bị chặn trên TouchOrderForm trước khi chuyển bằng admin
            svc.UnlockTable(fx.TableMoveSrcTcId);
            var limSvc = new TableService(limited);
            ServiceTableInfo srcTcInfo = limSvc.LoadTables().Find(t => t.Id == fx.TableMoveSrcTcId);
            bool noPermMoveBlk = false;
            using (var limForm = new TouchOrderForm(limited, limSvc, srcTcInfo, svc.LoadBill(bMoveTc.Id)))
            {
                limForm.SuppressPopup = true;
                ShowFormOffscreen(limForm, new Size(1366, 768));
                try
                {
                    limForm.MoveTableButtonForTest.PerformClick();
                    noPermMoveBlk = limForm.LastWarningForTest == ServiceOrderConstants.NoPermission
                        && limForm.CurrentTableForTest.Id == fx.TableMoveSrcTcId;
                }
                finally { limForm.Close(); }
            }

            ServiceTableInfo dstTcInfo = svc.LoadTables().Find(t => t.Id == fx.TableMoveDstTcId);
            bool cancelMoveUnchanged = false;
            bool moveSwitchedScreen = false;
            bool oldUnlockedDuringOpen = false;
            bool newLockedDuringOpen = false;

            svc.SelectTable(fx.TableMoveSrcTcId);
            using (var form = new TouchOrderForm(admin, svc, srcTcInfo, svc.LoadBill(bMoveTc.Id)))
            {
                form.SuppressPopup = true;
                ShowFormOffscreen(form, new Size(1366, 768));
                try
                {
                    // Hủy ở bước xác nhận không đổi DB
                    TouchTablePickerDialog.PromptOverrideForTest = (m, s) => dstTcInfo;
                    TouchConfirmDialog.ConfirmOverrideForTest = (t, m) => false;
                    form.MoveTableButtonForTest.PerformClick();
                    cancelMoveUnchanged = form.CurrentTableForTest.Id == fx.TableMoveSrcTcId
                        && ReadBillTableId(db, bMoveTc.Id) == fx.TableMoveSrcTcId;

                    // Xác nhận chuyển bàn thật qua nút cảm ứng
                    TouchConfirmDialog.ConfirmOverrideForTest = (t, m) => true;
                    form.MoveTableButtonForTest.PerformClick();
                    Application.DoEvents();

                    moveSwitchedScreen = form.LastTransferResultForTest != null && form.LastTransferResultForTest.Ok
                        && form.CurrentTableForTest.Id == fx.TableMoveDstTcId
                        && form.CurrentBillForTest != null && form.CurrentBillForTest.TableId == fx.TableMoveDstTcId;
                    oldUnlockedDuringOpen = otherSvc.SelectTable(fx.TableMoveSrcTcId).Ok;
                    otherSvc.UnlockTable(fx.TableMoveSrcTcId);
                    newLockedDuringOpen = !otherSvc.SelectTable(fx.TableMoveDstTcId).Ok;
                }
                finally
                {
                    ResetTouchPayTestHooks();
                    form.Close();
                }
            }
            bool newUnlockedAfterClose = otherSvc.SelectTable(fx.TableMoveDstTcId).Ok;
            otherSvc.UnlockTable(fx.TableMoveDstTcId);

            ServiceOrderHeader dtMovedReload = svc.LoadBill(bMoveDt.Id);
            ServiceOrderHeader tcMovedReload = svc.LoadBill(bMoveTc.Id);
            bool moveParityOk = dtMove.Ok && dtMovedReload != null && tcMovedReload != null
                && tcMovedReload.TableId == fx.TableMoveDstTcId
                && tcMovedReload.TongCong == dtMovedReload.TongCong && tcMovedReload.TongCong == 80000m
                && tcMovedReload.TienHang == dtMovedReload.TienHang
                && tcMovedReload.Lines.Count == 1 && tcMovedReload.Lines[0].UnitPrice == 40000m;

            Check("POS Cảm ứng §7 P3 G9 Chuyển bàn cảm ứng: màn tím kiểm đích đúng, thiếu quyền chặn, hủy không đổi DB, kết quả CSDL giống desktop và nhả khóa đúng",
                pickerUiOk && noPermMoveBlk && cancelMoveUnchanged && moveSwitchedScreen
                && oldUnlockedDuringOpen && newLockedDuringOpen && newUnlockedAfterClose && moveParityOk,
                "pick=" + pickerUiOk + ", perm=" + noPermMoveBlk + ", cancel=" + cancelMoveUnchanged
                + ", sw=" + moveSwitchedScreen + ", lk=" + oldUnlockedDuringOpen + "/" + newLockedDuringOpen + "/" + newUnlockedAfterClose
                + ", parity=" + moveParityOk);

            // 3. Gộp bàn Desktop vs Touch (nguồn Area1 30k gộp vào đích Area2 40k -> giá nâng 40k, tổng giống desktop, lưu TDONHANGHUY)
            ServiceOrderHeader bMergeSrcDt = OpenSeededTouchPayBill(svc, fx, fx.TableMergeSrcDtId, fx.ProdDrinkId, 1m);
            ServiceOrderHeader bMergeDstDt = OpenSeededTouchPayBill(svc, fx, fx.TableMergeDstDtId, fx.ProdFoodId, 1m);
            ServiceOrderHeader bMergeSrcTc = OpenSeededTouchPayBill(svc, fx, fx.TableMergeSrcTcId, fx.ProdDrinkId, 1m);
            ServiceOrderHeader bMergeDstTc = OpenSeededTouchPayBill(svc, fx, fx.TableMergeDstTcId, fx.ProdFoodId, 1m);

            TableTransferResult dtMerge = svc.MergeTable(new MergeTableRequest
            {
                SourceBillId = bMergeSrcDt.Id,
                SourceTableId = fx.TableMergeSrcDtId,
                TargetTableId = fx.TableMergeDstDtId
            });
            if (dtMerge.Ok && !string.IsNullOrEmpty(dtMerge.CancelledBillHuyId))
                fx.CreatedCancelIds.Add(dtMerge.CancelledBillHuyId);
            svc.UnlockTable(fx.TableMergeDstDtId);

            ServiceTableInfo mSrcTc = svc.LoadTables().Find(t => t.Id == fx.TableMergeSrcTcId);
            ServiceTableInfo mDstTc = svc.LoadTables().Find(t => t.Id == fx.TableMergeDstTcId);
            bool mergeViaBtnOk = false;
            svc.SelectTable(fx.TableMergeSrcTcId);
            using (var form = new TouchOrderForm(admin, svc, mSrcTc, svc.LoadBill(bMergeSrcTc.Id)))
            {
                form.SuppressPopup = true;
                ShowFormOffscreen(form, new Size(1366, 768));
                try
                {
                    TouchTablePickerDialog.PromptOverrideForTest = (m, s) => mDstTc;
                    TouchConfirmDialog.ConfirmOverrideForTest = (t, m) => true;
                    form.MergeTableButtonForTest.PerformClick();
                    Application.DoEvents();
                    TableTransferResult mr = form.LastTransferResultForTest;
                    if (mr != null && !string.IsNullOrEmpty(mr.CancelledBillHuyId))
                        fx.CreatedCancelIds.Add(mr.CancelledBillHuyId);
                    mergeViaBtnOk = mr != null && mr.Ok
                        && form.CurrentTableForTest.Id == fx.TableMergeDstTcId
                        && form.CurrentBillForTest != null && form.CurrentBillForTest.Id == bMergeDstTc.Id;
                }
                finally
                {
                    ResetTouchPayTestHooks();
                    form.Close();
                }
            }
            bool mergeUnlockOk = otherSvc.SelectTable(fx.TableMergeSrcTcId).Ok && otherSvc.SelectTable(fx.TableMergeDstTcId).Ok;
            otherSvc.UnlockTable(fx.TableMergeSrcTcId);
            otherSvc.UnlockTable(fx.TableMergeDstTcId);

            ServiceOrderHeader dtMerged = svc.LoadBill(bMergeDstDt.Id);
            ServiceOrderHeader tcMerged = svc.LoadBill(bMergeDstTc.Id);
            bool mergeParityOk = dtMerge.Ok && mergeViaBtnOk && dtMerged != null && tcMerged != null
                && svc.LoadBill(bMergeSrcTc.Id) == null
                && tcMerged.Lines.Count == dtMerged.Lines.Count && tcMerged.Lines.Count == 2
                && tcMerged.TongCong == dtMerged.TongCong && tcMerged.TongCong == 100000m
                && tcMerged.TienHang == dtMerged.TienHang;

            Check("POS Cảm ứng §7 P3 G9 Gộp bàn cảm ứng cho dữ liệu CSDL (tổng, dòng, xóa nguồn, lưu TDONHANGHUY) giống desktop và nhả khóa đúng",
                mergeParityOk && mergeUnlockOk,
                "parity=" + mergeParityOk + ", unlock=" + mergeUnlockOk);
        }

        private static string ReadBillTableId(string db, string billId)
        {
            return DbHelper.Read(db, conn => DbHelper.Str(DbHelper.Scalar(conn, null,
                "SELECT DBANID FROM TDONHANG WHERE ID = @I", "@I", billId)));
        }
    }
}
