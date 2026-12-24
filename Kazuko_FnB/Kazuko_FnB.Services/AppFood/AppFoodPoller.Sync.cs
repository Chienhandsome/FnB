using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Services
{
    /// <summary>Xử lý từng lượt hỏi hãng, upsert đơn, lùi chu kỳ lỗi và tự nhận đơn của <see cref="AppFoodPoller"/>.</summary>
    public sealed partial class AppFoodPoller
    {
        private List<AppFoodOrder> PollOnePlatform(
            AppFoodRepository repo,
            AppFoodConnection c,
            IAppFoodProvider provider,
            PlatformSchedule sched,
            Dictionary<string, AppFoodProduct> productById,
            DateTime now,
            AppFoodPollerChangedEventArgs evt)
        {
            List<AppFoodOrder> activeOrders = null;
            try
            {
                activeOrders = repo.LoadActiveOrdersWithLines(c.Platform);
                var sim = provider as SimulatedProvider;
                if (sim != null)
                {
                    sim.SetKnownActiveOrders(activeOrders);
                    sim.SetStopCheck(() => !_running);
                }

                AppFoodFetchResult res = provider.FetchOrders(c, c.SyncCursor, now)
                    ?? new AppFoodFetchResult { Kind = AppFoodCallKind.Unknown, Message = "Không có phản hồi từ hãng." };

                if (res.Kind == AppFoodCallKind.Success)
                {
                    bool allSavedOk = UpsertFetchedBatch(repo, c, res.Orders, productById, now, evt);
                    bool advanceCursor = allSavedOk && !string.IsNullOrEmpty(res.NewCursor);
                    AppFoodBackoffDecision next = AppFoodSyncRules.ComputeNextPollSeconds(
                        c.PollSeconds, sched.CurrentBackoffSeconds, sched.ConsecutiveErrors, AppFoodCallKind.Success, 0);
                    sched.ConsecutiveErrors = next.ConsecutiveErrors;
                    sched.CurrentBackoffSeconds = next.NextDelaySeconds;
                    sched.LastLoggedErrorKey = null;
                    sched.NextPollAt = now.AddSeconds(next.NextDelaySeconds);

                    bool stateChanged = c.ConnState != AppFoodConnState.Running
                        || !string.IsNullOrEmpty(c.LastError)
                        || c.DisconnectedSince.HasValue;
                    repo.SaveConnectionSyncState(c.Platform, c.StoreId, res.NewCursor, advanceCursor,
                        AppFoodConnState.Running, null, now, null);
                    sched.LastObservedState = AppFoodConnState.Running;
                    evt.ConnectionStateChanged = true;
                    if (stateChanged)
                        repo.AddLog(c.Platform, "", "", "Kết nối", "Đã kết nối lại", "Hãng");
                    if (evt.OrdersChanged)
                        activeOrders = repo.LoadActiveOrdersWithLines(c.Platform);
                    return activeOrders;
                }

                HandlePollFailure(repo, c, sched, res.Kind, res.Message, res.RetryAfterSeconds, now, evt);
                return activeOrders;
            }
            catch (Exception ex)
            {
                HandlePollFailure(repo, c, sched, AppFoodCallKind.Unknown, "Lỗi luồng hỏi đơn: " + UserError.Text(ex), 0, now, evt);
                return activeOrders;
            }
        }

        private bool UpsertFetchedBatch(
            AppFoodRepository repo,
            AppFoodConnection c,
            List<AppFoodOrder> incomingOrders,
            Dictionary<string, AppFoodProduct> productById,
            DateTime now,
            AppFoodPollerChangedEventArgs evt)
        {
            if (incomingOrders == null || incomingOrders.Count == 0)
                return true;

            List<AppFoodMapping> mappings = repo.ListMappings(c.Platform);
            var mappingByKey = new Dictionary<string, AppFoodMapping>(StringComparer.Ordinal);
            foreach (AppFoodMapping m in mappings)
                mappingByKey[m.PlatformItemCode] = m;

            List<string> ids = incomingOrders.Select(o => o.PlatformOrderId).Where(id => !string.IsNullOrEmpty(id)).ToList();
            Dictionary<string, AppFoodOrder> existingMap = repo.LoadOrdersByPlatformIds(c.Platform, ids);

            bool allSavedOk = true;
            foreach (AppFoodOrder raw in incomingOrders)
            {
                if (!_running)
                    break;
                if (raw == null || string.IsNullOrWhiteSpace(raw.PlatformOrderId))
                    continue;
                try
                {
                    NormalizeIncomingOrder(raw, c, mappingByKey, productById, now);

                    AppFoodOrder preExisting;
                    if (existingMap.TryGetValue(raw.PlatformOrderId, out preExisting))
                    {
                        AppFoodMergeDecision preview = AppFoodSyncRules.MergePlatformUpdate(preExisting, raw, now);
                        if (!preview.HasDbChanges && string.IsNullOrEmpty(preview.LogAction))
                            continue;
                    }

                    AppFoodMergeDecision finalDecision = null;
                    AppFoodUpsertResult up = repo.UpsertPlatformOrder(raw, existing =>
                    {
                        finalDecision = AppFoodSyncRules.MergePlatformUpdate(existing, raw, now);
                        return new AppFoodMergeUpdate
                        {
                            HasDbChanges = finalDecision.HasDbChanges,
                            NewStatus = finalDecision.NewStatus,
                            NewUnconfirmed = finalDecision.NewUnconfirmed,
                            PlatformStatus = finalDecision.PlatformStatus,
                            CancelReason = finalDecision.CancelReason,
                            CancelledBy = finalDecision.CancelledBy,
                            PlatformCancelledAt = finalDecision.PlatformCancelledAt,
                            RawData = finalDecision.RawData,
                            LogAction = finalDecision.LogAction,
                            LogResult = finalDecision.LogResult,
                            LogUser = "Hãng",
                            LoadLinesOnReturn = finalDecision.NeedCancelKitchenPrint
                        };
                    }, "Hãng");

                    if (up.Inserted)
                    {
                        evt.OrdersChanged = true;
                        if (up.Order.Status == AppFoodStatus.New)
                            evt.NewOrders.Add(up.Order);
                    }
                    else if (up.Updated)
                    {
                        evt.OrdersChanged = true;
                        if (finalDecision != null && finalDecision.NeedCancelKitchenPrint)
                        {
                            evt.PlatformCancelledAfterAccept.Add(up.Order);
                            KdsService.TryCancelAppFoodOrder(_databasePath, up.Order, "Hãng");
                        }
                    }
                }
                catch (Exception ex)
                {
                    allSavedOk = false;
                    Trace.TraceWarning("AppFood upsert order " + raw.PlatformOrderId + " failed: " + ex.Message);
                    try
                    {
                        repo.AddLog(c.Platform, raw.PlatformOrderId, "", "Lỗi lưu đơn", UserError.Text(ex), "Hãng");
                    }
                    catch
                    {
                    }
                }
            }
            return allSavedOk;
        }

        private void HandlePollFailure(
            AppFoodRepository repo,
            AppFoodConnection c,
            PlatformSchedule sched,
            AppFoodCallKind kind,
            string message,
            int retryAfterSeconds,
            DateTime now,
            AppFoodPollerChangedEventArgs evt)
        {
            DateTime discSince = c.DisconnectedSince ?? now;
            AppFoodBackoffDecision next = AppFoodSyncRules.ComputeNextPollSeconds(
                c.PollSeconds, sched.CurrentBackoffSeconds, sched.ConsecutiveErrors, kind, retryAfterSeconds);
            sched.ConsecutiveErrors = next.ConsecutiveErrors;
            sched.CurrentBackoffSeconds = next.NextDelaySeconds;
            sched.NextPollAt = next.StopPolling ? DateTime.MaxValue : now.AddSeconds(next.NextDelaySeconds);

            AppFoodConnState newState = AppFoodSyncRules.ComputeConnState(
                c.Enabled, c.Automatic, true, kind, discSince, now);
            string errText = string.IsNullOrWhiteSpace(message) ? ("Lỗi kết nối (" + kind + ")") : message.Trim();

            try
            {
                repo.SaveConnectionSyncState(c.Platform, c.StoreId, null, false, newState, errText, c.LastOkAt, discSince);
            }
            catch (Exception ex)
            {
                Trace.TraceWarning("AppFood save sync state failed: " + ex.Message);
            }

            string newErrKey;
            if (AppFoodSyncRules.ShouldLogPollError(sched.LastLoggedErrorKey, kind, out newErrKey))
            {
                sched.LastLoggedErrorKey = newErrKey;
                try
                {
                    repo.AddLog(c.Platform, "", "", "Lỗi hỏi đơn", kind + ": " + errText, "Hãng");
                }
                catch
                {
                }
            }

            if (sched.LastObservedState != newState || !string.Equals(c.LastError, errText, StringComparison.Ordinal))
            {
                sched.LastObservedState = newState;
                evt.ConnectionStateChanged = true;
            }
        }

        private void ProcessAutoAccept(
            AppFoodService svc,
            AppFoodConnection c,
            List<AppFoodOrder> activeOrders,
            DateTime now,
            AppFoodPollerChangedEventArgs evt)
        {
            if (activeOrders == null || activeOrders.Count == 0)
                return;
            if (_autoAcceptCooldown.Count > 200)
                _autoAcceptCooldown.Clear();
            int cooldownSec = AppFoodSyncRules.ClampPollSeconds(c.PollSeconds);
            foreach (AppFoodOrder o in activeOrders)
            {
                if (!_running)
                    break;
                if (!AppFoodSyncRules.CanAutoAccept(o, c, now))
                    continue;
                DateTime retryAt;
                if (_autoAcceptCooldown.TryGetValue(o.Id, out retryAt) && now < retryAt)
                    continue;

                try
                {
                    AppFoodResult r = svc.ConfirmAutoAccept(o, c);
                    if (r.Ok)
                    {
                        _autoAcceptCooldown.Remove(o.Id);
                        evt.OrdersChanged = true;
                        evt.AutoAcceptedOrders.Add(r.Order ?? o);
                    }
                    else
                    {
                        _autoAcceptCooldown[o.Id] = now.AddSeconds(cooldownSec);
                    }
                }
                catch (Exception ex)
                {
                    _autoAcceptCooldown[o.Id] = now.AddSeconds(cooldownSec);
                    Trace.TraceWarning("AppFood auto-accept " + o.PlatformOrderId + " failed: " + ex.Message);
                }
            }
        }

        private PlatformSchedule GetOrCreateSchedule(string key, AppFoodConnection c, DateTime now)
        {
            string fp = (c.MerchantId ?? "") + "|" + (c.ClientId ?? "") + "|" + c.PollSeconds + "|" + c.AutoAccept + "|" + c.AutoAcceptSeconds;
            PlatformSchedule s;
            if (!_schedules.TryGetValue(key, out s))
            {
                s = new PlatformSchedule
                {
                    NextPollAt = now,
                    CurrentBackoffSeconds = AppFoodSyncRules.ClampPollSeconds(c.PollSeconds),
                    LastConfigFingerprint = fp
                };
                _schedules[key] = s;
                return s;
            }
            bool savedAgain = c.ConnState == AppFoodConnState.WaitingConfig
                && s.LastObservedState.HasValue
                && s.LastObservedState.Value != AppFoodConnState.WaitingConfig;
            if (!string.Equals(s.LastConfigFingerprint, fp, StringComparison.Ordinal) || savedAgain)
            {
                s.LastConfigFingerprint = fp;
                s.ConsecutiveErrors = 0;
                s.CurrentBackoffSeconds = AppFoodSyncRules.ClampPollSeconds(c.PollSeconds);
                s.LastLoggedErrorKey = null;
                s.NextPollAt = now;
                s.LastObservedState = c.ConnState;
            }
            return s;
        }

        private static void NormalizeIncomingOrder(
            AppFoodOrder o,
            AppFoodConnection c,
            Dictionary<string, AppFoodMapping> mappingByKey,
            Dictionary<string, AppFoodProduct> productById,
            DateTime now)
        {
            o.Platform = c.Platform;
            o.PlatformOrderId = o.PlatformOrderId.Trim();
            if (string.IsNullOrEmpty(o.Id))
                o.Id = DbHelper.NewId();
            if (string.IsNullOrEmpty(o.StoreId))
                o.StoreId = !string.IsNullOrEmpty(c.StoreId) ? c.StoreId : (c.ReceiveStoreId ?? "");
            if (string.IsNullOrEmpty(o.ShortCode))
                o.ShortCode = AppFoodRules.ShortCodeFor(o.PlatformOrderId);
            if (o.ReceivedAt == DateTime.MinValue)
                o.ReceivedAt = now;
            if (o.Source == 0 || o.Source == AppFoodSource.Manual)
                o.Source = AppFoodSource.Platform;
            if (string.IsNullOrEmpty(o.CreatedBy))
                o.CreatedBy = AppFoodText.Source(o.Source);
            if (o.Lines.Count > 0 && o.ItemsTotal <= 0m)
                o.ItemsTotal = AppFoodRules.ItemsTotal(o.Lines);

            foreach (AppFoodOrderLine l in o.Lines)
            {
                if (l.IsMapped)
                    continue;
                string mKey = AppFoodRules.MappingKey(l.PlatformItemCode, l.PlatformItemName);
                AppFoodMapping m;
                if (!mappingByKey.TryGetValue(mKey, out m))
                    continue;
                AppFoodProduct p;
                if (!productById.TryGetValue(m.ProductId ?? "", out p))
                    continue;
                AppFoodService.Fill(l, p, string.IsNullOrEmpty(m.UnitId) ? p.UnitId : m.UnitId);
            }
        }

        private static Dictionary<string, AppFoodProduct> LoadProductMap(AppFoodService svc)
        {
            var map = new Dictionary<string, AppFoodProduct>(StringComparer.Ordinal);
            foreach (AppFoodProduct p in svc.Products())
            {
                if (!string.IsNullOrEmpty(p.Id))
                    map[p.Id] = p;
            }
            return map;
        }
    }
}
