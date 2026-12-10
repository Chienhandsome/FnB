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
        private static void TouchPosActionsScreenAndDialogUiTests(string db, UserSession admin, TouchPosActionFixture fx)
        {
            // 1. ScreenFactory: 4 id mới (cam-ung-sua-dong, cam-ung-tim-mon, cam-ung-giam-gia-nhom, cam-ung-ghi-chu), gọn 1366x768, không cắt chữ, không scrollbar
            bool sfTypesOk = false;
            string sfClip = "";
            bool sfNoScroll = true;
            using (Form fEdit = ScreenFactory.Create("cam-ung-sua-dong", admin))
            using (Form fSearch = ScreenFactory.Create("cam-ung-tim-mon", admin))
            using (Form fGrp = ScreenFactory.Create("cam-ung-giam-gia-nhom", admin))
            using (Form fNote = ScreenFactory.Create("cam-ung-ghi-chu", admin))
            {
                sfTypesOk = fEdit is TouchLineEditDialog
                    && fSearch is TouchSearchItemDialog
                    && fGrp is TouchGroupDiscountDialog
                    && fNote is TouchLineNoteDialog;

                foreach (Form f in new[] { fEdit, fSearch, fGrp, fNote })
                {
                    if (f == null) continue;
                    Size sz = f is TouchSearchItemDialog ? new Size(1366, 768) : f.Size;
                    ShowFormOffscreen(f, sz);
                    try
                    {
                        if (HasWindowsScrollBar(f))
                            sfNoScroll = false;
                        string clip = FindClippedControls(f);
                        if (!string.IsNullOrEmpty(clip))
                            sfClip += f.GetType().Name + ":" + clip + "; ";
                    }
                    finally { f.Close(); }
                }
            }
            Check("POS Cảm ứng §7 ScreenFactory đăng ký đủ 4 id phần 2, không cắt chữ và không thanh cuộn Windows",
                sfTypesOk && sfNoScroll && string.IsNullOrEmpty(sfClip),
                "types=" + sfTypesOk + ", noScroll=" + sfNoScroll + ", clip=" + OneLine(sfClip));

            // 2. G3: Chạm dòng hiện 4 nút +, -, Xóa, Khác đè đầu hóa đơn; chạm lại dòng hoặc chạm ngoài thì ẩn; combo con quy về combo cha
            var svc = new TableService(admin);
            ServiceOpResult openOverlay = svc.OpenTable(fx.TableTouchId, false);
            fx.CreatedBillIds.Add(openOverlay.Bill.Id);
            svc.AddItem(openOverlay.Bill.Id, fx.TableTouchId, fx.ProdComboId, 1m);
            ServiceTableInfo tbl = svc.LoadTables().Find(t => t.Id == fx.TableTouchId);
            ServiceOrderHeader billCombo = svc.LoadBill(openOverlay.Bill.Id);

            bool overlayShown = false;
            bool overlayToggledOff = false;
            bool overlayHideOutside = false;
            bool comboChildResolvesParent = false;
            string overlayClip = "";
            using (var form = new TouchOrderForm(admin, svc, tbl, billCombo))
            {
                form.SuppressPopup = true;
                ShowFormOffscreen(form, new Size(1366, 768));
                try
                {
                    // Tìm chỉ số dòng cha và dòng con combo theo IsComboChild (cùng TIMECREATED nên thứ tự ID không cố định)
                    int parentIdx = form.CurrentBillForTest.Lines.FindIndex(l => !l.IsComboChild);
                    int childIdx = form.CurrentBillForTest.Lines.FindIndex(l => l.IsComboChild);
                    if (parentIdx >= 0 && childIdx >= 0)
                    {
                        form.LineGridForTest.TapItemByIndexForTest(childIdx);
                        Application.DoEvents();
                        ServiceOrderLine parentLine = form.CurrentBillForTest.Lines[parentIdx];
                        comboChildResolvesParent = string.Equals(form.SelectedLineIdForTest, parentLine.Id, StringComparison.Ordinal);
                        Color parentColor = form.LineGridForTest.GetRenderedBackColorForTest(parentIdx);
                        overlayShown = form.LineActionBarForTest.Visible
                            && parentColor == TouchPalette.SelectedLineBack
                            && form.LinePlusButtonForTest.Visible && form.LineMinusButtonForTest.Visible
                            && form.LineDeleteButtonForTest.Visible && form.LineMoreButtonForTest.Visible;
                        overlayClip = FindClippedControls(form);

                        // Chạm lại dòng cha -> ẩn dải 4 nút
                        form.LineGridForTest.TapItemByIndexForTest(parentIdx);
                        Application.DoEvents();
                        overlayToggledOff = !form.LineActionBarForTest.Visible && string.IsNullOrEmpty(form.SelectedLineIdForTest);

                        // Chạm lại dòng -> chạm vùng trống ngoài -> ẩn dải 4 nút
                        form.LineGridForTest.TapItemByIndexForTest(parentIdx);
                        Application.DoEvents();
                        bool tappedEmpty = form.LineGridForTest.TapEmptyAreaForTest();
                        Application.DoEvents();
                        overlayHideOutside = tappedEmpty && !form.LineActionBarForTest.Visible && string.IsNullOrEmpty(form.SelectedLineIdForTest);
                    }
                }
                finally { form.Close(); }
            }
            // Hủy bill tạm này để trả TableTouchId sạch cho ca Parity và ghi nhận id dọn TDONHANGHUY
            TableTransferResult cleanCancel = svc.CancelBill(new CancelBillRequest
            {
                BillId = openOverlay.Bill.Id,
                TableId = fx.TableTouchId,
                Reason = "Dọn test"
            });
            if (cleanCancel != null && !string.IsNullOrEmpty(cleanCancel.CancelledBillHuyId))
                fx.CreatedCancelIds.Add(cleanCancel.CancelledBillHuyId);
            Check("POS Cảm ứng §7 G3 Dải 4 nút +, -, Xóa, Khác đè đầu hóa đơn, chạm lại/chạm ngoài ẩn, combo con quy về cha và không cắt chữ",
                overlayShown && overlayToggledOff && overlayHideOutside && comboChildResolvesParent && string.IsNullOrEmpty(overlayClip),
                "shown=" + overlayShown + ", toggle=" + overlayToggledOff + ", out=" + overlayHideOutside + ", combo=" + comboChildResolvesParent + ", clip=" + OneLine(overlayClip));

            // 3. G4 hộp Khác: Mốc 2 nút Chuyển hóa đơn đã nối lệnh TransferItem (không còn báo Chức năng đang làm), nút +2 trả Choice(+2)
            bool g4TransferOk = false;
            bool g4Plus2Ok = false;
            using (var g4 = new TouchLineEditDialog("Phở Bò", 3m, true))
            {
                g4.SuppressPopup = true;
                ShowFormOffscreen(g4, g4.Size);
                try
                {
                    g4.TransferButtonForTest.PerformClick();
                    g4TransferOk = g4.Choice != null && g4.Choice.Action == TouchLineEditAction.TransferItem
                        && g4.LastInfoForTest != TouchModeRunner.FeatureInProgressMessage;
                }
                finally { if (!g4.IsDisposed) g4.Close(); }
            }
            using (var g4b = new TouchLineEditDialog("Phở Bò", 3m, true))
            {
                g4b.SuppressPopup = true;
                ShowFormOffscreen(g4b, g4b.Size);
                try
                {
                    g4b.PlusButtonForTest(2).PerformClick();
                    g4Plus2Ok = g4b.Choice != null && g4b.Choice.Action == TouchLineEditAction.Increase && g4b.Choice.Delta == 2m;
                }
                finally { if (!g4b.IsDisposed) g4b.Close(); }
            }
            Check("POS Cảm ứng §7 G4 Hộp Khác: Chuyển hóa đơn báo Chức năng đang làm và +2 trả đúng lệnh tăng 2",
                g4TransferOk && g4Plus2Ok,
                "transfer=" + g4TransferOk + ", plus2=" + g4Plus2Ok);

            // 4. G6 Tìm món: lưới 4 cột, gõ không dấu qua QWERTY tìm ra món có dấu tiếng Việt, chạm kết quả trả đúng món
            List<ServiceMenuItem> allItems = svc.LoadMenuItems();
            bool g6ColsOk = false;
            bool g6FoldSearchOk = false;
            bool g6PickOk = false;
            using (var search = new TouchSearchItemDialog(allItems, "1", true))
            {
                ShowFormOffscreen(search, new Size(1366, 768));
                try
                {
                    g6ColsOk = search.ResultGridForTest.Columns == 4 && !HasWindowsScrollBar(search);
                    foreach (string k in new[] { "t", "r", "a", "Khoảng trắng", "d", "a", "o" })
                        search.KeyboardForTest.FindKeyForTest(k).PerformClick();
                    Application.DoEvents();
                    int foundIdx = search.FindResultIndexForTest(fx.ProdDrinkId);
                    int foodIdx = search.FindResultIndexForTest(fx.ProdFoodId);
                    g6FoldSearchOk = foundIdx >= 0 && foodIdx < 0;
                    if (foundIdx >= 0)
                    {
                        search.ResultGridForTest.TapItemByIndexForTest(foundIdx);
                        Application.DoEvents();
                        g6PickOk = search.SelectedItem != null && search.SelectedItem.Id == fx.ProdDrinkId;
                    }
                }
                finally { if (!search.IsDisposed) search.Close(); }
            }
            Check("POS Cảm ứng §7 G6 Tìm món 4 cột, lọc không dấu qua bàn phím QWERTY và chạm kết quả trả đúng món",
                g6ColsOk && g6FoldSearchOk && g6PickOk,
                "cols=" + g6ColsOk + ", fold=" + g6FoldSearchOk + ", pick=" + g6PickOk);

            // 5. G7 Giảm giá nhóm (chạm ô mở bàn phím số) + Hộp ghi chú có ghi chú mẫu + Hộp giảm giá dòng + Hộp chọn giá cảm ứng
            bool g7Ok = false;
            using (var g7 = new TouchGroupDiscountDialog())
            {
                g7.SuppressPopup = true;
                ShowFormOffscreen(g7, g7.Size);
                try
                {
                    TouchNumpadDialog.PromptOverrideForTest = req => 15m;
                    g7.FieldButtonForTest(0).PerformClick();
                    TouchNumpadDialog.PromptOverrideForTest = req => 20m;
                    g7.FieldButtonForTest(1).PerformClick();
                    g7.ApplyButtonForTest.PerformClick();
                    g7Ok = g7.Result.FoodRate == 15m && g7.Result.DrinkRate == 20m
                        && g7.Result.ServiceRate == 0m && g7.Result.OtherRate == 0m;
                }
                finally
                {
                    TouchNumpadDialog.PromptOverrideForTest = null;
                    if (!g7.IsDisposed) g7.Close();
                }
            }

            List<LineNoteNode> noteNodes = new LineNoteRepository(db).LoadAll();
            bool notePresetOk = false;
            using (var noteDlg = new TouchLineNoteDialog("Trà Đào", "", noteNodes))
            {
                ShowFormOffscreen(noteDlg, noteDlg.Size);
                try
                {
                    int idx = -1;
                    for (int i = 0; i < noteDlg.PresetGridForTest.ItemCount; i++)
                    {
                        var nd = noteDlg.PresetGridForTest.GetItemAt(i).Tag as LineNoteNode;
                        if (nd != null && nd.Id == fx.NotePresetId) { idx = i; break; }
                    }
                    if (idx >= 0)
                    {
                        noteDlg.PresetGridForTest.TapItemByIndexForTest(idx);
                        noteDlg.OkButtonForTest.PerformClick();
                        notePresetOk = noteDlg.Result == "Ít đường nhiều đá " + fx.Tag;
                    }
                }
                finally { if (!noteDlg.IsDisposed) noteDlg.Close(); }
            }

            bool lineDiscOk = false;
            using (var ld = new TouchLineDiscountDialog("Phở Bò", 50000m, 0m))
            {
                ShowFormOffscreen(ld, ld.Size);
                try
                {
                    ld.AmountFieldForTest.PerformClick();
                    ld.KeyForTest("1").PerformClick();
                    ld.KeyForTest("0").PerformClick();
                    ld.KeyForTest("000").PerformClick();
                    ld.OkButtonForTest.PerformClick();
                    lineDiscOk = ld.DiscountAmount == 10000m && ld.DiscountRate == 20m;
                }
                finally { if (!ld.IsDisposed) ld.Close(); }
            }

            ServiceMenuItem drinkItem = allItems.Find(x => x.Id == fx.ProdDrinkId);
            bool priceChoiceDlgOk = false;
            using (var pc = new TouchPriceChoiceDialog(drinkItem))
            {
                ShowFormOffscreen(pc, pc.Size);
                try
                {
                    if (pc.ChoiceButtonsForTest.Count >= 2)
                    {
                        pc.ChoiceButtonsForTest[1].PerformClick();
                        priceChoiceDlgOk = pc.SelectedPrice == 42000m;
                    }
                }
                finally { if (!pc.IsDisposed) pc.Close(); }
            }

            Check("POS Cảm ứng §7 G7/Ghi chú/Giảm giá dòng/Chọn giá cảm ứng hoạt động đúng qua nút thật",
                g7Ok && notePresetOk && lineDiscOk && priceChoiceDlgOk,
                "g7=" + g7Ok + ", note=" + notePresetOk + ", lineDisc=" + lineDiscOk + ", price=" + priceChoiceDlgOk);

            // 6. Hộp mật khẩu giảm đồ + hộp nhập lý do cảm ứng: nhập sai giữ hộp & báo lỗi, nhập đúng đóng OK, không cắt chữ
            var cfgRepo = new ConfigRepository(db);
            bool oldReq = SystemConfig.NhapMatKhauGiamDo;
            string oldVal = SystemConfig.PasswordGiamDo;
            bool pwdDlgOk = false;
            bool promptDlgOk = false;
            try
            {
                cfgRepo.Save(new[]
                {
                    new ConfigChange { Name = "NhapMatKhauGiamDo", DataType = 3, IntValue = 30 },
                    new ConfigChange { Name = "PasswordGiamDo", DataType = 1, TextValue = "135" }
                }, "selftest");
                SystemConfig.Reload(db);

                using (var pwdDlg = new TouchReducePasswordDialog("Giảm món: Phở Bò"))
                {
                    ShowFormOffscreen(pwdDlg, pwdDlg.Size);
                    try
                    {
                        string clip = FindClippedControls(pwdDlg);
                        pwdDlg.KeyForTest("9").PerformClick();
                        pwdDlg.OkButtonForTest.PerformClick();
                        bool wrongStayedOpen = !pwdDlg.IsDisposed && pwdDlg.Visible
                            && pwdDlg.ErrorLabelForTest.Text == ServiceOrderConstants.WrongReducePassword
                            && pwdDlg.PasswordBoxForTest.Text == "";
                        pwdDlg.KeyForTest("1").PerformClick();
                        pwdDlg.KeyForTest("3").PerformClick();
                        pwdDlg.KeyForTest("5").PerformClick();
                        pwdDlg.OkButtonForTest.PerformClick();
                        pwdDlgOk = wrongStayedOpen && pwdDlg.Accepted && string.IsNullOrEmpty(clip);
                    }
                    finally { if (!pwdDlg.IsDisposed) pwdDlg.Close(); }
                }

                using (var txtDlg = new TouchTextPromptDialog("LÝ DO XÓA MÓN", "Nhập lý do:", "", true))
                {
                    ShowFormOffscreen(txtDlg, txtDlg.Size);
                    try
                    {
                        string clip = FindClippedControls(txtDlg);
                        txtDlg.OkButtonForTest.PerformClick();
                        bool emptyBlocked = !txtDlg.IsDisposed && !string.IsNullOrEmpty(txtDlg.ErrorLabelForTest.Text);
                        txtDlg.KeyboardForTest.FindKeyForTest("k").PerformClick();
                        txtDlg.KeyboardForTest.FindKeyForTest("h").PerformClick();
                        txtDlg.OkButtonForTest.PerformClick();
                        promptDlgOk = emptyBlocked && txtDlg.Result == "kh" && string.IsNullOrEmpty(clip);
                    }
                    finally { if (!txtDlg.IsDisposed) txtDlg.Close(); }
                }
            }
            finally
            {
                cfgRepo.Save(new[]
                {
                    new ConfigChange { Name = "NhapMatKhauGiamDo", DataType = 3, IntValue = oldReq ? 30 : 0 },
                    new ConfigChange { Name = "PasswordGiamDo", DataType = 1, TextValue = oldVal ?? "" }
                }, "selftest");
                SystemConfig.Reload(db);
            }
            Check("POS Cảm ứng §7 Hộp mật khẩu giảm đồ và hộp lý do cảm ứng kiểm lỗi/đồng ý đúng và không cắt chữ",
                pwdDlgOk && promptDlgOk,
                "pwd=" + pwdDlgOk + ", prompt=" + promptDlgOk);

            // 7. Phím "Đóng" trên bàn phím QWERTY tương đương Hủy bỏ (không lưu/không xác thực) ở 3 hộp thoại
            bool closePromptCancel = false, closeReLoginCancel = false, closeNoteCancel = false;
            using (var d1 = new TouchTextPromptDialog("LÝ DO HỦY HÓA ĐƠN", "Nhập lý do:", "ly do huy", true))
            {
                ShowFormOffscreen(d1, d1.Size);
                try { d1.KeyboardForTest.FindKeyForTest("Đóng").PerformClick(); closePromptCancel = d1.DialogResult == DialogResult.Cancel && d1.Result == null && (d1.IsDisposed || !d1.Visible); }
                finally { if (!d1.IsDisposed) d1.Close(); }
            }
            using (var d2 = new TouchReLoginDialog(db, ServiceOrderConstants.FuncHuyHoaDon, "Hủy hóa đơn"))
            {
                ShowFormOffscreen(d2, d2.Size);
                try { d2.UserBoxForTest.Text = "admin"; d2.PassBoxForTest.Text = "1"; d2.KeyboardForTest.FindKeyForTest("Đóng").PerformClick(); closeReLoginCancel = d2.DialogResult == DialogResult.Cancel && d2.VerifiedSession == null && (d2.IsDisposed || !d2.Visible); }
                finally { if (!d2.IsDisposed) d2.Close(); }
            }
            using (var d3 = new TouchLineNoteDialog("Phở Bò", "Không hành", noteNodes))
            {
                ShowFormOffscreen(d3, d3.Size);
                try { d3.KeyboardForTest.FindKeyForTest("Đóng").PerformClick(); closeNoteCancel = d3.DialogResult == DialogResult.Cancel && d3.Result == null && (d3.IsDisposed || !d3.Visible); }
                finally { if (!d3.IsDisposed) d3.Close(); }
            }
            Check("POS Cảm ứng §7 Phím Đóng trên bàn phím QWERTY tương đương Hủy bỏ ở hộp lý do, đăng nhập quyền và ghi chú",
                closePromptCancel && closeReLoginCancel && closeNoteCancel,
                "prompt=" + closePromptCancel + ", relogin=" + closeReLoginCancel + ", note=" + closeNoteCancel);
        }

        private static void TouchPosActionsKitchenAndDebtTests(
            string db, ConfigRepository cfgRepo, UserSession admin, TouchPosActionFixture fx)
        {
            var svc = new TableService(admin);
            var stationSvc = new KitchenStationService(db);
            string stBep = null;
            string stBar = null;
            try
            {
                cfgRepo.Save(new[]
                {
                    new ConfigChange { Name = "SuDungChucNangInXuongBep", DataType = 3, IntValue = 30 },
                    new ConfigChange { Name = "SuDungGia2", DataType = 3, IntValue = 30 },
                    new ConfigChange { Name = "NhapSoLuongKhiChonMatHang", DataType = 3, IntValue = 30 }
                }, "selftest");
                SystemConfig.Reload(db);

                string err;
                stBep = stationSvc.SaveStation(new KitchenStation { Name = "Bếp TA " + fx.Tag, PrinterName = "MAY-IN-BEP-TA", Copies = 1, Active = true }, out err);
                stBar = stationSvc.SaveStation(new KitchenStation { Name = "Bar TA " + fx.Tag, PrinterName = "MAY-IN-BAR-TA", Copies = 1, Active = true }, out err);
                stationSvc.SaveGroupSetting(fx.GroupFoodId, stBep, null);
                stationSvc.SaveGroupSetting(fx.GroupDrinkId, stBar, null);

                // 1. In chế biến trên TouchOrderForm dùng đường giả lập (không máy in thật): chỉ in phần chưa in
                ServiceOpResult openK = svc.OpenTable(fx.TableKitchenId, false);
                fx.CreatedBillIds.Add(openK.Bill.Id);
                svc.AddItem(openK.Bill.Id, fx.TableKitchenId, fx.ProdFoodId, 2m);
                svc.AddItem(openK.Bill.Id, fx.TableKitchenId, fx.ProdDrinkId, 1m);

                ServiceTableInfo kTbl = svc.LoadTables().Find(t => t.Id == fx.TableKitchenId);
                var rec1 = new ServicePrintOutputRecorder();
                var rec2 = new ServicePrintOutputRecorder();
                var rec3 = new ServicePrintOutputRecorder();
                var store = new MemoryKitchenPrinterStore("MAY-IN-BEP-TA", "MAY-IN-BAR-TA");

                int rowsAfter1, rowsAfter2, rowsAfter3;
                string warn2;
                using (var form = new TouchOrderForm(admin, svc, kTbl, svc.LoadBill(openK.Bill.Id)))
                {
                    form.SuppressPopup = true;
                    form.KitchenPrinterStoreForTest = store;
                    form.PrintOutputHandlerForTest = rec1;
                    ShowFormOffscreen(form, new Size(1366, 768));
                    try
                    {
                        form.KitchenButtonForTest.PerformClick();
                        rowsAfter1 = CountKitchenRows(db, openK.Bill.Id);

                        // Lần 2 không có món mới -> 0 lệnh in
                        form.PrintOutputHandlerForTest = rec2;
                        form.KitchenButtonForTest.PerformClick();
                        rowsAfter2 = CountKitchenRows(db, openK.Bill.Id);
                        warn2 = form.LastWarningForTest;

                        // Gọi thêm 1 Phở -> chỉ in đúng phần chưa in (1 phiếu Bếp)
                        svc.AddItem(openK.Bill.Id, fx.TableKitchenId, fx.ProdFoodId, 1m);
                        form.PrintOutputHandlerForTest = rec3;
                        form.KitchenButtonForTest.PerformClick();
                        rowsAfter3 = CountKitchenRows(db, openK.Bill.Id);
                    }
                    finally { form.Close(); }
                }

                Check("POS Cảm ứng §7 Chế biến in đúng trạm/máy in giả lập, chỉ in phần chưa in và ghi TINCHEBIEN",
                    rec1.PrintCalls.Count == 2 && rowsAfter1 == 2
                    && rec2.PrintCalls.Count == 0 && rowsAfter2 == 2 && warn2 == ServicePrintConstants.KitchenNoItemToPrint
                    && rec3.PrintCalls.Count == 1 && rec3.PrintCalls[0].PrinterName == "MAY-IN-BEP-TA" && rowsAfter3 == 3,
                    "p1=" + rec1.PrintCalls.Count + ", p2=" + rec2.PrintCalls.Count + ", p3=" + rec3.PrintCalls.Count + ", rows=" + rowsAfter1 + "/" + rowsAfter3);

                // 2. Nợ phần 1: Chọn mức giá cảm ứng (TouchPriceChoiceDialog) + ô ghi chú lúc nhập số lượng khi thêm món
                ServiceOpResult openMp = svc.OpenTable(fx.TableMultiPriceId, false);
                fx.CreatedBillIds.Add(openMp.Bill.Id);
                ServiceTableInfo mpTbl = svc.LoadTables().Find(t => t.Id == fx.TableMultiPriceId);

                bool priceChoiceOk = false;
                bool qtyNoteOk = false;
                using (var form = new TouchOrderForm(admin, svc, mpTbl, openMp.Bill))
                {
                    form.SuppressPopup = true;
                    ShowFormOffscreen(form, new Size(1366, 768));
                    try
                    {
                        TouchNumpadDialog.PromptWithNoteOverrideForTest = req => new TouchNumpadResult { Value = 2m, Note = "Ít đá riêng" };
                        TouchPriceChoiceDialog.PromptOverrideForTest = it => it.SellPrice2; // 42.000
                        int grpIdx = form.FindGroupIndexForTest(fx.GroupDrinkId);
                        form.GroupGridForTest.TapItemByIndexForTest(grpIdx);
                        int itemIdx = form.FindItemVisibleIndexForTest(fx.ProdDrinkId);
                        form.ItemGridForTest.TapItemByIndexForTest(itemIdx);
                        Application.DoEvents();

                        ServiceOrderHeader loaded = svc.LoadBill(openMp.Bill.Id);
                        ServiceOrderLine ln = loaded.Lines.Find(l => l.ProductId == fx.ProdDrinkId);
                        priceChoiceOk = ln != null && ln.UnitPrice == 42000m && ln.Quantity == 2m;
                        qtyNoteOk = ln != null && ln.Note == "Ít đá riêng";
                    }
                    finally
                    {
                        ResetTouchActionTestHooks();
                        form.Close();
                    }
                }

                Check("POS Cảm ứng §7 P1-nợ Hộp chọn giá cảm ứng (giá 2) và ô ghi chú khi nhập số lượng lưu đúng vào DB",
                    priceChoiceOk && qtyNoteOk,
                    "price2=" + priceChoiceOk + ", note=" + qtyNoteOk);
            }
            finally
            {
                try { stationSvc.SaveGroupSetting(fx.GroupFoodId, null, null); } catch { }
                try { stationSvc.SaveGroupSetting(fx.GroupDrinkId, null, null); } catch { }
                if (!string.IsNullOrEmpty(stBep)) try { stationSvc.DeleteStation(stBep); } catch { }
                if (!string.IsNullOrEmpty(stBar)) try { stationSvc.DeleteStation(stBar); } catch { }
                KitchenStationCache.Invalidate();
            }
        }

        private static void CleanupTouchPosActionFixture(string db, TouchPosActionFixture fx)
        {
            if (fx == null) return;
            try
            {
                foreach (string cid in fx.CreatedCancelIds)
                {
                    BookingExec(db, "DELETE FROM TDONHANGHUYCHITIET WHERE TDONHANGHUYID = @I", "@I", cid);
                    BookingExec(db, "DELETE FROM TDONHANGHUY WHERE ID = @I", "@I", cid);
                }
                foreach (string bid in fx.CreatedBillIds)
                {
                    BookingExec(db, "DELETE FROM TLUUVET WHERE SODONHANG = @I", "@I", bid);
                    BookingExec(db, "DELETE FROM TINCHEBIEN WHERE TDONHANGID = @I", "@I", bid);
                    BookingExec(db, "DELETE FROM TDONHANGCHITIET WHERE TDONHANGID = @I", "@I", bid);
                    BookingExec(db, "DELETE FROM TDONHANG WHERE ID = @I", "@I", bid);
                }
                if (fx.StockOrderId != null)
                {
                    BookingExec(db, "DELETE FROM TDONHANGCHITIET WHERE TDONHANGID = @I", "@I", fx.StockOrderId);
                    BookingExec(db, "DELETE FROM TDONHANG WHERE ID = @I", "@I", fx.StockOrderId);
                }
                if (fx.NotePresetId != null) BookingExec(db, "DELETE FROM DGHICHUPHACHE WHERE ID = @I", "@I", fx.NotePresetId);
                if (fx.ProdComboId != null) BookingExec(db, "DELETE FROM DDINHLUONG WHERE DMATHANGID = @I", "@I", fx.ProdComboId);
                foreach (string pid in new[] { fx.ProdFoodId, fx.ProdDrinkId, fx.ProdComboId, fx.ProdComboChildId })
                    if (pid != null) BookingExec(db, "DELETE FROM DMATHANG WHERE ID = @I", "@I", pid);
                foreach (string gid in new[] { fx.GroupFoodId, fx.GroupDrinkId })
                    if (gid != null) BookingExec(db, "DELETE FROM DNHOMMATHANG WHERE ID = @I", "@I", gid);
                foreach (string tid in new[] { fx.TableDesktopId, fx.TableTouchId, fx.TableCancelId, fx.TableKitchenId, fx.TableMultiPriceId })
                    if (tid != null) BookingExec(db, "DELETE FROM DBAN WHERE ID = @I", "@I", tid);
                foreach (string aid in new[] { fx.AreaId, fx.AreaMultiPriceId })
                    if (aid != null) BookingExec(db, "DELETE FROM DKHUVUC WHERE ID = @I", "@I", aid);
                if (fx.WarehouseId != null) BookingExec(db, "DELETE FROM DKHOHANG WHERE ID = @I", "@I", fx.WarehouseId);
            }
            catch { }
        }
    }
}
