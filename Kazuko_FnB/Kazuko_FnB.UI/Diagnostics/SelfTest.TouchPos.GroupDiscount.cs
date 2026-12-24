using System;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Services.CustomerDisplay;
using Kazuko_FnB.UI.Dialogs;
using Kazuko_FnB.UI.Touch;

namespace Kazuko_FnB.UI.Diagnostics
{
    /// <summary>
    /// Selftest chức năng "giam-gia-nhom-khach" (docs/specs/pos-cam-ung/giam-gia-nhom-khach.md):
    /// tiêu chí 1..6 (tỉ lệ theo loại đồ + tổng/tiền hàng không dự phòng, bỏ khách & khách không nhóm,
    /// thay giảm tổng theo tiền, so lớn hơn với khuyến mại tự động & hạ nhóm không giữ KM cũ,
    /// đổi số khách/ghi chú không đổi giảm giá, vẽ lại UI desktop/cảm ứng + cây giá + thanh toán trừ điểm khớp DB).
    /// Dữ liệu mẫu và dọn dẹp nằm ở SelfTest.TouchPos.GroupDiscount.Fixture.cs.
    /// </summary>
    public static partial class SelfTest
    {
        private static void TouchPosGroupDiscountTests(string db)
        {
            var cfgRepo = new ConfigRepository(db);
            bool oldGopChung = SystemConfig.GopChungGiamGiaTienGioVaTienHang;
            bool oldAllowDisc = SystemConfig.ChoPhepNhapGiamGia;
            bool oldReducePw = SystemConfig.NhapMatKhauGiamDo;
            bool oldUsePts = SystemConfig.SuDungDiemTichLuyDeThanhToan;
            decimal oldPtRate = SystemConfig.QuyDoi1DiemSangTien;
            int oldPtMode = SystemConfig.CachTinhDiem;
            int oldRevPerPt = SystemConfig.DoanhSoTuongUngVoi1Diem;
            bool oldMustPrint = SystemConfig.BatBuocInKhiThanhToan;
            bool oldNegStock = (SystemConfig.GetInt("ChoPhepAmKho") != 0);
            bool oldMultiLine = SystemConfig.NhapMotMatHangNhieuLanTrongPhieu;
            bool oldPole = SystemConfig.CoCayHienThiGia;
            bool oldCd = SystemConfig.CoManHinhPhu;
            bool oldEmpReq = SystemConfig.BatBuocNhapNhanVienBanHang;
            bool oldOrderCtrl = SystemConfig.BatChucNangKiemSoatOrder;
            bool oldAutoUpgrade = SystemConfig.TuDongNangCapThanhVienKhiDatHanMuc;
            bool oldUsd = SystemConfig.GiaBanLeUsd;
            bool oldFee = SystemConfig.CoPhiDichVu;
            bool oldTax = SystemConfig.CoThueSuat;
            decimal oldDefDisc = SystemConfig.MacDinhGiamGia;
            bool oldDefaultItems = SystemConfig.SuDungMatHangMacDinh;

            string tag = DbHelper.NewId().Substring(0, 6);
            TouchGroupDiscountFixture fx = SeedTouchGroupDiscountFixture(db, tag);
            UserSession admin = MakeStatsSession(db, fx.UserId, "gd_admin", "Quản trị GG", true, new FunctionPermissions(true));
            var noDiscPerms = new FunctionPermissions(false);
            noDiscPerms.Add(ServiceOrderConstants.FuncXemDonGia, "Xem đơn giá", RoleModes.View);
            UserSession noDiscUser = MakeStatsSession(db, fx.UserId, "gd_nodisc", "Thu ngân không quyền giảm", false, noDiscPerms);

            var fakePole = new FakePoleDisplayWriter();
            try
            {
                PoleDisplayWriter.OverrideForTest = fakePole;
                SetWarehouseNegStock(db, fx.WarehouseId, true);
                SetGdConfigInt(db, cfgRepo, fx, "NhapMotMatHangNhieuLanTrongPhieu", 0);
                SetGdConfigInt(db, cfgRepo, fx, "BatBuocInKhiThanhToan", 0);
                SetGdConfigInt(db, cfgRepo, fx, "BatBuocNhapNhanVienBanHang", 0);
                SetGdConfigInt(db, cfgRepo, fx, "BatChucNangKiemSoatOrder", 0);
                SetGdConfigInt(db, cfgRepo, fx, "TuDongNangCapThanhVienKhiDatHanMuc", 0);
                SetGdConfigInt(db, cfgRepo, fx, "GiaBanLeUsd", 0);
                SetGdConfigInt(db, cfgRepo, fx, "CoPhiDichVu", 0);
                SetGdConfigInt(db, cfgRepo, fx, "CoThueSuat", 0);
                SetGdConfigDec(db, cfgRepo, fx, "MacDinhGiamGia", 0m);
                SetGdConfigInt(db, cfgRepo, fx, "SuDungMatHangMacDinh", 0);
                SetGdConfigInt(db, cfgRepo, fx, "CoManHinhPhu", 0);
                SetGdConfigInt(db, cfgRepo, fx, "CoCayHienThiGia", 30);
                SetGdConfigInt(db, cfgRepo, fx, "SuDungDiemTichLuyDeThanhToan", 30);
                SetGdConfigInt(db, cfgRepo, fx, "CachTinhDiem", 1);
                SetGdConfigInt(db, cfgRepo, fx, "DoanhSoTuongUngVoi1Diem", 20000);
                SetGdConfigDec(db, cfgRepo, fx, "QuyDoi1DiemSangTien", 1000m);

                RunGdCoreAndMetaTests(db, cfgRepo, admin, noDiscUser, fx);
                RunGdPromotionInteractionTests(db, cfgRepo, admin, fx);
                RunGdDesktopTouchUiAndPaymentTests(db, cfgRepo, admin, fx, fakePole);
            }
            finally
            {
                PoleDisplayWriter.OverrideForTest = null;
                TouchCustomerSearchDialog.PromptOverrideForTest = null;
                TouchRedeemPointsDialog.PromptOverrideForTest = null;
                CleanupTouchGroupDiscountFixture(db, fx);

                cfgRepo.Save(new[]
                {
                    new ConfigChange { Name = "GopChungGiamGiaTienGioVaTienHangLamMot", DataType = 3, IntValue = oldGopChung ? 30 : 0 },
                    new ConfigChange { Name = "ChoPhepNhapGiamGia", DataType = 3, IntValue = oldAllowDisc ? 30 : 0 },
                    new ConfigChange { Name = "NhapMatKhauGiamDo", DataType = 3, IntValue = oldReducePw ? 30 : 0 },
                    new ConfigChange { Name = "SuDungDiemTichLuyDeThanhToan", DataType = 3, IntValue = oldUsePts ? 30 : 0 },
                    new ConfigChange { Name = "QuyDoi1DiemSangTien", DataType = 2, IntValue = (int)oldPtRate, DecimalValue = oldPtRate },
                    new ConfigChange { Name = "CachTinhDiem", DataType = 2, IntValue = oldPtMode, DecimalValue = oldPtMode },
                    new ConfigChange { Name = "DoanhSoTuongUngVoi1Diem", DataType = 2, IntValue = oldRevPerPt, DecimalValue = oldRevPerPt },
                    new ConfigChange { Name = "BatBuocInKhiThanhToan", DataType = 3, IntValue = oldMustPrint ? 30 : 0 },
                    new ConfigChange { Name = "ChoPhepAmKho", DataType = 3, IntValue = oldNegStock ? 30 : 0 },
                    new ConfigChange { Name = "NhapMotMatHangNhieuLanTrongPhieu", DataType = 3, IntValue = oldMultiLine ? 30 : 0 },
                    new ConfigChange { Name = "CoCayHienThiGia", DataType = 3, IntValue = oldPole ? 30 : 0 },
                    new ConfigChange { Name = "CoManHinhPhu", DataType = 3, IntValue = oldCd ? 30 : 0 },
                    new ConfigChange { Name = "BatBuocNhapNhanVienBanHang", DataType = 3, IntValue = oldEmpReq ? 30 : 0 },
                    new ConfigChange { Name = "BatChucNangKiemSoatOrder", DataType = 3, IntValue = oldOrderCtrl ? 30 : 0 },
                    new ConfigChange { Name = "TuDongNangCapThanhVienKhiDatHanMuc", DataType = 3, IntValue = oldAutoUpgrade ? 30 : 0 },
                    new ConfigChange { Name = "GiaBanLeUsd", DataType = 3, IntValue = oldUsd ? 30 : 0 },
                    new ConfigChange { Name = "CoPhiDichVu", DataType = 3, IntValue = oldFee ? 30 : 0 },
                    new ConfigChange { Name = "CoThueSuat", DataType = 3, IntValue = oldTax ? 30 : 0 },
                    new ConfigChange { Name = "MacDinhGiamGia", DataType = 2, IntValue = (int)oldDefDisc, DecimalValue = oldDefDisc },
                    new ConfigChange { Name = "SuDungMatHangMacDinh", DataType = 3, IntValue = oldDefaultItems ? 30 : 0 }
                }, "selftest");
                SystemConfig.Reload(db);
            }
        }

