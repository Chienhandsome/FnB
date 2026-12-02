using System.Data;
using FirebirdSql.Data.FirebirdClient;

namespace Kazuko_FnB.Data
{
    /// <summary>
    /// Phần truy vấn chỉ đọc cho 2 báo cáo SQL đợt B7:
    /// - 84e983b5: CÔNG THỨC ĐỊNH LƯỢNG.
    /// - 8df4e25d: BÁO CÁO CHI TIẾT PHÂN QUYỀN HỆ THỐNG.
    /// </summary>
    public sealed partial class SqlReportRepository
    {
        public DataTable ExecuteProductFormula(string productGroupId)
        {
            return DbHelper.Read(_databasePath, conn =>
            {
                using (FbCommand cmd = conn.CreateCommand())
                {
                    cmd.CommandText = SqlReportB7Sql.ProductFormula;
                    cmd.Parameters.Add("@DNHOMMATHANGID", FbDbType.VarChar).Value = productGroupId ?? "";
                    return SqlReportB7Readers.ReadProductFormulaTable(cmd);
                }
            });
        }

        public DataTable ExecuteSystemPermissionDetailRaw(string groupUserId, string userId, int showReportsFlag)
        {
            return DbHelper.Read(_databasePath, conn =>
            {
                using (FbCommand cmd = conn.CreateCommand())
                {
                    cmd.CommandText = SqlReportB7Sql.SystemPermissionDetail;
                    cmd.Parameters.Add("@SGROUPUSERID", FbDbType.VarChar).Value = groupUserId ?? "";
                    cmd.Parameters.Add("@USERID", FbDbType.VarChar).Value = userId ?? "";
                    cmd.Parameters.Add("@HienThiCaBaoCao", FbDbType.Integer).Value = showReportsFlag;
                    return SqlReportB7Readers.ReadSystemPermissionDetailRaw(cmd);
                }
            });
        }
    }
}
