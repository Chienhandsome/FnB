using System;
using System.Collections.Generic;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.UI.Touch;

namespace Kazuko_FnB.UI.Diagnostics
{
    public static partial class SelfTest
    {
        private sealed class TouchReturnFixture
        {
            public string Tag;
            public string StoreId;
            public string UnitId;
            public string WarehouseId;
            public string AreaId;
            public string TableMainId;
            public string TableComboId;
            public string TablePaidId;
            public string TableCancelId;
            public string TablePermId;
            public string TableNegId;
            public string TableTransferDstId;
            public string GroupId;
            public string ProdNormalId;
            public string ProdComboId;
            public string ProdMatAId;
            public string ProdMatBId;
            public string StockOrderId;
            public readonly List<string> CreatedBillIds = new List<string>();
            public readonly List<string> CreatedCancelIds = new List<string>();
        }

        private static void TouchPosReturnTests(string db)
        {
            var cfgRepo = new ConfigRepository(db);
            bool oldCheckItems = SystemConfig.GetBool(SalesManageConstants.ConfigEnableCheckItems);
            bool oldLuuVet = SystemConfig.KichHoatLuuVetHoatDong;
            bool oldMultiLine = SystemConfig.NhapMotMatHangNhieuLanTrongPhieu;
            bool oldAllowNegStock = (SystemConfig.GetInt("ChoPhepAmKho") != 0);
            bool oldReducePwd = SystemConfig.NhapMatKhauGiamDo;
            bool oldFee = SystemConfig.CoPhiDichVu;
            bool oldTax = SystemConfig.CoThueSuat;
            bool oldDefaults = SystemConfig.SuDungMatHangMacDinh;
            bool oldEmpReq = SystemConfig.BatBuocNhapNhanVienBanHang;
            bool oldOrderCtrl = SystemConfig.BatChucNangKiemSoatOrder;
            bool oldMustPrint = SystemConfig.BatBuocInKhiThanhToan;
            bool oldCancelReason = SystemConfig.NhapLyDoKhiHuyHoaDon;
            int oldCancelMinutes = SystemConfig.ThoiGianChoPhepHuyBill;

            var admin = new UserSession
            {
                UserId = "selftest-ret-admin",
                UserName = "ret_admin",
                DisplayName = "Quản trị Kiểm đồ",
                RoleText = "Quản trị viên",
                IsAdmin = true,
                DatabasePath = db,
                Permissions = new FunctionPermissions(true)
            };

            var noReturnPerms = new FunctionPermissions(false);
            noReturnPerms.Add(ServiceOrderConstants.FuncXemDonGia, "Xem đơn giá", RoleModes.View);
            var noReturnUser = new UserSession
            {
                UserId = "selftest-ret-staff",
                UserName = "ret_staff",
                DisplayName = "Nhân viên không quyền trả đồ",
                RoleText = "Phục vụ",
                IsAdmin = false,
                DatabasePath = db,
                Permissions = noReturnPerms
            };

            var noPricePerms = new FunctionPermissions(false);
            noPricePerms.Add(ServiceOrderConstants.FuncXoaGiamMon, "Xóa giảm món", RoleModes.View);
            var noPriceUser = new UserSession
            {
                UserId = "selftest-ret-noprice",
                UserName = "ret_noprice",
                DisplayName = "Nhân viên không xem giá",
                RoleText = "Phục vụ",
                IsAdmin = false,
                DatabasePath = db,
                Permissions = noPricePerms
            };

            TouchReturnFixture fx = SeedTouchReturnFixture(db);
            try
            {
                cfgRepo.Save(new[]
                {
                    new ConfigChange { Name = SalesManageConstants.ConfigEnableCheckItems, DataType = 3, IntValue = 30 },
                    new ConfigChange { Name = "KichHoatLuuVetHoatDong", DataType = 3, IntValue = 30 },
                    new ConfigChange { Name = "NhapMotMatHangNhieuLanTrongPhieu", DataType = 3, IntValue = 0 },
                    new ConfigChange { Name = "ChoPhepAmKho", DataType = 3, IntValue = 30 },
                    new ConfigChange { Name = "NhapMatKhauGiamDo", DataType = 3, IntValue = 0 },
                    new ConfigChange { Name = "CoPhiDichVu", DataType = 3, IntValue = 0 },
                    new ConfigChange { Name = "CoThueSuat", DataType = 3, IntValue = 0 },
                    new ConfigChange { Name = "SuDungMatHangMacDinh", DataType = 3, IntValue = 0 },
                    new ConfigChange { Name = "BatBuocNhapNhanVienBanHang", DataType = 3, IntValue = 0 },
                    new ConfigChange { Name = "BatChucNangKiemSoatOrder", DataType = 3, IntValue = 0 },
                    new ConfigChange { Name = "BatBuocInKhiThanhToan", DataType = 3, IntValue = 0 },
                    new ConfigChange { Name = "NhapLyDoKhiHuyHoaDon", DataType = 3, IntValue = 0 },
                    new ConfigChange { Name = "ThoiGianChoPhepHuyBill", DataType = 3, IntValue = 120 }
                }, "selftest");
                SystemConfig.Reload(db);
                SetWarehouseNegStock(db, fx.WarehouseId, true);

                TouchPosReturnServiceCoreTests(db, admin, noReturnUser, fx);
                TouchPosReturnNegativeLineAndGuardTests(db, admin, fx);
                TouchPosReturnUiTests(db, cfgRepo, admin, noReturnUser, noPriceUser, fx);
            }
            finally
            {
                TouchReturnItemsDialog.PromptOverrideForTest = null;
                TouchNumpadDialog.PromptOverrideForTest = null;
                TouchReLoginDialog.PromptOverrideForTest = null;
                TouchLineEditDialog.PromptOverrideForTest = null;
                TouchConfirmDialog.ConfirmOverrideForTest = null;

                CleanupTouchReturnFixture(db, fx);

                cfgRepo.Save(new[]
                {
                    new ConfigChange { Name = SalesManageConstants.ConfigEnableCheckItems, DataType = 3, IntValue = oldCheckItems ? 30 : 0 },
                    new ConfigChange { Name = "KichHoatLuuVetHoatDong", DataType = 3, IntValue = oldLuuVet ? 30 : 0 },
                    new ConfigChange { Name = "NhapMotMatHangNhieuLanTrongPhieu", DataType = 3, IntValue = oldMultiLine ? 30 : 0 },
                    new ConfigChange { Name = "ChoPhepAmKho", DataType = 3, IntValue = oldAllowNegStock ? 30 : 0 },
                    new ConfigChange { Name = "NhapMatKhauGiamDo", DataType = 3, IntValue = oldReducePwd ? 30 : 0 },
                    new ConfigChange { Name = "CoPhiDichVu", DataType = 3, IntValue = oldFee ? 30 : 0 },
                    new ConfigChange { Name = "CoThueSuat", DataType = 3, IntValue = oldTax ? 30 : 0 },
                    new ConfigChange { Name = "SuDungMatHangMacDinh", DataType = 3, IntValue = oldDefaults ? 30 : 0 },
                    new ConfigChange { Name = "BatBuocNhapNhanVienBanHang", DataType = 3, IntValue = oldEmpReq ? 30 : 0 },
                    new ConfigChange { Name = "BatChucNangKiemSoatOrder", DataType = 3, IntValue = oldOrderCtrl ? 30 : 0 },
                    new ConfigChange { Name = "BatBuocInKhiThanhToan", DataType = 3, IntValue = oldMustPrint ? 30 : 0 },
                    new ConfigChange { Name = "NhapLyDoKhiHuyHoaDon", DataType = 3, IntValue = oldCancelReason ? 30 : 0 },
                    new ConfigChange { Name = "ThoiGianChoPhepHuyBill", DataType = 3, IntValue = oldCancelMinutes }
                }, "selftest");
                SystemConfig.Reload(db);
            }
        }