        private static void RunGdCoreAndMetaTests(
            string db, ConfigRepository cfgRepo, UserSession admin, UserSession noDiscUser, TouchGroupDiscountFixture fx)
        {
            var svc = new TableService(admin);
            var noDiscSvc = new TableService(noDiscUser);
            decimal roundStep = SystemConfig.LamTronTien;

            // Tiêu chí 1: Nhóm A (ăn 10, uống 20, dịch vụ 15, khác 25, tổng 5, hàng 8); dòng uống đã giảm tay 50%;
            // chọn khách -> ghi đè giảm tay, bỏ qua dòng con combo, gộp bật = 5%, gộp tắt = 8% (và nhóm B hàng=0 không lấy cột tổng=12).
            SetGdConfigInt(db, cfgRepo, fx, "ChoPhepNhapGiamGia", 30);
            SetGdConfigInt(db, cfgRepo, fx, "NhapMatKhauGiamDo", 0);
            SetGdConfigInt(db, cfgRepo, fx, "GopChungGiamGiaTienGioVaTienHangLamMot", 30);

            ServiceOrderHeader b = svc.OpenTable(fx.TableCoreId, true).Bill;
            fx.CreatedBillIds.Add(b.Id);
            b = svc.AddItem(b.Id, fx.TableCoreId, fx.ProdFoodId, 1m).Bill;    // 100.000
            b = svc.AddItem(b.Id, fx.TableCoreId, fx.ProdDrinkId, 2m).Bill;   // 100.000
            b = svc.AddItem(b.Id, fx.TableCoreId, fx.ProdComboId, 1m).Bill;   // 60.000 (đồ ăn) + dòng con 0đ
            ServiceOrderLine drinkLine = b.Lines.Find(l => l.ProductId == fx.ProdDrinkId && !l.IsComboChild);
            b = svc.ChangeLineDiscount(b.Id, fx.TableCoreId, drinkLine.Id, 50m, 0m, false).Bill;

            // Gắn khách A bằng tài khoản không có quyền giảm giá khi tắt ChoPhepNhapGiamGia & bật NhapMatKhauGiamDo (Quy tắc 4)
            SetGdConfigInt(db, cfgRepo, fx, "ChoPhepNhapGiamGia", 0);
            SetGdConfigInt(db, cfgRepo, fx, "NhapMatKhauGiamDo", 30);
            // Tài khoản khác vào bàn: máy trước phải nhả bàn (may-chu-may-con/nghiep-vu.md §3).
            svc.UnlockTable(fx.TableCoreId);
            ServiceOpResult rGopOn = noDiscSvc.UpdateBillMeta(b.Id, fx.TableCoreId, fx.CustAId, 2, "Gop bat");
            SetGdConfigInt(db, cfgRepo, fx, "ChoPhepNhapGiamGia", 30);
            SetGdConfigInt(db, cfgRepo, fx, "NhapMatKhauGiamDo", 0);

            ServiceOrderHeader bOn = rGopOn.Bill;
            ServiceOrderLine fOn = bOn.Lines.Find(l => l.ProductId == fx.ProdFoodId);
            ServiceOrderLine dOn = bOn.Lines.Find(l => l.ProductId == fx.ProdDrinkId);
            ServiceOrderLine cOn = bOn.Lines.Find(l => l.ProductId == fx.ProdComboId && !l.IsComboChild);
            ServiceOrderLine chOn = bOn.Lines.Find(l => l.IsComboChild);
            decimal expHang = 90000m + 80000m + 54000m; // 224.000
            decimal expDiscOn = OrderCalculator.LamTron(5m * expHang / 100m, roundStep);
            decimal expTotOn = OrderCalculator.LamTron(expHang - expDiscOn, roundStep);
            bool gopOnOk = rGopOn.Ok && fOn.DiscountRate == 10m && fOn.Amount == 90000m
                && dOn.DiscountRate == 20m && dOn.Amount == 80000m
                && cOn.DiscountRate == 10m && cOn.Amount == 54000m
                && chOn != null && chOn.DiscountRate == 0m && chOn.Amount == 0m
                && !bOn.GiamTheoTien && bOn.TileGiamGia == 5m && bOn.TienGiamGia == expDiscOn
                && bOn.TienHang == expHang && bOn.TongCong == expTotOn
                && OrderCalculator.ValidateInvoice(bOn, bOn.Lines, roundStep).IsValid;

            // Tắt gộp chung: đổi sang nhóm B (tổng 12, hàng 0 -> phải lấy 0%, KHÔNG dự phòng 12%), rồi đổi lại nhóm A (hàng 8%)
            SetGdConfigInt(db, cfgRepo, fx, "GopChungGiamGiaTienGioVaTienHangLamMot", 0);
            ServiceOrderHeader bNoFallback = svc.UpdateBillMeta(b.Id, fx.TableCoreId, fx.CustBId, 2, "Nhom B").Bill;
            bool noFallbackOk = bNoFallback.Lines.Find(l => l.ProductId == fx.ProdFoodId).DiscountRate == 5m
                && bNoFallback.Lines.Find(l => l.ProductId == fx.ProdDrinkId).DiscountRate == 10m
                && bNoFallback.TileGiamGia == 0m && bNoFallback.TienGiamGia == 0m;

            ServiceOrderHeader bOff = svc.UpdateBillMeta(b.Id, fx.TableCoreId, fx.CustAId, 2, "Gop tat").Bill;
            decimal expDiscOff = OrderCalculator.LamTron(8m * expHang / 100m, roundStep);
            decimal expTotOff = OrderCalculator.LamTron(expHang - expDiscOff, roundStep);
            string custAGroupAfter = DbHelper.Read(db, conn => DbHelper.Str(DbHelper.Scalar(conn, null,
                "SELECT DNHOMKHACHHANGID FROM DKHACHHANG WHERE ID = @I", "@I", fx.CustAId)));

            // Món thêm sau khi đã chọn khách không tự giảm theo nhóm (mục Không làm)
            ServiceOrderHeader bAfterAdd = svc.AddItem(b.Id, fx.TableCoreId, fx.ProdServiceId, 1m).Bill;
            ServiceOrderLine addedAfter = bAfterAdd.Lines.Find(l => l.ProductId == fx.ProdServiceId);
            bool postAddNoAutoGroup = addedAfter != null && addedAfter.DiscountRate == 0m;

            // Đổi sang khách khác rồi quay lại nhóm A để kiểm cả 4 loại đồ (ăn 10, uống 20, dịch vụ 15, khác 25)
            svc.AddItem(b.Id, fx.TableCoreId, fx.ProdOtherId, 1m);
            svc.UpdateBillMeta(b.Id, fx.TableCoreId, fx.CustBId, 2, "switch");
            ServiceOrderHeader bAll4 = svc.UpdateBillMeta(b.Id, fx.TableCoreId, fx.CustAId, 2, "all4").Bill;
            bool all4TypesOk = bAll4.Lines.Find(l => l.ProductId == fx.ProdFoodId).DiscountRate == 10m
                && bAll4.Lines.Find(l => l.ProductId == fx.ProdDrinkId).DiscountRate == 20m
                && bAll4.Lines.Find(l => l.ProductId == fx.ProdServiceId).DiscountRate == 15m
                && bAll4.Lines.Find(l => l.ProductId == fx.ProdOtherId).DiscountRate == 25m;

            Check("GG Nhóm khách (Tiêu chí 1 & Quy tắc 4): ghi đè giảm tay 50%, đủ 4 loại đồ, bỏ dòng con combo, gộp bật 5% / tắt 8% (không dự phòng), không đòi quyền/MK, món thêm sau không tự giảm",
                gopOnOk && noFallbackOk && bOff.TileGiamGia == 8m && bOff.TienGiamGia == expDiscOff && bOff.TongCong == expTotOff
                && custAGroupAfter == fx.CustGroupAId && postAddNoAutoGroup && all4TypesOk,
                "on=" + gopOnOk + ", noFb=" + noFallbackOk + ", offTot=" + bOff.TongCong + ", postAdd=" + postAddNoAutoGroup + ", all4=" + all4TypesOk);

            // Tiêu chí 2: Bỏ khách -> mọi dòng và giảm tổng về 0; khách không có nhóm -> cũng về 0
            ServiceOrderHeader bCleared = svc.UpdateBillMeta(b.Id, fx.TableCoreId, null, 2, "Bo khach").Bill;
            bool clearedZeroOk = string.IsNullOrEmpty(bCleared.CustomerId)
                && bCleared.TileGiamGia == 0m && bCleared.TienGiamGia == 0m
                && bCleared.Lines.TrueForAll(l => l.DiscountRate == 0m && l.DiscountAmount == 0m)
                && bCleared.TongCong == 340000m;

            ServiceOrderLine foodForNoGrp = bCleared.Lines.Find(l => l.ProductId == fx.ProdFoodId);
            svc.ChangeLineDiscount(b.Id, fx.TableCoreId, foodForNoGrp.Id, 30m, 0m, false);
            svc.UpdateBillFinancials(b.Id, fx.TableCoreId, 10m, 0m, false, 0m, 0m, false, 0m);
            ServiceOrderHeader bNoGrp = svc.UpdateBillMeta(b.Id, fx.TableCoreId, fx.CustNoGroupId, 2, "Khong nhom").Bill;
            bool noGrpZeroOk = bNoGrp.CustomerId == fx.CustNoGroupId
                && bNoGrp.TileGiamGia == 0m && bNoGrp.TienGiamGia == 0m
                && bNoGrp.Lines.TrueForAll(l => l.DiscountRate == 0m && l.DiscountAmount == 0m);
            Check("GG Nhóm khách (Tiêu chí 2): bỏ khách và chọn khách không có nhóm đưa mọi dòng và giảm tổng về 0",
                clearedZeroOk && noGrpZeroOk,
                "clr=" + clearedZeroOk + ", noGrp=" + noGrpZeroOk);

            // Tiêu chí 3: Đang có giảm tổng theo tiền (40.000đ) -> chọn khách A (gộp bật 5%) thành % của nhóm, tiền giảm tính lại đúng
            SetGdConfigInt(db, cfgRepo, fx, "GopChungGiamGiaTienGioVaTienHangLamMot", 30);
            svc.UpdateBillMeta(b.Id, fx.TableCoreId, null, 2, "");
            ServiceOrderHeader bMoneyDisc = svc.UpdateBillFinancials(b.Id, fx.TableCoreId, 0m, 40000m, true, 0m, 0m, false, 0m).Bill;
            bool hadMoneyDisc = bMoneyDisc.GiamTheoTien && bMoneyDisc.TienGiamGia == 40000m;
            ServiceOrderHeader bAfterMoney = svc.UpdateBillMeta(b.Id, fx.TableCoreId, fx.CustAId, 2, "Replace money").Bill;
            decimal expHangAll = 90000m + 80000m + 54000m + 34000m + 30000m; // 288.000
            decimal expMoneyReplaced = OrderCalculator.LamTron(5m * expHangAll / 100m, roundStep);
            decimal expTotReplaced = OrderCalculator.LamTron(expHangAll - expMoneyReplaced, roundStep);
            Check("GG Nhóm khách (Tiêu chí 3): đang giảm tổng theo tiền chọn khách đổi thành % của nhóm và tính lại tiền đúng",
                hadMoneyDisc && !bAfterMoney.GiamTheoTien && bAfterMoney.TileGiamGia == 5m
                && bAfterMoney.TienGiamGia == expMoneyReplaced && bAfterMoney.TongCong == expTotReplaced
                && OrderCalculator.ValidateInvoice(bAfterMoney, bAfterMoney.Lines, roundStep).IsValid,
                "had=" + hadMoneyDisc + ", byMoney=" + bAfterMoney.GiamTheoTien + ", pct=" + bAfterMoney.TileGiamGia + ", amt=" + bAfterMoney.TienGiamGia);

            // Tiêu chí 5: Đổi số khách hoặc ghi chú (khách giữ nguyên, kể cả null <-> "") không đổi giảm giá
            ServiceOrderLine foodMeta = bAfterMoney.Lines.Find(l => l.ProductId == fx.ProdFoodId);
            svc.ChangeLineDiscount(b.Id, fx.TableCoreId, foodMeta.Id, 35m, 0m, false);
            svc.UpdateBillFinancials(b.Id, fx.TableCoreId, 22m, 0m, false, 0m, 0m, false, 0m);
            ServiceOrderHeader bSameCust = svc.UpdateBillMeta(b.Id, fx.TableCoreId, fx.CustAId, 6, "Ghi chu moi").Bill;
            bool sameCustUnchanged = bSameCust.GuestCount == 6 && bSameCust.Note == "Ghi chu moi"
                && bSameCust.Lines.Find(l => l.Id == foodMeta.Id).DiscountRate == 35m
                && bSameCust.TileGiamGia == 22m;

            svc.UpdateBillMeta(b.Id, fx.TableCoreId, null, 2, "");
            svc.ChangeLineDiscount(b.Id, fx.TableCoreId, foodMeta.Id, 33m, 0m, false);
            svc.UpdateBillFinancials(b.Id, fx.TableCoreId, 18m, 0m, false, 0m, 0m, false, 0m);
            ServiceOrderHeader bNullToEmpty = svc.UpdateBillMeta(b.Id, fx.TableCoreId, "", 4, "Null sang rong").Bill;
            ServiceOrderHeader bEmptyToNull = svc.UpdateBillMeta(b.Id, fx.TableCoreId, null, 5, "Rong sang null").Bill;
            bool nullEmptyUnchanged = bNullToEmpty.GuestCount == 4 && bNullToEmpty.Lines.Find(l => l.Id == foodMeta.Id).DiscountRate == 33m
                && bNullToEmpty.TileGiamGia == 18m
                && bEmptyToNull.GuestCount == 5 && bEmptyToNull.Lines.Find(l => l.Id == foodMeta.Id).DiscountRate == 33m
                && bEmptyToNull.TileGiamGia == 18m;

            Check("GG Nhóm khách (Tiêu chí 5): đổi số khách/ghi chú với khách giữ nguyên (và null <-> rỗng) không đụng giảm giá",
                sameCustUnchanged && nullEmptyUnchanged,
                "same=" + sameCustUnchanged + ", nullEmpty=" + nullEmptyUnchanged);
        }

