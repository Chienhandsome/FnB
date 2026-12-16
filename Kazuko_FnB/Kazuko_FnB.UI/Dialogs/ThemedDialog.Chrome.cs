using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Controls;

namespace Kazuko_FnB.UI.Dialogs
{
    /// <summary>
    /// Khung tự vẽ của <see cref="ThemedDialog"/> (spec style-v8 V2): cửa sổ không viền + bóng đổ + viền 1px màu Primary,
    /// thanh tiêu đề chuyển sắc kèm nút đóng X, dải mô tả kèm icon tùy chọn, tách cụm phím tắt xuống chân hộp,
    /// kéo mép đổi cỡ khi <see cref="AllowResize"/> = true, và chọn icon/vai trò nút chân hộp.
    /// </summary>
    internal partial class ThemedDialog
    {
        private const int CS_DROPSHADOW = 0x00020000;
        private const int WM_NCHITTEST = 0x0084;
        private const int HTTRANSPARENT = -1;
        private const int HTLEFT = 10, HTRIGHT = 11, HTTOP = 12, HTTOPLEFT = 13, HTTOPRIGHT = 14,
                          HTBOTTOM = 15, HTBOTTOMLEFT = 16, HTBOTTOMRIGHT = 17;

        private static readonly CultureInfo ViCulture = CultureInfo.GetCultureInfo("vi-VN");

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                if (FormBorderStyle == FormBorderStyle.None)
                    cp.ClassStyle |= CS_DROPSHADOW;
                return cp;
            }
        }

        protected override void OnTextChanged(EventArgs e)
        {
            base.OnTextChanged(e);
            if (_header != null)
                _header.TitleText = ToUpperVi(Text);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            if (FormBorderStyle == FormBorderStyle.None && Width > 1 && Height > 1)
            {
                ThemeTokens t = ThemeManager.Current;
                e.Graphics.Clear(t.Surface);
                using (var pen = new Pen(t.Primary, 1f))
                    e.Graphics.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
            }
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            UpdateChromePadding();
            if (FormBorderStyle == FormBorderStyle.None)
                Invalidate();
        }

        protected override void OnSizeChanged(EventArgs e)
        {
            base.OnSizeChanged(e);
            UpdateChromePadding();
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            UpdateChromePadding();
            FieldStyle.MarkStarLabels(_body); // style-v8 V4: nhãn "*" → ô nền vàng
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            BeginInvoke((MethodInvoker)delegate { if (!IsDisposed) FieldLabels.Bold(_body); }); // #7 nhãn đậm, sau bố cục
            UpdateMaximizedBounds();
            UpdateChromePadding();
            FocusFirstInputIfEnabled(); // fb1412-sua-nho S2
        }

        // Đóng hộp lớn sau khi đã mở hộp con thì Windows đưa app khác lên trước, cửa sổ chính "lặn" xuống:
        // trả quyền về cửa sổ chủ ngay lúc hộp ẩn (lúc này chủ đã mở khóa).
        protected override void OnVisibleChanged(EventArgs e)
        {
            base.OnVisibleChanged(e);
            Form owner = Owner;
            if (!Visible && owner != null && !owner.IsDisposed && owner.Visible)
                owner.Activate();
        }

        protected override void OnLocationChanged(EventArgs e)
        {
            base.OnLocationChanged(e);
            if (WindowState == FormWindowState.Normal)
                UpdateMaximizedBounds();
        }

        private int ResizeGrip
        {
            get { return Math.Max(4, (int)Math.Round(6 * Dpi)); }
        }

        /// <summary>
        /// Khi AllowResize ở trạng thái Normal, chừa Padding đúng bằng vùng kéo (6px × DPI) để WM_NCHITTEST
        /// ăn được cả 4 cạnh/góc; khi phóng to hoặc hộp cố định thì giữ Padding 1px cho viền ngoài.
        /// </summary>
        private void UpdateChromePadding()
        {
            int pad = _allowResize && FormBorderStyle == FormBorderStyle.None && WindowState == FormWindowState.Normal
                ? ResizeGrip
                : 1;
            if (Padding.Left == pad && Padding.Top == pad && Padding.Right == pad && Padding.Bottom == pad)
                return;
            Padding = new Padding(pad);
            PerformLayout();
            Invalidate();
        }

        /// <summary>Phóng to đúng vùng làm việc để cửa sổ không viền không che thanh tác vụ Windows.</summary>
        private void UpdateMaximizedBounds()
        {
            if (FormBorderStyle != FormBorderStyle.None)
                return;
            Rectangle area = Screen.FromControl(this).WorkingArea;
            MaximizedBounds = new Rectangle(area.X, area.Y, area.Width, area.Height);
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == WM_NCHITTEST && AllowResize && FormBorderStyle == FormBorderStyle.None
                && WindowState == FormWindowState.Normal)
            {
                int hit = HitResizeEdge(m.LParam);
                if (hit != 0)
                {
                    m.Result = (IntPtr)hit;
                    return;
                }
            }
            base.WndProc(ref m);
        }

        private int HitResizeEdge(IntPtr lParam)
        {
            int x = unchecked((short)((long)lParam & 0xFFFF));
            int y = unchecked((short)(((long)lParam >> 16) & 0xFFFF));
            Point p = PointToClient(new Point(x, y));
            int grip = ResizeGrip;
            bool left = p.X <= grip;
            bool right = p.X >= ClientSize.Width - grip;
            bool top = p.Y <= grip;
            bool bottom = p.Y >= ClientSize.Height - grip;
            return top && left ? HTTOPLEFT
                : top && right ? HTTOPRIGHT
                : bottom && left ? HTBOTTOMLEFT
                : bottom && right ? HTBOTTOMRIGHT
                : left ? HTLEFT
                : right ? HTRIGHT
                : top ? HTTOP
                : bottom ? HTBOTTOM
                : 0;
        }

        internal static string ToUpperVi(string text)
        {
            return string.IsNullOrEmpty(text) ? "" : text.ToUpper(ViCulture);
        }

        /// <summary>Thanh tiêu đề tự vẽ: nền chuyển sắc dọc Primary, chữ hoa vi-VN Bold 12pt, nút X bo góc, kéo di chuyển.</summary>
        private sealed class TitleHeaderPanel : Panel
        {
            [DllImport("user32.dll")]
            private static extern bool ReleaseCapture();

            [DllImport("user32.dll")]
            private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

            private const int WM_NCLBUTTONDOWN = 0xA1;
            private const int HTCAPTION = 2;

            private readonly Font _titleFont;
            private string _titleText = "";
            private bool _hoverClose;
            private bool _downClose;

            public TitleHeaderPanel()
            {
                SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint
                    | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
                Dock = DockStyle.Top;
                Tag = "header";
                _titleFont = AppFonts.Bold(12f);
                Font = _titleFont;
            }

            public string TitleText
            {
                get { return _titleText; }
                set
                {
                    string next = value ?? "";
                    if (_titleText == next)
                        return;
                    _titleText = next;
                    Invalidate();
                }
            }

            private float ScaleFactor
            {
                get { return DeviceDpi / 96f; }
            }

            private bool IsCloseVisible()
            {
                Form f = FindForm();
                return f == null || f.ControlBox;
            }

            private Rectangle CloseRect()
            {
                float s = ScaleFactor;
                int size = (int)Math.Round(28 * s);
                int pad = (int)Math.Round(8 * s);
                return new Rectangle(Width - size - pad, (Height - size) / 2, size, size);
            }

            protected override void WndProc(ref Message m)
            {
                if (m.Msg == WM_NCHITTEST)
                {
                    var dlg = FindForm() as ThemedDialog;
                    if (dlg != null && dlg.AllowResize && dlg.FormBorderStyle == FormBorderStyle.None
                        && dlg.WindowState == FormWindowState.Normal)
                    {
                        int hit = dlg.HitResizeEdge(m.LParam);
                        if (hit != 0)
                        {
                            // Chừa nút X để bấm đóng không bị nhầm thành kéo góc phải trên.
                            int sx = unchecked((short)((long)m.LParam & 0xFFFF));
                            int sy = unchecked((short)(((long)m.LParam >> 16) & 0xFFFF));
                            Point local = PointToClient(new Point(sx, sy));
                            if (!IsCloseVisible() || !CloseRect().Contains(local))
                            {
                                m.Result = (IntPtr)HTTRANSPARENT;
                                return;
                            }
                        }
                    }
                }
                base.WndProc(ref m);
            }

            protected override void OnMouseMove(MouseEventArgs e)
            {
                base.OnMouseMove(e);
                bool hover = IsCloseVisible() && CloseRect().Contains(e.Location);
                if (hover != _hoverClose)
                {
                    _hoverClose = hover;
                    Cursor = hover ? Cursors.Hand : Cursors.Default;
                    Invalidate();
                }
            }

            protected override void OnMouseLeave(EventArgs e)
            {
                base.OnMouseLeave(e);
                _hoverClose = false;
                _downClose = false;
                Cursor = Cursors.Default;
                Invalidate();
            }

            protected override void OnMouseDown(MouseEventArgs e)
            {
                base.OnMouseDown(e);
                if (e.Button != MouseButtons.Left)
                    return;
                if (IsCloseVisible() && CloseRect().Contains(e.Location))
                {
                    _downClose = true;
                    return;
                }
                Form form = FindForm();
                if (form == null || e.Clicks > 1)
                    return;
                ReleaseCapture();
                SendMessage(form.Handle, WM_NCLBUTTONDOWN, (IntPtr)HTCAPTION, IntPtr.Zero);
            }

            protected override void OnMouseDoubleClick(MouseEventArgs e)
            {
                base.OnMouseDoubleClick(e);
                if (e.Button != MouseButtons.Left)
                    return;
                if (IsCloseVisible() && CloseRect().Contains(e.Location))
                    return;
                var dlg = FindForm() as ThemedDialog;
                if (dlg == null || !dlg.AllowResize || !dlg.MaximizeBox)
                    return;
                dlg.UpdateMaximizedBounds();
                dlg.WindowState = dlg.WindowState == FormWindowState.Maximized
                    ? FormWindowState.Normal
                    : FormWindowState.Maximized;
            }

            protected override void OnMouseUp(MouseEventArgs e)
            {
                base.OnMouseUp(e);
                bool wasDown = _downClose;
                _downClose = false;
                if (e.Button != MouseButtons.Left || !wasDown)
                    return;
                if (IsCloseVisible() && CloseRect().Contains(e.Location))
                {
                    Form form = FindForm();
                    if (form != null)
                        form.Close();
                }
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                Graphics g = e.Graphics;
                ThemeTokens t = ThemeManager.Current;
                float s = ScaleFactor;
                int w = Math.Max(1, Width);
                int h = Math.Max(1, Height);

                Color top = Draw.Lighten(t.Primary, 0.15f);
                using (var brush = new LinearGradientBrush(new Rectangle(0, 0, w, h), top, t.Primary, LinearGradientMode.Vertical))
                    g.FillRectangle(brush, 0, 0, w, h);

                bool showClose = IsCloseVisible();
                Rectangle closeRect = showClose ? CloseRect() : Rectangle.Empty;
                int padX = (int)Math.Round(14 * s);
                int textRight = showClose ? closeRect.Left - (int)Math.Round(8 * s) : w - padX;
                if (textRight > padX)
                {
                    var textRect = new Rectangle(padX, 0, textRight - padX, h);
                    const TextFormatFlags flags = TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine
                        | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.Left;
                    TextRenderer.DrawText(g, _titleText, Font, textRect, t.OnPrimary, flags);
                }

                if (showClose)
                {
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    var rf = new RectangleF(closeRect.X + 0.5f, closeRect.Y + 0.5f, closeRect.Width - 1f, closeRect.Height - 1f);
                    using (GraphicsPath path = Draw.Rounded(rf, 5f * s))
                    {
                        if (_hoverClose)
                            using (var hb = new SolidBrush(Draw.Mix(t.Primary, t.OnPrimary, 0.16f)))
                                g.FillPath(hb, path);
                        using (var border = new Pen(Draw.Mix(t.Primary, t.OnPrimary, 0.47f), Math.Max(1f, s)))
                            g.DrawPath(border, path);
                    }
                    float inset = 8f * s;
                    using (var xp = new Pen(t.OnPrimary, Math.Max(1.5f, 1.6f * s)))
                    {
                        xp.StartCap = LineCap.Round;
                        xp.EndCap = LineCap.Round;
                        g.DrawLine(xp, closeRect.Left + inset, closeRect.Top + inset, closeRect.Right - inset, closeRect.Bottom - inset);
                        g.DrawLine(xp, closeRect.Right - inset, closeRect.Top + inset, closeRect.Left + inset, closeRect.Bottom - inset);
                    }
                }
            }

            protected override void Dispose(bool disposing)
            {
                if (disposing)
                    _titleFont.Dispose();
                base.Dispose(disposing);
            }
        }

        /// <summary>Dải mô tả dưới thanh tiêu đề: nền Surface, icon 24px tùy chọn, chữ 11pt, đường kẻ 1px t.Border bên dưới.</summary>
        private sealed class SubtitleStripPanel : Panel
        {
            private readonly Font _font;
            private string _text = "";
            private Image _icon;

            public SubtitleStripPanel()
            {
                SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint
                    | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
                Dock = DockStyle.Top;
                Tag = "surface";
                _font = AppFonts.Body(11f);
                Font = _font;
            }

            public string SubtitleText
            {
                get { return _text; }
                set
                {
                    string next = value ?? "";
                    if (_text == next)
                        return;
                    _text = next;
                    Invalidate();
                }
            }

            /// <summary>Ảnh dùng chung từ IconCatalog; panel không sở hữu và không Dispose.</summary>
            public Image IconImage
            {
                get { return _icon; }
                set
                {
                    if (ReferenceEquals(_icon, value))
                        return;
                    _icon = value;
                    Invalidate();
                }
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                Graphics g = e.Graphics;
                ThemeTokens t = ThemeManager.Current;
                float s = DeviceDpi / 96f;
                int w = Math.Max(1, Width);
                int h = Math.Max(1, Height);

                g.Clear(t.Surface);
                int x = (int)Math.Round(14 * s);
                if (_icon != null)
                {
                    int iconPx = (int)Math.Round(24 * s);
                    int iy = Math.Max(0, (h - 1 - iconPx) / 2);
                    InterpolationMode old = g.InterpolationMode;
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    g.DrawImage(_icon, new Rectangle(x, iy, iconPx, iconPx));
                    g.InterpolationMode = old;
                    x += iconPx + (int)Math.Round(8 * s);
                }

                int padRight = (int)Math.Round(12 * s);
                if (w - x - padRight > 0 && !string.IsNullOrEmpty(_text))
                {
                    var textRect = new Rectangle(x, 0, w - x - padRight, Math.Max(1, h - 1));
                    const TextFormatFlags flags = TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine
                        | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.Left;
                    TextRenderer.DrawText(g, _text, Font, textRect, t.Text, flags);
                }

                using (var border = new Pen(t.Border, 1f))
                    g.DrawLine(border, 0, h - 1, w, h - 1);
            }

            protected override void Dispose(bool disposing)
            {
                if (disposing)
                    _font.Dispose();
                base.Dispose(disposing);
            }
        }
    }
}
