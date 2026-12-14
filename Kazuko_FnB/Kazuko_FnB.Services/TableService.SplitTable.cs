using System;
using System.Collections.Generic;
using System.Text;
using FirebirdSql.Data.FirebirdClient;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Services
{
    public sealed partial class TableService
    {
        /// <summary>
        /// Tách bàn (docs/specs/tach-ban.md §3): chuyển nhiều dòng món (một phần hoặc cả dòng) sang bàn đích trong MỘT transaction.
        /// - Đích có bill: món cộng vào bill đích; đích trống: mở bill mới (số bill mới, khách hàng và % phí dịch vụ, thuế suất của bill gốc,
        ///   không có giảm giá bill), món giữ đơn giá dòng gốc.
        /// - Tách hết: đích trống → Chuyển bàn, đích có khách → Gộp bàn (dùng nguyên hàm có sẵn); bill gốc có tạm ứng thì chặn.
        /// - Giảm giá bill ở lại bill gốc; giảm tiền cố định lớn hơn tiền hàng còn lại thì chặn.
        /// - In bếp, tính lại khuyến mại/tổng, lưu vết như Chuyển mặt hàng. Quyền Chuyển mặt hàng sang hóa đơn khác.
        /// </summary>
        public TableTransferResult SplitTable(SplitTableRequest req, UserSession overrideSession = null)
        {
            if (req == null || string.IsNullOrEmpty(req.SourceBillId) || string.IsNullOrEmpty(req.SourceTableId))
                return TableTransferResult.Fail(ServiceOrderConstants.SelectTableFirst);
            if (string.IsNullOrEmpty(req.TargetTableId) || string.Equals(req.SourceTableId, req.TargetTableId, StringComparison.Ordinal))
                return TableTransferResult.Fail(ServiceTransferConstants.ChooseDifferentTable);
            List<SplitLinePick> picks = TableSplitRules.Normalize(req.Lines);
            if (picks.Count == 0)
                return TableTransferResult.Fail(SplitTableText.NothingSelected);

            UserSession actor = overrideSession ?? _session;
            if (!HasFunction(actor, ServiceOrderConstants.FuncChuyenMatHang))
                return TableTransferResult.ReLogin(ServiceOrderConstants.FuncChuyenMatHang);
            if (!IsReducePasswordAccepted(req.ReducePassword))
                return TableTransferResult.Fail(ServiceOrderConstants.WrongReducePassword);

            ServiceOrderHeader preSrc = LoadBill(req.SourceBillId);
            if (preSrc == null)
                return TableTransferResult.Fail(ServiceTransferConstants.TableAlreadyPaidBlocked);
            if (!string.IsNullOrEmpty(preSrc.GroupGuid))
                return TableTransferResult.Fail(SplitTableText.GroupBlocked);
            if (TableSplitRules.IsSplitAll(preSrc, picks))
                return SplitAll(req, preSrc, actor);

            return SplitPartial(req, picks, actor);
        }

        private TableTransferResult SplitAll(SplitTableRequest req, ServiceOrderHeader src, UserSession actor)
        {
            bool includeAdvance = SystemConfig.SuDungChucNangTamUngTrongDonHang;
            decimal deposit = DbHelper.Read(_databasePath, conn => ServicePaymentRepository.GetDepositIn(conn, null, src.Id, src.BookingId, includeAdvance));
            if (deposit > 0m)
                return TableTransferResult.Fail(SplitTableText.DepositBlocksSplitAll);

            ServiceTableInfo dst = _repo.LoadTable(req.TargetTableId, actor.UserName);
            if (dst == null)
                return TableTransferResult.Fail("Bàn không còn tồn tại.");
            if (string.IsNullOrEmpty(dst.ActiveBillId))
            {
                return MoveTable(new MoveTableRequest
                {
                    SourceBillId = req.SourceBillId,
                    SourceTableId = req.SourceTableId,
                    TargetTableId = req.TargetTableId,
                    TestHookBeforeCommit = req.TestHookBeforeCommit
                }, actor);
            }
            return MergeTable(new MergeTableRequest
            {
                SourceBillId = req.SourceBillId,
                SourceTableId = req.SourceTableId,
                TargetTableId = req.TargetTableId
            }, actor);
        }

        private TableTransferResult SplitPartial(SplitTableRequest req, List<SplitLinePick> picks, UserSession actor)
        {
            bool checkLock = SystemConfig.HeThongChayNhieuMayTram;
            bool allowAfterTemp = SystemConfig.ChoPhepThayDoiHoaDonSauKhiInTamTinh;
            decimal roundStep = SystemConfig.LamTronTien;
            bool kitchenEnabled = SystemConfig.SuDungChucNangInXuongBep;
            bool inFood = SystemConfig.InDoAn, inDrink = SystemConfig.InDoUong, inService = SystemConfig.InDichVu, inOther = SystemConfig.InDoKhac;
            InvoiceCycleMode cycleMode = InvoiceNumberFormat.NormalizeMode(SystemConfig.SoHoaDonQuayVongTheo);
            int shiftMinutes = SystemConfig.TuDongDoiGioVaoVeTruoc;

            TableTransferResult outcome = null;
            ServiceTableInfo kdsDstTable = null;
            string kdsDstBillName = null;
            var kdsMovedItems = new List<KdsItemTransferRequest>();
            TransferRepo().RunInTransaction((conn, tx) =>
            {
                int srcTempPrint;
                if (!ServiceOrderRepository.IsBillEditableIn(conn, tx, req.SourceBillId, req.SourceTableId, out srcTempPrint))
                {
                    outcome = TableTransferResult.Fail(ServiceTransferConstants.TableAlreadyPaidBlocked);
                    return;
                }
                if (srcTempPrint > 0 && !allowAfterTemp)
                {
                    outcome = TableTransferResult.Fail(ServiceTransferConstants.TableTempPrintedBlocked);
                    return;
                }

                ServiceTableInfo srcTable = ServiceTransferRepository.LoadTableIn(conn, tx, req.SourceTableId);
                ServiceTableInfo dstTable = ServiceTransferRepository.LoadTableIn(conn, tx, req.TargetTableId);
                if (srcTable == null || dstTable == null)
                {
                    outcome = TableTransferResult.Fail("Bàn không còn tồn tại.");
                    return;
                }
                if (checkLock)
                {
                    string holder;
                    foreach (ServiceTableInfo t in new[] { srcTable, dstTable })
                    {
                        if (ServiceOrderRepository.IsTableLockedByOtherIn(conn, tx, t.Id, actor.UserName, out holder))
                        {
                            outcome = TableTransferResult.Fail(ServiceTransferConstants.TableLockedBy(t.Name, holder));
                            return;
                        }
                    }
                }

                ServiceOrderHeader srcBill = ServiceOrderRepository.LoadBillIn(conn, tx, req.SourceBillId);
                if (srcBill == null || srcBill.PaidFlag != 0)
                {
                    outcome = TableTransferResult.Fail(ServiceTransferConstants.TableAlreadyPaidBlocked);
                    return;
                }
                if (!string.IsNullOrEmpty(srcBill.GroupGuid))
                {
                    outcome = TableTransferResult.Fail(SplitTableText.GroupBlocked);
                    return;
                }

                // Kiểm mọi dòng trước khi ghi: lỗi một dòng thì không đổi gì.
                var lines = new List<ServiceOrderLine>(picks.Count);
                decimal movedAmount = 0m;
                foreach (SplitLinePick p in picks)
                {
                    ServiceOrderLine line = srcBill.Lines.Find(l => string.Equals(l.Id, p.LineId, StringComparison.Ordinal));
                    if (line == null || TableSplitRules.NotSplittableReason(line) != null)
                    {
                        outcome = TableTransferResult.Fail(SplitTableText.LineNotSplittable);
                        return;
                    }
                    if (p.Quantity > line.Quantity)
                    {
                        outcome = TableTransferResult.Fail(ServiceTransferConstants.TransferItemInvalidQty);
                        return;
                    }
                    lines.Add(line);
                    movedAmount += TableSplitRules.MovedAmount(line, p.Quantity);
                }
                if (srcBill.GiamTheoTien && !srcBill.BillDiscountFromPromo && srcBill.TienGiamGia > 0m)
                {
                    decimal remaining = srcBill.TienHang - movedAmount;
                    if (srcBill.TienGiamGia > remaining)
                    {
                        outcome = TableTransferResult.Fail(SplitTableText.FixedDiscountExceeds(srcBill.TienGiamGia, remaining));
                        return;
                    }
                }

                DateTime now = InvoiceNumberRepository.GetServerTimestamp(conn, tx);
                ServiceOrderHeader dstBill;
                if (string.IsNullOrEmpty(dstTable.ActiveBillId))
                {
                    dstBill = OpenSplitTargetBillIn(conn, tx, srcBill, dstTable, cycleMode, shiftMinutes, actor, now);
                }
                else
                {
                    int dstTempPrint;
                    if (!ServiceOrderRepository.IsBillEditableIn(conn, tx, dstTable.ActiveBillId, dstTable.Id, out dstTempPrint))
                    {
                        outcome = TableTransferResult.Fail(ServiceTransferConstants.TableAlreadyPaidBlocked);
                        return;
                    }
                    if (dstTempPrint > 0 && !allowAfterTemp)
                    {
                        outcome = TableTransferResult.Fail(ServiceTransferConstants.TableTempPrintedBlocked);
                        return;
                    }
                    dstBill = ServiceOrderRepository.LoadBillIn(conn, tx, dstTable.ActiveBillId);
                    if (dstBill == null || dstBill.PaidFlag != 0)
                    {
                        outcome = TableTransferResult.Fail(ServiceTransferConstants.TableAlreadyPaidBlocked);
                        return;
                    }
                }

                var summary = new StringBuilder();
                for (int i = 0; i < lines.Count; i++)
                {
                    ServiceOrderLine line = lines[i];
                    decimal moveQty = picks[i].Quantity;
                    bool moveAll = moveQty == line.Quantity;
                    decimal remainingQty = line.Quantity - moveQty;
                    List<ServiceOrderLine> children = string.IsNullOrEmpty(line.ComboId)
                        ? new List<ServiceOrderLine>()
                        : srcBill.Lines.FindAll(l => string.Equals(l.ComboParentId, line.ComboId, StringComparison.Ordinal));

                    AdjustKitchenTransferForLineIn(conn, tx, srcBill.Id, dstBill.Id, line, children,
                        remainingQty, moveQty, kitchenEnabled, inFood, inDrink, inService, inOther, actor.UserId, now);
                    if (moveAll)
                        ServiceTransferRepository.MoveSingleLineAndComboChildrenIn(conn, tx, srcBill.Id, dstBill.Id, line.Id, line.ComboId, actor.UserId, now);
                    else
                        SplitLineToTargetIn(conn, tx, srcBill.Id, dstBill.Id, line, children, remainingQty, moveQty, actor.UserId, now);

                    if (summary.Length > 0)
                        summary.Append(", ");
                    summary.Append(line.ItemName).Append(" x").Append(moveQty.ToString("0.###"));
                    AddKdsItems(kdsMovedItems, line, children, moveQty);
                }

                ServiceOrderHeader freshSrc = ServiceOrderRepository.LoadBillIn(conn, tx, srcBill.Id);
                ServiceOrderHeader freshDst = ServiceOrderRepository.LoadBillIn(conn, tx, dstBill.Id);
                ApplyPromotionsAndRecalcIn(conn, tx, freshSrc, roundStep, now, SystemConfig.ChoPhepAmKho, actor.UserId);
                ApplyPromotionsAndRecalcIn(conn, tx, freshDst, roundStep, now, SystemConfig.ChoPhepAmKho, actor.UserId);

                string note = string.Format("Tách bàn từ {0} sang {1}: {2}", srcTable.Name, dstTable.Name, summary);
                _activityLogger.WriteBatch(conn, tx, new[]
                {
                    SplitLog(srcBill.Id, srcTable.Name, note, actor, now),
                    SplitLog(dstBill.Id, dstTable.Name, note, actor, now)
                });

                if (req.TestHookBeforeCommit != null)
                    req.TestHookBeforeCommit();

                ServiceOrderHeader outSrc = ServiceOrderRepository.LoadBillIn(conn, tx, srcBill.Id);
                ServiceOrderHeader outDst = ServiceOrderRepository.LoadBillIn(conn, tx, dstBill.Id);
                PopulatePromotionLabelsIn(conn, tx, outSrc, roundStep);
                PopulatePromotionLabelsIn(conn, tx, outDst, roundStep);
                kdsDstTable = dstTable;
                kdsDstBillName = dstBill.Name;
                outcome = new TableTransferResult
                {
                    Ok = true,
                    SourceBillId = srcBill.Id,
                    TargetBillId = dstBill.Id,
                    TargetTableId = dstTable.Id,
                    SourceBill = outSrc,
                    TargetBill = outDst
                };
            });

            if (outcome != null && outcome.Ok && kdsMovedItems.Count > 0 && kdsDstTable != null)
            {
                KdsService.TryTransferTableItems(_databasePath, outcome.SourceBillId, outcome.TargetBillId,
                    kdsDstBillName, kdsDstTable.Name, kdsDstTable.AreaName, kdsMovedItems);
            }
            return outcome ?? TableTransferResult.Fail("Không thể tách bàn.");
        }

        /// <summary>Mở bill mới trên bàn đích trống (đúng đường số bill của Mở bàn); chép khách hàng, % phí dịch vụ, thuế suất.</summary>
        private static ServiceOrderHeader OpenSplitTargetBillIn(
            FbConnection conn, FbTransaction tx, ServiceOrderHeader src, ServiceTableInfo dstTable,
            InvoiceCycleMode cycleMode, int shiftMinutes, UserSession actor, DateTime now)
        {
            int soHd;
            string billName;
            InvoiceNumberRepository.AllocateNextInTransaction(conn, tx, cycleMode, now.Date, actor.UserId, out soHd, out billName);
            var header = new ServiceOrderHeader
            {
                Id = DbHelper.NewId(),
                Name = billName,
                SoHd = soHd,
                Ngay = now.Date,
                BatDau = OrderCalculator.ComputeStartTime(now, shiftMinutes),
                TableId = dstTable.Id,
                TableName = dstTable.Name,
                AreaId = dstTable.AreaId,
                AreaName = dstTable.AreaName,
                WarehouseId = ServiceOrderRepository.ResolveWarehouseIdIn(conn, tx, dstTable.AreaWarehouseId),
                PriceLevelId = dstTable.AreaPriceLevelId,
                StoreId = src.StoreId,
                CustomerId = src.CustomerId,
                GuestCount = 1,
                TileGiamGia = 0m,
                TilePhiDichVu = src.PhiDichVuTheoTien ? 0m : src.TilePhiDichVu,
                TileThue = src.TileThue
            };
            ServiceOrderRepository.InsertBillHeaderIn(conn, tx, header, actor.UserId, now);
            return ServiceOrderRepository.LoadBillIn(conn, tx, header.Id);
        }

        private static void AddKdsItems(List<KdsItemTransferRequest> items, ServiceOrderLine line, List<ServiceOrderLine> children, decimal moveQty)
        {
            if (children.Count == 0)
            {
                items.Add(new KdsItemTransferRequest { ProductId = line.ProductId, ItemName = line.ItemName, UnitName = line.UnitName, Note = line.Note, Quantity = moveQty });
                return;
            }
            foreach (ServiceOrderLine ch in children)
                items.Add(new KdsItemTransferRequest { ProductId = ch.ProductId, ItemName = ch.ItemName, UnitName = ch.UnitName, Note = ch.Note, Quantity = moveQty * ch.ComboQty });
        }

        private static ActivityLogRequest SplitLog(string billId, string tableName, string note, UserSession actor, DateTime now)
        {
            return new ActivityLogRequest
            {
                FunctionName = ActivityConstants.FuncSuDungDichVu,
                Kind = ActivityKind.ChuyenMatHang,
                BillId = billId,
                TableName = tableName,
                Note = note.Length > 255 ? note.Substring(0, 255) : note,
                Account = actor.UserName,
                UserId = actor.UserId,
                Time = now
            };
        }
    }
}
