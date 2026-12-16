using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows.Forms;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Controls;
using Kazuko_FnB.UI.Dialogs;

namespace Kazuko_FnB.UI.Diagnostics
{
    public static partial class SelfTest
    {
        // Tiêu chí 3, 4: tự tạo kho mẫu trên DB, bấm nút Tải thật thấy kho mới & dọn sạch;
        // kiểm STABLEDESC tồn tại cho các bảng danh mục B2 và CatalogHostDialog mở được BookingListView (Phương thức đặt phòng).
        private static void ComboFooterB2_Test4_RealDbReloadAndCatalogHosts(string db, UserSession admin)
        {
            AppSession.Current = admin;
            var whSvc = new WarehouseService(admin);
            var formRepo = new FormRepository(db);
            string tempWhId = null;
            var failures = new List<string>();
            try
            {
                List<LookupItem> stores = formRepo.LoadAll(StoreText.TableName);
                string storeId = stores.Count > 0 ? stores[0].Id : null;
                using (var dlg = new PurchaseEditDialog(admin, null) { SuppressPopup = true })
                {
                    ShowDialogOffscreen(dlg);
                    try
                    {
                        if (string.IsNullOrEmpty(storeId))
                        {
                            failures.Add("noStoreForSeedWh");
                        }
                        else
                        {
                            string suffix = Guid.NewGuid().ToString("N").Substring(0, 8);
                            WarehouseRow row = WarehouseRow.NewDefault();
                            row.Name = "Kho B2 " + suffix;
                            row.StoreId = storeId;
                            WarehouseSaveResult saved = whSvc.Save(row);
                            if (!saved.Ok || string.IsNullOrEmpty(saved.SavedId))
                            {
                                failures.Add("seedWhFailed:" + (saved.ErrorMessage ?? ""));
                            }
                            else
                            {
                                tempWhId = saved.SavedId;
                                LookupCombo cbo = dlg.WarehouseComboForTest;
                                cbo.OpenPopup();
                                Application.DoEvents();
                                if (cbo.PopupForTest == null || !cbo.PopupForTest.Visible)
                                {
                                    failures.Add("purchaseWhPopupNotOpen");
                                }
                                else
                                {
                                    cbo.PopupForTest.ReloadButtonForTest.PerformClick();
                                    Application.DoEvents();
                                    bool foundInCombo = false;
                                    foreach (object obj in cbo.Items)
                                    {
                                        var item = obj as LookupItem;
                                        if (item != null && string.Equals(item.Id, tempWhId, StringComparison.Ordinal))
                                        {
                                            foundInCombo = true;
                                            break;
                                        }
                                    }
                                    if (!foundInCombo)
                                        failures.Add("reloadedComboMissingNewWh");
                                    cbo.ClosePopup();
                                }
                            }
                        }
                    }
                    finally { dlg.Close(); }
                }

                // Kiểm STABLEDESC tồn tại cho đủ 6 bảng CatalogView đích của B2.
                var catRepo = new CatalogRepository(db);
                string[] b2Tables =
                {
                    WarehouseText.TableName,
                    StoreText.TableName,
                    CatalogKeys.Room,
                    ShiftText.TableName,
                    CatalogKeys.BankAccount,
                    CatalogKeys.CashReason
                };
                string whStableId = null;
                foreach (string tbl in b2Tables)
                {
                    string sid = catRepo.FindIdByTable(tbl);
                    if (string.IsNullOrEmpty(sid))
                        failures.Add("missingStableDesc:" + tbl);
                    else if (string.Equals(tbl, WarehouseText.TableName, StringComparison.OrdinalIgnoreCase))
                        whStableId = sid;
                }

                // Kiểm CatalogHostDialog cho Kho hàng dựng đúng WarehouseCatalogView, tiêu đề chữ hoa và dòng phụ.
                if (!string.IsNullOrEmpty(whStableId))
                {
                    using (CatalogHostDialog hostDlg = WarehouseCatalogView.CreateHostDialog(admin, null))
                    {
                        ShowDialogOffscreen(hostDlg);
                        try
                        {
                            string expectedTitle = WarehouseText.CatalogTitle.ToUpper(CultureInfo.GetCultureInfo("vi-VN"));
                            if (!(hostDlg.ContentViewForTest is WarehouseCatalogView))
                                failures.Add("hostNotWarehouseCatalogView");
                            if (hostDlg.Text != expectedTitle)
                                failures.Add("whHostTitle=" + hostDlg.Text);
                            if (hostDlg.SubtitleDisplayForTest != WarehouseText.CatalogSubtitle)
                                failures.Add("whHostSub=" + hostDlg.SubtitleDisplayForTest);
                        }
                        finally { hostDlg.Close(); }
                    }
                }

                // Kiểm CatalogHostDialog dựng BookingListView cho danh mục Phương thức đặt phòng.
                var bookingView = new BookingListView(db);
                using (var hostDlg = new CatalogHostDialog(
                    bookingView,
                    BookingText.FunctionName,
                    delegate(ThemeTokens t) { bookingView.ApplyTheme(t); }))
                {
                    ShowDialogOffscreen(hostDlg);
                    try
                    {
                        string expectedTitle = BookingText.FunctionName.ToUpper(CultureInfo.GetCultureInfo("vi-VN"));
                        if (!(hostDlg.ContentViewForTest is BookingListView))
                            failures.Add("hostNotBookingListView");
                        if (hostDlg.Text != expectedTitle)
                            failures.Add("bookingHostTitle=" + hostDlg.Text);
                    }
                    finally { hostDlg.Close(); }
                }
            }
            finally
            {
                if (!string.IsNullOrEmpty(tempWhId))
                    whSvc.Delete(tempWhId);
            }

            Check("ComboFooterB2 (live) Tiêu chí 3&4: bấm Tải thật nạp được Kho mới thêm, đủ 6 bảng STABLEDESC và CatalogHostDialog Kho/Đặt hàng đúng chế độ",
                failures.Count == 0,
                FormatB1Detail(failures, 8));
        }
    }
}
