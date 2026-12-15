using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Controls;
using Kazuko_FnB.UI.Touch;
using Kazuko_FnB.UI.Tv;

namespace Kazuko_FnB.UI.Diagnostics
{
    /// <summary>
    /// Selftest spec docs/specs/nut-lam-moi-icon.md §5 (đợt 2):
    /// - Tải lại TV (TvAdminView._btnReloadDevice): icon refresh, giữ chữ/Tag, đủ rộng không cắt chữ.
    /// - TouchButton: Icon == null giữ nguyên từng pixel; Icon != null vẽ icon (~45% cao mặt nút) bên trái chữ,
    ///   cách 8*s, cả cụm căn giữa mặt nút.
    /// - 3 nút cảm ứng: TouchReportForm._btnLoad, TouchStockForm._btnRefresh, TouchTablePickerDialog._btnRefresh
    ///   có icon refresh, giữ chữ/màu, đủ rộng không cắt chữ.
    /// - Mục "Thùng rác" trên cây FilterTree / CatalogView dùng icon empty_trash thay delete_row.
    /// </summary>
    public static partial class SelfTest
    {
        private static void NutLamMoiIcon2Tests(string db)
        {
            var admin = new UserSession
            {
                UserId = "selftest_nlmi2",
                UserName = "selftest_nlmi2",
                DisplayName = "Selftest NutLamMoiIcon2",
                IsAdmin = true,
                DatabasePath = db,
                Permissions = new FunctionPermissions(true)
            };

            UserSession savedSession = AppSession.Current;
            AppSession.Current = admin;
            try
            {
                NutLamMoiIcon2_TvReloadButton(admin);
                NutLamMoiIcon2_TouchButtonPaint();
                NutLamMoiIcon2_TouchReportButton(admin);
                NutLamMoiIcon2_TouchStockButton(admin);
                NutLamMoiIcon2_TouchTablePickerButton(admin);
                NutLamMoiIcon2_FilterTreeTrashIcon(db);
            }
            finally
            {
                AppSession.Current = savedSession;
            }
        }

        private static void NutLamMoiIcon2_TvReloadButton(UserSession admin)
        {
            NutLamMoiIcon_RunHostedView(
                "Nút làm mới icon §5 (TvAdminView): nút 'Tải lại TV' có icon refresh, giữ chữ/Tag, đủ rộng không cắt chữ",
                () => new TvAdminView(admin) { Dock = DockStyle.Fill },
                false,
                (errors, view, initial, alt) =>
                {
                    VerifyRefreshButtonOnControl(errors, view, "Tải lại TV", null, initial, alt);
                    FlatButton btn = FindFlatButtonByText(view, "Tải lại TV");
                    if (btn != null && btn.Parent != null && btn.Parent.ClientSize.Width > 0 && btn.Right > btn.Parent.ClientSize.Width)
                        errors.Add("right=" + btn.Right + ">bar=" + btn.Parent.ClientSize.Width);
                });
        }

