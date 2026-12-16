using System;
using System.Collections.Generic;
using System.Windows.Forms;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Controls;
using Kazuko_FnB.UI.Dialogs;

namespace Kazuko_FnB.UI.Diagnostics
{
    /// <summary>
    /// Selftest Đợt 1 của spec docs/specs/danh-muc-hop-thoai/index.md:
    /// Lý do thu chi (DLYDOTHUCHI), Tài khoản ngân hàng (DTAIKHOANNGANHANG), Ca làm việc (DCALAMVIEC)
    /// dùng chung nền SimpleCatalogView, mở cùng hộp thoại gọn từ Menu / nút Danh mục / --render-screen,
    /// Giá trị mặc định (STABLEDESC.DEFAULTID). Phần lọc ITEMTYPE 1 &amp; 2, phân quyền, luật chặn xóa và đổi theme
    /// đặt tại <c>SelfTest.HopDanhMucD1.Part2.cs</c>.
    /// </summary>
    public static partial class SelfTest
    {
        private static void HopDanhMucD1Tests(string db)
        {
            UserSession savedSession = AppSession.Current;
            ThemeTokens savedTheme = ThemeManager.Current;
            try
            {
                var admin = new UserSession
                {
                    UserId = "selftest_hdmd1",
                    UserName = "selftest_hdmd1",
                    DisplayName = "Selftest HopDanhMuc D1",
                    IsAdmin = true,
                    DatabasePath = db,
                    Permissions = new FunctionPermissions(true)
                };
                AppSession.Current = admin;

                HopDanhMucD1_EntryPointsAndLayout(admin);
                HopDanhMucD1_DefaultValueAndClearOnDelete(db, admin);
                HopDanhMucD1_ExcludeFolderAndSeparator(db, admin);
                HopDanhMucD1_PermissionsRulesAndTheme(db, admin);
            }
            finally
            {
                ThemeManager.Apply(savedTheme);
                AppSession.Current = savedSession;
            }
        }

        // Spec §5 #1, #2, #3, #8: Menu, CatalogLinks và --render-screen (catalog:...) mở cùng hộp thoại gọn
        // đúng tiêu đề/phụ đề, 2 cột (ảnh+tên), 5 nút, nút Đóng, không cuộn dọc và không tràn nút ở 1366×768.
        private static void HopDanhMucD1_EntryPointsAndLayout(UserSession admin)
        {
            VerifySimpleCatalogEntryPoints<CashReasonCatalogView>(
                admin,
                VoucherConstants.FunctionReasonCatalog,
                VoucherConstants.ReasonTableName,
                "LÝ DO THU CHI",
                VoucherConstants.ReasonCatalogSubtitle,
                "Tên lý do",
                () => CatalogLinks.CashReasons(admin, () => new List<LookupItem>()),
                h => CashReasonCatalogView.HostDialogOpenerForTest = h,
                () => CashReasonCatalogView.HostDialogOpenerForTest,
                "Hộp danh mục Đ1 (Lý do thu chi)");

            VerifySimpleCatalogEntryPoints<BankAccountCatalogView>(
                admin,
                VoucherConstants.FunctionBankAccountCatalog,
                VoucherConstants.BankTableName,
                "TÀI KHOẢN NGÂN HÀNG",
                VoucherConstants.BankCatalogSubtitle,
                "Tên tài khoản",
                () => CatalogLinks.BankAccounts(admin, () => new List<LookupItem>()),
                h => BankAccountCatalogView.HostDialogOpenerForTest = h,
                () => BankAccountCatalogView.HostDialogOpenerForTest,
                "Hộp danh mục Đ1 (Tài khoản ngân hàng)");

            VerifySimpleCatalogEntryPoints<ShiftCatalogView>(
                admin,
                ShiftText.FunctionName,
                ShiftText.TableName,
                "CA LÀM VIỆC",
                ShiftText.CatalogSubtitle,
                "Tên ca làm việc",
                () => CatalogLinks.Shifts(admin, () => new List<LookupItem>()),
                h => ShiftCatalogView.HostDialogOpenerForTest = h,
                () => ShiftCatalogView.HostDialogOpenerForTest,
                "Hộp danh mục Đ1 (Ca làm việc)");
        }

