using System;
using System.Collections.Generic;
using System.Net;
using Kazuko_FnB.Services.CustomerDisplay;
using Kazuko_FnB.Services.Tv;
using Newtonsoft.Json.Linq;

namespace Kazuko_FnB.Services.Remote
{
    /// <summary>
    /// Định tuyến nhóm đường dẫn /tv/* của trang chiếu TV quảng cáo trên <see cref="RemoteOrderServer"/>.
    /// Xác thực độc lập bằng X-Tv-Token (và ?t= cho /tv/media/*, /tv/api/logo) cùng bộ khóa IP riêng.
    /// Phần cache cấu hình, logo quán và hàm phụ đặt ở TvRouter.Helpers.cs.
    /// </summary>
    internal sealed partial class TvRouter
    {
        public const string TokenHeaderName = "X-Tv-Token";
        private const string MediaPrefix = "/tv/media/";

        private readonly object _cacheSync = new object();
        private readonly string _databasePath;
        private readonly string _storeName;
        private readonly CustomerDisplayHub _cdHub;
        private readonly TvConfigStore _configStore;
        private readonly TvMediaLibrary _mediaLibrary;
        private readonly TvPairingManager _pairing;
        private readonly TvDeviceRuntimeStore _runtime;
        private readonly RemoteIpLockout _lockout;
        private readonly Action _onDevicesChanged;
        private readonly Func<DateTime> _clock;

        private TvConfig _cachedConfig;
        private DateTime _cachedWriteUtc;
        private long _cachedFileLen = -1;
        private bool _fallbackLogoLoaded;
        private byte[] _fallbackLogoBytes;
        private string _fallbackLogoContentType = "image/png";

        public TvRouter(
            string databasePath,
            string storeName,
            CustomerDisplayHub cdHub,
            TvPairingManager pairing,
            TvDeviceRuntimeStore runtime,
            RemoteIpLockout lockout,
            Action onDevicesChanged = null,
            Func<DateTime> clock = null)
        {
            _databasePath = databasePath ?? "";
            _storeName = storeName ?? "";
            _cdHub = cdHub ?? CustomerDisplayHub.Instance;
            _configStore = new TvConfigStore(_databasePath);
            _mediaLibrary = new TvMediaLibrary(_databasePath);
            _pairing = pairing ?? throw new ArgumentNullException("pairing");
            _runtime = runtime ?? throw new ArgumentNullException("runtime");
            _lockout = lockout ?? throw new ArgumentNullException("lockout");
            _onDevicesChanged = onDevicesChanged;
            _clock = clock ?? (() => DateTime.Now);
        }

        public static bool IsTvPath(string path)
        {
            if (string.IsNullOrEmpty(path))
                return false;
            return string.Equals(path, "/tv", StringComparison.Ordinal)
                || path.StartsWith("/tv/", StringComparison.Ordinal);
        }

        public void InvalidateConfigCache()
        {
            lock (_cacheSync)
            {
                _cachedConfig = null;
                _cachedWriteUtc = DateTime.MinValue;
                _cachedFileLen = -1;
            }
        }

        public void Handle(string method, string path, HttpListenerRequest req, HttpListenerResponse res)
        {
            try
            {
                if (method == "GET" && (path == "/tv" || path == "/tv/" || path == "/tv/index.html"))
                {
                    RemoteOrderRouter.WriteText(res, 200, "text/html; charset=utf-8", TvWebAssets.BuildPageHtml(ResolveStoreName()));
                    return;
                }

                if (method == "GET" && path.StartsWith("/tv/app/", StringComparison.Ordinal))
                {
                    HandleStaticAsset(path.Substring("/tv/app/".Length), res);
                    return;
                }

                if (method == "POST" && path == "/tv/api/pair")
                {
                    HandlePair(req, res);
                    return;
                }

                if (method == "GET" && path == "/tv/api/state")
                {
                    HandleState(req, res);
                    return;
                }

                if (method == "GET" && path == "/tv/api/logo")
                {
                    HandleLogo(req, res);
                    return;
                }

                if ((method == "GET" || method == "HEAD") && path.StartsWith(MediaPrefix, StringComparison.Ordinal))
                {
                    HandleMedia(method, path, req, res);
                    return;
                }

                if (method == "GET" && path.StartsWith("/tv/", StringComparison.Ordinal) && !path.StartsWith("/tv/api/", StringComparison.Ordinal))
                {
                    string rel = path.Substring("/tv/".Length);
                    if (rel.IndexOf('/') < 0 && TryServeStaticAsset(rel, res))
                        return;
                }

                WriteTvJson(res, 404, TvJson.BuildErrorJson("Không tìm thấy đường dẫn TV quảng cáo."));
            }
            catch (Exception)
            {
                try { WriteTvJson(res, 500, TvJson.BuildErrorJson("Lỗi xử lý yêu cầu TV quảng cáo trên máy quầy.")); }
                catch { }
            }
        }

