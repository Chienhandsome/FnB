using FirebirdSql.Data.FirebirdClient;

namespace Kazuko_FnB.Data
{
    /// <summary>
    /// Biểu tượng mặc định (DBIEUTUONG) cho khu vực mới (yeu-cau-14-12-toi.md #8): "Table".
    /// Bàn không có cột biểu tượng: ô bàn vẽ bằng biểu tượng của khu vực (như app gốc);
    /// khu vực đang trống biểu tượng thì chỉ hiện "Table", không ghi CSDL.
    /// </summary>
    public static class DefaultIcons
    {
        public const string TableIconName = "Table";

        internal static string FindTableIconId(FbConnection conn, FbTransaction tx)
        {
            return DbHelper.Str(DbHelper.Scalar(conn, tx,
                "SELECT FIRST 1 ID FROM DBIEUTUONG WHERE STATUS = 30 AND NAME = @N ORDER BY ID", "@N", TableIconName));
        }
    }
}
