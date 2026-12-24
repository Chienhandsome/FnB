using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Controls;

namespace Kazuko_FnB.UI
{
    /// <summary>
    /// Bố cục và phần vẽ của màn đăng nhập, theo mẫu chung các app Kivaro: khung mờ gọn bên phải, từ trên xuống là
    /// logo, khẩu hiệu, hai nút chọn trang, ô nhập, nút Đăng nhập hệ thống, nút Thoát.
    /// </summary>
    internal sealed partial class LoginForm
    {
        // Số đo ở 96 DPI.
        private const int CardWidth = 372;
        private const int CardPad = 24;
        private const int HeaderHeight = 158;     // logo + khẩu hiệu + gạch + hai nút chọn trang
        private const int LoginPageHeight = 330;
        private const int DbPageHeight = 304;
        private const int ServerRowHeight = 70;   // hàng IP / Cổng khi chọn máy chủ
        private const int FooterHeight = 20;

        /// <summary>Nền và khung đã vẽ sẵn: các nhãn nền trong chép lại từ đây nên không phải làm mờ mỗi lần vẽ.</summary>
        private Bitmap _scene;
        private Rectangle _sceneCard;
        private ThemeTokens _sceneTheme;

        protected override void OnLayout(LayoutEventArgs levent)
        {
            base.OnLayout(levent);
            LayoutAll();
        }

        private void LayoutAll()
        {
            float s = S;
            int W = ClientSize.Width, H = ClientSize.Height;
            if (W <= 0 || H <= 0 || _pageLogin.Parent == null) // BaseForm gọi xếp trước khi dựng xong các ô
                return;

            int marqueeH = (int)(34 * s);
            _marquee.SetBounds(0, H - marqueeH, W, marqueeH);

            // Hai trang cao bằng nhau ở chế độ máy này để khung không nhảy khi đổi trang.
            int page = LoginPageHeight;
            if (_tab != 0 && _rbServer.Checked)
                page = Math.Max(page, DbPageHeight + ServerRowHeight);
            int cardW = (int)(CardWidth * s);
            int cardH = (int)((CardPad + HeaderHeight + page + CardPad / 2) * s);
            int x = Math.Max((int)(16 * s), W - cardW - Math.Max((int)(32 * s), (int)(W * 0.045)));
            int y = Math.Max((int)(12 * s), (H - marqueeH - cardH) / 2);
            _card = new Rectangle(x, y, cardW, cardH);

            int pad = (int)(CardPad * s), gap = (int)(10 * s);
            int cx = x + pad, cw = cardW - pad * 2;
            int tabH = (int)(38 * s), tabW = (cw - gap) / 2;
            int pageTop = y + pad + (int)(HeaderHeight * s);
            int tabTop = pageTop - tabH - (int)(12 * s);
            _tabLogin.SetBounds(cx, tabTop, tabW, tabH);
            _tabDb.SetBounds(cx + cw - tabW, tabTop, tabW, tabH);
            int pageH = (int)(page * s);
            foreach (Panel p in new[] { _pageLogin, _pageDb })
                p.SetBounds(cx, pageTop, cw, pageH - (int)(FooterHeight * s));
            _version.SetBounds(cx, pageTop + pageH - (int)(FooterHeight * s), cw, (int)(FooterHeight * s));

            LayoutLoginPage(cw, s);
            LayoutDbPage(cw, s);
            foreach (FlatButton b in new[] { _tabLogin, _tabDb, _btnLogin, _btnExit, _btnCreate, _btnPick, _btnConnect })
                b.Radius = (int)(6 * s);

            if (EnsureScene())
                ApplySurfaces();
            Invalidate();
        }

        private void LayoutLoginPage(int cw, float s)
        {
            int label = (int)(20 * s), box = (int)(42 * s), py = 0;
            _lblUser.SetBounds(0, py, cw, label); py += (int)(24 * s);
            _user.SetBounds(0, py, cw, box); py += (int)(50 * s);
            _lblPass.SetBounds(0, py, cw, label); py += (int)(24 * s);
            _pass.SetBounds(0, py, cw, box); py += (int)(50 * s);
            _remember.Location = new Point(0, py);
            _auto.Location = new Point(cw - _auto.PreferredSize.Width, py);
            py += (int)(34 * s);
            _btnLogin.SetBounds(0, py, cw, (int)(44 * s)); py += (int)(52 * s);
            _btnExit.SetBounds(0, py, cw, (int)(40 * s)); py += (int)(44 * s);
            _error.SetBounds(0, py, cw, (int)((LoginPageHeight - FooterHeight) * s) - py);
        }