        private static void VerifySimpleCatalogEntryPoints<TView>(
            UserSession admin,
            string menuTitle,
            string tableName,
            string expectedUpperTitle,
            string expectedSubtitle,
            string expectedNameHeader,
            Func<LookupCatalogLink> buildLink,
            Action<Func<IWin32Window, CatalogHostDialog, DialogResult>> setHostOpener,
            Func<Func<IWin32Window, CatalogHostDialog, DialogResult>> getHostOpener,
            string label)
            where TView : SimpleCatalogView
        {
            MenuNode menuNode = FindMenuLeafByTitle(MainMenuBuilder.Build(admin).Roots, menuTitle);
            bool menuOk = false, linkOk = false, previewOk = false, layoutOk = false;
            string detail = "";

            Func<IWin32Window, Form, DialogResult> prevModal = ScreenFactory.ModalDialogOpenerForTest;
            Func<IWin32Window, CatalogHostDialog, DialogResult> prevHost = getHostOpener();
            try
            {
                ScreenFactory.ModalDialogOpenerForTest = (owner, dlg) =>
                {
                    var host = dlg as CatalogHostDialog;
                    if (host == null) return DialogResult.Cancel;
                    ShowDialogOffscreen(host);
                    try { menuOk = InspectSimpleCatalogHost<TView>(host, expectedUpperTitle, expectedSubtitle, expectedNameHeader, out layoutOk, out detail); }
                    finally { host.Close(); }
                    return DialogResult.Cancel;
                };
                menuOk = menuNode != null && ScreenFactory.TryOpen(null, menuNode, admin) && menuOk;

                setHostOpener((owner, host) =>
                {
                    ShowDialogOffscreen(host);
                    try
                    {
                        bool lOk; string d;
                        linkOk = InspectSimpleCatalogHost<TView>(host, expectedUpperTitle, expectedSubtitle, expectedNameHeader, out lOk, out d);
                    }
                    finally { host.Close(); }
                    return DialogResult.Cancel;
                });
                LookupCatalogLink link = buildLink();
                if (link.OpenCatalog != null) link.OpenCatalog(null);

                using (Form prevForm = ScreenFactory.Create("catalog:" + tableName, admin))
                {
                    var host = prevForm as CatalogHostDialog;
                    if (host != null)
                    {
                        ShowDialogOffscreen(host);
                        try
                        {
                            bool pOk; string d;
                            previewOk = InspectSimpleCatalogHost<TView>(host, expectedUpperTitle, expectedSubtitle, expectedNameHeader, out pOk, out d) && pOk;
                        }
                        finally { host.Close(); }
                    }
                }
            }
            finally
            {
                ScreenFactory.ModalDialogOpenerForTest = prevModal;
                setHostOpener(prevHost);
            }

            Check(label + " - điểm vào & bố cục gọn: Menu, nút Danh mục và catalog:" + tableName + " mở cùng hộp ảnh+tên, 5 nút, Đóng, không cuộn dọc",
                menuOk && linkOk && previewOk && layoutOk,
                SingleLine("menu=" + menuOk + ", link=" + linkOk + ", preview=" + previewOk + ", layout=" + layoutOk + " " + detail));
        }

        private static bool InspectSimpleCatalogHost<TView>(
            CatalogHostDialog host,
            string expectedUpperTitle,
            string expectedSubtitle,
            string expectedNameHeader,
            out bool layoutOk,
            out string detail)
            where TView : SimpleCatalogView
        {
            layoutOk = false;
            detail = "";
            var view = host == null ? null : host.ContentViewForTest as TView;
            if (host == null || view == null)
                return false;
            DataGridView g = view.GridForTest;
            bool colsOk = g.Columns.Count == 2
                && g.Columns[0] is DataGridViewImageColumn
                && g.Columns[1] is DataGridViewTextBoxColumn
                && g.Columns[1].HeaderText == expectedNameHeader;
            bool btnsOk = view.AddButtonForTest.Visible && view.RemoveButtonForTest.Visible && view.EditButtonForTest.Visible
                && view.ReloadButtonForTest.Visible && view.TrashButtonForTest.Visible;
            bool chromeOk = host.HeaderDisplayTitleForTest == expectedUpperTitle
                && host.SubtitleDisplayForTest == expectedSubtitle
                && host.ExitButtonForTest != null && host.ExitButtonForTest.Text == "Đóng";
            bool noScroll = !host.VerticalScroll.Visible && !host.AutoScroll && !view.VerticalScroll.Visible
                && host.Height <= 728 && host.Width <= 1366;
            bool noBtnOverflow = view.TrashButtonForTest.Right <= view.ClientSize.Width + 2;
            layoutOk = colsOk && btnsOk && chromeOk && noScroll && noBtnOverflow;
            detail = "cols=" + g.Columns.Count + ", sz=" + host.Width + "x" + host.Height
                + ", trashR=" + view.TrashButtonForTest.Right + "/" + view.ClientSize.Width;
            return colsOk && chromeOk;
        }