        private static void NutLamMoiIcon2_TouchButtonPaint()
        {
            var errors = new List<string>();
            try
            {
                using (Form host = MakeOffscreenHost())
                using (Font btnFont = TouchPalette.CreateHeadingFont(1f, FontStyle.Bold))
                using (var probeIcon = new Bitmap(48, 48))
                {
                    using (Graphics g = Graphics.FromImage(probeIcon))
                        g.Clear(Color.FromArgb(255, 0, 255));

                    host.BackColor = TouchPalette.PickTableBackground;
                    host.ClientSize = new Size(400, 160);
                    float s = host.DeviceDpi / 96f;
                    var btn = new TouchButton
                    {
                        Text = "LÀM MỚI",
                        FillColor = TouchPalette.PickRefreshBack,
                        ForeColor = TouchPalette.TextLight,
                        Font = btnFont,
                        Bounds = new Rectangle(10, 10, (int)Math.Round(220 * s), (int)Math.Round(58 * s))
                    };
                    host.Controls.Add(btn);
                    host.Show();
                    Application.DoEvents();
                    try
                    {
                        float btnScale = btn.DeviceDpi / 96f;
                        using (Bitmap bmpNull1 = RenderControlToBitmap(btn))
                        {
                            btn.Icon = IconCatalog.Named("refresh");
                            using (Bitmap bmpRefresh = RenderControlToBitmap(btn))
                            {
                                btn.Icon = null;
                                using (Bitmap bmpNull2 = RenderControlToBitmap(btn))
                                {
                                    int nullDiffs = CountDifferentPixels(bmpNull1, bmpNull2);
                                    if (nullDiffs != 0)
                                        errors.Add("nullDiffs=" + nullDiffs);
                                    int refreshDiffs = CountDifferentPixels(bmpNull1, bmpRefresh);
                                    if (refreshDiffs == 0)
                                        errors.Add("refresh khong doi pixel nao");
                                }
                            }
                        }

                        btn.Icon = probeIcon;
                        using (Bitmap bmpProbe = RenderControlToBitmap(btn))
                        {
                            VerifyPaintedTouchIconGeometry(errors, btn, bmpProbe, btnScale);
                        }

                        btn.Enabled = false;
                        using (Bitmap bmpDisabled = RenderControlToBitmap(btn))
                        {
                            if (bmpDisabled.Width != btn.Width || bmpDisabled.Height != btn.Height)
                                errors.Add("disabled render size mismatch");
                        }
                    }
                    finally
                    {
                        host.Close();
                    }
                }
            }
            catch (Exception ex)
            {
                errors.Add(SingleLine(ex.GetType().Name + ": " + ex.Message));
            }

            Check("Nút làm mới icon §5 (TouchButton): Icon == null vẽ giữ nguyên từng pixel; Icon != null vẽ icon (~45% cao mặt nút) bên trái chữ, cách 8*s, cả cụm căn giữa",
                errors.Count == 0,
                errors.Count == 0 ? "ok" : SingleLine(string.Join(" | ", errors.ToArray())));
        }

        private static void VerifyPaintedTouchIconGeometry(List<string> errors, TouchButton btn, Bitmap bmp, float s)
        {
            int x0 = Math.Max(4, (int)Math.Ceiling(6 * s));
            int x1 = Math.Max(x0, bmp.Width - x0);
            int y0 = Math.Max(4, (int)Math.Ceiling(6 * s));
            int y1 = Math.Max(y0, bmp.Height - (int)Math.Ceiling((TouchPalette.ButtonDepthPx + TouchPalette.ButtonShadowPx + 5) * s));

            int iconMinX = bmp.Width, iconMaxX = -1, iconMinY = bmp.Height, iconMaxY = -1;
            int textMinX = bmp.Width, textMaxX = -1;

            for (int y = y0; y < y1; y++)
            {
                for (int x = x0; x < x1; x++)
                {
                    Color px = bmp.GetPixel(x, y);
                    if (px.R > 160 && px.G < 80 && px.B > 160)
                    {
                        if (x < iconMinX) iconMinX = x;
                        if (x > iconMaxX) iconMaxX = x;
                        if (y < iconMinY) iconMinY = y;
                        if (y > iconMaxY) iconMaxY = y;
                    }
                    else if (px.R > 180 && px.G > 180 && px.B > 180)
                    {
                        if (x < textMinX) textMinX = x;
                        if (x > textMaxX) textMaxX = x;
                    }
                }
            }

            if (iconMaxX < iconMinX)
            {
                errors.Add("khong thay pixel icon tren nut");
                return;
            }
            if (textMaxX < textMinX)
            {
                errors.Add("khong thay pixel chu tren nut");
                return;
            }

            int actualIconW = iconMaxX - iconMinX + 1;
            int actualIconH = iconMaxY - iconMinY + 1;
            float faceH = btn.Height - (TouchPalette.ButtonDepthPx + TouchPalette.ButtonShadowPx) * s - 1f;
            int expectedIconH = (int)Math.Round(faceH * 0.45f);
            if (Math.Abs(actualIconH - expectedIconH) > 4 || Math.Abs(actualIconW - expectedIconH) > 4)
                errors.Add("iconSize=" + actualIconW + "x" + actualIconH + "!=exp~" + expectedIconH);

            if (iconMaxX >= textMinX)
                errors.Add("iconMaxX=" + iconMaxX + ">=textMinX=" + textMinX);

            int actualGap = textMinX - iconMaxX - 1;
            int expectedGap = (int)Math.Round(8 * s);
            if (actualGap < expectedGap - 3 || actualGap > expectedGap + 6)
                errors.Add("gap=" + actualGap + "!=exp~" + expectedGap);

            int groupCenter = (iconMinX + textMaxX) / 2;
            int btnCenter = btn.Width / 2;
            if (Math.Abs(groupCenter - btnCenter) > (int)Math.Ceiling(7 * s))
                errors.Add("center=" + groupCenter + "!=btnCenter=" + btnCenter);
        }

