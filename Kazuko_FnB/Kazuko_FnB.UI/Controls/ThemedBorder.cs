using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Kazuko_FnB.Theme;

namespace Kazuko_FnB.UI.Controls
{
    /// <summary>
    /// Viền 1px màu theo theme (spec style-chung S4) cho control có viền hệ thống, KHÔNG đổi bố cục:
    /// - TreeView/ListView/ListBox: giữ BorderStyle.FixedSingle (viền vùng non-client 1px) rồi tô lại viền đó
    ///   bằng màu <see cref="Draw.FieldBorder"/> khi Windows vẽ khung (WM_NCPAINT).
    /// - DataGridView: tự vẽ viền trong vùng client; giữ FixedSingle và vẽ đè viền bằng màu theme sau khi lưới vẽ xong.
    /// Gắn một lần cho mỗi control (gọi lại khi đổi theme chỉ vẽ lại).
    /// </summary>
    internal static class ThemedBorder
    {
        private static readonly ConditionalWeakTable<Control, object> Attached = new ConditionalWeakTable<Control, object>();

        /// <summary>Màu viền hiện tại (theo theme đang dùng).</summary>
        public static Color CurrentColor
        {
            get { return Draw.FieldBorder(ThemeManager.Current); }
        }

        /// <summary>Gắn viền theme cho TreeView/ListView/ListBox (viền non-client).</summary>
        public static void AttachNonClient(Control c)
        {
            if (c == null)
                return;
            object existing;
            if (Attached.TryGetValue(c, out existing))
            {
                Redraw(c);
                return;
            }
            Attached.Add(c, new NcPainter(c));
        }

        /// <summary>Gắn viền theme cho DataGridView (vẽ đè viền client sau khi lưới vẽ).</summary>
        public static void AttachGrid(DataGridView g)
        {
            if (g == null)
                return;
            object existing;
            if (Attached.TryGetValue(g, out existing))
            {
                g.Invalidate();
                return;
            }
            g.Paint += OnGridPaint;
            Attached.Add(g, g);
        }

        /// <summary>Control đã được gắn viền theme chưa (dùng cho kiểm thử).</summary>
        public static bool IsAttached(Control c)
        {
            object o;
            return c != null && Attached.TryGetValue(c, out o);
        }

        private static void OnGridPaint(object sender, PaintEventArgs e)
        {
            var g = sender as DataGridView;
            if (g == null || g.BorderStyle == BorderStyle.None)
                return;
            using (var pen = new Pen(CurrentColor, 1f))
                e.Graphics.DrawRectangle(pen, 0, 0, g.Width - 1, g.Height - 1);
        }

        private static void Redraw(Control c)
        {
            if (c.IsHandleCreated)
                RedrawWindow(c.Handle, IntPtr.Zero, IntPtr.Zero, RDW_FRAME | RDW_INVALIDATE);
        }

        private sealed class NcPainter : NativeWindow
        {
            private readonly Control _owner;

            public NcPainter(Control owner)
            {
                _owner = owner;
                owner.HandleCreated += OnHandleCreated;
                owner.HandleDestroyed += OnHandleDestroyed;
                if (owner.IsHandleCreated)
                {
                    AssignHandle(owner.Handle);
                    Redraw(owner);
                }
            }

            private void OnHandleCreated(object sender, EventArgs e)
            {
                if (Handle == IntPtr.Zero)
                    AssignHandle(_owner.Handle);
            }

            private void OnHandleDestroyed(object sender, EventArgs e)
            {
                ReleaseHandle();
            }

            protected override void WndProc(ref Message m)
            {
                base.WndProc(ref m);
                if (m.Msg == WM_NCPAINT || m.Msg == WM_PAINT)
                    PaintFrame();
            }

            private void PaintFrame()
            {
                if (Handle == IntPtr.Zero)
                    return;
                RECT wr;
                if (!GetWindowRect(Handle, out wr))
                    return;
                int w = wr.Right - wr.Left;
                int h = wr.Bottom - wr.Top;
                if (w <= 1 || h <= 1)
                    return;
                IntPtr hdc = GetWindowDC(Handle);
                if (hdc == IntPtr.Zero)
                    return;
                try
                {
                    using (Graphics gr = Graphics.FromHdc(hdc))
                    using (var pen = new Pen(CurrentColor, 1f))
                        gr.DrawRectangle(pen, 0, 0, w - 1, h - 1);
                }
                finally
                {
                    ReleaseDC(Handle, hdc);
                }
            }
        }

        private const int WM_NCPAINT = 0x0085;
        private const int WM_PAINT = 0x000F;
        private const uint RDW_INVALIDATE = 0x0001;
        private const uint RDW_FRAME = 0x0400;

        [StructLayout(LayoutKind.Sequential)]
        private struct RECT
        {
            public int Left;
            public int Top;
            public int Right;
            public int Bottom;
        }

        [DllImport("user32.dll")]
        private static extern IntPtr GetWindowDC(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern int ReleaseDC(IntPtr hWnd, IntPtr hDC);

        [DllImport("user32.dll")]
        private static extern bool GetWindowRect(IntPtr hWnd, out RECT rect);

        [DllImport("user32.dll")]
        private static extern bool RedrawWindow(IntPtr hWnd, IntPtr lprcUpdate, IntPtr hrgnUpdate, uint flags);
    }
}
