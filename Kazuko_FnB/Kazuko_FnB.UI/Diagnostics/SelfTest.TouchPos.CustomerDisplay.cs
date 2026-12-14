using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Services.CustomerDisplay;
using Kazuko_FnB.Services.Remote;
using Kazuko_FnB.UI.CustomerDisplay;
using Kazuko_FnB.UI.Dialogs;
using Kazuko_FnB.UI.Touch;

namespace Kazuko_FnB.UI.Diagnostics
{
    /// <summary>
    /// Kiểm thử tự động cho chức năng Màn hình phụ và cây giá trên POS cảm ứng
    /// (docs/specs/pos-cam-ung/man-hinh-phu-cam-ung.md):
    /// không mở cổng COM thật (dùng lớp giả IPoleDisplayWriter), không mở cửa sổ màn 2 thật.
    /// </summary>
    public static partial class SelfTest
    {
        private static void TouchPosCustomerDisplayTests(string db)
        {
            var cfgRepo = new ConfigRepository(db);
            bool oldCd = SystemConfig.CoManHinhPhu;
            bool oldPole = SystemConfig.CoCayHienThiGia;
            bool oldCard = SystemConfig.CoThanhToanThe;
            bool oldTransfer = SystemConfig.CoThanhToanChuyenKhoan;
            bool oldAllowDisc = SystemConfig.ChoPhepNhapGiamGia;
            bool oldReducePw = SystemConfig.NhapMatKhauGiamDo;
            bool oldDelReason = SystemConfig.NhapLyDoKhiXoaMon;
            bool oldAskQty = SystemConfig.NhapSoLuongKhiChonMatHang;
            bool oldMultiLine = SystemConfig.NhapMotMatHangNhieuLanTrongPhieu;
            bool oldMustPrint = SystemConfig.BatBuocInKhiThanhToan;
            bool oldNegStock = (SystemConfig.GetInt("ChoPhepAmKho") != 0);

            string qrFile = VietQrAccountStore.ResolveFilePath(db);
            bool qrFileExisted = File.Exists(qrFile);
            byte[] qrFileBackup = qrFileExisted ? File.ReadAllBytes(qrFile) : null;
            CustomerDisplayState hubStateBefore = CustomerDisplayHub.Instance.GetState();

            var admin = new UserSession
            {
                UserId = "selftest-tcd-admin",
                UserName = "tcd_admin",
                DisplayName = "Thu ngân MHP",
                RoleText = "Quản trị viên",
                IsAdmin = true,
                DatabasePath = db,
                Permissions = new FunctionPermissions(true)
            };

            var fakePole = new FakePoleDisplayWriter();
            TouchCdFixture fx = SeedTouchCdFixture(db);
            try
            {
                PoleDisplayWriter.OverrideForTest = fakePole;
                CustomerDisplayScreenManager.Instance.ScreensProviderForTest = () => new[] { Screen.PrimaryScreen };
                CustomerDisplayHub.Instance.ShowIdle();
                CustomerDisplayHub.Instance.UpdateContentOptions(new CustomerDisplaySettings { ThankYouSeconds = 5 });

                cfgRepo.Save(new[]
                {
                    new ConfigChange { Name = "CoManHinhPhu", DataType = 3, IntValue = 0 },
                    new ConfigChange { Name = "CoCayHienThiGia", DataType = 3, IntValue = 30 },
                    new ConfigChange { Name = "CoThanhToanThe", DataType = 3, IntValue = 30 },
                    new ConfigChange { Name = "CoThanhToanChuyenKhoan", DataType = 3, IntValue = 30 },
                    new ConfigChange { Name = "ChoPhepNhapGiamGia", DataType = 3, IntValue = 30 },
                    new ConfigChange { Name = "NhapMatKhauGiamDo", DataType = 3, IntValue = 0 },
                    new ConfigChange { Name = "NhapLyDoKhiXoaMon", DataType = 3, IntValue = 0 },
                    new ConfigChange { Name = "NhapSoLuongKhiChonMatHang", DataType = 3, IntValue = 0 },
                    new ConfigChange { Name = "NhapMotMatHangNhieuLanTrongPhieu", DataType = 3, IntValue = 0 },
                    new ConfigChange { Name = "BatBuocInKhiThanhToan", DataType = 3, IntValue = 0 },
                    new ConfigChange { Name = "ChoPhepAmKho", DataType = 3, IntValue = 30 }
                }, "selftest");
                SystemConfig.Reload(db);
                SetWarehouseNegStock(db, fx.WarehouseId, true);

                RunTouchCdLifecycleAndNoWindowTests(db, cfgRepo, admin, fakePole);
                RunTouchCdPoleDisplayParityTests(admin, fx, fakePole);
                RunTouchCdPaymentAndVietQrTests(db, admin, fx, fakePole);
                RunTouchCdFaultToleranceTests(admin, fx, fakePole);
            }
            finally
            {
                TouchGroupDiscountDialog.PromptOverrideForTest = null;
                TouchConfirmDialog.ConfirmOverrideForTest = null;
                try { CustomerDisplayScreenManager.Instance.Stop(); } catch { }
                CustomerDisplayScreenManager.Instance.ScreensProviderForTest = null;
                PoleDisplayWriter.OverrideForTest = null;
                try
                {
                    CustomerDisplayHub.Instance.ShowIdle();
                    if (hubStateBefore != null && hubStateBefore.Content != null)
                    {
                        CustomerDisplayHub.Instance.UpdateContentOptions(new CustomerDisplaySettings
                        {
                            Greeting = hubStateBefore.Content.Greeting,
                            ThankYouMessage = hubStateBefore.Content.ThankYouMessage,
                            ThankYouSeconds = hubStateBefore.Content.ThankYouSeconds,
                            ShowStoreName = hubStateBefore.Content.ShowStoreName,
                            ShowAddress = hubStateBefore.Content.ShowAddress,
                            ShowPhone = hubStateBefore.Content.ShowPhone,
                            ShowLogo = hubStateBefore.Content.ShowLogo,
                            IdlePlaylistEnabled = hubStateBefore.Content.IdlePlaylistEnabled,
                            IdlePlaylistId = hubStateBefore.Content.IdlePlaylistId
                        });
                    }
                }
                catch { }

                try
                {
                    if (qrFileExisted && qrFileBackup != null)
                        File.WriteAllBytes(qrFile, qrFileBackup);
                    else if (!qrFileExisted && File.Exists(qrFile))
                        File.Delete(qrFile);
                }
                catch { }

                CleanupTouchCdFixture(db, fx);
                cfgRepo.Save(new[]
                {
                    new ConfigChange { Name = "CoManHinhPhu", DataType = 3, IntValue = oldCd ? 30 : 0 },
                    new ConfigChange { Name = "CoCayHienThiGia", DataType = 3, IntValue = oldPole ? 30 : 0 },
                    new ConfigChange { Name = "CoThanhToanThe", DataType = 3, IntValue = oldCard ? 30 : 0 },
                    new ConfigChange { Name = "CoThanhToanChuyenKhoan", DataType = 3, IntValue = oldTransfer ? 30 : 0 },
                    new ConfigChange { Name = "ChoPhepNhapGiamGia", DataType = 3, IntValue = oldAllowDisc ? 30 : 0 },
                    new ConfigChange { Name = "NhapMatKhauGiamDo", DataType = 3, IntValue = oldReducePw ? 30 : 0 },
                    new ConfigChange { Name = "NhapLyDoKhiXoaMon", DataType = 3, IntValue = oldDelReason ? 30 : 0 },
                    new ConfigChange { Name = "NhapSoLuongKhiChonMatHang", DataType = 3, IntValue = oldAskQty ? 30 : 0 },
                    new ConfigChange { Name = "NhapMotMatHangNhieuLanTrongPhieu", DataType = 3, IntValue = oldMultiLine ? 30 : 0 },
                    new ConfigChange { Name = "BatBuocInKhiThanhToan", DataType = 3, IntValue = oldMustPrint ? 30 : 0 },
                    new ConfigChange { Name = "ChoPhepAmKho", DataType = 3, IntValue = oldNegStock ? 30 : 0 }
                }, "selftest");
                SystemConfig.Reload(db);
            }
        }

