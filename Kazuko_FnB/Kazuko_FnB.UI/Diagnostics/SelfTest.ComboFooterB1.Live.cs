using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows.Forms;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.UI.Controls;
using Kazuko_FnB.UI.Dialogs;

namespace Kazuko_FnB.UI.Diagnostics
{
    public static partial class SelfTest
    {
        // Tiêu chí 3, 4, 12: tự tạo bản ghi mẫu trên DB, bấm nút Tải thật thấy bản ghi mới & dọn sạch;
        // kiểm STABLEDESC tồn tại cho cả 6 danh mục B1 và CatalogHostDialog mở đúng chế độ Khách hàng.
        private static void ComboFooterB1_Test4_RealDbReloadAndCatalogHost(string db, UserSession admin)
        {
            AppSession.Current = admin;
            var custRepo = new CustomerRepository(db);
            string tempCustId = null;
            var failures = new List<string>();
            try
            {
                using (var dlg = new BookingEditDialog(admin, null, null) { SuppressPopup = true })
                {
                    ShowDialogOffscreen(dlg);
                    try
                    {
                        var row = CustomerRow.NewDefault();
                        string suffix = Guid.NewGuid().ToString("N").Substring(0, 8);
                        row.Code = "KHB1_" + suffix;
                        row.Name = "Khach B1 " + suffix;
                        CustomerSaveResult saved = custRepo.SaveCustomer(row, admin.UserId, new CustomerSaveOptions());
                        if (!saved.Ok || string.IsNullOrEmpty(saved.SavedId))
                        {
                            failures.Add("seedCustFailed:" + (saved.ErrorMessage ?? ""));
                        }
                        else
                        {
                            tempCustId = saved.SavedId;
                            LookupCombo cbo = dlg.CustomerComboForTest;
                            cbo.OpenPopup();
                            Application.DoEvents();
                            if (cbo.PopupForTest == null || !cbo.PopupForTest.Visible)
                            {
                                failures.Add("bookingPopupNotOpen");
                            }
                            else
                            {
                                cbo.PopupForTest.ReloadButtonForTest.PerformClick();
                                Application.DoEvents();
                                bool foundInCombo = false;
                                foreach (object obj in cbo.Items)
                                {
                                    var item = obj as LookupItem;
                                    if (item != null && string.Equals(item.Id, tempCustId, StringComparison.Ordinal))
                                    {
                                        foundInCombo = true;
                                        break;
                                    }
                                }
                                if (!foundInCombo)
                                    failures.Add("reloadedComboMissingNewCust");
                                cbo.ClosePopup();
                            }
                        }
                    }
                    finally { dlg.Close(); }
                }

                // Kiểm STABLEDESC tồn tại cho đủ 6 bảng danh mục đích của B1.
                var catRepo = new CatalogRepository(db);
                string[] b1Tables =
                {
                    "DKHACHHANG",
                    EmployeeText.TableName,
                    SupplierText.TableName,
                    PrepaidCardText.TableName,
                    GiftVoucherText.TableName,
                    WifiPasswordText.TableName
                };
                string custStableId = null;
                foreach (string tbl in b1Tables)
                {
                    string sid = catRepo.FindIdByTable(tbl);
                    if (string.IsNullOrEmpty(sid))
                        failures.Add("missingStableDesc:" + tbl);
                    else if (tbl == "DKHACHHANG")
                        custStableId = sid;
                }

                // Kiểm CatalogHostDialog cho Khách hàng dựng đúng chế độ CustomerMode và tiêu đề chữ hoa (Tiêu chí 12).
                if (!string.IsNullOrEmpty(custStableId))
                {
                    using (var hostDlg = new CatalogHostDialog(db, custStableId, CustomerText.FunctionName))
                    {
                        ShowDialogOffscreen(hostDlg);
                        try
                        {
                            string expectedTitle = CustomerText.FunctionName.ToUpper(CultureInfo.GetCultureInfo("vi-VN"));
                            if (hostDlg.ViewForTest == null || !hostDlg.ViewForTest.IsCustomerModeForTest)
                                failures.Add("hostNotCustomerMode");
                            if (hostDlg.Text != expectedTitle)
                                failures.Add("hostTitle=" + hostDlg.Text);
                        }
                        finally { hostDlg.Close(); }
                    }
                }
            }
            finally
            {
                if (!string.IsNullOrEmpty(tempCustId))
                    custRepo.DeleteCustomer(tempCustId);
            }

            Check("ComboFooterB1 (live) Tiêu chí 3,4&12: bấm Tải thật nạp được KH mới thêm, đủ 6 bảng STABLEDESC và CatalogHostDialog Khách hàng đúng chế độ",
                failures.Count == 0,
                FormatB1Detail(failures, 7));
        }
    }
}
