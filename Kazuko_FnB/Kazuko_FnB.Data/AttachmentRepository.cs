using System;
using FirebirdSql.Data.FirebirdClient;

namespace Kazuko_FnB.Data
{
    /// <summary>Kết nối của máy khác đang mở một CSDL. App ở máy chủ luôn nối qua 127.0.0.1 nên không bị tính.</summary>
    public static class AttachmentRepository
    {
        private const string FromOtherPcs = " FROM MON$ATTACHMENTS WHERE MON$REMOTE_ADDRESS IS NOT NULL "
            + "AND MON$REMOTE_ADDRESS NOT STARTING WITH '" + ServedData.LocalAddress + "'";

        public static int CountOtherPcs(string databasePath)
        {
            using (FbConnection conn = KazukoConnection.Open(databasePath))
                return DbHelper.Int(DbHelper.Scalar(conn, null, "SELECT COUNT(*)" + FromOtherPcs));
        }

        /// <summary>Ngắt ngay; việc đang ghi dở của các máy đó được hoàn tác trọn vẹn.</summary>
        public static void DisconnectOtherPcs(string databasePath)
        {
            DbHelper.InTransaction(databasePath, (conn, tx) => DbHelper.Exec(conn, tx, "DELETE" + FromOtherPcs));
        }

        /// <summary>
        /// Kết nối của app ở máy này mở trước <paramref name="serverTime"/>: đã cắt ở phía này nhưng máy chủ có thể chưa biết và
        /// còn giữ khóa của lần ghi dở. Nhận ra theo địa chỉ IP (máy chủ ghi dạng IP/cổng) và tên chương trình.
        /// </summary>
        public static void DisconnectMineBefore(string databasePath, DateTime serverTime)
        {
            DbHelper.InTransaction(databasePath, (conn, tx) => DbHelper.Exec(conn, tx, "DELETE" + MineBefore, "@T", serverTime));
        }

        /// <summary>Còn kết nối cũ thì lần ghi dở của nó có thể chưa ngã ngũ, chưa tra được đã lưu hay chưa.</summary>
        public static int CountMineBefore(string databasePath, DateTime serverTime)
        {
            using (FbConnection conn = KazukoConnection.Open(databasePath))
                return DbHelper.Int(DbHelper.Scalar(conn, null, "SELECT COUNT(*)" + MineBefore, "@T", serverTime));
        }

        private const string MineBefore = " FROM MON$ATTACHMENTS WHERE MON$ATTACHMENT_ID <> CURRENT_CONNECTION AND MON$TIMESTAMP < @T "
            + "AND MON$REMOTE_PROCESS = (SELECT A.MON$REMOTE_PROCESS FROM MON$ATTACHMENTS A WHERE A.MON$ATTACHMENT_ID = CURRENT_CONNECTION) "
            + "AND MON$REMOTE_ADDRESS STARTING WITH (SELECT SUBSTRING(A.MON$REMOTE_ADDRESS FROM 1 FOR POSITION('/' IN A.MON$REMOTE_ADDRESS)) "
            + "FROM MON$ATTACHMENTS A WHERE A.MON$ATTACHMENT_ID = CURRENT_CONNECTION)";
    }
}
