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
        private static void TouchPosMoc2TransferItemTests(
            string db, ConfigRepository cfgRepo, UserSession admin, UserSession noTransferUser, TouchMoc2Fixture fx)
        {
            var svc = new TableService(admin);

            // 1. Hộp chọn số lượng chuyển (TouchTransferItemQtyDialog): bật/tắt nút 1..5 (> k) và Khác (> 6), Tất cả (n) -> null, Khác mở numpad "NHẬP SỐ LƯỢNG" tối đa n
            bool qtyRulesOk = false;
            using (var d1 = new TouchTransferItemQtyDialog("Trà", 1m))
            using (var d4 = new TouchTransferItemQtyDialog("Trà", 4m))
            using (var d6 = new TouchTransferItemQtyDialog("Trà", 6m))
            using (var d7 = new TouchTransferItemQtyDialog("Trà", 7m))
            {
                bool n1 = !d1.QtyButtonForTest(1).Enabled && !d1.OtherButtonForTest.Enabled && d1.AllButtonForTest.Enabled;
                bool n4 = d4.QtyButtonForTest(1).Enabled && d4.QtyButtonForTest(2).Enabled && d4.QtyButtonForTest(3).Enabled
                    && !d4.QtyButtonForTest(4).Enabled && !d4.QtyButtonForTest(5).Enabled && !d4.OtherButtonForTest.Enabled;
                bool n6 = d6.QtyButtonForTest(5).Enabled && !d6.OtherButtonForTest.Enabled;
                bool n7 = d7.QtyButtonForTest(5).Enabled && d7.OtherButtonForTest.Enabled && d7.AllButtonForTest.Text == "Tất cả (7)";

                bool allNullOk = false;
                ShowFormOffscreen(d4, d4.Size);
                try
                {
                    d4.AllButtonForTest.PerformClick();
                    allNullOk = d4.DialogResult == DialogResult.OK && d4.Result != null && d4.Result.Confirmed && !d4.Result.TransferQty.HasValue;
                }
                finally { if (!d4.IsDisposed) d4.Close(); }

                bool otherNumpadOk = false;
                ShowFormOffscreen(d7, d7.Size);
                try
                {
                    TouchNumpadRequest capturedReq = null;
                    TouchNumpadDialog.PromptOverrideForTest = req => { capturedReq = req; return 5m; };
                    d7.OtherButtonForTest.PerformClick();
                    otherNumpadOk = capturedReq != null && capturedReq.Title == "NHẬP SỐ LƯỢNG" && capturedReq.MaxValue == 7m
                        && d7.DialogResult == DialogResult.OK && d7.Result != null && d7.Result.TransferQty == 5m;
                }
                finally
                {
                    TouchNumpadDialog.PromptOverrideForTest = null;
                    if (!d7.IsDisposed) d7.Close();
                }

                qtyRulesOk = n1 && n4 && n6 && n7 && allNullOk && otherNumpadOk;
            }

            // 2. Mở 2 cặp hóa đơn giống nhau (Desktop vs Touch): nguồn có 5 Trà + 1 Phở + 1 Combo; đích có 1 Phở
            ServiceOrderHeader bSrcDt = OpenMoc2Bill(svc, fx, fx.TableTransSrcDtId, fx.ProdDrinkId, 5m);
            svc.AddItem(bSrcDt.Id, fx.TableTransSrcDtId, fx.ProdFoodId, 1m);
            ServiceOrderHeader bDstDt = OpenMoc2Bill(svc, fx, fx.TableTransDstDtId, fx.ProdFoodId, 1m);

            ServiceOrderHeader bSrcTc = OpenMoc2Bill(svc, fx, fx.TableTransSrcTcId, fx.ProdDrinkId, 5m);
            svc.AddItem(bSrcTc.Id, fx.TableTransSrcTcId, fx.ProdFoodId, 1m);
            svc.AddItem(bSrcTc.Id, fx.TableTransSrcTcId, fx.ProdComboId, 1m);
            ServiceOrderHeader bDstTc = OpenMoc2Bill(svc, fx, fx.TableTransDstTcId, fx.ProdFoodId, 1m);

            // 3. TouchTablePickerDialog chế độ TransferItem: chặn bàn trùng, chặn bàn trống, chọn bàn đang có hóa đơn
            bool pickerTransferOk = false;
            using (var picker = new TouchTablePickerDialog(svc, TableTransferMode.TransferItem, fx.TableTransSrcTcId, "Src"))
            {
                picker.SuppressPopup = true;
                ShowFormOffscreen(picker, new Size(1366, 768));
                try
                {
                    int a1Idx = picker.FindAreaIndexForTest(fx.Area1Id);
                    picker.AreaGridForTest.TapItemByIndexForTest(a1Idx);
                    picker.TableGridForTest.TapItemByIndexForTest(picker.FindTableVisibleIndexForTest(fx.TableTransSrcTcId));
                    string warnSelf = picker.LastWarningForTest;
                    picker.TableGridForTest.TapItemByIndexForTest(picker.FindTableVisibleIndexForTest(fx.TableTransEmptyId));
                    string warnEmpty = picker.LastWarningForTest;
                    picker.TableGridForTest.TapItemByIndexForTest(picker.FindTableVisibleIndexForTest(fx.TableTransDstTcId));
                    pickerTransferOk = warnSelf == ServiceTransferConstants.ChooseDifferentTable
                        && warnEmpty == ServiceTransferConstants.DestTableEmptyForItemTransfer
                        && picker.Accepted && picker.SelectedTargetTable != null
                        && picker.SelectedTargetTable.Id == fx.TableTransDstTcId;
                }
                finally { if (!picker.IsDisposed) picker.Close(); }
            }

            // 4. Thiếu quyền FuncChuyenMatHang bị chặn
            svc.UnlockTable(fx.TableTransSrcTcId);
            var limSvc = new TableService(noTransferUser);
            ServiceTableInfo srcTcInfo = svc.LoadTables().Find(t => t.Id == fx.TableTransSrcTcId);
            ServiceTableInfo dstTcInfo = svc.LoadTables().Find(t => t.Id == fx.TableTransDstTcId);
            bool noPermBlocked = false;
            using (var limForm = new TouchOrderForm(noTransferUser, limSvc, srcTcInfo, svc.LoadBill(bSrcTc.Id)))
            {
                limForm.SuppressPopup = true;
                ShowFormOffscreen(limForm, new Size(1366, 768));
                try
                {
                    int drinkIdx = limForm.CurrentBillForTest.Lines.FindIndex(l => l.ProductId == fx.ProdDrinkId);
                    limForm.LineGridForTest.TapItemByIndexForTest(drinkIdx);
                    TouchLineEditDialog.PromptOverrideForTest = ln => new TouchLineEditChoice { Action = TouchLineEditAction.TransferItem };
                    limForm.LineMoreButtonForTest.PerformClick();
                    noPermBlocked = limForm.LastWarningForTest == ServiceOrderConstants.NoPermission;
                }
                finally
                {
                    ResetTouchMoc2TestHooks();
                    limForm.Close();
                }
            }

            // 5. Trên TouchOrderForm admin: combo bị chặn, mật khẩu giảm đồ & chặn in tạm tính, hủy giữa chừng không đổi DB, chuyển 1 phần & trọn dòng khớp desktop
            bool comboBlocked = false;
            bool pwdAndTempBlockOk = false;
            bool cancelMidUnchanged = false;
            bool partialTouchOk = false;
            bool fullTouchOk = false;
            bool stayedOnSource = false;

            svc.SelectTable(fx.TableTransSrcTcId);
            using (var form = new TouchOrderForm(admin, svc, srcTcInfo, svc.LoadBill(bSrcTc.Id)))
            {
                form.SuppressPopup = true;
                ShowFormOffscreen(form, new Size(1366, 768));
                try
                {
                    TouchLineEditDialog.PromptOverrideForTest = ln => new TouchLineEditChoice { Action = TouchLineEditAction.TransferItem };

                    // 5a. Chạm dòng con combo (quy về cha combo) -> chặn với đúng thông báo gốc
                    int comboChildIdx = form.CurrentBillForTest.Lines.FindIndex(l => l.IsComboChild);
                    form.LineGridForTest.TapItemByIndexForTest(comboChildIdx);
                    form.LineMoreButtonForTest.PerformClick();
                    comboBlocked = form.LastWarningForTest == TouchOrderForm.ComboTransferBlockedMessage;

                    // 5b. Bật mật khẩu giảm đồ: hủy mật khẩu -> chặn không mở hộp chọn SL; nhập đúng mật khẩu + bill đã in tạm tính -> chặn TableTempPrintedBlocked
                    cfgRepo.Save(new[]
                    {
                        new ConfigChange { Name = "NhapMatKhauGiamDo", DataType = 3, IntValue = 30 },
                        new ConfigChange { Name = "PasswordGiamDo", DataType = 1, TextValue = "246" }
                    }, "selftest");
                    SystemConfig.Reload(db);

                    int drinkIdx = form.CurrentBillForTest.Lines.FindIndex(l => l.ProductId == fx.ProdDrinkId);
                    form.LineGridForTest.TapItemByIndexForTest(drinkIdx);
                    bool qtyOpenedOnPwdCancel = false;
                    TouchReducePasswordDialog.PromptOverrideForTest = () => null;
                    TouchTransferItemQtyDialog.PromptOverrideForTest = ln => { qtyOpenedOnPwdCancel = true; return null; };
                    form.LineMoreButtonForTest.PerformClick();

                    form.CurrentBillForTest.TempPrintCount = 1;
                    TouchReducePasswordDialog.PromptOverrideForTest = () => "246";
                    form.LineMoreButtonForTest.PerformClick();
                    bool tempBlocked = form.LastWarningForTest == ServiceTransferConstants.TableTempPrintedBlocked;
                    form.CurrentBillForTest.TempPrintCount = 0;
                    pwdAndTempBlockOk = !qtyOpenedOnPwdCancel && tempBlocked;

                    cfgRepo.Save(new[] { new ConfigChange { Name = "NhapMatKhauGiamDo", DataType = 3, IntValue = 0 } }, "selftest");
                    SystemConfig.Reload(db);
                    TouchReducePasswordDialog.PromptOverrideForTest = null;

                    // 5c. Hủy giữa chừng (ở bước chọn bàn đích) -> DB không đổi
                    TouchTransferItemQtyDialog.PromptOverrideForTest = ln => new TouchTransferQtyResult { Confirmed = true, TransferQty = 2m };
                    TouchTablePickerDialog.PromptOverrideForTest = (m, s) => null;
                    decimal dstTotalBefore = svc.LoadBill(bDstTc.Id).TongCong;
                    form.LineMoreButtonForTest.PerformClick();
                    cancelMidUnchanged = svc.LoadBill(bDstTc.Id).TongCong == dstTotalBefore
                        && svc.LoadBill(bSrcTc.Id).Lines.Find(l => l.ProductId == fx.ProdDrinkId).Quantity == 5m;

                    // 5d. Chuyển một phần (2 Trà) qua nút cảm ứng
                    TouchTablePickerDialog.PromptOverrideForTest = (m, s) => dstTcInfo;
                    form.LineMoreButtonForTest.PerformClick();
                    partialTouchOk = form.LastTransferResultForTest != null && form.LastTransferResultForTest.Ok
                        && form.CurrentBillForTest.Lines.Find(l => l.ProductId == fx.ProdDrinkId).Quantity == 3m;

                    // 5e. Chuyển trọn dòng (Tất cả Phở, TransferQty = null) qua nút cảm ứng
                    int foodIdx = form.CurrentBillForTest.Lines.FindIndex(l => l.ProductId == fx.ProdFoodId);
                    form.LineGridForTest.TapItemByIndexForTest(foodIdx);
                    TouchTransferItemQtyDialog.PromptOverrideForTest = ln => new TouchTransferQtyResult { Confirmed = true, TransferQty = null };
                    form.LineMoreButtonForTest.PerformClick();
                    fullTouchOk = form.LastTransferResultForTest != null && form.LastTransferResultForTest.Ok
                        && !form.CurrentBillForTest.Lines.Exists(l => l.ProductId == fx.ProdFoodId);
                    stayedOnSource = form.CurrentTableForTest != null && form.CurrentTableForTest.Id == fx.TableTransSrcTcId
                        && form.CurrentBillForTest != null && form.CurrentBillForTest.Id == bSrcTc.Id;
                }
                finally
                {
                    ResetTouchMoc2TestHooks();
                    form.Close();
                }
            }

            // Đường desktop tương ứng trên cặp bàn Desktop (chuyển 2 Trà + chuyển trọn dòng Phở)
            ServiceOrderHeader dtSrcNow = svc.LoadBill(bSrcDt.Id);
            ServiceOrderLine dtDrink = dtSrcNow.Lines.Find(l => l.ProductId == fx.ProdDrinkId);
            ServiceOrderLine dtFood = dtSrcNow.Lines.Find(l => l.ProductId == fx.ProdFoodId);
            TableTransferResult dtPart = svc.TransferItem(new TransferItemRequest
            {
                SourceBillId = bSrcDt.Id, SourceTableId = fx.TableTransSrcDtId,
                TargetTableId = fx.TableTransDstDtId, LineId = dtDrink.Id, TransferQty = 2m
            });
            TableTransferResult dtFull = svc.TransferItem(new TransferItemRequest
            {
                SourceBillId = bSrcDt.Id, SourceTableId = fx.TableTransSrcDtId,
                TargetTableId = fx.TableTransDstDtId, LineId = dtFood.Id, TransferQty = null
            });

            ServiceOrderHeader dtDstAfter = svc.LoadBill(bDstDt.Id);
            ServiceOrderHeader tcDstAfter = svc.LoadBill(bDstTc.Id);
            ServiceOrderHeader dtSrcAfter = svc.LoadBill(bSrcDt.Id);
            ServiceOrderHeader tcSrcAfter = svc.LoadBill(bSrcTc.Id);
            bool parityOk = dtPart.Ok && dtFull.Ok
                && tcDstAfter.TongCong == dtDstAfter.TongCong && tcDstAfter.TienHang == dtDstAfter.TienHang
                && tcDstAfter.Lines.Count == dtDstAfter.Lines.Count
                && tcSrcAfter.Lines.Find(l => l.ProductId == fx.ProdDrinkId).Quantity == dtSrcAfter.Lines.Find(l => l.ProductId == fx.ProdDrinkId).Quantity
                && !tcSrcAfter.Lines.Exists(l => l.ProductId == fx.ProdFoodId);

            Check("POS Cảm ứng Mốc 2 Chuyển hóa đơn: hộp chọn SL (1..5, Khác > 6, Tất cả), chọn bàn TransferItem, combo/quyền/mật khẩu/tạm tính bị chặn, hủy không đổi DB, chuyển trọn & 1 phần khớp desktop",
                qtyRulesOk && pickerTransferOk && noPermBlocked && comboBlocked && pwdAndTempBlockOk
                && cancelMidUnchanged && partialTouchOk && fullTouchOk && stayedOnSource && parityOk,
                "qty=" + qtyRulesOk + ", pick=" + pickerTransferOk + ", perm=" + noPermBlocked + ", combo=" + comboBlocked
                + ", pwdTmp=" + pwdAndTempBlockOk + ", cancel=" + cancelMidUnchanged + ", part=" + partialTouchOk
                + ", full=" + fullTouchOk + ", stay=" + stayedOnSource + ", parity=" + parityOk);
        }
    }
}
