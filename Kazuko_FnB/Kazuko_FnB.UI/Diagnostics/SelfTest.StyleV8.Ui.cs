using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Controls;
using Kazuko_FnB.UI.Dialogs;

namespace Kazuko_FnB.UI.Diagnostics
{
    /// <summary>
    /// Selftest đợt V2 của spec style-v8 (docs/specs/style-v8/giao-dien.md §3, index.md V8-2/V8-4/V8-6, nghiem-thu.md V2):
    /// hộp thoại không viền tự vẽ thanh tiêu đề, nền thân trắng (t.Surface), tách cụm phím tắt xuống chân,
    /// nút chân hộp có icon + vai trò (Đóng xám, Lưu cam, Xóa đỏ), đổi bảng màu và hộp AllowResize.
    /// </summary>
    public static partial class SelfTest
    {
        private static void StyleV8Tests(string db)
        {
            ThemeTokens saved = ThemeManager.Current;
            try
            {
                StyleV8_V2_RealDialogChromeAndButtons(db);
                StyleV8_V2_SplitSubtitleAndShortcuts(db);
                StyleV8_V2_BodyWhiteSurfaceVsOutside(db);
                StyleV8_V2_ThemeSwitchOcean(db);
                StyleV8_V2_AllowResizeDialogs(db);
                StyleV8_V2_FooterButtonStyleRules();
                StyleV8V3Tests(db);
                StyleV8PTests(db);
            }
            finally
            {
                if (!ReferenceEquals(ThemeManager.Current, saved))
                    ThemeManager.Apply(saved);
            }
        }

        // V8-V2-1: Hộp thoại thật (PhieuThuDialog + PurchaseEditDialog): không viền, tiêu đề HOA vi-VN,
        // nút Đóng Tag="neutral" + nền t.Neutral + có icon, nút Lưu/Lưu & Mới cam + có icon, nút Xóa đỏ + có icon.
        private static void StyleV8_V2_RealDialogChromeAndButtons(string db)
        {
            bool ok = false;
            string detail = "";
            try
            {
                UserSession admin = CreateReportB0AdminSession(db);
                ThemeTokens t = ThemeManager.Current;
                using (var pt = new PhieuThuDialog(admin, VoucherKind.Income) { SuppressPopup = true })
                {
                    ShowDialogOffscreen(pt);
                    try
                    {
                        float s = pt.DeviceDpi / 96f;
                        int minH = (int)Math.Round(40 * s) - 1;
                        int minW = (int)Math.Round(110 * s) - 1;
                        string expectedHeader = pt.Text.ToUpper(CultureInfo.GetCultureInfo("vi-VN"));

                        bool borderNone = pt.FormBorderStyle == FormBorderStyle.None;
                        bool headerUpper = pt.HeaderDisplayTitleForTest == expectedHeader;
                        bool headerIcon = pt.HeaderIconForTest != null;
                        bool subtitleOk = pt.SubtitleBarVisibleForTest
                            && pt.ShortcutBarVisibleForTest
                            && pt.SubtitleDisplayForTest.IndexOf("Ctrl", StringComparison.Ordinal) < 0
                            && pt.ShortcutTextForTest.IndexOf("Ctrl+L", StringComparison.Ordinal) >= 0;

                        FlatButton closeBtn = pt.CloseButtonForTest;
                        FlatButton saveBtn = pt.SaveButtonForTest;
                        FlatButton saveNewBtn = pt.SaveNewButtonForTest;
                        bool closeOk = closeBtn != null && (closeBtn.Tag as string) == "neutral"
                            && closeBtn.FillColor == t.Neutral && closeBtn.Icon != null
                            && closeBtn.Height >= minH && closeBtn.Width >= minW;
                        bool saveOk = saveBtn != null && saveBtn.FillColor == t.Primary && saveBtn.Icon != null
                            && saveBtn.Height >= minH && saveBtn.Width >= minW;
                        bool saveNewOk = saveNewBtn != null && saveNewBtn.FillColor == t.Primary && saveNewBtn.Icon != null;

                        bool deleteOk = false;
                        using (var pur = new PurchaseEditDialog(admin, null, false) { SuppressPopup = true })
                        {
                            pur.WindowState = FormWindowState.Normal;
                            ShowDialogOffscreen(pur);
                            try
                            {
                                FlatButton delBtn = pur.DeleteButtonForTest;
                                deleteOk = pur.FormBorderStyle == FormBorderStyle.None
                                    && delBtn != null && (delBtn.Tag as string) == "danger"
                                    && delBtn.FillColor == t.Danger && delBtn.Icon != null;
                            }
                            finally
                            {
                                pur.Close();
                            }
                        }

                        ok = borderNone && headerUpper && headerIcon && subtitleOk && closeOk && saveOk && saveNewOk && deleteOk;
                        detail = "none=" + borderNone + ", upper=" + headerUpper + ", icon=" + headerIcon
                            + ", sub=" + subtitleOk + ", close=" + closeOk + ", save=" + saveOk
                            + ", saveNew=" + saveNewOk + ", del=" + deleteOk;
                    }
                    finally
                    {
                        pt.Close();
                    }
                }
            }
            catch (Exception ex)
            {
                ok = false;
                detail = SingleLine(ex.GetType().Name + ": " + ex.Message);
            }
            Check("V8-V2-1: ThemedDialog thật không viền, tiêu đề HOA, icon phiếu thu, nút Đóng xám/Lưu cam/Xóa đỏ có icon",
                ok, SingleLine(detail));
        }

