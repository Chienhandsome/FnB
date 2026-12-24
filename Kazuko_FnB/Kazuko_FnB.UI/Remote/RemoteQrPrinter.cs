using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Printing;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Controls;
using Kazuko_FnB.UI.Dialogs;

namespace Kazuko_FnB.UI
{
    /// <summary>Khổ giấy in mã QR kết nối order từ xa (giao-dien.md §1).</summary>
    internal enum RemoteQrPaperKind
    {
        None = 0,
        Roll80mm = 1,
        A4 = 2
    }

    /// <summary>
    /// In mã QR kết nối Order từ xa bằng System.Drawing.Printing.PrintDocument + PrintDialog chuẩn (khổ 80 mm và A4):
    /// tên cửa hàng + dòng "Quét để order (nhân viên)" + QR lớn (QrBitmapRenderer) + địa chỉ dạng chữ.
    /// Ngoại lệ màu chấp nhận được: in giấy dùng nền trắng và mực đen thuần (Brushes.White / Brushes.Black) để camera quét QR chính xác.
    /// </summary>
    internal static class RemoteQrPrinter
    {
        private const float MmToHundredthsInch = 100f / 25.4f;
        private const string SubtitleCaption = "Quét để order (nhân viên)";

        public static void PrintInteractive(IWin32Window owner, UserSession session, string qrUrl)
        {
            string url = (qrUrl ?? "").Trim();
            if (url.Length == 0)
            {
                Msg.Warning(owner, "Chưa có mã QR kết nối để in.");
                return;
            }

            RemoteQrPaperKind paper = AskPaperKind(owner);
            if (paper == RemoteQrPaperKind.None)
                return;

            string storeName = ResolveStoreName(session);

            try
            {
                using (PrintDocument doc = CreateDocument(storeName, url, paper))
                using (var dlg = new PrintDialog())
                {
                    dlg.Document = doc;
                    dlg.UseEXDialog = true;
                    if (dlg.ShowDialog(owner) != DialogResult.OK)
                        return;
                    doc.Print();
                }
            }
            catch (Exception ex)
            {
                Msg.Error(owner, "Không thể in mã QR: " + UserError.Text(ex));
            }
        }

        private static RemoteQrPaperKind AskPaperKind(IWin32Window owner)
        {
            using (var dlg = new QrPaperSizeDialog())
            {
                DialogResult dr = owner != null ? dlg.ShowDialog(owner) : dlg.ShowDialog();
                return dr == DialogResult.OK ? dlg.SelectedPaper : RemoteQrPaperKind.None;
            }
        }

        private static string ResolveStoreName(UserSession session)
        {
            if (session != null && session.CurrentStore != null && !string.IsNullOrWhiteSpace(session.CurrentStore.Name))
                return session.CurrentStore.Name.Trim();
            return AppBrand.Name;
        }

        private static PrintDocument CreateDocument(string storeName, string qrUrl, RemoteQrPaperKind paper)
        {
            var doc = new PrintDocument();
            doc.DocumentName = "Ma QR Order tu xa - " + (paper == RemoteQrPaperKind.Roll80mm ? "80mm" : "A4");
            doc.OriginAtMargins = false;
            doc.DefaultPageSettings.Margins = paper == RemoteQrPaperKind.Roll80mm
                ? new Margins(16, 16, 16, 16)
                : new Margins(50, 50, 50, 50);

            doc.PrintPage += delegate (object sender, PrintPageEventArgs e)
            {
                if (paper == RemoteQrPaperKind.Roll80mm)
                    RenderRoll80mm(e.Graphics, e.PageBounds, storeName, qrUrl);
                else
                    RenderA4(e.Graphics, e.PageBounds, storeName, qrUrl);
                e.HasMorePages = false;
            };
            return doc;
        }

