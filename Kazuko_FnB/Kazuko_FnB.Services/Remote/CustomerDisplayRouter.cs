using System;
using System.Collections.Generic;
using System.Net;
using Kazuko_FnB.Services.CustomerDisplay;
using Kazuko_FnB.Services.Tv;
using Newtonsoft.Json.Linq;

namespace Kazuko_FnB.Services.Remote
{
    /// <summary>
    /// Định tuyến nhóm đường dẫn /cd/* của trang web màn hình phụ dùng chung RemoteOrderServer
    /// (docs/specs/man-hinh-phu/nghiep-vu.md §4; danh sách phát rảnh tv-quang-cao/nghiep-vu.md §7).
    /// Tách hoàn toàn xác thực (header X-Cd-Token, khóa riêng, lockout IP riêng) với Order từ xa, KDS và TV.
    /// </summary>
    internal sealed class CustomerDisplayRouter
    {
        public const string TokenHeaderName = "X-Cd-Token";
        private const string CdMediaPrefix = "/cd/media/";

        private readonly string _databasePath;
        private readonly string _storeName;
        private readonly CustomerDisplayHub _hub;
        private readonly Func<bool> _isWebEnabled;
        private readonly Func<string> _getAccessKey;
        private readonly CustomerDisplayDeviceStore _devices;
        private readonly RemoteIpLockout _lockout;

        public CustomerDisplayRouter(
            string databasePath,
            string storeName,
            CustomerDisplayHub hub,
            Func<bool> isWebEnabled,
            Func<string> getAccessKey,
            CustomerDisplayDeviceStore devices,
            RemoteIpLockout lockout)
        {
            _databasePath = databasePath ?? "";
            _storeName = storeName ?? "";
            _hub = hub ?? CustomerDisplayHub.Instance;
            _isWebEnabled = isWebEnabled ?? (() => false);
            _getAccessKey = getAccessKey ?? (() => "");
            _devices = devices ?? throw new ArgumentNullException("devices");
            _lockout = lockout ?? throw new ArgumentNullException("lockout");
        }

        public static bool IsCustomerDisplayPath(string path)
        {
            if (string.IsNullOrEmpty(path))
                return false;
            return string.Equals(path, "/cd", StringComparison.Ordinal)
                || path.StartsWith("/cd/", StringComparison.Ordinal);
        }

        public void Handle(string method, string path, HttpListenerRequest req, HttpListenerResponse res)
        {
            try
            {
                if (!_isWebEnabled())
                {
                    WriteCdJson(res, 404, CustomerDisplayJson.BuildErrorJson("Trang web màn hình phụ đang tắt."));
                    return;
                }

                if (method == "GET" && (path == "/cd" || path == "/cd/" || path == "/cd/index.html"))
                {
                    RemoteOrderRouter.WriteText(res, 200, "text/html; charset=utf-8", CustomerDisplayWebAssets.BuildPageHtml(_storeName));
                    return;
                }

                if (method == "GET" && path.StartsWith("/cd/app/", StringComparison.Ordinal))
                {
                    HandleStaticAsset(path, res);
                    return;
                }

                if (method == "POST" && path == "/cd/api/pair")
                {
                    HandlePair(req, res);
                    return;
                }

                if ((method == "GET" || method == "HEAD") && path.StartsWith(CdMediaPrefix, StringComparison.Ordinal))
                {
                    HandleAuthenticatedMedia(method, path, req, res);
                    return;
                }

                if (path.StartsWith("/cd/api/", StringComparison.Ordinal))
                {
                    HandleAuthenticatedApi(method, path, req, res);
                    return;
                }

                WriteCdJson(res, 404, CustomerDisplayJson.BuildErrorJson("Không tìm thấy đường dẫn màn hình phụ."));
            }
            catch (Exception)
            {
                try { WriteCdJson(res, 500, CustomerDisplayJson.BuildErrorJson("Lỗi xử lý yêu cầu màn hình phụ trên máy quầy.")); }
                catch { }
            }
        }

