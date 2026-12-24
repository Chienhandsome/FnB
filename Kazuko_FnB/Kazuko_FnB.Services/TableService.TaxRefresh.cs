using System;
using System.Collections.Generic;
using FirebirdSql.Data.FirebirdClient;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Services
{
    public sealed partial class TableService
    {
        // Cùng ngưỡng 10đ với OrderCalculator.LineAndComponentTolerance (hằng private trong OrderCalculator).
        private const decimal TaxRefreshComponentTolerance = 10m;

        /// <summary>
        /// Tính lại và lưu tổng bill đang mở khi thuế suất theo nhóm đổi sau lúc order (Chiến chốt 08/12):
        /// - Bỏ qua bill null, đã thanh toán (PaidFlag != 0) hoặc không còn sửa được trên bàn (<see cref="ServiceOrderRepository.IsBillEditableIn"/>).
        /// - Chỉ ghi lại khi phần lệch nằm ở thuế: TienHang, TienGiamGia, PhiDichVu khớp giá trị đang lưu (lệch tối đa 10đ)
        ///   VÀ TienThue tính lại khác TienThue đang lưu; mọi lệch khác giữ nguyên để ValidateInvoice báo lỗi như cũ.
        /// Trả true nếu đã ghi lại vào CSDL (đồng thời cập nhật tổng trên object <paramref name="bill"/> trong bộ nhớ).
        /// </summary>
        private bool RefreshOpenBillTaxIn(
            FbConnection conn,
            FbTransaction tx,
            ServiceOrderHeader bill,
            decimal roundStep,
            DateTime now)
        {
            return RefreshOpenBillTaxIn(conn, tx, bill, roundStep, now, null);
        }

        private bool RefreshOpenBillTaxIn(
            FbConnection conn,
            FbTransaction tx,
            ServiceOrderHeader bill,
            decimal roundStep,
            DateTime now,
            string overrideTableId)
        {
            if (bill == null || string.IsNullOrEmpty(bill.Id) || bill.PaidFlag != 0)
                return false;

            string tableId = !string.IsNullOrEmpty(overrideTableId) ? overrideTableId : bill.TableId;
            int tmpPrint;
            if (!ServiceOrderRepository.IsBillEditableIn(conn, tx, bill.Id, tableId, out tmpPrint))
                return false;

            Func<ServiceOrderLine, decimal?> lineTaxRate = GroupTaxRateResolver.CreateForBillIn(
                conn, tx, _databasePath, bill.Lines);
            ServiceOrderTotals totals = OrderCalculator.CalcTotals(
                bill.Lines,
                bill.TileGiamGia,
                bill.TienGiamGia,
                bill.GiamTheoTien,
                bill.TilePhiDichVu,
                bill.PhiDichVu,
                bill.PhiDichVuTheoTien,
                bill.TileThue,
                bill.BillKhac,
                roundStep,
                lineTaxRate);

            if (Math.Abs(totals.TienHang - bill.TienHang) > TaxRefreshComponentTolerance
                || Math.Abs(totals.TienGiamGia - bill.TienGiamGia) > TaxRefreshComponentTolerance
                || Math.Abs(totals.PhiDichVu - bill.PhiDichVu) > TaxRefreshComponentTolerance)
            {
                return false;
            }

            if (totals.TienThue == bill.TienThue)
                return false;

            RecalcAndSaveHeaderIn(conn, tx, bill, roundStep, now);
            return true;
        }

        /// <summary>
        /// Transaction ghi ngắn chạy trước khối Read của <see cref="PreparePayment"/>:
        /// tự tính lại thuế theo nhóm cho bill chính và các bill mở cùng NHOMGUID nếu có lệch do đổi thuế suất nhóm.
        /// </summary>
        /// <returns>Câu báo khi có bàn đang của máy khác (không ghi gì); null khi xong.</returns>
        private string RefreshTargetBillsTaxInTransaction(
            string primaryBillId,
            string primaryTableId,
            string overrideGroupGuid,
            decimal roundStep)
        {
            if (string.IsNullOrEmpty(primaryBillId))
                return null;

            string held = null;
            PayRepo().RunInTransaction((conn, tx) =>
            {
                List<string> tables;
                held = LockPaymentIn(conn, tx, primaryBillId, primaryTableId, overrideGroupGuid, false, out tables);
                if (held != null)
                    return;
                ServiceOrderHeader primary = ServiceOrderRepository.LoadBillIn(conn, tx, primaryBillId);
                if (primary == null || primary.PaidFlag != 0)
                    return;

                List<ServiceOrderHeader> targets;
                string groupGuid = !string.IsNullOrEmpty(overrideGroupGuid) ? overrideGroupGuid : (primary.GroupGuid ?? "");
                if (!string.IsNullOrEmpty(groupGuid))
                {
                    targets = ServicePaymentRepository.LoadGroupBillsIn(conn, tx, groupGuid);
                    if (!targets.Exists(b => string.Equals(b.Id, primary.Id, StringComparison.Ordinal)))
                        targets.Add(primary);
                }
                else
                {
                    targets = new List<ServiceOrderHeader> { primary };
                }

                DateTime serverNow = InvoiceNumberRepository.GetServerTimestamp(conn, tx);
                for (int i = 0; i < targets.Count; i++)
                {
                    ServiceOrderHeader b = targets[i];
                    string tblId = string.Equals(b.Id, primaryBillId, StringComparison.Ordinal) && !string.IsNullOrEmpty(primaryTableId)
                        ? primaryTableId
                        : b.TableId;
                    RefreshOpenBillTaxIn(conn, tx, b, roundStep, serverNow, tblId);
                }
            });
            return held;
        }

        /// <summary>
        /// Transaction ghi ngắn chạy trước khối Read của <see cref="PrepareInvoicePreviewOnly"/>:
        /// tự tính lại thuế theo nhóm cho bill đang mở (bill đã thanh toán bị bỏ qua).
        /// </summary>
        private void RefreshSingleOpenBillTaxInTransaction(string billId, decimal roundStep)
        {
            if (string.IsNullOrEmpty(billId))
                return;

            PrintRepo().RunInTransaction((conn, tx) =>
            {
                if (LockBillIn(conn, tx, billId, null) != null)
                    return;
                ServiceOrderHeader bill = ServiceOrderRepository.LoadBillIn(conn, tx, billId);
                if (bill == null || bill.PaidFlag != 0)
                    return;

                DateTime serverNow = InvoiceNumberRepository.GetServerTimestamp(conn, tx);
                RefreshOpenBillTaxIn(conn, tx, bill, roundStep, serverNow);
            });
        }
    }
}
