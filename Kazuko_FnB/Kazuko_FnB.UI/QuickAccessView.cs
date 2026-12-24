using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Services;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Controls;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Infrastructure;
using Kazuko_FnB.Data;

namespace Kazuko_FnB.UI
{
    /// <summary>Màn "Truy cập nhanh chức năng": các thẻ theo nhóm menu, tự xếp 1 đến 4 cột theo chiều rộng.</summary>
    internal sealed class QuickAccessView : Panel
    {
        private readonly List<QuickAccessCard> _cards = new List<QuickAccessCard>();
        private readonly QuickAccessStatsLoader _statsLoader;
        private readonly Image _banner = BrandLogo.Banner;
        private Bitmap _bannerCache;
        private Rectangle _bannerBase;      // vị trí banner (chưa cộng độ lệch cuộn)
        private Color _bannerBorderColor = Color.Empty;
        private int _lastContentHeight = -1;

        public event EventHandler<MenuNode> ItemClicked;

        public QuickAccessView(IEnumerable<QuickGroup> groups, IEnumerable<MenuNode> menuRoots = null)
        {
            AutoScroll = true;
            DoubleBuffered = true;


            Controls.Add(_notice);
            foreach (QuickGroup g in groups)
            {
                var card = new QuickAccessCard { Title = g.Title, Glyph = g.Glyph, Columns = g.Columns };
                card.SetItems(g.Items);
                card.ItemClicked += delegate (object sender, MenuNode node)
                {
                    EventHandler<MenuNode> h = ItemClicked;
                    if (h != null)
                        h(this, node);
                };
                _cards.Add(card);
                Controls.Add(card);
            }
            // Ô thống kê cuối trang (docs/specs/o-thong-ke-trang-chu/): "—" tới khi tải xong lần đầu.
            foreach (string[] def in StatDefs)
            {
                var tile = new StatTile { Caption = def[0], Icon = IconCatalog.Named(def[1]) };
                tile.Click += delegate (object sender, EventArgs e)
                {
                    var node = ((StatTile)sender).Target as MenuNode;
                    EventHandler<MenuNode> h = ItemClicked;
                    if (node != null && h != null)
                        h(this, node);
                };
                _tiles.Add(tile);
                Controls.Add(tile);
            }
            if (menuRoots != null)
                LinkTiles(menuRoots);
            ApplyTheme(ThemeManager.Current);
            _statsLoader = new QuickAccessStatsLoader(this, ShowStats);
        }

        private const int TileRevenue = 0, TileOrders = 1, TileTables = 2, TileLowStock = 3, TileDebt = 4;

        // Chú thích, icon, chức năng mở khi bấm ô (tên mục menu; Chiến yêu cầu 13/12/2026).
        private static readonly string[][] StatDefs =
        {
            new[] { "Doanh thu hôm nay", "bar_chart", "Thống kê doanh thu" },
            new[] { "Số đơn hôm nay", "todo_list", "Quản lý bán hàng" },
            new[] { "Bàn đang phục vụ", "grid", "Sử dụng dịch vụ" },
            new[] { "Tồn kho sắp hết", "package", "Tồn kho" },
            new[] { "Công nợ phải thu", "debt", "Công nợ khách hàng" }
        };

        /// <summary>Gắn mỗi ô số liệu với mục menu cùng tên (chỉ mục người dùng có quyền nằm trong cây menu).</summary>
        private void LinkTiles(IEnumerable<MenuNode> roots)
        {
            for (int i = 0; i < _tiles.Count && i < StatDefs.Length; i++)
                _tiles[i].Target = FindByTitle(roots, StatDefs[i][2]);
        }

        private static MenuNode FindByTitle(IEnumerable<MenuNode> nodes, string title)
        {
            foreach (MenuNode n in nodes)
            {
                if (n.Children.Count == 0 && !n.IsSeparator
                    && string.Equals((n.Title ?? "").Trim(), title, StringComparison.OrdinalIgnoreCase))
                    return n;
                MenuNode hit = FindByTitle(n.Children, title);
                if (hit != null)
                    return hit;
            }
            return null;
        }

