using System;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Kazuko_FnB.UI
{
    /// <summary>
    /// Hiện form "một phát": form được tạo và vẽ trong lúc bị DWM che (cloak), vẽ xong mới hiện,
    /// nên người dùng không thấy cảnh vẽ dần / nhấp nháy khi chuyển màn (Chiến chốt 15/12).
    /// Windows không hỗ trợ cloak (trước Windows 8) thì hiện như thường.
    /// </summary>
    internal static class WindowCloak
    {
        private const int DWMWA_CLOAK = 13;
        private const int RDW_INVALIDATE = 0x0001;
        private const int RDW_ERASE = 0x0004;
        private const int RDW_ALLCHILDREN = 0x0080;
        private const int RDW_UPDATENOW = 0x0100;
        private const int RDW_FRAME = 0x0400;

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);

        [DllImport("dwmapi.dll")]
        private static extern int DwmFlush();

        [DllImport("user32.dll")]
        private static extern bool RedrawWindow(IntPtr hWnd, IntPtr lprcUpdate, IntPtr hrgnUpdate, int flags);

        /// <summary>Chờ DWM ghép xong khung hình kế tiếp (để cửa sổ vừa bỏ che đã thật sự lên màn).</summary>
        public static void Flush()
        {
            try { DwmFlush(); } catch (DllNotFoundException) { } catch (EntryPointNotFoundException) { }
        }

        /// <summary>Che / bỏ che cửa sổ. Trả false nếu hệ thống không làm được.</summary>
        public static bool SetCloaked(Form form, bool cloaked)
        {
            if (form == null || form.IsDisposed)
                return false;
            try
            {
                int v = cloaked ? 1 : 0;
                return DwmSetWindowAttribute(form.Handle, DWMWA_CLOAK, ref v, sizeof(int)) == 0;
            }
            catch (DllNotFoundException)
            {
                return false;
            }
            catch (EntryPointNotFoundException)
            {
                return false;
            }
        }

        /// <summary>
        /// Hiện <paramref name="form"/> và vẽ xong ngay trong lần gọi này (form không đổi bố cục ở Shown),
        /// rồi mới bỏ che. Dùng khi cửa sổ đang hiện phải còn che màn hình tới lúc form này lên.
        /// </summary>
        public static void ShowPaintedNow(Form form)
        {
            bool cloaked = SetCloaked(form, true);
            form.Show();
            RedrawWindow(form.Handle, IntPtr.Zero, IntPtr.Zero,
                RDW_INVALIDATE | RDW_ERASE | RDW_ALLCHILDREN | RDW_UPDATENOW | RDW_FRAME);
            if (cloaked)
            {
                Flush();
                SetCloaked(form, false);
                Flush();
            }
        }

        /// <summary>
        /// Hiện <paramref name="form"/> khi đã vẽ xong toàn bộ (cả control con), rồi gọi <paramref name="afterVisible"/>.
        /// </summary>
        public static void ShowWhenPainted(Form form, Action afterVisible)
        {
            bool cloaked = SetCloaked(form, true); // tạo handle trước Show
            form.Shown += (s, e) => form.BeginInvoke((Action)(() =>
            {
                if (form.IsDisposed)
                    return;
                RedrawWindow(form.Handle, IntPtr.Zero, IntPtr.Zero,
                    RDW_INVALIDATE | RDW_ERASE | RDW_ALLCHILDREN | RDW_UPDATENOW | RDW_FRAME);
                if (cloaked)
                {
                    Flush();
                    SetCloaked(form, false);
                    Flush();
                }
                if (afterVisible != null)
                    afterVisible();
            }));
            form.Show();
        }
    }
}