        private static void TouchPosReturnServiceCoreTests(
            string db, UserSession admin, UserSession noReturnUser, TouchReturnFixture fx)
        {
            var svc = new TableService(admin);
            var noPermSvc = new TableService(noReturnUser);

            // 1. Trả một phần món thường có giảm giá 10%: dòng âm đúng giá/giảm/ĐVT/kho, tổng bill khớp tự tính, GIOTRADO ghi, TLUUVET có TraDo
            ServiceOpResult openMain = svc.OpenTable(fx.TableMainId, true);
            fx.CreatedBillIds.Add(openMain.Bill.Id);
            ServiceOpResult added = svc.AddItem(openMain.Bill.Id, fx.TableMainId, fx.ProdNormalId, 5m);
            ServiceOrderLine origLine = added.Bill.Lines.Find(l => l.ProductId == fx.ProdNormalId);
            ServiceOpResult discounted = svc.ChangeLineDiscount(openMain.Bill.Id, fx.TableMainId, origLine.Id, 10m, 0m, false);
            if (discounted.Bill.TileGiamGia != 0m)
                discounted = svc.UpdateBillFinancials(openMain.Bill.Id, fx.TableMainId, 0m, 0m, false, 0m, 0m, false, 0m);

            List<ReturnableItemRow> groups1 = ReturnItemRules.BuildReturnableGroups(discounted.Bill.Lines);
            ReturnableItemRow target1 = groups1.Find(g => g.ProductId == fx.ProdNormalId);
            ReturnItemRules.ApplyReturnQty(target1, 2m);

            // Kiểm rollback toàn phần khi lỗi giữa transaction
            bool caughtRb = false;
            try
            {
                svc.ReturnItems(openMain.Bill.Id, fx.TableMainId, new[] { target1 }, null, delegate { throw new InvalidOperationException("sim-rb"); });
            }
            catch (InvalidOperationException)
            {
                caughtRb = true;
            }
            bool gioNullAfterRb = DbHelper.Read(db, conn => DbHelper.Scalar(conn, null, "SELECT GIOTRADO FROM TDONHANG WHERE ID = @I", "@I", openMain.Bill.Id) == null);
            int linesAfterRb = svc.LoadBill(openMain.Bill.Id).Lines.Count;

            // Thực hiện trả 2/5 món thường (40.000đ, giảm 10% -> dòng âm -72.000đ, còn lại 3 * 40.000 * 0.9 = 108.000đ)
            ServiceOpResult ret1 = svc.ReturnItems(openMain.Bill.Id, fx.TableMainId, new[] { target1 });
            ServiceOrderHeader billAfter1 = svc.LoadBill(openMain.Bill.Id);
            ServiceOrderLine negLine1 = billAfter1.Lines.Find(l => l.ProductId == fx.ProdNormalId && l.Quantity < 0m);
            bool gioTraDoWritten = DbHelper.Read(db, conn => DbHelper.Scalar(conn, null, "SELECT GIOTRADO FROM TDONHANG WHERE ID = @I", "@I", openMain.Bill.Id) != null);
            string expectedNote = ReturnItemRules.FormatReturnLogNote(target1.ItemName, 2m, 40000m);
            string actualLogNote = DbHelper.Read(db, conn => DbHelper.Str(DbHelper.Scalar(conn, null,
                "SELECT FIRST 1 NOTE FROM TLUUVET WHERE SODONHANG = @I AND PHANLOAI = @K AND CHUCNANG = @C ORDER BY TIMECREATED DESC",
                "@I", openMain.Bill.Id, "@K", (int)ActivityKind.TraDo, "@C", ActivityConstants.FuncSuDungDichVu))) ?? "";

            bool part1Ok = caughtRb && gioNullAfterRb && linesAfterRb == 1
                && ret1.Ok && negLine1 != null
                && negLine1.Quantity == -2m
                && negLine1.UnitPrice == 40000m
                && negLine1.DiscountRate == 10m
                && negLine1.Amount == -72000m
                && negLine1.UnitId == fx.UnitId
                && negLine1.WarehouseId == fx.WarehouseId
                && negLine1.Note == "Trả đồ"
                && billAfter1.TienHang == 108000m
                && billAfter1.TongCong == 108000m
                && gioTraDoWritten
                && actualLogNote == expectedNote;

            Check("POS Cảm ứng Kiểm đồ: trả một phần món thường sinh dòng âm đúng giá/giảm/ĐVT/kho, tổng hóa đơn đúng, ghi GIOTRADO, có lưu vết TraDo và rollback sạch",
                part1Ok,
                "ok=" + ret1.Ok + ", th=" + billAfter1.TienHang + ", tc=" + billAfter1.TongCong + ", gio=" + gioTraDoWritten + ", log=" + OneLine(actualLogNote));

            // 2. Trả lần hai không vượt phần còn lại (còn 3: thử trả 4 bằng dữ liệu cũ OrderQty=5 phải chặn; trả 3 thì qua; trả thêm 1 bị chặn)
            var staleOver = new ReturnableItemRow
            {
                GroupKey = target1.GroupKey,
                ProductId = target1.ProductId,
                ProductTypeId = target1.ProductTypeId,
                ItemName = target1.ItemName,
                UnitId = target1.UnitId,
                WarehouseId = target1.WarehouseId,
                UnitPrice = target1.UnitPrice,
                DiscountRate = target1.DiscountRate,
                OrderQty = 5m,
                ReturnQty = 4m
            };
            ServiceOpResult overRes = svc.ReturnItems(openMain.Bill.Id, fx.TableMainId, new[] { staleOver });
            ServiceOrderHeader afterOver = svc.LoadBill(openMain.Bill.Id);

            List<ReturnableItemRow> groups2 = ReturnItemRules.BuildReturnableGroups(afterOver.Lines);
            ReturnableItemRow target2 = groups2.Find(g => g.ProductId == fx.ProdNormalId);
            bool remainingIs3 = target2 != null && target2.OrderQty == 3m;
            ReturnItemRules.ApplyReturnQty(target2, 3m);
            ServiceOpResult ret2 = svc.ReturnItems(openMain.Bill.Id, fx.TableMainId, new[] { target2 });
            ServiceOrderHeader afterRet2 = svc.LoadBill(openMain.Bill.Id);

            var zeroLeftOver = new ReturnableItemRow { GroupKey = target1.GroupKey, ProductId = target1.ProductId, UnitPrice = 40000m, DiscountRate = 10m, UnitId = fx.UnitId, ReturnQty = 1m };
            ServiceOpResult afterZeroRes = svc.ReturnItems(openMain.Bill.Id, fx.TableMainId, new[] { zeroLeftOver });

            Check("POS Cảm ứng Kiểm đồ: trả lần hai tính lại SL còn lại trong transaction, chặn vượt phần còn lại (chống bấm đôi/hai máy) và cho trả hết phần còn lại",
                !overRes.Ok && overRes.ErrorMessage == ReturnItemRules.FormatReturnQtyExceeded(4m, 3m)
                && afterOver.Lines.Count == 2 && afterOver.TongCong == 108000m
                && remainingIs3 && ret2.Ok && afterRet2.TongCong == 0m
                && !afterZeroRes.Ok && afterZeroRes.ErrorMessage == ReturnItemRules.FormatReturnQtyExceeded(1m, 0m),
                "overErr=" + OneLine(overRes.ErrorMessage) + ", rem3=" + remainingIs3 + ", ret2Tc=" + afterRet2.TongCong);

            // 3. Trả combo sinh dòng cha âm và dòng vật tư con âm đúng định lượng DDINHLUONG
            ServiceOpResult openCombo = svc.OpenTable(fx.TableComboId, true);
            fx.CreatedBillIds.Add(openCombo.Bill.Id);
            ServiceOpResult addCombo = svc.AddItem(openCombo.Bill.Id, fx.TableComboId, fx.ProdComboId, 3m);
            if (addCombo.Bill.TileGiamGia != 0m)
                addCombo = svc.UpdateBillFinancials(openCombo.Bill.Id, fx.TableComboId, 0m, 0m, false, 0m, 0m, false, 0m);

            List<ReturnableItemRow> comboGroups = ReturnItemRules.BuildReturnableGroups(addCombo.Bill.Lines);
            bool onlyParentInGroups = comboGroups.Count == 1 && comboGroups[0].ProductId == fx.ProdComboId && comboGroups[0].OrderQty == 3m;
            ReturnItemRules.ApplyReturnQty(comboGroups[0], 1m);
            ServiceOpResult retCombo = svc.ReturnItems(openCombo.Bill.Id, fx.TableComboId, new[] { comboGroups[0] });
            ServiceOrderHeader comboAfter = svc.LoadBill(openCombo.Bill.Id);
            ServiceOrderLine retParent = comboAfter.Lines.Find(l => l.ProductId == fx.ProdComboId && l.Quantity < 0m);
            List<ServiceOrderLine> retChildren = retParent == null
                ? new List<ServiceOrderLine>()
                : comboAfter.Lines.FindAll(l => string.Equals(l.ComboParentId, retParent.ComboId, StringComparison.Ordinal));
            ServiceOrderLine childA = retChildren.Find(l => l.ProductId == fx.ProdMatAId);
            ServiceOrderLine childB = retChildren.Find(l => l.ProductId == fx.ProdMatBId);

            Check("POS Cảm ứng Kiểm đồ: trả combo sinh dòng cha âm và dòng vật tư con âm đúng định lượng (2x MatA, 1x MatB), tổng hóa đơn giảm đúng",
                onlyParentInGroups && retCombo.Ok && retParent != null
                && retParent.Quantity == -1m && retParent.UnitPrice == 100000m && retParent.Amount == -100000m
                && retChildren.Count == 2
                && childA != null && childA.Quantity == -2m && childA.ComboQty == 2m && childA.Amount == 0m
                && childB != null && childB.Quantity == -1m && childB.ComboQty == 1m && childB.Amount == 0m
                && comboAfter.TienHang == 200000m && comboAfter.TongCong == 200000m,
                "grp=" + onlyParentInGroups + ", ch=" + retChildren.Count + ", tc=" + comboAfter.TongCong);

            // 4. Thiếu quyền FuncXoaGiamMon bị chặn ở Service, không ghi gì vào DB
            ServiceOpResult openPerm = svc.OpenTable(fx.TablePermId, true);
            fx.CreatedBillIds.Add(openPerm.Bill.Id);
            ServiceOpResult addPerm = svc.AddItem(openPerm.Bill.Id, fx.TablePermId, fx.ProdNormalId, 2m);
            string digestBeforePerm = BuildBillDigest(addPerm.Bill);
            List<ReturnableItemRow> permGroups = ReturnItemRules.BuildReturnableGroups(addPerm.Bill.Lines);
            ReturnItemRules.ApplyReturnQty(permGroups[0], 1m);

            ServiceOpResult deniedRes = noPermSvc.ReturnItems(openPerm.Bill.Id, fx.TablePermId, permGroups);
            string digestAfterDeny = BuildBillDigest(svc.LoadBill(openPerm.Bill.Id));
            bool gioNullAfterDeny = DbHelper.Read(db, conn => DbHelper.Scalar(conn, null, "SELECT GIOTRADO FROM TDONHANG WHERE ID = @I", "@I", openPerm.Bill.Id) == null);
            int logAfterDeny = DbHelper.Read(db, conn => DbHelper.Int(DbHelper.Scalar(conn, null,
                "SELECT COUNT(*) FROM TLUUVET WHERE SODONHANG = @I AND PHANLOAI = @K", "@I", openPerm.Bill.Id, "@K", (int)ActivityKind.TraDo)));

            Check("POS Cảm ứng Kiểm đồ: thiếu quyền FuncXoaGiamMon trả NeedsReLogin và không ghi dòng âm/GIOTRADO/lưu vết",
                !deniedRes.Ok && deniedRes.NeedsReLogin && deniedRes.RequiredFunctionId == ServiceOrderConstants.FuncXoaGiamMon
                && digestBeforePerm == digestAfterDeny && gioNullAfterDeny && logAfterDeny == 0,
                "relogin=" + deniedRes.NeedsReLogin + ", gioNull=" + gioNullAfterDeny + ", logs=" + logAfterDeny);

            // 5. Hóa đơn đã thanh toán và hóa đơn đã hủy đều bị từ chối, không ghi gì
            ServiceOpResult openPaid = svc.OpenTable(fx.TablePaidId, true);
            fx.CreatedBillIds.Add(openPaid.Bill.Id);
            ServiceOpResult addPaid = svc.AddItem(openPaid.Bill.Id, fx.TablePaidId, fx.ProdNormalId, 2m);
            List<ReturnableItemRow> paidGroups = ReturnItemRules.BuildReturnableGroups(addPaid.Bill.Lines);
            ReturnItemRules.ApplyReturnQty(paidGroups[0], 1m);

            PaymentExecutionResult payRes = svc.ExecutePayment(new PaymentRequest
            {
                PrimaryBillId = openPaid.Bill.Id,
                PrimaryTableId = fx.TablePaidId,
                CashTendered = addPaid.Bill.TongCong,
                ConfirmDateTransfer = true
            });
            ServiceOpResult retOnPaid = svc.ReturnItems(openPaid.Bill.Id, fx.TablePaidId, paidGroups);
            int negOnPaid = DbHelper.Read(db, conn => DbHelper.Int(DbHelper.Scalar(conn, null,
                "SELECT COUNT(*) FROM TDONHANGCHITIET WHERE TDONHANGID = @I AND SLXUAT < 0", "@I", openPaid.Bill.Id)));
            bool gioNullOnPaid = DbHelper.Read(db, conn => DbHelper.Scalar(conn, null, "SELECT GIOTRADO FROM TDONHANG WHERE ID = @I", "@I", openPaid.Bill.Id) == null);

            ServiceOpResult openCan = svc.OpenTable(fx.TableCancelId, true);
            fx.CreatedBillIds.Add(openCan.Bill.Id);
            ServiceOpResult addCan = svc.AddItem(openCan.Bill.Id, fx.TableCancelId, fx.ProdNormalId, 1m);
            List<ReturnableItemRow> canGroups = ReturnItemRules.BuildReturnableGroups(addCan.Bill.Lines);
            ReturnItemRules.ApplyReturnQty(canGroups[0], 1m);
            TableTransferResult cancelRes = svc.CancelBill(new CancelBillRequest { BillId = openCan.Bill.Id, TableId = fx.TableCancelId, Reason = "Huy test" });
            if (cancelRes.Ok && !string.IsNullOrEmpty(cancelRes.CancelledBillHuyId))
                fx.CreatedCancelIds.Add(cancelRes.CancelledBillHuyId);
            ServiceOpResult retOnCancelled = svc.ReturnItems(openCan.Bill.Id, fx.TableCancelId, canGroups);

            Check("POS Cảm ứng Kiểm đồ: hóa đơn đã thanh toán hoặc đã hủy bị từ chối và không ghi dòng âm hay GIOTRADO",
                payRes.Ok && !retOnPaid.Ok && negOnPaid == 0 && gioNullOnPaid
                && cancelRes.Ok && !retOnCancelled.Ok,
                "pay=" + payRes.Ok + ", retPaidErr=" + OneLine(retOnPaid.ErrorMessage) + ", retCanErr=" + OneLine(retOnCancelled.ErrorMessage));
        }

