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
        /// Đồng bộ các dòng trừ tiền mua x tặng y (DMATHANGID = 'KM', đơn giá âm, như app gốc): dòng này không trừ kho.
        /// Dòng cũ trùng nội dung thì giữ, khác thì cập nhật, thừa thì xóa.
        /// </summary>
        private static void SyncDeductionLinesIn(
            FbConnection conn,
            FbTransaction tx,
            ServiceOrderHeader header,
            List<PromotionDeduction> desired,
            string actorId,
            DateTime now)
        {
            List<ServiceOrderLine> existing = header.Lines.FindAll(l => l != null && l.IsPromoDeduction);

            foreach (PromotionDeduction d in desired)
            {
                ServiceOrderLine line = existing.Find(l =>
                    string.Equals(l.ItemName, d.ItemName, StringComparison.Ordinal) && l.UnitPrice == d.UnitPrice);
                if (line == null)
                {
                    line = new ServiceOrderLine
                    {
                        Id = DbHelper.NewId(),
                        OrderId = header.Id,
                        ProductId = ServiceOrderLine.DeductionProductId,
                        ItemName = d.ItemName,
                        UnitId = d.UnitId,
                        UnitName = d.UnitName,
                        Quantity = d.Quantity,
                        UnitPrice = d.UnitPrice,
                        DiscountRate = d.DiscountRate,
                        Amount = d.Amount,
                        ComboId = DbHelper.NewId(),
                        ComboParentId = "",
                        Note = ""
                    };
                    ServiceOrderRepository.InsertLineIn(conn, tx, line, actorId, now);
                    header.Lines.Add(line);
                    continue;
                }

                existing.Remove(line);
                if (line.Quantity != d.Quantity || line.DiscountRate != d.DiscountRate || line.Amount != d.Amount)
                {
                    line.Quantity = d.Quantity;
                    line.DiscountRate = d.DiscountRate;
                    line.Amount = d.Amount;
                    ServiceOrderRepository.UpdateLineIn(conn, tx, line, actorId, now);
                }
            }

            foreach (ServiceOrderLine stale in existing)
            {
                ServiceOrderRepository.DeleteLineAndComboChildrenIn(conn, tx, header.Id, stale.Id, stale.ComboId);
                header.Lines.Remove(stale);
            }
        }
    }
}
