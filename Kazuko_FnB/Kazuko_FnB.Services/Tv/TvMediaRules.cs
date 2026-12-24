using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Services.Tv
{
    /// <summary>Thông tin file ứng viên cần kiểm duyệt trước khi chép vào thư viện TV.</summary>
    public sealed class TvMediaCandidate
    {
        public string SourcePath { get; set; }
        public string FileName { get; set; }
        public long SizeBytes { get; set; }
        public bool Exists { get; set; }
    }

    /// <summary>File hợp lệ đã qua kiểm giới hạn.</summary>
    public sealed class TvMediaAccepted
    {
        public string SourcePath { get; set; }
        public string FileName { get; set; }
        public TvMediaKind Kind { get; set; }
        public string Extension { get; set; }
        public long SizeBytes { get; set; }
    }

    /// <summary>File bị từ chối kèm lý do tiếng Việt.</summary>
    public sealed class TvMediaRejected
    {
        public string SourcePath { get; set; }
        public string FileName { get; set; }
        public string Reason { get; set; }
    }

    /// <summary>Kết quả kiểm duyệt một đợt chọn file.</summary>
    public sealed class TvMediaValidationResult
    {
        public List<TvMediaAccepted> Accepted { get; private set; }
        public List<TvMediaRejected> Rejected { get; private set; }

        public TvMediaValidationResult()
        {
            Accepted = new List<TvMediaAccepted>();
            Rejected = new List<TvMediaRejected>();
        }
    }

    /// <summary>
    /// Luật thuần kiểm tra định dạng, dung lượng, số lượng file và dung lượng ổ trống cho TV quảng cáo
    /// (docs/specs/tv-quang-cao/nghiep-vu.md §3). Không phụ thuộc WinForms hay đĩa.
    /// </summary>
    public static class TvMediaRules
    {
        public const long BytesPerKb = 1024L;
        public const long BytesPerMb = 1024L * 1024L;
        public const long BytesPerGb = 1024L * 1024L * 1024L;

        public const long MaxImageBytes = 5L * BytesPerMb;
        public const int MaxImageCount = 100;

        public const long MaxClipBytes = 500L * BytesPerMb;
        public const int MaxClipCount = 30;

        public const long MaxMusicBytes = 20L * BytesPerMb;
        public const int MaxMusicCount = 50;

        public const long MaxTotalBytes = 4L * BytesPerGb;
        public const long MinFreeDiskBytes = 1L * BytesPerGb;

        private static readonly HashSet<string> ImageExtensions = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            ".jpg", ".jpeg", ".png", ".webp"
        };

        private static readonly HashSet<string> ClipExtensions = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            ".mp4"
        };

        private static readonly HashSet<string> MusicExtensions = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            ".mp3", ".m4a"
        };

        public const string OpenFileFilter =
            "Tất cả media hỗ trợ|*.jpg;*.jpeg;*.png;*.webp;*.mp4;*.mp3;*.m4a|" +
            "Ảnh (*.jpg;*.jpeg;*.png;*.webp)|*.jpg;*.jpeg;*.png;*.webp|" +
            "Clip (*.mp4)|*.mp4|" +
            "Nhạc (*.mp3;*.m4a)|*.mp3;*.m4a|" +
            "Tất cả file (*.*)|*.*";

        public static bool TryGetKind(string pathOrExtension, out TvMediaKind kind)
        {
            kind = TvMediaKind.Image;
            if (string.IsNullOrWhiteSpace(pathOrExtension))
                return false;
            string s = pathOrExtension.Trim();
            string ext = s.StartsWith(".", StringComparison.Ordinal) && s.IndexOf(Path.DirectorySeparatorChar) < 0 && s.IndexOf('/') < 0
                ? s
                : Path.GetExtension(s);
            if (string.IsNullOrEmpty(ext))
                return false;
            if (ImageExtensions.Contains(ext))
            {
                kind = TvMediaKind.Image;
                return true;
            }
            if (ClipExtensions.Contains(ext))
            {
                kind = TvMediaKind.Clip;
                return true;
            }
            if (MusicExtensions.Contains(ext))
            {
                kind = TvMediaKind.Music;
                return true;
            }
            return false;
        }

        public static long MaxFileBytes(TvMediaKind kind)
        {
            switch (kind)
            {
                case TvMediaKind.Clip: return MaxClipBytes;
                case TvMediaKind.Music: return MaxMusicBytes;
                default: return MaxImageBytes;
            }
        }

        public static int MaxFileCount(TvMediaKind kind)
        {
            switch (kind)
            {
                case TvMediaKind.Clip: return MaxClipCount;
                case TvMediaKind.Music: return MaxMusicCount;
                default: return MaxImageCount;
            }
        }

        public static string KindLabel(TvMediaKind kind)
        {
            switch (kind)
            {
                case TvMediaKind.Clip: return "Clip";
                case TvMediaKind.Music: return "Nhạc";
                default: return "Ảnh";
            }
        }

        public static bool SupportsMp4Duration(string extensionOrFileName)
        {
            if (string.IsNullOrWhiteSpace(extensionOrFileName))
                return false;
            string ext = extensionOrFileName.StartsWith(".", StringComparison.Ordinal)
                ? extensionOrFileName
                : Path.GetExtension(extensionOrFileName);
            return string.Equals(ext, ".mp4", StringComparison.OrdinalIgnoreCase)
                || string.Equals(ext, ".m4a", StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Kiểm duyệt một đợt file chọn thêm: tách rõ danh sách nhận và danh sách từ chối kèm lý do tiếng Việt.
        /// Các file hợp lệ trong cùng lần chọn vẫn được nhận dù có file khác bị từ chối.
        /// </summary>
        public static TvMediaValidationResult ValidateBatch(
            IList<TvMediaCandidate> candidates,
            IList<TvMedia> existingMedia,
            long? availableFreeBytes)
        {
            var result = new TvMediaValidationResult();
            if (candidates == null || candidates.Count == 0)
                return result;

            int imageCount = 0;
            int clipCount = 0;
            int musicCount = 0;
            long totalBytes = 0;

            if (existingMedia != null)
            {
                for (int i = 0; i < existingMedia.Count; i++)
                {
                    TvMedia m = existingMedia[i];
                    if (m == null)
                        continue;
                    if (m.Kind == TvMediaKind.Image) imageCount++;
                    else if (m.Kind == TvMediaKind.Clip) clipCount++;
                    else if (m.Kind == TvMediaKind.Music) musicCount++;
                    if (m.SizeBytes > 0)
                        totalBytes += m.SizeBytes;
                }
            }

            long? remainingFree = availableFreeBytes;

            for (int i = 0; i < candidates.Count; i++)
            {
                TvMediaCandidate c = candidates[i];
                if (c == null)
                    continue;
                string name = !string.IsNullOrWhiteSpace(c.FileName)
                    ? c.FileName.Trim()
                    : (!string.IsNullOrWhiteSpace(c.SourcePath) ? Path.GetFileName(c.SourcePath) : "(không tên)");

                if (!c.Exists)
                {
                    result.Rejected.Add(Reject(c.SourcePath, name, "Không tìm thấy file."));
                    continue;
                }

                TvMediaKind kind;
                if (!TryGetKind(name, out kind))
                {
                    result.Rejected.Add(Reject(c.SourcePath, name,
                        "Định dạng không hỗ trợ (chỉ nhận ảnh .jpg/.jpeg/.png/.webp, clip .mp4, nhạc .mp3/.m4a)."));
                    continue;
                }

                if (c.SizeBytes <= 0)
                {
                    result.Rejected.Add(Reject(c.SourcePath, name, "File rỗng (0 byte)."));
                    continue;
                }

                long maxSingle = MaxFileBytes(kind);
                if (c.SizeBytes > maxSingle)
                {
                    result.Rejected.Add(Reject(c.SourcePath, name,
                        "Dung lượng " + FormatSize(c.SizeBytes) + " vượt giới hạn " + FormatSize(maxSingle) + " cho " + KindLabel(kind) + "."));
                    continue;
                }

                int currentKindCount = kind == TvMediaKind.Image ? imageCount
                    : kind == TvMediaKind.Clip ? clipCount : musicCount;
                int maxCount = MaxFileCount(kind);
                if (currentKindCount >= maxCount)
                {
                    result.Rejected.Add(Reject(c.SourcePath, name,
                        "Đã đạt giới hạn tối đa " + maxCount + " file " + KindLabel(kind) + "."));
                    continue;
                }

                if (totalBytes + c.SizeBytes > MaxTotalBytes)
                {
                    result.Rejected.Add(Reject(c.SourcePath, name,
                        "Vượt tổng dung lượng thư viện tối đa 4 GB."));
                    continue;
                }

                if (remainingFree.HasValue && (remainingFree.Value - c.SizeBytes < MinFreeDiskBytes))
                {
                    result.Rejected.Add(Reject(c.SourcePath, name,
                        "Ổ đĩa không đủ dung lượng trống (cần còn ít nhất 1 GB sau khi chép)."));
                    continue;
                }

                string ext = (Path.GetExtension(name) ?? "").ToLowerInvariant();
                result.Accepted.Add(new TvMediaAccepted
                {
                    SourcePath = c.SourcePath,
                    FileName = name,
                    Kind = kind,
                    Extension = ext,
                    SizeBytes = c.SizeBytes
                });

                if (kind == TvMediaKind.Image) imageCount++;
                else if (kind == TvMediaKind.Clip) clipCount++;
                else if (kind == TvMediaKind.Music) musicCount++;
                totalBytes += c.SizeBytes;
                if (remainingFree.HasValue)
                    remainingFree = remainingFree.Value - c.SizeBytes;
            }

            return result;
        }

        public static string FormatSize(long bytes)
        {
            if (bytes < 0)
                bytes = 0;
            CultureInfo vi = AppCulture.Vi;
            if (bytes >= BytesPerGb)
                return ((double)bytes / BytesPerGb).ToString("0.##", vi) + " GB";
            if (bytes >= BytesPerMb)
                return ((double)bytes / BytesPerMb).ToString("0.#", vi) + " MB";
            if (bytes >= BytesPerKb)
                return ((double)bytes / BytesPerKb).ToString("0.#", vi) + " KB";
            return bytes.ToString(vi) + " B";
        }

        public static string FormatDuration(int? seconds)
        {
            if (!seconds.HasValue || seconds.Value < 0)
                return "";
            int total = seconds.Value;
            int h = total / 3600;
            int m = (total % 3600) / 60;
            int s = total % 60;
            if (h > 0)
                return string.Format(CultureInfo.InvariantCulture, "{0}:{1:00}:{2:00}", h, m, s);
            return string.Format(CultureInfo.InvariantCulture, "{0:00}:{1:00}", m, s);
        }

        private static TvMediaRejected Reject(string path, string name, string reason)
        {
            return new TvMediaRejected
            {
                SourcePath = path ?? "",
                FileName = name ?? "",
                Reason = reason ?? ""
            };
        }
    }
}
