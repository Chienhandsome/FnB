using System;
using System.IO;
using Kazuko_FnB.Data;

namespace Kazuko_FnB.Services
{
    /// <summary>
    /// Sao lưu/phục hồi file HĐĐT đi kèm (docs/specs/hoa-don-dien-tu/nghiep-vu.md §8):
    /// <c>X.gbk</c> kèm <c>X_HDDT.gbk</c>; phục hồi ra <c>&lt;đích&gt;_HDDT.FDB</c>.
    /// Lỗi ở file kèm không làm hỏng kết quả sao lưu/phục hồi CSDL chính: trả lời nhắn để nối vào thông báo.
    /// </summary>
    public static class EInvoiceBackupCompanion
    {
        /// <summary>Sao lưu file HĐĐT nếu CSDL nguồn có. Trả lời nhắn thêm (null nếu không có gì để báo).</summary>
        public static string Backup(DatabaseBackupRepository repo, string sourceDatabasePath, string mainBackupPath)
        {
            try
            {
                string src = EInvoiceStore.PathFor(sourceDatabasePath);
                if (!File.Exists(src))
                    return null;
                string target = EInvoiceStore.BackupPathFor(mainBackupPath);
                repo.Backup(src, target);
                return "Đã sao lưu kèm file hóa đơn điện tử: " + target;
            }
            catch (Exception ex)
            {
                return DatabaseMaintenanceService.ShortErrorMessage("Không sao lưu được file hóa đơn điện tử", ex);
            }
        }

        /// <summary>Phục hồi file HĐĐT nếu bản sao lưu có file kèm. Trả lời nhắn thêm (null nếu không có).</summary>
        public static string Restore(DatabaseBackupRepository repo, string mainBackupPath, string targetDatabasePath)
        {
            try
            {
                string src = EInvoiceStore.BackupPathFor(mainBackupPath);
                if (!File.Exists(src))
                    return null;
                string target = EInvoiceStore.PathFor(targetDatabasePath);
                repo.Restore(src, target, File.Exists(target));
                return "Đã khôi phục kèm file hóa đơn điện tử: " + target;
            }
            catch (Exception ex)
            {
                return DatabaseMaintenanceService.ShortErrorMessage("Không khôi phục được file hóa đơn điện tử", ex);
            }
        }

        /// <summary>Xóa file kèm của một bản sao lưu đã bị dọn.</summary>
        public static void DeleteFor(string mainBackupPath)
        {
            try
            {
                string p = EInvoiceStore.BackupPathFor(mainBackupPath);
                if (File.Exists(p))
                    File.Delete(p);
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }
}
