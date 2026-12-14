using System;
using System.Collections.Generic;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Windows.Forms;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Controls;

namespace Kazuko_FnB.UI.Diagnostics
{
    public static partial class SelfTest
    {
        private static readonly string[] RestrictedFunctions = { "Thu chi", "Xem giá nhập", "Phiếu chi" };

        private static void DetailTabsGoldenTests(string db)
        {
            var adminRepo = new DetailRepository(db);
            var restrictedRepo = new DetailRepository(db, MakeRestrictedDetailAccess());

            // 12 ca admin chuẩn từ golden-hash.txt (spec hieu-nang-tab-duoi).
            CheckDetailGolden("Tab dưới (admin): DKHACHHANG", adminRepo, "DKHACHHANG", -1, 8,
                "da29a1a31c8e2777cba10b9ee8e1ca49edf7127c",
                new[] { "Báo giá", "Đặt hàng", "Hóa đơn nhà hàng", "Tăng giảm điểm", "Phiếu thu", "Phiếu chi", "Phiếu thu công nợ", "Voucher" });

            CheckDetailGolden("Tab dưới (admin): DNHACUNGCAP", adminRepo, "DNHACUNGCAP", -1, 8,
                "b4bdf4b8e6688f18582202f4ca24d0d89322bb16",
                new[] { "Hóa đơn nhà hàng", "Phiếu nhập kho", "Phiếu xuất kho", "Phiếu chuyển kho", "Phiếu kiểm kê", "Phiếu thu", "Phiếu chi", "Phiếu thu công nợ" });

            CheckDetailGolden("Tab dưới (admin): DMATHANG", adminRepo, "DMATHANG", -1, 1,
                "5a95d2c72419a997518ff7f5061ea69c6046a1eb",
                new[] { "Khu vực" });

            CheckDetailGolden("Tab dưới (admin): DBAN", adminRepo, "DBAN", -1, 13,
                "bd8af4e670ad53a302fb9f1b2402fae9e7b0ce96",
                new[] { "Bảng giá theo bàn", "Đặt hàng", "Hóa đơn nhà hàng", "Phiếu nhập kho", "Phiếu xuất kho", "Phiếu chuyển kho", "Phiếu kiểm kê", "Hóa đơn nhà hàng", "Phiếu nhập kho", "Phiếu xuất kho", "Phiếu chuyển kho", "Phiếu kiểm kê", "Sửa chữa" });

            CheckDetailGolden("Tab dưới (admin): DVOUCHER", adminRepo, "DVOUCHER", -1, 1,
                "3e3036dd8d574a8e7aa5b48c4c4089813fdf0ea6",
                new[] { "Hóa đơn nhà hàng" });

            CheckDetailGolden("Tab dưới (admin): DTHETRATRUOC", adminRepo, "DTHETRATRUOC", -1, 9,
                "317b4f3f3ee589c421ed69f453c9b6787ae2f6b8",
                new[] { "Hóa đơn nhà hàng", "Phiếu nhập kho", "Phiếu xuất kho", "Phiếu chuyển kho", "Phiếu kiểm kê", "Khách hàng", "Phiếu thu", "Phiếu chi", "Phiếu thu công nợ" });

            CheckDetailGolden("Tab dưới (admin): TDATHANG", adminRepo, "TDATHANG", -1, 4,
                "6e94a93bddc6f4b3112f8fc0c2479d818f7b70c1",
                new[] { "Đặt hàng chi tiết", "Hóa đơn nhà hàng", "Phiếu thu", "Phiếu thu công nợ" });

            CheckDetailGolden("Tab dưới (admin): TTHUCHI loai=1", adminRepo, "TTHUCHI", 1, 1,
                "27e88551f9d15a12dcda48b30951c742d77df808",
                new[] { "Chi tiết thanh toán" });

            CheckDetailGolden("Tab dưới (admin): TDONHANG loai=1", adminRepo, "TDONHANG", 1, 9,
                "5b390562e2a5b73ded417aad1816d4edd92b2d77",
                new[] { "Phiếu thu", "Phiếu chi", "Phiếu thu công nợ", "Nhập kho chi tiết", "Đơn hàng chi tiết giờ", "In chế biến", "Phiếu thu", "Phiếu chi", "Phiếu thu công nợ" });

            CheckDetailGolden("Tab dưới (admin): TDONHANG loai=2", adminRepo, "TDONHANG", 2, 9,
                "bac79412c344fe540b1b42b1c6518e15b003c809",
                new[] { "Phiếu thu", "Phiếu chi", "Phiếu thu công nợ", "Xuất kho chi tiết", "Đơn hàng chi tiết giờ", "In chế biến", "Phiếu thu", "Phiếu chi", "Phiếu thu công nợ" });

            CheckDetailGolden("Tab dưới (admin): TDONHANG loai=3", adminRepo, "TDONHANG", 3, 9,
                "40caaae4ad0e2ba2bdcd3946750cf5fa44df8b9c",
                new[] { "Phiếu thu", "Phiếu chi", "Phiếu thu công nợ", "Chuyển kho chi tiết", "Đơn hàng chi tiết giờ", "In chế biến", "Phiếu thu", "Phiếu chi", "Phiếu thu công nợ" });

            CheckDetailGolden("Tab dưới (admin): TDONHANG loai=4", adminRepo, "TDONHANG", 4, 9,
                "a068f2f42f979f508ceb40463c5c0fbf522c053e",
                new[] { "Phiếu thu", "Phiếu chi", "Phiếu thu công nợ", "Kiểm kê chi tiết", "Đơn hàng chi tiết giờ", "In chế biến", "Phiếu thu", "Phiếu chi", "Phiếu thu công nợ" });

            // 2 ca không phải admin: chặn "Thu chi", "Xem giá nhập", "Phiếu chi".
            CheckDetailGolden("Tab dưới (không admin): DNHACUNGCAP", restrictedRepo, "DNHACUNGCAP", -1, 5,
                "a059b9992a2f54f807677786441d11568a69835c",
                new[] { "Hóa đơn nhà hàng", "Phiếu nhập kho", "Phiếu xuất kho", "Phiếu chuyển kho", "Phiếu kiểm kê" });

            CheckDetailGolden("Tab dưới (không admin): TDONHANG loai=1", restrictedRepo, "TDONHANG", 1, 3,
                "b88974d8edfc082a79a7c8ef425587f21c950efa",
                new[] { "Nhập kho chi tiết", "Đơn hàng chi tiết giờ", "In chế biến" });

            // Ca riêng: chặn "Xem giá nhập" thì tab "Phiếu nhập kho" của DNHACUNGCAP (TDONHANG, Loai=1) không có cột Kind=Money.
            List<DetailTab> nccAdmin = adminRepo.LoadTabs("DNHACUNGCAP", -1);
            List<DetailTab> nccNoBuy = restrictedRepo.LoadTabs("DNHACUNGCAP", -1);
            DetailTab importAdmin = nccAdmin.Find(t => t.Title == "Phiếu nhập kho" && t.TableName == "TDONHANG" && t.Loai == 1);
            DetailTab importNoBuy = nccNoBuy.Find(t => t.Title == "Phiếu nhập kho" && t.TableName == "TDONHANG" && t.Loai == 1);
            int adminMoneyCols = CountMoneyColumns(importAdmin);
            int noBuyMoneyCols = CountMoneyColumns(importNoBuy);
            Check("Tab dưới (quyền Xem giá nhập): DNHACUNGCAP tab Phiếu nhập kho bỏ hết cột tiền khi thiếu quyền",
                importAdmin != null && adminMoneyCols > 0
                && importNoBuy != null && importNoBuy.Columns.Count > 0 && noBuyMoneyCols == 0,
                "adminMoney=" + adminMoneyCols + ", restrictedMoney=" + noBuyMoneyCols
                + ", restrictedCols=" + (importNoBuy == null ? 0 : importNoBuy.Columns.Count));

            // Ca không nhớ đệm giữa người dùng: gọi lại admin sau restricted vẫn ra đúng SHA1 admin.
            List<DetailTab> nccAdminAgain = new DetailRepository(db).LoadTabs("DNHACUNGCAP", -1);
            string adminAgainSha1 = ComputeDetailTabsSha1(nccAdminAgain);
            Check("Tab dưới (không nhớ đệm giữa người dùng): gọi lại admin sau tài khoản bị chặn vẫn khớp chuẩn",
                nccAdminAgain.Count == 8 && adminAgainSha1 == "b4bdf4b8e6688f18582202f4ca24d0d89322bb16",
                "tabs=" + nccAdminAgain.Count + ", sha1=" + adminAgainSha1);

            // Ca UI dựng lưới trễ trên DetailTabsHost + đổi màu trực tiếp.
            DetailTabsHostLazyUiTest(db, adminRepo);
        }