        private static void HandleStaticAsset(string rel, HttpListenerResponse res)
        {
            if (!TryServeStaticAsset(rel, res))
                WriteTvJson(res, 404, TvJson.BuildErrorJson("Không tìm thấy tài nguyên trang chiếu TV."));
        }

        private static bool TryServeStaticAsset(string rel, HttpListenerResponse res)
        {
            if (string.IsNullOrEmpty(rel))
                return false;
            int q = rel.IndexOf('?');
            if (q >= 0)
                rel = rel.Substring(0, q);

            string text;
            string contentType;
            if (!TvWebAssets.TryGet(rel, out text, out contentType))
                return false;
            RemoteOrderRouter.WriteText(res, 200, contentType, text, "no-cache");
            return true;
        }

        private void HandlePair(HttpListenerRequest req, HttpListenerResponse res)
        {
            string clientIp = RemoteOrderRouter.GetClientIp(req);
            int remainingSec;
            if (_lockout.IsLocked(clientIp, out remainingSec))
            {
                WriteTvJson(res, 429, TvJson.BuildErrorJson(FormatLockoutMessage(remainingSec), remainingSec));
                return;
            }

            JObject body = RemoteOrderRouter.ReadJsonBody(req);
            if (body == null)
            {
                WriteTvJson(res, 400, TvJson.BuildErrorJson("Dữ liệu ghép TV không hợp lệ."));
                return;
            }

            string code = RemoteOrderRouter.ReadStr(body, "code");
            if (code.Length == 0)
                code = RemoteOrderRouter.ReadStr(body, "pair");

            DateTime now = _clock();
            TvPairCodeTicket ticket;
            if (!_pairing.ConsumePairCode(code, now, out ticket))
            {
                int lockSec;
                if (_lockout.RecordFailure(clientIp, out lockSec))
                {
                    WriteTvJson(res, 429, TvJson.BuildErrorJson(FormatLockoutMessage(lockSec), lockSec));
                    return;
                }
                WriteTvJson(res, 403, TvJson.BuildErrorJson(
                    "Mã ghép không đúng hoặc đã hết hạn. Hãy tạo mã ghép mới trên máy quầy.",
                    null,
                    false,
                    false,
                    true));
                return;
            }

            string rawToken = TvPairingManager.GenerateRawToken();
            string tokenHash = TvPairingManager.ComputeTokenHash(rawToken);
            TvDevice pairedDevice = null;

            _configStore.Update(cfg =>
            {
                TvDevice found = TvService.FindDevice(cfg, ticket.DeviceId);
                if (found != null)
                {
                    found.TokenHash = tokenHash;
                    found.PairedIp = ticket.ServerIp ?? "";
                    pairedDevice = found.Clone();
                }
            });

            InvalidateConfigCache();

            if (pairedDevice == null)
            {
                WriteTvJson(res, 404, TvJson.BuildErrorJson("TV này không còn tồn tại trong cấu hình máy quầy.", null, false, true));
                return;
            }

            _lockout.RecordSuccess(clientIp);
            _runtime.ClearDevice(pairedDevice.Id);
            _runtime.RecordPoll(pairedDevice.Id, clientIp, "", "", now);
            RaiseDevicesChanged();

            WriteTvJson(res, 200, TvJson.BuildPairResultJson(rawToken, pairedDevice.Id, pairedDevice.Name));
        }