        private static void RunGdPromotionInteractionTests(
            string db, ConfigRepository cfgRepo, UserSession admin, TouchGroupDiscountFixture fx)
        {
            var svc = new TableService(admin);
            var promoSvc = new PromotionService(admin);
            DateTime today = promoSvc.GetServerDate();

            SetGdConfigInt(db, cfgRepo, fx, "GopChungGiamGiaTienGioVaTienHangLamMot", 30);

            // Mỗi loại khuyến mại chỉ được một đợt trong cùng khoảng ngày nên hai mặt hàng nằm chung một đợt.
            string pLines = SaveGdPromo(promoSvc, fx, "GG KM Mon " + fx.Tag, PromotionKind.ProductPercent, today, today, 0m,
                new PromotionDetailRow { ProductId = fx.ProdFoodId, DiscountPercent = 15m },
                new PromotionDetailRow { ProductId = fx.ProdDrinkId, DiscountPercent = 12m });
            string pBill10 = SaveGdPromo(promoSvc, fx, "GG KM Bill10 " + fx.Tag, PromotionKind.TotalBillPercent, today, today, 10m);

            ServiceOrderHeader bp = svc.OpenTable(fx.TablePromoId, true).Bill;
            fx.CreatedBillIds.Add(bp.Id);
            svc.AddItem(bp.Id, fx.TablePromoId, fx.ProdFoodId, 1m);
            svc.AddItem(bp.Id, fx.TablePromoId, fx.ProdDrinkId, 1m);

            // Nhóm A (ăn 10, uống 20, tổng 5) vs KM (ăn 15, uống 12, tổng 10) -> ăn 15 (KM), uống 20 (nhóm), tổng 10 (KM)
            ServiceOrderHeader rA = svc.UpdateBillMeta(bp.Id, fx.TablePromoId, fx.CustAId, 1, "").Bill;
            ServiceOrderLine aFood = rA.Lines.Find(l => l.ProductId == fx.ProdFoodId);
            ServiceOrderLine aDrink = rA.Lines.Find(l => l.ProductId == fx.ProdDrinkId);
            bool aOk = aFood.DiscountRate == 15m && aFood.KhuyenMai == 30
                && aDrink.DiscountRate == 20m && aDrink.KhuyenMai == 0
                && rA.TileGiamGia == 10m && rA.BillDiscountFromPromo;

            // Đổi sang nhóm B (ăn 5, uống 10, tổng 12) -> ăn 15 (KM), uống hạ 20->12 (KM), tổng lên 10->12 (nhóm)
            ServiceOrderHeader rB = svc.UpdateBillMeta(bp.Id, fx.TablePromoId, fx.CustBId, 1, "").Bill;
            ServiceOrderLine bFood = rB.Lines.Find(l => l.ProductId == fx.ProdFoodId);
            ServiceOrderLine bDrink = rB.Lines.Find(l => l.ProductId == fx.ProdDrinkId);
            bool bOk = bFood.DiscountRate == 15m && bFood.KhuyenMai == 30
                && bDrink.DiscountRate == 12m && bDrink.KhuyenMai == 30
                && rB.TileGiamGia == 12m && !rB.BillDiscountFromPromo;

            // Đổi ngược từ nhóm B (tổng 12) về nhóm A (tổng 5) -> tổng hạ 12->10 (KM), uống lên 12->20 (nhóm)
            ServiceOrderHeader rBackA = svc.UpdateBillMeta(bp.Id, fx.TablePromoId, fx.CustAId, 1, "").Bill;
            bool backAOk = rBackA.TileGiamGia == 10m && rBackA.BillDiscountFromPromo
                && rBackA.Lines.Find(l => l.ProductId == fx.ProdDrinkId).DiscountRate == 20m;

            // Bỏ khách khi KM còn chạy -> còn lại KM (ăn 15, uống 12, tổng 10)
            ServiceOrderHeader rClrActive = svc.UpdateBillMeta(bp.Id, fx.TablePromoId, null, 1, "").Bill;
            bool clrActiveOk = rClrActive.Lines.Find(l => l.ProductId == fx.ProdFoodId).DiscountRate == 15m
                && rClrActive.Lines.Find(l => l.ProductId == fx.ProdDrinkId).DiscountRate == 12m
                && rClrActive.TileGiamGia == 10m && rClrActive.BillDiscountFromPromo;

            // Ngừng hết KM khi bill vẫn mang cờ KM=30 & BillDiscountFromPromo=true:
            // gắn nhóm A phải xuống đúng tỉ lệ nhóm (ăn 10, uống 20, tổng 5), bỏ khách phải về 0 hết
            StopPromoDirect(db, pLines, pBill10);
            ServiceOrderHeader rAfterStopA = svc.UpdateBillMeta(bp.Id, fx.TablePromoId, fx.CustAId, 1, "").Bill;
            bool stopAOk = rAfterStopA.Lines.Find(l => l.ProductId == fx.ProdFoodId).DiscountRate == 10m
                && rAfterStopA.Lines.Find(l => l.ProductId == fx.ProdFoodId).KhuyenMai == 0
                && rAfterStopA.Lines.Find(l => l.ProductId == fx.ProdDrinkId).DiscountRate == 20m
                && rAfterStopA.TileGiamGia == 5m && !rAfterStopA.BillDiscountFromPromo;

            ServiceOrderHeader rAfterStopClr = svc.UpdateBillMeta(bp.Id, fx.TablePromoId, null, 1, "").Bill;
            bool stopClrOk = rAfterStopClr.Lines.Find(l => l.ProductId == fx.ProdFoodId).DiscountRate == 0m
                && rAfterStopClr.Lines.Find(l => l.ProductId == fx.ProdDrinkId).DiscountRate == 0m
                && rAfterStopClr.TileGiamGia == 0m && !rAfterStopClr.BillDiscountFromPromo;

            Check("GG Nhóm khách (Tiêu chí 4): khuyến mại lớn hơn giữ KM, nhỏ hơn lấy nhóm; đổi nhóm thấp/bỏ khách/ngừng KM không giữ sai tỉ lệ cũ",
                aOk && bOk && backAOk && clrActiveOk && stopAOk && stopClrOk,
                "a=" + aOk + ", b=" + bOk + ", backA=" + backAOk + ", clrAct=" + clrActiveOk + ", stopA=" + stopAOk + ", stopClr=" + stopClrOk);
        }