        // V8-V2-2: Hàm tách phím tắt cho 3 chuỗi mẫu + hộp chỉ truyền ShortcutsHint ẩn hẳn dải mô tả.
        private static void StyleV8_V2_SplitSubtitleAndShortcuts(string db)
        {
            bool ok = false;
            string detail = "";
            try
            {
                string sub1, key1;
                ThemedDialog.SplitSubtitleAndShortcuts(
                    "Nhập thông tin phiếu thu (Ctrl+L: Lưu, Ctrl+S: Lưu & Mới, ESC: Đóng).",
                    out sub1, out key1);
                bool case1 = sub1 == "Nhập thông tin phiếu thu"
                    && key1 == "(Ctrl+L: Lưu, Ctrl+S: Lưu & Mới, ESC: Đóng)";

                string sub2, key2;
                ThemedDialog.SplitSubtitleAndShortcuts(
                    "(Ctrl+S: Lưu&Mới, Ctrl+L: Lưu, Ctrl+D: Lưu&Thoát, ESC: Đóng)",
                    out sub2, out key2);
                bool case2 = sub2 == ""
                    && key2 == "(Ctrl+S: Lưu&Mới, Ctrl+L: Lưu, Ctrl+D: Lưu&Thoát, ESC: Đóng)";

                string sub3, key3;
                ThemedDialog.SplitSubtitleAndShortcuts("Thông tin phiếu kiểm kê kho", out sub3, out key3);
                bool case3 = sub3 == "Thông tin phiếu kiểm kê kho" && key3 == "";

                bool hiddenBarOnRealDialog = false;
                UserSession admin = CreateReportB0AdminSession(db);
                using (var pur = new PurchaseEditDialog(admin, null, false) { SuppressPopup = true })
                {
                    pur.WindowState = FormWindowState.Normal;
                    ShowDialogOffscreen(pur);
                    try
                    {
                        hiddenBarOnRealDialog = !pur.SubtitleBarVisibleForTest
                            && pur.ShortcutBarVisibleForTest
                            && pur.ShortcutTextForTest.IndexOf("ESC", StringComparison.Ordinal) >= 0;
                    }
                    finally
                    {
                        pur.Close();
                    }
                }

                ok = case1 && case2 && case3 && hiddenBarOnRealDialog;
                detail = "c1=" + case1 + ", c2=" + case2 + ", c3=" + case3 + ", hiddenBar=" + hiddenBarOnRealDialog;
            }
            catch (Exception ex)
            {
                ok = false;
                detail = SingleLine(ex.GetType().Name + ": " + ex.Message);
            }
            Check("V8-V2-2: Tách phím tắt đúng 3 mẫu và ẩn dải mô tả khi chỉ có ShortcutsHint",
                ok, SingleLine(detail));
        }