        private static void TouchPosReturnNegativeLineAndGuardTests(string db, UserSession admin, TouchReturnFixture fx)
        {
            var svc = new TableService(admin);
            ServiceOpResult openNeg = svc.OpenTable(fx.TableNegId, true);
            fx.CreatedBillIds.Add(openNeg.Bill.Id);
            ServiceOpResult openDst = svc.OpenTable(fx.TableTransferDstId, true);
            fx.CreatedBillIds.Add(openDst.Bill.Id);
            svc.AddItem(openDst.Bill.Id, fx.TableTransferDstId, fx.ProdNormalId, 1m);

            ServiceOpResult added = svc.AddItem(openNeg.Bill.Id, fx.TableNegId, fx.ProdNormalId, 3m);
            List<ReturnableItemRow> groups = ReturnItemRules.BuildReturnableGroups(added.Bill.Lines);
            ReturnItemRules.ApplyReturnQty(groups[0], 1m);
            svc.ReturnItems(openNeg.Bill.Id, fx.TableNegId, groups);

            // Gọi thêm cùng món (kể cả trùng ghi chú "Trả đồ") KHÔNG được cộng dồn vào dòng âm -1
            svc.AddItem(openNeg.Bill.Id, fx.TableNegId, fx.ProdNormalId, 1m, null, null, null, "Trả đồ");
            ServiceOrderHeader afterAddMore = svc.LoadBill(openNeg.Bill.Id);
            ServiceOrderLine negLine = afterAddMore.Lines.Find(l => l.ProductId == fx.ProdNormalId && l.Quantity < 0m);
            ServiceOrderLine posNoteLine = afterAddMore.Lines.Find(l => l.ProductId == fx.ProdNormalId && l.Quantity == 1m && l.Note == "Trả đồ");
            bool noMergeIntoNegative = negLine != null && negLine.Quantity == -1m && posNoteLine != null && afterAddMore.Lines.Count == 3;

            // Mọi thao tác sửa/xóa/đổi giá/giảm giá/chuyển món trên dòng âm đều bị chặn ở TableService
            string digestBefore = BuildBillDigest(afterAddMore);
            ServiceOpResult blkInc = svc.IncreaseLineQty(openNeg.Bill.Id, fx.TableNegId, negLine.Id, 1m);
            ServiceOpResult blkDec = svc.ReduceLineQty(openNeg.Bill.Id, fx.TableNegId, negLine.Id, 1m, true);
            ServiceOpResult blkSet = svc.SetLineQty(openNeg.Bill.Id, fx.TableNegId, negLine.Id, 2m);
            ServiceOpResult blkDel = svc.DeleteLine(openNeg.Bill.Id, fx.TableNegId, negLine.Id, "");
            ServiceOpResult blkPrice = svc.ChangeLinePrice(openNeg.Bill.Id, fx.TableNegId, negLine.Id, 10000m);
            ServiceOpResult blkDisc = svc.ChangeLineDiscount(openNeg.Bill.Id, fx.TableNegId, negLine.Id, 20m, 0m, false);
            TableTransferResult blkTrans = svc.TransferItem(new TransferItemRequest
            {
                SourceBillId = openNeg.Bill.Id,
                SourceTableId = fx.TableNegId,
                TargetTableId = fx.TableTransferDstId,
                LineId = negLine.Id
            });
            string digestAfter = BuildBillDigest(svc.LoadBill(openNeg.Bill.Id));

            bool allBlocked = !blkInc.Ok && blkInc.ErrorMessage == ServiceOrderConstants.NegativeReturnLineEditBlocked
                && !blkDec.Ok && blkDec.ErrorMessage == ServiceOrderConstants.NegativeReturnLineEditBlocked
                && !blkSet.Ok && blkSet.ErrorMessage == ServiceOrderConstants.NegativeReturnLineEditBlocked
                && !blkDel.Ok && blkDel.ErrorMessage == ServiceOrderConstants.NegativeReturnLineEditBlocked
                && !blkPrice.Ok && blkPrice.ErrorMessage == ServiceOrderConstants.NegativeReturnLineEditBlocked
                && !blkDisc.Ok && blkDisc.ErrorMessage == ServiceOrderConstants.NegativeReturnLineEditBlocked
                && !blkTrans.Ok && blkTrans.ErrorMessage == ServiceOrderConstants.NegativeReturnLineEditBlocked
                && digestBefore == digestAfter;

            Check("POS Cảm ứng Kiểm đồ: gọi thêm món không cộng dồn vào dòng âm; chặn mọi thao tác sửa/xóa/chuyển trên dòng âm ở TableService",
                noMergeIntoNegative && allBlocked,
                "noMerge=" + noMergeIntoNegative + ", blk=" + allBlocked);
        }