        private static void RunGdDesktopTouchUiAndPaymentTests(
            string db, ConfigRepository cfgRepo, UserSession admin, TouchGroupDiscountFixture fx, FakePoleDisplayWriter fakePole)
        {
            var svc = new TableService(admin);
            decimal roundStep = SystemConfig.LamTronTien;
            SetGdConfigInt(db, cfgRepo, fx, "GopChungGiamGiaTienGioVaTienHangLamMot", 30);

            // Hai bill giống hệt nhau: Đồ ăn 100k x 1 + Đồ uống 50k x 2 (giảm tay 50% trên đồ uống)
            ServiceOrderHeader dtBill = svc.OpenTable(fx.TableDesktopId, true).Bill;
            fx.CreatedBillIds.Add(dtBill.Id);
            svc.AddItem(dtBill.Id, fx.TableDesktopId, fx.ProdFoodId, 1m);
            dtBill = svc.AddItem(dtBill.Id, fx.TableDesktopId, fx.ProdDrinkId, 2m).Bill;
            svc.ChangeLineDiscount(dtBill.Id, fx.TableDesktopId, dtBill.Lines.Find(l => l.ProductId == fx.ProdDrinkId).Id, 50m, 0m, false);

            ServiceOrderHeader tcBill = svc.OpenTable(fx.TableTouchId, true).Bill;
            fx.CreatedBillIds.Add(tcBill.Id);
            svc.AddItem(tcBill.Id, fx.TableTouchId, fx.ProdFoodId, 1m);
            tcBill = svc.AddItem(tcBill.Id, fx.TableTouchId, fx.ProdDrinkId, 2m).Bill;
            tcBill = svc.ChangeLineDiscount(tcBill.Id, fx.TableTouchId, tcBill.Lines.Find(l => l.ProductId == fx.ProdDrinkId).Id, 50m, 0m, false).Bill;

            decimal expHang = 170000m; // 90k + 80k
            decimal expBillDisc = OrderCalculator.LamTron(5m * expHang / 100m, roundStep);
            decimal expTotal = OrderCalculator.LamTron(expHang - expBillDisc, roundStep);
            string expectedPoleEvent = string.Format("TOTAL|{0:0.##}", expTotal);

            // 1. Desktop ServiceOrderView: chọn khách qua CustomerCombo -> lưới vẽ lại CK%/T tiền, tổng cập nhật, cây giá nhận tổng mới
            bool dtUiOk = false;
            bool dtPoleOk = false;
            bool dtGuestKeepOk = false;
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
                    TableTileButton tile = view.TableMapForTest.FindTileForTest(fx.TableDesktopId);
                    tile.PerformClick();
                    Application.DoEvents();
                    view.CustomerComboForTest.SelectId(fx.CustPayDtId);
                    Application.DoEvents();

                    string expDisc10 = NumberInput.FormatForDisplay(10m, 2, true);
                    string expDisc20 = NumberInput.FormatForDisplay(20m, 2, true);
                    string expAmt90 = NumberInput.FormatForDisplay(90000m, 2, true);
                    string expAmt80 = NumberInput.FormatForDisplay(80000m, 2, true);
                    string r0Disc = Convert.ToString(view.DetailGridForTest.Rows[0].Cells["colDisc"].Value);
                    string r1Disc = Convert.ToString(view.DetailGridForTest.Rows[1].Cells["colDisc"].Value);
                    string r0Amt = Convert.ToString(view.DetailGridForTest.Rows[0].Cells["colAmount"].Value);
                    string r1Amt = Convert.ToString(view.DetailGridForTest.Rows[1].Cells["colAmount"].Value);
                    bool gridOk = (r0Disc == expDisc10 && r0Amt == expAmt90 && r1Disc == expDisc20 && r1Amt == expAmt80)
                        || (r0Disc == expDisc20 && r0Amt == expAmt80 && r1Disc == expDisc10 && r1Amt == expAmt90);
                    dtUiOk = view.CurrentBillForTest != null
                        && gridOk
                        && view.TileGiamBoxForTest.Value == 5m
                        && view.TienGiamBoxForTest.Value == expBillDisc
                        && view.TongCongBoxForTest.Value == expTotal;
                    dtPoleOk = fakePole.Events.Exists(e => e == expectedPoleEvent);

                    int poleBeforeGuest = fakePole.Events.Count;
                    view.GuestsBoxForTest.Value = 4m;
                    Application.DoEvents();
                    dtGuestKeepOk = view.TongCongBoxForTest.Value == expTotal && fakePole.Events.Count == poleBeforeGuest;
                }
                finally { host.Close(); }
            }