        private static void HandleStaticAsset(string path, HttpListenerResponse res)
        {
            string rel = path.Substring("/cd/app/".Length);
            int q = rel.IndexOf('?');
            if (q >= 0)
                rel = rel.Substring(0, q);

            string text;
            string contentType;
            if (!CustomerDisplayWebAssets.TryGet(rel, out text, out contentType))
            {
                WriteCdJson(res, 404, CustomerDisplayJson.BuildErrorJson("Không tìm thấy tài nguyên màn hình phụ."));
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
                WriteCdJson(res, 429, CustomerDisplayJson.BuildErrorJson(FormatLockoutMessage(remainingSec), remainingSec));
                return;
            }

            JObject body = RemoteOrderRouter.ReadJsonBody(req);
            if (body == null)
            {
                WriteCdJson(res, 400, CustomerDisplayJson.BuildErrorJson("Dữ liệu ghép thiết bị không hợp lệ."));
                return;
            }

            string key = RemoteOrderRouter.ReadStr(body, "key");
            string name = RemoteOrderRouter.ReadStr(body, "name");
            string currentKey = (_getAccessKey() ?? "").Trim();

            if (!RemoteSessionStore.ConstantTimeEquals(key, currentKey))
            {
                int lockSec;
                if (_lockout.RecordFailure(clientIp, out lockSec))
                {
                    WriteCdJson(res, 429, CustomerDisplayJson.BuildErrorJson(FormatLockoutMessage(lockSec), lockSec));
                    return;
                }
                WriteCdJson(res, 403, CustomerDisplayJson.BuildErrorJson(
                    "Khóa màn hình phụ không đúng. Quét lại QR ở máy quầy.",
                    null,
                    false,
                    true));
                return;
            }

            _lockout.RecordSuccess(clientIp);
            string rawToken;
            CustomerDisplayDeviceInfo device = _devices.Pair(name, clientIp, out rawToken);
            WriteCdJson(res, 200, CustomerDisplayJson.BuildPairResultJson(rawToken, device));
        }

        private void HandleAuthenticatedApi(string method, string path, HttpListenerRequest req, HttpListenerResponse res)
        {
            string clientIp = RemoteOrderRouter.GetClientIp(req);
            int remainingSec;
            if (_lockout.IsLocked(clientIp, out remainingSec))
            {
                WriteCdJson(res, 429, CustomerDisplayJson.BuildErrorJson(FormatLockoutMessage(remainingSec), remainingSec));
                return;
            }

            string token = (req.Headers[TokenHeaderName] ?? "").Trim();
            CustomerDisplayDeviceInfo device;
            if (!_devices.TryAuthenticate(token, out device))
            {
                if (token.Length > 0)
                {
                    int lockSec;
                    if (_lockout.RecordFailure(clientIp, out lockSec))
                    {
                        WriteCdJson(res, 429, CustomerDisplayJson.BuildErrorJson(FormatLockoutMessage(lockSec), lockSec));
                        return;
                    }
                }
                WriteCdJson(res, 401, CustomerDisplayJson.BuildErrorJson(
                    "Cần ghép lại. Quét mã QR Màn hình phụ ở máy quầy.",
                    null,
                    true));
                return;
            }

            _lockout.RecordSuccess(clientIp);
            _devices.RecordActivity(device.Id, clientIp);

            if (method == "GET" && path == "/cd/api/state")
            {
                HandleState(req, res);
                return;
            }
            if (method == "GET" && path == "/cd/api/logo")
            {
                HandleLogo(res);
                return;
            }
            if (method == "GET" && path == "/cd/api/qr")
            {
                HandleQr(res);
                return;
            }
            if (method == "GET" && path == "/cd/api/idle")
            {
                HandleIdlePlaylist(res);
                return;
            }

            WriteCdJson(res, 404, CustomerDisplayJson.BuildErrorJson("Lệnh màn hình phụ không được hỗ trợ."));
        }