        private static void RunTouchCdPoleDisplayParityTests(
            UserSession admin, TouchCdFixture fx, FakePoleDisplayWriter fakePole)
        {
            // Tiêu chí 5: Thêm, sửa (+, -), giảm giá nhóm, xóa món ở TouchOrderForm gửi cây giá đúng như desktop ServiceOrderView;
            // KHÔNG đẩy bill lên CustomerDisplayHub trong lúc gọi món.
            var svc = new TableService(admin);
            ServiceOpResult openDt = svc.OpenTable(fx.TableDesktopPoleId, true);
            ServiceOpResult openTc = svc.OpenTable(fx.TableTouchPoleId, true);
            if (openDt.Ok && openDt.Bill != null) fx.CreatedBillIds.Add(openDt.Bill.Id);
            if (openTc.Ok && openTc.Bill != null) fx.CreatedBillIds.Add(openTc.Bill.Id);

            CustomerDisplayHub.Instance.ShowIdle();
            fakePole.Events.Clear();

            using (var host = MakeOffscreenHost())
            {
                host.ClientSize = new Size(1360, 760);
                var view = new ServiceOrderView(admin) { Dock = DockStyle.Fill, SuppressPopup = true };
                view.TableMapForTest.StopAutoRefresh();
                host.Controls.Add(view);
                host.Show();
                Application.DoEvents();
                try
                {
                    TableTileButton tile = view.TableMapForTest.FindTileForTest(fx.TableDesktopPoleId);
                    tile.PerformClick();
                    Application.DoEvents();
                    view.MenuPickerForTest.SelectProductById(fx.ProdAId);
                    view.AddQtyBoxForTest.Value = 1m;
                    view.AddButtonForTest.PerformClick();
                    Application.DoEvents();
                    view.PlusButtonForTest.PerformClick();
                    Application.DoEvents();
                    view.MinusButtonForTest.PerformClick();
                    Application.DoEvents();
                    view.DeleteButtonForTest.PerformClick();
                    Application.DoEvents();
                }
                finally { host.Close(); }
            }
            string dtSeq = string.Join(";", fakePole.Events.ToArray());

            fakePole.Events.Clear();
            CustomerDisplayHub.Instance.ShowIdle();
            bool hubStayedIdleDuringOrder = false;
            string tcSeq = "";
            bool groupDiscountSentTotal = false;

            ServiceTableInfo tcTable = svc.LoadTables().Find(t => t.Id == fx.TableTouchPoleId);
            using (var orderForm = new TouchOrderForm(admin, svc, tcTable, openTc.Bill))
            {
                orderForm.SuppressPopup = true;
                ShowFormOffscreen(orderForm, new Size(1366, 768));
                try
                {
                    orderForm.GroupGridForTest.TapItemByIndexForTest(orderForm.FindGroupIndexForTest(fx.GroupId));
                    Application.DoEvents();
                    int prodAIdx = orderForm.FindItemVisibleIndexForTest(fx.ProdAId);
                    orderForm.ItemGridForTest.TapItemByIndexForTest(prodAIdx);
                    Application.DoEvents();

                    orderForm.LineGridForTest.TapItemByIndexForTest(0);
                    Application.DoEvents();
                    orderForm.LinePlusButtonForTest.PerformClick();
                    Application.DoEvents();
                    orderForm.LineMinusButtonForTest.PerformClick();
                    Application.DoEvents();
                    orderForm.LineDeleteButtonForTest.PerformClick();
                    Application.DoEvents();

                    tcSeq = string.Join(";", fakePole.Events.ToArray());
                    hubStayedIdleDuringOrder = CustomerDisplayHub.Instance.GetState().Mode == CustomerDisplayMode.Idle;

                    orderForm.ItemGridForTest.TapItemByIndexForTest(prodAIdx);
                    Application.DoEvents();
                    int countBeforeDisc = fakePole.Events.Count;
                    TouchGroupDiscountDialog.PromptOverrideForTest = () => new GroupDiscountInput { DrinkRate = 10m };
                    try { orderForm.DiscountButtonForTest.PerformClick(); Application.DoEvents(); }
                    finally { TouchGroupDiscountDialog.PromptOverrideForTest = null; }
                    decimal expectedAfterDisc = orderForm.CurrentBillForTest != null ? orderForm.CurrentBillForTest.TongCong : -1m;
                    groupDiscountSentTotal = fakePole.Events.Count == countBeforeDisc + 1
                        && fakePole.Events[fakePole.Events.Count - 1] == string.Format("TOTAL|{0:0.##}", expectedAfterDisc)
                        && CustomerDisplayHub.Instance.GetState().Mode == CustomerDisplayMode.Idle;
                }
                finally { orderForm.Close(); }
            }

            Check("MHP Cảm ứng (Tiêu chí 5): Thêm, sửa (+,-), giảm giá, xóa món ở màn cảm ứng gửi cây giá giống hệt desktop (lớp giả) và không đẩy bill lên hub",
                !string.IsNullOrEmpty(dtSeq) && dtSeq == tcSeq && hubStayedIdleDuringOrder && groupDiscountSentTotal,
                "same=" + (dtSeq == tcSeq) + ", idle=" + hubStayedIdleDuringOrder + ", disc=" + groupDiscountSentTotal + ", tc=" + tcSeq);
        }

