using System.Collections.Generic;

namespace Kazuko_FnB.Domain
{
    /// <summary>
    /// Khai báo 2 báo cáo SQL đợt B7 (spec docs/specs/bao-cao/b7-danh-muc-dat-hang-quy.md):
    /// - 84e983b5: CÔNG THỨC ĐỊNH LƯỢNG (@DNHOMMATHANGID).
    /// - 8df4e25d: BÁO CÁO CHI TIẾT PHÂN QUYỀN HỆ THỐNG (@SGROUPUSERID, @USERID, @HienThiCaBaoCao).
    /// 5bdf118a (BÁO CÁO CẤU HÌNH BÀN KHU VỰC) không triển khai theo quyết định D5.
    /// </summary>
    public static class SqlReportB7Definitions
    {
        public const string ProductFormulaPrefix = "84e983b5";
        public const string SystemPermissionDetailPrefix = "8df4e25d";
        public const string ExcludedTableAreaConfigPrefix = "5bdf118a";

        internal static void AppendTo(List<SqlReportDefinition> list)
        {
            var formula = new SqlReportDefinition
            {
                Code = SqlReportCode.ProductFormula,
                ShortCode = "DINHLUONG",
                ReportIdPrefix = ProductFormulaPrefix,
                DefaultTitle = "CÔNG THỨC ĐỊNH LƯỢNG",
                DefaultFileName = "CongThucDinhLuong",
                Batch = 7,
                RequiresViewCostPermission = false
            };
            formula.FallbackParams.Add(SqlReportRegistry.MakeParam(
                "@DNHOMMATHANGID", "Nhóm hàng", SqlReportParamControl.Lookup, "DNHOMMATHANG", false));
            formula.Columns.Add(new SqlReportColumnMeta { ColumnName = "NHOM", HeaderText = "Nhóm hàng" });
            formula.Columns.Add(new SqlReportColumnMeta { ColumnName = "MATHANG", HeaderText = "Mặt hàng" });
            formula.Columns.Add(new SqlReportColumnMeta { ColumnName = "VATTU", HeaderText = "Vật tư" });
            formula.Columns.Add(new SqlReportColumnMeta { ColumnName = "SOLUONG", HeaderText = "Số lượng", IsDecimal = true });
            formula.Columns.Add(new SqlReportColumnMeta { ColumnName = "DVT", HeaderText = "ĐVT" });
            formula.Columns.Add(new SqlReportColumnMeta { ColumnName = "DVT_DINHLUONG", HeaderText = "ĐVT định lượng" });
            list.Add(formula);

            var perm = new SqlReportDefinition
            {
                Code = SqlReportCode.SystemPermissionDetail,
                ShortCode = "PHANQUYEN",
                ReportIdPrefix = SystemPermissionDetailPrefix,
                DefaultTitle = "BÁO CÁO CHI TIẾT PHÂN QUYỀN HỆ THỐNG",
                DefaultFileName = "BaoCaoChiTietPhanQuyenHeThong",
                Batch = 7,
                RequiresViewCostPermission = false
            };
            perm.FallbackParams.Add(SqlReportRegistry.MakeParam(
                "@SGROUPUSERID", "Nhóm người dùng", SqlReportParamControl.Lookup, "SGROUPUSER", false));
            perm.FallbackParams.Add(SqlReportRegistry.MakeParam(
                "@USERID", "Người dùng", SqlReportParamControl.Lookup, "SUSER", false));
            perm.FallbackParams.Add(SqlReportRegistry.MakeParam(
                "@HienThiCaBaoCao", "Hiển thị cả báo cáo", SqlReportParamControl.Checkbox, "", false));
            perm.Columns.Add(new SqlReportColumnMeta { ColumnName = "NHOM", HeaderText = "Nhóm người dùng" });
            perm.Columns.Add(new SqlReportColumnMeta { ColumnName = "MODE", HeaderText = "Mode", IsHidden = true });
            perm.Columns.Add(new SqlReportColumnMeta { ColumnName = "PHANLOAI", HeaderText = "Phân loại" });
            perm.Columns.Add(new SqlReportColumnMeta { ColumnName = "GROUPNAME", HeaderText = "Nhóm chức năng" });
            perm.Columns.Add(new SqlReportColumnMeta { ColumnName = "NAME", HeaderText = "Chức năng / Báo cáo" });
            perm.Columns.Add(new SqlReportColumnMeta { ColumnName = "NOTE", HeaderText = "Ghi chú", IsHidden = true });
            perm.Columns.Add(new SqlReportColumnMeta { ColumnName = "XEM", HeaderText = "Xem" });
            perm.Columns.Add(new SqlReportColumnMeta { ColumnName = "THEM", HeaderText = "Thêm" });
            perm.Columns.Add(new SqlReportColumnMeta { ColumnName = "SUA", HeaderText = "Sửa" });
            perm.Columns.Add(new SqlReportColumnMeta { ColumnName = "XOA", HeaderText = "Xóa" });
            perm.Columns.Add(new SqlReportColumnMeta { ColumnName = "BIKHOA", HeaderText = "Bị khóa" });
            list.Add(perm);
        }
    }
}
