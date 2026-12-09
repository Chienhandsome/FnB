using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using Kazuko_FnB.Services.CustomerDisplay;
using Kazuko_FnB.Theme;

namespace Kazuko_FnB.UI.CustomerDisplay
{
    /// <summary>
    /// Tính toán vùng bố cục tỷ lệ theo kích thước màn hình và vẽ khung/ảnh nền cho <see cref="CustomerDisplayForm"/>.
    /// </summary>
    internal sealed partial class CustomerDisplayForm
    {
        private sealed class BillLayoutRects
        {
            public Rectangle LeftCard;
            public Rectangle HeaderBar;
            public Rectangle ColsBar;
            public Rectangle ItemsViewport;
            public Rectangle RightCol;
            public Rectangle TotalsCard;
            public Rectangle QrCard;
            public bool HasQr;
        }

        private float ComputeUiScale()
        {
            float sx = Math.Max(0.6f, ClientSize.Width / 1280f);
            float sy = Math.Max(0.6f, ClientSize.Height / 720f);
            return Math.Min(sx, sy);
        }

        private BillLayoutRects ComputeBillLayout(bool hasQr, float u)
        {
            int pad = Math.Max(12, (int)(18 * u));
            int gap = Math.Max(12, (int)(18 * u));
            int w = ClientSize.Width;
            int h = ClientSize.Height;

            int contentW = Math.Max(200, w - pad * 2);
            int contentH = Math.Max(200, h - pad * 2);

            int leftW = (int)(contentW * 0.62f);
            int rightX = pad + leftW + gap;
            int rightW = Math.Max(160, contentW - leftW - gap);

            var leftCard = new Rectangle(pad, pad, leftW, contentH);
            int headerH = Math.Max(52, (int)(74 * u));
            int colsH = Math.Max(32, (int)(44 * u));

            var headerBar = new Rectangle(leftCard.X, leftCard.Y, leftCard.Width, headerH);
            var colsBar = new Rectangle(leftCard.X, headerBar.Bottom, leftCard.Width, colsH);
            var itemsViewport = new Rectangle(
                leftCard.X,
                colsBar.Bottom,
                leftCard.Width,
                Math.Max(40, leftCard.Bottom - colsBar.Bottom - (int)(8 * u)));

            var rightCol = new Rectangle(rightX, pad, rightW, contentH);
            Rectangle totalsCard;
            Rectangle qrCard;

            if (hasQr)
            {
                int qrH = Math.Max(180, (int)(contentH * 0.44f));
                int totalsH = Math.Max(160, contentH - qrH - gap);
                totalsCard = new Rectangle(rightX, pad, rightW, totalsH);
                qrCard = new Rectangle(rightX, totalsCard.Bottom + gap, rightW, Math.Max(120, contentH - totalsH - gap));
            }
            else
            {
                totalsCard = rightCol;
                qrCard = Rectangle.Empty;
            }

            return new BillLayoutRects
            {
                LeftCard = leftCard,
                HeaderBar = headerBar,
                ColsBar = colsBar,
                ItemsViewport = itemsViewport,
                RightCol = rightCol,
                TotalsCard = totalsCard,
                QrCard = qrCard,
                HasQr = hasQr
            };
        }

        private static void FillRoundedCard(Graphics g, Rectangle rect, float radius, Color fill, Color border, float borderWidth)
        {
            if (rect.Width <= 4 || rect.Height <= 4)
                return;
            var rf = new RectangleF(rect.X, rect.Y, rect.Width - 1f, rect.Height - 1f);
            using (GraphicsPath path = Draw.Rounded(rf, radius))
            {
                using (var br = new SolidBrush(fill))
                    g.FillPath(br, path);
                using (var pen = new Pen(border, borderWidth))
                    g.DrawPath(pen, path);
            }
        }

        private static void DrawImageFitted(Graphics g, Image img, Rectangle bounds)
        {
            if (img == null || img.Width <= 0 || img.Height <= 0 || bounds.Width <= 2 || bounds.Height <= 2)
                return;
            float scale = Math.Min((float)bounds.Width / img.Width, (float)bounds.Height / img.Height);
            int dw = Math.Max(1, (int)(img.Width * scale));
            int dh = Math.Max(1, (int)(img.Height * scale));
            int dx = bounds.X + (bounds.Width - dw) / 2;
            int dy = bounds.Y + (bounds.Height - dh) / 2;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.DrawImage(img, new Rectangle(dx, dy, dw, dh));
        }

        private static string BuildContactText(CustomerDisplayStoreInfo store, CustomerDisplayContentOptions content)
        {
            if (store == null || content == null)
                return "";
            string addr = content.ShowAddress ? (store.Address ?? "").Trim() : "";
            string phone = content.ShowPhone ? (store.Phone ?? "").Trim() : "";
            if (addr.Length > 0 && phone.Length > 0)
                return addr + "  ·  " + phone;
            return addr.Length > 0 ? addr : phone;
        }
    }
}
