using System;
using System.Collections.Generic;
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
        private sealed class TouchPosActionFixture
        {
            public string Tag;
            public string StoreId;
            public string WarehouseId;
            public string UnitId;
            public string AreaId;
            public string AreaMultiPriceId;
            public string TableDesktopId;
            public string TableTouchId;
            public string TableCancelId;
            public string TableKitchenId;
            public string TableMultiPriceId;
            public string GroupFoodId;
            public string GroupDrinkId;
            public string ProdFoodId;
            public string ProdDrinkId;
            public string ProdComboId;
            public string ProdComboChildId;
            public string NotePresetId;
            public string StockOrderId;
            public readonly List<string> CreatedBillIds = new List<string>();
            public readonly List<string> CreatedCancelIds = new List<string>();
        }

        private static void TouchPosActionTests(string db)
        {
            var cfgRepo = new ConfigRepository(db);
            bool oldReducePwd = SystemConfig.NhapMatKhauGiamDo;
            string oldReducePwdVal = SystemConfig.PasswordGiamDo;
            bool oldLuuVet = SystemConfig.KichHoatLuuVetHoatDong;
            bool oldDelReason = SystemConfig.NhapLyDoKhiXoaMon;
            bool oldCancelReason = SystemConfig.NhapLyDoKhiHuyHoaDon;
            int oldCancelMinutes = SystemConfig.ThoiGianChoPhepHuyBill;
            bool oldAskQty = SystemConfig.NhapSoLuongKhiChonMatHang;
            bool oldPrice2 = SystemConfig.SuDungGia2;
            bool oldKitchen = SystemConfig.SuDungChucNangInXuongBep;
            bool oldMultiLine = SystemConfig.NhapMotMatHangNhieuLanTrongPhieu;

            var admin = new UserSession
            {
                UserId = "selftest-ta-admin",
                UserName = "ta_admin",
                DisplayName = "Quản trị cảm ứng",
                RoleText = "Quản trị viên",
                IsAdmin = true,
                DatabasePath = db,
                Permissions = new FunctionPermissions(true)
            };
            var limitedPerms = new FunctionPermissions(false);
            limitedPerms.Add(ServiceOrderConstants.FuncXemDonGia, "Xem đơn giá", RoleModes.View);
            var limited = new UserSession
            {
                UserId = "selftest-ta-staff",
                UserName = "ta_staff",
                DisplayName = "Nhân viên hạn quyền",
                RoleText = "Phục vụ",
                IsAdmin = false,
                DatabasePath = db,
                Permissions = limitedPerms
            };

            TouchPosActionFixture fx = SeedTouchPosActionFixture(db);
            try
            {
                cfgRepo.Save(new[]
                {
                    new ConfigChange { Name = "NhapMatKhauGiamDo", DataType = 3, IntValue = 0 },
                    new ConfigChange { Name = "KichHoatLuuVetHoatDong", DataType = 3, IntValue = 30 },
                    new ConfigChange { Name = "NhapLyDoKhiXoaMon", DataType = 3, IntValue = 0 },
                    new ConfigChange { Name = "NhapLyDoKhiHuyHoaDon", DataType = 3, IntValue = 0 },
                    new ConfigChange { Name = "ThoiGianChoPhepHuyBill", DataType = 3, IntValue = 120 },
                    new ConfigChange { Name = "NhapSoLuongKhiChonMatHang", DataType = 3, IntValue = 0 },
                    new ConfigChange { Name = "SuDungGia2", DataType = 3, IntValue = 30 },
                    new ConfigChange { Name = "NhapMotMatHangNhieuLanTrongPhieu", DataType = 3, IntValue = 0 }
                }, "selftest");
                SystemConfig.Reload(db);

                TouchPosActionsScreenAndDialogUiTests(db, admin, fx);
                TouchPosActionsParityTests(db, cfgRepo, admin, fx);
                TouchPosActionsPermAndCancelTests(db, cfgRepo, admin, limited, fx);
                TouchPosActionsKitchenAndDebtTests(db, cfgRepo, admin, fx);
            }
            finally
            {
                ResetTouchActionTestHooks();
                CleanupTouchPosActionFixture(db, fx);
                cfgRepo.Save(new[]
                {
                    new ConfigChange { Name = "NhapMatKhauGiamDo", DataType = 3, IntValue = oldReducePwd ? 30 : 0 },
                    new ConfigChange { Name = "PasswordGiamDo", DataType = 1, TextValue = oldReducePwdVal ?? "" },
                    new ConfigChange { Name = "KichHoatLuuVetHoatDong", DataType = 3, IntValue = oldLuuVet ? 30 : 0 },
                    new ConfigChange { Name = "NhapLyDoKhiXoaMon", DataType = 3, IntValue = oldDelReason ? 30 : 0 },
                    new ConfigChange { Name = "NhapLyDoKhiHuyHoaDon", DataType = 3, IntValue = oldCancelReason ? 30 : 0 },
                    new ConfigChange { Name = "ThoiGianChoPhepHuyBill", DataType = 3, IntValue = oldCancelMinutes },
                    new ConfigChange { Name = "NhapSoLuongKhiChonMatHang", DataType = 3, IntValue = oldAskQty ? 30 : 0 },
                    new ConfigChange { Name = "SuDungGia2", DataType = 3, IntValue = oldPrice2 ? 30 : 0 },
                    new ConfigChange { Name = "SuDungChucNangInXuongBep", DataType = 3, IntValue = oldKitchen ? 30 : 0 },
                    new ConfigChange { Name = "NhapMotMatHangNhieuLanTrongPhieu", DataType = 3, IntValue = oldMultiLine ? 30 : 0 }
                }, "selftest");
                SystemConfig.Reload(db);
            }
        }

        private static void ResetTouchActionTestHooks()
        {
            TouchNumpadDialog.PromptOverrideForTest = null;
            TouchNumpadDialog.PromptWithNoteOverrideForTest = null;
            TouchOpenItemDialog.PromptOverrideForTest = null;
            TouchPriceChoiceDialog.PromptOverrideForTest = null;
            TouchLineEditDialog.PromptOverrideForTest = null;
            TouchLineNoteDialog.PromptOverrideForTest = null;
            TouchLineDiscountDialog.PromptOverrideForTest = null;
            TouchSearchItemDialog.PromptOverrideForTest = null;
            TouchGroupDiscountDialog.PromptOverrideForTest = null;
            TouchReducePasswordDialog.PromptOverrideForTest = null;
            TouchReLoginDialog.PromptOverrideForTest = null;
            TouchTextPromptDialog.PromptOverrideForTest = null;
            TouchConfirmDialog.ConfirmOverrideForTest = null;
        }

        private static TouchPosActionFixture SeedTouchPosActionFixture(string db)
        {
            var fx = new TouchPosActionFixture { Tag = DbHelper.NewId().Substring(0, 6) };
            DateTime now = new InvoiceNumberRepository(db).GetServerTimestamp();
            DbHelper.InTransaction(db, (conn, tx) =>
            {
                fx.StoreId = DbHelper.Str(DbHelper.Scalar(conn, tx, "SELECT FIRST 1 ID FROM DCUAHANG WHERE STATUS = 30 ORDER BY NAME"));
                fx.UnitId = DbHelper.Str(DbHelper.Scalar(conn, tx, "SELECT FIRST 1 ID FROM DDONVITINH WHERE STATUS = 30 ORDER BY NAME"));

                fx.WarehouseId = DbHelper.NewId();
                DbHelper.Exec(conn, tx,
                    "INSERT INTO DKHOHANG (ID, NAME, STATUS, DCUAHANGID, USERCREATEDID, TIMECREATED) VALUES (@I, @N, 30, @S, 'selftest', @T)",
                    "@I", fx.WarehouseId, "@N", "KHO TA " + fx.Tag, "@S", fx.StoreId, "@T", now);

                fx.AreaId = DbHelper.NewId();
                fx.AreaMultiPriceId = DbHelper.NewId();
                DbHelper.Exec(conn, tx,
                    "INSERT INTO DKHUVUC (ID, NAME, DKHOHANGID, DGIAMATHANGID, CACHTINHGIO, TABHIENTHI, STATUS, PARENTID, PARENTDIR, SORTORDER, USERCREATEDID, TIMECREATED) " +
                    "VALUES (@I, @N, @W, '1', 1, 0, 30, '', '', 'ZZTA1', 'selftest', @T)",
                    "@I", fx.AreaId, "@N", "KV TA 1 " + fx.Tag, "@W", fx.WarehouseId, "@T", now);
                DbHelper.Exec(conn, tx,
                    "INSERT INTO DKHUVUC (ID, NAME, DKHOHANGID, DGIAMATHANGID, CACHTINHGIO, TABHIENTHI, STATUS, PARENTID, PARENTDIR, SORTORDER, USERCREATEDID, TIMECREATED) " +
                    "VALUES (@I, @N, @W, '0', 1, 0, 30, '', '', 'ZZTA2', 'selftest', @T)",
                    "@I", fx.AreaMultiPriceId, "@N", "KV TA Gia " + fx.Tag, "@W", fx.WarehouseId, "@T", now);

                fx.TableDesktopId = InsertTestTable(conn, tx, "TA-DT-" + fx.Tag, fx.AreaId, 0, now);
                fx.TableTouchId = InsertTestTable(conn, tx, "TA-TC-" + fx.Tag, fx.AreaId, 0, now);
                fx.TableCancelId = InsertTestTable(conn, tx, "TA-HUY-" + fx.Tag, fx.AreaId, 0, now);
                fx.TableKitchenId = InsertTestTable(conn, tx, "TA-BEP-" + fx.Tag, fx.AreaId, 0, now);
                fx.TableMultiPriceId = InsertTestTable(conn, tx, "TA-GIA-" + fx.Tag, fx.AreaMultiPriceId, 0, now);

                fx.GroupFoodId = DbHelper.NewId();
                fx.GroupDrinkId = DbHelper.NewId();
                DbHelper.Exec(conn, tx,
                    "INSERT INTO DNHOMMATHANG (ID, NAME, CODE, DLOAIDOID, PARENTID, PARENTDIR, SORTORDER, STATUS, USERCREATEDID, TIMECREATED) " +
                    "VALUES (@I, @N, '', '0', '', '', 'ZZTA1', 30, 'selftest', @T)",
                    "@I", fx.GroupFoodId, "@N", "Nhom TA An " + fx.Tag, "@T", now);
                DbHelper.Exec(conn, tx,
                    "INSERT INTO DNHOMMATHANG (ID, NAME, CODE, DLOAIDOID, PARENTID, PARENTDIR, SORTORDER, STATUS, USERCREATEDID, TIMECREATED) " +
                    "VALUES (@I, @N, '', '1', '', '', 'ZZTA2', 30, 'selftest', @T)",
                    "@I", fx.GroupDrinkId, "@N", "Nhom TA Uong " + fx.Tag, "@T", now);

                fx.ProdFoodId = InsertTouchProduct(conn, tx, "Phở Bò Đặc Biệt " + fx.Tag, fx.GroupFoodId, fx.UnitId, "0", 50000m, 60000m, 0, 0, null, now);
                fx.ProdDrinkId = InsertTouchProduct(conn, tx, "Trà Đào Cam Sả " + fx.Tag, fx.GroupDrinkId, fx.UnitId, "0", 30000m, 42000m, 0, 0, null, now);
                fx.ProdComboChildId = InsertTouchProduct(conn, tx, "Topping Trân Châu " + fx.Tag, fx.GroupDrinkId, fx.UnitId, "0", 10000m, 10000m, 0, 0, null, now);
                fx.ProdComboId = InsertTouchProduct(conn, tx, "Combo Trà Bánh " + fx.Tag, fx.GroupDrinkId, fx.UnitId, ProductRules.TypeCombo, 75000m, 75000m, 0, 0, null, now);
                DbHelper.Exec(conn, tx,
                    "INSERT INTO DDINHLUONG (ID, STATUS, USERCREATEDID, TIMECREATED, DMATHANGID, SOLUONG, DVATTUID) VALUES (@I, 30, 'selftest', @T, @P, 1, @M)",
                    "@I", DbHelper.NewId(), "@T", now, "@P", fx.ProdComboId, "@M", fx.ProdComboChildId);

                fx.NotePresetId = DbHelper.NewId();
                DbHelper.Exec(conn, tx,
                    "INSERT INTO DGHICHUPHACHE (ID, NAME, STATUS, SORTORDER, USERCREATEDID) VALUES (@I, @N, 30, 'ZZTA', 'selftest_ta')",
                    "@I", fx.NotePresetId, "@N", "Ít đường nhiều đá " + fx.Tag);

                fx.StockOrderId = DbHelper.NewId();
                DbHelper.Exec(conn, tx,
                    "INSERT INTO TDONHANG (ID, NAME, LOAI, STATUS, DATHANHTOAN, NGAY, DKHONHAPID, DCUAHANGID, USERCREATEDID, TIMECREATED) " +
                    "VALUES (@I, @N, 97, 30, 0, @D, @W, @S, 'selftest', @T)",
                    "@I", fx.StockOrderId, "@N", "TONDAU-TA-" + fx.Tag, "@D", now.Date, "@W", fx.WarehouseId, "@S", fx.StoreId, "@T", now);
                InsertOpeningStockLine(conn, tx, fx.StockOrderId, fx.ProdFoodId, fx.UnitId, fx.WarehouseId, 200m, now);
                InsertOpeningStockLine(conn, tx, fx.StockOrderId, fx.ProdDrinkId, fx.UnitId, fx.WarehouseId, 200m, now);
                InsertOpeningStockLine(conn, tx, fx.StockOrderId, fx.ProdComboChildId, fx.UnitId, fx.WarehouseId, 200m, now);
            });
            return fx;
        }

        private static void TouchPosActionsParityTests(string db, ConfigRepository cfgRepo, UserSession admin, TouchPosActionFixture fx)
        {
            var svc = new TableService(admin);
            ServiceOpResult openDesktop = svc.OpenTable(fx.TableDesktopId, false);
            ServiceOpResult openTouch = svc.OpenTable(fx.TableTouchId, false);
            fx.CreatedBillIds.Add(openDesktop.Bill.Id);
            fx.CreatedBillIds.Add(openTouch.Bill.Id);

            // Bước 1: Thêm cùng 2 món (Phở + Trà) trên cả 2 bill
            svc.AddItem(openDesktop.Bill.Id, fx.TableDesktopId, fx.ProdFoodId, 1m);
            svc.AddItem(openDesktop.Bill.Id, fx.TableDesktopId, fx.ProdDrinkId, 2m);
            svc.AddItem(openTouch.Bill.Id, fx.TableTouchId, fx.ProdFoodId, 1m);
            svc.AddItem(openTouch.Bill.Id, fx.TableTouchId, fx.ProdDrinkId, 2m);

            // Đường desktop qua đúng hàm TableService mà ServiceOrderView gọi
            ServiceOrderHeader dtBill = svc.LoadBill(openDesktop.Bill.Id);
            ServiceOrderLine dtFood = dtBill.Lines.Find(l => l.ProductId == fx.ProdFoodId);
            ServiceOrderLine dtDrink = dtBill.Lines.Find(l => l.ProductId == fx.ProdDrinkId);
            svc.IncreaseLineQty(dtBill.Id, fx.TableDesktopId, dtFood.Id, 1m); // 1 -> 2
            svc.ReduceLineQty(dtBill.Id, fx.TableDesktopId, dtFood.Id, 1m, true); // 2 -> 1
            svc.ReduceLineQty(dtBill.Id, fx.TableDesktopId, dtFood.Id, 1m, true); // dừng ở 1
            svc.SetLineQty(dtBill.Id, fx.TableDesktopId, dtFood.Id, 3m); // đặt SL = 3
            svc.ChangeLinePrice(dtBill.Id, fx.TableDesktopId, dtFood.Id, 55000m); // đổi giá = 55.000
            svc.ChangeLineNote(dtBill.Id, fx.TableDesktopId, dtFood.Id, "Không hành");
            svc.ChangeLineDiscount(dtBill.Id, fx.TableDesktopId, dtFood.Id, 10m, 0m, false);
            svc.ApplyGroupDiscount(dtBill.Id, fx.TableDesktopId, new GroupDiscountInput { FoodRate = 10m, DrinkRate = 20m, ServiceRate = 0m, OtherRate = 0m });
            svc.DeleteLine(dtBill.Id, fx.TableDesktopId, dtDrink.Id, "");
            ServiceOrderHeader dtFinal = svc.LoadBill(dtBill.Id);

            // Đường cảm ứng: bấm qua đúng nút trên TouchOrderForm
            ServiceTableInfo touchTable = svc.LoadTables().Find(t => t.Id == fx.TableTouchId);
            ServiceOrderHeader touchBillInit = svc.LoadBill(openTouch.Bill.Id);
            bool minusStoppedAtOne = false;
            bool lowerQtyPwdBlocked = false;
            bool lowerQtyPwdOk = false;

            using (var form = new TouchOrderForm(admin, svc, touchTable, touchBillInit))
            {
                form.SuppressPopup = true;
                ShowFormOffscreen(form, new Size(1366, 768));
                try
                {
                    // Chọn dòng Phở theo ProductId (không giả định thứ tự TIMECREATED) -> bấm +, -, - (kiểm dừng ở 1)
                    int foodIdx = form.CurrentBillForTest.Lines.FindIndex(l => l.ProductId == fx.ProdFoodId);
                    form.LineGridForTest.TapItemByIndexForTest(foodIdx);
                    Application.DoEvents();
                    form.LinePlusButtonForTest.PerformClick(); // 1 -> 2
                    form.LineMinusButtonForTest.PerformClick(); // 2 -> 1
                    form.LineMinusButtonForTest.PerformClick(); // 1 -> vẫn 1
                    Application.DoEvents();
                    ServiceOrderLine foodAfterMinus = form.CurrentBillForTest.Lines.Find(l => l.ProductId == fx.ProdFoodId);
                    minusStoppedAtOne = foodAfterMinus != null && foodAfterMinus.Quantity == 1m;

                    // Đặt số lượng = 4 rồi thử đặt thấp hơn = 3 khi bật NhapMatKhauGiamDo
                    TouchLineEditDialog.PromptOverrideForTest = l => new TouchLineEditChoice { Action = TouchLineEditAction.SetQuantity };
                    TouchNumpadDialog.PromptOverrideForTest = req => 4m;
                    form.LineMoreButtonForTest.PerformClick();
                    Application.DoEvents();

                    cfgRepo.Save(new[]
                    {
                        new ConfigChange { Name = "NhapMatKhauGiamDo", DataType = 3, IntValue = 30 },
                        new ConfigChange { Name = "PasswordGiamDo", DataType = 1, TextValue = "2468" }
                    }, "selftest");
                    SystemConfig.Reload(db);

                    TouchNumpadDialog.PromptOverrideForTest = req => 3m;
                    TouchReducePasswordDialog.PromptOverrideForTest = () => "0000";
                    form.LineMoreButtonForTest.PerformClick();
                    Application.DoEvents();
                    lowerQtyPwdBlocked = form.CurrentBillForTest.Lines.Find(l => l.ProductId == fx.ProdFoodId).Quantity == 4m
                        && form.LastWarningForTest == ServiceOrderConstants.WrongReducePassword;

                    TouchReducePasswordDialog.PromptOverrideForTest = () => "2468";
                    form.LineMoreButtonForTest.PerformClick();
                    Application.DoEvents();
                    lowerQtyPwdOk = form.CurrentBillForTest.Lines.Find(l => l.ProductId == fx.ProdFoodId).Quantity == 3m;

                    cfgRepo.Save(new[] { new ConfigChange { Name = "NhapMatKhauGiamDo", DataType = 3, IntValue = 0 } }, "selftest");
                    SystemConfig.Reload(db);
                    TouchReducePasswordDialog.PromptOverrideForTest = null;

                    // Đổi giá = 55.000
                    TouchLineEditDialog.PromptOverrideForTest = l => new TouchLineEditChoice { Action = TouchLineEditAction.ChangePrice };
                    TouchNumpadDialog.PromptOverrideForTest = req => 55000m;
                    form.LineMoreButtonForTest.PerformClick();

                    // Sửa ghi chú = "Không hành"
                    TouchLineEditDialog.PromptOverrideForTest = l => new TouchLineEditChoice { Action = TouchLineEditAction.ChangeNote };
                    TouchLineNoteDialog.PromptOverrideForTest = (n, init) => "Không hành";
                    form.LineMoreButtonForTest.PerformClick();

                    // Giảm giá dòng = 10%
                    TouchLineEditDialog.PromptOverrideForTest = l => new TouchLineEditChoice { Action = TouchLineEditAction.ChangeDiscount };
                    TouchLineDiscountDialog.PromptOverrideForTest = l => 10m;
                    form.LineMoreButtonForTest.PerformClick();

                    // G7 Giảm giá nhóm (Đồ ăn 10%, Đồ uống 20%)
                    TouchGroupDiscountDialog.PromptOverrideForTest = () => new GroupDiscountInput { FoodRate = 10m, DrinkRate = 20m, ServiceRate = 0m, OtherRate = 0m };
                    form.DiscountButtonForTest.PerformClick();

                    // Xóa dòng Trà Đào theo ProductId
                    int drinkIdx = form.CurrentBillForTest.Lines.FindIndex(l => l.ProductId == fx.ProdDrinkId);
                    form.LineGridForTest.TapItemByIndexForTest(drinkIdx);
                    TouchConfirmDialog.ConfirmOverrideForTest = (t, m) => true;
                    form.LineDeleteButtonForTest.PerformClick();
                    Application.DoEvents();
                }
                finally
                {
                    ResetTouchActionTestHooks();
                    form.Close();
                }
            }

            ServiceOrderHeader tcFinal = svc.LoadBill(openTouch.Bill.Id);
            bool parityOk = dtFinal != null && tcFinal != null
                && dtFinal.Lines.Count == 1 && tcFinal.Lines.Count == 1
                && tcFinal.Lines[0].Quantity == dtFinal.Lines[0].Quantity && tcFinal.Lines[0].Quantity == 3m
                && tcFinal.Lines[0].UnitPrice == dtFinal.Lines[0].UnitPrice && tcFinal.Lines[0].UnitPrice == 55000m
                && tcFinal.Lines[0].Note == dtFinal.Lines[0].Note && tcFinal.Lines[0].Note == "Không hành"
                && tcFinal.Lines[0].DiscountRate == dtFinal.Lines[0].DiscountRate && tcFinal.Lines[0].DiscountRate == 10m
                && tcFinal.Lines[0].Amount == dtFinal.Lines[0].Amount
                && tcFinal.TienHang == dtFinal.TienHang
                && tcFinal.TienGiamGia == dtFinal.TienGiamGia
                && tcFinal.TongCong == dtFinal.TongCong;

            Check("POS Cảm ứng §7 P2 Thao tác +, -, đặt SL (có MK giảm đồ), đổi giá, ghi chú, giảm giá dòng, giảm giá nhóm, xóa cho ra dữ liệu CSDL giống hệt desktop",
                parityOk && minusStoppedAtOne && lowerQtyPwdBlocked && lowerQtyPwdOk,
                "parity=" + parityOk + ", min1=" + minusStoppedAtOne + ", pwdBlk=" + lowerQtyPwdBlocked + ", pwdOk=" + lowerQtyPwdOk);
        }

        private static void TouchPosActionsPermAndCancelTests(
            string db, ConfigRepository cfgRepo, UserSession admin, UserSession limited, TouchPosActionFixture fx)
        {
            var adminSvc = new TableService(admin);
            ServiceOpResult opened = adminSvc.OpenTable(fx.TableCancelId, false);
            fx.CreatedBillIds.Add(opened.Bill.Id);
            adminSvc.AddItem(opened.Bill.Id, fx.TableCancelId, fx.ProdFoodId, 2m);
            adminSvc.UnlockTable(fx.TableCancelId);

            // 1. Thiếu quyền bị chặn trên -, Xóa, Đổi giá, Giảm giá dòng, Giảm giá nhóm, Hủy bill; ReLogin thành công thì qua
            var limSvc = new TableService(limited);
            ServiceTableInfo tbl = limSvc.LoadTables().Find(t => t.Id == fx.TableCancelId);
            ServiceOrderHeader billInit = limSvc.LoadBill(opened.Bill.Id);
            string snapBefore = BuildBillDigest(billInit);

            bool blockedAll = false;
            bool reLoginOk = false;
            bool cancelMidUnchanged = false;
            using (var form = new TouchOrderForm(limited, limSvc, tbl, billInit))
            {
                form.SuppressPopup = true;
                ShowFormOffscreen(form, new Size(1366, 768));
                try
                {
                    form.LineGridForTest.TapItemByIndexForTest(0);
                    form.LineMinusButtonForTest.PerformClick();
                    bool blkMinus = form.LastWarningForTest == ServiceOrderConstants.NoPermission;

                    TouchLineEditDialog.PromptOverrideForTest = l => new TouchLineEditChoice { Action = TouchLineEditAction.ChangePrice };
                    TouchNumpadDialog.PromptOverrideForTest = req => 99000m;
                    form.LineMoreButtonForTest.PerformClick();
                    bool blkPrice = form.LastWarningForTest == ServiceOrderConstants.NoPermission;

                    TouchLineEditDialog.PromptOverrideForTest = l => new TouchLineEditChoice { Action = TouchLineEditAction.ChangeDiscount };
                    TouchLineDiscountDialog.PromptOverrideForTest = l => 50m;
                    form.LineMoreButtonForTest.PerformClick();
                    bool blkDisc = form.LastWarningForTest == ServiceOrderConstants.NoPermission;

                    TouchGroupDiscountDialog.PromptOverrideForTest = () => new GroupDiscountInput { FoodRate = 50m };
                    form.DiscountButtonForTest.PerformClick();
                    bool blkGrp = form.LastWarningForTest == ServiceOrderConstants.NoPermission;

                    form.CancelBillButtonForTest.PerformClick();
                    bool blkCancel = form.LastWarningForTest == ServiceOrderConstants.NoPermission && !form.BillCancelled;

                    string snapAfterBlk = BuildBillDigest(adminSvc.LoadBill(opened.Bill.Id));
                    blockedAll = blkMinus && blkPrice && blkDisc && blkGrp && blkCancel && snapBefore == snapAfterBlk;

                    // ReLogin bằng tài khoản admin -> đổi giá thành công
                    form.ReLoginOverrideForTest = (fn, title) => admin;
                    form.LineGridForTest.TapItemByIndexForTest(0);
                    TouchLineEditDialog.PromptOverrideForTest = l => new TouchLineEditChoice { Action = TouchLineEditAction.ChangePrice };
                    TouchNumpadDialog.PromptOverrideForTest = req => 52000m;
                    form.LineMoreButtonForTest.PerformClick();
                    ServiceOrderHeader afterReLogin = adminSvc.LoadBill(opened.Bill.Id);
                    reLoginOk = afterReLogin.Lines[0].UnitPrice == 52000m;

                    // Hủy hộp giữa chừng (G4, Đổi giá, Ghi chú, Giảm giá dòng, G7, Xóa, Hủy bill) không đổi gì
                    string snapMid = BuildBillDigest(afterReLogin);
                    form.ReLoginOverrideForTest = (fn, title) => admin;
                    TouchLineEditDialog.PromptOverrideForTest = l => null;
                    form.LineMoreButtonForTest.PerformClick();
                    TouchLineEditDialog.PromptOverrideForTest = l => new TouchLineEditChoice { Action = TouchLineEditAction.ChangePrice };
                    TouchNumpadDialog.PromptOverrideForTest = req => null;
                    form.LineMoreButtonForTest.PerformClick();
                    TouchLineEditDialog.PromptOverrideForTest = l => new TouchLineEditChoice { Action = TouchLineEditAction.ChangeNote };
                    TouchLineNoteDialog.PromptOverrideForTest = (n, i) => null;
                    form.LineMoreButtonForTest.PerformClick();
                    TouchLineEditDialog.PromptOverrideForTest = l => new TouchLineEditChoice { Action = TouchLineEditAction.ChangeDiscount };
                    TouchLineDiscountDialog.PromptOverrideForTest = l => null;
                    form.LineMoreButtonForTest.PerformClick();
                    TouchGroupDiscountDialog.PromptOverrideForTest = () => null;
                    form.DiscountButtonForTest.PerformClick();
                    TouchConfirmDialog.ConfirmOverrideForTest = (t, m) => false;
                    form.LineGridForTest.TapItemByIndexForTest(0);
                    form.LineDeleteButtonForTest.PerformClick();
                    form.CancelBillButtonForTest.PerformClick();
                    cancelMidUnchanged = snapMid == BuildBillDigest(adminSvc.LoadBill(opened.Bill.Id)) && !form.BillCancelled;
                }
                finally
                {
                    ResetTouchActionTestHooks();
                    form.Close();
                }
            }

            Check("POS Cảm ứng §7 P2 Thiếu quyền bị chặn, ReLogin xác thực được và hủy hộp giữa chừng không đổi dữ liệu DB",
                blockedAll && reLoginOk && cancelMidUnchanged,
                "blk=" + blockedAll + ", relogin=" + reLoginOk + ", cancelMid=" + cancelMidUnchanged);

            // 2. Hủy hóa đơn: chặn sớm quá hạn -> sau đó hủy thật với lý do, ghi TDONHANGHUY, xóa TDONHANG, nhả khóa và đóng form
            cfgRepo.Save(new[]
            {
                new ConfigChange { Name = "NhapLyDoKhiHuyHoaDon", DataType = 3, IntValue = 30 },
                new ConfigChange { Name = "ThoiGianChoPhepHuyBill", DataType = 3, IntValue = 0 }
            }, "selftest");
            SystemConfig.Reload(db);

            // Lùi BATDAU 10 phút để kiểm chặn sớm quá hạn trước khi hỏi lý do
            DateTime serverNow = new InvoiceNumberRepository(db).GetServerTimestamp();
            BookingExec(db, "UPDATE TDONHANG SET BATDAU = @B WHERE ID = @I", "@B", serverNow.AddMinutes(-10), "@I", opened.Bill.Id);
            ServiceTableInfo cancelTbl = adminSvc.LoadTables().Find(t => t.Id == fx.TableCancelId);
            ServiceOrderHeader expiredBill = adminSvc.LoadBill(opened.Bill.Id);
            bool earlyBlocked = false;
            bool cancelOk = false;
            bool closedOnCancel = false;

            using (var form = new TouchOrderForm(admin, adminSvc, cancelTbl, expiredBill))
            {
                form.SuppressPopup = true;
                ShowFormOffscreen(form, new Size(1366, 768));
                try
                {
                    bool askedReason = false;
                    TouchTextPromptDialog.PromptOverrideForTest = (t, p) => { askedReason = true; return "Khách đổi ý"; };
                    form.CancelBillButtonForTest.PerformClick();
                    earlyBlocked = !askedReason && !form.BillCancelled
                        && form.LastWarningForTest == ServiceTransferConstants.CancelBlockedExpired(0);

                    cfgRepo.Save(new[] { new ConfigChange { Name = "ThoiGianChoPhepHuyBill", DataType = 3, IntValue = 120 } }, "selftest");
                    SystemConfig.Reload(db);

                    form.CancelBillButtonForTest.PerformClick();
                    Application.DoEvents();
                    cancelOk = form.BillCancelled && form.LastTransferResultForTest != null && form.LastTransferResultForTest.Ok;
                    if (cancelOk && !string.IsNullOrEmpty(form.LastTransferResultForTest.CancelledBillHuyId))
                        fx.CreatedCancelIds.Add(form.LastTransferResultForTest.CancelledBillHuyId);
                    closedOnCancel = form.IsDisposed || !form.Visible;
                }
                finally
                {
                    ResetTouchActionTestHooks();
                    if (!form.IsDisposed) form.Close();
                }
            }

            ServiceOrderHeader billGone = adminSvc.LoadBill(opened.Bill.Id);
            bool otherCanSelect = limSvc.SelectTable(fx.TableCancelId).Ok;
            limSvc.UnlockTable(fx.TableCancelId);

            Check("POS Cảm ứng §7 P2 Hủy hóa đơn chặn sớm quá hạn, ghi TDONHANGHUY, xóa bill, nhả khóa và đóng màn về sơ đồ bàn",
                earlyBlocked && cancelOk && closedOnCancel && billGone == null && otherCanSelect,
                "early=" + earlyBlocked + ", ok=" + cancelOk + ", closed=" + closedOnCancel + ", gone=" + (billGone == null) + ", unlock=" + otherCanSelect);
        }

        private static string BuildBillDigest(ServiceOrderHeader b)
        {
            if (b == null) return "null";
            var parts = new List<string> { b.TienHang.ToString(), b.TienGiamGia.ToString(), b.TongCong.ToString(), b.Lines.Count.ToString() };
            for (int i = 0; i < b.Lines.Count; i++)
            {
                ServiceOrderLine l = b.Lines[i];
                parts.Add(l.ProductId + ":" + l.Quantity + ":" + l.UnitPrice + ":" + l.DiscountRate + ":" + l.Amount + ":" + (l.Note ?? ""));
            }
            return string.Join("|", parts.ToArray());
        }
    }
}