        private static DetailAccess MakeRestrictedDetailAccess()
        {
            return new DetailAccess
            {
                IsAdmin = false,
                UserId = "khong-co",
                StoreIds = new List<string>(),
                CanView = name =>
                {
                    foreach (string blocked in RestrictedFunctions)
                        if (string.Equals(name, blocked, StringComparison.Ordinal))
                            return false;
                    return true;
                }
            };
        }

        private static void CheckDetailGolden(string checkName, DetailRepository repo, string masterTable,
            int managerLoai, int expectedCount, string expectedSha1, string[] expectedTitles)
        {
            List<DetailTab> tabs = repo.LoadTabs(masterTable, managerLoai);
            string actualSha1 = ComputeDetailTabsSha1(tabs);
            bool countOk = tabs.Count == expectedCount;
            bool titlesOk = countOk && expectedTitles != null && tabs.Count == expectedTitles.Length;
            for (int i = 0; titlesOk && i < expectedTitles.Length; i++)
                if (tabs[i].Title != expectedTitles[i])
                    titlesOk = false;
            bool hashOk = string.Equals(actualSha1, expectedSha1, StringComparison.Ordinal);

            string detail = "tabs=" + tabs.Count + ", sha1=" + actualSha1;
            if (!titlesOk)
                detail += ", titles=" + SingleLine(TabTitles(tabs));
            Check(checkName, countOk && titlesOk && hashOk, detail);
        }