        /// <summary>Kết nối → [IP/Cổng] → đường dẫn → tài khoản/mật khẩu Firebird → dòng trạng thái → hàng nút.</summary>
        private void LayoutDbPage(int cw, float s)
        {
            int label = (int)(20 * s), box = (int)(42 * s), gap = (int)(10 * s), py = 0;
            _lblConn.SetBounds(0, py, cw, label); py += (int)(24 * s);
            _rbLocal.Location = new Point(0, py);
            _rbServer.Location = new Point(cw - _rbServer.PreferredSize.Width, py);
            py += (int)(34 * s);
            if (_rbServer.Checked)
            {
                int hostW = (int)(cw * 0.62);
                _lblHost.SetBounds(0, py, hostW, label);
                _lblPort.SetBounds(hostW + gap, py, cw - hostW - gap, label);
                _host.SetBounds(0, py + (int)(22 * s), hostW, box);
                _port.SetBounds(hostW + gap, py + (int)(22 * s), cw - hostW - gap, box);
                py += (int)(ServerRowHeight * s);
            }
            _dbPath.SetBounds(0, py, cw, box); py += (int)(48 * s);

            // Cột mật khẩu rộng hơn một chút để không cắt dấu chấm khi mật khẩu dài.
            int colW = (int)((cw - gap) * 0.46);
            _lblFbUser.SetBounds(0, py, colW, label);
            _lblFbPass.SetBounds(colW + gap, py, cw - colW - gap, label);
            py += (int)(24 * s);
            _fbUser.SetBounds(0, py, colW, box);
            _fbPass.SetBounds(colW + gap, py, cw - colW - gap, box);
            py += (int)(48 * s);

            _dbStatus.SetBounds(0, py, cw, (int)(52 * s)); py += (int)(56 * s);
            int bw = (cw - gap * 2) / 3, bh = (int)(42 * s);
            _btnCreate.SetBounds(0, py, bw, bh);
            _btnPick.SetBounds(bw + gap, py, bw, bh);
            _btnConnect.SetBounds((bw + gap) * 2, py, cw - (bw + gap) * 2, bh);
        }

        // ------------------------------------------------------------------ theme

        protected override void ApplyFormTheme()
        {
            ThemeTokens t = ThemeManager.Current;
            _marquee.FillColor = t.Primary;
            _marquee.TextColor = t.OnPrimary;
            _marquee.Invalidate();

            foreach (Control c in new Control[] { _version, _pageLogin, _pageDb, _error, _dbStatus })
                c.BackColor = Color.Transparent;
            _version.ForeColor = t.Text;
            _error.ForeColor = t.Danger;
            foreach (Label l in new[] { _lblUser, _lblPass, _lblConn, _lblHost, _lblPort, _lblFbUser, _lblFbPass })
            {
                l.BackColor = Color.Transparent;
                l.ForeColor = t.Text;
            }
            _remember.ForeColor = _auto.ForeColor = t.Text;
            foreach (RadioButton rb in new[] { _rbLocal, _rbServer })
                rb.ForeColor = rb.Enabled ? t.Text : t.TextMuted;

            foreach (FlatButton b in new[] { _btnLogin, _btnCreate, _btnConnect, _tab == 0 ? _tabLogin : _tabDb })
                SetButtonColors(b, t.Primary, t.OnPrimary, Color.Empty);
            foreach (FlatButton b in new[] { _btnExit, _tab == 0 ? _tabDb : _tabLogin })
                SetButtonColors(b, t.Surface, t.Text, StrongBorder(t));
            SetButtonColors(_btnPick, Draw.Darken(t.Primary, 0.6f), t.OnPrimary, Color.Empty);

            EnsureScene();
            ApplySurfaces();
            Invalidate(true);
        }

        private static void SetButtonColors(FlatButton b, Color fill, Color text, Color border)
        {
            b.FillColor = fill;
            b.TextColor = text;
            b.BorderColor = border;
        }

        /// <summary>Ô nhập và nút tự tô góc bằng một màu đặc: lấy đúng màu khung tại chỗ đó để không lộ góc.</summary>
        private void ApplySurfaces()
        {
            ThemeTokens t = ThemeManager.Current;
            Color border = StrongBorder(t);
            foreach (InputBox box in new[] { _user, _pass, _dbPath, _host, _port, _fbUser, _fbPass })
                ThemeApplier.ApplyInput(box, t, SceneColorAt(box), border);
            foreach (FlatButton b in new[] { _tabLogin, _tabDb, _btnLogin, _btnExit, _btnCreate, _btnPick, _btnConnect })
            {
                b.SurfaceColor = SceneColorAt(b);
                b.Invalidate();
            }
            foreach (Control c in new Control[] { _remember, _auto, _rbLocal, _rbServer })
                c.BackColor = SceneColorAt(c);
        }

