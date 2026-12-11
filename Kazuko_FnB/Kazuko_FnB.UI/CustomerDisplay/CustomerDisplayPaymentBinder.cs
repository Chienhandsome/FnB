using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Services.CustomerDisplay;
using Kazuko_FnB.Services.Remote;
using Kazuko_FnB.UI.Dialogs;

namespace Kazuko_FnB.UI.CustomerDisplay
{
    /// <summary>
    /// Gắn hộp thoại thanh toán (<see cref="ICustomerDisplayPaymentSource"/>: desktop hoặc cảm ứng) với
    /// <see cref="CustomerDisplayHub"/> và <see cref="PoleDisplayWriter"/>:
    /// - Khi mở hộp thanh toán: đẩy Bill lên màn hình phụ (chạy nền) và gửi THANH TOAN / tổng ra cây giá.
    /// - Khi đổi ô Chuyển khoản / Tài khoản ngân hàng / Khách hàng: cập nhật lại VietQR và Tổng phải trả.
    /// - Khi thanh toán thành công (MarkPaid): chuyển màn hình phụ sang Cảm ơn với số đã trả.
    /// - Khi đóng hộp không trả (Dispose mà chưa MarkPaid): chuyển về Chờ.
    /// Mọi lỗi đều được nuốt và ghi Trace, không bao giờ chặn thanh toán.
    /// </summary>
    internal sealed class CustomerDisplayPaymentBinder : IDisposable
    {
        private readonly ICustomerDisplayPaymentSource _dialog;
        private readonly PaymentDialogContext _ctx;
        private readonly TableService _tableService;
        private readonly string _databasePath;
        private readonly string _billCode;

        private int _seq;
        private volatile bool _disposed;
        private volatile bool _paid;
        private decimal _lastNetDue;

        private CustomerDisplayPaymentBinder(
            ICustomerDisplayPaymentSource dialog,
            PaymentDialogContext ctx,
            IList<ServiceOrderHeader> preloadedBills,
            TableService tableService,
            string databasePath)
        {
            _dialog = dialog;
            _ctx = ctx;
            _tableService = tableService;
            _databasePath = databasePath ?? "";
            _billCode = ResolveBillCode(ctx, preloadedBills);

            PaymentDisplayState initial = dialog.GetCurrentDisplayState();
            _lastNetDue = initial.NetDue;
            dialog.DisplayStateChanged += OnDisplayStateChanged;

            try
            {
                PoleDisplayWriter.Current.NotifyPaymentTotal(initial.NetDue);
            }
            catch (Exception ex)
            {
                Trace.TraceWarning("PoleDisplay NotifyPaymentTotal failed: " + ex.Message);
            }

            PushInitialBillAsync(preloadedBills, initial);
        }

        public static CustomerDisplayPaymentBinder Bind(
            ICustomerDisplayPaymentSource dialog,
            PaymentDialogContext ctx,
            IList<ServiceOrderHeader> preloadedBills,
            TableService tableService,
            string databasePath)
        {
            if (dialog == null || ctx == null)
                return null;
            try
            {
                return new CustomerDisplayPaymentBinder(dialog, ctx, preloadedBills, tableService, databasePath);
            }
            catch (Exception ex)
            {
                Trace.TraceWarning("CustomerDisplayPaymentBinder.Bind failed: " + ex.Message);
                return null;
            }
        }

        public void MarkPaid(PaymentExecutionResult result)
        {
            _paid = true;
            Interlocked.Increment(ref _seq);
            try
            {
                decimal paidAmount = CustomerDisplaySnapshotBuilder.ResolvePaidAmount(result, _lastNetDue);
                CustomerDisplayHub.Instance.ShowThanks(paidAmount);
            }
            catch (Exception ex)
            {
                Trace.TraceWarning("CustomerDisplay ShowThanks failed: " + ex.Message);
            }
        }

        private void PushInitialBillAsync(IList<ServiceOrderHeader> preloadedBills, PaymentDisplayState initial)
        {
            int token = Interlocked.Increment(ref _seq);
            var preloadedCopy = preloadedBills != null ? new List<ServiceOrderHeader>(preloadedBills) : new List<ServiceOrderHeader>();

            Task.Run(delegate
            {
                try
                {
                    List<ServiceOrderHeader> orderedBills = ResolveOrderedBills(preloadedCopy);
                    CustomerDisplayVietQr qr = BuildVietQr(initial.TransferAmount, initial.BankAccountId);
                    CustomerDisplayBillSnapshot snapshot = CustomerDisplaySnapshotBuilder.BuildBillSnapshot(
                        _ctx,
                        orderedBills,
                        initial.NetDue,
                        initial.OldDebt,
                        qr);

                    if (_disposed || _paid || Volatile.Read(ref _seq) != token)
                        return;

                    CustomerDisplayHub.Instance.ShowBill(snapshot);
                }
                catch (Exception ex)
                {
                    Trace.TraceWarning("CustomerDisplay PushInitialBillAsync failed: " + ex.Message);
                }
            });
        }