        private readonly List<StatTile> _tiles = new List<StatTile>();
        private readonly Label _notice = new Label { Visible = false, UseMnemonic = false, TextAlign = ContentAlignment.MiddleCenter };

        /// <summary>Dải nhắc hạn key trên cùng Trang chủ (theo-kivaro/giao-dien.md §5); null thì ẩn.</summary>
        internal void SetNotice(string text)
        {
            if (string.Equals(_notice.Text, text ?? "", StringComparison.Ordinal))
                return;
            _notice.Text = text ?? "";
            _notice.Visible = _notice.Text.Length > 0;
            PerformLayout();
        }

        /// <summary>Gán số liệu vào 5 ô (giao-dien.md); giá trị null hiện "—".</summary>
        internal void ShowStats(HomeStats stats)
        {
            if (stats == null)
                return;
            _tiles[TileRevenue].Value = stats.Revenue.HasValue ? BusinessResultCalculator.FormatMoney(stats.Revenue.Value) + " VND" : null;
            _tiles[TileOrders].Value = stats.OrderCount.HasValue ? stats.OrderCount.Value.ToString("n0", ViCulture) + " đơn" : null;
            _tiles[TileTables].Value = stats.ServingTables.HasValue && stats.TotalTables.HasValue
                ? stats.ServingTables.Value.ToString("n0", ViCulture) + " / " + stats.TotalTables.Value.ToString("n0", ViCulture) + " bàn"
                : null;
            _tiles[TileLowStock].Value = stats.LowStockCount.HasValue ? stats.LowStockCount.Value.ToString("n0", ViCulture) + " mặt hàng" : null;
            _tiles[TileDebt].Value = stats.CustomerDebt.HasValue ? BusinessResultCalculator.FormatMoney(stats.CustomerDebt.Value) + " VND" : null;
            if (stats.NoStore)
            {
                // Chiến chốt 12/12 (M4): ghi rõ lý do thay vì "—" khi phiên chưa gắn cửa hàng (bộ cài mới luôn vậy).
                const string noStore = "Chưa gắn cửa hàng";
                _tiles[TileRevenue].Value = noStore;
                _tiles[TileOrders].Value = noStore;
                _tiles[TileLowStock].Value = noStore;
            }
        }

        private static readonly System.Globalization.CultureInfo ViCulture = new System.Globalization.CultureInfo("vi-VN");

        private float S
        {
            get { return DeviceDpi / 96f; }
        }

        /// <summary>Gán số huy hiệu đỏ trên tiêu đề thẻ có tên khớp (0 để ẩn).</summary>
        internal void SetCardBadge(string groupTitle, int count)
        {
            foreach (QuickAccessCard c in _cards)
            {
                if (string.Equals(c.Title, groupTitle, StringComparison.Ordinal))
                {
                    if (c.BadgeCount != count)
                    {
                        c.BadgeCount = count;
                        c.Invalidate();
                    }
                    break;
                }
            }
        }

        public void ApplyTheme(ThemeTokens t)
        {
            ApplyTheme(t, t.Background);
        }

