using System;
using System.Globalization;
using System.IO;

namespace Kazuko_FnB.Services.Remote
{
    /// <summary>Kết quả phân tích header HTTP Range (bytes=start-end, bytes=start-, bytes=-suffix).</summary>
    public sealed class TvByteRangeResult
    {
        public bool HasRange { get; set; }
        public bool IsSatisfiable { get; set; }
        public long Start { get; set; }
        public long End { get; set; }
        public long TotalLength { get; set; }

        public long Length
        {
            get
            {
                if (!IsSatisfiable || TotalLength <= 0 || End < Start)
                    return 0;
                return (End - Start) + 1L;
            }
        }

        public string ContentRangeHeader
        {
            get
            {
                if (!IsSatisfiable)
                    return "bytes */" + Math.Max(0L, TotalLength).ToString(CultureInfo.InvariantCulture);
                return string.Format(
                    CultureInfo.InvariantCulture,
                    "bytes {0}-{1}/{2}",
                    Start,
                    End,
                    TotalLength);
            }
        }
    }

    /// <summary>
    /// Luật thuần phân tích header HTTP Range và ánh xạ MIME theo đuôi file cho TV quảng cáo và màn hình phụ.
    /// Không phụ thuộc HttpListener hay hệ thống file.
    /// </summary>
    public static class TvRangeParser
    {
        public static TvByteRangeResult Parse(string rangeHeader, long totalLength)
        {
            long safeTotal = totalLength < 0 ? 0L : totalLength;
            if (string.IsNullOrWhiteSpace(rangeHeader))
            {
                return CreateFull(safeTotal);
            }

            string raw = rangeHeader.Trim();
            if (!raw.StartsWith("bytes=", StringComparison.OrdinalIgnoreCase))
            {
                // Đơn vị không phải bytes: bỏ qua Range, trả toàn bộ file (RFC 7233).
                return CreateFull(safeTotal);
            }

            string spec = raw.Substring("bytes=".Length).Trim();
            if (spec.Length == 0)
            {
                return CreateUnsatisfiable(safeTotal);
            }

            // Không hỗ trợ multi-range (multipart/byteranges): trả 200 đầy đủ theo RFC 7233.
            if (spec.IndexOf(',') >= 0)
            {
                return CreateFull(safeTotal);
            }

            if (safeTotal <= 0)
            {
                return CreateUnsatisfiable(safeTotal);
            }

            int dash = spec.IndexOf('-');
            if (dash < 0)
            {
                return CreateUnsatisfiable(safeTotal);
            }

            string left = spec.Substring(0, dash).Trim();
            string right = spec.Substring(dash + 1).Trim();

            if (left.Length == 0 && right.Length == 0)
            {
                return CreateUnsatisfiable(safeTotal);
            }

            long start;
            long end;

            if (left.Length == 0)
            {
                // Dạng suffix: bytes=-N (N byte cuối cùng).
                long suffix;
                if (!TryParseNonNegativeLong(right, out suffix) || suffix <= 0)
                    return CreateUnsatisfiable(safeTotal);
                if (suffix >= safeTotal)
                {
                    start = 0;
                    end = safeTotal - 1;
                }
                else
                {
                    start = safeTotal - suffix;
                    end = safeTotal - 1;
                }
            }
            else
            {
                if (!TryParseNonNegativeLong(left, out start))
                    return CreateUnsatisfiable(safeTotal);
                if (start >= safeTotal)
                    return CreateUnsatisfiable(safeTotal);

                if (right.Length == 0)
                {
                    end = safeTotal - 1;
                }
                else
                {
                    if (!TryParseNonNegativeLong(right, out end))
                        return CreateUnsatisfiable(safeTotal);
                    if (end < start)
                        return CreateUnsatisfiable(safeTotal);
                    if (end >= safeTotal)
                        end = safeTotal - 1;
                }
            }

            return new TvByteRangeResult
            {
                HasRange = true,
                IsSatisfiable = true,
                Start = start,
                End = end,
                TotalLength = safeTotal
            };
        }

        public static string GetMimeType(string fileNameOrExtension)
        {
            if (string.IsNullOrWhiteSpace(fileNameOrExtension))
                return "application/octet-stream";

            string s = fileNameOrExtension.Trim();
            string ext = s.StartsWith(".", StringComparison.Ordinal)
                && s.IndexOf(Path.DirectorySeparatorChar) < 0
                && s.IndexOf('/') < 0
                ? s
                : Path.GetExtension(s);

            if (string.IsNullOrEmpty(ext))
                return "application/octet-stream";

            switch (ext.ToLowerInvariant())
            {
                case ".jpg":
                case ".jpeg":
                    return "image/jpeg";
                case ".png":
                    return "image/png";
                case ".webp":
                    return "image/webp";
                case ".mp4":
                    return "video/mp4";
                case ".mp3":
                    return "audio/mpeg";
                case ".m4a":
                    return "audio/mp4";
                default:
                    return "application/octet-stream";
            }
        }

        private static TvByteRangeResult CreateFull(long totalLength)
        {
            return new TvByteRangeResult
            {
                HasRange = false,
                IsSatisfiable = true,
                Start = 0,
                End = totalLength > 0 ? totalLength - 1 : -1,
                TotalLength = totalLength
            };
        }

        private static TvByteRangeResult CreateUnsatisfiable(long totalLength)
        {
            return new TvByteRangeResult
            {
                HasRange = true,
                IsSatisfiable = false,
                Start = 0,
                End = -1,
                TotalLength = totalLength
            };
        }

        private static bool TryParseNonNegativeLong(string text, out long value)
        {
            value = 0;
            if (string.IsNullOrEmpty(text))
                return false;
            for (int i = 0; i < text.Length; i++)
            {
                if (text[i] < '0' || text[i] > '9')
                    return false;
            }
            return long.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out value) && value >= 0;
        }
    }
}
