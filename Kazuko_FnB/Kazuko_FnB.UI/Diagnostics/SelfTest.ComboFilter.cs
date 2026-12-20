using System;
using System.Collections.Generic;
using System.IO;
using System.Windows.Forms;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.UI.Controls;
using Kazuko_FnB.UI.Dialogs;

namespace Kazuko_FnB.UI.Diagnostics
{
    /// <summary>
    /// Selftest chức năng combo-loc-danh-muc (docs/specs/combo-loc-chan-them-tai-danh-muc/index.md):
    /// phần 1 — hàm điều phối, kiểm tra dùng chung, nhóm Cửa hàng (10 ô) và nhóm Kho hàng (5 ô).
    /// Nhóm Nhân viên (7 ô), Khu vực (1 ô) và kiểm Tải/quyền phạm vi đặt ở <c>SelfTest.ComboFilter.Part2.cs</c>.
    /// </summary>
    public static partial class SelfTest
    {
        private static void ComboFilterTests(string db)
        {
            UserSession saved = AppSession.Current;
            try
            {
                UserSession admin = CreateComboFilterSession(db, true);
                UserSession viewOnly = CreateComboFilterSession(db, false);

                ComboFilter_Test1_StoreCombos(db, admin, viewOnly);
                ComboFilter_Test2_WarehouseCombos(admin, viewOnly);
                ComboFilter_Test3_EmployeeCombos(db, admin, viewOnly);
                ComboFilter_Test4_AreaCombo(db, admin, viewOnly);
                ComboFilter_Test5_ReloadFallbackAndPermissionScope(db);
            }
            finally
            {
                AppSession.Current = saved;
            }
        }

        private static UserSession CreateComboFilterSession(string db, bool admin)
        {
            var perms = new FunctionPermissions(admin);
            if (!admin)
            {
                perms.Add("fn_ch", StoreText.FunctionName, RoleModes.View);
                perms.Add("fn_kho", WarehouseText.FunctionName, RoleModes.View);
                perms.Add("fn_nv", EmployeeText.FunctionName, RoleModes.View);
                perms.Add("fn_kv", RoomRules.FunctionName, RoleModes.View);
                perms.Add("fn_pt", "Danh mục phiếu thu", RoleModes.View);
                perms.Add("fn_nk", PurchaseConstants.FunctionName, RoleModes.View);
                perms.Add("fn_ck", StockDocumentConstants.TransferFunctionName, RoleModes.View);
                perms.Add("fn_kk", StockTakeConstants.FunctionName, RoleModes.View);
                perms.Add("fn_tu", SalaryAdvanceText.FunctionName, RoleModes.View);
                perms.Add("fn_tp", RewardPenaltyText.FunctionName, RoleModes.View);
            }
            var stores = new List<StoreRecord>();
            try
            {
                foreach (LookupItem st in new FormRepository(db).LoadAll("DCUAHANG"))
                    stores.Add(new StoreRecord { Id = st.Id, Name = st.Name });
            }
            catch (DataAccessException) { }
            return new UserSession
            {
                UserId = admin ? "selftest_cf_adm" : "selftest_cf_ro",
                UserName = admin ? "selftest_cf_adm" : "selftest_cf_ro",
                DisplayName = admin ? "Admin ComboFilter" : "ViewOnly ComboFilter",
                IsAdmin = admin,
                DatabasePath = db,
                Stores = stores,
                Permissions = perms
            };
        }

        private static void RunInOffscreenHost(Control view, Action body)
        {
            using (Form host = CreateOffscreenHostForm(1180, 700))
            using (view)
            {
                view.Dock = DockStyle.Fill;
                host.Controls.Add(view);
                ShowDialogOffscreen(host);
                try { body(); }
                finally { host.Close(); }
            }
        }

