using System;
using System.Collections.Generic;
using System.Globalization;
using Kazuko_FnB.Domain;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Kazuko_FnB.Services.Remote
{
    /// <summary>
    /// Hàm thuần dựng JSON, so mốc phiên bản và đọc tham số cho API KDS (không phụ thuộc HttpListener, đồng hồ truyền vào).
    /// </summary>
    public static class KdsJson
    {
        public static bool IsUnchanged(long? sinceVersion, long currentVersion)
        {
            return sinceVersion.HasValue && sinceVersion.Value >= 0L && sinceVersion.Value == currentVersion;
        }

        public static long? TryParseSinceVersion(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw))
                return null;
            long v;
            if (!long.TryParse(raw.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out v) || v < 0L)
                return null;
            return v;
        }

        public static bool TryParseStatus(JToken token, out KdsItemStatus status)
        {
            status = KdsItemStatus.Waiting;
            if (token == null || token.Type == JTokenType.Null)
                return false;

            int num;
            if (token.Type == JTokenType.Integer)
            {
                num = (int)token;
                return TryMapStatusInt(num, out status);
            }

            string text = (token.ToString() ?? "").Trim();
            if (int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out num))
                return TryMapStatusInt(num, out status);

            switch (text.ToLowerInvariant())
            {
                case "waiting": status = KdsItemStatus.Waiting; return true;
                case "preparing": status = KdsItemStatus.Preparing; return true;
                case "cooking": status = KdsItemStatus.Cooking; return true;
                case "done": status = KdsItemStatus.Done; return true;
                case "cancelled": status = KdsItemStatus.Cancelled; return true;
                default: return false;
            }
        }

        public static string FormatIso(DateTime dt)
        {
            if (dt == DateTime.MinValue)
                return "";
            DateTime local = dt.Kind == DateTimeKind.Utc
                ? dt.ToLocalTime()
                : DateTime.SpecifyKind(dt, DateTimeKind.Local);
            return local.ToString("yyyy-MM-dd'T'HH:mm:sszzz", CultureInfo.InvariantCulture);
        }

        public static string BuildStationsJson(IList<KitchenStation> stations)
        {
            var list = new List<object>();
            if (stations != null)
            {
                for (int i = 0; i < stations.Count; i++)
                {
                    KitchenStation st = stations[i];
                    if (st == null || string.IsNullOrWhiteSpace(st.Id))
                        continue;
                    list.Add(new
                    {
                        id = st.Id,
                        name = st.Name ?? "",
                        mode = (int)st.DisplayMode
                    });
                }
            }
            return JsonConvert.SerializeObject(new { ok = true, stations = list });
        }

        public static string BuildItemsJson(
            long? sinceVersion,
            long currentVersion,
            IList<KdsItem> sortedDisplayItems,
            DateTime serverNow)
        {
            string serverTime = FormatIso(serverNow);
            if (IsUnchanged(sinceVersion, currentVersion))
            {
                return JsonConvert.SerializeObject(new
                {
                    ok = true,
                    changed = false,
                    version = currentVersion,
                    serverTime = serverTime
                });
            }

            var active = new List<object>();
            var doneRaw = new List<KdsItem>();
            if (sortedDisplayItems != null)
            {
                for (int i = 0; i < sortedDisplayItems.Count; i++)
                {
                    KdsItem it = sortedDisplayItems[i];
                    if (it == null)
                        continue;
                    if (it.CancelUnconfirmed || KdsRules.IsActiveStatus(it.Status))
                    {
                        active.Add(ToItemDto(it));
                    }
                    else if (KdsRules.IsVisibleInDoneList(it, serverNow))
                    {
                        doneRaw.Add(it);
                    }
                }
            }

            doneRaw.Sort((a, b) =>
            {
                int t = b.UpdatedAt.CompareTo(a.UpdatedAt);
                if (t != 0)
                    return t;
                return string.CompareOrdinal(b.Id ?? "", a.Id ?? "");
            });

            var done = new List<object>(doneRaw.Count);
            for (int i = 0; i < doneRaw.Count; i++)
                done.Add(ToItemDto(doneRaw[i]));

            return JsonConvert.SerializeObject(new
            {
                ok = true,
                changed = true,
                version = currentVersion,
                serverTime = serverTime,
                items = active,
                done = done
            });
        }

        public static string BuildActionResultJson(bool ok, string message = null)
        {
            if (string.IsNullOrEmpty(message))
                return JsonConvert.SerializeObject(new { ok = ok });
            return JsonConvert.SerializeObject(new { ok = ok, message = message });
        }

        public static string BuildPairResultJson(string token, KdsDeviceInfo device)
        {
            return JsonConvert.SerializeObject(new
            {
                ok = true,
                token = token ?? "",
                deviceId = device != null ? (device.Id ?? "") : "",
                name = device != null ? (device.Name ?? "") : ""
            });
        }

        public static string BuildErrorJson(string message, int? retryAfterSeconds = null, bool unauthorized = false, bool invalidKey = false)
        {
            var obj = new JObject
            {
                ["ok"] = false,
                ["message"] = message ?? ""
            };
            if (retryAfterSeconds.HasValue)
                obj["retryAfter"] = retryAfterSeconds.Value;
            if (unauthorized)
                obj["unauthorized"] = true;
            if (invalidKey)
                obj["invalidKey"] = true;
            return obj.ToString(Formatting.None);
        }

        private static object ToItemDto(KdsItem it)
        {
            return new
            {
                id = it.Id ?? "",
                status = (int)it.Status,
                label = it.LocationLabel ?? "",
                source = (int)it.Source,
                orderCode = it.OrderCode ?? "",
                productId = it.ProductId ?? "",
                name = it.ItemName ?? "",
                unit = it.UnitName ?? "",
                qty = it.Quantity,
                cancelQty = it.CancelledQuantity,
                cancelPending = it.CancelUnconfirmed,
                note = it.Note ?? "",
                sentAt = FormatIso(it.SentAt),
                changedAt = FormatIso(it.UpdatedAt)
            };
        }

        private static bool TryMapStatusInt(int raw, out KdsItemStatus status)
        {
            switch (raw)
            {
                case (int)KdsItemStatus.Waiting: status = KdsItemStatus.Waiting; return true;
                case (int)KdsItemStatus.Preparing: status = KdsItemStatus.Preparing; return true;
                case (int)KdsItemStatus.Cooking: status = KdsItemStatus.Cooking; return true;
                case (int)KdsItemStatus.Done: status = KdsItemStatus.Done; return true;
                case (int)KdsItemStatus.Cancelled: status = KdsItemStatus.Cancelled; return true;
                default: status = KdsItemStatus.Waiting; return false;
            }
        }
    }
}
