using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Services
{
    /// <summary>
    /// Phần kết nối tự động, kiểm tra kết nối, giải mã secret và đẩy trạng thái lên hãng của <see cref="AppFoodService"/>
    /// (docs/specs/appfood-polling/nghiep-vu.md §1, §2, §4, §5).
    /// </summary>
    public sealed partial class AppFoodService
    {
        /// <summary>Đọc mọi dòng kết nối đã lưu (kể cả mọi cửa hàng) khi file _APPFOOD.FDB đã tồn tại; KHÔNG tạo file mới.</summary>
        public static List<AppFoodConnection> LoadConnectionsIfExists(string databasePath)
        {
            var empty = new List<AppFoodConnection>();
            if (string.IsNullOrWhiteSpace(databasePath))
                return empty;
            try
            {
                string path = AppFoodStore.PathFor(databasePath);
                if (!File.Exists(path))
                    return empty;
                AppFoodStore.EnsureCreated(databasePath);
                return DecodeConnections(new AppFoodRepository(path).LoadConnectionRows());
            }
            catch (Exception)
            {
                return empty;
            }
        }

        /// <summary>Toàn bộ dòng kết nối đã lưu trong AF_KETNOI (đã giải mã secret và tham số trong bộ nhớ).</summary>
        public List<AppFoodConnection> LoadAllSavedConnections()
        {
            return DecodeConnections(_repo.LoadConnectionRows());
        }

        /// <summary>Danh sách 4 nền tảng của một cửa hàng (storeId rỗng = dùng chung), điền mặc định cho nền tảng chưa lưu.</summary>
        public List<AppFoodConnection> LoadConnections(string storeId)
        {
            string targetStore = storeId ?? "";
            List<AppFoodConnection> saved = LoadAllSavedConnections();
            var list = new List<AppFoodConnection>();
            foreach (AppFoodPlatform p in Enum.GetValues(typeof(AppFoodPlatform)))
            {
                AppFoodConnection c = saved.FirstOrDefault(x =>
                    x.Platform == p && string.Equals(x.StoreId ?? "", targetStore, StringComparison.OrdinalIgnoreCase));
                IAppFoodProvider provider = AppFoodProviderRegistry.Get(p);
                if (c == null)
                {
                    c = new AppFoodConnection
                    {
                        Platform = p,
                        StoreId = targetStore,
                        Enabled = true,
                        Automatic = false,
                        NewOrderWarnMinutes = AppFoodRules.DefaultWarnMinutes,
                        PollSeconds = AppFoodSyncRules.DefaultPollSeconds,
                        AutoAccept = false,
                        AutoAcceptSeconds = AppFoodSyncRules.DefaultAutoAcceptSeconds,
                        ConnState = provider.Supported ? AppFoodConnState.WaitingConfig : AppFoodConnState.Unsupported
                    };
                }
                else if (!provider.Supported && c.ConnState != AppFoodConnState.Unsupported)
                {
                    c.ConnState = AppFoodConnState.Unsupported;
                }
                list.Add(c);
            }
            return list;
        }

        public AppFoodResult SaveConnection(AppFoodConnection c)
        {
            return SaveConnection(c, c != null && c.Automatic);
        }

        /// <summary>
        /// Lưu cấu hình kết nối (chỉ admin): kiểm tra hợp lệ, mã hóa DPAPI ClientSecret và THAMSO,
        /// đặt lại trạng thái lỗi để luồng nền chạy lại, và phát tín hiệu cho poller. Không ghi secret ra nhật ký.
        /// </summary>
        public AppFoodResult SaveConnection(AppFoodConnection c, bool testedOk)
        {
            if (!_session.IsAdmin)
                return AppFoodResult.Fail("Chỉ quản trị viên được đổi cấu hình AppFood.");

            IAppFoodProvider provider = AppFoodProviderRegistry.Get(c.Platform);
            string err = AppFoodSyncRules.ValidateConnection(c, provider, testedOk);
            if (err != null)
                return AppFoodResult.Fail(err);

            c.StoreId = c.StoreId ?? "";
            c.ReceiveStoreId = (c.ReceiveStoreId ?? "").Trim();
            c.AccountName = (c.AccountName ?? "").Trim();
            c.MerchantId = (c.MerchantId ?? "").Trim();
            c.ClientId = (c.ClientId ?? "").Trim();
            c.ModifiedBy = UserName;
            c.PollSeconds = AppFoodSyncRules.ClampPollSeconds(c.PollSeconds);
            c.AutoAcceptSeconds = AppFoodSyncRules.ClampAutoAcceptSeconds(c.AutoAcceptSeconds);
            c.ConnState = provider.Supported ? AppFoodConnState.WaitingConfig : AppFoodConnState.Unsupported;
            c.LastError = null;
            c.DisconnectedSince = null;

            string protectedSecret = AppFoodSecretProtector.Protect(c.ClientSecret);
            string protectedSettings = AppFoodSecretProtector.ProtectSettings(c.Settings);
            _repo.SaveConnection(c, protectedSecret, protectedSettings);

            string modeText = c.Automatic ? "Tự động (" + c.PollSeconds + "s)" : "Thủ công";
            string autoText = c.AutoAccept ? ", tự nhận " + c.AutoAcceptSeconds + "s" : "";
            _repo.AddLog(c.Platform, "", "", "Cấu hình",
                (c.Enabled ? "Bật" : "Tắt") + ", " + modeText + autoText + ", cảnh báo " + c.NewOrderWarnMinutes + " phút",
                UserName);

            string platformName = AppFoodText.Platform(c.Platform);
            TryAudit("", platformName, AuditText.AppFoodConnectionSaved(platformName, c.Enabled, c.NewOrderWarnMinutes));
            AppFoodPollerSignal.ConfigChanged();
            return new AppFoodResult { Ok = true };
        }

        /// <summary>Kiểm tra kết nối hãng (nghiep-vu.md §2, §6). Thành công khi đang AuthError thì xóa lỗi để poller chạy lại.</summary>
        public AppFoodCallResult TestConnection(AppFoodConnection c)
        {
            if (c == null)
                return AppFoodCallResult.Fail("Thiếu cấu hình kết nối.");
            IAppFoodProvider provider = AppFoodProviderRegistry.Get(c.Platform);
            AppFoodCallResult res;
            try
            {
                res = provider.TestConnection(c) ?? AppFoodCallResult.Fail("Không có phản hồi từ hãng.");
            }
            catch (Exception ex)
            {
                res = AppFoodCallResult.Unclear("Lỗi kiểm tra kết nối: " + UserError.Text(ex));
            }
            string logResult = res.Kind == AppFoodCallKind.Success
                ? (string.IsNullOrEmpty(res.StoreName) ? "OK" : "OK (" + res.StoreName + ")")
                : (res.Kind + ": " + (res.Message ?? ""));
            _repo.AddLog(c.Platform, "", "", "Kiểm tra kết nối", logResult, UserName);

            if (res.Kind == AppFoodCallKind.Success)
            {
                AppFoodConnection existing = LoadAllSavedConnections().FirstOrDefault(x =>
                    x.Platform == c.Platform && string.Equals(x.StoreId ?? "", c.StoreId ?? "", StringComparison.OrdinalIgnoreCase));
                if (existing != null && existing.ConnState == AppFoodConnState.AuthError)
                {
                    _repo.SaveConnectionSyncState(existing.Platform, existing.StoreId, null, false,
                        AppFoodConnState.WaitingConfig, null, existing.LastOkAt, null);
                    AppFoodPollerSignal.ConfigChanged();
                }
            }
            return res;
        }

        /// <summary>
        /// Chuyển trạng thái theo bảng (nghiep-vu.md §4, AC5): với đơn từ Hãng/Giả lập thì gọi hãng TRƯỚC.
        /// - Failed/AuthError/RateLimited: giữ trạng thái cũ, trả lỗi.
        /// - Unknown: đổi trạng thái kèm cờ CHUAXACNHAN.
        /// - Success (hoặc đơn Thủ công): đổi trạng thái, xóa cờ CHUAXACNHAN.
        /// </summary>
        public AppFoodResult ChangeStatus(string orderId, AppFoodStatus to, string reason, string cancelledBy)
        {
            return ChangeStatusCore(orderId, to, reason, cancelledBy, UserName, null);
        }

        /// <summary>Tự nhận đơn từ luồng nền (nghiep-vu.md §5): đi đúng đường Xác nhận như nút tay, người thực hiện "Tự nhận".</summary>
        public AppFoodResult ConfirmAutoAccept(AppFoodOrder order, AppFoodConnection cfg)
        {
            if (order == null)
                return AppFoodResult.Fail("Thiếu đơn.");
            return ChangeStatusCore(order.Id, AppFoodStatus.Accepted, null, null, "Tự nhận", cfg);
        }

        private AppFoodResult ChangeStatusCore(
            string orderId,
            AppFoodStatus to,
            string reason,
            string cancelledBy,
            string actorName,
            AppFoodConnection explicitConn)
        {
            AppFoodOrder o = _repo.GetOrder(orderId);
            if (o == null)
                return AppFoodResult.Fail("Không tìm thấy đơn.");
            if (!AppFoodRules.CanChange(o.Status, to))
                return AppFoodResult.Fail("Không thể chuyển từ \"" + AppFoodText.Status(o.Status) + "\" sang \"" + AppFoodText.Status(to) + "\".");
            reason = (reason ?? "").Trim();
            if (AppFoodRules.NeedsReason(to) && reason.Length == 0)
                return AppFoodResult.Fail("Nhập lý do.");

            bool unconfirmed = false;
            string logResult = "OK";
            string warningMsg = null;

            if (o.Source != AppFoodSource.Manual)
            {
                AppFoodConnection cfg = explicitConn ?? ResolveConnection(LoadAllSavedConnections(), o.Platform, o.StoreId ?? CurrentStoreId());
                IAppFoodProvider provider = AppFoodProviderRegistry.Get(o.Platform);
                AppFoodCallResult call = PushToPlatform(provider, cfg, o, to, reason);
                if (call.Kind == AppFoodCallKind.Failed || call.Kind == AppFoodCallKind.AuthError || call.Kind == AppFoodCallKind.RateLimited)
                {
                    string err = string.IsNullOrEmpty(call.Message) ? "Hãng từ chối đổi trạng thái." : call.Message;
                    _repo.AddLog(o.Platform, o.PlatformOrderId, o.Id,
                        "Đẩy trạng thái (" + AppFoodText.Status(to) + ")", call.Kind + ": " + err, actorName);
                    return AppFoodResult.Fail(err);
                }
                if (call.Kind == AppFoodCallKind.Unknown)
                {
                    unconfirmed = true;
                    string msg = string.IsNullOrEmpty(call.Message) ? "Không rõ kết quả từ hãng." : call.Message;
                    logResult = "Chưa xác nhận với hãng: " + msg;
                    warningMsg = "Đã đổi sang \"" + AppFoodText.Status(to) + "\" trong phần mềm nhưng chưa xác nhận được với hãng: " + msg;
                }
            }

            AppFoodStatus from = o.Status;
            string saveReason = AppFoodRules.NeedsReason(to) ? reason : null;
            string saveBy = AppFoodRules.NeedsReason(to) ? (string.IsNullOrEmpty(cancelledBy) ? "Quán" : cancelledBy) : null;
            if (!_repo.UpdateStatus(orderId, from, to, saveReason, saveBy, actorName, unconfirmed, logResult))
                return AppFoodResult.Fail("Đơn vừa được đổi trạng thái ở máy khác. Tải lại danh sách.");

            o.Status = to;
            o.Unconfirmed = unconfirmed;
            if (AppFoodRules.NeedsReason(to))
            {
                o.CancelReason = saveReason ?? "";
                o.CancelledBy = saveBy ?? "";
            }

            if (to == AppFoodStatus.Accepted)
                KdsService.TrySendAppFoodOrder(_session.DatabasePath, o, LoadProductGroupMap(), actorName);
            else if (to == AppFoodStatus.Cancelled)
                KdsService.TryCancelAppFoodOrder(_session.DatabasePath, o, actorName);

            string platformName = AppFoodText.Platform(o.Platform);
            string note = (to == AppFoodStatus.Cancelled || to == AppFoodStatus.Rejected)
                ? AuditText.AppFoodOrderCancelled(platformName, o.PlatformOrderId, AppFoodText.Status(to), reason)
                : AuditText.AppFoodOrderStatusChanged(platformName, o.PlatformOrderId, AppFoodText.Status(from), AppFoodText.Status(to));
            TryAudit(o.Id, platformName + " " + o.PlatformOrderId, note);
            return new AppFoodResult { Ok = true, Order = o, Message = warningMsg };
        }

        private static AppFoodCallResult PushToPlatform(
            IAppFoodProvider provider,
            AppFoodConnection cfg,
            AppFoodOrder order,
            AppFoodStatus to,
            string reason)
        {
            if (provider == null)
                return AppFoodCallResult.Ok();
            try
            {
                switch (to)
                {
                    case AppFoodStatus.Accepted: return provider.Confirm(cfg, order) ?? AppFoodCallResult.Ok();
                    case AppFoodStatus.Rejected: return provider.Reject(cfg, order, reason) ?? AppFoodCallResult.Ok();
                    case AppFoodStatus.Preparing: return AppFoodCallResult.Ok();
                    case AppFoodStatus.Ready: return provider.MarkReady(cfg, order) ?? AppFoodCallResult.Ok();
                    case AppFoodStatus.Completed: return provider.Complete(cfg, order) ?? AppFoodCallResult.Ok();
                    case AppFoodStatus.Cancelled: return provider.Cancel(cfg, order, reason) ?? AppFoodCallResult.Ok();
                    default: return AppFoodCallResult.Ok();
                }
            }
            catch (Exception ex)
            {
                return AppFoodCallResult.Unclear("Lỗi gọi hãng: " + UserError.Text(ex));
            }
        }

        private static List<AppFoodConnection> DecodeConnections(List<AppFoodConnectionRow> rows)
        {
            var list = new List<AppFoodConnection>(rows.Count);
            foreach (AppFoodConnectionRow row in rows)
            {
                AppFoodConnection c = row.Connection;
                c.ClientSecret = AppFoodSecretProtector.Unprotect(row.ProtectedClientSecret) ?? "";
                c.Settings = AppFoodSecretProtector.UnprotectSettings(row.ProtectedSettings);
                list.Add(c);
            }
            return list;
        }
    }
}