        private static void VerifyFilterCombo(
            ComboBox raw,
            string expectedKey,
            bool hasAllItem,
            bool expectAddEdit,
            bool expectView,
            bool openPopupCheck,
            List<string> failures,
            string label)
        {
            var combo = raw as LookupCombo;
            if (combo == null)
            {
                failures.Add(label + ":notLookupCombo");
                return;
            }
            LookupCatalogLink lnk = combo.CatalogLink;
            if (lnk == null)
            {
                failures.Add(label + ":linkNull");
                return;
            }
            if (!string.Equals(lnk.CatalogKey, expectedKey, StringComparison.OrdinalIgnoreCase))
                failures.Add(label + ":key=" + (lnk.CatalogKey ?? "null"));
            if (lnk.LoadItems == null || lnk.OpenAdd == null || lnk.OpenEdit == null || lnk.OpenCatalog == null)
                failures.Add(label + ":handlersNull");
            if (lnk.ResolveCanAdd() != expectAddEdit)
                failures.Add(label + ":canAdd=" + lnk.ResolveCanAdd());
            if (lnk.ResolveCanEdit() != expectAddEdit)
                failures.Add(label + ":canEdit=" + lnk.ResolveCanEdit());
            if (lnk.ResolveCanView() != expectView)
                failures.Add(label + ":canView=" + lnk.ResolveCanView());

            if (hasAllItem)
            {
                if (lnk.IsEditableItem(""))
                    failures.Add(label + ":emptyMustNotBeEditable");
                if (!lnk.IsEditableItem("sample-record-id"))
                    failures.Add(label + ":recordMustBeEditable");
                if (combo.Items.Count == 0 || !(combo.Items[0] is LookupItem) || !string.IsNullOrEmpty(((LookupItem)combo.Items[0]).Id))
                    failures.Add(label + ":firstNotEmptyLookupItem");
            }
            else if (lnk.CanEditItem != null || !lnk.IsEditableItem("sample-record-id"))
            {
                failures.Add(label + ":shouldNotWrapForFilter");
            }

            if (openPopupCheck)
            {
                if (hasAllItem && combo.Items.Count > 0)
                    combo.SelectedIndex = 0;
                combo.OpenPopup();
                Application.DoEvents();
                try
                {
                    LookupFooterPopup pop = combo.PopupForTest;
                    if (pop == null || !pop.Visible)
                        failures.Add(label + ":popupNotShown");
                    else
                    {
                        if (hasAllItem && pop.EditButtonForTest.Enabled)
                            failures.Add(label + ":editEnabledOnAll");
                        if (pop.AddButtonForTest.Enabled != expectAddEdit)
                            failures.Add(label + ":addBtn=" + pop.AddButtonForTest.Enabled);
                        if (!pop.ReloadButtonForTest.Enabled)
                            failures.Add(label + ":reloadDisabled");
                        if (pop.CatalogButtonForTest.Enabled != expectView)
                            failures.Add(label + ":catBtn=" + pop.CatalogButtonForTest.Enabled);
                    }
                }
                finally { combo.ClosePopup(); }
            }
        }

        // Tiêu chí 1, 2, 3 & 7 (nhóm Cửa hàng — 10 ô): LookupCombo + CatalogKeys.Store + chặn Sửa mục "Tất cả" + quyền nút.
        private static void ComboFilter_Test1_StoreCombos(string db, UserSession admin, UserSession viewOnly)
        {
            var failures = new List<string>();
            int checkedCount = 0;
            string tempDir = Path.Combine(Path.GetTempPath(), "kazuko-cf-store-" + Guid.NewGuid().ToString("N"));
            try
            {
                Directory.CreateDirectory(tempDir);
                string tempDb = Path.Combine(tempDir, "MAIN_CF.FDB");
                File.Copy(db, tempDb, true);
                UserSession tempAdmin = CreateComboFilterSession(tempDb, true);
                if (tempAdmin.Stores.Count < 2)
                {
                    tempAdmin.Stores.Add(new StoreRecord { Id = "CF-ST-1", Name = "CH Mẫu 1" });
                    tempAdmin.Stores.Add(new StoreRecord { Id = "CF-ST-2", Name = "CH Mẫu 2" });
                }

                CheckStoreViews(admin, true, true, failures, ref checkedCount);
                CheckStoreViews(viewOnly, false, false, failures, ref checkedCount);

                AppSession.Current = tempAdmin;
                var afSvc = new AppFoodService(tempAdmin);
                var cfg = new AppFoodConfigPanel(tempAdmin, afSvc);
                RunInOffscreenHost(cfg, delegate
                {
                    VerifyFilterCombo(cfg.StoreComboForTest, CatalogKeys.Store, true, true, true, true, failures, "AppFoodCfg.Store");
                    VerifyFilterCombo(cfg.ReceiveStoreComboForTest, CatalogKeys.Store, true, true, true, false, failures, "AppFoodCfg.RecvStore");
                    checkedCount += 2;
                });

                var rep = new AppFoodReportPanel(tempAdmin, afSvc);
                RunInOffscreenHost(rep, delegate
                {
                    VerifyFilterCombo(rep.StoreComboForTest, CatalogKeys.Store, true, true, true, false, failures, "AppFoodRep.Store");
                    checkedCount++;
                });

                var einv = new EInvoiceListView(tempAdmin);
                RunInOffscreenHost(einv, delegate
                {
                    VerifyFilterCombo(einv.StoreComboForTest, CatalogKeys.Store, true, true, true, false, failures, "EInvoice.Store");
                    checkedCount++;
                });
            }
            catch (Exception ex)
            {
                failures.Add("exception:" + ex.Message);
            }
            finally
            {
                TryDeleteTempDir(tempDir);
            }

            Check("ComboFilter (Cửa hàng) Tiêu chí 1,2,3&7: đủ 10 ô lọc Cửa hàng là LookupCombo, đúng CatalogKeys.Store, mục Tất cả không sửa được, nút theo quyền",
                failures.Count == 0,
                FormatB1Detail(failures, checkedCount));
        }

