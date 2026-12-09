using System;
using System.Collections.Generic;
using System.Net;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Newtonsoft.Json.Linq;

namespace Kazuko_FnB.Services.Remote
{
    /// <summary>
    /// Định tuyến và xử lý nhóm đường dẫn /kds/* dùng chung RemoteOrderServer (docs/specs/kds/nghiep-vu.md §7).
    /// Tách hoàn toàn xác thực với Order từ xa (chỉ dùng X-Kds-Token từ KdsDeviceStore, không đăng nhập nhân viên, không ghi ACTIVITYLOG).
    /// </summary>
    internal sealed class KdsRouter
    {
        public const string TokenHeaderName = "X-Kds-Token";
        private static readonly TimeSpan ImageCacheTtl = TimeSpan.FromMinutes(10);
        private static readonly TimeSpan StationCacheTtl = TimeSpan.FromSeconds(30);
        private const int MaxCachedImages = 500;

        private sealed class CachedImageEntry
        {
            public byte[] Data;
            public DateTime LoadedAtUtc;
        }

        private readonly object _writeLock = new object();
        private readonly object _imgCacheLock = new object();
        private readonly object _stationCacheLock = new object();

        private readonly string _databasePath;
        private readonly string _storeName;
        private readonly Func<string> _getKdsAccessKey;
        private readonly KdsDeviceStore _devices;
        private readonly RemoteIpLockout _lockout;
        private readonly Func<DateTime> _clock;

        private readonly Dictionary<string, CachedImageEntry> _imgCache =
            new Dictionary<string, CachedImageEntry>(StringComparer.OrdinalIgnoreCase);
        private Dictionary<string, string> _stationNames =
            new Dictionary<string, string>(StringComparer.Ordinal);
        private DateTime _stationCacheLoadedAtUtc = DateTime.MinValue;

        public KdsRouter(
            string databasePath,
            string storeName,
            Func<string> getKdsAccessKey,
            KdsDeviceStore devices,
            RemoteIpLockout lockout,
            Func<DateTime> clock = null)
        {
            _databasePath = databasePath ?? "";
            _storeName = storeName ?? "";
            _getKdsAccessKey = getKdsAccessKey ?? (() => "");
            _devices = devices ?? throw new ArgumentNullException("devices");
            _lockout = lockout ?? throw new ArgumentNullException("lockout");
            _clock = clock ?? (() => DateTime.Now);
        }

        public static bool IsKdsPath(string path)
        {
            if (string.IsNullOrEmpty(path))
                return false;
            return string.Equals(path, "/kds", StringComparison.Ordinal)
                || path.StartsWith("/kds/", StringComparison.Ordinal);
        }

        public void Handle(string method, string path, HttpListenerRequest req, HttpListenerResponse res)
        {
            try
            {
                if (method == "GET" && (path == "/kds" || path == "/kds/" || path == "/kds/index.html"))
                {
                    RemoteOrderRouter.WriteText(res, 200, "text/html; charset=utf-8", KdsWebAssets.BuildPageHtml(_storeName));
                    return;
                }

                if (method == "GET" && path.StartsWith("/kds/app/", StringComparison.Ordinal))
                {
                    HandleStaticAsset(path, res);
                    return;
                }

                if (method == "POST" && path == "/kds/api/pair")
                {
                    HandlePair(req, res);
                    return;
                }

                if (path.StartsWith("/kds/api/", StringComparison.Ordinal))
                {
                    HandleAuthenticatedApi(method, path, req, res);
                    return;
                }

                WriteKdsJson(res, 404, KdsJson.BuildErrorJson("Không tìm thấy đường dẫn KDS."));
            }
            catch (Exception)
            {
                try { WriteKdsJson(res, 500, KdsJson.BuildErrorJson("Lỗi xử lý yêu cầu KDS trên máy quầy.")); }
                catch { }
            }
        }

        private static void HandleStaticAsset(string path, HttpListenerResponse res)
        {
            string rel = path.Substring("/kds/app/".Length);
            int q = rel.IndexOf('?');
            if (q >= 0)
                rel = rel.Substring(0, q);

            string text;
            string contentType;
            if (!KdsWebAssets.TryGet(rel, out text, out contentType))
            {
                WriteKdsJson(res, 404, KdsJson.BuildErrorJson("Không tìm thấy tài nguyên KDS."));
                return;
            }
            RemoteOrderRouter.WriteText(res, 200, contentType, text, "no-cache");
        }