            // 2. Cảm ứng TouchOrderForm: chọn khách qua ô KHÁCH HÀNG -> vẽ lại bill, nhãn tổng mới, cây giá nhận tổng mới
            bool tcUiOk = false;
            bool tcPoleOk = false;
            fakePole.Events.Clear();
            ServiceTableInfo tcTable = svc.LoadTables(fx.AreaId).Find(t => t.Id == fx.TableTouchId);
            using (var orderForm = new TouchOrderForm(admin, svc, tcTable, tcBill))
            {
                orderForm.SuppressPopup = true;
                ShowFormOffscreen(orderForm, new Size(1366, 768));
                try
                {
                    TouchCustomerSearchDialog.PromptOverrideForTest = curId => new TouchCustomerPickResult
                    {
                        Action = TouchCustomerPickAction.Select,
                        CustomerId = fx.CustPayTcId
                    };
                    InvokeRealClickForTest(orderForm.CustomerValLabelForTest);
                    Application.DoEvents();

                    tcUiOk = orderForm.CurrentBillForTest != null
                        && orderForm.CustomerValLabelForTest.Text == fx.CustPayTcName
                        && orderForm.TienHangLabelForTest.Text == NumberInput.FormatForDisplay(expHang, 0, true)
                        && orderForm.GiamGiaPctLabelForTest.Text == NumberInput.FormatForDisplay(5m, 2, true)
                        && orderForm.GiamGiaLabelForTest.Text == NumberInput.FormatForDisplay(expBillDisc, 0, true)
                        && orderForm.TongCongLabelForTest.Text == NumberInput.FormatForDisplay(expTotal, 0, true);
                    tcPoleOk = fakePole.Events.Exists(e => e == expectedPoleEvent);
                }
                finally
                {
                    TouchCustomerSearchDialog.PromptOverrideForTest = null;
                    orderForm.Close();
                }
            }