        /// <summary>Viền đậm (sếp yêu cầu): đậm hơn màu Border của theme.</summary>
        private static Color StrongBorder(ThemeTokens t)
        {
            return Draw.Mix(t.Border, t.Text, 0.38f);
        }

        // ------------------------------------------------------------------ vẽ nền + khung

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            EnsureScene();
            if (_scene != null)
                e.Graphics.DrawImage(_scene, new Rectangle(Point.Empty, _scene.Size));
        }

        /// <summary>Vẽ lại nền và khung khi đổi cỡ, đổi chỗ khung hoặc đổi theme. Trả true nếu vừa vẽ lại.</summary>
        private bool EnsureScene()
        {
            Size size = ClientSize;
            ThemeTokens t = ThemeManager.Current;
            if (size.Width <= 0 || size.Height <= 0 || _card.Width <= 0)
                return false;
            if (_scene != null && _scene.Size == size && _sceneCard == _card && ReferenceEquals(_sceneTheme, t))
                return false;
            if (_scene != null)
                _scene.Dispose();
            _scene = new Bitmap(size.Width, size.Height, PixelFormat.Format24bppRgb); // không có kênh trong suốt: chữ TextRenderer mới nét
            _sceneCard = _card;
            _sceneTheme = t;
            using (Graphics g = Graphics.FromImage(_scene))
            {
                PaintBackdrop(g, t);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                FrostedCard.Paint(g, _scene, _card, 14 * S, S, t.Surface);
                PaintCardHeader(g, t, S);
            }
            return true;
        }

        private Color SceneColorAt(Control c)
        {
            if (_scene == null)
                return ThemeManager.Current.Surface;
            Point p = c.Parent == this ? c.Location : new Point(c.Parent.Left + c.Left, c.Parent.Top + c.Top);
            int right = p.X + c.Width - 1, bottom = p.Y + c.Height - 1;
            Color top = Draw.Mix(ScenePixel(p.X, p.Y), ScenePixel(right, p.Y), 0.5f);
            return Draw.Mix(top, Draw.Mix(ScenePixel(p.X, bottom), ScenePixel(right, bottom), 0.5f), 0.5f);
        }

        private Color ScenePixel(int x, int y)
        {
            return _scene.GetPixel(Math.Max(0, Math.Min(_scene.Width - 1, x)), Math.Max(0, Math.Min(_scene.Height - 1, y)));
        }

        private void PaintBackdrop(Graphics g, ThemeTokens t)
        {
            // Chừa dải chữ chạy ở đáy: ảnh nền chỉ vẽ phía trên dải, không bị dải đè lên.
            var area = new Rectangle(0, 0, ClientSize.Width, Math.Max(1, ClientSize.Height - _marquee.Height));
            if (_background == null)
            {
                using (var back = new SolidBrush(t.Primary))
                    g.FillRectangle(back, area);
                PaintBrand(g, area, S);
                return;
            }
            // Ảnh 4K: thu sẵn đúng kích thước cửa sổ một lần, các lần vẽ sau chỉ chép lại.
            if (_bgCache == null || _bgCache.Size != area.Size)
            {
                if (_bgCache != null)
                    _bgCache.Dispose();
                _bgCache = new Bitmap(area.Width, area.Height);
                using (Graphics cg = Graphics.FromImage(_bgCache))
                    DrawFitWithBlur(cg, _background, new Rectangle(Point.Empty, _bgCache.Size));
            }
            g.DrawImage(_bgCache, area);
        }