        private void HandlePair(HttpListenerRequest req, HttpListenerResponse res)
        {
            string clientIp = RemoteOrderRouter.GetClientIp(req);
            int remainingSec;
            if (_lockout.IsLocked(clientIp, out remainingSec))
            {
                WriteKdsJson(res, 429, KdsJson.BuildErrorJson(FormatLockoutMessage(remainingSec), remainingSec));
                return;
            }

            JObject body = RemoteOrderRouter.ReadJsonBody(req);
            if (body == null)
            {
                WriteKdsJson(res, 400, KdsJson.BuildErrorJson("Dữ liệu ghép thiết bị không hợp lệ."));
                return;
            }

            string key = RemoteOrderRouter.ReadStr(body, "key");
            string name = RemoteOrderRouter.ReadStr(body, "name");
            string currentKey = (_getKdsAccessKey() ?? "").Trim();

            if (!RemoteSessionStore.ConstantTimeEquals(key, currentKey))
            {
                int lockSec;
                if (_lockout.RecordFailure(clientIp, out lockSec))
                {
                    WriteKdsJson(res, 429, KdsJson.BuildErrorJson(FormatLockoutMessage(lockSec), lockSec));
                    return;
                }
                WriteKdsJson(res, 403, KdsJson.BuildErrorJson("Khóa KDS không đúng. Quét lại QR ở máy quầy.", null, false, true));
                return;
            }

            _lockout.RecordSuccess(clientIp);
            string rawToken;
            KdsDeviceInfo device = _devices.Pair(name, clientIp, out rawToken);
            WriteKdsJson(res, 200, KdsJson.BuildPairResultJson(rawToken, device));
        }

        private void HandleAuthenticatedApi(string method, string path, HttpListenerRequest req, HttpListenerResponse res)
        {
            string token = (req.Headers[TokenHeaderName] ?? "").Trim();
            KdsDeviceInfo device;
            if (!_devices.TryAuthenticate(token, out device))
            {
                WriteKdsJson(res, 401, KdsJson.BuildErrorJson(
                    "Thiết bị đã bị thu hồi hoặc khóa đã đổi. Quét lại QR ở máy quầy.",
                    null,
                    true));
                return;
            }

            string clientIp = RemoteOrderRouter.GetClientIp(req);

            if (method == "GET" && path == "/kds/api/stations")
            {
                HandleStations(device, clientIp, res);
                return;
            }
            if (method == "GET" && path == "/kds/api/items")
            {
                HandleItems(device, clientIp, req, res);
                return;
            }
            if (method == "GET" && path == "/kds/api/image")
            {
                HandleImage(req, res);
                return;
            }
            if (method == "POST" && path == "/kds/api/advance")
            {
                HandleAdvance(device, clientIp, req, res);
                return;
            }
            if (method == "POST" && path == "/kds/api/complete")
            {
                HandleComplete(device, clientIp, req, res);
                return;
            }
            if (method == "POST" && path == "/kds/api/return")
            {
                HandleReturn(device, clientIp, req, res);
                return;
            }
            if (method == "POST" && path == "/kds/api/undo")
            {
                HandleUndo(device, clientIp, req, res);
                return;
            }
            if (method == "POST" && path == "/kds/api/confirm-cancel")
            {
                HandleConfirmCancel(device, clientIp, req, res);
                return;
            }

            WriteKdsJson(res, 404, KdsJson.BuildErrorJson("Lệnh KDS không được hỗ trợ."));
        }

        private void HandleStations(KdsDeviceInfo device, string clientIp, HttpListenerResponse res)
        {
            List<KitchenStation> all = new KitchenStationService(_databasePath).LoadStations();
            CacheStationNames(all);
            List<KitchenStation> screenStations = KdsRules.SelectScreenStations(all);
            _devices.RecordActivity(device.Id, clientIp, null, null);
            WriteKdsJson(res, 200, KdsJson.BuildStationsJson(screenStations));
        }

