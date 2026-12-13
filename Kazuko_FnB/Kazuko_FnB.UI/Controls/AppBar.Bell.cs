using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using Kazuko_FnB.Theme;

namespace Kazuko_FnB.UI.Controls
{
    /// <summary>
    /// Nút chuông trên thanh tiêu đề (giữa chip người dùng và Đăng xuất): báo đơn AppFood mới bằng huy hiệu số,
    /// đỏ khi có đơn quá hạn cảnh báo hoặc nền tảng mất kết nối. Thay cho việc nhấp nháy mục menu "AppFood" (Chiến chốt 13/12/2026).
    /// </summary>
    internal partial class AppBar
    {
        private const int HotBell = 4;

        private Rectangle _bellRect;
        private bool _showBell;
        private int _bellCount;
        private bool _bellAlert;
        private string _bellTip = "";
        private Font _bellFont;
        private Font _badgeFont;
        private ToolTip _bellToolTip;

        public event EventHandler BellClicked;

        public bool ShowBell
        {
            get { return _showBell; }
            set
            {
                if (_showBell == value)
                    return;
                _showBell = value;
                ComputeLayout();
                Invalidate();
            }
        }

        /// <summary>Cập nhật số đơn mới, trạng thái cảnh báo (đỏ) và chữ gợi ý khi rê chuột.</summary>
        public void SetBell(int count, bool alert, string tip)
        {
            tip = tip ?? "";
            if (count == _bellCount && alert == _bellAlert && tip == _bellTip)
                return;
            _bellCount = Math.Max(0, count);
            _bellAlert = alert;
            _bellTip = tip;
            if (_hot == HotBell)
                UpdateBellTip(true);
            if (!_bellRect.IsEmpty)
                Invalidate(Rectangle.Inflate(_bellRect, (int)(8 * DpiScale), (int)(8 * DpiScale)));
        }

        /// <summary>Đặt ô chuông bên trái vị trí x (mép trái nút Đăng xuất), trả về mép trái mới.</summary>
        private int LayoutBell(int x, float s)
        {
            if (!_showBell)
            {
                _bellRect = Rectangle.Empty;
                return x;
            }
            int d = (int)(34 * s);
            x -= (int)(10 * s) + d;
            _bellRect = new Rectangle(x, (Height - d) / 2, d, d);
            return x;
        }

        private void PaintBell(Graphics g, float s)
        {
            if (_bellRect.IsEmpty)
                return;
            if (_bellFont == null)
                _bellFont = new Font(Draw.IconFont, 12f);
            if (_badgeFont == null)
                _badgeFont = AppFonts.Bold(7.5f);

            using (GraphicsPath box = Draw.Rounded(_bellRect, 8 * s))
            {
                using (var b = new SolidBrush(Color.FromArgb(_hot == HotBell ? 90 : 46, BarTextColor)))
                    g.FillPath(b, box);
                using (var pen = new Pen(Color.FromArgb(110, BarTextColor), 1.4f * s))
                    g.DrawPath(pen, box);
            }
            // Segoe MDL2 "Ringer" (chuông).
            TextRenderer.DrawText(g, "", _bellFont, _bellRect, BarTextColor,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);

            Color danger = ThemeManager.Current.Danger;
            if (_bellCount > 0)
            {
                string text = _bellCount > 99 ? "99+" : _bellCount.ToString();
                Size ts = TextRenderer.MeasureText(text, _badgeFont, new Size(int.MaxValue, int.MaxValue), TextFormatFlags.NoPadding);
                int bh = (int)(16 * s);
                int bw = Math.Max(bh, ts.Width + (int)(8 * s));
                var badge = new Rectangle(_bellRect.Right - bw + (int)(6 * s), _bellRect.Top - (int)(5 * s), bw, bh);
                // Thường: nền trắng chữ màu thanh; quá hạn / mất kết nối: nền đỏ chữ trắng (spec appfood giao-dien §3).
                Color fill = _bellAlert ? danger : BarTextColor;
                Color fore = _bellAlert ? Color.White : BarColor;
                using (GraphicsPath pill = Draw.Rounded(badge, bh / 2f))
                {
                    using (var b = new SolidBrush(fill))
                        g.FillPath(b, pill);
                    using (var pen = new Pen(BarColor, 1.2f * s))
                        g.DrawPath(pen, pill);
                }
                TextRenderer.DrawText(g, text, _badgeFont, badge, fore,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);
            }
            else if (_bellAlert)
            {
                int dot = (int)(10 * s);
                var r = new Rectangle(_bellRect.Right - dot + (int)(3 * s), _bellRect.Top - (int)(3 * s), dot, dot);
                using (var b = new SolidBrush(danger))
                    g.FillEllipse(b, r);
                using (var pen = new Pen(BarColor, 1.2f * s))
                    g.DrawEllipse(pen, r);
            }
        }

        private void UpdateBellTip(bool hot)
        {
            if (_bellToolTip == null)
            {
                if (!hot)
                    return;
                _bellToolTip = new ToolTip { InitialDelay = 300, ShowAlways = true };
            }
            _bellToolTip.SetToolTip(this, hot ? _bellTip : "");
        }

        private void RaiseBellClicked()
        {
            EventHandler h = BellClicked;
            if (h != null)
                h(this, EventArgs.Empty);
        }

        private void DisposeBell()
        {
            if (_bellFont != null)
                _bellFont.Dispose();
            if (_badgeFont != null)
                _badgeFont.Dispose();
            if (_bellToolTip != null)
                _bellToolTip.Dispose();
        }
    }
}
