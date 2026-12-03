using System;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using FastReport;
using Kazuko_FnB.Domain;
using Kazuko_FnB.UI.Controls;

namespace Kazuko_FnB.UI.Diagnostics
{
    public static partial class SelfTest
    {
        private const string SupplierPurchaseListPrefix = "380d3976";

        /// <summary>spec sua-hien-thi-0312: nhãn lọc, khổ in ngang, cột nút Sử dụng dịch vụ.</summary>
        private static void Display0312Tests(string db)
        {
            UserSession session = CreateReportB0AdminSession(db);
            SupplierReportDisplayCheck(db, session);
            ServiceActionColumnCheck(session);
        }

        private static void SupplierReportDisplayCheck(string db, UserSession session)
        {
            string rid = FindReportIdByPrefix(db, SupplierPurchaseListPrefix);
            using (var host = MakeOffscreenHost())
            {
                var view = new AutoReportView(session, rid, "Phiếu nhập theo nhà cung cấp") { Dock = DockStyle.Fill, SuppressErrorPopup = true };
                host.Controls.Add(view);
                host.Show();
                Application.DoEvents();
                bool raw = false, supplier = false;
                ScanFilterLabels(view, ref raw, ref supplier);
                Check("Hiển thị 0312: nhãn lọc lấy theo tiêu đề cột, không ra BẢNG.CỘT", supplier && !raw, "nhacungcap=" + supplier + ", tho=" + raw);

                view.SetDateRangeForTest(new DateTime(2000, 1, 1), new DateTime(2100, 1, 1));
                view.PreviewButtonForTest.PerformClick();
                Application.DoEvents();
                Report report = view.CurrentReportForTest;
                bool ok = false;
                string detail = view.LastErrorMessageForTest ?? "";
                if (report != null && report.PreparedPages != null && report.PreparedPages.Count > 0)
                {
                    ReportPage page = report.PreparedPages.GetPage(0);
                    ok = page.Landscape && Math.Abs(page.PaperWidth - 297f) < 0.5f && Math.Abs(page.PaperHeight - 210f) < 0.5f;
                    detail = page.PaperWidth + "x" + page.PaperHeight + ", ngang=" + page.Landscape;
                }
                Check("Hiển thị 0312: báo cáo nhiều cột in khổ ngang 297x210", ok, detail);
                host.Close();
            }
        }

        private static void ScanFilterLabels(Control root, ref bool raw, ref bool supplier)
        {
            var label = root as Label;
            if (label != null)
            {
                if (Regex.IsMatch(label.Text, @"^[A-Z0-9_]+\.[A-Z0-9_]+"))
                    raw = true;
                if (label.Text.StartsWith("Nhà cung cấp", StringComparison.Ordinal))
                    supplier = true;
            }
            foreach (Control child in root.Controls)
                ScanFilterLabels(child, ref raw, ref supplier);
        }

        private static void ServiceActionColumnCheck(UserSession session)
        {
            using (var host = MakeOffscreenHost())
            {
                // Tiêu chí ghi 1366x640 ở 96 DPI; máy để 125%/150% thì nhân theo tỉ lệ.
                float s = host.DeviceDpi / 96f;
                host.ClientSize = new System.Drawing.Size((int)(1366 * s), (int)(640 * s));
                var view = new ServiceOrderView(session) { Dock = DockStyle.Fill, SuppressPopup = true };
                host.Controls.Add(view);
                host.Show();
                Application.DoEvents();
                FlowLayoutPanel flow = view.ActionFlowForTest;
                int shown = 0, outside = 0;
                foreach (Control c in flow.Controls)
                {
                    if (!(c is FlatButton) || !c.Visible)
                        continue;
                    shown++;
                    if (!flow.ClientRectangle.Contains(c.Bounds))
                        outside++;
                }
                Check("Hiển thị 0312: cột nút Sử dụng dịch vụ 1366x640 thấy đủ nút, không cuộn ngang",
                    shown > 0 && outside == 0 && !flow.HorizontalScroll.Visible,
                    "nut=" + shown + ", tran=" + outside + ", cuonNgang=" + flow.HorizontalScroll.Visible);
                host.Close();
            }
        }
    }
}
