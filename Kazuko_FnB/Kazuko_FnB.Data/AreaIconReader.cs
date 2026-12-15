using System.Collections.Generic;
using System.Data;
using FirebirdSql.Data.FirebirdClient;
using Kazuko_FnB.Domain;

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

        /// <summary>
        /// Nạp ảnh biểu tượng cho sơ đồ bàn. Khu vực trống biểu tượng thì chỉ hiện "Table"
        /// (yeu-cau-14-12-toi.md #8), không ghi CSDL.
        /// </summary>
        public static void FillWithDefault(FbConnection conn, IEnumerable<ServiceAreaInfo> areas)
        {
            string fallbackId = null;
            bool looked = false;
            foreach (ServiceAreaInfo area in areas)
            {
                area.IconImage = Read(conn, area.IconId);
                if (area.IconImage != null && area.IconImage.Length > 0)
                    continue;
                if (!looked)
                {
                    fallbackId = DefaultIcons.FindTableIconId(conn, null);
                    looked = true;
                }
                if (fallbackId == null)
                    continue;
                area.IconId = fallbackId;
                area.IconImage = Read(conn, fallbackId);
            }
        }
    }
}
