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
    /// Cung cấp tài nguyên tĩnh (HTML, CSS, JS) cho trang web màn hình bếp KDS theo danh sách trắng.
    /// Bản Debug ưu tiên đọc từ thư mục nguồn Remote\WebApp\kds; bản Release đọc từ EmbeddedResource và cache.
    /// </summary>
    internal static class KdsWebAssets
    {
        private const string ResourcePrefix = "KazukoWeb/kds/";
        private const string ContentTypeHtml = "text/html; charset=utf-8";
        private const string ContentTypeCss = "text/css; charset=utf-8";
        private const string ContentTypeJs = "application/javascript; charset=utf-8";

        private static readonly Dictionary<string, string> Whitelist = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            { "kds.html", ContentTypeHtml },
            { "kds.css", ContentTypeCss },
            { "kds-settings.js", ContentTypeJs },
            { "kds-sound.js", ContentTypeJs },
            { "kds-ui.js", ContentTypeJs },
            { "kds.js", ContentTypeJs }
        };

        private static readonly object ResourceLock = new object();
        private static readonly Dictionary<string, string> ResourceCache = new Dictionary<string, string>(StringComparer.Ordinal);

#if DEBUG
        private const int MaxDebugProbeLevels = 8;
        private static readonly object DebugDirLock = new object();
        private static bool _debugDirProbed;
        private static string _debugKdsDir;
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

        public static string BuildPageHtml(string storeName)
        {
            string html = LoadAsset("kds.html");
            if (html == null)
                return "";
            string safeStore = WebUtility.HtmlEncode(string.IsNullOrWhiteSpace(storeName) ? AppBrand.Name : storeName.Trim());
            return html.Replace("{{STORE_NAME}}", safeStore);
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
            string dir = GetDebugKdsDir();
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

        private static string GetDebugKdsDir()
        {
            lock (DebugDirLock)
            {
                if (!_debugDirProbed)
                {
                    _debugKdsDir = ProbeDebugKdsDir();
                    _debugDirProbed = true;
                }
                return _debugKdsDir;
            }
        }

        private static string ProbeDebugKdsDir()
        {
            try
            {
                string baseDir = AppDomain.CurrentDomain.BaseDirectory;
                if (string.IsNullOrWhiteSpace(baseDir))
                    return null;

                DirectoryInfo dir = new DirectoryInfo(baseDir);
                for (int level = 0; level <= MaxDebugProbeLevels && dir != null; level++, dir = dir.Parent)
                {
                    string direct = Path.Combine(dir.FullName, "Kazuko_FnB.Services", "Remote", "WebApp", "kds");
                    if (File.Exists(Path.Combine(direct, "kds.html")))
                        return direct;

                    string nested = Path.Combine(dir.FullName, "Kazuko_FnB", "Kazuko_FnB.Services", "Remote", "WebApp", "kds");
                    if (File.Exists(Path.Combine(nested, "kds.html")))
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