        public void ApplyTheme(ThemeTokens t, Color page)
        {
            Color white = Draw.Lighten(t.Surface, 1f);
            Color cardBorder = Draw.Mix(t.Border, t.Primary, 0.22f);
            Color rowFill = Draw.Mix(white, t.Neutral, 0.04f);
            Color rowBorder = Draw.Mix(Draw.Mix(white, t.Neutral, 0.22f), t.Border, 0.18f);
            Color tileBorder = Draw.Mix(Draw.Mix(white, t.Neutral, 0.20f), t.Border, 0.35f);

            _bannerBorderColor = cardBorder;
            BackColor = page;
            _notice.BackColor = Draw.Mix(white, t.Warning, 0.22f);
            _notice.ForeColor = t.Text;
            foreach (QuickAccessCard c in _cards)
            {
                c.PageColor = page;
                c.SurfaceColor = white;
                c.HeaderColor = t.Primary;
                c.HeaderTextColor = t.OnPrimary;
                c.BorderColor = cardBorder;
                c.PanelBackColor = Draw.Mix(white, t.Primary, 0.07f);
                c.RowColor = rowFill;
                c.RowBorderColor = rowBorder;
                c.RowHoverColor = Draw.Mix(white, t.Primary, 0.10f);
                c.TextColor = t.Text;
                c.AccentColor = t.Primary;
                c.GradientFrom = Draw.GradFrom(t);
                c.GradientTo = Draw.GradTo(t);
                c.BadgeBackColor = t.Danger;
                c.BadgeForeColor = t.OnPrimary;
                c.Invalidate();
            }

            Color[] tones = { t.Success, t.Info, t.RolePrint, t.Danger, t.Warning };
            for (int i = 0; i < _tiles.Count; i++)
            {
                StatTile st = _tiles[i];
                bool isAlert = i == TileLowStock;
                Color tone = tones[i % tones.Length];
                st.PageColor = page;
                st.SurfaceColor = isAlert ? Draw.Mix(white, t.Danger, 0.055f) : white;
                st.BorderColor = isAlert ? Draw.Mix(white, t.Danger, 0.28f) : tileBorder;
                st.IconBackColor = Draw.Mix(white, tone, isAlert ? 0.14f : 0.13f);
                st.CaptionColor = isAlert ? Draw.Mix(t.Text, t.Danger, 0.25f) : t.Text;
                st.ValueColor = isAlert ? t.Danger : t.Primary;
                st.UnitColor = isAlert ? Draw.Mix(t.Text, t.Danger, 0.35f) : t.Text;
                st.AccentFrom = isAlert ? t.Danger : t.Primary;
                st.AccentTo = Draw.GradTo(t);
                st.Invalidate();
            }
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            if (_banner == null || _bannerBase.Width <= 0 || _bannerBase.Height <= 0)
                return;
            float s = S;
            Graphics g = e.Graphics;
            var r = new Rectangle(_bannerBase.X + AutoScrollPosition.X, _bannerBase.Y + AutoScrollPosition.Y,
                _bannerBase.Width, _bannerBase.Height);

            // Banner rất dài: cắt kiểu "cover", giữ phần bên trái (logo và chữ), cắt bớt phần nền vàng bên phải.
            if (_bannerCache == null || _bannerCache.Size != r.Size)
            {
                if (_bannerCache != null)
                    _bannerCache.Dispose();
                _bannerCache = new Bitmap(r.Width, r.Height);
                using (Graphics cg = Graphics.FromImage(_bannerCache))
                {
                    cg.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                    cg.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.HighQuality;
                    float target = r.Width / (float)r.Height;
                    float srcRatio = _banner.Width / (float)_banner.Height;
                    RectangleF src = target < srcRatio
                        ? new RectangleF(0, 0, _banner.Height * target, _banner.Height)
                        : new RectangleF(0, (_banner.Height - _banner.Width / target) / 2f, _banner.Width, _banner.Width / target);
                    cg.DrawImage(_banner, new Rectangle(0, 0, r.Width, r.Height), src.X, src.Y, src.Width, src.Height, GraphicsUnit.Pixel);
                }
            }

            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            var rf = new RectangleF(r.X + 0.6f * s, r.Y + 0.6f * s, r.Width - 1.2f * s, r.Height - 1.2f * s);
            using (var path = Draw.Rounded(rf, 10f * s))
            {
                var oldClip = g.Clip;
                g.SetClip(path, System.Drawing.Drawing2D.CombineMode.Intersect);
                g.DrawImageUnscaled(_bannerCache, r.Location);
                g.Clip = oldClip;
                Color borderCol = _bannerBorderColor.IsEmpty ? Draw.StrongBorder(ThemeManager.Current) : _bannerBorderColor;
                using (var pen = new Pen(borderCol, 1.1f * s))
                    g.DrawPath(pen, path);
            }
        }

