using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Services
{
    public enum EInvoiceAutoAction
    {
        CallIssue,
        CallCheckAgain,
        CallSendPending,
        MarkDone,
        MarkNeedsManual,
        WaitWithoutCall
    }

    public sealed class EInvoiceAutoDecision
    {
        public EInvoiceAutoAction Action { get; set; }
        public string RecordId { get; set; }
        public string Reason { get; set; }
    }

    public sealed class EInvoiceAutoOutcome
    {
        public EInvoiceAutoState NextState { get; set; }
        public int NextAttempts { get; set; }
        public DateTime? NextRetryAt { get; set; }
        public string Reason { get; set; }
        public bool CallSendPendingNow { get; set; }
        public bool PauseStoreThisRound { get; set; }
    }

    /// <summary>
    /// Luật thuần cho HĐĐT tự động (docs/specs/hddt-tu-dong/nghiep-vu.md §1–§7):
    /// không gọi CSDL, không gọi mạng, mọi hàm phụ thuộc giờ đều nhận đồng hồ làm tham số.
    /// </summary>
    public static class EInvoiceAutoRules
    {
        public const int MaxAttempts = 8;
        public const int BatchLimit = 20;
        public const int PollIntervalSeconds = 60;
        public const string StepIssue = "Issue";
        public const string StepCheckAgain = "CheckAgain";
        public const string StepSendPending = "SendPending";
        public const string AutoActorSuffix = " (tự động)";
        public const string IneligibleReason = "Bill không còn đủ điều kiện";

        private static readonly int[] RetryDelaysMinutes = { 2, 5, 15, 30, 60 };

        /// <summary>Kiểm nhà cung cấp và trạng thái Đang dùng có được bật chế độ Tự động không (§1, Q2).</summary>
        public static string CheckAutoAllowed(bool isActive, IEInvoiceProvider provider)
        {
            if (provider == null)
                return CheckAutoAllowed(isActive, null, false, null);
            return CheckAutoAllowed(isActive, provider.Code, provider.Supported, provider.DisplayName);
        }

        public static string CheckAutoAllowed(bool isActive, string providerCode, bool providerSupported, string providerDisplayName)
        {
            if (!isActive)
                return "Chỉ bật Tự động khi kết nối đang ở trạng thái Đang dùng.";
            if (string.IsNullOrEmpty(providerCode) || !providerSupported)
                return (string.IsNullOrEmpty(providerDisplayName) ? "Nhà cung cấp" : providerDisplayName)
                    + " chưa được hỗ trợ, chưa bật được chế độ Tự động.";
            if (string.Equals(providerCode, MobifoneEInvoiceProvider.ProviderCode, StringComparison.OrdinalIgnoreCase))
                return "MobiFone chưa có khóa chống trùng nên chưa bật được chế độ Tự động.";
            return null;
        }

        /// <summary>
        /// Áp luật đổi chế độ phát hành trước khi lưu kết nối (§1). Trả thông báo lỗi hoặc null nếu hợp lệ.
        /// Bỏ Đang dùng thì ép về Thủ công; chuyển Thủ công → Tự động thì đặt MOCTUDONG = now; tắt thì giữ MOCTUDONG.
        /// </summary>
        public static string ApplyModeRules(
            EInvoiceConnection existing,
            EInvoiceConnection incoming,
            IEInvoiceProvider provider,
            DateTime now,
            out bool modeChanged)
        {
            modeChanged = false;
            if (incoming == null)
                return "Thiếu thông tin kết nối.";

            EInvoiceIssueMode oldMode = existing == null ? EInvoiceIssueMode.Manual : existing.Mode;
            DateTime? oldSince = existing == null ? incoming.AutoSince : existing.AutoSince;

            if (!incoming.IsActive)
            {
                incoming.Mode = EInvoiceIssueMode.Manual;
                incoming.AutoSince = oldSince;
                modeChanged = oldMode != incoming.Mode;
                return null;
            }

            if (incoming.Mode == EInvoiceIssueMode.Auto)
            {
                string err = CheckAutoAllowed(true, provider);
                if (err != null)
                    return err;
                incoming.AutoSince = oldMode == EInvoiceIssueMode.Auto
                    ? (oldSince ?? now)
                    : now;
            }
            else
            {
                incoming.AutoSince = oldSince;
            }

            modeChanged = oldMode != incoming.Mode;
            return null;
        }

        /// <summary>
        /// Tìm kết nối đang dùng cho một cửa hàng theo đúng luật EInvoiceService.GetActiveConnection:
        /// ưu tiên dòng đang dùng khớp cửa hàng, không có thì lấy dòng dùng chung (StoreId rỗng).
        /// </summary>
        public static EInvoiceConnection ResolveActiveConnection(IList<EInvoiceConnection> connections, string storeId)
        {
            if (connections == null || connections.Count == 0)
                return null;
            string sid = storeId ?? "";
            EInvoiceConnection specific = connections.FirstOrDefault(
                x => x.IsActive && string.Equals(x.StoreId ?? "", sid, StringComparison.OrdinalIgnoreCase));
            return specific ?? connections.FirstOrDefault(x => x.IsActive && string.IsNullOrEmpty(x.StoreId));
        }

        public static bool IsConnectionAutoEnabled(EInvoiceConnection conn)
        {
            if (conn == null || !conn.IsActive || conn.Mode != EInvoiceIssueMode.Auto || !conn.AutoSince.HasValue)
                return false;
            IEInvoiceProvider p = EInvoiceProviderRegistry.Find(conn.ProviderCode);
            return CheckAutoAllowed(true, p) == null;
        }

        /// <summary>True khi kết nối đang bật phát hành và nhà cung cấp đã được hỗ trợ (dùng cho hàng đợi NGUON = 1).</summary>
        public static bool IsConnectionPublishingEnabled(EInvoiceConnection conn)
        {
            if (conn == null || !conn.IsActive)
                return false;
            IEInvoiceProvider p = EInvoiceProviderRegistry.Find(conn.ProviderCode);
            return p != null && p.Supported;
        }

        /// <summary>True khi cửa hàng đang phát hành ở chế độ Thủ công → hiện nút "Xuất HĐĐT" trong hộp Thanh toán (§2.5).</summary>
        public static bool IsConnectionManualPublishing(EInvoiceConnection conn)
        {
            return IsConnectionPublishingEnabled(conn) && conn.Mode == EInvoiceIssueMode.Manual;
        }

        /// <summary>
        /// Kiểm một dòng HDDT_TUDONG có được hàng đợi xử lý với kết nối hiệu lực hiện tại hay không:
        /// NGUON = 1 (từ hộp Thanh toán) chỉ cần kết nối đang phát hành (kể cả Thủ công);
        /// NGUON = 0 (tự động) giữ nguyên luật cũ (chỉ khi Tự động).
        /// </summary>
        public static bool CanQueueProcessItem(EInvoiceAutoItem item, EInvoiceConnection effConn)
        {
            if (item == null || effConn == null)
                return false;
            if (item.Source == EInvoiceAutoSource.PaymentDialog)
                return IsConnectionPublishingEnabled(effConn);
            return IsConnectionAutoEnabled(effConn);
        }

        /// <summary>Số phút chờ sau lần thử thất bại thứ <paramref name="attemptNumber"/> (1..7): 2, 5, 15, 30, 60, 60...</summary>
        public static int GetRetryDelayMinutes(int attemptNumber)
        {
            if (attemptNumber <= 1)
                return RetryDelaysMinutes[0];
            int idx = attemptNumber - 1;
            return idx < RetryDelaysMinutes.Length
                ? RetryDelaysMinutes[idx]
                : RetryDelaysMinutes[RetryDelaysMinutes.Length - 1];
        }

        public static DateTime ComputeNextRetryAt(int attemptNumber, DateTime now)
        {
            return now.AddMinutes(GetRetryDelayMinutes(attemptNumber));
        }

        /// <summary>Chỉ được xuất lại sau Lỗi khi lượt vừa rồi là CheckAgain (nhà cung cấp xác nhận không có, §6).</summary>
        public static bool CanReissueAfterFailed(string lastStep)
        {
            return string.Equals(lastStep, StepCheckAgain, StringComparison.Ordinal);
        }

        /// <summary>Quyết định bước tiếp theo cho một dòng Waiting trước khi gọi EInvoiceService (§4, §6, §8).</summary>
        public static EInvoiceAutoDecision DecideBeforeCall(
            EInvoiceAutoItem item,
            EInvoiceRecord holding,
            EInvoiceRecord lastRecord)
        {
            if (holding != null)
            {
                if (holding.Status == EInvoiceStatus.Succeeded || holding.Status == EInvoiceStatus.Replaced)
                    return new EInvoiceAutoDecision { Action = EInvoiceAutoAction.MarkDone, RecordId = holding.Id };

                bool belongsToQueue =
                    (!string.IsNullOrEmpty(item.RecordId) && string.Equals(holding.Id, item.RecordId, StringComparison.Ordinal))
                    || (string.IsNullOrEmpty(item.RecordId) && IsAutoUserName(holding.CreatedBy));

                if (!belongsToQueue)
                    return new EInvoiceAutoDecision { Action = EInvoiceAutoAction.MarkDone, RecordId = holding.Id };

                if (holding.Status == EInvoiceStatus.Unknown)
                    return new EInvoiceAutoDecision { Action = EInvoiceAutoAction.CallCheckAgain, RecordId = holding.Id };
                if (holding.Status == EInvoiceStatus.Created)
                    return new EInvoiceAutoDecision { Action = EInvoiceAutoAction.CallSendPending, RecordId = holding.Id };
                if (holding.Status == EInvoiceStatus.Rejected)
                {
                    return new EInvoiceAutoDecision
                    {
                        Action = EInvoiceAutoAction.MarkNeedsManual,
                        RecordId = holding.Id,
                        Reason = string.IsNullOrEmpty(holding.LastError) ? "Hóa đơn bị cơ quan thuế từ chối." : holding.LastError
                    };
                }
                if (holding.Status == EInvoiceStatus.Sending)
                {
                    return new EInvoiceAutoDecision
                    {
                        Action = EInvoiceAutoAction.WaitWithoutCall,
                        RecordId = holding.Id,
                        Reason = "Hóa đơn đang gửi, chờ kiểm tra lại."
                    };
                }
                return new EInvoiceAutoDecision { Action = EInvoiceAutoAction.MarkDone, RecordId = holding.Id };
            }

            if (lastRecord != null && lastRecord.Status == EInvoiceStatus.Failed && !CanReissueAfterFailed(item.LastStep))
            {
                return new EInvoiceAutoDecision
                {
                    Action = EInvoiceAutoAction.MarkNeedsManual,
                    RecordId = lastRecord.Id,
                    Reason = string.IsNullOrEmpty(lastRecord.LastError) ? "Nhà cung cấp trả lỗi khi xuất hóa đơn." : lastRecord.LastError
                };
            }

            return new EInvoiceAutoDecision { Action = EInvoiceAutoAction.CallIssue };
        }

        /// <summary>Kiểm điều kiện bill và người mua ngay trước khi gọi Issue (§3, §6).</summary>
        public static EInvoiceAutoDecision DecideBeforeIssue(string billEligibleError, string buyerValidateError)
        {
            if (!string.IsNullOrEmpty(billEligibleError))
                return new EInvoiceAutoDecision { Action = EInvoiceAutoAction.MarkDone, Reason = IneligibleReason };
            if (!string.IsNullOrEmpty(buyerValidateError))
            {
                return new EInvoiceAutoDecision
                {
                    Action = EInvoiceAutoAction.MarkNeedsManual,
                    Reason = "Thông tin người mua chưa đủ: " + buyerValidateError
                };
            }
            return new EInvoiceAutoDecision { Action = EInvoiceAutoAction.CallIssue };
        }

        /// <summary>Bảng xử lý kết quả sau khi gọi Issue / SendPending / CheckAgain (§6).</summary>
        public static EInvoiceAutoOutcome EvaluateResult(
            string step,
            EInvoiceRecord rec,
            int currentAttempts,
            DateTime now)
        {
            if (rec == null)
                return ScheduleRetry(currentAttempts + 1, now, "Không đọc được kết quả hóa đơn.", true);

            switch (rec.Status)
            {
                case EInvoiceStatus.Succeeded:
                case EInvoiceStatus.Replaced:
                    return new EInvoiceAutoOutcome
                    {
                        NextState = EInvoiceAutoState.Done,
                        NextAttempts = currentAttempts,
                        NextRetryAt = null,
                        Reason = null
                    };

                case EInvoiceStatus.Created:
                    if (string.Equals(step, StepIssue, StringComparison.Ordinal)
                        || string.Equals(step, StepCheckAgain, StringComparison.Ordinal))
                    {
                        return new EInvoiceAutoOutcome
                        {
                            NextState = EInvoiceAutoState.Waiting,
                            NextAttempts = currentAttempts,
                            CallSendPendingNow = true
                        };
                    }
                    return ScheduleRetry(
                        currentAttempts + 1,
                        now,
                        string.IsNullOrEmpty(rec.LastError) ? "Hóa đơn đã tạo, chưa ký/gửi thành công." : rec.LastError,
                        false);

                case EInvoiceStatus.Unknown:
                    return ScheduleRetry(
                        currentAttempts + 1,
                        now,
                        string.IsNullOrEmpty(rec.LastError) ? "Không rõ kết quả từ nhà cung cấp." : rec.LastError,
                        true);

                case EInvoiceStatus.Failed:
                    if (CanReissueAfterFailed(step))
                    {
                        return ScheduleRetry(
                            currentAttempts + 1,
                            now,
                            string.IsNullOrEmpty(rec.LastError) ? "Nhà cung cấp chưa có hóa đơn, sẽ tự xuất lại." : rec.LastError,
                            false);
                    }
                    return new EInvoiceAutoOutcome
                    {
                        NextState = EInvoiceAutoState.NeedsManual,
                        NextAttempts = currentAttempts + 1,
                        NextRetryAt = null,
                        Reason = string.IsNullOrEmpty(rec.LastError) ? "Nhà cung cấp trả lỗi khi xuất hóa đơn." : rec.LastError
                    };

                case EInvoiceStatus.Rejected:
                    return new EInvoiceAutoOutcome
                    {
                        NextState = EInvoiceAutoState.NeedsManual,
                        NextAttempts = currentAttempts + 1,
                        NextRetryAt = null,
                        Reason = string.IsNullOrEmpty(rec.LastError) ? "Hóa đơn bị cơ quan thuế từ chối." : rec.LastError
                    };

                case EInvoiceStatus.Abandoned:
                    return new EInvoiceAutoOutcome
                    {
                        NextState = EInvoiceAutoState.Done,
                        NextAttempts = currentAttempts,
                        NextRetryAt = null,
                        Reason = rec.AbandonReason
                    };

                default:
                    return ScheduleRetry(
                        currentAttempts + 1,
                        now,
                        string.IsNullOrEmpty(rec.LastError) ? "Chờ kiểm tra lại trạng thái hóa đơn." : rec.LastError,
                        true);
            }
        }

        public static EInvoiceAutoOutcome ScheduleRetry(int nextAttempts, DateTime now, string reason, bool pauseStore)
        {
            if (nextAttempts >= MaxAttempts)
            {
                return new EInvoiceAutoOutcome
                {
                    NextState = EInvoiceAutoState.NeedsManual,
                    NextAttempts = nextAttempts,
                    NextRetryAt = null,
                    Reason = reason,
                    PauseStoreThisRound = pauseStore
                };
            }
            return new EInvoiceAutoOutcome
            {
                NextState = EInvoiceAutoState.Waiting,
                NextAttempts = nextAttempts,
                NextRetryAt = ComputeNextRetryAt(nextAttempts, now),
                Reason = reason,
                PauseStoreThisRound = pauseStore
            };
        }

        /// <summary>Luật bật nút "Thử tự động lại" (§7): chỉ dòng Cần xuất tay và không phải Chưa rõ/Đang gửi/Thành công/Bị từ chối.</summary>
        public static bool CanRetryAuto(EInvoiceAutoItem item, EInvoiceRecord record)
        {
            if (item == null || item.State != EInvoiceAutoState.NeedsManual)
                return false;
            if (record == null)
                return true;
            return record.Status == EInvoiceStatus.NotIssued
                || record.Status == EInvoiceStatus.Failed
                || record.Status == EInvoiceStatus.Abandoned
                || record.Status == EInvoiceStatus.Created;
        }

        public static UserSession AutoActor(UserSession session)
        {
            string baseName = session == null || string.IsNullOrWhiteSpace(session.UserName)
                ? "Hệ thống"
                : session.UserName.Trim();
            string autoName = baseName.EndsWith(AutoActorSuffix, StringComparison.Ordinal)
                ? baseName
                : baseName + AutoActorSuffix;
            return new UserSession
            {
                UserId = session == null ? null : session.UserId,
                UserName = autoName,
                DisplayName = session == null ? autoName : session.DisplayName,
                IsAdmin = session != null && session.IsAdmin,
                RoleText = session == null ? null : session.RoleText,
                DatabasePath = session == null ? null : session.DatabasePath,
                Stores = session == null ? null : session.Stores,
                CurrentStore = session == null ? null : session.CurrentStore,
                CurrentWarehouseId = session == null ? null : session.CurrentWarehouseId,
                Permissions = session == null ? null : session.Permissions
            };
        }

        public static bool IsAutoActor(UserSession actor)
        {
            return actor != null && IsAutoUserName(actor.UserName);
        }

        public static bool IsAutoUserName(string userName)
        {
            return !string.IsNullOrEmpty(userName)
                && userName.EndsWith(AutoActorSuffix, StringComparison.Ordinal);
        }

        public static string FormatAutoStateText(EInvoiceAutoItem item)
        {
            if (item == null)
                return "";
            switch (item.State)
            {
                case EInvoiceAutoState.Waiting:
                    return "Đang chờ (lần " + (item.Attempts + 1) + ")";
                case EInvoiceAutoState.Done:
                    return "Xong";
                case EInvoiceAutoState.NeedsManual:
                    return "Cần xuất tay";
                default:
                    return "";
            }
        }

        public static string FormatAutoTooltip(EInvoiceAutoItem item)
        {
            if (item == null)
                return "";
            var parts = new List<string>();
            if (!string.IsNullOrEmpty(item.Reason))
                parts.Add(item.Reason);
            if (item.State == EInvoiceAutoState.Waiting && item.NextRetryAt.HasValue)
                parts.Add("Thử tiếp: " + item.NextRetryAt.Value.ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture));
            return string.Join(Environment.NewLine, parts.ToArray());
        }
    }
}