        private static int CountMoneyColumns(DetailTab tab)
        {
            if (tab == null || tab.Columns == null)
                return -1;
            int count = 0;
            foreach (DetailColumn c in tab.Columns)
                if (c.Kind == DetailKind.Money)
                    count++;
            return count;
        }

        private static string ComputeDetailTabsSha1(List<DetailTab> tabs)
        {
            var lines = new List<string>(tabs.Count);
            foreach (DetailTab t in tabs)
                lines.Add(FormatDetailTabLine(t));
            string joined = string.Join("\n", lines.ToArray());
            using (var sha1 = SHA1.Create())
            {
                byte[] hash = sha1.ComputeHash(Encoding.UTF8.GetBytes(joined));
                var sb = new StringBuilder(hash.Length * 2);
                foreach (byte b in hash)
                    sb.Append(b.ToString("x2", CultureInfo.InvariantCulture));
                return sb.ToString();
            }
        }

        private static string FormatDetailTabLine(DetailTab t)
        {
            var sb = new StringBuilder();
            sb.Append(t.Title ?? "").Append(" | ");
            sb.Append(t.TableName ?? "").Append(" | key=");
            sb.Append(t.KeyColumn ?? "").Append('+');
            if (t.ExtraKeyColumns != null && t.ExtraKeyColumns.Count > 0)
                sb.Append(string.Join("+", t.ExtraKeyColumns.ToArray()));
            sb.Append(" | loai=").Append(t.Loai.ToString(CultureInfo.InvariantCulture));
            sb.Append(" | link=").Append(t.LinkTable ?? "");
            sb.Append(" | cot: ");
            if (t.Columns != null)
            {
                for (int i = 0; i < t.Columns.Count; i++)
                {
                    if (i > 0)
                        sb.Append("; ");
                    DetailColumn c = t.Columns[i];
                    sb.Append(c.Header ?? "").Append('{');
                    sb.Append(c.Field ?? "").Append('<');
                    sb.Append(c.SourceColumn ?? "").Append('>');
                    sb.Append(c.RefTable ?? "").Append('.');
                    sb.Append(c.RefField ?? "").Append(':');
                    sb.Append(c.Kind.ToString()).Append('}');
                }
            }
            return sb.ToString();
        }

