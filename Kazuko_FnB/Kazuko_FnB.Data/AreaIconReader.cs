using System.Data;
using FirebirdSql.Data.FirebirdClient;

namespace Kazuko_FnB.Data
{
    /// <summary>Ảnh biểu tượng khu vực: cột ANH của DBIEUTUONG, không có thì lấy ảnh SIMAGE mà biểu tượng trỏ tới.</summary>
    internal static class AreaIconReader
    {
        public static byte[] Read(FbConnection conn, string iconId)
        {
            if (string.IsNullOrEmpty(iconId))
                return null;
            DataTable dt = DbHelper.Table(conn, null,
                "SELECT I.ANH, M.IMAGE FROM DBIEUTUONG I LEFT JOIN SIMAGE M ON M.ID = I.SIMAGEID WHERE I.ID = @I", "@I", iconId);
            if (dt.Rows.Count == 0)
                return null;
            byte[] data = dt.Rows[0]["ANH"] as byte[];
            return data != null && data.Length > 0 ? data : dt.Rows[0]["IMAGE"] as byte[];
        }
    }
}
