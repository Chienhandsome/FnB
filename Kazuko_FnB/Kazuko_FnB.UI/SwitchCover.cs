using System;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Kazuko_FnB.UI
{
    /// <summary>
    /// Lớp phủ khi chuyển màn (docs/specs/chuyen-man-mot-lan): cửa sổ không viền mang ảnh vùng nội dung đang hiện,
    /// đứng yên trong lúc màn mới được dựng, nạp và vẽ ở dưới. Gỡ bằng <see cref="Reveal"/> (đã vẽ xong)
    /// hoặc tự gỡ khi có hộp thoại mở ra.
    /// </summary>
    internal sealed class SwitchCover : Form
    {
        private const int WS_EX_TOOLWINDOW = 0x00000080, WS_EX_NOACTIVATE = 0x08000000;
        private const int WM_MOUSEACTIVATE = 0x0021, MA_NOACTIVATE = 3;
        private const int WM_MOUSEFIRST = 0x0200, WM_MOUSELAST = 0x020E, PM_REMOVE = 1;
        private const int SRCCOPY = 0x00CC0020;
        private const int RDW_INVALIDATE = 0x0001, RDW_ERASE = 0x0004, RDW_ALLCHILDREN = 0x0080,
                          RDW_UPDATENOW = 0x0100, RDW_FRAME = 0x0400;

        // TabControl của WinForms tự gửi thông điệp này khi vừa tạo, để bố cục và vẽ lại một lần nữa.
        private static readonly int TabReLayoutMessage = RegisterWindowMessage("WindowsForms12_TabBaseReLayout");

        private readonly Control _area;
        private Snapshot _shot;

        private SwitchCover(Control area, Snapshot shot)
        {
            _area = area;
            _shot = shot;
            AutoScaleMode = AutoScaleMode.None;
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            ShowInTaskbar = false;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.Opaque, true);
            Bounds = area.RectangleToScreen(area.ClientRectangle);
            Application.EnterThreadModal += OnEnterModal;
        }

        protected override bool ShowWithoutActivation
        {
            get { return true; }
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE;
                return cp;
            }
        }

        /// <summary>Phủ lên <paramref name="area"/>. Trả null khi không cần (cửa sổ chưa hiện, thu nhỏ) hoặc không làm được.</summary>
        public static SwitchCover TryShow(Form owner, Control area)
        {
            if (!owner.IsHandleCreated || !owner.Visible || owner.WindowState == FormWindowState.Minimized
                || !area.IsHandleCreated || !area.Visible || area.ClientSize.Width <= 0 || area.ClientSize.Height <= 0)
                return null;
            SwitchCover cover = null;
            Snapshot shot = null;
            try
            {
                shot = Snapshot.Take(area);
                if (shot == null)
                    return null;
                cover = new SwitchCover(area, shot);
                cover.Show(owner);
                cover.Update();
                WindowCloak.Flush(); // lớp phủ phải lên màn hình thật rồi mới động vào màn bên dưới
                return cover;
            }
            catch (Exception ex)
            {
                // Không phủ được (hết bộ nhớ, GDI+ lỗi): chuyển màn như thường.
                if (!(ex is ExternalException || ex is Win32Exception || ex is OutOfMemoryException
                      || ex is ArgumentException || ex is InvalidOperationException))
                    throw;
                if (cover != null)
                    cover.Dispose();
                else if (shot != null)
                    shot.Dispose();
                return null;
            }
        }

        /// <summary>Vẽ xong toàn bộ vùng bên dưới rồi gỡ lớp phủ.</summary>
        public void Reveal()
        {
            if (IsDisposed)
                return;
            try
            {
                if (!_area.IsDisposed && _area.IsHandleCreated)
                {
                    RunPendingTabLayout();
                    RedrawWindow(_area.Handle, IntPtr.Zero, IntPtr.Zero,
                        RDW_INVALIDATE | RDW_ERASE | RDW_FRAME | RDW_ALLCHILDREN | RDW_UPDATENOW);
                    // Vài control đổi bố cục ngay trong lúc vẽ (thanh cuộn của lưới): vẽ nốt phần vừa phát sinh.
                    RedrawWindow(_area.Handle, IntPtr.Zero, IntPtr.Zero, RDW_ALLCHILDREN | RDW_UPDATENOW);
                    WindowCloak.Flush();
                }
                DropPendingMouse();
            }
            finally
            {
                Dispose();
            }
        }

        /// <summary>Cho TabControl bố cục lại ngay dưới lớp phủ, không để tới sau khi gỡ (màn sẽ nháy một lần).</summary>
        private static void RunPendingTabLayout()
        {
            NativeMessage m;
            while (TabReLayoutMessage != 0
                   && PeekMessage(out m, IntPtr.Zero, TabReLayoutMessage, TabReLayoutMessage, PM_REMOVE))
                DispatchMessage(ref m);
        }

        /// <summary>Bỏ các cú bấm chuột vào lớp phủ trong lúc chờ, để không rơi xuống màn mới.</summary>
        private void DropPendingMouse()
        {
            NativeMessage m;
            while (PeekMessage(out m, Handle, WM_MOUSEFIRST, WM_MOUSELAST, PM_REMOVE))
            {
            }
        }

        /// <summary>Hộp thoại mở ra giữa chừng (báo lỗi nạp dữ liệu): gỡ ngay để hộp hiện trên màn thật.</summary>
        private void OnEnterModal(object sender, EventArgs e)
        {
            Dispose();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            if (_shot == null)
                return;
            IntPtr dc = e.Graphics.GetHdc();
            try { _shot.DrawTo(dc); }
            finally { e.Graphics.ReleaseHdc(dc); }
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == WM_MOUSEACTIVATE)
            {
                m.Result = (IntPtr)MA_NOACTIVATE;
                return;
            }
            base.WndProc(ref m);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                Application.EnterThreadModal -= OnEnterModal; // sự kiện tĩnh: không gỡ là rò rỉ
                if (_shot != null)
                {
                    _shot.Dispose();
                    _shot = null;
                }
            }
            base.Dispose(disposing);
        }

        /// <summary>
        /// Ảnh vùng nội dung, giữ bằng GDI (chép thẳng, nhanh hơn GDI+ nhiều lần). Chụp từ DC của chính vùng nội dung
        /// nên không dính menu, tooltip hay cửa sổ khác đè lên.
        /// </summary>
        private sealed class Snapshot : IDisposable
        {
            private readonly int _w, _h;
            private IntPtr _dc, _bmp, _oldBmp;

            private Snapshot(int w, int h)
            {
                _w = w;
                _h = h;
            }

            public static Snapshot Take(Control area)
            {
                IntPtr src = GetDC(area.Handle);
                if (src == IntPtr.Zero)
                    return null;
                var shot = new Snapshot(area.ClientSize.Width, area.ClientSize.Height);
                bool ok = false;
                try
                {
                    shot._dc = CreateCompatibleDC(src);
                    shot._bmp = CreateCompatibleBitmap(src, shot._w, shot._h);
                    if (shot._dc != IntPtr.Zero && shot._bmp != IntPtr.Zero)
                    {
                        shot._oldBmp = SelectObject(shot._dc, shot._bmp);
                        ok = BitBlt(shot._dc, 0, 0, shot._w, shot._h, src, 0, 0, SRCCOPY);
                    }
                    return ok ? shot : null;
                }
                finally
                {
                    ReleaseDC(area.Handle, src);
                    if (!ok)
                        shot.Dispose();
                }
            }

            public void DrawTo(IntPtr dc)
            {
                BitBlt(dc, 0, 0, _w, _h, _dc, 0, 0, SRCCOPY);
            }

            public void Dispose()
            {
                if (_oldBmp != IntPtr.Zero)
                    SelectObject(_dc, _oldBmp);
                if (_bmp != IntPtr.Zero)
                    DeleteObject(_bmp);
                if (_dc != IntPtr.Zero)
                    DeleteDC(_dc);
                _dc = _bmp = _oldBmp = IntPtr.Zero;
            }
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct NativeMessage
        {
            public IntPtr Hwnd;
            public int Msg;
            public IntPtr WParam;
            public IntPtr LParam;
            public int Time;
            public int X;
            public int Y;
        }

        [DllImport("user32.dll")]
        private static extern bool PeekMessage(out NativeMessage msg, IntPtr hWnd, int min, int max, int remove);

        [DllImport("user32.dll")]
        private static extern IntPtr DispatchMessage(ref NativeMessage msg);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern int RegisterWindowMessage(string name);

        [DllImport("user32.dll")]
        private static extern IntPtr GetDC(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern int ReleaseDC(IntPtr hWnd, IntPtr dc);

        [DllImport("gdi32.dll")]
        private static extern IntPtr CreateCompatibleDC(IntPtr dc);

        [DllImport("gdi32.dll")]
        private static extern IntPtr CreateCompatibleBitmap(IntPtr dc, int w, int h);

        [DllImport("gdi32.dll")]
        private static extern IntPtr SelectObject(IntPtr dc, IntPtr obj);

        [DllImport("gdi32.dll")]
        private static extern bool DeleteObject(IntPtr obj);

        [DllImport("gdi32.dll")]
        private static extern bool DeleteDC(IntPtr dc);

        [DllImport("gdi32.dll")]
        private static extern bool BitBlt(IntPtr dst, int x, int y, int w, int h, IntPtr src, int sx, int sy, int rop);

        [DllImport("user32.dll")]
        private static extern bool RedrawWindow(IntPtr hWnd, IntPtr rect, IntPtr region, int flags);
    }
}