            // So dữ liệu DB trước thanh toán giữa desktop & cảm ứng
            string prePayDt = ReadGdOpenBillDigest(db, dtBill.Id);
            string prePayTc = ReadGdOpenBillDigest(db, tcBill.Id);
            bool prePayParityOk = !string.IsNullOrEmpty(prePayDt) && prePayDt == prePayTc;

            // 3. Thanh toán và trừ điểm (20.000đ = 20 điểm) trên tổng mới ở cả desktop & cảm ứng
            decimal expCash = expTotal - 20000m;
            PaymentExecutionResult dtPayExec = null;
            using (var dtDlg = new PaymentDialog(svc, admin, svc.PreparePayment(dtBill.Id, fx.TableDesktopId)))
            {
                dtDlg.SuppressPopup = true;
                ShowFormOffscreen(dtDlg, dtDlg.Size);
                try
                {
                    dtDlg.PointsBoxForTest.Value = 20000m;
                    dtDlg.CashBoxForTest.Value = expCash;
                    dtDlg.NoPrintButtonForTest.PerformClick();
                    Application.DoEvents();
                    dtPayExec = dtDlg.ExecutionResult;
                }
                finally { if (!dtDlg.IsDisposed) dtDlg.Close(); }
            }

            bool tcSuggestedCashOk = false;
            PaymentExecutionResult tcPayExec = null;
            using (var tcDlg = new TouchPaymentDialog(svc, admin, svc.PreparePayment(tcBill.Id, fx.TableTouchId), false))
            {
                tcDlg.SuppressPopup = true;
                ShowFormOffscreen(tcDlg, new Size(1366, 768));
                try
                {
                    TouchRedeemPointsDialog.PromptOverrideForTest = (n, a, d, r) =>
                        new TouchRedeemPointsResult { UsedPoints = 20m, UsedMoney = 20000m };
                    tcDlg.PointsFieldForTest.PerformClick();
                    Application.DoEvents();
                    tcSuggestedCashOk = tcDlg.CashTenderedForTest == expCash;
                    tcDlg.CloseNoPrintButtonForTest.PerformClick();
                    Application.DoEvents();
                    tcPayExec = tcDlg.ExecutionResult;
                }
                finally
                {
                    TouchRedeemPointsDialog.PromptOverrideForTest = null;
                    if (!tcDlg.IsDisposed) tcDlg.Close();
                }
            }