        private static void NutLamMoiIcon2_TouchReportButton(UserSession admin)
        {
            var errors = new List<string>();
            try
            {
                var reportView = new BusinessResultView(admin, false) { SuppressErrorPopup = true };
                using (TouchReportForm form = TouchReportForm.CreateForTest("Kết quả kinh doanh", reportView))
                {
                    if (form == null)
                    {
                        errors.Add("CreateForTest tra null");
                    }
                    else
                    {
                        ShowFormOffscreen(form, new Size(1366, 768));
                        try
                        {
                            VerifyTouchRefreshButton(errors, form.LoadButtonForTest, "TẢI DỮ LIỆU",
                                TouchPalette.NumpadOkBack, TouchPalette.TextLight);
                        }
                        finally
                        {
                            form.Close();
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                errors.Add(SingleLine(ex.GetType().Name + ": " + ex.Message));
            }

            Check("Nút làm mới icon §5 (TouchReportForm): nút 'TẢI DỮ LIỆU' có icon refresh, giữ chữ/màu, đủ rộng không cắt chữ",
                errors.Count == 0,
                errors.Count == 0 ? "ok" : SingleLine(string.Join(" | ", errors.ToArray())));
        }

        private static void NutLamMoiIcon2_TouchStockButton(UserSession admin)
        {
            var errors = new List<string>();
            try
            {
                using (var form = new TouchStockForm(admin))
                {
                    ShowFormOffscreen(form, new Size(1366, 768));
                    try
                    {
                        VerifyTouchRefreshButton(errors, form.RefreshButtonForTest, "REFRESH",
                            TouchPalette.NeutralButtonBack, TouchPalette.ReadableForeColor(TouchPalette.NeutralButtonBack));
                    }
                    finally
                    {
                        form.Close();
                    }
                }
            }
            catch (Exception ex)
            {
                errors.Add(SingleLine(ex.GetType().Name + ": " + ex.Message));
            }

            Check("Nút làm mới icon §5 (TouchStockForm): nút 'REFRESH' có icon refresh, giữ chữ/màu, đủ rộng không cắt chữ",
                errors.Count == 0,
                errors.Count == 0 ? "ok" : SingleLine(string.Join(" | ", errors.ToArray())));
        }

        private static void NutLamMoiIcon2_TouchTablePickerButton(UserSession admin)
        {
            var errors = new List<string>();
            try
            {
                using (TouchTablePickerDialog dlg = TouchTablePickerDialog.CreateForPreview(admin))
                {
                    ShowFormOffscreen(dlg, new Size(1366, 768));
                    try
                    {
                        VerifyTouchRefreshButton(errors, dlg.RefreshButtonForTest, "LÀM MỚI",
                            TouchPalette.PickRefreshBack, TouchPalette.TextLight);
                        if (dlg.CancelButtonForTest != null && dlg.CancelButtonForTest.Icon != null)
                            errors.Add("btnCancel khong duoc co Icon");
                    }
                    finally
                    {
                        dlg.Close();
                    }
                }
            }
            catch (Exception ex)
            {
                errors.Add(SingleLine(ex.GetType().Name + ": " + ex.Message));
            }

            Check("Nút làm mới icon §5 (TouchTablePickerDialog): nút 'LÀM MỚI' có icon refresh, giữ chữ/màu, đủ rộng không cắt chữ",
                errors.Count == 0,
                errors.Count == 0 ? "ok" : SingleLine(string.Join(" | ", errors.ToArray())));
        }

        private static void NutLamMoiIcon2_FilterTreeTrashIcon(string db)
        {
            var errors = new List<string>();
            try
            {
                if (FilterTree.ResolveNodeIconName("Thùng rác") != "empty_trash")
                    errors.Add("ResolveNodeIconName('Thùng rác')=" + (FilterTree.ResolveNodeIconName("Thùng rác") ?? "null"));
                if (FilterTree.ResolveNodeIconName("  thùng rác  ") != "empty_trash")
                    errors.Add("case-insensitive=" + (FilterTree.ResolveNodeIconName("  thùng rác  ") ?? "null"));
                if (FilterTree.ResolveNodeIconName("Tất cả") != "globe")
                    errors.Add("tatCa=" + (FilterTree.ResolveNodeIconName("Tất cả") ?? "null"));
                if (FilterTree.ResolveNodeIconName("Chưa thiết lập") != "flash_on")
                    errors.Add("chuaThietLap=" + (FilterTree.ResolveNodeIconName("Chưa thiết lập") ?? "null"));

                Image expectedTrash = IconCatalog.Named("empty_trash");
                Image oldDelete = IconCatalog.Named("delete_row");
                Image resolved = FilterTree.ResolveNodeIcon("Thùng rác");
                if (expectedTrash == null)
                    errors.Add("IconCatalog.Named(empty_trash) null");
                else if (!ReferenceEquals(resolved, expectedTrash))
                    errors.Add("ResolveNodeIcon('Thùng rác') khac empty_trash");
                if (oldDelete != null && ReferenceEquals(resolved, oldDelete))
                    errors.Add("ResolveNodeIcon('Thùng rác') van la delete_row");

                string khTableId = new CatalogRepository(db).FindIdByTable("DKHACHHANG");
                using (Form host = MakeOffscreenHost())
                {
                    host.ClientSize = new Size(1366, 768);
                    var view = new CatalogView(db, khTableId, "Danh mục khách hàng") { Dock = DockStyle.Fill };
                    host.Controls.Add(view);
                    host.Show();
                    Application.DoEvents();
                    try
                    {
                        TreeNode trashNode = FindTreeNodeByTag(view.TreeForTest.Nodes, CatalogView.TrashTag);
                        if (trashNode == null)
                        {
                            errors.Add("khong tim thay nut Thung rac tren CatalogView");
                        }
                        else
                        {
                            if (!string.Equals(trashNode.Text, RecycleText.TrashNodeTitle, StringComparison.Ordinal))
                                errors.Add("nodeText=" + trashNode.Text);
                            Image nodeImg = FilterTree.GetNodeImage(trashNode);
                            if (expectedTrash != null && !ReferenceEquals(nodeImg, expectedTrash))
                                errors.Add("CatalogView GetNodeImage(trashNode) khac empty_trash");
                            if (view.TreeForTest.Nodes.Count > 0)
                                view.TreeForTest.Nodes[0].Expand();
                            Application.DoEvents();
                            using (Bitmap bmp = RenderControlToBitmap(view.TreeForTest))
                            {
                                if (bmp.Width <= 0 || bmp.Height <= 0)
                                    errors.Add("tree render failed");
                            }
                        }
                    }
                    finally
                    {
                        host.Close();
                    }
                }
            }
            catch (Exception ex)
            {
                errors.Add(SingleLine(ex.GetType().Name + ": " + ex.Message));
            }

            Check("Nút làm mới icon §5 (FilterTree & CatalogView): mục 'Thùng rác' trên cây dùng icon empty_trash (thay delete_row)",
                errors.Count == 0,
                errors.Count == 0 ? "ok" : SingleLine(string.Join(" | ", errors.ToArray())));
        }

        private static void VerifyTouchRefreshButton(
            List<string> errors, TouchButton btn, string expectedText, Color expectedFill, Color expectedFore)
        {
            if (btn == null)
            {
                errors.Add("khong tim thay nut '" + expectedText + "'");
                return;
            }
            if (!string.Equals(btn.Text, expectedText, StringComparison.Ordinal))
                errors.Add("text=" + (btn.Text ?? "null") + "!=exp:" + expectedText);
            if (btn.FillColor != expectedFill)
                errors.Add("fill=" + btn.FillColor.ToArgb().ToString("X8") + "!=exp:" + expectedFill.ToArgb().ToString("X8"));
            if (btn.ForeColor != expectedFore)
                errors.Add("fore=" + btn.ForeColor.ToArgb().ToString("X8") + "!=exp:" + expectedFore.ToArgb().ToString("X8"));

            Image expectedIcon = IconCatalog.Named("refresh");
            if (btn.Icon == null)
                errors.Add("icon null");
            else if (expectedIcon == null)
                errors.Add("IconCatalog.Named(refresh) null");
            else if (!ReferenceEquals(btn.Icon, expectedIcon))
                errors.Add("icon khac refresh");

            VerifyTouchButtonNoClip(errors, btn);
        }

        private static void VerifyTouchButtonNoClip(List<string> errors, TouchButton btn)
        {
            if (btn.Parent != null && btn.Parent.ClientSize.Width > 0 && btn.Right > btn.Parent.ClientSize.Width + 2)
                errors.Add(btn.Text + " right=" + btn.Right + ">parent=" + btn.Parent.ClientSize.Width);

            float s = Math.Max(0.75f, btn.DeviceDpi / 96f);
            int padX = (int)((btn.RightAlignText ? 10 : 4) * s);
            int padY = Math.Max(1, (int)(2 * s));
            float sidePad = Math.Max(0.5f, 0.75f * s);
            int faceW = (int)Math.Round(Math.Max(2f, btn.Width - sidePad * 2f));
            float fullLip = TouchPalette.ButtonDepthPx * s;
            float fullShadow = TouchPalette.ButtonShadowPx * s;
            int faceH = (int)Math.Round(Math.Max(2f, btn.Height - fullLip - fullShadow - 1f));
            int innerW = Math.Max(4, faceW - padX * 2);
            int innerH = Math.Max(4, faceH - padY * 2);

            int iconW = 0;
            int gap = 0;
            if (btn.Icon != null)
            {
                int iconH = Math.Max(12, (int)Math.Round(faceH * 0.45f));
                if (iconH > innerH)
                    iconH = innerH;
                iconW = (btn.Icon.Height > 0 && btn.Icon.Width > 0)
                    ? Math.Max(1, (int)Math.Round(iconH * ((double)btn.Icon.Width / btn.Icon.Height)))
                    : iconH;
                gap = string.IsNullOrEmpty(btn.Text) ? 0 : Math.Max(4, (int)Math.Round(8 * s));
            }

            using (Graphics g = btn.CreateGraphics())
            {
                Size textSz = TextRenderer.MeasureText(g, btn.Text ?? "", btn.Font, Size.Empty,
                    TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
                int needTextW = textSz.Width + (int)Math.Ceiling(4 * s);
                int availTextW = innerW - iconW - gap;
                if (availTextW < needTextW)
                    errors.Add(btn.Text + " availW=" + availTextW + "<needW=" + needTextW + " (btnW=" + btn.Width + ", iconW=" + iconW + ")");
                if (innerH < textSz.Height)
                    errors.Add(btn.Text + " innerH=" + innerH + "<textH=" + textSz.Height);
            }

            using (Bitmap bmp = RenderControlToBitmap(btn))
            {
                if (bmp.Width <= 0 || bmp.Height <= 0)
                    errors.Add("render failed");
            }
        }

        private static Bitmap RenderControlToBitmap(Control control)
        {
            var bmp = new Bitmap(Math.Max(1, control.Width), Math.Max(1, control.Height));
            control.DrawToBitmap(bmp, new Rectangle(0, 0, bmp.Width, bmp.Height));
            return bmp;
        }

        private static int CountDifferentPixels(Bitmap a, Bitmap b)
        {
            if (a.Width != b.Width || a.Height != b.Height)
                return -1;
            int diffs = 0;
            for (int y = 0; y < a.Height; y++)
            {
                for (int x = 0; x < a.Width; x++)
                {
                    if (a.GetPixel(x, y).ToArgb() != b.GetPixel(x, y).ToArgb())
                        diffs++;
                }
            }
            return diffs;
        }
    }
}
