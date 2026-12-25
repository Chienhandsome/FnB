using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Services
{
    /// <summary>Chuẩn bị xuất một bill: bill, kết nối, người mua mặc định, bản tính thử; Error khác null = không xuất được.</summary>
    public sealed class EInvoiceIssuePreparation
    {
        public EInvoiceBillInfo Bill { get; set; }
        public EInvoiceConnection Connection { get; set; }
        public IEInvoiceProvider Provider { get; set; }
        public EInvoiceBuyer DefaultBuyer { get; set; }
        public EInvoiceDocument Preview { get; set; }
        public string Error { get; set; }
        /// <summary>Dòng bị thay thế khi lập hóa đơn thay thế (sửa đổi 1); null khi xuất thường.</summary>
        public EInvoiceRecord Original { get; set; }
    }

    public sealed partial class EInvoiceService
    {
        public const string BusyMessage = "Bill này đang được xuất hoặc đã xuất hóa đơn điện tử ở nơi khác. Tải lại danh sách để xem.";

        /// <summary>Kiểm điều kiện xuất (nghiep-vu §4.1) và tính thử với người mua mặc định.</summary>
        public EInvoiceIssuePreparation Prepare(string billId, string storeName)
        {
            var prep = new EInvoiceIssuePreparation();
            EInvoiceBillInfo bill = _bills.LoadBill(billId);
            prep.Bill = bill;
            if (bill == null)
            {
                prep.Error = "Không tìm thấy bill.";
                return prep;
            }
            prep.DefaultBuyer = EInvoiceBuyerRules.DefaultFor(bill);
            prep.Error = CheckEligible(bill);
            if (prep.Error != null)
                return prep;
            prep.Connection = GetActiveConnection(bill.StoreId);
            if (prep.Connection == null)
            {
                prep.Error = "Cửa hàng của bill chưa có kết nối hóa đơn điện tử đang dùng.";
                return prep;
            }
            prep.Provider = EInvoiceProviderRegistry.Find(prep.Connection.ProviderCode);
            if (prep.Provider == null || !prep.Provider.Supported)
            {
                prep.Error = "Nhà cung cấp của kết nối chưa được hỗ trợ.";
                return prep;
            }
            EInvoiceRecord holding = _repo.GetHoldingRecord(bill.Id);
            if (holding != null)
            {
                prep.Error = "Bill đã có hóa đơn điện tử (" + EInvoiceStatusText.Of(holding.Status) + ").";
                return prep;
            }
            try
            {
                GroupTaxRateResolver.PopulateEInvoiceLineTaxRates(_databasePath, bill);
                prep.Preview = EInvoiceCalculator.Build(bill, prep.Connection.DefaultTaxCode, prep.DefaultBuyer, storeName, null);
            }
            catch (EInvoiceException ex)
            {
                prep.Error = UserError.Text(ex);
            }
            return prep;
        }

        /// <summary>Lý do không xuất được (bill), null nếu được.</summary>
        public static string CheckEligible(EInvoiceBillInfo bill)
        {
            if (bill == null)
                return "Không tìm thấy bill.";
            if (bill.Loai != 0 || bill.PaidFlag != EInvoiceBillRepository.PaidFlag || bill.Status != EInvoiceBillRepository.ActiveStatus)
                return "Chỉ xuất hóa đơn điện tử cho bill đã thanh toán.";
            if (bill.TongCong <= 0m)
                return "Bill có tổng tiền bằng 0.";
            return null;
        }

        /// <summary>
        /// Xuất HĐĐT (nghiep-vu §3, §4.3): ghi dòng Đang gửi kèm khóa chống trùng TRƯỚC khi gọi nhà cung cấp,
        /// rồi cập nhật theo kết quả. Ném <see cref="EInvoiceException"/> khi không được xuất.
        /// </summary>
        public EInvoiceRecord Issue(string billId, EInvoiceBuyer buyer, string storeName, UserSession actor)
        {
            if (!FeatureGate.Has(FeaturePart.Hddt))
                throw new EInvoiceException(FeatureGate.RequireMessage);
            EInvoiceIssuePreparation prep = Prepare(billId, storeName);
            if (prep.Error != null)
                throw new EInvoiceException(prep.Error);
            buyer = EInvoiceBuyerRules.Normalize(buyer);
            string err = EInvoiceBuyerRules.Validate(buyer);
            if (err != null)
                throw new EInvoiceException(err);

            int attempt = _repo.MaxAttempt(billId) + 1;
            string key = billId + "-" + attempt;
            GroupTaxRateResolver.PopulateEInvoiceLineTaxRates(_databasePath, prep.Bill);
            EInvoiceDocument doc = EInvoiceCalculator.Build(prep.Bill, prep.Connection.DefaultTaxCode, buyer, storeName, key);
            doc.IssueDate = ServerClock.Today;

            string user = actor == null ? null : actor.UserName;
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
                    throw new EInvoiceException(BusyMessage);
                throw;
            }

            EInvoiceCallResult r = Call(() => prep.Provider.Issue(prep.Connection, doc));
            rec.SendCount = 1;
            Apply(rec, r, true);
            Save(rec, user);
            Log(rec.Id, "Xuất hóa đơn", r, actor);
            if (rec.Status == EInvoiceStatus.Succeeded)
            {
                TrySyncAutoDone(rec);
                TryAuditIssuedOrReplaced(rec, null, actor);
            }
            return rec;
        }

        /// <summary>Tra lại nhà cung cấp theo khóa (§3.4). Chưa rõ mà nhà cung cấp không có → Lỗi (được xuất lại).</summary>
        public EInvoiceRecord CheckAgain(string recordId, UserSession actor)
        {
            EInvoiceRecord rec = Need(recordId);
            if (rec.Status == EInvoiceStatus.Failed || rec.Status == EInvoiceStatus.Abandoned || rec.Status == EInvoiceStatus.Sending)
                throw new EInvoiceException("Dòng ở trạng thái " + EInvoiceStatusText.Of(rec.Status) + " không kiểm tra lại được.");
            IEInvoiceProvider p;
            EInvoiceConnection c = ConnectionFor(rec, out p);
            EInvoiceStatus prevStatus = rec.Status;
            EInvoiceCallResult r = Call(() => p.Lookup(c, rec));
            if (r.Kind == EInvoiceCallKind.NotFound)
            {
                if (rec.Status == EInvoiceStatus.Unknown)
                {
                    rec.Status = EInvoiceStatus.Failed;
                    rec.LastError = "Nhà cung cấp không có hóa đơn này: chưa được tạo. Có thể xuất lại.";
                }
                else
                {
                    rec.LastError = "Nhà cung cấp không tìm thấy hóa đơn theo khóa " + rec.DedupKey + ".";
                }
            }
            else
            {
                Apply(rec, r, false);
            }
            Save(rec, actor == null ? null : actor.UserName);
            Log(rec.Id, "Kiểm tra lại", r, actor);
            if (prevStatus != EInvoiceStatus.Succeeded && rec.Status == EInvoiceStatus.Succeeded)
            {
                TrySyncAutoDone(rec);
                TryAuditIssuedOrReplaced(rec, null, actor);
            }
            return rec;
        }

        /// <summary>Ký/gửi tiếp hóa đơn Đã tạo.</summary>
        public EInvoiceRecord SendPending(string recordId, UserSession actor)
        {
            EInvoiceRecord rec = Need(recordId);
            if (rec.Status != EInvoiceStatus.Created)
                throw new EInvoiceException("Chỉ gửi tiếp được hóa đơn ở trạng thái Đã tạo.");
            IEInvoiceProvider p;
            EInvoiceConnection c = ConnectionFor(rec, out p);
            EInvoiceStatus prevStatus = rec.Status;
            EInvoiceCallResult r = Call(() => p.SendPending(c, rec));
            rec.SendCount++;
            if (r.Kind == EInvoiceCallKind.Failed)
                rec.LastError = r.Message; // lỗi khi ký/gửi không làm mất hóa đơn đã tạo
            else
                Apply(rec, r, false);
            Save(rec, actor == null ? null : actor.UserName);
            Log(rec.Id, "Gửi tiếp", r, actor);
            if (prevStatus != EInvoiceStatus.Succeeded && rec.Status == EInvoiceStatus.Succeeded)
            {
                TrySyncAutoDone(rec);
                TryAuditIssuedOrReplaced(rec, null, actor);
            }
            return rec;
        }

        /// <summary>Đánh dấu bỏ dòng Bị từ chối để xuất lại (chỉ admin, bắt buộc lý do).</summary>
        public EInvoiceRecord Abandon(string recordId, string reason, UserSession actor)
        {
            if (actor == null || !actor.IsAdmin)
                throw new EInvoiceException("Chỉ quản trị viên được đánh dấu bỏ.");
            if (string.IsNullOrWhiteSpace(reason))
                throw new EInvoiceException("Nhập lý do bỏ.");
            EInvoiceRecord rec = Need(recordId);
            if (rec.Status != EInvoiceStatus.Rejected)
                throw new EInvoiceException("Chỉ đánh dấu bỏ được hóa đơn Bị từ chối.");
            rec.Status = EInvoiceStatus.Abandoned;
            rec.AbandonReason = reason.Trim();
            Save(rec, actor.UserName);
            Log(rec.Id, "Đánh dấu bỏ", new EInvoiceCallResult { Kind = EInvoiceCallKind.Success, Message = rec.AbandonReason });
            TryAuditEInvoice(
                actor,
                rec.BillId,
                AuditText.EInvoiceObjectName(rec.BillNumber, rec.Symbol, rec.InvoiceNumber),
                AuditText.EInvoiceCancelled(rec.BillNumber, rec.Symbol, rec.InvoiceNumber, rec.AbandonReason));
            return rec;
        }

        public byte[] DownloadPdf(string recordId, UserSession actor)
        {
            EInvoiceRecord rec = Need(recordId);
            if (rec.Status != EInvoiceStatus.Succeeded && rec.Status != EInvoiceStatus.Replaced)
                throw new EInvoiceException("Chỉ tải PDF được hóa đơn Thành công hoặc Đã bị thay thế.");
            IEInvoiceProvider p;
            EInvoiceConnection c = ConnectionFor(rec, out p);
            EInvoiceCallResult r = Call(() => p.DownloadPdf(c, rec));
            Log(rec.Id, "Tải PDF", r);
            if (r.Kind != EInvoiceCallKind.Success || r.Pdf == null || r.Pdf.Length == 0)
                throw new EInvoiceException(string.IsNullOrEmpty(r.Message) ? "Không tải được PDF." : r.Message);
            return r.Pdf;
        }

        public EInvoiceRecord GetRecord(string recordId)
        {
            return _repo.GetRecord(recordId);
        }

        // ------------------------------------------------------------------ nội bộ

        private EInvoiceRecord Need(string recordId)
        {
            EInvoiceRecord rec = _repo.GetRecord(recordId);
            if (rec == null)
                throw new EInvoiceException("Không tìm thấy dòng hóa đơn điện tử.");
            return rec;
        }

        private EInvoiceConnection ConnectionFor(EInvoiceRecord rec, out IEInvoiceProvider provider)
        {
            provider = EInvoiceProviderRegistry.Find(rec.ProviderCode);
            if (provider == null)
                throw new EInvoiceException("Không có nhà cung cấp " + rec.ProviderCode + ".");
            string code = rec.ProviderCode;
            List<EInvoiceConnection> all = LoadConnections();
            EInvoiceConnection c = all.FirstOrDefault(x => string.Equals(x.StoreId, rec.StoreId ?? "", StringComparison.OrdinalIgnoreCase)
                    && string.Equals(x.ProviderCode, code, StringComparison.Ordinal))
                ?? all.FirstOrDefault(x => string.IsNullOrEmpty(x.StoreId) && string.Equals(x.ProviderCode, code, StringComparison.Ordinal));
            if (c == null)
                throw new EInvoiceException("Kết nối của cửa hàng đã đổi sang nhà cung cấp khác; không còn cấu hình " + provider.DisplayName + ".");
            return c;
        }

        /// <summary>Áp kết quả gọi vào dòng. issuing = lần xuất đầu (Lỗi chắc chắn → Lỗi; Không rõ → Chưa rõ).</summary>
        private static void Apply(EInvoiceRecord rec, EInvoiceCallResult r, bool issuing)
        {
            switch (r.Kind)
            {
                case EInvoiceCallKind.Success:
                    EInvoiceStatus next = r.Status == EInvoiceStatus.NotIssued ? EInvoiceStatus.Succeeded : r.Status;
                    // Dòng đã bị thay thế: tra lại vẫn "đã cấp mã" ở nhà cung cấp nhưng trong app giữ Đã bị thay thế.
                    if (!(rec.Status == EInvoiceStatus.Replaced && next == EInvoiceStatus.Succeeded))
                        rec.Status = next;
                    rec.ProviderStatus = r.ProviderStatus ?? rec.ProviderStatus;
                    rec.ProviderInvoiceId = r.ProviderInvoiceId ?? rec.ProviderInvoiceId;
                    rec.Symbol = r.Symbol ?? rec.Symbol;
                    rec.TemplateCode = r.TemplateCode ?? rec.TemplateCode;
                    rec.InvoiceNumber = r.InvoiceNumber ?? rec.InvoiceNumber;
                    rec.TaxAuthorityCode = r.TaxAuthorityCode ?? rec.TaxAuthorityCode;
                    rec.LookupCode = r.LookupCode ?? rec.LookupCode;
                    rec.LastError = rec.Status == EInvoiceStatus.Rejected ? r.Message : null;
                    break;
                case EInvoiceCallKind.Failed:
                    if (issuing)
                        rec.Status = EInvoiceStatus.Failed;
                    rec.LastError = r.Message;
                    break;
                default:
                    if (issuing)
                        rec.Status = EInvoiceStatus.Unknown;
                    rec.LastError = string.IsNullOrEmpty(r.Message) ? "Không rõ kết quả. Bấm Kiểm tra lại." : r.Message + " Bấm Kiểm tra lại.";
                    break;
            }
        }

        /// <summary>
        /// Ghi dòng. Dòng thay thế vừa Thành công: cùng giao dịch chuyển dòng gốc sang Đã bị thay thế (nhả bill trước),
        /// rồi dòng thay thế giữ bill (nghiep-vu §6.1).
        /// </summary>
        private void Save(EInvoiceRecord rec, string user)
        {
            rec.ModifiedBy = user;
            rec.ModifiedAt = DbHelper.Now();
            if (rec.IsReplacement && rec.Status == EInvoiceStatus.Succeeded)
            {
                EInvoiceRecord original = _repo.GetRecord(rec.ReplacesId);
                if (original != null && original.Status != EInvoiceStatus.Replaced)
                {
                    original.Status = EInvoiceStatus.Replaced;
                    original.ModifiedBy = user;
                    original.ModifiedAt = rec.ModifiedAt;
                    _repo.UpdateRecords(original, rec);
                    Log(original.Id, "Bị thay thế", new EInvoiceCallResult { Kind = EInvoiceCallKind.Success, Message = "Thay bằng dòng " + rec.DedupKey });
                    return;
                }
            }
            _repo.UpdateRecord(rec);
        }

        private void TrySyncAutoDone(EInvoiceRecord rec)
        {
            if (rec == null || string.IsNullOrEmpty(rec.BillId))
                return;
            try
            {
                var autoRepo = new EInvoiceAutoRepository(_repo.FilePath);
                EInvoiceAutoItem item = autoRepo.GetByBillId(rec.BillId);
                if (item != null && item.State != EInvoiceAutoState.Done)
                {
                    item.State = EInvoiceAutoState.Done;
                    item.RecordId = rec.Id;
                    item.NextRetryAt = null;
                    item.Reason = null;
                    item.ModifiedAt = DbHelper.Now();
                    autoRepo.Update(item);
                    EInvoiceAutoSignal.Wake();
                }
            }
            catch
            {
            }
        }

        private void TryAuditIssuedOrReplaced(EInvoiceRecord rec, EInvoiceRecord original, UserSession actor)
        {
            if (rec == null)
                return;
            string objName = AuditText.EInvoiceObjectName(rec.BillNumber, rec.Symbol, rec.InvoiceNumber);
            string note;
            if (rec.IsReplacement)
            {
                EInvoiceRecord orig = original ?? _repo.GetRecord(rec.ReplacesId);
                note = AuditText.EInvoiceReplaced(
                    rec.BillNumber,
                    orig == null ? null : orig.Symbol,
                    orig == null ? null : orig.InvoiceNumber,
                    rec.Symbol,
                    rec.InvoiceNumber);
            }
            else
            {
                note = AuditText.EInvoiceIssued(rec.BillNumber, rec.Symbol, rec.InvoiceNumber);
            }
            TryAuditEInvoice(actor, rec.BillId, objName, note);
        }

        // Lưu vết sau khi lưu: không cùng transaction vì dữ liệu HĐĐT nằm ở file CSDL riêng (_repo.FilePath) khác DATA.FDB (_databasePath).
        private void TryAuditEInvoice(UserSession actor, string billId, string objectName, string note)
        {
            if (string.IsNullOrEmpty(_databasePath))
                return;
            try
            {
                string account = AuditText.ResolveAccount(actor);
                string userId = AuditText.ResolveUserId(actor);
                var logger = new ActivityLogger(_databasePath, account, userId);
                logger.WriteBatch(new[]
                {
                    new ActivityLogRequest
                    {
                        FunctionName = AuditText.FuncEInvoice,
                        Kind = ActivityKind.Khac,
                        BillId = billId ?? "",
                        TableName = AuditText.Clip(objectName),
                        Note = AuditText.Clip(note),
                        Account = account,
                        UserId = userId
                    }
                });
            }
            catch (Exception ex)
            {
                Trace.TraceWarning("Không ghi được lưu vết hóa đơn điện tử: " + ex.Message);
            }
        }
    }
}