        private void HandleItems(KdsDeviceInfo device, string clientIp, HttpListenerRequest req, HttpListenerResponse res)
        {
            string stationId = (req.QueryString["station"] ?? "").Trim();
            if (stationId.Length == 0)
            {
                WriteKdsJson(res, 400, KdsJson.BuildErrorJson("Thiếu mã trạm chế biến."));
                return;
            }

            long? sinceVersion = KdsJson.TryParseSinceVersion(req.QueryString["since"]);
            string stationName = ResolveStationName(stationId);
            _devices.RecordActivity(device.Id, clientIp, stationId, stationName);

            DateTime now = _clock();
            long currentVersion;
            List<KdsItem> displayItems = new KdsService(_databasePath).LoadStationDisplayItems(stationId, out currentVersion, now);
            string json = KdsJson.BuildItemsJson(sinceVersion, currentVersion, displayItems, now);
            WriteKdsJson(res, 200, json);
        }

        private void HandleAdvance(KdsDeviceInfo device, string clientIp, HttpListenerRequest req, HttpListenerResponse res)
        {
            JObject body = RemoteOrderRouter.ReadJsonBody(req);
            string id = RemoteOrderRouter.ReadStr(body, "id");
            KdsItemStatus status;
            if (id.Length == 0 || body == null || !KdsJson.TryParseStatus(body["status"], out status))
            {
                WriteKdsJson(res, 400, KdsJson.BuildErrorJson("Thiếu thông tin chuyển trạng thái món."));
                return;
            }

            bool ok = ExecuteKdsWrite(device, clientIp, (svc, devName, now) => svc.AdvanceStatus(id, status, devName, now));
            WriteKdsJson(res, 200, KdsJson.BuildActionResultJson(ok));
        }

        private void HandleComplete(KdsDeviceInfo device, string clientIp, HttpListenerRequest req, HttpListenerResponse res)
        {
            JObject body = RemoteOrderRouter.ReadJsonBody(req);
            string id = RemoteOrderRouter.ReadStr(body, "id");
            KdsItemStatus status;
            if (id.Length == 0 || body == null || !KdsJson.TryParseStatus(body["status"], out status))
            {
                WriteKdsJson(res, 400, KdsJson.BuildErrorJson("Thiếu thông tin hoàn thành món."));
                return;
            }

            bool ok = ExecuteKdsWrite(device, clientIp, (svc, devName, now) => svc.CompleteImmediately(id, status, devName, now));
            WriteKdsJson(res, 200, KdsJson.BuildActionResultJson(ok));
        }

        private void HandleReturn(KdsDeviceInfo device, string clientIp, HttpListenerRequest req, HttpListenerResponse res)
        {
            JObject body = RemoteOrderRouter.ReadJsonBody(req);
            string id = RemoteOrderRouter.ReadStr(body, "id");
            if (id.Length == 0)
            {
                WriteKdsJson(res, 400, KdsJson.BuildErrorJson("Thiếu mã món cần trả lại."));
                return;
            }

            bool ok = ExecuteKdsWrite(device, clientIp, (svc, devName, now) => svc.ReturnToCooking(id, devName, now));
            WriteKdsJson(res, 200, KdsJson.BuildActionResultJson(ok));
        }

        private void HandleUndo(KdsDeviceInfo device, string clientIp, HttpListenerRequest req, HttpListenerResponse res)
        {
            JObject body = RemoteOrderRouter.ReadJsonBody(req);
            string id = RemoteOrderRouter.ReadStr(body, "id");
            KdsItemStatus status;
            KdsItemStatus previous;
            if (id.Length == 0 || body == null
                || !KdsJson.TryParseStatus(body["status"], out status)
                || !KdsJson.TryParseStatus(body["previous"], out previous))
            {
                WriteKdsJson(res, 400, KdsJson.BuildErrorJson("Thiếu thông tin hoàn tác món."));
                return;
            }

            bool ok = ExecuteKdsWrite(device, clientIp, (svc, devName, now) => svc.UndoStatus(id, status, previous, devName, now));
            WriteKdsJson(res, 200, KdsJson.BuildActionResultJson(ok));
        }

        private void HandleConfirmCancel(KdsDeviceInfo device, string clientIp, HttpListenerRequest req, HttpListenerResponse res)
        {
            JObject body = RemoteOrderRouter.ReadJsonBody(req);
            string id = RemoteOrderRouter.ReadStr(body, "id");
            if (id.Length == 0)
            {
                WriteKdsJson(res, 400, KdsJson.BuildErrorJson("Thiếu mã món cần xác nhận hủy."));
                return;
            }

            bool ok = ExecuteKdsWrite(device, clientIp, (svc, devName, now) => svc.ConfirmCancel(id, devName, now));
            WriteKdsJson(res, 200, KdsJson.BuildActionResultJson(ok));
        }