        // V8-V2-3: Thân hộp thoại và control con không Tag (kể cả InputBox SurfaceColor & DynamicForm) lấy t.Surface;
        // Panel ngoài hộp thoại tô bằng ThemeApplier.Apply(panel, t) cũ vẫn lấy t.Background.
        private static void StyleV8_V2_BodyWhiteSurfaceVsOutside(string db)
        {
            bool ok = false;
            string detail = "";
            try
            {
                UserSession admin = CreateReportB0AdminSession(db);
                ThemeTokens t = ThemeManager.Current;
                bool bodyWhite = false;
                bool childPanelWhite = false;
                bool inputSurfaceWhite = false;
                bool dynamicFormWhite = false;

                using (var dlg = new PhieuThuDialog(admin, VoucherKind.Income) { SuppressPopup = true })
                {
                    var probePanel = new Panel { Size = new Size(40, 20), Visible = false };
                    var probeInput = new InputBox { Size = new Size(80, 28), Visible = false };
                    probePanel.Controls.Add(probeInput);
                    dlg.BodyForTest.Controls.Add(probePanel);

                    ShowDialogOffscreen(dlg);
                    try
                    {
                        bodyWhite = dlg.BodyForTest.BackColor == t.Surface;
                        childPanelWhite = probePanel.BackColor == t.Surface;
                        inputSurfaceWhite = probeInput.SurfaceColor == t.Surface;
                        foreach (Control c in dlg.BodyForTest.Controls)
                        {
                            if (c is DynamicForm)
                            {
                                dynamicFormWhite = c.BackColor == t.Surface;
                                break;
                            }
                        }
                    }
                    finally
                    {
                        dlg.Close();
                    }
                }

                bool outsideBg = false;
                using (Form host = MakeOffscreenHost())
                {
                    var outsidePanel = new Panel { Size = new Size(100, 40) };
                    host.Controls.Add(outsidePanel);
                    host.Show();
                    ThemeApplier.Apply(outsidePanel, t);
                    outsideBg = outsidePanel.BackColor == t.Background;
                }

                ok = bodyWhite && childPanelWhite && inputSurfaceWhite && dynamicFormWhite && outsideBg;
                detail = "body=" + bodyWhite + ", child=" + childPanelWhite + ", input=" + inputSurfaceWhite
                    + ", dynForm=" + dynamicFormWhite + ", outside=" + outsideBg;
            }
            catch (Exception ex)
            {
                ok = false;
                detail = SingleLine(ex.GetType().Name + ": " + ex.Message);
            }
            Check("V8-V2-3: Nền thân hộp + Panel/InputBox/DynamicForm con là t.Surface; Panel ngoài hộp vẫn là t.Background",
                ok, SingleLine(detail));
        }

        // V8-V2-4: Đổi bảng màu sang Xanh Biển (Ocean) → nút Lưu đổi theo Primary mới, nút Đóng giữ Neutral mới, thân giữ Surface mới.
        private static void StyleV8_V2_ThemeSwitchOcean(string db)
        {
            bool ok = false;
            string detail = "";
            try
            {
                UserSession admin = CreateReportB0AdminSession(db);
                ThemeTokens ocean = BuiltInThemes.Find("Xanh Biển");
                ThemeManager.Apply(BuiltInThemes.Orange);
                using (var dlg = new PhieuThuDialog(admin, VoucherKind.Income) { SuppressPopup = true })
                {
                    ShowDialogOffscreen(dlg);
                    try
                    {
                        bool beforeOrange = dlg.SaveButtonForTest.FillColor == BuiltInThemes.Orange.Primary;
                        ThemeManager.Apply(ocean);
                        Application.DoEvents();
                        bool afterOceanSave = dlg.SaveButtonForTest.FillColor == ocean.Primary;
                        bool afterOceanClose = dlg.CloseButtonForTest.FillColor == ocean.Neutral;
                        bool afterOceanBody = dlg.BodyForTest.BackColor == ocean.Surface;
                        ok = beforeOrange && afterOceanSave && afterOceanClose && afterOceanBody;
                        detail = "before=" + beforeOrange + ", oceanSave=" + afterOceanSave
                            + ", oceanClose=" + afterOceanClose + ", oceanBody=" + afterOceanBody;
                    }
                    finally
                    {
                        dlg.Close();
                    }
                }
            }
            catch (Exception ex)
            {
                ok = false;
                detail = SingleLine(ex.GetType().Name + ": " + ex.Message);
            }
            Check("V8-V2-4: Đổi bảng màu sang Xanh Biển cập nhật màu nút Lưu/Đóng và nền thân hộp",
                ok, SingleLine(detail));
        }