        private void HandleState(HttpListenerRequest req, HttpListenerResponse res)
        {
            TvConfig cfg;
            TvDevice device;
            string clientIp;
            if (!TryAuthenticateRequest(req, res, false, out cfg, out device, out clientIp))
                return;

            DateTime now = _clock();
            string playing = req.QueryString["playing"] ?? "";
            string err = req.QueryString["err"] ?? "";
            string clientVersion = (req.QueryString["v"] ?? "").Trim();

            _runtime.RecordPoll(device.Id, clientIp, playing, err, now);
            bool reload = _runtime.ConsumeReloadFlag(device.Id);

            TvPlaylist playlist = ResolveDevicePlaylist(cfg, device);
            List<TvPlaylistItem> playableItems = TvScheduleRules.FilterPlayableItems(
                playlist,
                cfg.Media,
                m => _mediaLibrary.FileExists(m),
                now);
            List<TvMedia> playableMusic = TvScheduleRules.FilterPlayableMusic(
                playlist,
                cfg.Media,
                m => _mediaLibrary.FileExists(m));

            Dictionary<string, TvMedia> mediaMap = BuildMediaMap(cfg.Media);
            string storeName = ResolveStoreName();
            bool hasLogo;
            long logoVersion;
            ResolveLogoMeta(out hasLogo, out logoVersion);

            string version = TvJson.ComputeStateVersion(
                device,
                playlist,
                playableItems,
                playableMusic,
                mediaMap,
                storeName,
                hasLogo,
                logoVersion);
            bool changed = reload || !string.Equals(clientVersion, version, StringComparison.Ordinal);

            string json = TvJson.BuildStateJson(
                version,
                changed,
                device,
                playlist,
                playableItems,
                playableMusic,
                mediaMap,
                storeName,
                hasLogo,
                logoVersion,
                reload,
                now);
            WriteTvJson(res, 200, json);
        }

        private void HandleLogo(HttpListenerRequest req, HttpListenerResponse res)
        {
            TvConfig cfg;
            TvDevice device;
            string clientIp;
            if (!TryAuthenticateRequest(req, res, true, out cfg, out device, out clientIp))
                return;

            string contentType;
            byte[] data = LoadLogoBytes(out contentType);
            if (data == null || data.Length == 0)
            {
                WriteTvJson(res, 404, TvJson.BuildErrorJson("Chưa có logo quán."));
                return;
            }
            RemoteOrderRouter.WriteBytes(res, 200, contentType, data, "no-cache");
        }

        private void HandleMedia(string method, string path, HttpListenerRequest req, HttpListenerResponse res)
        {
            TvConfig cfg;
            TvDevice device;
            string clientIp;
            if (!TryAuthenticateRequest(req, res, true, out cfg, out device, out clientIp))
                return;

            string rawId = path.Substring(MediaPrefix.Length);
            int q = rawId.IndexOf('?');
            if (q >= 0)
                rawId = rawId.Substring(0, q);
            string mediaId = Uri.UnescapeDataString(rawId).Trim();
            if (mediaId.Length == 0 || mediaId.IndexOf('/') >= 0 || mediaId.IndexOf('\\') >= 0)
            {
                WriteTvJson(res, 404, TvJson.BuildErrorJson("Không tìm thấy media yêu cầu."));
                return;
            }

            TvPlaylist playlist = ResolveDevicePlaylist(cfg, device);
            if (!TvService.PlaylistUsesMedia(playlist, mediaId))
            {
                WriteTvJson(res, 403, TvJson.BuildErrorJson("Media này không thuộc danh sách phát của TV."));
                return;
            }

            TvMedia media = TvService.FindMedia(cfg, mediaId);
            if (media == null)
            {
                WriteTvJson(res, 404, TvJson.BuildErrorJson("Không tìm thấy media trong thư viện."));
                return;
            }

            string filePath = _mediaLibrary.GetMediaFilePath(media);
            TvMediaStreamer.ServeFile(method, filePath, req, res);
        }
    }
}
