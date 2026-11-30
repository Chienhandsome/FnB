using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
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
    /// Selftest giao diện tab "Số phiếu" và hộp con "Cấu hình cách sinh &lt;chứng từ&gt;" (spec B.6-6).
    /// Đi qua sự kiện thật của control (SelectedIndex, PerformClick, gán Text), không gọi thẳng hàm nghiệp vụ.
    /// </summary>
    public static partial class SelfTest
    {
        private static void SoPhieuUiTests(string db)
        {
            ThemeTokens savedTheme = ThemeManager.Current;
            TemplateRowSnapshot snapPurchase = SnapshotTemplateRow(db, "SFORM", "Phiếu nhập kho");
            TemplateRowSnapshot snapManagePurchase = SnapshotTemplateRow(db, "SFORM", "Quản lý nhập kho");
            string savedLogKey = null;
            int savedLogInt = 0;
            bool hadLogKey = false;

            try
            {
                // Bật tạm lưu vết để kiểm việc ghi lưu vết khi đổi mẫu số phiếu, rồi hoàn lại trong finally.
                DbHelper.Read(db, conn =>
                {
                    DataTable dt = DbHelper.Table(conn, null,
                        "SELECT NAME, INTVALUE FROM SCONFIG WHERE NAME = @N", "@N", ActivityConstants.ConfigKey);
                    if (dt.Rows.Count > 0)
                    {
                        hadLogKey = true;
                        savedLogKey = DbHelper.Str(dt.Rows[0]["NAME"]);
                        savedLogInt = DbHelper.Int(dt.Rows[0]["INTVALUE"]);
                    }
                    return 0;
                });
                if (hadLogKey)
                {
                    BookingExec(db, "UPDATE SCONFIG SET INTVALUE = 30 WHERE NAME = @N", "@N", savedLogKey);
                    SystemConfig.Reload(db);
                }

                // Đặt TIMEMODIFIED cũ trước khi thử để chắc chắn TIMEMODIFIED đổi khi Ghi dữ liệu.
                DateTime oldMod = new DateTime(2020, 1, 1, 0, 0, 0);
                BookingExec(db, "UPDATE SFORM SET TIMEMODIFIED = @T WHERE NAME = 'Phiếu nhập kho' AND STATUS = 30", "@T", oldMod);

                var session = new UserSession
                {
                    UserId = "selftest_sp_ui",
                    UserName = "selftest_sp_ui",
                    DisplayName = "Selftest Số Phiếu",
                    IsAdmin = true,
                    DatabasePath = db,
                    Permissions = new FunctionPermissions(true)
                };

                string[] expectedLabels =
                {
                    "Báo giá",
                    "Hóa đơn nhà hàng",
                    "Phiếu nhập kho",
                    "Phiếu xuất kho",
                    "Phiếu chuyển kho",
                    "Phiếu kiểm kê",
                    "Đặt hàng",
                    "Phiếu thu",
                    "Phiếu chi",
                    "Phiếu thu công nợ",
                    "Bảng lương"
                };

                bool tabRowsOk = false;
                bool dialogEventsOk = false;
                bool dialogLayoutAndThemeOk = false;
                bool updatedBoxOk = false;
                string newTemplate = "PNK(dd)(MM)(yy)-(****)";
                string detailNote = "";

                using (var cfg = new ConfigDialog(session))
                {
                    cfg.StartPosition = FormStartPosition.Manual;
                    cfg.ShowInTaskbar = false;
                    cfg.Location = new Point(-20000, -20000);
                    cfg.Show();
                    Application.DoEvents();
                    try
                    {
                        int grpIdx = cfg.GroupsListForTest.Items.IndexOf(ConfigViewModel.NumberTemplatesGroupName);
                        if (grpIdx >= 0)
                        {
                            cfg.GroupsListForTest.SelectedIndex = grpIdx;
                            Application.DoEvents();
                        }

                        bool labelsMatch = cfg.NumberTemplateLabelsForTest.Count == expectedLabels.Length;
                        for (int i = 0; labelsMatch && i < expectedLabels.Length; i++)
                        {
                            if (cfg.NumberTemplateLabelsForTest[i] != expectedLabels[i])
                                labelsMatch = false;
                        }

                        bool allReadOnly = cfg.NumberTemplateBoxesForTest.Count == 11;
                        foreach (KeyValuePair<DocumentNumberKind, TextBox> kv in cfg.NumberTemplateBoxesForTest)
                        {
                            if (!kv.Value.ReadOnly)
                                allReadOnly = false;
                        }

                        bool invoiceRo = cfg.NumberTemplateBoxesForTest.ContainsKey(DocumentNumberKind.RestaurantInvoice)
                            && cfg.NumberTemplateBoxesForTest[DocumentNumberKind.RestaurantInvoice].Text == DocumentNumberDefaults.RestaurantInvoice
                            && !cfg.NumberTemplateButtonsForTest[DocumentNumberKind.RestaurantInvoice].Enabled;
                        bool payrollDisabled = cfg.NumberTemplateBoxesForTest.ContainsKey(DocumentNumberKind.Payroll)
                            && cfg.NumberTemplateBoxesForTest[DocumentNumberKind.Payroll].Text == ""
                            && !cfg.NumberTemplateButtonsForTest[DocumentNumberKind.Payroll].Enabled;
                        bool purchaseEnabled = cfg.NumberTemplateButtonsForTest.ContainsKey(DocumentNumberKind.Purchase)
                            && cfg.NumberTemplateButtonsForTest[DocumentNumberKind.Purchase].Enabled;

                        tabRowsOk = grpIdx >= 0 && labelsMatch && allReadOnly && invoiceRo && payrollDisabled && purchaseEnabled;

                        // Mở hộp con bằng PerformClick thật trên nút "..." của dòng "Phiếu nhập kho".
                        cfg.NumberDialogOpenerForTest = dlg =>
                        {
                            dlg.SuppressPopup = true;
                            ShowDialogOffscreen(dlg);
                            try
                            {
                                bool titleOk = dlg.Text == "Cấu hình cách sinh Phiếu nhập kho";
                                bool selectedAllOk = dlg.TemplateBoxForTest.SelectionLength == dlg.TemplateBoxForTest.Text.Length
                                    && dlg.TemplateBoxForTest.Text.Length > 0;
                                bool noticeHiddenInit = !dlg.ChangeNoticeLabelForTest.Visible;

                                // 1. Mẫu trống -> hiện đúng chữ gốc + khóa nút Ghi.
                                dlg.TemplateBoxForTest.Text = "";
                                Application.DoEvents();
                                bool emptyOk = dlg.InfoLabelForTest.Text == DocumentNumber.MissingPlaceholderError
                                    && !dlg.SaveButtonForTest.Enabled
                                    && !dlg.ChangeNoticeLabelForTest.Visible;

                                // 2. Thiếu (*) -> hiện đúng chữ gốc + khóa nút Ghi.
                                dlg.TemplateBoxForTest.Text = "PT(yy)";
                                Application.DoEvents();
                                bool missingOk = dlg.InfoLabelForTest.Text == DocumentNumber.MissingPlaceholderError
                                    && !dlg.SaveButtonForTest.Enabled;

                                // 3. 10 dấu sao -> hiện đúng chữ gốc + khóa nút Ghi.
                                dlg.TemplateBoxForTest.Text = "PT(**********)";
                                Application.DoEvents();
                                bool tenOk = dlg.InfoLabelForTest.Text == DocumentNumber.StarLengthExceededError
                                    && !dlg.SaveButtonForTest.Enabled;

                                // 4. > 36 ký tự -> khóa nút Ghi.
                                dlg.TemplateBoxForTest.Text = "ABCDEFGHIJ1234567890ABCDEFGHIJ123(***)";
                                Application.DoEvents();
                                bool tooLongOk = !dlg.SaveButtonForTest.Enabled
                                    && dlg.InfoLabelForTest.Text == DocumentNumber.TemplateTooLongError;

                                // 5. Hai nhóm (*) -> chấp nhận, dòng thông tin chỉ tính nhóm đầu.
                                dlg.TemplateBoxForTest.Text = "A(**)B(**)";
                                Application.DoEvents();
                                bool twoGroupOk = dlg.SaveButtonForTest.Enabled
                                    && dlg.InfoLabelForTest.Text == "Có 99 chuỗi từ A01B(**) đến A99B(**)";

                                // 6. Mẫu PTX(yyyy)(MM)-(***) -> dòng thông tin giữ nguyên token ngày.
                                dlg.TemplateBoxForTest.Text = "PTX(yyyy)(MM)-(***)";
                                Application.DoEvents();
                                bool ptxOk = dlg.SaveButtonForTest.Enabled
                                    && dlg.InfoLabelForTest.Text == "Có 999 chuỗi từ PTX(yyyy)(MM)-001 đến PTX(yyyy)(MM)-999";

                                // 7. Đổi sang mẫu mới hợp lệ PNK(dd)(MM)(yy)-(****) -> hiện dòng nhắc B5, mở nút Ghi.
                                dlg.TemplateBoxForTest.Text = newTemplate;
                                Application.DoEvents();
                                bool newValidOk = dlg.SaveButtonForTest.Enabled
                                    && dlg.InfoLabelForTest.Text == "Có 9999 chuỗi từ PNK(dd)(MM)(yy)-0001 đến PNK(dd)(MM)(yy)-9999"
                                    && dlg.ChangeNoticeLabelForTest.Visible
                                    && dlg.ChangeNoticeLabelForTest.Text == DocumentNumber.ChangeNoticeText;

                                // Kiểm cỡ vừa 1366x768 ở 150% DPI, không cuộn dọc, đổi theme không lỗi.
                                float scale = dlg.DeviceDpi / 96f;
                                ThemeManager.Apply(BuiltInThemes.Ocean);
                                Application.DoEvents();
                                bool colorApplied = dlg.InfoLabelForTest.ForeColor == BuiltInThemes.Ocean.Info;
                                ThemeManager.Apply(savedTheme);
                                Application.DoEvents();

                                dialogLayoutAndThemeOk = colorApplied
                                    && !dlg.AutoScroll
                                    && !dlg.VerticalScroll.Visible
                                    && (dlg.ClientSize.Height / scale) * 1.5f <= 740f
                                    && (dlg.ClientSize.Width / scale) * 1.5f <= 1320f;

                                dialogEventsOk = titleOk && selectedAllOk && noticeHiddenInit
                                    && emptyOk && missingOk && tenOk && tooLongOk && twoGroupOk && ptxOk && newValidOk;

                                detailNote = "title=" + titleOk + ", sel=" + selectedAllOk
                                    + ", empty=" + emptyOk + ", miss=" + missingOk + ", ten=" + tenOk
                                    + ", long=" + tooLongOk + ", two=" + twoGroupOk + ", ptx=" + ptxOk
                                    + ", new=" + newValidOk;

                                // Bấm nút "Ghi dữ liệu" thật.
                                dlg.SaveButtonForTest.PerformClick();
                                Application.DoEvents();
                                return !string.IsNullOrEmpty(dlg.SavedTemplate) ? DialogResult.OK : DialogResult.Cancel;
                            }
                            finally
                            {
                                if (!dlg.IsDisposed)
                                    dlg.Close();
                            }
                        };

                        if (purchaseEnabled)
                        {
                            cfg.NumberTemplateButtonsForTest[DocumentNumberKind.Purchase].PerformClick();
                            Application.DoEvents();
                        }

                        updatedBoxOk = cfg.NumberTemplateBoxesForTest.ContainsKey(DocumentNumberKind.Purchase)
                            && cfg.NumberTemplateBoxesForTest[DocumentNumberKind.Purchase].Text == newTemplate;
                    }
                    finally
                    {
                        cfg.Close();
                    }
                }

                // Kiểm DB sau khi bấm "Ghi dữ liệu": đúng dòng "Phiếu nhập kho" đổi + TIMEMODIFIED đổi,
                // dòng "Quản lý nhập kho" KHÔNG đổi, phiếu nhập kho sinh ngay sau dùng mẫu mới.
                TemplateRowSnapshot afterPurchase = SnapshotTemplateRow(db, "SFORM", "Phiếu nhập kho");
                TemplateRowSnapshot afterManage = SnapshotTemplateRow(db, "SFORM", "Quản lý nhập kho");
                bool purchaseRowChanged = afterPurchase.Exists
                    && Convert.ToString(afterPurchase.NoTemplate) == newTemplate
                    && afterPurchase.TimeModified != null
                    && Convert.ToDateTime(afterPurchase.TimeModified) > oldMod
                    && Convert.ToString(afterPurchase.UserModifiedId) == "selftest_sp_ui";
                bool manageRowUntouched = !snapManagePurchase.Exists
                    || (Convert.ToString(afterManage.NoTemplate) == Convert.ToString(snapManagePurchase.NoTemplate)
                        && Equals(afterManage.TimeModified, snapManagePurchase.TimeModified));

                DateTime genDate = new DateTime(2094, 5, 6);
                string generatedAfterSave = new PurchaseRepository(db).GenerateNumber(genDate);

                int logCount = hadLogKey
                    ? BookingCount(db,
                        "SELECT COUNT(*) FROM TLUUVET WHERE USERCREATEDID = 'selftest_sp_ui' AND CHUCNANG = 'Cấu hình toàn hệ thống' AND BAN = 'Phiếu nhập kho'")
                    : 1;

                Check("Số phiếu B.6-6: tab Số phiếu đủ 11 dòng ReadOnly, Hóa đơn nhà hàng & Bảng lương khóa nút ..., mở hộp bằng PerformClick",
                    tabRowsOk && dialogLayoutAndThemeOk,
                    SingleLine("tab=" + tabRowsOk + ", layoutTheme=" + dialogLayoutAndThemeOk));

                Check("Số phiếu B.6-6: hộp kiểm khi gõ (trống/thiếu (*)/10 sao/>36/2 nhóm/PTX/PNK), khóa nút Ghi, hiện nhắc B5, Ghi cập nhật đúng dòng SFORM và sinh số mới ngay",
                    dialogEventsOk && updatedBoxOk && purchaseRowChanged && manageRowUntouched
                    && generatedAfterSave == "PNK060594-0001" && logCount >= 1,
                    SingleLine(detailNote + ", box=" + updatedBoxOk + ", db=" + purchaseRowChanged
                        + ", mgmt=" + manageRowUntouched + ", gen=" + generatedAfterSave + ", log=" + logCount));
            }
            finally
            {
                ThemeManager.Apply(savedTheme);
                RestoreTemplateRow(db, snapPurchase);
                RestoreTemplateRow(db, snapManagePurchase);
                BookingExec(db, "DELETE FROM TLUUVET WHERE USERCREATEDID = 'selftest_sp_ui'");
                if (hadLogKey)
                {
                    BookingExec(db, "UPDATE SCONFIG SET INTVALUE = @V WHERE NAME = @N", "@V", savedLogInt, "@N", savedLogKey);
                    SystemConfig.Reload(db);
                }
            }

            // B.6-8: xác nhận mẫu SFORM đã được hoàn trả nguyên trạng sau khi chạy selftest.
            TemplateRowSnapshot finalPurchase = SnapshotTemplateRow(db, "SFORM", "Phiếu nhập kho");
            Check("Số phiếu B.6-8: dọn dữ liệu mẫu và hoàn trả NOTEMPLATE về nguyên trạng sau khi chạy",
                Convert.ToString(finalPurchase.NoTemplate) == Convert.ToString(snapPurchase.NoTemplate),
                SingleLine("restored=" + Convert.ToString(finalPurchase.NoTemplate)));
        }
    }
}