        private void HandleImage(HttpListenerRequest req, HttpListenerResponse res)
        {
            string productId = (req.QueryString["id"] ?? "").Trim();
            if (productId.Length == 0)
            {
                WriteEmptyImage(res);
                return;
            }

            byte[] bytes = GetCachedProductImage(productId);
            if (bytes != null && bytes.Length > 0)
            {
                RemoteOrderRouter.WriteBytes(res, 200, RemoteOrderRouter.DetectImageContentType(bytes), bytes, "private, max-age=3600");
                return;
            }

            WriteEmptyImage(res);
        }

        private bool ExecuteKdsWrite(
            KdsDeviceInfo device,
            string clientIp,
            Func<KdsService, string, DateTime, bool> action)
        {
            _devices.RecordActivity(device.Id, clientIp, null, null);
            string devName = !string.IsNullOrWhiteSpace(device.Name) ? device.Name : KdsDeviceStore.DefaultDeviceName;
            lock (_writeLock)
            {
                DateTime now = _clock();
                var svc = new KdsService(_databasePath);
                return action(svc, devName, now);
            }
        }

        private byte[] GetCachedProductImage(string productId)
        {
            DateTime utcNow = DateTime.UtcNow;
            lock (_imgCacheLock)
            {
                CachedImageEntry entry;
                if (_imgCache.TryGetValue(productId, out entry) && (utcNow - entry.LoadedAtUtc) <= ImageCacheTtl)
                    return entry.Data;
            }

            byte[] loaded = null;
            try
            {
                ProductRow row = new ProductRepository(_databasePath).LoadProduct(productId);
                if (row != null && row.Image != null && row.Image.Length > 0)
                    loaded = row.Image;
            }
            catch
            {
            }

            lock (_imgCacheLock)
            {
                if (_imgCache.Count >= MaxCachedImages)
                    _imgCache.Clear();
                _imgCache[productId] = new CachedImageEntry { Data = loaded, LoadedAtUtc = utcNow };
            }
            return loaded;
        }

        private string ResolveStationName(string stationId)
        {
            DateTime utcNow = DateTime.UtcNow;
            lock (_stationCacheLock)
            {
                string cached;
                if ((utcNow - _stationCacheLoadedAtUtc) <= StationCacheTtl
                    && _stationNames.TryGetValue(stationId, out cached))
                {
                    return cached;
                }
            }

            try
            {
                List<KitchenStation> all = new KitchenStationService(_databasePath).LoadStations();
                CacheStationNames(all);
            }
            catch
            {
            }

            lock (_stationCacheLock)
            {
                string name;
                return _stationNames.TryGetValue(stationId, out name) ? name : "";
            }
        }

        private void CacheStationNames(IList<KitchenStation> stations)
        {
            var map = new Dictionary<string, string>(StringComparer.Ordinal);
            if (stations != null)
            {
                for (int i = 0; i < stations.Count; i++)
                {
                    KitchenStation st = stations[i];
                    if (st != null && !string.IsNullOrWhiteSpace(st.Id))
                        map[st.Id] = st.Name ?? "";
                }
            }
            lock (_stationCacheLock)
            {
                _stationNames = map;
                _stationCacheLoadedAtUtc = DateTime.UtcNow;
            }
        }

        private static void WriteEmptyImage(HttpListenerResponse res)
        {
            res.Headers["X-Kds-Empty-Image"] = "1";
            RemoteOrderRouter.WriteBytes(res, 200, "image/png", RemoteOrderRouter.EmptyPngBytes, "private, max-age=3600");
        }

        private static void WriteKdsJson(HttpListenerResponse res, int statusCode, string json)
        {
            RemoteOrderRouter.WriteRawJson(res, statusCode, json);
        }

        private static string FormatLockoutMessage(int remainingSeconds)
        {
            int sec = Math.Max(1, remainingSeconds);
            return "Bạn đã nhập sai khóa KDS quá nhiều lần. Vui lòng thử lại sau " + sec + " giây.";
        }
    }
}
