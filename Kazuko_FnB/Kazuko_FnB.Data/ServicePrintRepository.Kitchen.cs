using System;
using FirebirdSql.Data.FirebirdClient;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Data
{
    public sealed partial class ServicePrintRepository
    {
        private static void InsertKitchenPrintedRowIn(
            FbConnection conn,
            FbTransaction tx,
            string billId,
            KitchenPendingItem item,
            int printSeq,
            string actorId,
            DateTime serverNow)
        {
            if (item == null || item.Quantity == 0m)
                return;
            DbHelper.Exec(conn, tx,
                "INSERT INTO TINCHEBIEN (" +
                "ID, TDONHANGID, TENHANG, SOLUONG, NOTE, DDONVITINHID, DLOAIDOID, LANSO, DONGIA, " +
                "STATUS, USERCREATEDID, TIMECREATED) " +
                "VALUES (@ID, @B, @TEN, @SL, @NOTE, @UID, @DL, @LANSO, @DG, @ST, @U, @T)",
                "@ID", DbHelper.NewId(),
                "@B", billId,
                "@TEN", item.ItemName ?? "",
                "@SL", item.Quantity,
                "@NOTE", string.IsNullOrEmpty(item.Note) ? null : item.Note,
                "@UID", string.IsNullOrEmpty(item.UnitId) ? null : item.UnitId,
                "@DL", string.IsNullOrEmpty(item.DrinkTypeId) ? ServicePrintConstants.DrinkTypeDrink : item.DrinkTypeId,
                "@LANSO", printSeq,
                "@DG", item.UnitPrice,
                "@ST", ActiveStatus,
                "@U", actorId ?? "",
                "@T", serverNow);
        }

        private static int? ReadNullableInt(object v)
        {
            if (v == null || v is DBNull)
                return null;
            return Convert.ToInt32(v);
        }
    }
}