        private static TouchReturnFixture SeedTouchReturnFixture(string db)
        {
            var fx = new TouchReturnFixture { Tag = DbHelper.NewId().Substring(0, 6) };
            DateTime now = new InvoiceNumberRepository(db).GetServerTimestamp();

            DbHelper.InTransaction(db, (conn, tx) =>
            {
                fx.StoreId = DbHelper.Str(DbHelper.Scalar(conn, tx, "SELECT FIRST 1 ID FROM DCUAHANG WHERE STATUS = 30 ORDER BY NAME"));
                fx.UnitId = DbHelper.Str(DbHelper.Scalar(conn, tx, "SELECT FIRST 1 ID FROM DDONVITINH WHERE STATUS = 30 ORDER BY NAME"));

                fx.WarehouseId = DbHelper.NewId();
                DbHelper.Exec(conn, tx,
                    "INSERT INTO DKHOHANG (ID, NAME, STATUS, DCUAHANGID, USERCREATEDID, TIMECREATED) VALUES (@I, @N, 30, @S, 'selftest', @T)",
                    "@I", fx.WarehouseId, "@N", "KHO KD " + fx.Tag, "@S", fx.StoreId, "@T", now);

                fx.AreaId = DbHelper.NewId();
                DbHelper.Exec(conn, tx,
                    "INSERT INTO DKHUVUC (ID, NAME, DKHOHANGID, DGIAMATHANGID, CACHTINHGIO, TABHIENTHI, STATUS, PARENTID, PARENTDIR, SORTORDER, USERCREATEDID, TIMECREATED) " +
                    "VALUES (@I, @N, @W, '1', 1, 0, 30, '', '', 'ZZKD1', 'selftest', @T)",
                    "@I", fx.AreaId, "@N", "KV KD " + fx.Tag, "@W", fx.WarehouseId, "@T", now);

                fx.TableMainId = InsertTestTable(conn, tx, "KD-B1-" + fx.Tag, fx.AreaId, 0, now);
                fx.TableComboId = InsertTestTable(conn, tx, "KD-B2-" + fx.Tag, fx.AreaId, 0, now);
                fx.TablePaidId = InsertTestTable(conn, tx, "KD-B3-" + fx.Tag, fx.AreaId, 0, now);
                fx.TableCancelId = InsertTestTable(conn, tx, "KD-B4-" + fx.Tag, fx.AreaId, 0, now);
                fx.TablePermId = InsertTestTable(conn, tx, "KD-B5-" + fx.Tag, fx.AreaId, 0, now);
                fx.TableNegId = InsertTestTable(conn, tx, "KD-B6-" + fx.Tag, fx.AreaId, 0, now);
                fx.TableTransferDstId = InsertTestTable(conn, tx, "KD-B7-" + fx.Tag, fx.AreaId, 0, now);

                fx.GroupId = DbHelper.NewId();
                DbHelper.Exec(conn, tx,
                    "INSERT INTO DNHOMMATHANG (ID, NAME, CODE, DLOAIDOID, PARENTID, PARENTDIR, SORTORDER, STATUS, USERCREATEDID, TIMECREATED) " +
                    "VALUES (@I, @N, '', '1', '', '', 'ZZKD1', 30, 'selftest', @T)",
                    "@I", fx.GroupId, "@N", "Nhom KD " + fx.Tag, "@T", now);

                fx.ProdNormalId = InsertTouchProduct(conn, tx, "KD Trà Đào " + fx.Tag, fx.GroupId, fx.UnitId, "0", 40000m, 40000m, 0, 0, null, now);
                fx.ProdMatAId = InsertTouchProduct(conn, tx, "KD Bánh Ngọt " + fx.Tag, fx.GroupId, fx.UnitId, "0", 25000m, 25000m, 0, 0, null, now);
                fx.ProdMatBId = InsertTouchProduct(conn, tx, "KD Nước Ép " + fx.Tag, fx.GroupId, fx.UnitId, "0", 30000m, 30000m, 0, 0, null, now);
                fx.ProdComboId = InsertTouchProduct(conn, tx, "KD Combo Đôi " + fx.Tag, fx.GroupId, fx.UnitId, ProductRules.TypeCombo, 100000m, 100000m, 0, 0, null, now);

                DbHelper.Exec(conn, tx,
                    "INSERT INTO DDINHLUONG (ID, STATUS, USERCREATEDID, TIMECREATED, DMATHANGID, SOLUONG, DVATTUID) VALUES (@I, 30, 'selftest', @T, @P, 2, @M)",
                    "@I", DbHelper.NewId(), "@T", now, "@P", fx.ProdComboId, "@M", fx.ProdMatAId);
                DbHelper.Exec(conn, tx,
                    "INSERT INTO DDINHLUONG (ID, STATUS, USERCREATEDID, TIMECREATED, DMATHANGID, SOLUONG, DVATTUID) VALUES (@I, 30, 'selftest', @T, @P, 1, @M)",
                    "@I", DbHelper.NewId(), "@T", now, "@P", fx.ProdComboId, "@M", fx.ProdMatBId);

                fx.StockOrderId = DbHelper.NewId();
                DbHelper.Exec(conn, tx,
                    "INSERT INTO TDONHANG (ID, NAME, LOAI, STATUS, DATHANHTOAN, NGAY, DKHONHAPID, DCUAHANGID, USERCREATEDID, TIMECREATED) " +
                    "VALUES (@I, @N, 97, 30, 0, @D, @W, @S, 'selftest', @T)",
                    "@I", fx.StockOrderId, "@N", "TONDAU-KD-" + fx.Tag, "@D", now.Date, "@W", fx.WarehouseId, "@S", fx.StoreId, "@T", now);
                InsertOpeningStockLine(conn, tx, fx.StockOrderId, fx.ProdNormalId, fx.UnitId, fx.WarehouseId, 200m, now);
                InsertOpeningStockLine(conn, tx, fx.StockOrderId, fx.ProdMatAId, fx.UnitId, fx.WarehouseId, 200m, now);
                InsertOpeningStockLine(conn, tx, fx.StockOrderId, fx.ProdMatBId, fx.UnitId, fx.WarehouseId, 200m, now);
            });

            return fx;
        }