        private static void DetailTabsHostLazyUiTest(string db, DetailRepository adminRepo)
        {
            List<DetailTab> expectedTabs = adminRepo.LoadTabs("DKHACHHANG", -1);
            var themes = new List<ThemeTokens>(BuiltInThemes.All());
            ThemeTokens saved = ThemeManager.Current;
            ThemeTokens tA = themes[0];
            ThemeTokens tB = themes.Count > 1 ? themes[1] : themes[0];

            try
            {
                ThemeManager.Apply(tA);
                using (var host = MakeOffscreenHost())
                {
                    var tabs = new ThemedTabControl { Dock = DockStyle.Fill };
                    tabs.TabPages.Add(new TabPage("Thông tin"));
                    host.Controls.Add(tabs);
                    var detailHost = new DetailTabsHost(tabs, db, "DKHACHHANG", host);
                    detailHost.Attach();
                    detailHost.ApplyTheme(tA);
                    detailHost.ShowMaster("khong-co-dong-nay");
                    host.Show();
                    Application.DoEvents();
                    try
                    {
                        bool pageCountOk = tabs.TabPages.Count == expectedTabs.Count + 1;
                        bool allLazyInitially = pageCountOk;
                        for (int i = 1; i < tabs.TabPages.Count; i++)
                            if (tabs.TabPages[i].Controls.Count != 0)
                                allLazyInitially = false;

                        // Bấm sang tab 1 (sự kiện SelectedIndexChanged thật): dựng lưới và đúng cột.
                        tabs.SelectedIndex = 1;
                        Application.DoEvents();
                        DataGridView g1 = FindGridInTab(tabs.TabPages[1]);
                        bool cols1Ok = g1 != null && expectedTabs.Count > 0 && g1.Columns.Count == expectedTabs[0].Columns.Count;
                        for (int c = 0; cols1Ok && c < g1.Columns.Count; c++)
                            if (g1.Columns[c].HeaderText != expectedTabs[0].Columns[c].Header)
                                cols1Ok = false;
                        bool theme1Ok = g1 != null && g1.BackgroundColor == tA.Surface
                            && g1.DefaultCellStyle.SelectionBackColor == ThemeApplier.GridSelectionBack(tA);
                        bool tab2StillLazy = tabs.TabPages.Count > 2 && tabs.TabPages[2].Controls.Count == 0;

                        // Đổi bảng màu rồi mới bấm sang tab 2: cả tab đã mở và tab mới mở đều đúng màu mới.
                        ThemeManager.Apply(tB);
                        detailHost.ApplyTheme(tB);
                        bool g1ReThemed = g1 != null && g1.BackgroundColor == tB.Surface
                            && g1.DefaultCellStyle.SelectionBackColor == ThemeApplier.GridSelectionBack(tB);
                        tabs.SelectedIndex = 2;
                        Application.DoEvents();
                        DataGridView g2 = tabs.TabPages.Count > 2 ? FindGridInTab(tabs.TabPages[2]) : null;
                        bool g2BuiltWithThemeB = g2 != null && expectedTabs.Count > 1
                            && g2.Columns.Count == expectedTabs[1].Columns.Count
                            && g2.BackgroundColor == tB.Surface
                            && g2.DefaultCellStyle.SelectionBackColor == ThemeApplier.GridSelectionBack(tB);

                        Check("Tab dưới (DetailTabsHost dựng lưới trễ): chỉ dựng lưới khi bấm tab, đúng cột và đúng bảng màu",
                            pageCountOk && allLazyInitially && cols1Ok && theme1Ok && tab2StillLazy && g1ReThemed && g2BuiltWithThemeB,
                            "pages=" + tabs.TabPages.Count + ", lazy0=" + allLazyInitially + ", cols1=" + cols1Ok
                            + ", tA=" + theme1Ok + ", lazy2=" + tab2StillLazy + ", tB1=" + g1ReThemed + ", tB2=" + g2BuiltWithThemeB);
                    }
                    finally
                    {
                        host.Close();
                    }
                }
            }
            finally
            {
                ThemeManager.Apply(saved);
            }
        }

        private static DataGridView FindGridInTab(TabPage page)
        {
            if (page == null)
                return null;
            foreach (Control c in page.Controls)
            {
                var g = c as DataGridView;
                if (g != null)
                    return g;
            }
            return null;
        }
    }
}
