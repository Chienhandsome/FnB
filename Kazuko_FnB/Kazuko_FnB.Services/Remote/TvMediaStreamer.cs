using System;
using System.IO;
using System.Net;

namespace Kazuko_FnB.Services.Remote
{
    /// <summary>
    /// Phục vụ file media tĩnh (ảnh, clip mp4, nhạc mp3/m4a) qua HttpListener theo từng đoạn 64 KB
    /// bằng FileStream (FileShare.ReadWrite), hỗ trợ HTTP Range (200 / 206 / 416) và Cache-Control dài.
    /// Không bao giờ nạp cả file lớn vào bộ nhớ; dùng chung cho /tv/media/* và /cd/media/*.
    /// </summary>
    public static class TvMediaStreamer
    {
        public const int ChunkSizeBytes = 64 * 1024;
        public const string MediaCacheControl = "public, max-age=31536000";

        public static void ServeFile(string method, string filePath, HttpListenerRequest req, HttpListenerResponse res)
        {
            if (string.IsNullOrWhiteSpace(filePath) || !File.Exists(filePath))
            {
                RemoteOrderRouter.WriteText(res, 404, "text/plain; charset=utf-8", "Không tìm thấy file media.");
                return;
            }

            FileStream fs = null;
            try
            {
                fs = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite, ChunkSizeBytes, FileOptions.SequentialScan);
                long totalLength = fs.Length;

                string rangeHeader = req != null ? req.Headers["Range"] : null;
                TvByteRangeResult range = TvRangeParser.Parse(rangeHeader, totalLength);

                res.Headers["Accept-Ranges"] = "bytes";
                res.Headers["Cache-Control"] = MediaCacheControl;

                if (range.HasRange && !range.IsSatisfiable)
                {
                    res.StatusCode = 416;
                    res.Headers["Content-Range"] = range.ContentRangeHeader;
                    res.ContentLength64 = 0;
                    return;
                }

                res.ContentType = TvRangeParser.GetMimeType(filePath);
                if (range.HasRange)
                {
                    res.StatusCode = 206;
                    res.Headers["Content-Range"] = range.ContentRangeHeader;
                }
                else
                {
                    res.StatusCode = 200;
                }

                long toSend = range.Length;
                res.ContentLength64 = toSend;

                if (string.Equals(method, "HEAD", StringComparison.OrdinalIgnoreCase) || toSend <= 0)
                    return;

                if (range.Start > 0)
                    fs.Seek(range.Start, SeekOrigin.Begin);

                var buffer = new byte[ChunkSizeBytes];
                long remaining = toSend;
                Stream output = res.OutputStream;

                while (remaining > 0)
                {
                    int want = remaining < buffer.Length ? (int)remaining : buffer.Length;
                    int read = fs.Read(buffer, 0, want);
                    if (read <= 0)
                        break;
                    output.Write(buffer, 0, read);
                    remaining -= read;
                }
            }
            catch (HttpListenerException)
            {
                // TV ngắt kết nối giữa chừng (tua clip, đổi bài, tắt trình duyệt): thoát êm.
            }
            catch (IOException)
            {
                // Lỗi luồng mạng khi phía TV đóng kết nối: thoát êm.
            }
            catch (ObjectDisposedException)
            {
            }
            finally
            {
                if (fs != null)
                {
                    try { fs.Dispose(); }
                    catch { }
                }
            }
        }
    }
}
