using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using Kazuko_FnB.Services;

namespace Kazuko_FnB.UI.Diagnostics
{
    /// <summary>
    /// Selftest bổ sung cho nhánh phục hồi ghi đè đích đã có (khôi phục ra tệp tạm rồi thay đích an toàn, không dùng FbRestoreFlags.Replace).
    /// </summary>
    public static partial class SelfTest
    {
        private static void HeThongRestoreOverwriteTests(string db, string tempDir)
        {
            var svc = new DatabaseMaintenanceService();
            var dbSvc = new DatabaseService();

            string targetDir = Path.Combine(tempDir, "overwrite_tests");
            Directory.CreateDirectory(targetDir);

            string validGbk = Path.Combine(tempDir, "overwrite_valid_src.gbk");
            DatabaseOperationResult bakRes = svc.Backup(db, validGbk);

            // (a) Ghi đè đích đã có bằng bản sao lưu hợp lệ -> mở được, COUNT(*) khớp nguồn, không còn tệp .tmp.
            string validTarget = Path.Combine(targetDir, "existing_overwrite_ok.fdb");
            File.Copy(dbSvc.TemplatePath, validTarget, true);
            File.SetAttributes(validTarget, FileAttributes.Normal);

            DatabaseOperationResult ovOkRes = bakRes.Success
                ? svc.Restore(validGbk, validTarget, db, true)
                : DatabaseOperationResult.Fail("Sao lưu nguồn thất bại: " + bakRes.Message);

            bool ovOpenOk = ovOkRes.Success && File.Exists(validTarget) && dbSvc.TestConnection(validTarget) == null;
            bool ovCountsOk = ovOpenOk;
            var countParts = new List<string>();
            if (ovOpenOk)
            {
                string[] verifyTables = { "SUSER", "DMATHANG", "SCONFIG" };
                foreach (string tbl in verifyTables)
                {
                    int srcCnt = BookingCount(db, "SELECT COUNT(*) FROM " + tbl);
                    int dstCnt = BookingCount(validTarget, "SELECT COUNT(*) FROM " + tbl);
                    countParts.Add(tbl + "=" + dstCnt + "/" + srcCnt);
                    if (srcCnt != dstCnt)
                        ovCountsOk = false;
                }
            }
            string[] tmpAfterOk = Directory.GetFiles(targetDir, "*.tmp");
            bool noTmpAfterOk = tmpAfterOk.Length == 0;

            Check("Hệ thống menu §5: Phục hồi ghi đè đích đã có bằng tệp .gbk hợp lệ mở được, khớp COUNT(*) SUSER/DMATHANG/SCONFIG và không còn tệp .tmp",
                ovOkRes.Success && HeThongIsSuccessMessage(ovOkRes.Message, DatabaseMaintenanceService.RestoreSuccessMessage) && ovCountsOk && noTmpAfterOk,
                SingleLine("ok=" + ovOkRes.Success + ", msg=" + ovOkRes.Message + ", tmp=" + tmpAfterOk.Length + ", " + string.Join(", ", countParts.ToArray())));

            // (b) Ghi đè đích đã có bằng tệp KHÔNG phải .gbk -> báo lỗi, tệp đích cũ giữ nguyên (dung lượng, SHA-256, ngày sửa), không còn tệp .tmp.
            string keepTarget = Path.Combine(targetDir, "existing_overwrite_keep.fdb");
            File.Copy(dbSvc.TemplatePath, keepTarget, true);
            File.SetAttributes(keepTarget, FileAttributes.Normal);
            File.SetLastWriteTimeUtc(keepTarget, DateTime.UtcNow.AddSeconds(-45));
            long origLen = new FileInfo(keepTarget).Length;
            DateTime origTime = File.GetLastWriteTimeUtc(keepTarget);
            string origHash = HeThongSha256Hex(keepTarget);

            string fakeGbk = Path.Combine(tempDir, "overwrite_not_a_gbk.gbk");
            File.WriteAllText(fakeGbk, "KHONG PHAI FILE SAO LUU FIREBIRD");

            DatabaseOperationResult ovBadRes = svc.Restore(fakeGbk, keepTarget, db, true);
            bool stillExists = File.Exists(keepTarget);
            long afterLen = stillExists ? new FileInfo(keepTarget).Length : -1;
            DateTime afterTime = stillExists ? File.GetLastWriteTimeUtc(keepTarget) : DateTime.MinValue;
            string afterHash = stillExists ? HeThongSha256Hex(keepTarget) : "";
            string[] tmpAfterFail = Directory.GetFiles(targetDir, "*.tmp");
            bool noTmpAfterFail = tmpAfterFail.Length == 0;

            bool preserved = stillExists && afterLen == origLen && afterTime == origTime
                && string.Equals(afterHash, origHash, StringComparison.Ordinal);

            Check("Hệ thống menu §5: Phục hồi ghi đè đích đã có bằng tệp không phải .gbk báo lỗi, giữ nguyên tệp cũ (dung lượng/băm/ngày sửa) và không còn tệp .tmp",
                !ovBadRes.Success && !string.IsNullOrWhiteSpace(ovBadRes.Message)
                && !HeThongIsSuccessMessage(ovBadRes.Message, DatabaseMaintenanceService.RestoreSuccessMessage)
                && ovBadRes.Message.IndexOf('\n') < 0 && preserved && noTmpAfterFail,
                SingleLine("fail=" + !ovBadRes.Success + ", msg=" + ovBadRes.Message
                    + ", lenSame=" + (afterLen == origLen) + ", timeSame=" + (afterTime == origTime)
                    + ", hashSame=" + string.Equals(afterHash, origHash, StringComparison.Ordinal)
                    + ", tmp=" + tmpAfterFail.Length));
        }

        private static string HeThongSha256Hex(string filePath)
        {
            using (FileStream fs = File.OpenRead(filePath))
            using (SHA256 sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(fs);
                return BitConverter.ToString(hash).Replace("-", "");
            }
        }

        /// <summary>Thông báo sao lưu/phục hồi thành công: đúng câu chuẩn, có thể kèm dòng file đi kèm (_TRAM, _HDDT, _APPFOOD).</summary>
        private static bool HeThongIsSuccessMessage(string message, string expected)
        {
            return message != null && (message == expected || message.StartsWith(expected + Environment.NewLine, StringComparison.Ordinal));
        }
    }
}
