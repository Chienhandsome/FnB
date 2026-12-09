using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using Kazuko_FnB.Services.CustomerDisplay;
using Kazuko_FnB.Theme;

namespace Kazuko_FnB.UI.CustomerDisplay
{
    /// <summary>
    /// Vẽ 3 trạng thái hiển thị (Chờ / Bill / Cảm ơn) của <see cref="CustomerDisplayForm"/> theo màu ThemeManager.
    /// Không hard-code màu hay tên font.
    /// </summary>
    internal sealed partial class CustomerDisplayForm
    {
        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            ThemeTokens t = ThemeManager.Current ?? BuiltInThemes.Default;
            g.Clear(t.Background);
            g.SmoothingMode = SmoothingMode.AntiAlias;

            if (ClientSize.Width < 100 || ClientSize.Height < 100)
                return;

            CustomerDisplayState st = _state ?? _hub.GetState();
            float u = ComputeUiScale();
            CustomerDisplayMode mode = EffectiveMode();

            if (mode == CustomerDisplayMode.Bill && st.Bill != null)
                PaintBill(g, t, st, u);
            else if (mode == CustomerDisplayMode.ThankYou)
                PaintThanks(g, t, st, u);
            else
                PaintIdle(g, t, st, u);
        }

        private void PaintIdle(Graphics g, ThemeTokens t, CustomerDisplayState st, float u)
        {
            if (TryPaintIdleSlideshow(g, t, st, u))
                return;

            CustomerDisplayStoreInfo store = st.Store ?? new CustomerDisplayStoreInfo();
            CustomerDisplayContentOptions content = st.Content ?? CustomerDisplayContentOptions.FromSettings(null);
            int pad = (int)(48 * u);
            int maxW = Math.Max(200, ClientSize.Width - pad * 2);

            bool hasLogo = _cachedLogo != null && content.ShowLogo;
            string storeName = content.ShowStoreName ? (store.Name ?? "").Trim() : "";
            string contact = BuildContactText(store, content);
            string greeting = (content.Greeting ?? "").Trim();

            using (var storeFont = new Font(ThemeManager.HeadingFontName, Math.Max(24f, 44f * u), FontStyle.Bold))
            using (var contactFont = new Font(ThemeManager.BodyFontName, Math.Max(13f, 20f * u), FontStyle.Regular))
            using (var greetFont = new Font(ThemeManager.HeadingFontName, Math.Max(18f, 30f * u), FontStyle.Bold))
            {
                int logoH = hasLogo ? (int)(160 * u) : 0;
                int storeH = storeName.Length > 0 ? TextRenderer.MeasureText(g, storeName, storeFont, new Size(maxW, 400), TextFormatFlags.WordBreak | TextFormatFlags.HorizontalCenter).Height : 0;
                int contactH = contact.Length > 0 ? TextRenderer.MeasureText(g, contact, contactFont, new Size(maxW, 200), TextFormatFlags.WordBreak | TextFormatFlags.HorizontalCenter).Height : 0;
                int greetTextH = greeting.Length > 0 ? TextRenderer.MeasureText(g, greeting, greetFont, new Size(maxW - (int)(64 * u), 300), TextFormatFlags.WordBreak | TextFormatFlags.HorizontalCenter).Height : 0;
                int greetBoxH = greeting.Length > 0 ? greetTextH + (int)(36 * u) : 0;

                int gap = (int)(18 * u);
                int totalH = 0;
                if (logoH > 0) totalH += logoH + gap;
                if (storeH > 0) totalH += storeH + gap;
                if (contactH > 0) totalH += contactH + gap;
                if (greetBoxH > 0) totalH += greetBoxH + (int)(12 * u);

                int y = Math.Max(pad, (ClientSize.Height - totalH) / 2);

                if (hasLogo)
                {
                    int logoW = (int)(260 * u);
                    DrawImageFitted(g, _cachedLogo, new Rectangle((ClientSize.Width - logoW) / 2, y, logoW, logoH));
                    y += logoH + gap;
                }
                if (storeH > 0)
                {
                    TextRenderer.DrawText(g, storeName, storeFont, new Rectangle(pad, y, maxW, storeH + 8), t.Primary,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
                    y += storeH + gap;
                }
                if (contactH > 0)
                {
                    TextRenderer.DrawText(g, contact, contactFont, new Rectangle(pad, y, maxW, contactH + 6), t.TextMuted,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
                    y += contactH + gap + (int)(8 * u);
                }
                if (greetBoxH > 0)
                {
                    int boxW = Math.Min(maxW, Math.Max((int)(480 * u), TextRenderer.MeasureText(g, greeting, greetFont).Width + (int)(80 * u)));
                    var box = new Rectangle((ClientSize.Width - boxW) / 2, y, boxW, greetBoxH);
                    FillRoundedCard(g, box, 14f * u, t.Surface, Draw.StrongBorder(t), Math.Max(1.5f, 2f * u));
                    TextRenderer.DrawText(g, greeting, greetFont, Rectangle.Inflate(box, -(int)(20 * u), -(int)(10 * u)), t.Text,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
                }
            }
        }

        private void PaintThanks(Graphics g, ThemeTokens t, CustomerDisplayState st, float u)
        {
            CustomerDisplayContentOptions content = st.Content ?? CustomerDisplayContentOptions.FromSettings(null);
            int pad = (int)(48 * u);
            int maxW = Math.Max(200, ClientSize.Width - pad * 2);

            bool hasLogo = _cachedLogo != null && content.ShowLogo;
            string msg = (content.ThankYouMessage ?? "").Trim();
            string paidLine = "Đã thanh toán: " + (st.PaidAmountText ?? "0");

            using (var msgFont = new Font(ThemeManager.HeadingFontName, Math.Max(22f, 40f * u), FontStyle.Bold))
            using (var paidFont = new Font(ThemeManager.HeadingFontName, Math.Max(18f, 28f * u), FontStyle.Bold))
            {
                int logoH = hasLogo ? (int)(150 * u) : 0;
                int msgH = msg.Length > 0 ? TextRenderer.MeasureText(g, msg, msgFont, new Size(maxW, 400), TextFormatFlags.WordBreak | TextFormatFlags.HorizontalCenter).Height : 0;
                int paidH = TextRenderer.MeasureText(g, paidLine, paidFont).Height + (int)(32 * u);

                int gap = (int)(22 * u);
                int totalH = (logoH > 0 ? logoH + gap : 0) + (msgH > 0 ? msgH + gap : 0) + paidH;
                int y = Math.Max(pad, (ClientSize.Height - totalH) / 2);

                if (hasLogo)
                {
                    int logoW = (int)(240 * u);
                    DrawImageFitted(g, _cachedLogo, new Rectangle((ClientSize.Width - logoW) / 2, y, logoW, logoH));
                    y += logoH + gap;
                }
                if (msgH > 0)
                {
                    TextRenderer.DrawText(g, msg, msgFont, new Rectangle(pad, y, maxW, msgH + 10), t.Primary,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
                    y += msgH + gap;
                }

                int paidW = Math.Min(maxW, Math.Max((int)(420 * u), TextRenderer.MeasureText(g, paidLine, paidFont).Width + (int)(72 * u)));
                var paidBox = new Rectangle((ClientSize.Width - paidW) / 2, y, paidW, paidH);
                FillRoundedCard(g, paidBox, 14f * u, t.Surface, Draw.StrongBorder(t), Math.Max(1.5f, 2f * u));
                TextRenderer.DrawText(g, paidLine, paidFont, paidBox, t.Success,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            }
        }

        private void PaintBill(Graphics g, ThemeTokens t, CustomerDisplayState st, float u)
        {
            CustomerDisplayBillSnapshot bill = st.Bill;
            bool hasQr = _cachedQr != null && bill.VietQr != null;
            BillLayoutRects layout = ComputeBillLayout(hasQr, u);
            float radius = 14f * u;
            Color border = Draw.StrongBorder(t);

            FillRoundedCard(g, layout.LeftCard, radius, t.Surface, border, Math.Max(1.5f, 2f * u));
            PaintBillHeader(g, t, st, layout.HeaderBar, u);
            PaintBillColumnsHeader(g, t, layout.ColsBar, u);
            PaintBillLines(g, t, bill, layout.ItemsViewport, u);

            FillRoundedCard(g, layout.TotalsCard, radius, t.Surface, border, Math.Max(1.5f, 2f * u));
            PaintBillTotals(g, t, bill, layout.TotalsCard, !hasQr, u);

            if (hasQr)
            {
                FillRoundedCard(g, layout.QrCard, radius, t.Surface, border, Math.Max(1.5f, 2f * u));
                PaintBillQr(g, t, bill.VietQr, layout.QrCard, u);
            }
        }

        private void PaintBillHeader(Graphics g, ThemeTokens t, CustomerDisplayState st, Rectangle bar, float u)
        {
            CustomerDisplayStoreInfo store = st.Store ?? new CustomerDisplayStoreInfo();
            CustomerDisplayContentOptions content = st.Content ?? CustomerDisplayContentOptions.FromSettings(null);
            using (var br = new SolidBrush(t.Primary))
                g.FillRectangle(br, bar);

            int padX = (int)(16 * u);
            int curX = bar.X + padX;
            if (_cachedLogo != null && content.ShowLogo)
            {
                int lh = Math.Max(28, bar.Height - (int)(18 * u));
                int lw = (int)(lh * 1.4f);
                var logoBox = new Rectangle(curX, bar.Y + (bar.Height - lh) / 2, lw, lh);
                using (var bg = new SolidBrush(t.Surface))
                    g.FillRectangle(bg, logoBox);
                DrawImageFitted(g, _cachedLogo, Rectangle.Inflate(logoBox, -2, -2));
                curX = logoBox.Right + (int)(12 * u);
            }

            string tableTitle = (st.Bill != null ? st.Bill.TableTitle : "") ?? "";
            int tableW = 0;
            using (var tableFont = new Font(ThemeManager.HeadingFontName, Math.Max(13f, 18f * u), FontStyle.Bold))
            {
                if (tableTitle.Length > 0)
                {
                    tableW = Math.Min(bar.Width / 2, TextRenderer.MeasureText(g, tableTitle, tableFont).Width + (int)(28 * u));
                    int th = Math.Max(30, bar.Height - (int)(24 * u));
                    var badge = new Rectangle(bar.Right - padX - tableW, bar.Y + (bar.Height - th) / 2, tableW, th);
                    FillRoundedCard(g, badge, 8f * u, Draw.Mix(t.Primary, t.OnPrimary, 0.18f), Draw.Mix(t.Primary, t.OnPrimary, 0.35f), 1f);
                    TextRenderer.DrawText(g, tableTitle, tableFont, badge, t.OnPrimary,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                }
            }

            int brandW = Math.Max(60, (bar.Right - padX - tableW - (int)(12 * u)) - curX);
            string storeName = content.ShowStoreName ? (store.Name ?? "").Trim() : "";
            string contact = BuildContactText(store, content);

            using (var nameFont = new Font(ThemeManager.HeadingFontName, Math.Max(14f, 20f * u), FontStyle.Bold))
            using (var subFont = new Font(ThemeManager.BodyFontName, Math.Max(9.5f, 12f * u), FontStyle.Regular))
            {
                if (storeName.Length > 0 && contact.Length > 0)
                {
                    int mid = bar.Y + (int)(bar.Height * 0.56f);
                    TextRenderer.DrawText(g, storeName, nameFont, new Rectangle(curX, bar.Y + 4, brandW, mid - bar.Y), t.OnPrimary,
                        TextFormatFlags.Left | TextFormatFlags.Bottom | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                    TextRenderer.DrawText(g, contact, subFont, new Rectangle(curX, mid, brandW, bar.Bottom - mid - 4), Draw.Mix(t.OnPrimary, t.Primary, 0.15f),
                        TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                }
                else
                {
                    string only = storeName.Length > 0 ? storeName : contact;
                    if (only.Length > 0)
                    {
                        TextRenderer.DrawText(g, only, storeName.Length > 0 ? nameFont : subFont,
                            new Rectangle(curX, bar.Y, brandW, bar.Height), t.OnPrimary,
                            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                    }
                }
            }
        }

        private void PaintBillColumnsHeader(Graphics g, ThemeTokens t, Rectangle bar, float u)
        {
            using (var br = new SolidBrush(t.Background))
                g.FillRectangle(br, bar);
            using (var pen = new Pen(t.Border, 1.5f))
                g.DrawLine(pen, bar.X, bar.Bottom - 1, bar.Right, bar.Bottom - 1);

            int padX = (int)(16 * u);
            int amtW = (int)(124 * u);
            int priceW = (int)(110 * u);
            int qtyW = (int)(62 * u);
            int nameW = Math.Max(80, bar.Width - padX * 2 - amtW - priceW - qtyW);

            using (var f = new Font(ThemeManager.HeadingFontName, Math.Max(11f, 14f * u), FontStyle.Bold))
            {
                int x = bar.X + padX;
                TextRenderer.DrawText(g, "Món", f, new Rectangle(x, bar.Y, nameW, bar.Height), t.TextMuted, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
                x += nameW;
                TextRenderer.DrawText(g, "SL", f, new Rectangle(x, bar.Y, qtyW, bar.Height), t.TextMuted, TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
                x += qtyW;
                TextRenderer.DrawText(g, "Đơn giá", f, new Rectangle(x, bar.Y, priceW, bar.Height), t.TextMuted, TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
                x += priceW;
                TextRenderer.DrawText(g, "Thành tiền", f, new Rectangle(x, bar.Y, amtW, bar.Height), t.TextMuted, TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            }
        }

        private void PaintBillLines(Graphics g, ThemeTokens t, CustomerDisplayBillSnapshot bill, Rectangle view, float u)
        {
            _lastViewportHeight = view.Height;
            List<CustomerDisplayLineItem> lines = bill.Lines ?? new List<CustomerDisplayLineItem>();

            GraphicsState saved = g.Save();
            g.SetClip(view);
            try
            {
                int padX = (int)(16 * u);
                int amtW = (int)(124 * u);
                int priceW = (int)(110 * u);
                int qtyW = (int)(62 * u);
                int nameW = Math.Max(80, view.Width - padX * 2 - amtW - priceW - qtyW);
                float curY = view.Y + (int)(6 * u) - _scrollOffset;
                float totalH = (int)(12 * u);

                using (var secFont = new Font(ThemeManager.HeadingFontName, Math.Max(12f, 16f * u), FontStyle.Bold))
                using (var itemFont = new Font(ThemeManager.HeadingFontName, Math.Max(13f, 17f * u), FontStyle.Bold))
                using (var numFont = new Font(ThemeManager.BodyFontName, Math.Max(13f, 17f * u), FontStyle.Regular))
                using (var childFont = new Font(ThemeManager.BodyFontName, Math.Max(11f, 15f * u), FontStyle.Regular))
                using (var noteFont = new Font(ThemeManager.BodyFontName, Math.Max(10f, 13f * u), FontStyle.Regular))
                using (var linePen = new Pen(t.Border, 1f))
                {
                    for (int i = 0; i < lines.Count; i++)
                    {
                        CustomerDisplayLineItem ln = lines[i];
                        if (ln == null)
                            continue;

                        if (ln.IsSectionHeader)
                        {
                            int sh = (int)(36 * u);
                            var sRect = new Rectangle(view.X + padX, (int)curY + (int)(4 * u), view.Width - padX * 2, sh);
                            if (sRect.Bottom >= view.Top && sRect.Top <= view.Bottom)
                            {
                                using (var br = new SolidBrush(t.Background))
                                    g.FillRectangle(br, sRect);
                                using (var barBr = new SolidBrush(t.Primary))
                                    g.FillRectangle(barBr, sRect.X, sRect.Y, Math.Max(4, (int)(4 * u)), sRect.Height);
                                TextRenderer.DrawText(g, ln.Name ?? "", secFont,
                                    new Rectangle(sRect.X + (int)(10 * u), sRect.Y, sRect.Width - (int)(12 * u), sRect.Height),
                                    t.Primary, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                            }
                            curY += sh + (int)(8 * u);
                            totalH += sh + (int)(8 * u);
                            continue;
                        }

                        string displayName = ln.IsComboChild
                            ? "↳ " + (ln.Name ?? "")
                            : (ln.IsPromoGift ? "[KM] " + (ln.Name ?? "") : (ln.Name ?? ""));
                        Font fTitle = ln.IsComboChild ? childFont : itemFont;
                        int indent = ln.IsComboChild ? (int)(20 * u) : 0;
                        int titleH = TextRenderer.MeasureText(g, displayName, fTitle, new Size(Math.Max(40, nameW - indent), 200), TextFormatFlags.WordBreak).Height;
                        int noteH = !string.IsNullOrEmpty(ln.Note)
                            ? TextRenderer.MeasureText(g, ln.Note, noteFont, new Size(Math.Max(40, nameW - indent), 120), TextFormatFlags.WordBreak).Height + (int)(2 * u)
                            : 0;
                        int rowPad = ln.IsComboChild ? (int)(6 * u) : (int)(10 * u);
                        int rowH = Math.Max((int)(30 * u), titleH + noteH + rowPad * 2);

                        if (curY + rowH >= view.Top && curY <= view.Bottom)
                        {
                            int yTop = (int)curY;
                            int x = view.X + padX;
                            Color titleColor = ln.IsComboChild ? t.TextMuted : (ln.IsPromoGift ? t.Success : t.Text);

                            TextRenderer.DrawText(g, displayName, fTitle,
                                new Rectangle(x + indent, yTop + rowPad, Math.Max(40, nameW - indent), titleH + 4),
                                titleColor, TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);

                            if (noteH > 0)
                            {
                                TextRenderer.DrawText(g, ln.Note, noteFont,
                                    new Rectangle(x + indent, yTop + rowPad + titleH + (int)(2 * u), Math.Max(40, nameW - indent), noteH + 2),
                                    t.TextMuted, TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
                            }

                            x += nameW;
                            TextRenderer.DrawText(g, ln.QuantityText ?? "", ln.IsComboChild ? childFont : numFont,
                                new Rectangle(x, yTop + rowPad, qtyW, titleH + 4),
                                ln.IsComboChild ? t.TextMuted : t.Text, TextFormatFlags.Right | TextFormatFlags.Top | TextFormatFlags.NoPrefix);
                            x += qtyW;
                            if (!ln.IsComboChild)
                            {
                                TextRenderer.DrawText(g, ln.UnitPriceText ?? "", numFont,
                                    new Rectangle(x, yTop + rowPad, priceW, titleH + 4),
                                    t.TextMuted, TextFormatFlags.Right | TextFormatFlags.Top | TextFormatFlags.NoPrefix);
                                x += priceW;
                                TextRenderer.DrawText(g, ln.AmountText ?? "", itemFont,
                                    new Rectangle(x, yTop + rowPad, amtW, titleH + 4),
                                    t.Text, TextFormatFlags.Right | TextFormatFlags.Top | TextFormatFlags.NoPrefix);
                            }

                            g.DrawLine(linePen, view.X + padX, yTop + rowH - 1, view.Right - padX, yTop + rowH - 1);
                        }

                        curY += rowH;
                        totalH += rowH;
                    }
                }
                _lastContentHeight = totalH;
            }
            finally
            {
                g.Restore(saved);
            }
        }

        private void PaintBillTotals(Graphics g, ThemeTokens t, CustomerDisplayBillSnapshot bill, Rectangle card, bool enlargedGrand, float u)
        {
            int pad = (int)(18 * u);
            int innerW = Math.Max(80, card.Width - pad * 2);

            var rows = new List<KeyValuePair<string, string>>();
            rows.Add(new KeyValuePair<string, string>("Tiền hàng", bill.TienHangText ?? "0"));
            if (bill.TienGiamGia != 0m)
            {
                string discLbl = bill.TileGiamGia != 0m
                    ? ("Giảm giá (" + CustomerDisplaySnapshotBuilder.FormatPercent(bill.TileGiamGia) + "%)")
                    : "Giảm giá";
                rows.Add(new KeyValuePair<string, string>(discLbl, "-" + (bill.TienGiamGiaText ?? "0")));
            }
            if (bill.PhiDichVu != 0m)
                rows.Add(new KeyValuePair<string, string>("Phí dịch vụ", bill.PhiDichVuText ?? "0"));
            if (bill.TienThue != 0m)
                rows.Add(new KeyValuePair<string, string>("Thuế", bill.TienThueText ?? "0"));
            if (bill.DatCoc != 0m)
                rows.Add(new KeyValuePair<string, string>("Đặt cọc", "-" + (bill.DatCocText ?? "0")));
            if (bill.NoCu != 0m)
                rows.Add(new KeyValuePair<string, string>("Nợ cũ", bill.NoCuText ?? "0"));

            float grandSize = enlargedGrand ? Math.Max(28f, 48f * u) : Math.Max(24f, 36f * u);
            using (var rowLblFont = new Font(ThemeManager.BodyFontName, Math.Max(12f, 17f * u), FontStyle.Regular))
            using (var rowValFont = new Font(ThemeManager.HeadingFontName, Math.Max(12f, 17f * u), FontStyle.Bold))
            using (var grandLblFont = new Font(ThemeManager.HeadingFontName, Math.Max(12f, 16f * u), FontStyle.Bold))
            using (var grandValFont = new Font(ThemeManager.HeadingFontName, grandSize, FontStyle.Bold))
            using (var sepPen = new Pen(t.Border, 1.5f))
            {
                int rowH = Math.Max(24, (int)(32 * u));
                int grandLblH = (int)(26 * u);
                int grandValH = TextRenderer.MeasureText(g, bill.TongCongText ?? "0", grandValFont).Height + (int)(4 * u);
                int blockH = rows.Count * rowH + (int)(18 * u) + grandLblH + grandValH;
                int y = enlargedGrand
                    ? Math.Max(card.Y + pad, card.Y + (card.Height - blockH) / 2)
                    : card.Y + pad;

                for (int i = 0; i < rows.Count; i++)
                {
                    var r = new Rectangle(card.X + pad, y, innerW, rowH);
                    TextRenderer.DrawText(g, rows[i].Key, rowLblFont, r, t.TextMuted,
                        TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
                    TextRenderer.DrawText(g, rows[i].Value, rowValFont, r, t.Text,
                        TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
                    y += rowH;
                }

                y += (int)(8 * u);
                g.DrawLine(sepPen, card.X + pad, y, card.Right - pad, y);
                y += (int)(10 * u);

                TextRenderer.DrawText(g, "TỔNG CỘNG", grandLblFont, new Rectangle(card.X + pad, y, innerW, grandLblH), t.TextMuted,
                    TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
                y += grandLblH;

                TextRenderer.DrawText(g, bill.TongCongText ?? "0", grandValFont,
                    new Rectangle(card.X + pad, y, innerW, Math.Max(grandValH, card.Bottom - y - (int)(8 * u))),
                    t.Primary, TextFormatFlags.Right | TextFormatFlags.Top | TextFormatFlags.NoPrefix);
            }
        }

        private void PaintBillQr(Graphics g, ThemeTokens t, CustomerDisplayVietQr qr, Rectangle card, float u)
        {
            int pad = (int)(14 * u);
            int innerH = Math.Max(80, card.Height - pad * 2);
            int qrSide = Math.Min(innerH, Math.Max(100, (int)(card.Width * 0.46f)));
            var qrRect = new Rectangle(card.X + pad, card.Y + (card.Height - qrSide) / 2, qrSide, qrSide);

            if (_cachedQr != null)
            {
                g.InterpolationMode = InterpolationMode.NearestNeighbor;
                g.DrawImage(_cachedQr, qrRect);
            }

            int textX = qrRect.Right + (int)(14 * u);
            int textW = Math.Max(60, card.Right - pad - textX);
            int y = card.Y + pad + (int)(6 * u);

            using (var bankFont = new Font(ThemeManager.HeadingFontName, Math.Max(11f, 15f * u), FontStyle.Bold))
            using (var accFont = new Font(ThemeManager.BodyFontName, Math.Max(11f, 15f * u), FontStyle.Bold))
            using (var amtFont = new Font(ThemeManager.HeadingFontName, Math.Max(13f, 19f * u), FontStyle.Bold))
            {
                string bank = (qr.BankName ?? "").Trim();
                if (bank.Length > 0)
                {
                    int h = TextRenderer.MeasureText(g, bank, bankFont, new Size(textW, 120), TextFormatFlags.WordBreak).Height + 4;
                    TextRenderer.DrawText(g, bank, bankFont, new Rectangle(textX, y, textW, h), t.Text,
                        TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
                    y += h + (int)(8 * u);
                }

                string acc = !string.IsNullOrEmpty(qr.AccountNo) ? ("STK: " + qr.AccountNo) : "";
                if (acc.Length > 0)
                {
                    int h = TextRenderer.MeasureText(g, acc, accFont, new Size(textW, 80), TextFormatFlags.WordBreak).Height + 4;
                    TextRenderer.DrawText(g, acc, accFont, new Rectangle(textX, y, textW, h), t.TextMuted,
                        TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
                    y += h + (int)(10 * u);
                }

                string amt = !string.IsNullOrEmpty(qr.AmountText) ? ("CK: " + qr.AmountText) : "";
                if (amt.Length > 0)
                {
                    TextRenderer.DrawText(g, amt, amtFont, new Rectangle(textX, y, textW, Math.Max(28, card.Bottom - y - pad)), t.Primary,
                        TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
                }
            }
        }
    }
}