        private static void RenderRoll80mm(Graphics g, Rectangle pageBounds, string storeName, string qrUrl)
        {
            // Khổ 80 mm: vùng vẽ rộng ~72 mm, QR lớn rõ nét + tên cửa hàng + chú thích + URL dạng chữ.
            float contentW = Math.Min(Mm(72f), Math.Max(Mm(50f), pageBounds.Width - Mm(8f)));
            float leftX = pageBounds.Width > contentW + Mm(16f)
                ? pageBounds.Left + Mm(4f)
                : pageBounds.Left + Math.Max(0f, (pageBounds.Width - contentW) / 2f);
            float y = pageBounds.Top + Mm(4f);
            float qrSize = Math.Min(contentW - Mm(4f), Mm(62f));

            using (var titleFont = new Font(ThemeManager.HeadingFontName, 12f, FontStyle.Bold))
            using (var subFont = new Font(ThemeManager.BodyFontName, 9.5f, FontStyle.Bold))
            using (var urlFont = new Font(ThemeManager.BodyFontName, 8f, FontStyle.Regular))
            using (var centerFmt = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Near })
            using (Bitmap qrBmp = QrBitmapRenderer.Render(qrUrl, 600, 4))
            {
                float titleH = MeasureWrappedHeight(g, storeName, titleFont, contentW, centerFmt);
                g.DrawString(storeName, titleFont, Brushes.Black, new RectangleF(leftX, y, contentW, titleH + 2f), centerFmt);
                y += titleH + Mm(2f);

                float subH = MeasureWrappedHeight(g, SubtitleCaption, subFont, contentW, centerFmt);
                g.DrawString(SubtitleCaption, subFont, Brushes.Black, new RectangleF(leftX, y, contentW, subH + 2f), centerFmt);
                y += subH + Mm(3f);

                if (qrBmp != null)
                {
                    float qrX = leftX + (contentW - qrSize) / 2f;
                    DrawQrSharp(g, qrBmp, new RectangleF(qrX, y, qrSize, qrSize));
                    y += qrSize + Mm(3f);
                }

                List<string> urlLines = WrapTextByWidth(g, qrUrl, urlFont, contentW);
                float lineH = urlFont.GetHeight(g) + 1.5f;
                for (int i = 0; i < urlLines.Count; i++)
                {
                    g.DrawString(urlLines[i], urlFont, Brushes.Black, new RectangleF(leftX, y, contentW, lineH + 2f), centerFmt);
                    y += lineH;
                }
            }
        }