        private static void CleanupTouchReturnFixture(string db, TouchReturnFixture fx)
        {
            if (fx == null)
                return;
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
                if (fx.ProdComboId != null)
                    BookingExec(db, "DELETE FROM DDINHLUONG WHERE DMATHANGID = @I", "@I", fx.ProdComboId);
                foreach (string pid in new[] { fx.ProdNormalId, fx.ProdComboId, fx.ProdMatAId, fx.ProdMatBId })
                    if (pid != null) BookingExec(db, "DELETE FROM DMATHANG WHERE ID = @I", "@I", pid);
                if (fx.GroupId != null)
                    BookingExec(db, "DELETE FROM DNHOMMATHANG WHERE ID = @I", "@I", fx.GroupId);
                foreach (string tid in new[]
                {
                    fx.TableMainId, fx.TableComboId, fx.TablePaidId, fx.TableCancelId,
                    fx.TablePermId, fx.TableNegId, fx.TableTransferDstId
                })
                    if (tid != null) BookingExec(db, "DELETE FROM DBAN WHERE ID = @I", "@I", tid);
                if (fx.AreaId != null)
                    BookingExec(db, "DELETE FROM DKHUVUC WHERE ID = @I", "@I", fx.AreaId);
                if (fx.WarehouseId != null)
                    BookingExec(db, "DELETE FROM DKHOHANG WHERE ID = @I", "@I", fx.WarehouseId);
            }
            catch
            {
            }
        }
    }
}
