using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using FastReport;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.UI.Printing;

namespace Kazuko_FnB.UI.Diagnostics
{
    public static partial class SelfTest
    {
        // Mẫu "BAO CAO HANG TON KHO" có ô ảnh ptLogo (spec logo-bao-cao, 37/156 mẫu có ô này).
        private const string LogoTemplateId = "857a659f-0e4d-4e6a-84a9-a93af9c2ee4f";
        private const string LogoTemplateReportId = "4b5b6d54-12b8-48e0-9275-5e0e917b2b26";

        /// <summary>Spec docs/specs/logo-bao-cao.md: gắn SCONFIG "Logo" vào ptLogo; không có ảnh/ô/ảnh hỏng thì bỏ qua.</summary>
        private static void ReportLogoTests(string db)
        {
            UserSession savedSession = AppSession.Current;
            byte[] savedLogo = null;
            bool hasRow = false;
            try
            {
                var cfg = new ConfigRepository(db);
                savedLogo = cfg.LoadBlob(ReportLogo.ConfigKey);
                DbHelper.InTransaction(db, (conn, tx) =>
                    hasRow = Convert.ToInt32(DbHelper.Scalar(conn, tx, "SELECT COUNT(*) FROM SCONFIG WHERE NAME = @N", "@N", ReportLogo.ConfigKey)) > 0);
                AppSession.Current = CreateReportB0AdminSession(db);
                PrintTemplateRecord tpl = new PrintTemplateRepository(db).LoadReportTemplates(LogoTemplateReportId)
                    .Find(x => string.Equals(x.Id, LogoTemplateId, StringComparison.OrdinalIgnoreCase));

                byte[] png = MakeLogoTestPng(40, 20);
                SetLogoBlob(db, png);
                Size withLogo = PrepareLogoSize(tpl);

                SetLogoBlob(db, null);
                Size noLogo = PrepareLogoSize(tpl);

                SetLogoBlob(db, new byte[] { 1, 2, 3, 4 });
                Size broken = PrepareLogoSize(tpl);

                bool noPicOk;
                using (var empty = new Report())
                    noPicOk = !ReportLogo.Apply(empty, png);

                Check("Logo báo cáo §nghiệm thu 1-3: có Logo thì ptLogo mang ảnh; bỏ Logo, ảnh hỏng hay mẫu không có ptLogo thì bỏ qua, không lỗi",
                    hasRow && tpl != null && withLogo == new Size(40, 20) && noLogo.IsEmpty && broken.IsEmpty && noPicOk,
                    "row=" + hasRow + ", tpl=" + (tpl != null) + ", with=" + withLogo + ", none=" + noLogo + ", broken=" + broken + ", noPic=" + noPicOk);

                // Nghiệm thu 4: đổi logo, dựng lại không cần khởi động lại thì thấy ảnh mới.
                SetLogoBlob(db, MakeLogoTestPng(24, 24));
                Size changed = PrepareLogoSize(tpl);
                Check("Logo báo cáo §nghiệm thu 4: đổi Logo trong Cấu hình rồi dựng lại thấy ảnh mới ngay",
                    changed == new Size(24, 24), "changed=" + changed);
            }
            catch (Exception ex)
            {
                Check("Logo báo cáo (ngoại lệ)", false, SingleLine(ex.GetType().Name + ": " + ex.Message));
            }
            finally
            {
                try { if (hasRow) SetLogoBlob(db, savedLogo); } catch { }
                AppSession.Current = savedSession;
            }
        }

        /// <summary>Nạp mẫu như engine, gắn logo, trả kích thước ảnh trên ptLogo (Size.Empty nếu không có ảnh).</summary>
        private static Size PrepareLogoSize(PrintTemplateRecord tpl)
        {
            if (tpl == null)
                return Size.Empty;
            using (var report = new Report())
            {
                FastReportEngine.LoadTemplateIntoReport(report, tpl);
                ReportLogo.Apply(report);
                var pic = report.FindObject(ReportLogo.PictureName) as PictureObject;
                return pic != null && pic.Image != null ? pic.Image.Size : Size.Empty;
            }
        }

        private static void SetLogoBlob(string db, byte[] bytes)
        {
            DbHelper.InTransaction(db, (conn, tx) =>
                DbHelper.Exec(conn, tx, "UPDATE SCONFIG SET BLOBVALUE = @B WHERE NAME = @N",
                    "@B", (object)bytes ?? DBNull.Value, "@N", ReportLogo.ConfigKey));
        }

        private static byte[] MakeLogoTestPng(int w, int h)
        {
            using (var bmp = new Bitmap(w, h))
            using (var ms = new MemoryStream())
            {
                using (Graphics g = Graphics.FromImage(bmp))
                    g.Clear(Color.SteelBlue);
                bmp.Save(ms, ImageFormat.Png);
                return ms.ToArray();
            }
        }
    }
}
