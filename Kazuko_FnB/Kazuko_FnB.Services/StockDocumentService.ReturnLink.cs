using System.Collections.Generic;
using FirebirdSql.Data.FirebirdClient;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Services
{
    /// <summary>
    /// Phiếu xuất trả NCC gắn phiếu nhập gốc (tra-no-ncc-theo-phieu.md §2b): bắt buộc khi phiếu có NCC,
    /// phiếu gốc phải là phiếu nhập còn hiệu lực của cùng NCC. Trả hàng vượt Còn nợ phiếu gốc: cảnh báo, vẫn lưu.
    /// Công thức tổng nợ NCC không đổi. CSDL chưa có cột TDONHANGGOCID thì bỏ qua toàn bộ.
    /// </summary>
    public sealed partial class StockDocumentService
    {
        public bool ReturnLinkSupported
        {
            get { return _kind == StockDocumentKind.Export && _repo.ReturnLinkSupported; }
        }

        public List<LookupItem> LoadPurchasesOfSupplier(string supplierId)
        {
            return _repo.LoadPurchasesOfSupplier(supplierId);
        }

        private void FillReturnSource(StockDocumentRow row)
        {
            if (row != null && ReturnLinkSupported)
                row.SourceOrderId = _repo.LoadReturnSourceId(row.Id);
        }

        /// <summary>Kiểm liên kết trước khi ghi. Trả thông báo lỗi hoặc null.</summary>
        private string CheckReturnSourceIn(FbConnection conn, FbTransaction tx, StockDocumentRow row, bool linkSupported)
        {
            if (!linkSupported)
                return null;
            if (string.IsNullOrEmpty(row.SupplierId))
            {
                row.SourceOrderId = null;
                return null;
            }
            if (string.IsNullOrEmpty(row.SourceOrderId))
                return SupplierPayText.ReturnSourceRequired;
            if (StockDocumentRepository.FindPurchaseOfSupplierIn(conn, tx, row.SourceOrderId, row.SupplierId) == null)
                return SupplierPayText.ReturnSourceInvalid;
            return null;
        }

        /// <summary>Ghi liên kết sau khi ghi đầu phiếu; trả cảnh báo nếu phiếu gốc bị trả vượt Còn nợ.</summary>
        private string SaveReturnSourceIn(FbConnection conn, FbTransaction tx, StockDocumentRow row, bool linkSupported)
        {
            if (!linkSupported)
                return null;
            StockDocumentRepository.SaveReturnSourceIn(conn, tx, row.Id, row.SourceOrderId);
            if (string.IsNullOrEmpty(row.SourceOrderId))
                return null;

            SupplierOpenDocRow source = DebtRepository.LoadSupplierDocIn(conn, tx, row.SourceOrderId, row.SupplierId, true);
            if (source == null || source.Remaining >= 0m)
                return null;
            decimal thisReturn = row.TongCong;
            return SupplierPayText.ReturnOverDocDebt(source.Number, source.Remaining + thisReturn, thisReturn);
        }
    }
}