        private static void RenderA4(Graphics g, Rectangle pageBounds, string storeName, string qrUrl)
        {
            // Khổ A4: QR ~120 mm căn giữa trang kèm tên cửa hàng, chú thích và địa chỉ dạng chữ.
            float marginX = Mm(15f);
            float areaW = Math.Max(Mm(120f), pageBounds.Width - marginX * 2f);
            float leftX = pageBounds.Left + (pageBounds.Width - areaW) / 2f;
            float qrSize = Math.Min(Mm(120f), areaW);

            using (var titleFont = new Font(ThemeManager.HeadingFontName, 22f, FontStyle.Bold))
            using (var subFont = new Font(ThemeManager.HeadingFontName, 14f, FontStyle.Regular))
            using (var urlFont = new Font(ThemeManager.BodyFontName, 11f, FontStyle.Regular))
            using (var centerFmt = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Near })
            using (Bitmap qrBmp = QrBitmapRenderer.Render(qrUrl, 900, 4))
            {
                float titleH = MeasureWrappedHeight(g, storeName, titleFont, areaW, centerFmt);
                float subH = MeasureWrappedHeight(g, SubtitleCaption, subFont, areaW, centerFmt);
                List<string> urlLines = WrapTextByWidth(g, qrUrl, urlFont, areaW - Mm(10f));
                float urlLineH = urlFont.GetHeight(g) + 3f;
                float urlTotalH = urlLines.Count * urlLineH;

                float totalH = titleH + Mm(5f) + subH + Mm(10f) + qrSize + Mm(8f) + urlTotalH;
                float y = pageBounds.Top + Math.Max(Mm(20f), (pageBounds.Height - totalH) / 2f);

                g.DrawString(storeName, titleFont, Brushes.Black, new RectangleF(leftX, y, areaW, titleH + 4f), centerFmt);
                y += titleH + Mm(5f);

                g.DrawString(SubtitleCaption, subFont, Brushes.Black, new RectangleF(leftX, y, areaW, subH + 4f), centerFmt);
                y += subH + Mm(10f);

                if (qrBmp != null)
                {
                    float qrX = leftX + (areaW - qrSize) / 2f;
                    DrawQrSharp(g, qrBmp, new RectangleF(qrX, y, qrSize, qrSize));
                    y += qrSize + Mm(8f);
                }

                for (int i = 0; i < urlLines.Count; i++)
                {
                    g.DrawString(urlLines[i], urlFont, Brushes.Black, new RectangleF(leftX, y, areaW, urlLineH + 2f), centerFmt);
                    y += urlLineH;
                }
            }
        }

        private static void DrawQrSharp(Graphics g, Bitmap qrBmp, RectangleF rect)
        {
            GraphicsState saved = g.Save();
            try
            {
                g.InterpolationMode = InterpolationMode.NearestNeighbor;
                g.PixelOffsetMode = PixelOffsetMode.Half;
                g.SmoothingMode = SmoothingMode.None;
                // Ngoại lệ màu in giấy: nền trắng tuyệt đối quanh QR để máy in/camera nhận diện chính xác.
                g.FillRectangle(Brushes.White, rect);
                g.DrawImage(qrBmp, rect);
            }
            finally
            {
                g.Restore(saved);
            }
        }

        private static float MeasureWrappedHeight(Graphics g, string text, Font font, float maxWidth, StringFormat fmt)
        {
            SizeF sz = g.MeasureString(text ?? "", font, new SizeF(maxWidth, 2000f), fmt);
            return Math.Max(font.GetHeight(g), sz.Height);
        }

        private static List<string> WrapTextByWidth(Graphics g, string text, Font font, float maxWidth)
        {
            var lines = new List<string>();
            if (string.IsNullOrEmpty(text))
                return lines;

            int start = 0;
            while (start < text.Length)
            {
                int len = text.Length - start;
                while (len > 1 && g.MeasureString(text.Substring(start, len), font).Width > maxWidth)
                    len--;
                lines.Add(text.Substring(start, len));
                start += len;
            }
            return lines;
        }

        private static float Mm(float mm)
        {
            return mm * MmToHundredthsInch;
        }

        private sealed class QrPaperSizeDialog : ThemedDialog
        {
            private readonly Label _lblInfo = new Label { Dock = DockStyle.Fill, AutoSize = false, UseMnemonic = false };
            private readonly Font _bodyFont;

            public RemoteQrPaperKind SelectedPaper { get; private set; }

            public QrPaperSizeDialog()
                : base("In mã QR", "Chọn khổ giấy in mã QR kết nối order từ xa.", 440, 170)
            {
                _bodyFont = RemoteOrderUi.Font(9.5f, false);
                _lblInfo.Font = _bodyFont;
                _lblInfo.Text =
                    "Chọn khổ giấy phù hợp với máy in:\r\n" +
                    "• Khổ 80 mm: in bằng máy in hóa đơn nhiệt (rộng ~72 mm).\r\n" +
                    "• Khổ A4: in QR lớn (~120 mm) căn giữa trang để dán ở quầy.";
                Body.Controls.Add(_lblInfo);
                FitBody(440, 104);

                // Thứ tự thêm phải -> trái để hiển thị: [Khổ 80 mm] [Khổ A4] [Hủy].
                FlatButton btnCancel = AddButton("Hủy", null, delegate
                {
                    SelectedPaper = RemoteQrPaperKind.None;
                    DialogResult = DialogResult.Cancel;
                    Close();
                });
                AddButton("Khổ A4", null, delegate
                {
                    SelectedPaper = RemoteQrPaperKind.A4;
                    DialogResult = DialogResult.OK;
                    Close();
                });
                FlatButton btn80 = AddButton("Khổ 80 mm", "primary", delegate
                {
                    SelectedPaper = RemoteQrPaperKind.Roll80mm;
                    DialogResult = DialogResult.OK;
                    Close();
                });

                AcceptButton = btn80;
                CancelButton = btnCancel;
            }

            protected override void Dispose(bool disposing)
            {
                if (disposing)
                    _bodyFont.Dispose();
                base.Dispose(disposing);
            }
        }
    }
}