        protected override void OnLayout(LayoutEventArgs levent)
        {
            base.OnLayout(levent);
            LayoutCards();
        }

        private void LayoutCards()
        {
            float s = S;
            int pad = (int)(2 * s);
            int gap = (int)(7 * s);
            int width = ClientSize.Width;
            if (width <= 0)
                return;

            int ox = AutoScrollPosition.X, oy = AutoScrollPosition.Y;

            int avail = width - pad * 2;
            int cols = Math.Max(1, Math.Min(4, (avail + gap) / ((int)(290 * s) + gap)));
            cols = Math.Min(cols, Math.Max(1, _cards.Count));
            int cardW = (avail - gap * (cols - 1)) / cols;

            int fitH = Math.Max(0, ClientSize.Height);
            int top0 = (int)(2 * s);
            if (_notice.Text.Length > 0)
            {
                int noticeH = (int)(30 * s);
                _notice.SetBounds(pad + ox, top0 + oy, avail, noticeH);
                top0 += noticeH + gap;
            }

            // Banner (thay cho tiêu đề): cao tối đa ~92px, co lại khi thiếu chỗ.
            float ratio = _banner == null ? 0f : _banner.Width / (float)_banner.Height;
            int bannerMax = _banner == null ? 0 : Math.Min((int)(avail / ratio), (int)(92 * s));
            int bannerMin = _banner == null ? 0 : (int)(52 * s);
            int bannerH = bannerMax;

            // Không cuộn dọc: nén theo từng bậc cho tới khi vừa khung nhìn:
            // 1) hàng trong thẻ  2) banner  3) ô thống kê + khoảng cách  4) hàng trong thẻ thêm nữa  5) ẩn banner.
            float density = 1f, tileScale = 1f;
            int vgap = gap;
            int stage = 1;
            Func<int> measure = delegate
            {
                return PlaceCards(cols, cardW, pad, gap, vgap, tileScale, TopBelowBanner(top0, bannerH, gap), density, 0, 0, false);
            };
            int contentH = measure();
            while (contentH > fitH && stage <= 5)
            {
                switch (stage)
                {
                    case 1:
                        if (density > 0.62f) density -= 0.04f; else stage++;
                        break;
                    case 2:
                        if (bannerH > bannerMin) bannerH = Math.Max(bannerMin, bannerH - (int)(6 * s)); else stage++;
                        break;
                    case 3:
                        if (tileScale > 0.72f) { tileScale -= 0.04f; vgap = Math.Max((int)(4 * s), vgap - (int)(1 * s)); } else stage++;
                        break;
                    case 4:
                        if (density > 0.5f) density -= 0.04f; else stage++;
                        break;
                    default:
                        bannerH = 0;
                        stage++;
                        break;
                }
                contentH = measure();
            }
            var newBase = new Rectangle(pad, top0, avail, bannerH);
            if (newBase != _bannerBase)
            {
                _bannerBase = newBase;
                Invalidate();
            }
            int top = TopBelowBanner(top0, bannerH, gap);
            PlaceCards(cols, cardW, pad, gap, vgap, tileScale, top, density, ox, oy, true);

            // Chỉ cuộn khi nén tối đa vẫn không đủ chỗ.
            int scrollH = contentH > fitH ? contentH : 0;
            if (scrollH != _lastContentHeight)
            {
                _lastContentHeight = scrollH;
                AutoScrollMinSize = new Size(0, scrollH);
            }
        }

