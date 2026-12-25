using System;
using System.Collections.Generic;
using System.IO;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Services
{
    /// <summary>
    /// Nghiệp vụ hỗ trợ nút "Xuất HĐĐT" trong hộp Thanh toán desktop và cảm ứng
    /// (docs/specs/hddt-appfood-kzpos §2.5, §4 Q1):
    /// - Kiểm tra trạng thái phát hành (không tạo file _HDDT.FDB khi chưa có, lỗi đọc trả false).
    /// - Đọc và kiểm tra người mua từ hồ sơ khách gắn bill trước khi ghi bill.
    /// - Đưa các bill đã thanh toán vào HDDT_TUDONG với NGUON = 1 và đánh thức hàng đợi.
    /// </summary>
    public static class EInvoicePaymentService
    {
        /// <summary>
        /// Chỉ trả true khi kết nối hiệu lực cho <paramref name="storeId"/> đang Bật phát hành (IsActive),
        /// nhà cung cấp đã hỗ trợ (Supported) và chế độ = Thủ công.
        /// Không tạo file _HDDT.FDB nếu chưa có; mọi lỗi đọc đều trả false để không chặn thanh toán.
        /// </summary>
        public static bool CanOfferAtPayment(string databasePath, string storeId)
        {
            if (string.IsNullOrWhiteSpace(databasePath) || !FeatureGate.Has(FeaturePart.Hddt))
                return false;
            try
            {
                string einvPath = EInvoiceStore.PathFor(databasePath);
                if (!File.Exists(einvPath))
                    return false;
                var svc = new EInvoiceService(databasePath);
                List<EInvoiceConnection> conns = svc.LoadConnections();
                EInvoiceConnection eff = EInvoiceAutoRules.ResolveActiveConnection(conns, storeId);
                return EInvoiceAutoRules.IsConnectionManualPublishing(eff);
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Lấy người mua mặc định từ DKHACHHANG theo đúng luật <see cref="EInvoiceBuyerRules.DefaultFor"/>
        /// và kiểm bằng <see cref="EInvoiceBuyerRules.Validate"/>.
        /// Trả false nếu không tìm thấy khách hàng (để ExecutePayment kiểm tra tồn tại như cũ).
        /// </summary>
        public static bool PrepareBuyerForCustomer(
            string databasePath,
            string customerId,
            out EInvoiceBuyer buyer,
            out string validationError)
        {
            buyer = null;
            validationError = null;
            if (string.IsNullOrWhiteSpace(databasePath) || string.IsNullOrWhiteSpace(customerId))
                return false;

            CustomerRow customer = new CustomerRepository(databasePath).LoadCustomer(customerId.Trim());
            if (customer == null)
                return false;

            buyer = EInvoiceBuyerRules.Normalize(EInvoiceBuyerRules.DefaultForCustomer(customer));
            validationError = EInvoiceBuyerRules.Validate(buyer);
            return true;
        }

        /// <summary>
        /// Đưa từng bill trong <paramref name="billIds"/> vào bảng HDDT_TUDONG (NGUON = 1) sau khi ExecutePayment trả Ok,
        /// rồi đánh thức hàng đợi. Không nằm trong transaction của bill (file HĐĐT riêng).
        /// </summary>
        public static void EnqueueFromPayment(
            string databasePath,
            IList<string> billIds,
            string storeId,
            EInvoiceBuyer buyer,
            string needsManualReason)
        {
            if (string.IsNullOrWhiteSpace(databasePath) || billIds == null || billIds.Count == 0)
                return;

            string filePath = EInvoiceStore.EnsureCreated(databasePath);
            var autoRepo = new EInvoiceAutoRepository(filePath);
            DateTime now = DbHelper.Now();
            bool needsManual = !string.IsNullOrWhiteSpace(needsManualReason);
            string encodedBuyer = !needsManual && buyer != null
                ? EInvoiceBuyerRules.Encode(EInvoiceBuyerRules.Normalize(buyer))
                : null;
            string sid = storeId ?? "";

            foreach (string billId in billIds)
            {
                if (string.IsNullOrWhiteSpace(billId))
                    continue;
                autoRepo.InsertIfMissing(new EInvoiceAutoItem
                {
                    BillId = billId,
                    StoreId = sid,
                    State = needsManual ? EInvoiceAutoState.NeedsManual : EInvoiceAutoState.Waiting,
                    Attempts = 0,
                    NextRetryAt = needsManual ? (DateTime?)null : now,
                    Reason = needsManual ? needsManualReason.Trim() : null,
                    CreatedAt = now,
                    ModifiedAt = now,
                    Source = EInvoiceAutoSource.PaymentDialog,
                    BuyerData = encodedBuyer
                });
            }

            EInvoiceAutoSignal.Wake();
        }
    }
}