        private void HandleAuthenticatedMedia(string method, string path, HttpListenerRequest req, HttpListenerResponse res)
        {
            string clientIp = RemoteOrderRouter.GetClientIp(req);
            int remainingSec;
            if (_lockout.IsLocked(clientIp, out remainingSec))
            {
                WriteCdJson(res, 429, CustomerDisplayJson.BuildErrorJson(FormatLockoutMessage(remainingSec), remainingSec));
                return;
            }

            string token = (req.Headers[TokenHeaderName] ?? "").Trim();
            if (token.Length == 0)
                token = (req.QueryString["t"] ?? "").Trim();

            CustomerDisplayDeviceInfo device;
            if (!_devices.TryAuthenticate(token, out device))
            {
                if (token.Length > 0)
                {
                    int lockSec;
                    if (_lockout.RecordFailure(clientIp, out lockSec))
                    {
                        WriteCdJson(res, 429, CustomerDisplayJson.BuildErrorJson(FormatLockoutMessage(lockSec), lockSec));
                        return;
                    }
                }
                WriteCdJson(res, 401, CustomerDisplayJson.BuildErrorJson(
                    "Cần ghép lại. Quét mã QR Màn hình phụ ở máy quầy.",
                    null,
                    true));
                return;
            }

            _lockout.RecordSuccess(clientIp);
            _devices.RecordActivity(device.Id, clientIp);

            string rawId = path.Substring(CdMediaPrefix.Length);
            int q = rawId.IndexOf('?');
            if (q >= 0)
                rawId = rawId.Substring(0, q);
            string mediaId = Uri.UnescapeDataString(rawId).Trim();
            if (mediaId.Length == 0 || mediaId.IndexOf('/') >= 0 || mediaId.IndexOf('\\') >= 0)
            {
                WriteCdJson(res, 404, CustomerDisplayJson.BuildErrorJson("Không tìm thấy media yêu cầu."));
                return;
            }

            CustomerDisplayState st = _hub.GetState();
            CustomerDisplayContentOptions content = st != null ? st.Content : null;
            if (content == null || !content.IdlePlaylistEnabled || !FeatureGate.Has(FeaturePart.Tv))
            {
                WriteCdJson(res, 403, CustomerDisplayJson.BuildErrorJson("Chưa bật chiếu danh sách phát lúc rảnh."));
                return;
            }

            TvConfig tvCfg = new TvConfigStore(_databasePath).Load();
            TvPlaylist playlist = ResolveIdlePlaylist(tvCfg, content.IdlePlaylistId);
            if (!PlaylistContainsVisualMedia(playlist, mediaId))
            {
                WriteCdJson(res, 403, CustomerDisplayJson.BuildErrorJson("Media không thuộc danh sách phát rảnh đang chọn."));
                return;
            }

            TvMedia media = TvService.FindMedia(tvCfg, mediaId);
            if (media == null || (media.Kind != TvMediaKind.Image && media.Kind != TvMediaKind.Clip))
            {
                WriteCdJson(res, 404, CustomerDisplayJson.BuildErrorJson("Không tìm thấy media."));
                return;
            }

            string filePath = new TvMediaLibrary(_databasePath).GetMediaFilePath(media);
            TvMediaStreamer.ServeFile(method, filePath, req, res);
        }

