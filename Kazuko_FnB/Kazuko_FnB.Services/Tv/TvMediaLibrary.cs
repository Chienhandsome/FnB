using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Services.Tv
{
    /// <summary>Tiến độ chép file vào thư mục tv-media\ (chạy trên luồng nền).</summary>
    public sealed class TvImportProgress
    {
        public int CurrentIndex { get; set; }
        public int TotalCount { get; set; }
        public string CurrentFileName { get; set; }
        public long BytesCopied { get; set; }
        public long TotalBytes { get; set; }

        public int Percent
        {
            get
            {
                if (TotalBytes <= 0)
                    return TotalCount > 0 ? (int)Math.Min(100, (CurrentIndex * 100L) / TotalCount) : 0;
                return (int)Math.Max(0, Math.Min(100, (BytesCopied * 100L) / TotalBytes));
            }
        }
    }

    /// <summary>Kết quả chép một đợt file media.</summary>
    public sealed class TvImportResult
    {
        public List<TvMedia> Added { get; private set; }
        public List<TvMediaRejected> Rejected { get; private set; }
        public bool Cancelled { get; set; }

        public TvImportResult()
        {
            Added = new List<TvMedia>();
            Rejected = new List<TvMediaRejected>();
        }
    }

    /// <summary>
    /// Quản lý thư mục tv-media\ cạnh DATA.FDB: chép file thành &lt;guid&gt;.&lt;đuôi&gt; (giữ file gốc),
    /// hỗ trợ báo tiến độ và hủy, kiểm tra thiếu file, xóa file và đọc thời lượng mp4/m4a.
    /// </summary>
    public sealed class TvMediaLibrary
    {
        public const string DefaultFolderName = "tv-media";
        private const int CopyBufferSize = 256 * 1024;

        private readonly string _folderPath;

        public TvMediaLibrary(string databasePath = null)
        {
            _folderPath = ResolveFolderPath(databasePath);
        }

        private TvMediaLibrary(string explicitFolder, bool isExplicit)
        {
            _folderPath = isExplicit ? explicitFolder : ResolveFolderPath(explicitFolder);
        }

        public static TvMediaLibrary FromFolderPath(string folderPath)
        {
            return new TvMediaLibrary(folderPath, true);
        }

        public string FolderPath
        {
            get { return _folderPath; }
        }

        public static string ResolveFolderPath(string databasePath)
        {
            if (!string.IsNullOrWhiteSpace(databasePath))
            {
                try
                {
                    string dir = Path.GetDirectoryName(databasePath.Trim());
                    if (!string.IsNullOrEmpty(dir))
                        return Path.Combine(dir, DefaultFolderName);
                }
                catch
                {
                }
            }
            return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, DefaultFolderName);
        }

        public string EnsureFolderExists()
        {
            if (!Directory.Exists(_folderPath))
                Directory.CreateDirectory(_folderPath);
            return _folderPath;
        }

        public string GetMediaFilePath(TvMedia media)
        {
            return media == null ? "" : GetMediaFilePath(media.FileName);
        }

        public string GetMediaFilePath(string fileName)
        {
            string safe = (fileName ?? "").Trim();
            if (safe.Length == 0)
                return "";
            // Chỉ lấy tên file đơn, ngăn đường dẫn thoát thư mục tv-media.
            string leaf = Path.GetFileName(safe);
            if (string.IsNullOrEmpty(leaf))
                return "";
            return Path.Combine(_folderPath, leaf);
        }

        public bool FileExists(TvMedia media)
        {
            string path = GetMediaFilePath(media);
            return path.Length > 0 && File.Exists(path);
        }

        public long? GetAvailableFreeSpace()
        {
            try
            {
                string root = Path.GetPathRoot(_folderPath);
                if (string.IsNullOrWhiteSpace(root))
                    return null;
                var drive = new DriveInfo(root);
                if (!drive.IsReady)
                    return null;
                return drive.AvailableFreeSpace;
            }
            catch
            {
                return null;
            }
        }

        /// <summary>
        /// Kiểm duyệt và chép các file được chọn vào tv-media\ (chạy được trên luồng nền, có tiến độ và hủy).
        /// Không sửa file gốc; file đang chép dở nếu hủy/lỗi sẽ được xóa sạch.
        /// </summary>
        public TvImportResult ImportFiles(
            IList<string> sourcePaths,
            IList<TvMedia> existingMedia,
            Action<TvImportProgress> onProgress,
            CancellationToken cancellationToken)
        {
            var result = new TvImportResult();
            if (sourcePaths == null || sourcePaths.Count == 0)
                return result;

            var candidates = new List<TvMediaCandidate>(sourcePaths.Count);
            for (int i = 0; i < sourcePaths.Count; i++)
            {
                string src = sourcePaths[i];
                if (string.IsNullOrWhiteSpace(src))
                    continue;
                bool exists = false;
                long size = 0;
                string fileName = "";
                try
                {
                    fileName = Path.GetFileName(src);
                    if (File.Exists(src))
                    {
                        exists = true;
                        size = new FileInfo(src).Length;
                    }
                }
                catch
                {
                    exists = false;
                }
                candidates.Add(new TvMediaCandidate
                {
                    SourcePath = src,
                    FileName = fileName,
                    SizeBytes = size,
                    Exists = exists
                });
            }

            TvMediaValidationResult validation = TvMediaRules.ValidateBatch(candidates, existingMedia, GetAvailableFreeSpace());
            result.Rejected.AddRange(validation.Rejected);
            if (validation.Accepted.Count == 0)
                return result;

            EnsureFolderExists();

            long totalBytes = 0;
            for (int i = 0; i < validation.Accepted.Count; i++)
                totalBytes += validation.Accepted[i].SizeBytes;

            long copiedBeforeCurrent = 0;
            var buffer = new byte[CopyBufferSize];

            for (int i = 0; i < validation.Accepted.Count; i++)
            {
                if (cancellationToken.IsCancellationRequested)
                {
                    result.Cancelled = true;
                    break;
                }

                TvMediaAccepted item = validation.Accepted[i];
                string id = Guid.NewGuid().ToString("N");
                string storedFileName = id + item.Extension;
                string destPath = Path.Combine(_folderPath, storedFileName);

                ReportProgress(onProgress, i + 1, validation.Accepted.Count, item.FileName, copiedBeforeCurrent, totalBytes);

                long fileCopied = 0;
                bool copyOk = false;
                bool cancelledThisFile = false;
                string copyError = null;

                try
                {
                    using (var srcStream = new FileStream(item.SourcePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                    using (var dstStream = new FileStream(destPath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                    {
                        int read;
                        while ((read = srcStream.Read(buffer, 0, buffer.Length)) > 0)
                        {
                            if (cancellationToken.IsCancellationRequested)
                            {
                                cancelledThisFile = true;
                                break;
                            }
                            dstStream.Write(buffer, 0, read);
                            fileCopied += read;
                            ReportProgress(onProgress, i + 1, validation.Accepted.Count, item.FileName,
                                copiedBeforeCurrent + fileCopied, totalBytes);
                        }
                    }
                    copyOk = !cancelledThisFile;
                }
                catch (Exception ex)
                {
                    copyError = "Không chép được file: " + UserError.Text(ex);
                }

                if (!copyOk)
                {
                    TryDeleteFile(destPath);
                    if (cancelledThisFile)
                    {
                        result.Cancelled = true;
                        break;
                    }
                    result.Rejected.Add(new TvMediaRejected
                    {
                        SourcePath = item.SourcePath,
                        FileName = item.FileName,
                        Reason = copyError ?? "Không chép được file."
                    });
                    continue;
                }

                copiedBeforeCurrent += item.SizeBytes;

                int? duration = TvMediaRules.SupportsMp4Duration(item.Extension)
                    ? TvMp4DurationReader.TryReadDurationSeconds(destPath)
                    : null;

                result.Added.Add(new TvMedia
                {
                    Id = id,
                    DisplayName = item.FileName,
                    Kind = item.Kind,
                    FileName = storedFileName,
                    SizeBytes = fileCopied > 0 ? fileCopied : item.SizeBytes,
                    DurationSeconds = duration,
                    AddedAt = DateTime.Now
                });
            }

            if (!result.Cancelled)
                ReportProgress(onProgress, validation.Accepted.Count, validation.Accepted.Count, "", totalBytes, totalBytes);

            return result;
        }

        public bool DeleteMediaFile(TvMedia media)
        {
            string path = GetMediaFilePath(media);
            if (path.Length == 0)
                return false;
            return TryDeleteFile(path);
        }

        private static bool TryDeleteFile(string path)
        {
            try
            {
                if (File.Exists(path))
                {
                    File.Delete(path);
                    return true;
                }
            }
            catch
            {
            }
            return false;
        }

        private static void ReportProgress(
            Action<TvImportProgress> onProgress,
            int index,
            int totalCount,
            string fileName,
            long copied,
            long totalBytes)
        {
            if (onProgress == null)
                return;
            onProgress(new TvImportProgress
            {
                CurrentIndex = index,
                TotalCount = totalCount,
                CurrentFileName = fileName ?? "",
                BytesCopied = copied,
                TotalBytes = totalBytes
            });
        }
    }
}
