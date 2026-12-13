using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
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

        /// <summary>
        /// Viền theme BO GÓC cho TextBox/ComboBox/NumericUpDown thô: cắt vùng cửa sổ (Region) thành hình chữ nhật bo góc
        /// rồi vẽ viền cong khử răng cưa trong WM_NCPAINT. Không đổi kích thước hay bố cục của control.
        /// </summary>
        public static void AttachRounded(Control c)
        {
            if (c == null)
                return;
            object existing;
            if (Attached.TryGetValue(c, out existing))
            {
                Redraw(c);
                return;
            }
            Attached.Add(c, new NcPainter(c, true));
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
            private readonly bool _rounded;

            public NcPainter(Control owner) : this(owner, false) { }

            public NcPainter(Control owner, bool rounded)
            {
                _owner = owner;
                _rounded = rounded;
                owner.HandleCreated += OnHandleCreated;
                owner.HandleDestroyed += OnHandleDestroyed;
                if (rounded)
                {
                    owner.SizeChanged += delegate { UpdateRegion(); };
                    // Viền đổi màu chính khi ô (hoặc ô con của NumericUpDown/ComboBox gõ được) đang focus (T5/C2).
                    owner.Enter += delegate { Redraw(owner); };
                    owner.Leave += delegate { Redraw(owner); };
                    owner.EnabledChanged += delegate { Redraw(owner); };
                }
                if (owner.IsHandleCreated)
                {
                    AssignHandle(owner.Handle);
                    UpdateRegion();
                    Redraw(owner);
                }
            }

            // Cùng bán kính 8 với FieldFrame/InputBox.
            private float Scale
            {
                get { return Math.Max(1f, _owner.DeviceDpi / 96f); }
            }

            private float Radius
            {
                get { return 8f * Scale; }
            }

            /// <summary>Cắt góc cửa sổ theo bán kính bo (chỉ chế độ bo góc).</summary>
            private void UpdateRegion()
            {
                if (!_rounded || !_owner.IsHandleCreated || _owner.Width < 4 || _owner.Height < 4)
                    return;
                using (GraphicsPath path = Draw.Rounded(new RectangleF(0, 0, _owner.Width, _owner.Height), Radius))
                {
                    Region old = _owner.Region;
                    _owner.Region = new Region(path);
                    if (old != null)
                        old.Dispose();
                }
                ClipChildren();
                // Chừa lề trái/phải cho ô chữ một dòng để nét viền dày không đè chữ.
                if (_owner is TextBox && !((TextBox)_owner).Multiline)
                {
                    int m = (int)(4 * Scale);
                    SendMessage(_owner.Handle, EM_SETMARGINS, (IntPtr)(EC_LEFTMARGIN | EC_RIGHTMARGIN), (IntPtr)((m << 16) | m));
                }
            }

            /// <summary>
            /// Control ghép (NumericUpDown: ô chữ + nút mũi tên) có control con phủ lên góc cong làm đứt nét viền:
            /// cắt vùng của từng con theo hình bo (co 1px) để nét viền luôn nằm trên cùng.
            /// </summary>
            private void ClipChildren()
            {
                foreach (Control ch in _owner.Controls)
                {
                    if (!_hooked.Contains(ch))
                    {
                        _hooked.Add(ch);
                        ch.SizeChanged += delegate { ClipChild(ch); };
                        ch.LocationChanged += delegate { ClipChild(ch); };
                        ch.HandleCreated += delegate { ClipChild(ch); };
                    }
                    ClipChild(ch);
                }
            }

            private void ClipChild(Control ch)
            {
                if (_clipping || !ch.IsHandleCreated || ch.Width < 2 || ch.Height < 2 || _owner.Width < 6 || _owner.Height < 6)
                    return;
                _clipping = true;
                try
                {
                    var inner = new RectangleF(1f, 1f, _owner.Width - 2f, _owner.Height - 2f);
                    using (GraphicsPath path = Draw.Rounded(inner, Math.Max(1f, Radius - 1f)))
                    using (var m = new Matrix())
                    {
                        m.Translate(-ch.Left, -ch.Top);
                        path.Transform(m);
                        Region old = ch.Region;
                        ch.Region = new Region(path);
                        if (old != null)
                            old.Dispose();
                    }
                }
                finally { _clipping = false; }
            }

            private readonly System.Collections.Generic.HashSet<Control> _hooked = new System.Collections.Generic.HashSet<Control>();
            private bool _clipping;

            private void OnHandleCreated(object sender, EventArgs e)
            {
                if (Handle == IntPtr.Zero)
                    AssignHandle(_owner.Handle);
                UpdateRegion();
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
                    // Nút mũi tên của ô chọn vẽ lại theo kiểu chung trước, viền vẽ sau để nằm trên cùng.
                    if (_rounded && _owner is ComboBox)
                        FieldArrow.PaintComboButton((ComboBox)_owner);
                    Color border = _rounded && _owner.ContainsFocus && _owner.Enabled
                        ? ThemeManager.Current.Primary
                        : CurrentColor;
                    using (Graphics gr = Graphics.FromHdc(hdc))
                    using (var pen = new Pen(border, 1f))
                    {
                        if (_rounded)
                        {
                            // Xóa viền đen hệ thống (FixedSingle) bằng màu nền ô trước khi vẽ nét cong khử răng cưa,
                            // nếu không viền đen lộ qua các điểm ảnh bán trong suốt ở góc và dọc cạnh.
                            using (var erase = new Pen(_owner.BackColor, 1f))
                                gr.DrawRectangle(erase, 0, 0, w - 1, h - 1);
                            gr.SmoothingMode = SmoothingMode.AntiAlias;
                            // Nét 1px nằm gọn trong vùng non-client; nét dày hơn sẽ lấn vào vùng client và bị ô con vẽ đè (vỡ nét).
                            using (GraphicsPath path = Draw.Rounded(new RectangleF(0.5f, 0.5f, w - 1f, h - 1f), Radius))
                                gr.DrawPath(pen, path);
                            // style-v8 V4: ô đang nhập viền 2px = thêm một nét trong sát nét ngoài (vẽ lại sau mỗi WM_PAINT).
                            if (border != CurrentColor && w > 4 && h > 4)
                                using (GraphicsPath inner = Draw.Rounded(new RectangleF(1.5f, 1.5f, w - 3f, h - 3f), Math.Max(0f, Radius - 1f)))
                                    gr.DrawPath(pen, inner);
                        }
                        else
                            gr.DrawRectangle(pen, 0, 0, w - 1, h - 1);
                    }
                }
                finally
                {
                    ReleaseDC(Handle, hdc);
                }
            }
        }

        private const int EM_SETMARGINS = 0x00D3;
        private const int EC_LEFTMARGIN = 0x0001;
        private const int EC_RIGHTMARGIN = 0x0002;

        [DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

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