        // Spec §5 #4: Đặt/xóa trống Giá trị mặc định ghi STABLEDESC.DEFAULTID; đưa vào thùng rác hoặc xóa vĩnh viễn mục mặc định đều xóa DEFAULTID.
        private static void HopDanhMucD1_DefaultValueAndClearOnDelete(string db, UserSession admin)
        {
            string tag = DbHelper.NewId().Substring(0, 8);
            var reasonRepo = new CashReasonRepository(db);
            var bankRepo = new BankAccountRepository(db);
            var shiftSvc = new ShiftService(admin);

            string r1 = null, r2 = null, b1 = null, b2 = null, s1 = null, s2 = null;
            string oldReasonDef = ReadTableDefaultId(db, CashReasonRepository.TableName);
            string oldBankDef = ReadTableDefaultId(db, BankAccountRepository.TableName);
            string oldShiftDef = ReadTableDefaultId(db, ShiftText.TableName);

            try
            {
                r1 = reasonRepo.Save(new CashReasonRow { Name = "LD Def A " + tag, IsIncome = true }, admin.UserId).SavedId;
                r2 = reasonRepo.Save(new CashReasonRow { Name = "LD Def B " + tag, IsIncome = false }, admin.UserId).SavedId;
                b1 = bankRepo.Save(new BankAccountRow { Name = "TK Def A " + tag }, admin.UserId).SavedId;
                b2 = bankRepo.Save(new BankAccountRow { Name = "TK Def B " + tag }, admin.UserId).SavedId;
                s1 = shiftSvc.Save(new ShiftRow { Name = "Ca Def A " + tag, FromTime = new DateTime(2000, 1, 1, 7, 0, 0), ToTime = new DateTime(2000, 1, 1, 11, 0, 0), SalaryRate = 100m }).SavedId;
                s2 = shiftSvc.Save(new ShiftRow { Name = "Ca Def B " + tag, FromTime = new DateTime(2000, 1, 1, 13, 0, 0), ToTime = new DateTime(2000, 1, 1, 17, 0, 0), SalaryRate = 100m }).SavedId;

                VerifyDefaultCycle(db, CashReasonRepository.TableName, () => CashReasonCatalogView.CreateHostDialog(admin, null), r1, r2, "Hộp danh mục Đ1 (Lý do thu chi)");
                VerifyDefaultCycle(db, BankAccountRepository.TableName, () => BankAccountCatalogView.CreateHostDialog(admin, null), b1, b2, "Hộp danh mục Đ1 (Tài khoản ngân hàng)");
                VerifyDefaultCycle(db, ShiftText.TableName, () => ShiftCatalogView.CreateHostDialog(admin, null), s1, s2, "Hộp danh mục Đ1 (Ca làm việc)");
            }
            finally
            {
                SetTableDefaultId(db, CashReasonRepository.TableName, oldReasonDef);
                SetTableDefaultId(db, BankAccountRepository.TableName, oldBankDef);
                SetTableDefaultId(db, ShiftText.TableName, oldShiftDef);
                CleanupRecycleRows(db, CashReasonRepository.TableName, r1, r2);
                CleanupRecycleRows(db, BankAccountRepository.TableName, b1, b2);
                CleanupRecycleRows(db, ShiftText.TableName, s1, s2);
            }
        }

        private static void VerifyDefaultCycle(
            string db, string tableName, Func<CatalogHostDialog> createHost, string idA, string idB, string label)
        {
            using (CatalogHostDialog host = createHost())
            {
                var view = (SimpleCatalogView)host.ContentViewForTest;
                view.SuppressPopupForTest = true;
                ShowDialogOffscreen(host);
                try
                {
                    SelectDefaultComboAndCommit(view.DefaultComboForTest, idA);
                    string afterSet = ReadTableDefaultId(db, tableName);

                    SelectDefaultComboAndCommit(view.DefaultComboForTest, null);
                    string afterClear = ReadTableDefaultId(db, tableName);

                    SelectDefaultComboAndCommit(view.DefaultComboForTest, idA);
                    bool selA = view.SelectRowByIdForTest(idA);
                    view.RemoveButtonForTest.PerformClick();
                    Application.DoEvents();
                    string afterRecycle = ReadTableDefaultId(db, tableName);
                    bool comboReset = view.DefaultComboForTest.SelectedIndex == 0;

                    bool selB = view.SelectRowByIdForTest(idB);
                    view.RemoveButtonForTest.PerformClick();
                    Application.DoEvents();
                    SetTableDefaultId(db, tableName, idB);
                    using (RecycleBinDialog trash = view.CreateTrashDialogForTest())
                    {
                        trash.SuppressConfirmForTest = true;
                        ShowDialogOffscreen(trash);
                        try
                        {
                            foreach (DataGridViewRow r in trash.GridForTest.Rows)
                            {
                                if (string.Equals(r.Tag as string, idB, StringComparison.Ordinal))
                                {
                                    trash.GridForTest.CurrentCell = r.Cells[0];
                                    break;
                                }
                            }
                            trash.DeleteButtonForTest.PerformClick();
                            Application.DoEvents();
                        }
                        finally { trash.Close(); }
                    }
                    string afterPermDel = ReadTableDefaultId(db, tableName);

                    Check(label + " - Giá trị mặc định: đặt/xóa STABLEDESC.DEFAULTID và tự xóa về trống khi chuyển thùng rác hoặc xóa vĩnh viễn",
                        afterSet == idA && string.IsNullOrEmpty(afterClear)
                        && selA && string.IsNullOrEmpty(afterRecycle) && comboReset
                        && selB && string.IsNullOrEmpty(afterPermDel),
                        SingleLine("set=" + (afterSet == idA) + ", clr=" + string.IsNullOrEmpty(afterClear)
                            + ", rec=" + string.IsNullOrEmpty(afterRecycle) + ", perm=" + string.IsNullOrEmpty(afterPermDel)));
                }
                finally { host.Close(); }
            }
        }
    }
}
