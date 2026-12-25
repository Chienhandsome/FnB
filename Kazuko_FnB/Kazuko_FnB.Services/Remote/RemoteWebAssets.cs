using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Reflection;
using System.Text;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Services.Remote
{
    /// <summary>
    /// Cung cấp tài nguyên tĩnh (HTML, CSS, JS) cho web app Order từ xa.
    /// Bản Debug ưu tiên đọc trực tiếp từ thư mục nguồn để sửa không cần build lại;
    /// bản Release (hoặc khi không tìm thấy thư mục nguồn) đọc từ EmbeddedResource và cache trong bộ nhớ.
    /// </summary>
    internal static class RemoteWebAssets
    {
        public const string InvalidKeyMessage = "Mã kết nối không đúng. Mời bạn quét lại QR ở máy quầy.";

        private const string ResourcePrefix = "KazukoWeb/";
        private const string ContentTypeHtml = "text/html; charset=utf-8";
        private const string ContentTypeCss = "text/css; charset=utf-8";
        private const string ContentTypeJs = "application/javascript; charset=utf-8";

        private static readonly Dictionary<string, string> Whitelist = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            { "index.html", ContentTypeHtml },
            { "invalid.html", ContentTypeHtml },
            { "css/base.css", ContentTypeCss },
            { "css/order.css", ContentTypeCss },
            { "js/core.js", ContentTypeJs },
            { "js/order-dialogs.js", ContentTypeJs },
            { "js/order-ui.js", ContentTypeJs },
            { "js/order-actions.js", ContentTypeJs },
            { "js/order.js", ContentTypeJs },
            { "js/transfer.js", ContentTypeJs },
            { "js/pay.js", ContentTypeJs }
        };

        private static readonly object ResourceLock = new object();
        private static readonly Dictionary<string, string> ResourceCache = new Dictionary<string, string>(StringComparer.Ordinal);

#if DEBUG
        private const int MaxDebugProbeLevels = 8;
        private static readonly object DebugDirLock = new object();
        private static bool _debugDirProbed;
        private static string _debugWebAppDir;
#endif

        public static bool TryGet(string relPath, out string text, out string contentType)
        {
            text = null;
            contentType = null;
            if (string.IsNullOrEmpty(relPath))
                return false;

            string ct;
            if (!Whitelist.TryGetValue(relPath, out ct))
                return false;

            string loaded = LoadAsset(relPath);
            if (loaded == null)
                return false;

            text = loaded;
            contentType = ct;
            return true;
        }

        public static string BuildInvalidKeyHtml()
        {
            string html = LoadAsset("invalid.html");
            if (html == null)
                return "";
            return html
                .Replace("{{BRAND_NAME}}", WebUtility.HtmlEncode(AppBrand.Name))
                .Replace("{{INVALID_MSG}}", WebUtility.HtmlEncode(InvalidKeyMessage));
        }

        public static string BuildAppHtml(string storeName)
        {
            string html = LoadAsset("index.html");
            if (html == null)
                return "";
            string safeStore = WebUtility.HtmlEncode(string.IsNullOrWhiteSpace(storeName) ? AppBrand.Name : storeName.Trim());
            string safeInvalid = WebUtility.HtmlEncode(InvalidKeyMessage);
            return html
                .Replace("{{INVALID_MSG}}", safeInvalid)
                .Replace("{{STORE_NAME}}", safeStore);
        }

        private static string LoadAsset(string relPath)
        {
#if DEBUG
            string fromDisk = TryReadFromDisk(relPath);
            if (fromDisk != null)
                return fromDisk;
#endif
            return ReadFromResource(relPath);
        }

        private static string ReadFromResource(string relPath)
        {
            lock (ResourceLock)
            {
                string cached;
                if (ResourceCache.TryGetValue(relPath, out cached))
                    return cached;
            }

            string resourceName = ResourcePrefix + relPath;
            using (Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(resourceName))
            {
                if (stream == null)
                    return null;
                using (var reader = new StreamReader(stream, Encoding.UTF8, true))
                {
                    string content = reader.ReadToEnd();
                    lock (ResourceLock)
                    {
                        ResourceCache[relPath] = content;
                    }
                    return content;
                }
            }
        }

#if DEBUG
        private static string TryReadFromDisk(string relPath)
        {
            string dir = GetDebugWebAppDir();
            if (string.IsNullOrEmpty(dir))
                return null;
            try
            {
                string fullPath = Path.Combine(dir, relPath.Replace('/', Path.DirectorySeparatorChar));
                if (!File.Exists(fullPath))
                    return null;
                return File.ReadAllText(fullPath, Encoding.UTF8);
            }
            catch
            {
                return null;
            }
        }

        private static string GetDebugWebAppDir()
        {
            lock (DebugDirLock)
            {
                if (!_debugDirProbed)
                {
                    _debugWebAppDir = ProbeDebugWebAppDir();
                    _debugDirProbed = true;
                }
                return _debugWebAppDir;
            }
        }

        private static string ProbeDebugWebAppDir()
        {
            try
            {
                string baseDir = AppDomain.CurrentDomain.BaseDirectory;
                if (string.IsNullOrWhiteSpace(baseDir))
                    return null;

                DirectoryInfo dir = new DirectoryInfo(baseDir);
                for (int level = 0; level <= MaxDebugProbeLevels && dir != null; level++, dir = dir.Parent)
                {
                    string direct = Path.Combine(dir.FullName, "Kazuko_FnB.Services", "Remote", "WebApp");
                    if (File.Exists(Path.Combine(direct, "index.html")))
                        return direct;

                    string nested = Path.Combine(dir.FullName, "Kazuko_FnB", "Kazuko_FnB.Services", "Remote", "WebApp");
                    if (File.Exists(Path.Combine(nested, "index.html")))
                        return nested;
                }
            }
            catch
            {
            }
            return null;
        }
#endif
    }
}
