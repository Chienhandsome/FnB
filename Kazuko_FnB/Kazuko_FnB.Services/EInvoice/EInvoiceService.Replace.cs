using System;
using System.Collections.Generic;
using System.Linq;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Services
{
    /// <summary>Sửa đổi 1 của spec hoa-don-dien-tu: quyền theo nhóm (nghiep-vu §7) và hóa đơn thay thế (§6.1).</summary>
    public sealed partial class EInvoiceService
    {
        public const string NoPermissionMessage = "Bạn chưa được cấp quyền xuất hóa đơn điện tử. Báo quản trị viên.";
        public const string ReplaceBusyMessage = "Hóa đơn này đang được lập thay thế ở nơi khác. Tải lại danh sách để xem.";

        // ------------------------------------------------------------------ Quyền

        /// <summary>Admin, hoặc nhóm của người dùng có trong danh sách admin chọn. Chưa chọn nhóm nào = chỉ admin.</summary>
        public bool CanOperate(UserSession actor)
        {
            if (actor == null)
                return false;
            if (actor.IsAdmin)
                return true;
            List<string> groups = _repo.LoadAllowedGroups();
            if (groups.Count == 0)
                return false;
            string group = _bills.GetUserGroupId(actor.UserId);
            return group != null && groups.Contains(group, StringComparer.OrdinalIgnoreCase);
        }

        /// <summary>Như <see cref="CanOperate"/> nhưng không tạo file HĐĐT (dùng ở Quản lý bán hàng). Lỗi đọc = không được.</summary>
        public static bool CanOperateWithoutCreate(string databasePath, UserSession actor)
        {
            if (actor == null)
                return false;
            if (actor.IsAdmin)
                return true;
            try
            {
                string path = EInvoiceStore.PathFor(databasePath);
                if (!System.IO.File.Exists(path))
                    return false;
                List<string> groups = new EInvoiceRepository(path).LoadAllowedGroups();
                string group = new EInvoiceBillRepository(databasePath).GetUserGroupId(actor.UserId);
                return group != null && groups.Contains(group, StringComparer.OrdinalIgnoreCase);
            }
            catch (Exception)
            {
                return false;
            }
        }

        private void RequireOperate(UserSession actor)
        {
            if (!CanOperate(actor))
                throw new EInvoiceException(NoPermissionMessage);
        }

        /// <summary>Nhóm người dùng đang dùng (SGROUPUSER) để admin chọn.</summary>
        public List<GroupRow> ListUserGroups()
        {
            return new GroupRepository(_databasePath).LoadAll();
        }

        public List<string> LoadAllowedGroups()
        {
            return _repo.LoadAllowedGroups();
        }

        public void SaveAllowedGroups(IEnumerable<string> groupIds, UserSession actor)
        {
            if (actor == null || !actor.IsAdmin)
                throw new EInvoiceException("Chỉ quản trị viên được phân quyền hóa đơn điện tử.");
            _repo.SaveAllowedGroups((groupIds ?? Enumerable.Empty<string>()).Distinct(StringComparer.OrdinalIgnoreCase).ToList(), actor.UserName);
        }

        // ------------------------------------------------------------------ Hóa đơn thay thế

        /// <summary>
        /// Kiểm điều kiện lập thay thế cho dòng <paramref name="recordId"/> và tính thử theo bill hiện tại.
        /// Người mua mặc định chép từ hóa đơn bị thay thế.
        /// </summary>
        public EInvoiceIssuePreparation PrepareReplace(string recordId, string storeName)
        {
            var prep = new EInvoiceIssuePreparation();
            EInvoiceRecord original = _repo.GetRecord(recordId);
            prep.Original = original;
            if (original == null)
            {
                prep.Error = "Không tìm thấy dòng hóa đơn điện tử.";
                return prep;
            }
            prep.DefaultBuyer = original.Buyer;
            EInvoiceBillInfo bill = _bills.LoadBill(original.BillId);
            prep.Bill = bill;
            prep.Error = CheckReplaceable(original, bill);
            if (prep.Error != null)
                return prep;
            prep.Connection = GetActiveConnection(bill.StoreId);
            if (prep.Connection == null || !string.Equals(prep.Connection.ProviderCode, original.ProviderCode, StringComparison.Ordinal))
            {
                prep.Error = "Kết nối đang dùng của cửa hàng không còn là " + EInvoiceProviderRegistry.NameOf(original.ProviderCode)
                    + "; phải lập thay thế ở nhà cung cấp đã xuất hóa đơn cũ.";
                return prep;
            }
            prep.Provider = EInvoiceProviderRegistry.Find(prep.Connection.ProviderCode);
            if (prep.Provider == null || !prep.Provider.Supported)
            {
                prep.Error = "Nhà cung cấp của kết nối chưa được hỗ trợ.";
                return prep;
            }
            try
            {
                prep.Preview = EInvoiceCalculator.Build(bill, prep.Connection.DefaultTaxCode, original.Buyer, storeName, null);
            }
            catch (EInvoiceException ex)
            {
                prep.Error = ex.Message;
            }
            return prep;
        }

        /// <summary>Lý do không lập thay thế được, null nếu được (nghiep-vu §6.1).</summary>
        private string CheckReplaceable(EInvoiceRecord original, EInvoiceBillInfo bill)
        {
            if (original.Status != EInvoiceStatus.Succeeded || !original.HoldsBill)
                return "Chỉ lập thay thế được hóa đơn đang Thành công.";
            if (bill == null || CheckEligible(bill) != null)
                return "Bill đã hủy hoặc không còn ở trạng thái đã thanh toán; không lập thay thế được.";
            if (bill.TongCong == original.Total)
                return "Tổng tiền bill chưa đổi so với hóa đơn đã xuất; không cần lập thay thế.";
            if (_repo.GetRecordsForBill(original.BillId).Any(r => r.ReplacementPending && r.ReplacesId == original.Id))
                return "Hóa đơn này đang có một lần lập thay thế chưa xong. Kiểm tra lại dòng đó trước.";
            return null;
        }

        /// <summary>
        /// Lập hóa đơn thay thế: ghi dòng Đang gửi (khóa mới, KHOATHAYTHE = dòng gốc) trước khi gọi nhà cung cấp.
        /// Thành công thì dòng gốc thành Đã bị thay thế trong cùng giao dịch (<see cref="Save"/>).
        /// </summary>
        public EInvoiceRecord Replace(string recordId, EInvoiceBuyer buyer, string reason, string storeName, UserSession actor)
        {
            RequireOperate(actor);
            if (string.IsNullOrWhiteSpace(reason))
                throw new EInvoiceException("Nhập lý do thay thế.");
            EInvoiceIssuePreparation prep = PrepareReplace(recordId, storeName);
            if (prep.Error != null)
                throw new EInvoiceException(prep.Error);
            buyer = EInvoiceBuyerRules.Normalize(buyer);
            string err = EInvoiceBuyerRules.Validate(buyer);
            if (err != null)
                throw new EInvoiceException(err);

            EInvoiceRecord original = prep.Original;
            int attempt = _repo.MaxAttempt(original.BillId) + 1;
            string key = original.BillId + "-" + attempt;
            EInvoiceDocument doc = EInvoiceCalculator.Build(prep.Bill, prep.Connection.DefaultTaxCode, buyer, storeName, key);
            doc.IssueDate = DateTime.Today;

            string user = actor.UserName;
            var rec = new EInvoiceRecord
            {
                BillId = prep.Bill.Id,
                BillNumber = prep.Bill.BillNumber,
                BillDate = prep.Bill.Ngay,
                StoreId = prep.Bill.StoreId,
                ProviderCode = prep.Connection.ProviderCode,
                DedupKey = key,
                Attempt = attempt,
                Symbol = prep.Connection.Symbol,
                TemplateCode = prep.Connection.TemplateCode,
                Status = EInvoiceStatus.Sending,
                Subtotal = doc.Subtotal,
                TaxAmount = doc.TaxAmount,
                Total = doc.Total,
                TaxCode = doc.TaxCode,
                Buyer = buyer,
                ReplacesId = original.Id,
                ReplaceReason = reason.Trim(),
                CreatedBy = user,
                CreatedAt = DbHelper.Now(),
                ModifiedBy = user
            };
            try
            {
                _repo.InsertRecord(rec);
            }
            catch (DataAccessException ex)
            {
                if (EInvoiceRepository.IsUniqueViolation(ex))
                    throw new EInvoiceException(ReplaceBusyMessage);
                throw;
            }

            string why = rec.ReplaceReason;
            EInvoiceCallResult r = Call(() => prep.Provider.Replace(prep.Connection, original, doc, why));
            rec.SendCount = 1;
            Apply(rec, r, true);
            Save(rec, user);
            Log(rec.Id, "Lập thay thế cho " + (original.Symbol ?? "") + " số " + (original.InvoiceNumber ?? ""), r);
            return rec;
        }
    }
}