        private static void CheckStoreViews(UserSession session, bool expectAddEdit, bool fullSet, List<string> failures, ref int checkedCount)
        {
            AppSession.Current = session;
            string tag = expectAddEdit ? "adm" : "ro";
            int count = 0;

            var voucher = new VoucherListView(session, VoucherKind.Income) { SuppressPopup = true };
            RunInOffscreenHost(voucher, delegate
            {
                VerifyFilterCombo(voucher.StoreComboForTest, CatalogKeys.Store, true, expectAddEdit, true, true, failures, "Voucher.Store." + tag);
                count++;
            });

            if (fullSet)
            {
                var br = new BusinessResultView(session, false) { SuppressErrorPopup = true };
                RunInOffscreenHost(br, delegate { VerifyFilterCombo(br.StoreComboForTest, CatalogKeys.Store, true, expectAddEdit, true, false, failures, "BusinessResult.Store"); count++; });

                var da = new DailyActivityView(session, false) { SuppressErrorPopup = true };
                RunInOffscreenHost(da, delegate { VerifyFilterCombo(da.StoreComboForTest, CatalogKeys.Store, true, expectAddEdit, true, false, failures, "DailyActivity.Store"); count++; });

                var fb = new FundBalanceView(session);
                RunInOffscreenHost(fb, delegate { VerifyFilterCombo(fb.StoreComboForTest, CatalogKeys.Store, true, expectAddEdit, true, false, failures, "FundBalance.Store"); count++; });

                var itemSales = new ItemSalesView(session) { SuppressErrorPopup = true };
                RunInOffscreenHost(itemSales, delegate { VerifyFilterCombo(itemSales.StoreComboForTest, CatalogKeys.Store, true, expectAddEdit, true, false, failures, "ItemSales.Store"); count++; });

                var rev = new RevenueReportView(session) { SuppressErrorPopup = true };
                RunInOffscreenHost(rev, delegate { VerifyFilterCombo(rev.StoreComboForTest, CatalogKeys.Store, true, expectAddEdit, true, false, failures, "RevenueReport.Store"); count++; });
            }
            checkedCount += count;
        }

        // Tiêu chí 1, 2, 3 & 7 (nhóm Kho hàng — 5 ô): LookupCombo + CatalogKeys.Warehouse, OpeningStock không bọc ForFilter, 4 ô lọc chặn Sửa "Tất cả".
        private static void ComboFilter_Test2_WarehouseCombos(UserSession admin, UserSession viewOnly)
        {
            var failures = new List<string>();
            int checkedCount = 0;
            try
            {
                CheckWarehouseViews(admin, true, true, failures, ref checkedCount);
                CheckWarehouseViews(viewOnly, false, false, failures, ref checkedCount);
            }
            catch (Exception ex)
            {
                failures.Add("exception:" + ex.Message);
            }

            Check("ComboFilter (Kho hàng) Tiêu chí 1,2,3&7: đủ 5 ô Kho (OpeningStock/Purchase/StockDoc x2/StockTake) là LookupCombo, đúng CatalogKeys.Warehouse, chặn Sửa Tất cả & quyền nút",
                failures.Count == 0,
                FormatB1Detail(failures, checkedCount));
        }

        private static void CheckWarehouseViews(UserSession session, bool expectAddEdit, bool fullSet, List<string> failures, ref int checkedCount)
        {
            AppSession.Current = session;
            string tag = expectAddEdit ? "adm" : "ro";
            int count = 0;

            var pur = new PurchaseListView(session) { SuppressPopup = true };
            RunInOffscreenHost(pur, delegate
            {
                VerifyFilterCombo(pur.WarehouseComboForTest, CatalogKeys.Warehouse, true, expectAddEdit, true, true, failures, "Purchase.Wh." + tag);
                count++;
            });

            if (fullSet)
            {
                var opening = new OpeningStockView(session) { SuppressPopup = true };
                RunInOffscreenHost(opening, delegate { VerifyFilterCombo(opening.WarehouseComboForTest, CatalogKeys.Warehouse, false, expectAddEdit, true, false, failures, "OpeningStock.Wh"); count++; });

                var stockDoc = new StockDocumentListView(session, StockDocumentKind.Transfer) { SuppressPopup = true };
                RunInOffscreenHost(stockDoc, delegate
                {
                    VerifyFilterCombo(stockDoc.SourceWarehouseComboForTest, CatalogKeys.Warehouse, true, expectAddEdit, true, false, failures, "StockDoc.SrcWh");
                    VerifyFilterCombo(stockDoc.DestWarehouseComboForTest, CatalogKeys.Warehouse, true, expectAddEdit, true, false, failures, "StockDoc.DstWh");
                    count += 2;
                });

                var stockTake = new StockTakeListView(session) { SuppressPopup = true };
                RunInOffscreenHost(stockTake, delegate { VerifyFilterCombo(stockTake.WarehouseComboForTest, CatalogKeys.Warehouse, true, expectAddEdit, true, false, failures, "StockTake.Wh"); count++; });
            }
            checkedCount += count;
        }
    }
}
