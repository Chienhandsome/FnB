using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Infrastructure;
using Kazuko_FnB.Services;
using Kazuko_FnB.Data;

namespace Kazuko_FnB.Theme
{
    /// <summary>
    /// Giữ theme hiện tại, phát sự kiện khi đổi. Control tự viết lắng nghe
    /// <see cref="ThemeChanged"/> để vẽ lại. "Xem thử" = Apply tạm; hủy thì Apply lại theme cũ.
    /// </summary>
    public static class ThemeManager
    {
        public const string BodyFontName = "Segoe UI";
        public const string HeadingFontName = "Segoe UI Semibold";
        public const float BodyFontSize = 10f;
        public const float SmallFontSize = 9f;

        private static ThemeTokens _current = BuiltInThemes.Default;

        public static event EventHandler ThemeChanged;

        public static ThemeTokens Current
        {
            get { return _current; }
        }

        public static void Apply(ThemeTokens tokens)
        {
            if (tokens == null) throw new ArgumentNullException("tokens");
            // Chọn lại đúng theme đang dùng: không làm gì (yeu-cau-14-12-toi #1).
            if (ReferenceEquals(tokens, _current)) return;
            _current = tokens;
            var handler = ThemeChanged;
            if (handler == null) return;

            // Tạm dừng vẽ mọi cửa sổ đang mở, đổi màu xong vẽ lại một lượt: hết nháy khi đổi theme.
            var frozen = new List<Form>();
            foreach (Form f in Application.OpenForms)
            {
                if (f.IsHandleCreated && f.Visible)
                {
                    SendMessage(f.Handle, WM_SETREDRAW, IntPtr.Zero, IntPtr.Zero);
                    frozen.Add(f);
                }
            }
            try
            {
                handler(null, EventArgs.Empty);
            }
            finally
            {
                foreach (Form f in frozen)
                {
                    if (f.IsDisposed || !f.IsHandleCreated) continue;
                    SendMessage(f.Handle, WM_SETREDRAW, (IntPtr)1, IntPtr.Zero);
                    RedrawWindow(f.Handle, IntPtr.Zero, IntPtr.Zero, RDW_ERASE | RDW_FRAME | RDW_INVALIDATE | RDW_ALLCHILDREN);
                }
            }
        }

        private const int WM_SETREDRAW = 0x000B;
        private const uint RDW_INVALIDATE = 0x0001, RDW_ERASE = 0x0004, RDW_ALLCHILDREN = 0x0080, RDW_FRAME = 0x0400;

        [DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll")]
        private static extern bool RedrawWindow(IntPtr hWnd, IntPtr rect, IntPtr region, uint flags);
    }
}