        private static void RunTouchCdPaymentAndVietQrTests(
            string db, UserSession admin, TouchCdFixture fx, FakePoleDisplayWriter fakePole)
        {
            var svc = new TableService(admin);
            ServiceOpResult openPay = svc.OpenTable(fx.TableTouchPayId, true);
            if (openPay.Ok && openPay.Bill != null) fx.CreatedBillIds.Add(openPay.Bill.Id);
            svc.AddItem(openPay.Bill.Id, fx.TableTouchPayId, fx.ProdAId, 2m);
            svc.AddItem(openPay.Bill.Id, fx.TableTouchPayId, fx.ProdBId, 1m);
            ServiceOpResult discRes = svc.UpdateBillFinancials(openPay.Bill.Id, fx.TableTouchPayId, 10m, 0m, false, 0m, 0m, false, 0m);
            ServiceOrderHeader billPay = discRes.Bill;

            bool billSnapshotOk = false;
            bool polePayOk = false;
            bool cancelIdleOk = false;
            bool paidThanksOk = false;
            bool cardDisplayEventOk = false;

            CustomerDisplayHub.Instance.ShowIdle();
            fakePole.Events.Clear();

            ServiceTableInfo payTable = svc.LoadTables().Find(t => t.Id == fx.TableTouchPayId);
            using (var orderForm = new TouchOrderForm(admin, svc, payTable, billPay))
            {
                orderForm.SuppressPopup = true;
                ShowFormOffscreen(orderForm, new Size(1366, 768));
                try
                {
                    orderForm.RunPaymentDialogForTest = delegate (TouchPaymentDialog dlg)
                    {
                        ShowFormOffscreen(dlg, new Size(1366, 768));
                        try
                        {
                            CustomerDisplayState st = WaitForHubState(
                                s => s.Mode == CustomerDisplayMode.Bill && s.Bill != null, 2000);
                            CustomerDisplayBillSnapshot b = st != null ? st.Bill : null;
                            billSnapshotOk = b != null
                                && b.Lines != null && b.Lines.Count == 2
                                && b.TienHang == 130000m
                                && b.TienGiamGia == 13000m
                                && b.TileGiamGia == 10m
                                && b.TongCong == 117000m;
                            polePayOk = fakePole.Events.Exists(e => e == "PAY|117000");

                            int stateEvents = 0;
                            PaymentDisplayState lastState = null;
                            dlg.DisplayStateChanged += delegate (object s, PaymentDisplayState ev) { stateEvents++; lastState = ev; };
                            dlg.CardFieldForTest.PerformClick();
                            dlg.DenomButtonForTest(50000m).PerformClick();
                            dlg.SelectBankAccountForTest(fx.BankId);
                            cardDisplayEventOk = stateEvents > 0 && lastState != null
                                && lastState.NetDue == 117000m
                                && lastState.BankAccountId == fx.BankId
                                && lastState.TransferAmount == 0m;

                            dlg.CancelButtonForTest.PerformClick();
                            Application.DoEvents();
                        }
                        finally { if (!dlg.IsDisposed) dlg.Close(); }
                    };

                    orderForm.PayButtonForTest.PerformClick();
                    Application.DoEvents();
                    CustomerDisplayState afterCancel = CustomerDisplayHub.Instance.GetState();
                    cancelIdleOk = afterCancel.Mode == CustomerDisplayMode.Idle && afterCancel.Bill == null && !orderForm.BillPaid;

                    orderForm.RunPaymentDialogForTest = delegate (TouchPaymentDialog dlg)
                    {
                        ShowFormOffscreen(dlg, new Size(1366, 768));
                        try
                        {
                            WaitForHubState(s => s.Mode == CustomerDisplayMode.Bill && s.Bill != null, 2000);
                            dlg.CloseNoPrintButtonForTest.PerformClick();
                            Application.DoEvents();
                        }
                        finally { if (!dlg.IsDisposed) dlg.Close(); }
                    };

                    orderForm.PayButtonForTest.PerformClick();
                    Application.DoEvents();
                    CustomerDisplayState afterPaid = CustomerDisplayHub.Instance.GetState();
                    paidThanksOk = orderForm.BillPaid
                        && afterPaid.Mode == CustomerDisplayMode.ThankYou
                        && afterPaid.PaidAmount == 117000m;
                }
                finally
                {
                    orderForm.RunPaymentDialogForTest = null;
                    if (!orderForm.IsDisposed) orderForm.Close();
                }
            }

            Check("MHP Cảm ứng (Tiêu chí 1): Mở hộp thanh toán cảm ứng đẩy đúng hóa đơn (món, tiền hàng, giảm giá, tổng phải trả) và cây giá",
                billSnapshotOk && polePayOk && cardDisplayEventOk,
                "snap=" + billSnapshotOk + ", polePay=" + polePayOk + ", evt=" + cardDisplayEventOk);

            Check("MHP Cảm ứng (Tiêu chí 3): Đóng không thu hub về Chờ; thu xong hub sang Cảm ơn với đúng số tiền đã trả",
                cancelIdleOk && paidThanksOk,
                "cancelIdle=" + cancelIdleOk + ", paidThanks=" + paidThanksOk);

            // Tiêu chí 2 & 6: VietQR trên binder dùng chung (ICustomerDisplayPaymentSource) và kiểm desktop PaymentDialog không đổi hành vi
            var qrStore = new VietQrAccountStore(db);
            qrStore.Save(new[]
            {
                new VietQrAccountConfig { AccountId = fx.BankId, Bin = "970436", AccountNo = "0123456789" }
            });

            ServiceOpResult openDtPay = svc.OpenTable(fx.TableDesktopPayId, true);
            if (openDtPay.Ok && openDtPay.Bill != null) fx.CreatedBillIds.Add(openDtPay.Bill.Id);
            svc.AddItem(openDtPay.Bill.Id, fx.TableDesktopPayId, fx.ProdAId, 2m);
            ServiceOrderHeader dtBill = svc.LoadBill(openDtPay.Bill.Id);
            PaymentDialogContext dtCtx = svc.PreparePayment(dtBill.Id, fx.TableDesktopPayId);

            bool ifaceQrOn = false;
            bool ifaceQrUpdated = false;
            bool ifaceQrCleared = false;
            CustomerDisplayHub.Instance.ShowIdle();
            var fakeSrc = new FakePaymentDisplaySource(new PaymentDisplayState
            {
                NetDue = 100000m, OldDebt = 0m, TransferAmount = 0m, BankAccountId = ""
            });
            using (CustomerDisplayPaymentBinder binder = CustomerDisplayPaymentBinder.Bind(fakeSrc, dtCtx, new[] { dtBill }, svc, db))
            {
                WaitForHubState(s => s.Mode == CustomerDisplayMode.Bill && s.Bill != null, 2000);
                fakeSrc.PushState(100000m, 0m, 100000m, fx.BankId);
                CustomerDisplayState st1 = WaitForHubState(
                    s => s.Bill != null && s.Bill.VietQr != null && s.Bill.VietQr.AmountVnd == 100000L, 2000);
                ifaceQrOn = st1 != null && st1.Bill != null && st1.Bill.VietQr != null
                    && st1.Bill.VietQr.Bin == "970436" && st1.Bill.VietQr.AccountNo == "0123456789"
                    && !string.IsNullOrEmpty(st1.Bill.VietQr.Payload);

                fakeSrc.PushState(100000m, 0m, 60000m, fx.BankId);
                CustomerDisplayState st2 = WaitForHubState(
                    s => s.Bill != null && s.Bill.VietQr != null && s.Bill.VietQr.AmountVnd == 60000L, 2000);
                ifaceQrUpdated = st2 != null && st2.Bill != null && st2.Bill.VietQr != null && st2.Bill.VietQr.AmountVnd == 60000L;

                fakeSrc.PushState(100000m, 0m, 0m, fx.BankId);
                CustomerDisplayState st3 = WaitForHubState(
                    s => s.Bill != null && s.Bill.VietQr == null, 2000);
                ifaceQrCleared = st3 != null && st3.Mode == CustomerDisplayMode.Bill && st3.Bill != null && st3.Bill.VietQr == null;
            }

            bool desktopQrOk = false;
            CustomerDisplayHub.Instance.ShowIdle();
            using (var dtDlg = new PaymentDialog(svc, admin, dtCtx))
            using (CustomerDisplayPaymentBinder dtBinder = CustomerDisplayPaymentBinder.Bind(dtDlg, dtCtx, new[] { dtBill }, svc, db))
            {
                dtDlg.SuppressPopup = true;
                ShowFormOffscreen(dtDlg, dtDlg.Size);
                try
                {
                    WaitForHubState(s => s.Mode == CustomerDisplayMode.Bill && s.Bill != null, 2000);
                    dtDlg.BankComboForTest.SelectId(fx.BankId);
                    dtDlg.TransferBoxForTest.Value = 100000m;
                    Application.DoEvents();
                    CustomerDisplayState sOn = WaitForHubState(
                        s => s.Bill != null && s.Bill.VietQr != null && s.Bill.VietQr.AmountVnd == 100000L, 2000);

                    dtDlg.TransferBoxForTest.Value = 0m;
                    Application.DoEvents();
                    CustomerDisplayState sOff = WaitForHubState(
                        s => s.Bill != null && s.Bill.VietQr == null, 2000);
                    desktopQrOk = sOn != null && sOn.Bill != null && sOn.Bill.VietQr != null
                        && sOff != null && sOff.Bill != null && sOff.Bill.VietQr == null;
                }
                finally { if (!dtDlg.IsDisposed) dtDlg.Close(); }
            }
            bool desktopIdleOk = CustomerDisplayHub.Instance.GetState().Mode == CustomerDisplayMode.Idle;

            Check("MHP Cảm ứng (Tiêu chí 2 & 6): Binder dùng chung (ICustomerDisplayPaymentSource) tạo/cập nhật/xóa VietQR đúng số tiền và desktop PaymentDialog giữ nguyên hành vi",
                ifaceQrOn && ifaceQrUpdated && ifaceQrCleared && desktopQrOk && desktopIdleOk,
                "on=" + ifaceQrOn + ", upd=" + ifaceQrUpdated + ", clr=" + ifaceQrCleared + ", dtQr=" + desktopQrOk + ", dtIdle=" + desktopIdleOk);
        }
    }
}
