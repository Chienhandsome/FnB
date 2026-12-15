using System;
using System.Collections.Generic;
using System.Reflection;
using System.Windows.Forms;
using Kazuko_FnB.Data;
using Kazuko_FnB.UI.Controls;

namespace Kazuko_FnB.UI.Diagnostics
{
    /// <summary>Hàm trợ giúp dữ liệu mẫu và kiểm tra control cho selftest Xuất lại định lượng và Tính lại giá vốn.</summary>
    public static partial class SelfTest
    {
        private static void AuditMaterialRegenControls(Control root, ref bool hasCombo, ref bool hasPreviewBtn, ref bool hasResultCard)
        {
            foreach (Control c in root.Controls)
            {
                if (c is ComboBox) hasCombo = true;
                if ((c is ButtonBase || c is FlatButton) && (c.Text ?? "").IndexOf("Xem trước", StringComparison.OrdinalIgnoreCase) >= 0)
                    hasPreviewBtn = true;
                // Dải mô tả dưới tiêu đề của khung hộp (style-v8 V2) cũng gắn Tag "surface" nhưng không phải thẻ kết quả.
                if (c is Panel && string.Equals(c.Tag as string, "surface", StringComparison.Ordinal)
                    && c.GetType().Name != "SubtitleStripPanel")
                    hasResultCard = true;
                AuditMaterialRegenControls(c, ref hasCombo, ref hasPreviewBtn, ref hasResultCard);
            }
        }

        private static bool IsMsgConfirmDefaultNo()
        {
            MethodInfo mi = typeof(Msg).GetMethod("Confirm", BindingFlags.Public | BindingFlags.Static);
            if (mi == null) return false;
            MethodBody body = mi.GetMethodBody();
            byte[] il = body != null ? body.GetILAsByteArray() : null;
            if (il == null || il.Length < 5) return false;
            // MessageBoxDefaultButton.Button2 == 256 (0x00000100) => IL ldc.i4 (0x20) + 00 01 00 00.
            for (int i = 0; i <= il.Length - 5; i++)
                if (il[i] == 0x20 && il[i + 1] == 0x00 && il[i + 2] == 0x01 && il[i + 3] == 0x00 && il[i + 4] == 0x00)
                    return true;
            return false;
        }

        private static string MrOneLine(string text)
        {
            return string.IsNullOrEmpty(text) ? "" : text.Replace("\r", " ").Replace("\n", " ");
        }

        private static string MrInsertPurchase(
            string db, List<string> createdOrders, string name, DateTime date, string whId, string storeId,
            string prodId, string unitId, decimal qty, decimal amount)
        {
            string oid = DbHelper.NewId();
            createdOrders.Add(oid);
            DateTime now = DbHelper.Now();
            BookingExec(db,
                "INSERT INTO TDONHANG (ID, NAME, LOAI, STATUS, DATHANHTOAN, NGAY, DKHONHAPID, DCUAHANGID, TIENHANG, TONGCONG, USERCREATEDID, TIMECREATED) " +
                "VALUES (@I, @N, 1, 30, 30, @D, @W, @S, @A, @A, 'selftest_xl', @T)",
                "@I", oid, "@N", name, "@D", date.Date, "@W", whId, "@S", storeId, "@A", amount, "@T", now);
            BookingExec(db,
                "INSERT INTO TDONHANGCHITIET (ID, TDONHANGID, DMATHANGID, TENHANG, DDONVITINHID, DKHOHANGID, SLNHAP, SLNHAPCHUAQUYDOI, SLXUAT, SLXUATCHUAQUYDOI, DONGIA, THANHTIEN, GIAVON, XUATVATTU, STATUS, USERCREATEDID, TIMECREATED) " +
                "VALUES (@I, @O, @P, 'PN-XL', @U, @W, @Q, @Q, 0, 0, @DG, @A, 0, 0, 30, 'selftest_xl', @T)",
                "@I", DbHelper.NewId(), "@O", oid, "@P", prodId, "@U", unitId, "@W", whId,
                "@Q", qty, "@DG", qty > 0m ? amount / qty : 0m, "@A", amount, "@T", now);
            return oid;
        }

        private static string MrInsertBill(
            string db, List<string> createdOrders, string name, DateTime date, int loai, int status, int paid, string tableId, string storeId)
        {
            string oid = DbHelper.NewId();
            createdOrders.Add(oid);
            BookingExec(db,
                "INSERT INTO TDONHANG (ID, NAME, LOAI, STATUS, DATHANHTOAN, NGAY, DBANID, DCUAHANGID, TONGCONG, USERCREATEDID, TIMECREATED) " +
                "VALUES (@I, @N, @L, @ST, @P, @D, @B, @S, 0, 'selftest_xl', @T)",
                "@I", oid, "@N", name, "@L", loai, "@ST", status, "@P", paid, "@D", date.Date,
                "@B", string.IsNullOrEmpty(tableId) ? null : tableId, "@S", storeId, "@T", DbHelper.Now());
            return oid;
        }

        private static string MrInsertDetail(
            string db, string orderId, string prodId, string name, string unitId, string whId, decimal qtyOut, int xuatVatTu, decimal giaVon)
        {
            string lid = DbHelper.NewId();
            BookingExec(db,
                "INSERT INTO TDONHANGCHITIET (ID, TDONHANGID, DMATHANGID, TENHANG, DDONVITINHID, DKHOHANGID, SLNHAP, SLNHAPCHUAQUYDOI, SLXUAT, SLXUATCHUAQUYDOI, DONGIA, THANHTIEN, GIAVON, XUATVATTU, STATUS, USERCREATEDID, TIMECREATED) " +
                "VALUES (@I, @O, @P, @N, @U, @W, 0, 0, @Q, @Q, 0, 0, @GV, @X, 30, 'selftest_xl', @T)",
                "@I", lid, "@O", orderId, "@P", prodId, "@N", name, "@U", unitId,
                "@W", string.IsNullOrEmpty(whId) ? null : whId, "@Q", qtyOut, "@GV", giaVon, "@X", xuatVatTu, "@T", DbHelper.Now());
            return lid;
        }

        private static decimal MrReadExportQty(string db, string billId, string prodId)
        {
            return DbHelper.Read(db, conn => DbHelper.Dec(DbHelper.Scalar(conn, null,
                "SELECT COALESCE(SUM(SLXUAT), 0) FROM TDONHANGCHITIET WHERE TDONHANGID = @B AND DMATHANGID = @P AND COALESCE(XUATVATTU, 0) = 30",
                "@B", billId, "@P", prodId)));
        }

        private static string MrReadExportWarehouse(string db, string billId, string prodId)
        {
            return DbHelper.Read(db, conn => DbHelper.Str(DbHelper.Scalar(conn, null,
                "SELECT FIRST 1 DKHOHANGID FROM TDONHANGCHITIET WHERE TDONHANGID = @B AND DMATHANGID = @P AND COALESCE(XUATVATTU, 0) = 30",
                "@B", billId, "@P", prodId)));
        }

        private static int MrCountAllExportLines(string db, IEnumerable<string> billIds)
        {
            int sum = 0;
            foreach (string id in billIds)
                sum += BookingCount(db, "SELECT COUNT(*) FROM TDONHANGCHITIET WHERE TDONHANGID = @B AND COALESCE(XUATVATTU, 0) = 30", "@B", id);
            return sum;
        }
    }
}