        private void HandleIdlePlaylist(HttpListenerResponse res)
        {
            CustomerDisplayState st = _hub.GetState();
            CustomerDisplayContentOptions content = st != null ? st.Content : null;
            DateTime now = DateTime.Now;
            if (content == null || !content.IdlePlaylistEnabled || !FeatureGate.Has(FeaturePart.Tv))
            {
                WriteCdJson(res, 200, TvJson.BuildCdIdleJson(false, "", null, null, now));
                return;
            }

            TvConfig tvCfg = new TvConfigStore(_databasePath).Load();
            var mediaLib = new TvMediaLibrary(_databasePath);
            TvPlaylist playlist = ResolveIdlePlaylist(tvCfg, content.IdlePlaylistId);
            List<TvPlaylistItem> playable = TvScheduleRules.FilterPlayableItems(
                playlist,
                tvCfg.Media,
                m => mediaLib.FileExists(m),
                now);

            var mediaMap = new Dictionary<string, TvMedia>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < tvCfg.Media.Count; i++)
            {
                TvMedia m = tvCfg.Media[i];
                if (m != null && !string.IsNullOrWhiteSpace(m.Id) && !mediaMap.ContainsKey(m.Id))
                    mediaMap[m.Id] = m;
            }

            WriteCdJson(res, 200, TvJson.BuildCdIdleJson(true, playlist != null ? playlist.Id : "", playable, mediaMap, now));
        }

        private static TvPlaylist ResolveIdlePlaylist(TvConfig tvCfg, string playlistId)
        {
            if (tvCfg == null)
                return TvConfig.CreateDefaultPlaylist();
            TvPlaylist pl = !string.IsNullOrWhiteSpace(playlistId)
                ? TvService.FindPlaylist(tvCfg, playlistId)
                : null;
            if (pl != null)
                return pl;
            return TvService.FindPlaylist(tvCfg, TvConfig.DefaultPlaylistId) ?? TvConfig.CreateDefaultPlaylist();
        }

        private static bool PlaylistContainsVisualMedia(TvPlaylist playlist, string mediaId)
        {
            if (playlist == null || playlist.Items == null || string.IsNullOrWhiteSpace(mediaId))
                return false;
            for (int i = 0; i < playlist.Items.Count; i++)
            {
                TvPlaylistItem it = playlist.Items[i];
                if (it != null && string.Equals(it.MediaId, mediaId, StringComparison.OrdinalIgnoreCase))
                    return true;
            }
            return false;
        }

        private void HandleState(HttpListenerRequest req, HttpListenerResponse res)
        {
            long? clientVersion = CustomerDisplayJson.TryParseVersion(req.QueryString["v"]);
            CustomerDisplayState state = _hub.GetState();
            if (CustomerDisplayJson.IsUnchanged(clientVersion, state.Version))
            {
                res.StatusCode = 304;
                res.Headers["Cache-Control"] = "no-store, no-cache";
                res.ContentLength64 = 0;
                return;
            }
            WriteCdJson(res, 200, CustomerDisplayJson.BuildStateJson(null, state));
        }

        private void HandleLogo(HttpListenerResponse res)
        {
            string contentType;
            byte[] data = _hub.GetLogo(out contentType);
            if (data == null || data.Length == 0)
            {
                WriteCdJson(res, 404, CustomerDisplayJson.BuildErrorJson("Chưa có logo màn hình phụ."));
                return;
            }
            RemoteOrderRouter.WriteBytes(res, 200, contentType, data, "no-cache");
        }

        private void HandleQr(HttpListenerResponse res)
        {
            byte[] png = _hub.GetCurrentQrPng();
            if (png == null || png.Length == 0)
            {
                WriteCdJson(res, 404, CustomerDisplayJson.BuildErrorJson("Hiện chưa có mã VietQR."));
                return;
            }
            RemoteOrderRouter.WriteBytes(res, 200, "image/png", png, "no-store, no-cache");
        }

        private static void WriteCdJson(HttpListenerResponse res, int statusCode, string json)
        {
            RemoteOrderRouter.WriteRawJson(res, statusCode, json);
        }

        private static string FormatLockoutMessage(int remainingSeconds)
        {
            int sec = Math.Max(1, remainingSeconds);
            return "Bạn đã nhập sai khóa/mã màn hình phụ quá nhiều lần. Vui lòng thử lại sau " + sec + " giây.";
        }
    }
}
