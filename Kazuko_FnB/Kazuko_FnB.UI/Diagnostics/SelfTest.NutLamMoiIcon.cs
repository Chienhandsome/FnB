using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using FirebirdSql.Data.FirebirdClient;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Controls;
using Kazuko_FnB.UI.CustomerDisplay;
using Kazuko_FnB.UI.Dialogs;

namespace Kazuko_FnB.UI.Diagnostics
{
    /// <summary>
    /// Selftest spec docs/specs/nut-lam-moi-icon.md §2–§4:
    /// - §2–§3: kiểm 17 màn/hộp thoại còn thiếu icon refresh cho nút Làm mới / Tải lại / Tải dữ liệu.
    /// - §4: kiểm 6 nút Thùng rác (5 danh mục nhỏ + BookingListView._folderTrash) dùng IconCatalog.Named("empty_trash"),
    ///   Tag không đổi, bề rộng đủ chữ + icon (hoặc nút nhỏ không chữ, giữ AccessibleName/tooltip và cùng cỡ 3 nút cạnh).
    /// </summary>
    public static partial class SelfTest
    {
        private static void NutLamMoiIconTests(string db)
        {
            var admin = new UserSession
            {
                UserId = "selftest_nlmi",
                UserName = "selftest_nlmi",
                DisplayName = "Selftest NutLamMoiIcon",
                IsAdmin = true,
                DatabasePath = db,
                Permissions = new FunctionPermissions(true)
            };

            string tempDir = Path.Combine(Path.GetTempPath(), "kazuko-nlmi-" + Guid.NewGuid().ToString("N"));
            UserSession savedSession = AppSession.Current;
            AppSession.Current = admin;
            try
            {
                NutLamMoiIcon_VerifyView("CancelledBillView (Hóa đơn hủy)",
                    () => new CancelledBillView(admin) { Dock = DockStyle.Fill, SuppressErrorPopup = true },
                    "Làm mới", "primary");
                NutLamMoiIcon_VerifyView("ItemSalesView (Thống kê mặt hàng bán)",
                    () => new ItemSalesView(admin) { Dock = DockStyle.Fill, SuppressErrorPopup = true },
                    "Làm mới (F5)", "primary");
                NutLamMoiIcon_VerifyView("RevenueReportView (Thống kê doanh thu)",
                    () => new RevenueReportView(admin) { Dock = DockStyle.Fill, SuppressErrorPopup = true },
                    "Làm mới (F5)", "primary");
                NutLamMoiIcon_VerifyView("FundBalanceView (Tồn quỹ)",
                    () => new FundBalanceView(admin) { Dock = DockStyle.Fill },
                    "Làm mới (F5)", "primary");
                NutLamMoiIcon_VerifyView("ActivityLogView (Lưu vết hoạt động)",
                    () => new ActivityLogView(admin, true) { Dock = DockStyle.Fill, SuppressWarningPopup = true },
                    "Tải dữ liệu", "primary");
                NutLamMoiIcon_VerifyView("SalesManageView (Quản lý bán hàng)",
                    () => new SalesManageView(admin, BillManageMode.Manage) { Dock = DockStyle.Fill, SuppressPopup = true },
                    "Tải dữ liệu", "primary");
                NutLamMoiIcon_VerifyView("SalesManageView (Điều chỉnh hóa đơn)",
                    () => new SalesManageView(admin, BillManageMode.Adjust) { Dock = DockStyle.Fill, SuppressPopup = true },
                    "Tải dữ liệu", "primary");
                NutLamMoiIcon_VerifyView("AutoReportView (Báo cáo tự sinh)",
                    () => new AutoReportView(admin, "", "Báo cáo tự sinh", false) { Dock = DockStyle.Fill, SuppressErrorPopup = true },
                    "Tải dữ liệu (F5)", "primary");
                NutLamMoiIcon_VerifyView("ReportSqlView (Báo cáo SQL)",
                    () => new ReportSqlView(admin, "", "Báo cáo SQL", false) { Dock = DockStyle.Fill, SuppressErrorPopup = true },
                    "Tải dữ liệu (F5)", "primary");
                NutLamMoiIcon_VerifyView("BusinessResultView (Kết quả kinh doanh)",
                    () => new BusinessResultView(admin, false) { Dock = DockStyle.Fill, SuppressErrorPopup = true },
                    "Tải dữ liệu (F5)", "primary");
                NutLamMoiIcon_VerifyView("DailyActivityView (Chi tiết hoạt động ngày)",
                    () => new DailyActivityView(admin, false) { Dock = DockStyle.Fill, SuppressErrorPopup = true },
                    "Tải dữ liệu (F5)", "primary");
                NutLamMoiIcon_VerifyView("EInvoiceListView (Hóa đơn điện tử)",
                    () => new EInvoiceListView(admin) { Dock = DockStyle.Fill },
                    "Tải lại (F5)", "primary");

                // Hai màn AppFood dùng bản sao DB tạm để không sinh _APPFOOD.FDB cạnh DB chính của selftest.
                Directory.CreateDirectory(tempDir);
                string tempDb = Path.Combine(tempDir, "MAIN_NLMI.FDB");
                File.Copy(db, tempDb, true);
                var appFoodSession = new UserSession
                {
                    UserId = admin.UserId,
                    UserName = admin.UserName,
                    DisplayName = admin.DisplayName,
                    IsAdmin = true,
                    DatabasePath = tempDb,
                    Permissions = new FunctionPermissions(true)
                };
                var appFoodService = new AppFoodService(appFoodSession);

                NutLamMoiIcon_VerifyView("AppFoodOrdersPanel (Đơn AppFood)",
                    () => new AppFoodOrdersPanel(appFoodSession, appFoodService) { Dock = DockStyle.Fill, SoundPlayerForTest = delegate { } },
                    "Làm mới (F5)", null);
                NutLamMoiIcon_VerifyView("AppFoodReportPanel (Báo cáo AppFood)",
                    () => new AppFoodReportPanel(appFoodSession, appFoodService) { Dock = DockStyle.Fill },
                    "Làm mới", null);
                NutLamMoiIcon_VerifyDialog("PayrollPayoutDialog (Chi lương)",
                    () => new PayrollPayoutDialog(admin, new PayrollPeriodRow { Id = "selftest_nlmi_period", Name = "Tháng 1/2001", Month = 1, Year = 2001 }),
                    d => { d.SuppressPopup = true; },
                    null,
                    "Làm mới", null);
                NutLamMoiIcon_VerifyDialog("CustomerDisplayDialog (Màn hình phụ)",
                    () => new CustomerDisplayDialog(admin),
                    null,
                    d =>
                    {
                        TabControl tabs = FindFirstTabControl(d);
                        if (tabs != null && tabs.TabPages.Count > 1)
                        {
                            tabs.SelectedIndex = 1;
                            Application.DoEvents();
                        }
                    },
                    "Làm mới", null);
                NutLamMoiIcon_VerifyDialog("KdsScreenDialog (Màn hình bếp KDS)",
                    () => new KdsScreenDialog(admin),
                    null,
                    null,
                    "Làm mới", null);
                NutLamMoiIcon_VerifyView("RemoteOrderView (Order từ xa)",
                    () => new RemoteOrderView(admin) { Dock = DockStyle.Fill },
                    "Làm mới", null);

                NutLamMoiIcon_VerifyTrashButtons(db, admin);
            }
            finally
            {
                AppSession.Current = savedSession;
                try
                {
                    FbConnection.ClearAllPools();
                    if (Directory.Exists(tempDir))
                        Directory.Delete(tempDir, true);
                }
                catch
                {
                }
            }
        }

