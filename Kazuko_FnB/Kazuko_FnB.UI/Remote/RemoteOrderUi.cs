using System;
using System.Drawing;
using System.Globalization;
using System.Text;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Controls;

namespace Kazuko_FnB.UI
{
    /// <summary>
    /// Hằng số, quyền, sinh CSS biến màu từ ThemeTokens và nội dung hướng dẫn cài đặt mạng cho Order từ xa.
    /// </summary>
    internal static class RemoteOrderUi
    {
        public const string MenuId = "ext.remote";
        public const string Title = "Từ xa";
        /// <summary>Tên chức năng trong SFUNCTION dùng chung với admin.config / admin.areaprinters (MainMenuBuilder).</summary>
        public const string SysConfigFunctionName = "Cấu hình toàn hệ thống";

        /// <summary>Chỉ admin hoặc người có quyền Cấu hình toàn hệ thống được bật/tắt, đổi cổng, đổi mã, cài đặt mạng.</summary>
        public static bool CanManage(UserSession session)
        {
            if (session == null)
                return false;
            if (session.IsAdmin)
                return true;
            return session.Permissions != null && session.Permissions.AllowsName(SysConfigFunctionName);
        }

        public static Font Font(float size = 9.5f, bool bold = false)
        {
            return new Font(bold ? ThemeManager.HeadingFontName : ThemeManager.BodyFontName, size, bold ? FontStyle.Bold : FontStyle.Regular);
        }

        public static FlatButton Button(float s, Font font, string text, string kind, EventHandler click)
        {
            var b = new FlatButton
            {
                Text = text,
                Tag = kind,
                Font = font,
                Radius = (int)(6 * s),
                Height = (int)(32 * s)
            };
            if (click != null)
                b.Click += click;
            return b;
        }

        public static void StyleGrid(DataGridView grid, float s, Font font)
        {
            grid.ReadOnly = true;
            grid.AllowUserToAddRows = false;
            grid.AllowUserToDeleteRows = false;
            grid.AllowUserToResizeRows = false;
            grid.RowHeadersVisible = false;
            grid.MultiSelect = false;
            grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            grid.AutoGenerateColumns = false;
            grid.Font = font;
            grid.RowTemplate.Height = (int)(28 * s);
            grid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            grid.ColumnHeadersHeight = (int)(30 * s);
        }

        public static DataGridViewTextBoxColumn Column(float s, string header, int width, bool fill = false)
        {
            var col = new DataGridViewTextBoxColumn
            {
                HeaderText = header,
                Width = (int)(width * s),
                SortMode = DataGridViewColumnSortMode.NotSortable
            };
            if (fill)
            {
                col.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
                col.MinimumWidth = (int)(width * s);
            }
            return col;
        }

        /// <summary>
        /// Sinh file /theme.css gồm toàn bộ biến màu cho web app từ ThemeTokens hiện tại (chạy an toàn trên luồng nền).
        /// </summary>
        public static string BuildThemeCss(ThemeTokens t)
        {
            ThemeTokens tk = t ?? ThemeManager.Current ?? BuiltInThemes.Default;
            Color strong = Draw.StrongBorder(tk);
            Color primarySoft = Draw.Mix(tk.Surface, tk.Primary, 0.14f);
            Color dangerBg = Draw.Mix(tk.Surface, tk.Danger, 0.15f);
            Color successBg = Draw.Mix(tk.Surface, tk.Success, 0.15f);
            Color warnBg = Draw.Mix(tk.Surface, tk.Accent, 0.28f);
            Color inUseBg = Draw.Mix(tk.Surface, tk.Primary, 0.24f);
            Color tempBg = Draw.Mix(tk.Surface, tk.Info, 0.24f);
            Color reservedBg = Draw.Mix(tk.Surface, tk.Accent, 0.24f);
            Color cleanBg = Draw.Mix(tk.Surface, tk.Success, 0.24f);
            Color repairBg = Draw.Mix(tk.Surface, tk.Danger, 0.22f);

            var sb = new StringBuilder(512);
            sb.Append(":root {\n");
            AppendVar(sb, "--bg", tk.Background);
            AppendVar(sb, "--surface", tk.Surface);
            AppendVar(sb, "--text", tk.Text);
            AppendVar(sb, "--text-muted", tk.TextMuted);
            AppendVar(sb, "--primary", tk.Primary);
            AppendVar(sb, "--on-primary", tk.OnPrimary);
            AppendVar(sb, "--primary-soft", primarySoft);
            AppendVar(sb, "--accent", tk.Accent);
            AppendVar(sb, "--border", tk.Border);
            AppendVar(sb, "--border-strong", strong);
            AppendVar(sb, "--danger", tk.Danger);
            AppendVar(sb, "--danger-bg", dangerBg);
            AppendVar(sb, "--success", tk.Success);
            AppendVar(sb, "--success-bg", successBg);
            AppendVar(sb, "--info", tk.Info);
            AppendVar(sb, "--warn-bg", warnBg);
            AppendVar(sb, "--warn-border", tk.Accent);
            AppendVar(sb, "--warn-text", tk.Text);
            sb.AppendFormat(CultureInfo.InvariantCulture, "  --overlay-bg: rgba({0},{1},{2},0.48);\n", tk.Text.R, tk.Text.G, tk.Text.B);
            AppendVar(sb, "--tile-inuse-bg", inUseBg);
            AppendVar(sb, "--tile-inuse-border", tk.Primary);
            AppendVar(sb, "--tile-temp-bg", tempBg);
            AppendVar(sb, "--tile-temp-border", tk.Info);
            AppendVar(sb, "--tile-reserved-bg", reservedBg);
            AppendVar(sb, "--tile-reserved-border", tk.Accent);
            AppendVar(sb, "--tile-clean-bg", cleanBg);
            AppendVar(sb, "--tile-clean-border", tk.Success);
            AppendVar(sb, "--tile-repair-bg", repairBg);
            AppendVar(sb, "--tile-repair-border", tk.Danger);
            sb.Append("}\n");
            return sb.ToString();
        }

