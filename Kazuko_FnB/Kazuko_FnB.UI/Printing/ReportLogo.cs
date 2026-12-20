using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using FastReport;
using Kazuko_FnB.Data;
using Kazuko_FnB.Services;

namespace Kazuko_FnB.UI.Printing
{
    /// <summary>
    /// Gắn logo công ty (SCONFIG "Logo") vào ô ảnh "ptLogo" của mẫu trước khi dựng, như engine gốc
    /// (No1Lib.Sys ReportProcessor): không có ảnh, không có ô, không phải ô ảnh hay ảnh hỏng thì bỏ qua, vẫn in.
    /// Spec: docs/specs/logo-bao-cao.md.
    /// </summary>
    internal static class ReportLogo
    {
        internal const string ConfigKey = "Logo";
        internal const string PictureName = "ptLogo";

        /// <summary>Đọc logo từ DB của phiên hiện tại (mỗi lần dựng, để đổi logo có hiệu lực ngay) rồi gắn vào mẫu.</summary>
        public static void Apply(Report report)
        {
            if (report == null || report.FindObject(PictureName) == null)
                return;
            byte[] bytes;
            if (TryLoad(out bytes))
                Apply(report, bytes);
        }

        /// <summary>Đọc ảnh logo đang cấu hình (null nếu chưa đặt). Trả false khi đọc CSDL lỗi.</summary>
        internal static bool TryLoad(out byte[] bytes)
        {
            bytes = null;
            string db = AppSession.DatabasePath;
            if (string.IsNullOrEmpty(db))
                return true;
            try
            {
                bytes = new ConfigRepository(db).LoadBlob(ConfigKey);
                return true;
            }
            catch (Exception ex)
            {
                Trace.TraceWarning("ReportLogo: đọc SCONFIG Logo lỗi: " + ex.Message);
                return false;
            }
        }

        /// <summary>Gắn ảnh <paramref name="bytes"/> vào "ptLogo". Trả true khi đã gắn.</summary>
        public static bool Apply(Report report, byte[] bytes)
        {
            if (report == null || bytes == null || bytes.Length == 0)
                return false;
            PictureObject pic = report.FindObject(PictureName) as PictureObject;
            if (pic == null)
                return false;
            try
            {
                using (var ms = new MemoryStream(bytes))
                using (Image img = Image.FromStream(ms))
                {
                    pic.Image = new Bitmap(img); // chép ra Bitmap riêng: ảnh GDI+ không được giữ luồng đã đóng
                }
                return true;
            }
            catch (Exception ex)
            {
                Trace.TraceWarning("ReportLogo: ảnh Logo không đọc được: " + ex.Message);
                return false;
            }
        }
    }
}
