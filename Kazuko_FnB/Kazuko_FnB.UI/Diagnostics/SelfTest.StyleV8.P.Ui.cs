using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Controls;

namespace Kazuko_FnB.UI.Diagnostics
{
    /// <summary>
    /// Selftest spec style-v8-2 (P1–P4, docs/specs/style-v8-2/nghiem-thu.md):
    /// V8-P1 dải tab ThemedTabControl, V8-P2 trạng thái lưới trống GridEmptyState,
    /// V8-P3 thẻ tổng Thống kê doanh thu, V8-P4 thanh cuộn mảnh GridScrollBars.
    /// </summary>
    public static partial class SelfTest
    {
        private static void StyleV8PTests(string db)
        {
            ThemeTokens saved = ThemeManager.Current;
            try
            {
                StyleV8_P1_ThemedTabControl();
                StyleV8_P2_GridEmptyState();
                StyleV8_P3_RevenueReportCards(db);
                StyleV8_P4_GridScrollBars();
            }
            finally
            {
                if (!ReferenceEquals(ThemeManager.Current, saved))
                    ThemeManager.Apply(saved);
            }
        }

        // V8-P1: ThemedTabControl 9 tab trong khung 600px: không có cửa sổ con msctls_updown32 hiện;
        // tab đang chọn vẽ nền Surface, tab khác khác màu đó; chọn tab ẩn cập nhật hiển thị và đổi theme đổi màu theo.
        private static void StyleV8_P1_ThemedTabControl()
        {
            var errors = new List<string>();
            ThemeTokens saved = ThemeManager.Current;
            try
            {
                ThemeTokens orange = BuiltInThemes.Find("Cam Nắng");
                ThemeTokens ocean = BuiltInThemes.Find("Xanh Biển");
                ThemeManager.Apply(orange);

                using (Form host = MakeOffscreenHost())
                {
                    host.ClientSize = new Size(600, 260);
                    var tabs = new ThemedTabControl { Dock = DockStyle.Fill };
                    string[] titles =
                    {
                        "Thông tin", "Báo giá", "Đặt hàng", "Hóa đơn bán",
                        "Phiếu thu", "Phiếu chi", "Công nợ", "Khuyến mại", "Ghi chú thêm"
                    };
                    for (int i = 0; i < titles.Length; i++)
                        tabs.TabPages.Add(new TabPage(titles[i]));
                    int changedCount = 0;
                    tabs.SelectedIndexChanged += delegate { changedCount++; };

                    host.Controls.Add(tabs);
                    host.Show();
                    tabs.PerformLayout();
                    Application.DoEvents();

                    if (tabs.HasVisibleUpDownForTest())
                        errors.Add("updown visible");
                    if (!tabs.OverflowButtonVisibleForTest)
                        errors.Add("overflow button not visible");
                    if (tabs.IsTabTruncatedForTest(0))
                        errors.Add("selected tab 0 truncated");

                    float s = Math.Max(1f, tabs.DeviceDpi / 96f);
                    int minTabW = Math.Max(72, (int)Math.Round(96 * s));
                    for (int i = 0; i < tabs.TabCount; i++)
                    {
                        Rectangle r = tabs.GetVisualTabRect(i);
                        if (!r.IsEmpty && r.Width < minTabW && tabs.IsTabTruncatedForTest(i))
                            errors.Add("tab[" + i + "] narrow+truncated w=" + r.Width + "<" + minTabW);
                    }

                    Rectangle selRect = tabs.GetVisualTabRect(0);
                    Rectangle otherRect = tabs.GetVisualTabRect(1);
                    if (selRect.IsEmpty || otherRect.IsEmpty)
                    {
                        errors.Add("empty tab rects");
                    }
                    else
                    {
                        using (var bmp = new Bitmap(tabs.Width, tabs.Height))
                        {
                            tabs.DrawToBitmap(bmp, new Rectangle(0, 0, tabs.Width, tabs.Height));
                            Color selPx = bmp.GetPixel(selRect.X + 3, selRect.Y + selRect.Height / 2);
                            Color otherPx = bmp.GetPixel(otherRect.X + 3, otherRect.Y + otherRect.Height / 2);
                            Color expectedOther = Draw.Mix(orange.Surface, orange.Primary, 0.12f);

                            if (!ColorClose(selPx, orange.Surface, 12))
                                errors.Add("selPx=" + FormatRgb(selPx) + "!=Surface" + FormatRgb(orange.Surface));
                            if (ColorClose(otherPx, orange.Surface, 6))
                                errors.Add("otherPx same as Surface");
                            if (!ColorClose(otherPx, expectedOther, 14))
                                errors.Add("otherPx=" + FormatRgb(otherPx) + "!=expected" + FormatRgb(expectedOther));
                        }
                    }

                    tabs.SelectedIndex = 8;
                    Application.DoEvents();
                    if (changedCount < 1)
                        errors.Add("SelectedIndexChanged not fired");
                    if (tabs.GetVisualTabRect(8).IsEmpty)
                        errors.Add("selected tab 8 not visible");
                    if (tabs.IsTabTruncatedForTest(8))
                        errors.Add("selected tab 8 truncated");

                    ThemeManager.Apply(ocean);
                    Application.DoEvents();
                    Rectangle oceanOtherRect = tabs.GetVisualTabRect(tabs.SelectedIndex == 0 ? 1 : tabs.SelectedIndex - 1);
                    if (!oceanOtherRect.IsEmpty)
                    {
                        using (var bmp = new Bitmap(tabs.Width, tabs.Height))
                        {
                            tabs.DrawToBitmap(bmp, new Rectangle(0, 0, tabs.Width, tabs.Height));
                            Color otherOceanPx = bmp.GetPixel(oceanOtherRect.X + 3, oceanOtherRect.Y + oceanOtherRect.Height / 2);
                            Color expectedOceanOther = Draw.Mix(ocean.Surface, ocean.Primary, 0.12f);
                            if (!ColorClose(otherOceanPx, expectedOceanOther, 14))
                                errors.Add("oceanOther=" + FormatRgb(otherOceanPx) + "!=expected" + FormatRgb(expectedOceanOther));
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                errors.Add(SingleLine(ex.GetType().Name + ": " + ex.Message));
            }
            finally
            {
                ThemeManager.Apply(saved);
            }
            Check("V8-P1: ThemedTabControl 9 tab 600px không hiện msctls_updown32, nền Surface tab chọn, đổi màu theo theme",
                errors.Count == 0,
                errors.Count == 0 ? "ok" : SingleLine(string.Join(" | ", errors.ToArray())));
        }

        // V8-P2: Lưới 0 dòng sau ApplyGrid vẽ pixel TextMuted ở vùng giữa và ShouldPaint == true;
        // thêm 1 dòng -> ShouldPaint == false; AllowUserToAddRows lưới rỗng -> ShouldPaint == false.
        private static void StyleV8_P2_GridEmptyState()
        {
            var errors = new List<string>();
            ThemeTokens saved = ThemeManager.Current;
            try
            {
                ThemeTokens t = BuiltInThemes.Find("Cam Nắng");
                ThemeManager.Apply(t);

                using (Form host = MakeOffscreenHost())
                {
                    host.ClientSize = new Size(420, 280);
                    var grid = new DataGridView
                    {
                        Dock = DockStyle.Fill,
                        AllowUserToAddRows = false,
                        AllowUserToDeleteRows = false,
                        RowHeadersVisible = false
                    };
                    grid.Columns.Add("c1", "Mã");
                    grid.Columns.Add("c2", "Tên");
                    host.Controls.Add(grid);
                    host.Show();
                    ThemeApplier.ApplyGrid(grid, t);
                    Application.DoEvents();

                    if (!GridEmptyState.ShouldPaint(grid))
                        errors.Add("empty shouldPaint false");

                    using (var bmp = new Bitmap(grid.Width, grid.Height))
                    {
                        grid.DrawToBitmap(bmp, new Rectangle(0, 0, grid.Width, grid.Height));
                        int top = grid.ColumnHeadersVisible ? grid.ColumnHeadersHeight : 0;
                        var scan = new Rectangle(grid.Width / 6, top + 8, grid.Width * 2 / 3, Math.Max(1, grid.Height - top - 16));
                        if (!HasPixelCloseTo(bmp, scan, t.TextMuted, 36))
                            errors.Add("no TextMuted pixel in empty grid center");
                    }

                    GridEmptyState.SetText(grid, "Không tìm thấy kết quả");
                    if (GridEmptyState.GetText(grid) != "Không tìm thấy kết quả")
                        errors.Add("SetText failed");

                    grid.Rows.Add("01", "Mục mẫu");
                    Application.DoEvents();
                    if (GridEmptyState.ShouldPaint(grid))
                        errors.Add("1-row shouldPaint true");

                    var editable = new DataGridView
                    {
                        Size = new Size(300, 180),
                        AllowUserToAddRows = true,
                        RowHeadersVisible = false
                    };
                    editable.Columns.Add("c1", "Cột");
                    host.Controls.Add(editable);
                    ThemeApplier.ApplyGrid(editable, t);
                    if (GridEmptyState.ShouldPaint(editable))
                        errors.Add("AllowUserToAddRows shouldPaint true");
                }
            }
            catch (Exception ex)
            {
                errors.Add(SingleLine(ex.GetType().Name + ": " + ex.Message));
            }
            finally
            {
                ThemeManager.Apply(saved);
            }
            Check("V8-P2: Lưới trống vẽ TextMuted, có dòng không vẽ, AllowUserToAddRows không vẽ",
                errors.Count == 0,
                errors.Count == 0 ? "ok" : SingleLine(string.Join(" | ", errors.ToArray())));
        }

        // V8-P3: RevenueReportView: 3 khối tổng + dải TỔNG THỰC THU là CardPanel; mọi nhãn giá trị Bold + căn phải;
        // TỔNG DOANH THU cỡ +1 màu Primary; TỔNG THỰC THU cỡ +2 đậm, nền pha Primary 10%, đổi theme theo Xanh Biển.
        private static void StyleV8_P3_RevenueReportCards(string db)
        {
            var errors = new List<string>();
            ThemeTokens saved = ThemeManager.Current;
            try
            {
                ThemeTokens orange = BuiltInThemes.Find("Cam Nắng");
                ThemeTokens ocean = BuiltInThemes.Find("Xanh Biển");
                ThemeManager.Apply(orange);
                UserSession admin = CreateReportB0AdminSession(db);

                using (Form host = MakeOffscreenHost())
                {
                    host.ClientSize = new Size(1366, 768);
                    var view = new RevenueReportView(admin) { Dock = DockStyle.Fill, SuppressErrorPopup = true };
                    host.Controls.Add(view);
                    host.Show();
                    view.PerformLayout();
                    Application.DoEvents();

                    if (!typeof(CardPanel).IsInstanceOfType(view.RevenueCardForTest))
                        errors.Add("cardRevenue not CardPanel");
                    if (!typeof(CardPanel).IsInstanceOfType(view.PaymentCardForTest))
                        errors.Add("cardPayment not CardPanel");
                    if (!typeof(CardPanel).IsInstanceOfType(view.CashFlowCardForTest))
                        errors.Add("cardCashFlow not CardPanel");
                    if (!typeof(CardPanel).IsInstanceOfType(view.NetReceiptCardForTest))
                        errors.Add("netReceiptPanel not CardPanel");

                    Label[] values = view.SummaryValueLabelsForTest;
                    for (int i = 0; i < values.Length; i++)
                    {
                        if (values[i].Font == null || !values[i].Font.Bold)
                            errors.Add("val[" + i + "] not bold");
                        if (values[i].TextAlign != ContentAlignment.MiddleRight)
                            errors.Add("val[" + i + "] align=" + values[i].TextAlign);
                    }

                    if (view.TotalRevenueValueLabelForTest.ForeColor != orange.Primary)
                        errors.Add("totalRev color");
                    if (view.TotalRevenueValueLabelForTest.Font.Size < ThemeManager.BodyFontSize + 0.9f)
                        errors.Add("totalRev size=" + view.TotalRevenueValueLabelForTest.Font.Size.ToString(CultureInfo.InvariantCulture));
                    if (view.NetReceiptValueLabelForTest.Font.Size < ThemeManager.BodyFontSize + 1.9f)
                        errors.Add("netVal size=" + view.NetReceiptValueLabelForTest.Font.Size.ToString(CultureInfo.InvariantCulture));

                    Color expectedNetOrange = Draw.Mix(orange.Surface, orange.Primary, 0.10f);
                    if (view.NetReceiptCardForTest.CardColor != expectedNetOrange)
                        errors.Add("netBg orange mismatch");

                    ThemeManager.Apply(ocean);
                    Application.DoEvents();
                    Color expectedNetOcean = Draw.Mix(ocean.Surface, ocean.Primary, 0.10f);
                    if (view.NetReceiptCardForTest.CardColor != expectedNetOcean)
                        errors.Add("netBg ocean mismatch");
                    if (view.TotalRevenueValueLabelForTest.ForeColor != ocean.Primary)
                        errors.Add("totalRev ocean color mismatch");
                }
            }
            catch (Exception ex)
            {
                errors.Add(SingleLine(ex.GetType().Name + ": " + ex.Message));
            }
            finally
            {
                ThemeManager.Apply(saved);
            }
            Check("V8-P3: RevenueReportView 3 khối + tổng thực thu là CardPanel, số đậm căn phải, đổi màu theo theme",
                errors.Count == 0,
                errors.Count == 0 ? "ok" : SingleLine(string.Join(" | ", errors.ToArray())));
        }

        // V8-P4: Lưới 200 dòng trong form 400x300 sau ApplyGrid hiện thanh cuộn tự vẽ;
        // FirstDisplayedScrollingRowIndex = 100 -> con trượt ở khoảng giữa; Tag "native-scroll" bỏ qua;
        // đổi theme Xanh Biển -> màu con trượt cập nhật theo bảng mới.
        private static void StyleV8_P4_GridScrollBars()
        {
            var errors = new List<string>();
            ThemeTokens saved = ThemeManager.Current;
            try
            {
                ThemeTokens orange = BuiltInThemes.Find("Cam Nắng");
                ThemeTokens ocean = BuiltInThemes.Find("Xanh Biển");
                ThemeManager.Apply(orange);

                using (Form host = MakeOffscreenHost())
                {
                    host.ClientSize = new Size(400, 300);
                    var grid = new DataGridView
                    {
                        Dock = DockStyle.Fill,
                        AllowUserToAddRows = false,
                        AllowUserToDeleteRows = false,
                        RowHeadersVisible = false,
                        ScrollBars = ScrollBars.Both
                    };
                    grid.Columns.Add("c1", "Mã");
                    grid.Columns.Add("c2", "Tên");
                    for (int i = 0; i < 200; i++)
                        grid.Rows.Add("M" + i.ToString("000", CultureInfo.InvariantCulture), "Dòng " + i);

                    host.Controls.Add(grid);
                    host.Show();
                    ThemeApplier.ApplyGrid(grid, orange);
                    Application.DoEvents();

                    if (!GridScrollBars.IsAttached(grid))
                        errors.Add("grid not attached");
                    if (!GridScrollBars.HasVisibleVerticalBar(grid))
                        errors.Add("vbar not visible");

                    grid.FirstDisplayedScrollingRowIndex = 0;
                    Application.DoEvents();
                    double ratio0 = GridScrollBars.GetVerticalThumbRatio(grid);
                    if (ratio0 > 0.05)
                        errors.Add("ratio0=" + ratio0.ToString("0.00", CultureInfo.InvariantCulture));

                    grid.FirstDisplayedScrollingRowIndex = 100;
                    Application.DoEvents();
                    double ratio100 = GridScrollBars.GetVerticalThumbRatio(grid);
                    if (ratio100 < 0.35 || ratio100 > 0.70)
                        errors.Add("ratio100=" + ratio100.ToString("0.00", CultureInfo.InvariantCulture));

                    ThemeManager.Apply(ocean);
                    ThemeApplier.ApplyGrid(grid, ocean);
                    Application.DoEvents();
                    ThinScrollBar vBar = GridScrollBars.GetVerticalBarForTest(grid);
                    Color expectedOceanThumb = Draw.Mix(ocean.Surface, ocean.TextMuted, 0.35f);
                    if (vBar == null)
                    {
                        errors.Add("vBar null after ocean");
                    }
                    else
                    {
                        if (vBar.ThumbColorForTest != expectedOceanThumb)
                            errors.Add("thumb color mismatch");
                        using (var bmp = new Bitmap(vBar.Width, vBar.Height))
                        {
                            vBar.DrawToBitmap(bmp, new Rectangle(0, 0, vBar.Width, vBar.Height));
                            var thumbBand = new Rectangle(0, vBar.ThumbStartForTest, vBar.Width, Math.Max(1, vBar.ThumbLengthForTest));
                            if (!HasPixelCloseTo(bmp, thumbBand, expectedOceanThumb, 12))
                                errors.Add("drawn thumb pixel not ocean");
                        }
                    }

                    var nativeGrid = new DataGridView
                    {
                        Bounds = new Rectangle(0, 0, 200, 150),
                        Tag = "native-scroll",
                        AllowUserToAddRows = false
                    };
                    nativeGrid.Columns.Add("c1", "Cột");
                    for (int i = 0; i < 50; i++)
                        nativeGrid.Rows.Add("R" + i);
                    host.Controls.Add(nativeGrid);
                    ThemeApplier.ApplyGrid(nativeGrid, ocean);
                    Application.DoEvents();
                    if (GridScrollBars.IsAttached(nativeGrid) || GridScrollBars.HasVisibleVerticalBar(nativeGrid))
                        errors.Add("native-scroll was attached");

                    var objTagGrid = new DataGridView
                    {
                        Bounds = new Rectangle(0, 0, 200, 150),
                        Tag = new object(),
                        AllowUserToAddRows = false
                    };
                    objTagGrid.Columns.Add("c1", "Cột");
                    host.Controls.Add(objTagGrid);
                    ThemeApplier.ApplyGrid(objTagGrid, ocean);
                    if (!GridScrollBars.IsAttached(objTagGrid))
                        errors.Add("non-string Tag wrongly skipped");
                }
            }
            catch (Exception ex)
            {
                errors.Add(SingleLine(ex.GetType().Name + ": " + ex.Message));
            }
            finally
            {
                ThemeManager.Apply(saved);
            }
            Check("V8-P4: Thanh cuộn mảnh lưới 200 dòng đồng bộ vị trí, bỏ qua native-scroll, đổi màu Xanh Biển",
                errors.Count == 0,
                errors.Count == 0 ? "ok" : SingleLine(string.Join(" | ", errors.ToArray())));
        }

        private static bool ColorClose(Color a, Color b, int tol)
        {
            return Math.Abs(a.R - b.R) <= tol && Math.Abs(a.G - b.G) <= tol && Math.Abs(a.B - b.B) <= tol;
        }

        private static bool HasPixelCloseTo(Bitmap bmp, Rectangle rect, Color target, int tol)
        {
            int x0 = Math.Max(0, rect.Left);
            int y0 = Math.Max(0, rect.Top);
            int x1 = Math.Min(bmp.Width - 1, rect.Right - 1);
            int y1 = Math.Min(bmp.Height - 1, rect.Bottom - 1);
            for (int y = y0; y <= y1; y++)
            {
                for (int x = x0; x <= x1; x++)
                {
                    if (ColorClose(bmp.GetPixel(x, y), target, tol))
                        return true;
                }
            }
            return false;
        }

        private static string FormatRgb(Color c)
        {
            return "(" + c.R + "," + c.G + "," + c.B + ")";
        }
    }
}