        private static void AppendVar(StringBuilder sb, string name, Color c)
        {
            sb.AppendFormat(CultureInfo.InvariantCulture, "  {0}: #{1:X2}{2:X2}{3:X2};\n", name, c.R, c.G, c.B);
        }

        /// <summary>Nội dung hộp thoại Hướng dẫn cài đặt và xử lý mạng (ky-thuat-va-mang.md §5, §6).</summary>
        public static string BuildGuideText(int port)
        {
            return
                "HƯỚNG DẪN CÀI ĐẶT ORDER TỪ XA (NỘI MẠNG)\r\n" +
                "======================================================================\r\n" +
                "\r\n" +
                "I. 6 BƯỚC CÀI ĐẶT LẦN ĐẦU TRÊN MÁY QUẦY\r\n" +
                "1. Đặt IP cố định cho máy quầy (DHCP reservation trên router hoặc IP tĩnh trong Windows)\r\n" +
                "   — Nếu IP máy quầy bị đổi, mã QR đã in dán ở quầy sẽ không vào được.\r\n" +
                "2. Chuyển cấu hình mạng Windows của máy quầy sang chế độ Private (Mạng riêng tư).\r\n" +
                "   Luật tường lửa chỉ mở cổng cho mạng Private / Domain, không mở cho mạng Public.\r\n" +
                "3. Bấm nút \"Cài đặt mạng\" (cần quyền quản trị UAC) để Windows đăng ký cổng " + port + " và mở tường lửa.\r\n" +
                "   Nếu sau này đổi sang cổng khác, bấm \"Cài đặt mạng\" lại một lần.\r\n" +
                "4. Bật công tắc \"Cho phép order từ xa\".\r\n" +
                "5. Bấm \"Kiểm tra\" để xác nhận server phản hồi trên IP đang hiển thị trong QR.\r\n" +
                "6. Dùng một điện thoại đang vào Wi-Fi nội bộ của quán quét mã QR thử đăng nhập.\r\n" +
                "   Lưu ý: tắt chế độ tự ngủ (Sleep) trên máy quầy để điện thoại không bị mất kết nối.\r\n" +
                "\r\n" +
                "II. CÁC KIỂU MẠNG Ở QUÁN & CÁCH XỬ LÝ\r\n" +
                "• Một router, hoặc router phụ / bộ kích sóng chỉ phát Wi-Fi (cùng dải 192.168.x.x):\r\n" +
                "  → Chạy thẳng. Chỉ cần đặt IP cố định cho máy quầy.\r\n" +
                "• Router nối tầng, MÁY QUẦY ở router trên, điện thoại ở router dưới:\r\n" +
                "  → Chạy được. Đặt IP cố định cho máy quầy; QR dùng IP của mạng router trên.\r\n" +
                "• Router nối tầng, MÁY QUẦY ở router dưới, điện thoại ở router trên:\r\n" +
                "  → Không vào trực tiếp được. Cần mở chuyển cổng (Port Forward) cổng " + port + " trên router dưới\r\n" +
                "    trỏ về máy quầy rồi nhập IP WAN của router dưới vào ô \"IP/tên nhập tay\",\r\n" +
                "    HOẶC chuyển router dưới sang chế độ Access Point (AP).\r\n" +
                "• Wi-Fi khách tách riêng (Guest Wi-Fi / Client Isolation):\r\n" +
                "  → Điện thoại nhân viên PHẢI kết nối Wi-Fi nội bộ; tách khách ở Wi-Fi khách để bảo mật.\r\n" +
                "• Điện thoại đang dùng 4G/5G:\r\n" +
                "  → Không vào được. Nhắc nhân viên bật Wi-Fi nội bộ của quán.\r\n" +
                "\r\n" +
                "III. XỬ LÝ SỰ CỐ NHANH\r\n" +
                "• Bấm \"Kiểm tra\" báo Được trên máy quầy, nhưng điện thoại không mở được trang:\r\n" +
                "  → Kiểm tra: (1) Mạng Windows đang ở Private chưa; (2) Điện thoại có đang dùng Wi-Fi nội bộ\r\n" +
                "    (không phải 4G hoặc Wi-Fi khách) không; (3) Phần mềm diệt virus/tường lửa ngoài có chặn cổng " + port + " không.\r\n" +
                "• Nghi lộ mã kết nối hoặc đổi nhân sự:\r\n" +
                "  → Bấm \"Đổi mã kết nối\". Mọi điện thoại đang kết nối sẽ bị ngắt và phải quét lại QR mới.";
        }
    }
}