        private void PaintCardHeader(Graphics g, ThemeTokens t, float s)
        {
            int top = _card.Top + (int)(16 * s);
            Image logo = t.Surface.GetBrightness() > 0.5f ? BrandLogo.Full : BrandLogo.White;
            if (logo != null)
            {
                int h = (int)(62 * s), w = (int)(h * logo.Width / (float)logo.Height);
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.DrawImage(logo, new Rectangle(_card.Left + (_card.Width - w) / 2, top, w, h));
            }
            // Font thân (Semibold) không có kiểu nghiêng thật, ép nghiêng sẽ nhòe: dùng font thường.
            using (Font light = AppFonts.Light(9.5f))
            using (var italic = new Font(light, FontStyle.Italic))
            using (var ink = new SolidBrush(t.Text))
            using (var center = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            {
                g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                g.DrawString(AppBrand.Slogan, italic, ink, new RectangleF(_card.Left, top + 64 * s, _card.Width, 24 * s), center);
            }
            int pad = (int)(CardPad * s), line = top + (int)(96 * s);
            using (var pen = new Pen(t.Border, s))
                g.DrawLine(pen, _card.Left + pad, line, _card.Right - pad, line);
        }

        /// <summary>Logo trắng và khẩu hiệu ở nửa trái, dùng khi chưa có ảnh nền.</summary>
        private void PaintBrand(Graphics g, Rectangle area, float s)
        {
            var r = new Rectangle((int)(area.Width * 0.08), 0, Math.Max(10, _card.Left - (int)(area.Width * 0.12)), area.Height);
            int middle = area.Top + area.Height / 2;
            Image logo = BrandLogo.White;
            if (logo != null)
            {
                int w = Math.Min(r.Width, (int)(520 * s));
                int h = (int)(w * logo.Height / (float)logo.Width);
                InterpolationMode old = g.InterpolationMode;
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.DrawImage(logo, new Rectangle(r.X, middle - h, w, h));
                g.InterpolationMode = old;
            }
            using (Font f = AppFonts.Bold(18f))
                TextRenderer.DrawText(g, AppBrand.Slogan, f, new Rectangle(r.X + (int)(8 * s), middle + (int)(14 * s), r.Width, (int)(44 * s)),
                    ThemeManager.Current.OnPrimary, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
        }

        /// <summary>
        /// Hiện trọn ảnh nền (vừa chiều cao), phần thừa hai bên lấp bằng chính ảnh đó phóng to và làm mờ,
        /// mép ảnh mờ dần vào nền mờ nên không thấy đường cắt. Vùng quá rộng hoặc quá cao so với ảnh thì phủ kín như cũ.
        /// </summary>
        private static void DrawFitWithBlur(Graphics g, Image img, Rectangle area)
        {
            float areaRatio = area.Width / (float)area.Height;
            float imgRatio = img.Width / (float)img.Height;
            if (areaRatio <= imgRatio || areaRatio > imgRatio * 1.15f)
            {
                DrawCover(g, img, area);
                return;
            }

            // Nền mờ: thu nhỏ rất nhiều rồi phóng lại.
            using (var small = new Bitmap(Math.Max(8, area.Width / 24), Math.Max(8, area.Height / 24)))
            {
                using (Graphics sg = Graphics.FromImage(small))
                    DrawCover(sg, img, new Rectangle(Point.Empty, small.Size));
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                using (var edge = new ImageAttributes())
                {
                    edge.SetWrapMode(WrapMode.TileFlipXY); // không lấy mẫu ra ngoài mép, tránh viền tối
                    g.DrawImage(small, area, 0, 0, small.Width, small.Height, GraphicsUnit.Pixel, edge);
                }
            }

            // Ảnh chính vừa chiều cao, hai mép mờ dần (alpha 0 → 255) để hòa vào nền mờ.
            float scale = area.Height / (float)img.Height;
            int w = (int)Math.Round(img.Width * scale), h = area.Height;
            int x = area.X + (area.Width - w) / 2;
            using (var fit = new Bitmap(w, h, PixelFormat.Format32bppArgb))
            {
                using (Graphics fg = Graphics.FromImage(fit))
                {
                    fg.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    fg.DrawImage(img, new Rectangle(0, 0, w, h));
                }
                int feather = Math.Max(4, Math.Min(48, w / 16));
                var data = fit.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadWrite,
                    PixelFormat.Format32bppArgb);
                try
                {
                    var row = new byte[data.Stride];
                    for (int yy = 0; yy < h; yy++)
                    {
                        IntPtr ptr = data.Scan0 + yy * data.Stride;
                        System.Runtime.InteropServices.Marshal.Copy(ptr, row, 0, data.Stride);
                        for (int xx = 0; xx < feather; xx++)
                        {
                            byte a = (byte)(255 * xx / feather);
                            row[xx * 4 + 3] = a;
                            row[(w - 1 - xx) * 4 + 3] = a;
                        }
                        System.Runtime.InteropServices.Marshal.Copy(row, 0, ptr, data.Stride);
                    }
                }
                finally
                {
                    fit.UnlockBits(data);
                }
                g.DrawImageUnscaled(fit, x, area.Y);
            }
        }

        private static void DrawCover(Graphics g, Image img, Rectangle area)
        {
            float scale = Math.Max(area.Width / (float)img.Width, area.Height / (float)img.Height);
            float w = img.Width * scale, h = img.Height * scale;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.DrawImage(img, area.X + (area.Width - w) / 2, area.Y + (area.Height - h) / 2, w, h);
        }
    }
}
