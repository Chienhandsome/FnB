using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using Kazuko_FnB.Data;
using Kazuko_FnB.Services.CustomerDisplay;
using Kazuko_FnB.Services.Tv;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Services.Remote
{
    /// <summary>Hàm phụ trợ xác thực token, cache tv-config.dat theo thời gian sửa file và tải logo quán cho <see cref="TvRouter"/>.</summary>
    internal sealed partial class TvRouter
    {
        private bool TryAuthenticateRequest(
            HttpListenerRequest req,
            HttpListenerResponse res,
            bool allowQueryToken,
            out TvConfig cfg,
            out TvDevice device,
            out string clientIp)
        {
            cfg = null;
            device = null;
            clientIp = RemoteOrderRouter.GetClientIp(req);

            int remainingSec;
            if (_lockout.IsLocked(clientIp, out remainingSec))
            {
                WriteTvJson(res, 429, TvJson.BuildErrorJson(FormatLockoutMessage(remainingSec), remainingSec));
                return false;
            }

            string token = (req.Headers[TokenHeaderName] ?? "").Trim();
            if (token.Length == 0 && allowQueryToken)
                token = (req.QueryString["t"] ?? "").Trim();

            if (token.Length == 0)
            {
                WriteTvJson(res, 401, TvJson.BuildErrorJson("TV chưa được ghép với máy quầy.", null, false, true));
                return false;
            }

            cfg = GetCachedConfig();
            device = TvPairingManager.FindDeviceByToken(cfg.Devices, token);
            if (device == null)
            {
                int lockSec;
                if (_lockout.RecordFailure(clientIp, out lockSec))
                {
                    WriteTvJson(res, 429, TvJson.BuildErrorJson(FormatLockoutMessage(lockSec), lockSec));
                    return false;
                }
                WriteTvJson(res, 401, TvJson.BuildErrorJson("TV đã bị thu hồi, cần ghép lại.", null, true, false));
                return false;
            }

            _lockout.RecordSuccess(clientIp);
            return true;
        }

        private TvConfig GetCachedConfig()
        {
            string filePath = _configStore.FilePath;
            DateTime writeUtc = DateTime.MinValue;
            long fileLen = -1;
            try
            {
                if (File.Exists(filePath))
                {
                    var fi = new FileInfo(filePath);
                    writeUtc = fi.LastWriteTimeUtc;
                    fileLen = fi.Length;
                }
            }
            catch
            {
                writeUtc = DateTime.MinValue;
                fileLen = -1;
            }

            lock (_cacheSync)
            {
                if (_cachedConfig != null && _cachedWriteUtc == writeUtc && _cachedFileLen == fileLen)
                    return _cachedConfig;
            }

            TvConfig loaded = _configStore.Load();
            lock (_cacheSync)
            {
                _cachedConfig = loaded;
                _cachedWriteUtc = writeUtc;
                _cachedFileLen = fileLen;
                return _cachedConfig;
            }
        }

        private static TvPlaylist ResolveDevicePlaylist(TvConfig cfg, TvDevice device)
        {
            if (cfg == null)
                return TvConfig.CreateDefaultPlaylist();
            TvPlaylist pl = device != null ? TvService.FindPlaylist(cfg, device.PlaylistId) : null;
            if (pl != null)
                return pl;
            return TvService.FindPlaylist(cfg, TvConfig.DefaultPlaylistId) ?? TvConfig.CreateDefaultPlaylist();
        }

        private static Dictionary<string, TvMedia> BuildMediaMap(IList<TvMedia> list)
        {
            var map = new Dictionary<string, TvMedia>(StringComparer.OrdinalIgnoreCase);
            if (list == null)
                return map;
            for (int i = 0; i < list.Count; i++)
            {
                TvMedia m = list[i];
                if (m != null && !string.IsNullOrWhiteSpace(m.Id) && !map.ContainsKey(m.Id))
                    map[m.Id] = m;
            }
            return map;
        }

        private string ResolveStoreName()
        {
            try
            {
                CustomerDisplayState cd = _cdHub != null ? _cdHub.GetState() : null;
                if (cd != null && cd.Store != null && !string.IsNullOrWhiteSpace(cd.Store.Name))
                    return cd.Store.Name.Trim();
            }
            catch
            {
            }
            return !string.IsNullOrWhiteSpace(_storeName) ? _storeName.Trim() : AppBrand.Name;
        }

        private void ResolveLogoMeta(out bool hasLogo, out long logoVersion)
        {
            hasLogo = false;
            logoVersion = 0;
            try
            {
                CustomerDisplayState cd = _cdHub != null ? _cdHub.GetState() : null;
                if (cd != null && cd.Store != null && cd.Store.HasLogo)
                {
                    hasLogo = true;
                    logoVersion = cd.Store.LogoVersion;
                    return;
                }
            }
            catch
            {
            }

            string ct;
            byte[] fallback = LoadFallbackLogo(out ct);
            if (fallback != null && fallback.Length > 0)
            {
                hasLogo = true;
                logoVersion = 1;
            }
        }

        private byte[] LoadLogoBytes(out string contentType)
        {
            contentType = "image/png";
            if (_cdHub != null)
            {
                byte[] fromHub = _cdHub.GetLogo(out contentType);
                if (fromHub != null && fromHub.Length > 0)
                    return fromHub;
            }
            return LoadFallbackLogo(out contentType);
        }

        private byte[] LoadFallbackLogo(out string contentType)
        {
            contentType = "image/png";
            lock (_cacheSync)
            {
                if (_fallbackLogoLoaded)
                {
                    contentType = _fallbackLogoContentType;
                    return _fallbackLogoBytes;
                }
            }

            byte[] loaded = null;
            string ct = "image/png";
            if (!string.IsNullOrWhiteSpace(_databasePath))
            {
                try
                {
                    byte[] blob = new ConfigRepository(_databasePath).LoadBlob("LogoManHinhPhu");
                    if (blob != null && blob.Length > 0)
                    {
                        loaded = blob;
                        ct = RemoteOrderRouter.DetectImageContentType(blob);
                    }
                }
                catch
                {
                }
            }

            lock (_cacheSync)
            {
                _fallbackLogoLoaded = true;
                _fallbackLogoBytes = loaded;
                _fallbackLogoContentType = ct;
                contentType = ct;
                return loaded;
            }
        }

        private void RaiseDevicesChanged()
        {
            Action h = _onDevicesChanged;
            if (h != null)
            {
                try { h(); }
                catch { }
            }
        }

        private static void WriteTvJson(HttpListenerResponse res, int statusCode, string json)
        {
            RemoteOrderRouter.WriteRawJson(res, statusCode, json);
        }

        private static string FormatLockoutMessage(int remainingSeconds)
        {
            int sec = Math.Max(1, remainingSeconds);
            return "Bạn đã nhập sai mã ghép TV quá nhiều lần. Vui lòng thử lại sau " + sec + " giây.";
        }
    }
}
