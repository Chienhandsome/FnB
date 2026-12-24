using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Services
{
    public enum AppFoodChipLevel
    {
        Green = 0,
        Yellow = 1,
        Red = 2
    }

    public sealed class AppFoodMergeDecision
    {
        public bool HasDbChanges { get; set; }
        public bool StatusChanged { get; set; }
        public AppFoodStatus NewStatus { get; set; }
        public bool NewUnconfirmed { get; set; }
        public bool UnconfirmedCleared { get; set; }
        public bool IsBackwardDrift { get; set; }
        public bool NeedCancelKitchenPrint { get; set; }
        public bool NeedAlertSound { get; set; }
        public string PlatformStatus { get; set; }
        public string CancelReason { get; set; }
        public string CancelledBy { get; set; }
        public DateTime? PlatformCancelledAt { get; set; }
        public string RawData { get; set; }
        public string LogAction { get; set; }
        public string LogResult { get; set; }
    }

    public sealed class AppFoodBackoffDecision
    {
        public int NextDelaySeconds { get; set; }
        public int ConsecutiveErrors { get; set; }
        public bool StopPolling { get; set; }
    }

    /// <summary>
    /// Toàn bộ luật quyết định thuần của AppFood polling (không DB, không mạng, đồng hồ truyền vào làm tham số):
    /// gộp trạng thái hai chiều (§4), tự nhận đơn (§5), lùi chu kỳ &amp; trạng thái kết nối (§6), gộp lỗi nhật ký (§7).
    /// </summary>
    public static class AppFoodSyncRules
    {
        public const int DefaultPollSeconds = 20;
        public const int MinPollSeconds = 10;
        public const int MaxPollSeconds = 120;
        public const int MaxBackoffSeconds = 300;
        public const int DefaultAutoAcceptSeconds = 30;
        public const int MinAutoAcceptSeconds = 5;
        public const int MaxAutoAcceptSeconds = 300;
        public const int DisconnectWarnSeconds = 120;

        private static readonly Regex SensitiveJsonPattern = new Regex(
            "(\"(?:authorization|access_token|refresh_token|token|client_secret|secret|password|api_key|apikey)\"\\s*:\\s*\")([^\"]*)(\")",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        public static int ClampPollSeconds(int seconds)
        {
            if (seconds <= 0)
                return DefaultPollSeconds;
            if (seconds < MinPollSeconds)
                return MinPollSeconds;
            if (seconds > MaxPollSeconds)
                return MaxPollSeconds;
            return seconds;
        }

        public static int ClampAutoAcceptSeconds(int seconds)
        {
            if (seconds <= 0)
                return DefaultAutoAcceptSeconds;
            if (seconds < MinAutoAcceptSeconds)
                return MinAutoAcceptSeconds;
            if (seconds > MaxAutoAcceptSeconds)
                return MaxAutoAcceptSeconds;
            return seconds;
        }

        /// <summary>Thứ tự tiến tuyến tính của trạng thái chưa kết thúc (và Hoàn tất).</summary>
        public static int StatusRank(AppFoodStatus status)
        {
            switch (status)
            {
                case AppFoodStatus.New: return 1;
                case AppFoodStatus.Accepted: return 2;
                case AppFoodStatus.Preparing: return 3;
                case AppFoodStatus.Ready: return 4;
                case AppFoodStatus.Completed: return 5;
                default: return 0;
            }
        }

        /// <summary>
        /// Gộp trạng thái hãng trả về vào đơn đang có (nghiep-vu.md §4):
        /// - Không bao giờ lùi trạng thái.
        /// - Hãng hủy đơn đã Đã nhận / Đang chuẩn bị / Sẵn sàng → Cancelled + cờ cần in phiếu hủy và âm báo.
        /// - Cờ Chưa xác nhận với hãng xóa khi trạng thái hãng khớp (hoặc tiến hơn).
        /// - Lệch ngược (app tiến hơn hãng) giữ nguyên trạng thái app, ghi nhật ký.
        /// </summary>
        public static AppFoodMergeDecision MergePlatformUpdate(AppFoodOrder existing, AppFoodOrder incoming, DateTime now)
        {
            var d = new AppFoodMergeDecision
            {
                NewStatus = existing.Status,
                NewUnconfirmed = existing.Unconfirmed,
                PlatformStatus = !string.IsNullOrEmpty(incoming.PlatformStatus) ? incoming.PlatformStatus : existing.PlatformStatus,
                CancelReason = existing.CancelReason,
                CancelledBy = existing.CancelledBy,
                PlatformCancelledAt = existing.PlatformCancelledAt,
                RawData = incoming.RawData
            };

            bool metaChanged = (!string.IsNullOrEmpty(incoming.PlatformStatus)
                    && !string.Equals(incoming.PlatformStatus, existing.PlatformStatus, StringComparison.Ordinal))
                || (!string.IsNullOrEmpty(incoming.RawData)
                    && !string.Equals(incoming.RawData, existing.RawData, StringComparison.Ordinal));

            if (existing.IsFinal)
            {
                if (incoming.Status == existing.Status)
                {
                    if (existing.Unconfirmed)
                    {
                        d.NewUnconfirmed = false;
                        d.UnconfirmedCleared = true;
                        d.HasDbChanges = true;
                        d.LogAction = "Đồng bộ hãng";
                        d.LogResult = "Đã xác nhận với hãng (" + AppFoodText.Status(existing.Status) + ")";
                    }
                    else if (metaChanged)
                    {
                        d.HasDbChanges = true;
                    }
                }
                else
                {
                    d.IsBackwardDrift = true;
                    d.HasDbChanges = metaChanged;
                    d.LogAction = "Lệch trạng thái hãng";
                    d.LogResult = "Giữ " + AppFoodText.Status(existing.Status) + " (hãng báo " + AppFoodText.Status(incoming.Status) + ")";
                }
                return d;
            }

            if (incoming.Status == AppFoodStatus.Cancelled)
            {
                bool wasAcceptedOrLater = existing.Status == AppFoodStatus.Accepted
                    || existing.Status == AppFoodStatus.Preparing
                    || existing.Status == AppFoodStatus.Ready;
                d.NewStatus = AppFoodStatus.Cancelled;
                d.StatusChanged = true;
                d.NewUnconfirmed = false;
                d.UnconfirmedCleared = existing.Unconfirmed;
                d.NeedCancelKitchenPrint = wasAcceptedOrLater;
                d.NeedAlertSound = wasAcceptedOrLater;
                d.CancelledBy = string.IsNullOrWhiteSpace(incoming.CancelledBy) ? "Hãng" : incoming.CancelledBy.Trim();
                d.CancelReason = string.IsNullOrWhiteSpace(incoming.CancelReason) ? "Hãng hủy đơn" : incoming.CancelReason.Trim();
                d.PlatformCancelledAt = incoming.PlatformCancelledAt ?? now;
                d.HasDbChanges = true;
                d.LogAction = AppFoodText.Status(existing.Status) + " → Hủy (" + d.CancelledBy + ")";
                d.LogResult = d.CancelReason;
                return d;
            }

            if (incoming.Status == AppFoodStatus.Rejected)
            {
                if (existing.Status == AppFoodStatus.New)
                {
                    d.NewStatus = AppFoodStatus.Rejected;
                    d.StatusChanged = true;
                    d.NewUnconfirmed = false;
                    d.UnconfirmedCleared = existing.Unconfirmed;
                    d.CancelledBy = string.IsNullOrWhiteSpace(incoming.CancelledBy) ? "Hãng" : incoming.CancelledBy.Trim();
                    d.CancelReason = string.IsNullOrWhiteSpace(incoming.CancelReason) ? "Hãng từ chối đơn" : incoming.CancelReason.Trim();
                    d.PlatformCancelledAt = incoming.PlatformCancelledAt ?? now;
                    d.HasDbChanges = true;
                    d.LogAction = "Mới → Từ chối (" + d.CancelledBy + ")";
                    d.LogResult = d.CancelReason;
                }
                else
                {
                    d.IsBackwardDrift = true;
                    d.HasDbChanges = metaChanged;
                    d.LogAction = "Lệch trạng thái hãng";
                    d.LogResult = "Giữ " + AppFoodText.Status(existing.Status) + " (hãng báo Từ chối)";
                }
                return d;
            }

            int curRank = StatusRank(existing.Status);
            int incRank = StatusRank(incoming.Status);
            if (incRank > curRank)
            {
                d.NewStatus = incoming.Status;
                d.StatusChanged = true;
                d.NewUnconfirmed = false;
                d.UnconfirmedCleared = existing.Unconfirmed;
                d.HasDbChanges = true;
                d.LogAction = AppFoodText.Status(existing.Status) + " → " + AppFoodText.Status(incoming.Status);
                d.LogResult = "Hãng cập nhật";
            }
            else if (incRank == curRank)
            {
                if (existing.Unconfirmed)
                {
                    d.NewUnconfirmed = false;
                    d.UnconfirmedCleared = true;
                    d.HasDbChanges = true;
                    d.LogAction = "Đồng bộ hãng";
                    d.LogResult = "Đã xác nhận với hãng (" + AppFoodText.Status(existing.Status) + ")";
                }
                else if (metaChanged)
                {
                    d.HasDbChanges = true;
                }
            }
            else
            {
                d.IsBackwardDrift = true;
                d.HasDbChanges = metaChanged;
                d.LogAction = "Lệch trạng thái hãng";
                d.LogResult = "Giữ " + AppFoodText.Status(existing.Status) + " (hãng báo " + AppFoodText.Status(incoming.Status) + ")";
            }
            return d;
        }

        /// <summary>Tính chu kỳ kế tiếp sau một lần gọi FetchOrders (nghiep-vu.md §6).</summary>
        public static AppFoodBackoffDecision ComputeNextPollSeconds(
            int basePollSeconds,
            int currentBackoffSeconds,
            int consecutiveErrors,
            AppFoodCallKind callKind,
            int retryAfterSeconds)
        {
            int baseSec = ClampPollSeconds(basePollSeconds);
            if (callKind == AppFoodCallKind.Success)
            {
                return new AppFoodBackoffDecision
                {
                    NextDelaySeconds = baseSec,
                    ConsecutiveErrors = 0,
                    StopPolling = false
                };
            }
            if (callKind == AppFoodCallKind.AuthError)
            {
                return new AppFoodBackoffDecision
                {
                    NextDelaySeconds = 0,
                    ConsecutiveErrors = consecutiveErrors + 1,
                    StopPolling = true
                };
            }
            int current = currentBackoffSeconds > 0 ? currentBackoffSeconds : baseSec;
            if (callKind == AppFoodCallKind.RateLimited)
            {
                int wait = Math.Max(retryAfterSeconds, Math.Max(current, baseSec));
                return new AppFoodBackoffDecision
                {
                    NextDelaySeconds = wait,
                    ConsecutiveErrors = consecutiveErrors + 1,
                    StopPolling = false
                };
            }
            int doubled = current * 2;
            if (doubled > MaxBackoffSeconds)
                doubled = MaxBackoffSeconds;
            return new AppFoodBackoffDecision
            {
                NextDelaySeconds = doubled,
                ConsecutiveErrors = consecutiveErrors + 1,
                StopPolling = false
            };
        }

        /// <summary>Quyết định trạng thái kết nối lưu DB (nghiep-vu.md §6): Disconnected khi mất kết nối quá 120 giây.</summary>
        public static AppFoodConnState ComputeConnState(
            bool enabled,
            bool automatic,
            bool supported,
            AppFoodCallKind? lastCallKind,
            DateTime? disconnectedSince,
            DateTime now)
        {
            if (!supported)
                return AppFoodConnState.Unsupported;
            if (!enabled || !automatic)
                return AppFoodConnState.WaitingConfig;
            if (!lastCallKind.HasValue)
                return AppFoodConnState.WaitingConfig;
            if (lastCallKind.Value == AppFoodCallKind.AuthError)
                return AppFoodConnState.AuthError;
            if (lastCallKind.Value == AppFoodCallKind.Success)
                return AppFoodConnState.Running;
            if (disconnectedSince.HasValue && (now - disconnectedSince.Value).TotalSeconds >= DisconnectWarnSeconds)
                return AppFoodConnState.Disconnected;
            return AppFoodConnState.Running;
        }

        /// <summary>Màu chip trạng thái trên tab Đơn hàng (giao-dien.md §2): xanh / vàng / đỏ.</summary>
        public static AppFoodChipLevel ComputeChipLevel(AppFoodConnection c, DateTime now)
        {
            if (c == null)
                return AppFoodChipLevel.Red;
            if (c.ConnState == AppFoodConnState.AuthError || c.ConnState == AppFoodConnState.Disconnected)
                return AppFoodChipLevel.Red;
            if (c.DisconnectedSince.HasValue)
            {
                return (now - c.DisconnectedSince.Value).TotalSeconds >= DisconnectWarnSeconds
                    ? AppFoodChipLevel.Red
                    : AppFoodChipLevel.Yellow;
            }
            if (!string.IsNullOrEmpty(c.LastError) || c.ConnState == AppFoodConnState.WaitingConfig)
                return AppFoodChipLevel.Yellow;
            return AppFoodChipLevel.Green;
        }

        /// <summary>Nền tảng đang Tự động có đang mất kết nối quá 2 phút (hoặc lỗi tài khoản) để bật chấm đỏ trên menu không.</summary>
        public static bool IsMenuAlerted(AppFoodConnection c, DateTime now)
        {
            if (c == null || !c.Enabled || !c.Automatic)
                return false;
            if (c.ConnState == AppFoodConnState.AuthError || c.ConnState == AppFoodConnState.Disconnected)
                return true;
            return c.DisconnectedSince.HasValue && (now - c.DisconnectedSince.Value).TotalSeconds >= DisconnectWarnSeconds;
        }

        /// <summary>
        /// Luật tự nhận đơn (nghiep-vu.md §5): đơn Mới, nguồn Hãng/Giả lập, quá thời gian chờ, mọi dòng đã ánh xạ, chưa bị hãng hủy.
        /// </summary>
        public static bool CanAutoAccept(AppFoodOrder order, AppFoodConnection conn, DateTime now)
        {
            if (order == null || conn == null)
                return false;
            if (!conn.Enabled || !conn.Automatic || !conn.AutoAccept)
                return false;
            if (order.Status != AppFoodStatus.New)
                return false;
            if (order.Source != AppFoodSource.Platform && order.Source != AppFoodSource.Simulated)
                return false;
            if (order.PlatformCancelledAt.HasValue)
                return false;
            if (order.Lines == null || order.Lines.Count == 0 || order.Lines.Any(l => !l.IsMapped))
                return false;
            int waitSec = ClampAutoAcceptSeconds(conn.AutoAcceptSeconds);
            return (now - order.ReceivedAt).TotalSeconds >= waitSec;
        }

        /// <summary>
        /// Số giây còn lại trước khi tự nhận (để hiện "Mới · tự nhận sau Ns" trên lưới); null nếu đơn không thuộc diện tự nhận.
        /// </summary>
        public static int? AutoAcceptRemainingSeconds(AppFoodOrder order, AppFoodConnection conn, DateTime now)
        {
            if (order == null || conn == null)
                return null;
            if (!conn.Enabled || !conn.Automatic || !conn.AutoAccept)
                return null;
            if (order.Status != AppFoodStatus.New)
                return null;
            if (order.Source != AppFoodSource.Platform && order.Source != AppFoodSource.Simulated)
                return null;
            if (order.PlatformCancelledAt.HasValue)
                return null;
            if (order.Lines != null && order.Lines.Count > 0)
            {
                if (order.Lines.Any(l => !l.IsMapped))
                    return null;
            }
            else if (order.LineCount <= 0 || order.UnmappedLineCount > 0)
            {
                return null;
            }
            int waitSec = ClampAutoAcceptSeconds(conn.AutoAcceptSeconds);
            int rem = (int)Math.Ceiling(waitSec - (now - order.ReceivedAt).TotalSeconds);
            return rem < 0 ? 0 : rem;
        }

        /// <summary>Gộp lỗi lặp khi ghi AF_NHATKY (nghiep-vu.md §7): chỉ ghi khi loại lỗi thay đổi.</summary>
        public static bool ShouldLogPollError(string lastErrorKey, AppFoodCallKind kind, out string newErrorKey)
        {
            newErrorKey = kind.ToString();
            return !string.Equals(lastErrorKey, newErrorKey, StringComparison.Ordinal);
        }

        /// <summary>Kiểm hợp lệ dữ liệu cấu hình trước khi lưu (nghiep-vu.md §1, giao-dien.md §1).</summary>
        public static string ValidateConnection(AppFoodConnection c, IAppFoodProvider provider, bool testedOk)
        {
            if (c == null)
                return "Thiếu dữ liệu cấu hình.";
            if (c.NewOrderWarnMinutes < 1 || c.NewOrderWarnMinutes > 120)
                return "Thời gian cảnh báo đơn mới phải từ 1 đến 120 phút.";
            if (c.PollSeconds < MinPollSeconds || c.PollSeconds > MaxPollSeconds)
                return "Chu kỳ hỏi phải từ " + MinPollSeconds + " đến " + MaxPollSeconds + " giây.";
            if (c.AutoAccept && (c.AutoAcceptSeconds < MinAutoAcceptSeconds || c.AutoAcceptSeconds > MaxAutoAcceptSeconds))
                return "Thời gian chờ tự nhận phải từ " + MinAutoAcceptSeconds + " đến " + MaxAutoAcceptSeconds + " giây.";
            if (c.Automatic)
            {
                if (!c.Enabled)
                    return "Phải bật nền tảng trước khi chọn chế độ Tự động.";
                if (provider == null || !provider.Supported)
                    return "Nền tảng này chưa hỗ trợ chế độ Tự động — chờ hãng cung cấp tài liệu.";
                if (string.IsNullOrWhiteSpace(c.MerchantId))
                    return "Chưa nhập Merchant ID.";
                if (provider.Fields != null)
                {
                    foreach (AppFoodProviderField f in provider.Fields)
                    {
                        if (f.Required && string.IsNullOrWhiteSpace(c.Get(f.Key)))
                            return "Chưa nhập " + f.Label + ".";
                    }
                }
                if (!testedOk)
                    return "Bấm Kiểm tra kết nối thành công sau lần sửa cuối trước khi lưu ở chế độ Tự động.";
            }
            return null;
        }

        /// <summary>Loại bỏ giá trị xác thực/bí mật trước khi hiển thị JSON gốc (giao-dien.md §4).</summary>
        public static string SanitizeRawData(string raw)
        {
            if (string.IsNullOrEmpty(raw))
                return "";
            return SensitiveJsonPattern.Replace(raw, "$1***$3");
        }
    }
}
