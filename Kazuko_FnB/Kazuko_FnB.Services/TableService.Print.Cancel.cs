using System;
using System.Collections.Generic;
using FirebirdSql.Data.FirebirdClient;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Services
{
    public sealed partial class TableService
    {
        /// <summary>
        /// Lập kế hoạch in bếp cho hóa đơn đang mở (đã bù trừ trả đồ qua <see cref="KitchenReturnRules.Reconcile"/>);
        /// khi <paramref name="cancelOnly"/> = true chỉ lấy phần hủy ròng qua <see cref="KitchenReturnRules.CancelOnly"/>.
        /// </summary>
        public KitchenPrintPlan BuildKitchenPrintPlan(
            string billId,
            IList<string> installedPrinters,
            string defaultWindowsPrinter,
            bool cancelOnly)
        {
            var plan = new KitchenPrintPlan { BillId = billId };
            if (string.IsNullOrEmpty(billId))
            {
                plan.ErrorMessage = ServiceOrderConstants.SelectTableFirst;
                return plan;
            }

            KitchenPrintSettings settings = ReadKitchenSettings();
            if (!settings.Enabled)
            {
                plan.ErrorMessage = ServicePrintConstants.KitchenFeatureDisabled;
                return plan;
            }

            KitchenStationSnapshot stationSnap = KitchenStationCache.GetSnapshot(_databasePath);
            if (stationSnap.HasError)
            {
                plan.ErrorMessage = stationSnap.LoadError;
                return plan;
            }

            string held = HoldForKitchen(billId);
            if (held != null)
            {
                plan.ErrorMessage = held;
                return plan;
            }

            return PrintRepo().Read(conn =>
            {
                plan.NextPrintSeq = ServicePrintRepository.GetNextKitchenPrintSeqIn(conn, null, billId);
                ServiceOrderHeader bill = ServiceOrderRepository.LoadBillIn(conn, null, billId);
                if (bill == null)
                {
                    plan.ErrorMessage = ServicePrintConstants.BillNotFoundForPrint;
                    return plan;
                }
                if (bill.PaidFlag != 0)
                {
                    plan.ErrorMessage = ServicePrintConstants.KitchenBillAlreadyPaid;
                    return plan;
                }

                plan.BillName = bill.Name ?? "";
                plan.TableName = bill.TableName ?? "";
                plan.AreaId = bill.AreaId ?? "";
                plan.AreaName = bill.AreaName ?? "";

                List<KitchenPendingItem> pending = ComputeReconciledKitchenPendingIn(
                    conn, billId, bill, settings.IncludeUnitPrice);
                if (cancelOnly)
                    pending = KitchenReturnRules.CancelOnly(pending);

                if (pending.Count == 0)
                {
                    plan.NoItemsToPrint = true;
                    plan.ErrorMessage = ServicePrintConstants.KitchenNoItemToPrint;
                    return plan;
                }

                int skipped;
                List<KitchenPrintBatch> batches = KitchenPrintRules.BuildBatches(
                    settings,
                    pending,
                    stationSnap.Stations,
                    stationSnap.ResolveStationId,
                    installedPrinters,
                    out skipped,
                    defaultWindowsPrinter);

                plan.SkippedItemCount = skipped;
                if (batches.Count == 0)
                {
                    if (skipped == 0)
                    {
                        plan.NoItemsToPrint = true;
                        plan.ErrorMessage = ServicePrintConstants.KitchenNoItemToPrint;
                        return plan;
                    }
                    plan.NoStationItems = true;
                    plan.NoItemsToPrint = true;
                    plan.ErrorMessage = ServicePrintConstants.KitchenNoStationItems;
                    return plan;
                }

                plan.Batches = batches;
                plan.Ok = true;
                return plan;
            });
        }

        /// <summary>
        /// Kiểm tra nhẹ hóa đơn có phần hủy món nào chưa báo bếp hay không (không giữ bàn).
        /// Tắt in bếp, hóa đơn không tồn tại hoặc đã thanh toán thì trả false.
        /// </summary>
        public bool HasKitchenCancelPending(string billId)
        {
            if (string.IsNullOrEmpty(billId))
                return false;
            KitchenPrintSettings settings = ReadKitchenSettings();
            if (!settings.Enabled)
                return false;

            List<KitchenPendingItem> cancels = PrintRepo().Read(conn =>
            {
                ServiceOrderHeader bill = ServiceOrderRepository.LoadBillIn(conn, null, billId);
                if (bill == null || bill.PaidFlag != 0)
                    return new List<KitchenPendingItem>();
                List<KitchenPendingItem> reconciled = ComputeReconciledKitchenPendingIn(
                    conn, billId, bill, settings.IncludeUnitPrice);
                return KitchenReturnRules.CancelOnly(reconciled);
            });

            if (cancels.Count == 0)
                return false;

            KitchenStationSnapshot stationSnap = KitchenStationCache.GetSnapshot(_databasePath);
            if (stationSnap.HasError)
                return true;

            for (int i = 0; i < cancels.Count; i++)
            {
                KitchenPendingItem item = cancels[i];
                if (item == null)
                    continue;
                string stationId = stationSnap.ResolveStationId(item.GroupId);
                if (!KitchenStationConstants.IsNoPrintStation(stationId))
                    return true;
            }
            return false;
        }

        /// <summary>Chụp dữ liệu gửi bếp trước khi xóa hóa đơn. Chưa gửi bếp lần nào hoặc tắt in bếp thì trả null.</summary>
        private CancelledBillKitchenSnapshot CaptureKitchenSnapshotIn(
            FbConnection conn, FbTransaction tx, ServiceOrderHeader bill, string tableName)
        {
            if (!ReadKitchenSettings().Enabled)
                return null;
            List<KitchenRawLine> printed = ServicePrintRepository.LoadKitchenPrintedLinesIn(conn, tx, bill.Id);
            if (printed.Count == 0)
                return null;
            return new CancelledBillKitchenSnapshot
            {
                BillName = bill.Name ?? "",
                TableName = tableName ?? "",
                AreaName = bill.AreaName ?? "",
                PrintSeq = ServicePrintRepository.GetNextKitchenPrintSeqIn(conn, tx, bill.Id),
                BillLines = ServicePrintRepository.LoadKitchenBillLinesIn(conn, tx, bill.Id, IsMilkTeaPrint),
                PrintedLines = printed,
                OrderLines = bill.Lines
            };
        }

        /// <summary>
        /// Lập phiếu hủy cho hóa đơn đã hủy: mọi món bếp còn giữ (đã trừ phần trả và giảm báo trước đó), món chưa gửi thì bỏ qua.
        /// Chỉ lấy trạm có in giấy; màn hình bếp đã được xóa món qua <see cref="KdsService.TryCancelTableBill"/>.
        /// </summary>
        public KitchenPrintPlan BuildCancelledBillKitchenPlan(
            CancelledBillKitchenSnapshot snapshot,
            IList<string> installedPrinters,
            string defaultWindowsPrinter)
        {
            var plan = new KitchenPrintPlan { NoItemsToPrint = true };
            KitchenPrintSettings settings = ReadKitchenSettings();
            if (snapshot == null || !settings.Enabled)
                return plan;

            plan.BillName = snapshot.BillName;
            plan.TableName = snapshot.TableName;
            plan.AreaName = snapshot.AreaName;
            plan.NextPrintSeq = snapshot.PrintSeq;

            List<KitchenPendingItem> cancels = KitchenReturnRules.CancelAllSent(
                snapshot.BillLines, snapshot.PrintedLines, settings.IncludeUnitPrice, snapshot.OrderLines);
            if (cancels.Count == 0)
                return plan;

            KitchenStationSnapshot stations = KitchenStationCache.GetSnapshot(_databasePath);
            if (stations.HasError)
            {
                plan.NoItemsToPrint = false;
                plan.ErrorMessage = stations.LoadError;
                return plan;
            }

            int skipped;
            plan.Batches = KitchenPrintRules.BuildBatches(
                settings, cancels, stations.Stations, stations.ResolveStationId,
                installedPrinters, out skipped, defaultWindowsPrinter)
                .FindAll(b => KdsRules.UsesPaper(b.DisplayMode));
            plan.SkippedItemCount = skipped;
            plan.NoItemsToPrint = plan.Batches.Count == 0;
            plan.Ok = plan.Batches.Count > 0;
            return plan;
        }

        private List<KitchenPendingItem> ComputeReconciledKitchenPendingIn(
            FbConnection conn,
            string billId,
            ServiceOrderHeader bill,
            bool includeUnitPrice)
        {
            List<KitchenRawLine> billLines = ServicePrintRepository.LoadKitchenBillLinesIn(conn, null, billId, IsMilkTeaPrint);
            List<KitchenRawLine> printedLines = ServicePrintRepository.LoadKitchenPrintedLinesIn(conn, null, billId);
            List<KitchenPendingItem> rawPending = KitchenPrintRules.ComputePendingItems(
                billLines, printedLines, includeUnitPrice);
            return KitchenReturnRules.Reconcile(
                rawPending,
                printedLines,
                includeUnitPrice,
                bill != null ? bill.Lines : null);
        }
    }
}