        private static void NutLamMoiIcon_VerifyView<TView>(
            string screenLabel, Func<TView> createView, string buttonText, string expectedTag)
            where TView : Control
        {
            NutLamMoiIcon_RunHostedView(
                "Nút làm mới icon §3 (" + screenLabel + "): nút '" + buttonText + "' có icon refresh, giữ nguyên Tag, bề rộng đủ chữ + icon",
                createView,
                false,
                (errors, view, initial, alt) => VerifyRefreshButtonOnControl(errors, view, buttonText, expectedTag, initial, alt));
        }

        private static void NutLamMoiIcon_VerifyDialog<TDialog>(
            string dialogLabel, Func<TDialog> createDialog, Action<TDialog> beforeShow, Action<TDialog> afterShow,
            string buttonText, string expectedTag)
            where TDialog : Form
        {
            ThemeTokens saved = ThemeManager.Current;
            var errors = new List<string>();
            try
            {
                ThemeTokens initial = BuiltInThemes.Orange;
                ThemeTokens alt = BuiltInThemes.Ocean;
                ThemeManager.Apply(initial);

                using (TDialog dlg = createDialog())
                {
                    dlg.StartPosition = FormStartPosition.Manual;
                    dlg.Location = new Point(-20000, -20000);
                    if (beforeShow != null)
                        beforeShow(dlg);
                    dlg.Show();
                    Application.DoEvents();
                    if (afterShow != null)
                        afterShow(dlg);
                    try
                    {
                        VerifyRefreshButtonOnControl(errors, dlg, buttonText, expectedTag, initial, alt);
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
            finally
            {
                ThemeManager.Apply(saved);
            }

            Check("Nút làm mới icon §3 (" + dialogLabel + "): nút '" + buttonText + "' có icon refresh, giữ nguyên Tag, bề rộng đủ chữ + icon",
                errors.Count == 0,
                errors.Count == 0 ? "ok" : SingleLine(string.Join(" | ", errors.ToArray())));
        }

        private static void NutLamMoiIcon_VerifyTrashButtons(string db, UserSession admin)
        {
            NutLamMoiIcon_VerifyCatalogTrash("UnitCatalogView (Đơn vị tính)",
                () => new UnitCatalogView(admin) { Dock = DockStyle.Fill }, v => v.TrashButtonForTest);
            NutLamMoiIcon_VerifyCatalogTrash("ProvinceCatalogView (Tỉnh thành)",
                () => new ProvinceCatalogView(admin) { Dock = DockStyle.Fill }, v => v.TrashButtonForTest);
            NutLamMoiIcon_VerifyCatalogTrash("BookingPurposeCatalogView (Mục đích đặt)",
                () => new BookingPurposeCatalogView(admin) { Dock = DockStyle.Fill }, v => v.TrashButtonForTest);
            NutLamMoiIcon_VerifyCatalogTrash("RoomTypeCatalogView (Loại phòng)",
                () => new RoomTypeCatalogView(admin) { Dock = DockStyle.Fill }, v => v.TrashButtonForTest);
            NutLamMoiIcon_VerifyCatalogTrash("ProductTypeCatalogView (Loại mặt hàng)",
                () => new ProductTypeCatalogView(admin) { Dock = DockStyle.Fill }, v => v.TrashButtonForTest);
            NutLamMoiIcon_RunHostedView(
                "Nút làm mới icon §4 (BookingListView._folderTrash): dùng icon empty_trash, Text rỗng, giữ AccessibleName/tooltip, cùng cỡ 3 nút cạnh",
                () => new BookingListView(db) { Dock = DockStyle.Fill },
                false,
                (errors, view, initial, alt) =>
                {
                    FlatButton btn = view.FolderTrashButtonForTest;
                    FlatButton sibling = view.FolderDeleteButtonForTest;
                    if (btn == null)
                    {
                        errors.Add("khong tim thay _folderTrash");
                        return;
                    }
                    VerifyNamedIcon(errors, btn, "empty_trash");
                    if (!string.IsNullOrEmpty(btn.Text))
                        errors.Add("text=" + btn.Text + "!=empty");
                    if (btn.Tag != null)
                        errors.Add("tag=" + btn.Tag + "!=null");
                    if (!string.Equals(btn.AccessibleName, RecycleText.TrashNodeTitle, StringComparison.Ordinal))
                        errors.Add("accessibleName=" + (btn.AccessibleName ?? "null"));
                    if (!string.Equals(view.FolderTrashTooltipForTest, RecycleText.TrashNodeTitle, StringComparison.Ordinal))
                        errors.Add("tooltip=" + (view.FolderTrashTooltipForTest ?? "null"));
                    if (sibling == null || btn.Size != sibling.Size)
                        errors.Add("size=" + btn.Size + "!=sibling:" + (sibling == null ? "null" : sibling.Size.ToString()));
                    ExpectFillColor(errors, "_folderTrash", btn, initial.Primary);
                    ThemeManager.Apply(alt);
                    Application.DoEvents();
                    ExpectFillColor(errors, "_folderTrash(Ocean)", btn, alt.Primary);
                    VerifyNamedIcon(errors, btn, "empty_trash");
                });
        }

        private static void NutLamMoiIcon_VerifyCatalogTrash<TView>(
            string screenLabel, Func<TView> createView, Func<TView, FlatButton> getTrashButton)
            where TView : Control
        {
            NutLamMoiIcon_RunHostedView(
                "Nút làm mới icon §4 (" + screenLabel + "): nút Thùng rác có icon empty_trash, Tag trung tính, bề rộng đủ chữ + icon",
                createView,
                true,
                (errors, view, initial, alt) =>
                {
                    FlatButton btn = getTrashButton(view);
                    if (btn == null)
                    {
                        errors.Add("khong tim thay nut Thung rac");
                        return;
                    }
                    VerifyNamedIcon(errors, btn, "empty_trash");
                    if (btn.Tag != null)
                        errors.Add("tag=" + btn.Tag + "!=null");
                    if (!string.Equals(btn.Text, RecycleText.TrashNodeTitle, StringComparison.Ordinal))
                        errors.Add("text=" + btn.Text + "!=exp:" + RecycleText.TrashNodeTitle);
                    ExpectFillColor(errors, "Thùng rác", btn, initial.Primary);
                    VerifyNoButtonClipping(errors, new[] { btn });
                    ThemeManager.Apply(alt);
                    Application.DoEvents();
                    ExpectFillColor(errors, "Thùng rác(Ocean)", btn, alt.Primary);
                    VerifyNamedIcon(errors, btn, "empty_trash");
                });
        }

        private static void NutLamMoiIcon_RunHostedView<TView>(
            string checkTitle, Func<TView> createView, bool useBodyFont,
            Action<List<string>, TView, ThemeTokens, ThemeTokens> verify)
            where TView : Control
        {
            ThemeTokens saved = ThemeManager.Current;
            var errors = new List<string>();
            try
            {
                ThemeTokens initial = BuiltInThemes.Orange;
                ThemeTokens alt = BuiltInThemes.Ocean;
                ThemeManager.Apply(initial);

                using (Form host = MakeOffscreenHost())
                {
                    host.ClientSize = new Size(1366, 768);
                    Font hostFont = useBodyFont ? AppFonts.Body(ThemeManager.BodyFontSize) : null;
                    if (hostFont != null)
                        host.Font = hostFont;
                    try
                    {
                        TView view = createView();
                        host.Controls.Add(view);
                        host.Show();
                        Application.DoEvents();
                        try
                        {
                            verify(errors, view, initial, alt);
                        }
                        finally
                        {
                            host.Close();
                        }
                    }
                    finally
                    {
                        if (hostFont != null)
                            hostFont.Dispose();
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

            Check(checkTitle, errors.Count == 0,
                errors.Count == 0 ? "ok" : SingleLine(string.Join(" | ", errors.ToArray())));
        }

        private static void VerifyRefreshButtonOnControl(
            List<string> errors, Control root, string buttonText, string expectedTag, ThemeTokens initial, ThemeTokens alt)
        {
            FlatButton btn = FindFlatButtonByText(root, buttonText);
            if (btn == null)
            {
                errors.Add("khong tim thay nut '" + buttonText + "'");
                return;
            }
            VerifyNamedIcon(errors, btn, "refresh");
            if (expectedTag == null)
            {
                if (btn.Tag != null)
                    errors.Add("tag=" + btn.Tag + "!=null");
            }
            else if (!string.Equals(btn.Tag as string, expectedTag, StringComparison.Ordinal))
            {
                errors.Add("tag=" + (btn.Tag ?? "null") + "!=exp:" + expectedTag);
            }
            ExpectFillColor(errors, buttonText, btn, initial.Primary);
            VerifyNoButtonClipping(errors, new[] { btn });
            ThemeManager.Apply(alt);
            Application.DoEvents();
            ExpectFillColor(errors, buttonText + "(Ocean)", btn, alt.Primary);
            VerifyNamedIcon(errors, btn, "refresh");
        }

        private static void VerifyNamedIcon(List<string> errors, FlatButton btn, string iconName)
        {
            if (btn.Icon == null)
            {
                errors.Add("icon null");
                return;
            }
            Image expected = IconCatalog.Named(iconName);
            if (expected == null)
                errors.Add("IconCatalog.Named(" + iconName + ") null");
            else if (!ReferenceEquals(btn.Icon, expected))
                errors.Add("icon khac " + iconName);
        }

        private static FlatButton FindFlatButtonByText(Control root, string exactText)
        {
            if (root == null)
                return null;
            var fb = root as FlatButton;
            if (fb != null && string.Equals(fb.Text, exactText, StringComparison.Ordinal))
                return fb;
            foreach (Control child in root.Controls)
            {
                FlatButton found = FindFlatButtonByText(child, exactText);
                if (found != null)
                    return found;
            }
            return null;
        }

        private static TabControl FindFirstTabControl(Control root)
        {
            if (root == null)
                return null;
            var tabs = root as TabControl;
            if (tabs != null)
                return tabs;
            foreach (Control child in root.Controls)
            {
                TabControl found = FindFirstTabControl(child);
                if (found != null)
                    return found;
            }
            return null;
        }
    }
}
