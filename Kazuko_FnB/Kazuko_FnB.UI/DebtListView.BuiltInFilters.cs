using System.Collections.Generic;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.UI
{
    /// <summary>
    /// Tiêu chí riêng của màn Công nợ (Tìm kiếm, Chỉ hiện còn nợ) đưa vào hộp "Thiết lập bộ lọc".
    /// Chưa ai thiết lập thì ẩn hết (cấu hình trống của app gốc); thêm trong hộp thì mới hiện trên khung trái.
    /// </summary>
    internal sealed partial class DebtListView
    {
        private const string FilterSearch = "_TIMKIEM";
        private const string FilterOnlyDebt = "_CHICONNO";

        private List<CatalogFilterColumn> BuiltInFilters()
        {
            string table = IsCustomer ? "DKHACHHANG" : "DNHACUNGCAP";
            string function = IsCustomer ? DebtConstants.CustomerDebtFunctionName : DebtConstants.SupplierDebtFunctionName;
            // Id cố định: đã ghi vào cấu hình thì không được đổi.
            string suffix = IsCustomer ? "0001" : "0002";
            string onlyDebtSuffix = IsCustomer ? "0003" : "0004";
            return new List<CatalogFilterColumn>
            {
                BuiltIn("6d2e7a10-3c4b-4f5e-8a61-2b9d0c7e" + suffix, FilterSearch, "Tìm kiếm", CatalogFilterKind.Text, table, function),
                BuiltIn("6d2e7a10-3c4b-4f5e-8a61-2b9d0c7e" + onlyDebtSuffix, FilterOnlyDebt,
                    IsCustomer ? "Chỉ hiện khách còn nợ" : "Chỉ hiện NCC còn nợ", CatalogFilterKind.Flag, table, function)
            };
        }

        private static CatalogFilterColumn BuiltIn(string id, string name, string caption, CatalogFilterKind kind,
            string table, string function)
        {
            return new CatalogFilterColumn
            {
                ColId = id,
                ColumnName = name,
                TableName = table,
                TableCaption = function,
                Caption = caption,
                Kind = kind,
                IsBuiltIn = true
            };
        }
    }
}