            string paidDt = ReadPaidBillPointsDigest(db, dtBill.Id);
            string paidTc = ReadPaidBillPointsDigest(db, tcBill.Id);
            bool paidParityOk = dtPayExec != null && dtPayExec.Ok && tcPayExec != null && tcPayExec.Ok
                && tcSuggestedCashOk && !string.IsNullOrEmpty(paidTc) && paidDt == paidTc
                && FormatBillFundDigest(db, dtBill.Id) == FormatBillFundDigest(db, tcBill.Id)
                && paidTc.Contains(string.Format(CultureInfo.InvariantCulture, "|TC={0:0.##}|TM={1:0.##}|TTL=20000|DG=20|", expTotal, expCash));

            Check("GG Nhóm khách (Tiêu chí 6 & Quy tắc 5): Desktop và Cảm ứng vẽ lại bill, gửi cây giá tổng mới, ghi DB giống nhau và thanh toán trừ điểm trên tổng mới",
                dtUiOk && dtPoleOk && dtGuestKeepOk && tcUiOk && tcPoleOk && prePayParityOk && paidParityOk,
                "dtUi=" + dtUiOk + ", dtPole=" + dtPoleOk + ", tcUi=" + tcUiOk + ", tcPole=" + tcPoleOk + ", pre=" + prePayParityOk + ", pay=" + paidParityOk);
        }
    }
}
