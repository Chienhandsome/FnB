using System;
using System.Collections.Generic;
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
        private static void TouchPosReturnUiTests(
            string db,
            ConfigRepository cfgRepo,
            UserSession admin,
            UserSession noReturnUser,
            UserSession noPriceUser,
            TouchReturnFixture fx)
        {
            var svc = new TableService(admin);
            ServiceTableInfo permTable = svc.LoadTables().Find(t => t.Id == fx.TablePermId);
            ServiceOrderHeader permBill = svc.LoadBill(permTable.ActiveBillId);

            // 1. Cấu hình KichHoatChucNangKiemDo = 0 -> không hiện nút Kiểm đồ; = 30 với hóa đơn chưa lưu -> không hiện; = 30 với hóa đơn đã lưu -> hiện
            cfgRepo.Save(new[] { new ConfigChange { Name = SalesManageConstants.ConfigEnableCheckItems, DataType = 3, IntValue = 0 } }, "selftest");
            SystemConfig.Reload(db);

            bool hiddenWhenDisabled = false;
            using (var fOff = new TouchOrderForm(admin, svc, permTable, permBill))
            {
                fOff.SuppressPopup = true;
                ShowFormOffscreen(fOff, new Size(1366, 768));
                try
                {
                    hiddenWhenDisabled = !fOff.CheckItemsButtonForTest.Visible;
                }
                finally { fOff.Close(); }
            }

            cfgRepo.Save(new[] { new ConfigChange { Name = SalesManageConstants.ConfigEnableCheckItems, DataType = 3, IntValue = 30 } }, "selftest");
            SystemConfig.Reload(db);

            bool hiddenWhenNoBill = false;
            using (var fNoBill = new TouchOrderForm(admin, svc, permTable, null))
            {
                fNoBill.SuppressPopup = true;
                ShowFormOffscreen(fNoBill, new Size(1366, 768));
                try
                {
                    hiddenWhenNoBill = !fNoBill.CheckItemsButtonForTest.Visible;
                }
                finally { fNoBill.Close(); }
            }

            bool shownWhenEnabledAndSaved = false;
            string orderWithBtnClip = "";
            using (var fOn = new TouchOrderForm(admin, svc, permTable, permBill))
            {
                fOn.SuppressPopup = true;
                ShowFormOffscreen(fOn, new Size(1366, 768));
                try
                {
                    shownWhenEnabledAndSaved = fOn.CheckItemsButtonForTest.Visible;
                    orderWithBtnClip = FindClippedControls(fOn);
                }
                finally { fOn.Close(); }
            }

            Check("POS Cảm ứng Kiểm đồ UI: tắt cấu hình hoặc chưa có hóa đơn lưu thì ẩn nút Kiểm đồ; bật cấu hình + hóa đơn đã lưu thì hiện và không cắt chữ",
                hiddenWhenDisabled && hiddenWhenNoBill && shownWhenEnabledAndSaved && string.IsNullOrEmpty(orderWithBtnClip),
                "off=" + hiddenWhenDisabled + ", noBill=" + hiddenWhenNoBill + ", on=" + shownWhenEnabledAndSaved + ", clip=" + OneLine(orderWithBtnClip));

            // 2. Hộp TouchReturnItemsDialog: chạm dòng mở bàn phím số tiêu đề "NHẬP SỐ LƯỢNG TRẢ", chặn vượt SL gọi, chọn hợp lệ tô vàng, Thực hiện trả đúng dòng
            var sampleRows = new List<ReturnableItemRow>
            {
                new ReturnableItemRow
                {
                    GroupKey = "g1",
                    ProductId = fx.ProdNormalId,
                    ItemName = "KD Trà Đào " + fx.Tag,
                    UnitId = fx.UnitId,
                    UnitName = "Ly",
                    WarehouseId = fx.WarehouseId,
                    UnitPrice = 40000m,
                    DiscountRate = 10m,
                    OrderQty = 3m,
                    UsedQty = 3m,
                    ReturnQty = 0m
                }
            };

            string numpadTitle = null;
            string overWarn = null;
            bool qtyUnchangedAfterOver = false;
            bool validQtySelectedYellow = false;
            bool emptyApplyBlocked = false;
            bool okConfirmed = false;
            bool noPriceHidden = false;

            using (var dlg = new TouchReturnItemsDialog("HD-TEST", "Bàn 01", sampleRows, true))
            {
                dlg.SuppressPopup = true;
                ShowFormOffscreen(dlg, new Size(1080, 640));
                try
                {
                    // Bấm Thực hiện khi chưa chọn SL trả > 0 -> báo cảnh báo, không đóng hộp
                    dlg.ApplyButtonForTest.PerformClick();
                    Application.DoEvents();
                    emptyApplyBlocked = !string.IsNullOrEmpty(dlg.LastWarningForTest) && dlg.DialogResult != DialogResult.OK;

                    // Chạm dòng nhập 5 (> SL gọi 3) -> báo đúng thông báo vượt quá, giữ nguyên SL trả = 0
                    TouchNumpadDialog.PromptOverrideForTest = req =>
                    {
                        numpadTitle = req.Title;
                        return 5m;
                    };
                    dlg.ItemGridForTest.TapItemByIndexForTest(0);
                    Application.DoEvents();
                    overWarn = dlg.LastWarningForTest;
                    qtyUnchangedAfterOver = dlg.RowsForTest[0].ReturnQty == 0m;

                    // Chạm dòng nhập 2 (<= 3) -> cập nhật ô, tô màu SelectedLineBack, bấm Thực hiện -> DialogResult.OK
                    TouchNumpadDialog.PromptOverrideForTest = req => 2m;
                    dlg.ItemGridForTest.TapItemByIndexForTest(0);
                    Application.DoEvents();
                    Color rowColor = dlg.ItemGridForTest.GetRenderedBackColorForTest(0);
                    TouchGridTile tile = dlg.ItemGridForTest.GetItemAt(0);
                    validQtySelectedYellow = dlg.RowsForTest[0].ReturnQty == 2m
                        && rowColor == TouchPalette.SelectedLineBack
                        && tile != null && tile.Cells != null && tile.Cells.Length == 5
                        && tile.Cells[3] == "3" && tile.Cells[4] == "2";

                    dlg.ApplyButtonForTest.PerformClick();
                    Application.DoEvents();
                    okConfirmed = dlg.DialogResult == DialogResult.OK
                        && dlg.ConfirmedReturns.Count == 1
                        && dlg.ConfirmedReturns[0].ReturnQty == 2m;
                }
                finally
                {
                    TouchNumpadDialog.PromptOverrideForTest = null;
                    if (!dlg.IsDisposed) dlg.Close();
                }
            }

            // Kiểm ẩn đơn giá và % giảm khi không có quyền xem đơn giá
            using (var dlgNoPrice = new TouchReturnItemsDialog("HD-NP", "Bàn 01", sampleRows, false))
            {
                dlgNoPrice.SuppressPopup = true;
                ShowFormOffscreen(dlgNoPrice, new Size(1080, 640));
                try
                {
                    TouchGridTile tile = dlgNoPrice.ItemGridForTest.GetItemAt(0);
                    noPriceHidden = tile != null && tile.Cells != null && tile.Cells.Length == 5
                        && string.IsNullOrEmpty(tile.Cells[1]) && string.IsNullOrEmpty(tile.Cells[2]);
                }
                finally { dlgNoPrice.Close(); }
            }

            Check("POS Cảm ứng Kiểm đồ UI: hộp TouchReturnItemsDialog mở bàn phím số NHẬP SỐ LƯỢNG TRẢ, chặn vượt SL gọi, xác nhận đúng và ẩn giá khi thiếu quyền",
                emptyApplyBlocked && numpadTitle == "NHẬP SỐ LƯỢNG TRẢ"
                && overWarn == ReturnItemRules.FormatReturnQtyExceeded(5m, 3m)
                && qtyUnchangedAfterOver && validQtySelectedYellow && okConfirmed && noPriceHidden,
                "title=" + OneLine(numpadTitle) + ", over=" + OneLine(overWarn) + ", yellow=" + validQtySelectedYellow + ", ok=" + okConfirmed + ", noP=" + noPriceHidden);

            // 3. Luồng bấm nút Kiểm đồ trên TouchOrderForm với người thiếu quyền -> ReLogin bị hủy (không ghi) -> ReLogin admin (ghi thành công)
            var noPermSvc = new TableService(noReturnUser);
            ServiceTableInfo permTblFresh = noPermSvc.LoadTables().Find(t => t.Id == fx.TablePermId);
            ServiceOrderHeader permBillFresh = noPermSvc.LoadBill(permTblFresh.ActiveBillId);
            string askedFunc = null;
            bool blockedNoReLogin = false;
            bool succeededWithReLogin = false;

            using (var orderForm = new TouchOrderForm(noReturnUser, noPermSvc, permTblFresh, permBillFresh))
            {
                orderForm.SuppressPopup = true;
                ShowFormOffscreen(orderForm, new Size(1366, 768));
                try
                {
                    TouchReturnItemsDialog.PromptOverrideForTest = (bName, groups) =>
                    {
                        ReturnItemRules.ApplyReturnQty(groups[0], 1m);
                        return new List<ReturnableItemRow> { groups[0] };
                    };

                    orderForm.ReLoginOverrideForTest = (fid, title) => { askedFunc = fid; return null; };
                    orderForm.CheckItemsButtonForTest.PerformClick();
                    Application.DoEvents();
                    blockedNoReLogin = askedFunc == ServiceOrderConstants.FuncXoaGiamMon
                        && svc.LoadBill(permBillFresh.Id).Lines.Count == 1;

                    orderForm.ReLoginOverrideForTest = (fid, title) => admin;
                    orderForm.CheckItemsButtonForTest.PerformClick();
                    Application.DoEvents();
                    ServiceOrderHeader afterReLogin = svc.LoadBill(permBillFresh.Id);
                    succeededWithReLogin = afterReLogin.Lines.Exists(l => l.Quantity == -1m)
                        && orderForm.CurrentBillForTest.Lines.Exists(l => l.Quantity == -1m);
                }
                finally
                {
                    TouchReturnItemsDialog.PromptOverrideForTest = null;
                    orderForm.Close();
                }
            }

            Check("POS Cảm ứng Kiểm đồ UI: bấm Kiểm đồ khi thiếu quyền gọi ReLogin (FuncXoaGiamMon), hủy thì không ghi, đăng nhập quyền thì trả đồ thành công",
                blockedNoReLogin && succeededWithReLogin,
                "blk=" + blockedNoReLogin + ", ok=" + succeededWithReLogin + ", fn=" + OneLine(askedFunc));

            // 4. Chọn dòng âm trên TouchOrderForm: bấm +, -, Xóa, Khác đều chặn bằng thông báo ngắn và không đổi số lượng
            ServiceTableInfo negTable = svc.LoadTables().Find(t => t.Id == fx.TableNegId);
            ServiceOrderHeader negBill = svc.LoadBill(negTable.ActiveBillId);
            string negDigestBefore = BuildBillDigest(negBill);
            bool uiNegAllBlocked = false;

            using (var negForm = new TouchOrderForm(admin, svc, negTable, negBill))
            {
                negForm.SuppressPopup = true;
                ShowFormOffscreen(negForm, new Size(1366, 768));
                try
                {
                    int negIdx = negForm.CurrentBillForTest.Lines.FindIndex(l => l.Quantity < 0m);
                    negForm.LineGridForTest.TapItemByIndexForTest(negIdx);
                    Application.DoEvents();

                    negForm.LinePlusButtonForTest.PerformClick();
                    bool wPlus = negForm.LastWarningForTest == ServiceOrderConstants.NegativeReturnLineEditBlocked;

                    negForm.LineMinusButtonForTest.PerformClick();
                    bool wMinus = negForm.LastWarningForTest == ServiceOrderConstants.NegativeReturnLineEditBlocked;

                    negForm.LineDeleteButtonForTest.PerformClick();
                    bool wDel = negForm.LastWarningForTest == ServiceOrderConstants.NegativeReturnLineEditBlocked;

                    negForm.LineMoreButtonForTest.PerformClick();
                    bool wMore = negForm.LastWarningForTest == ServiceOrderConstants.NegativeReturnLineEditBlocked;

                    string negDigestAfter = BuildBillDigest(svc.LoadBill(negBill.Id));
                    uiNegAllBlocked = negIdx >= 0 && wPlus && wMinus && wDel && wMore && negDigestBefore == negDigestAfter;
                }
                finally { negForm.Close(); }
            }

            Check("POS Cảm ứng Kiểm đồ UI: chọn dòng âm trên màn gọi món bấm +, -, Xóa, Khác đều bị chặn và không làm sai số lượng",
                uiNegAllBlocked,
                "uiNegBlk=" + uiNegAllBlocked);

            // 5. ScreenFactory cam-ung-kiem-do hỗ trợ size=, gọn 1366x768, không thanh cuộn Windows, không cắt chữ
            bool factoryOk = false;
            bool sizeOk = false;
            bool noScroll = false;
            string previewClip = "";
            using (Form fPreview = ScreenFactory.Create("cam-ung-kiem-do", noPriceUser))
            {
                factoryOk = fPreview is TouchReturnItemsDialog;
                var pv = fPreview as IScreenPreview;
                if (pv != null)
                    pv.Preview("size=1366x768");
                sizeOk = fPreview != null && fPreview.Size == new Size(1366, 768);
                if (fPreview != null)
                {
                    ShowFormOffscreen(fPreview, fPreview.Size);
                    try
                    {
                        noScroll = !HasWindowsScrollBar(fPreview);
                        previewClip = FindClippedControls(fPreview);
                    }
                    finally { fPreview.Close(); }
                }
            }

            Check("POS Cảm ứng Kiểm đồ UI: ScreenFactory cam-ung-kiem-do hỗ trợ size=1366x768, không scrollbar Windows và không cắt chữ",
                factoryOk && sizeOk && noScroll && string.IsNullOrEmpty(previewClip),
                "fac=" + factoryOk + ", sz=" + sizeOk + ", noScroll=" + noScroll + ", clip=" + OneLine(previewClip));
        }
    }
}