        // V8-V2-5: Hộp đã đổi từ FormBorderStyle.Sizable sang AllowResize có AllowResize == true, FormBorderStyle == None,
        // và ở trạng thái Normal có Padding.Left >= 6 × DPI - 1; hộp thường (PhieuThuDialog) có Padding.Left == 1.
        private static void StyleV8_V2_AllowResizeDialogs(string db)
        {
            bool ok = false;
            string detail = "";
            try
            {
                bool uncountedOk = false;
                using (var dlg = new UncountedStockDialog("Kho mẫu", "KK26/00001", new List<StockTakeUncountedItem>()))
                {
                    ShowDialogOffscreen(dlg);
                    try
                    {
                        float s = dlg.DeviceDpi / 96f;
                        int minGrip = (int)Math.Round(6 * s) - 1;
                        uncountedOk = dlg.AllowResize && dlg.FormBorderStyle == FormBorderStyle.None && dlg.MaximizeBox
                            && dlg.Padding.Left >= minGrip && dlg.Padding.Right >= minGrip
                            && dlg.Padding.Top >= minGrip && dlg.Padding.Bottom >= minGrip;
                    }
                    finally
                    {
                        dlg.Close();
                    }
                }

                bool purchaseOk = false;
                bool fixedPadOk = false;
                UserSession admin = CreateReportB0AdminSession(db);
                using (var pur = new PurchaseEditDialog(admin, null, false) { SuppressPopup = true })
                {
                    pur.WindowState = FormWindowState.Normal;
                    ShowDialogOffscreen(pur);
                    try
                    {
                        float s = pur.DeviceDpi / 96f;
                        int minGrip = (int)Math.Round(6 * s) - 1;
                        purchaseOk = pur.AllowResize && pur.FormBorderStyle == FormBorderStyle.None && pur.MaximizeBox
                            && pur.Padding.Left >= minGrip;
                    }
                    finally
                    {
                        pur.Close();
                    }
                }

                using (var pt = new PhieuThuDialog(admin, VoucherKind.Income) { SuppressPopup = true })
                {
                    ShowDialogOffscreen(pt);
                    try
                    {
                        fixedPadOk = !pt.AllowResize && pt.Padding.Left == 1;
                    }
                    finally
                    {
                        pt.Close();
                    }
                }

                ok = uncountedOk && purchaseOk && fixedPadOk;
                detail = "uncounted=" + uncountedOk + ", purchase=" + purchaseOk + ", fixedPad=" + fixedPadOk;
            }
            catch (Exception ex)
            {
                ok = false;
                detail = SingleLine(ex.GetType().Name + ": " + ex.Message);
            }
            Check("V8-V2-5: Hộp AllowResize ở Normal có Padding vùng kéo >= 6*DPI-1, hộp thường có Padding.Left == 1",
                ok, SingleLine(detail));
        }

        // V8-V2-6: ResolveFooterButtonStyle khớp đúng quy tắc vi-VN: nhóm neutral không bắt nhầm nút nghiệp vụ,
        // nút LƯU ra approve, nhóm In ("In báo cáo", "In thử bill (F8)") ra print + cam, "Xóa dòng" ra danger.
        private static void StyleV8_V2_FooterButtonStyleRules()
        {
            var errors = new List<string>();
            try
            {
                string icon, tag;
                foreach (string neutralText in new[] { "Đóng", "ĐÓNG", "Hủy bỏ", "HỦY BỎ", "Đóng (Esc)" })
                {
                    ThemedDialog.ResolveFooterButtonStyle(neutralText, null, out icon, out tag);
                    if (tag != "neutral" || icon != "cancel")
                        errors.Add(neutralText + "=>" + (tag ?? "null") + "/" + (icon ?? "null"));
                }

                foreach (string actionText in new[] { "Đóng bill không in (F9)", "Thoát hẳn" })
                {
                    ThemedDialog.ResolveFooterButtonStyle(actionText, null, out icon, out tag);
                    if (tag == "neutral" || icon != null)
                        errors.Add(actionText + "=>" + (tag ?? "null") + "/" + (icon ?? "null"));
                }

                ThemedDialog.ResolveFooterButtonStyle("LƯU", null, out icon, out tag);
                if (icon != "approve" || tag == "neutral")
                    errors.Add("LƯU=>" + (tag ?? "null") + "/" + (icon ?? "null"));

                foreach (string printText in new[] { "In báo cáo", "In thử bill (F8)" })
                {
                    ThemedDialog.ResolveFooterButtonStyle(printText, null, out icon, out tag);
                    if (icon != "print" || tag == "neutral")
                        errors.Add(printText + "=>" + (tag ?? "null") + "/" + (icon ?? "null"));
                }

                ThemedDialog.ResolveFooterButtonStyle("Xóa dòng", null, out icon, out tag);
                if (tag != "danger" || icon != "delete_row")
                    errors.Add("Xóa dòng=>" + (tag ?? "null") + "/" + (icon ?? "null"));
            }
            catch (Exception ex)
            {
                errors.Add(SingleLine(ex.GetType().Name + ": " + ex.Message));
            }
            Check("V8-V2-6: ResolveFooterButtonStyle so sánh vi-VN đúng nhóm neutral/approve/print/danger và không bắt nhầm nút nghiệp vụ",
                errors.Count == 0,
                errors.Count == 0 ? "ok" : SingleLine(string.Join(" | ", errors.ToArray())));
        }
    }
}