        private void OnDisplayStateChanged(object sender, PaymentDisplayState state)
        {
            if (_disposed || _paid || state == null)
                return;

            _lastNetDue = state.NetDue;
            int token = Interlocked.Increment(ref _seq);
            decimal netDue = state.NetDue;
            decimal oldDebt = state.OldDebt;
            decimal transfer = state.TransferAmount;
            string accountId = state.BankAccountId ?? "";

            Task.Run(delegate
            {
                try
                {
                    CustomerDisplayVietQr qr = BuildVietQr(transfer, accountId);
                    if (_disposed || _paid || Volatile.Read(ref _seq) != token)
                        return;
                    CustomerDisplayHub.Instance.UpdateTransfer(netDue, oldDebt, qr);
                }
                catch (Exception ex)
                {
                    Trace.TraceWarning("CustomerDisplay UpdateTransfer failed: " + ex.Message);
                }
            });
        }

        private List<ServiceOrderHeader> ResolveOrderedBills(List<ServiceOrderHeader> preloaded)
        {
            var byId = new Dictionary<string, ServiceOrderHeader>(StringComparer.Ordinal);
            if (preloaded != null)
            {
                for (int i = 0; i < preloaded.Count; i++)
                {
                    ServiceOrderHeader h = preloaded[i];
                    if (h != null && !string.IsNullOrEmpty(h.Id))
                        byId[h.Id] = h;
                }
            }

            var ordered = new List<ServiceOrderHeader>();
            if (_ctx.Bills != null && _ctx.Bills.Count > 0)
            {
                for (int i = 0; i < _ctx.Bills.Count; i++)
                {
                    PaymentBillSlice slice = _ctx.Bills[i];
                    if (slice == null || string.IsNullOrEmpty(slice.BillId))
                        continue;

                    ServiceOrderHeader bill;
                    if (!byId.TryGetValue(slice.BillId, out bill) && _tableService != null)
                    {
                        try { bill = _tableService.LoadBill(slice.BillId); }
                        catch { bill = null; }
                    }
                    if (bill != null)
                        ordered.Add(bill);
                }
            }
            else if (preloaded != null)
            {
                ordered.AddRange(preloaded);
            }
            return ordered;
        }

        private CustomerDisplayVietQr BuildVietQr(decimal transferAmount, string accountId)
        {
            if (transferAmount <= 0m || string.IsNullOrWhiteSpace(accountId) || string.IsNullOrWhiteSpace(_databasePath))
                return null;

            VietQrAccountConfig cfg = new VietQrAccountStore(_databasePath).FindConfigured(accountId);
            if (cfg == null)
                return null;

            string accName = "";
            if (_ctx.BankAccounts != null)
            {
                for (int i = 0; i < _ctx.BankAccounts.Count; i++)
                {
                    LookupItem item = _ctx.BankAccounts[i];
                    if (item != null && string.Equals(item.Id, accountId, StringComparison.Ordinal))
                    {
                        accName = item.Name ?? "";
                        break;
                    }
                }
            }

            return CustomerDisplaySnapshotBuilder.BuildVietQr(cfg, accName, transferAmount, _billCode);
        }

        private static string ResolveBillCode(PaymentDialogContext ctx, IList<ServiceOrderHeader> preloaded)
        {
            if (ctx != null && ctx.Bills != null && ctx.Bills.Count > 0)
            {
                for (int i = 0; i < ctx.Bills.Count; i++)
                {
                    if (ctx.Bills[i] != null && string.Equals(ctx.Bills[i].BillId, ctx.PrimaryBillId, StringComparison.Ordinal))
                    {
                        string n = (ctx.Bills[i].BillName ?? "").Trim();
                        if (n.Length > 0)
                            return n;
                    }
                }
                string first = (ctx.Bills[0].BillName ?? "").Trim();
                if (first.Length > 0)
                    return first;
            }
            if (preloaded != null && preloaded.Count > 0 && preloaded[0] != null)
                return (preloaded[0].Name ?? "").Trim();
            return "";
        }

        public void Dispose()
        {
            if (_disposed)
                return;
            _disposed = true;
            Interlocked.Increment(ref _seq);

            try { _dialog.DisplayStateChanged -= OnDisplayStateChanged; }
            catch { }

            if (!_paid)
            {
                try { CustomerDisplayHub.Instance.ShowIdle(); }
                catch (Exception ex) { Trace.TraceWarning("CustomerDisplay ShowIdle failed: " + ex.Message); }
            }
        }
    }
}