        private static int TopBelowBanner(int top0, int bannerH, int gap)
        {
            return bannerH > 0 ? top0 + bannerH + gap : top0;
        }

        private int PlaceCards(int cols, int cardW, int pad, int gap, int vgap, float tileScale, int top, float density, int ox, int oy, bool apply)
        {
            float s = S;
            int avail = Math.Max(0, ClientSize.Width - pad * 2);
            int y = top;
            int i = 0;
            foreach (QuickAccessCard c in _cards)
                c.Density = density;
            while (i < _cards.Count)
            {
                int rowH = 0;
                int n = Math.Min(cols, _cards.Count - i);
                for (int k = 0; k < n; k++)
                    rowH = Math.Max(rowH, _cards[i + k].RequiredHeight(s));
                if (apply)
                {
                    for (int k = 0; k < n; k++)
                    {
                        int cx = pad + k * (cardW + gap);
                        int cw = (k == cols - 1 && cols > 1) ? Math.Max(cardW, pad + avail - cx) : cardW;
                        _cards[i + k].SetBounds(cx + ox, y + oy, cw, rowH);
                    }
                }
                y += rowH + vgap;
                i += n;
            }

            // Hàng ô thống kê nhỏ ở cuối: 5 ô một hàng; màn hẹp thì 3 ô hàng trên, 2 ô hàng dưới (căn trái).
            int tileCols = avail >= (int)(900 * s) ? _tiles.Count : 3;
            int tileRows = (_tiles.Count + tileCols - 1) / tileCols;
            int tileGap = gap;
            int tileH = (int)(68 * s * tileScale);
            if (apply)
            {
                int tw = (avail - tileGap * (tileCols - 1)) / tileCols;
                for (int t = 0; t < _tiles.Count; t++)
                {
                    int row = t / tileCols, col = t % tileCols;
                    int tx = pad + col * (tw + tileGap);
                    int w = (col == tileCols - 1 && tileCols > 1) ? Math.Max(tw, pad + avail - tx) : tw;
                    _tiles[t].SetBounds(tx + ox, y + row * (tileH + tileGap) + oy, w, tileH);
                }
            }
            return y + tileRows * tileH + (tileRows - 1) * tileGap + pad;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                if (_bannerCache != null)
                    _bannerCache.Dispose();
                _statsLoader.Dispose();
            }
            base.Dispose(disposing);
        }
    }

    /// <summary>Nội dung tạm cho chức năng chưa làm: hiện tên chức năng và ghi chú.</summary>
    internal sealed class PlaceholderView : Panel
    {
        private readonly Label _title = new Label();
        private readonly Label _note = new Label();

        public PlaceholderView(string title)
        {
            _title.Text = title;
            _title.Font = AppFonts.Body(18f);
            _title.AutoSize = false;
            _title.TextAlign = ContentAlignment.BottomCenter;
            _note.Text = "Chức năng này sẽ được bổ sung ở các bước sau.";
            _note.Font = AppFonts.Body(11f);
            _note.AutoSize = false;
            _note.TextAlign = ContentAlignment.TopCenter;
            Controls.Add(_title);
            Controls.Add(_note);
            ApplyTheme(ThemeManager.Current);
        }

        public void ApplyTheme(ThemeTokens t)
        {
            ApplyTheme(t, t.Background);
        }

        public void ApplyTheme(ThemeTokens t, Color page)
        {
            BackColor = page;
            _title.BackColor = _note.BackColor = page;
            _title.ForeColor = t.Text;
            _note.ForeColor = t.TextMuted;
        }

        protected override void OnLayout(LayoutEventArgs levent)
        {
            base.OnLayout(levent);
            int h = (int)(60 * DeviceDpi / 96f);
            int mid = ClientSize.Height / 2;
            _title.SetBounds(0, mid - h, ClientSize.Width, h);
            _note.SetBounds(0, mid + 4, ClientSize.Width, h);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _title.Font.Dispose();
                _note.Font.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
