using System;
using System.Collections.Generic;
using System.IO;
using System.Windows.Forms;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Services.Tv;
using Kazuko_FnB.UI.Dialogs;
using Kazuko_FnB.UI.Touch;
using Kazuko_FnB.UI.Tv;

namespace Kazuko_FnB.UI.Diagnostics
{
    /// <summary>
    /// Selftest chức năng combo-loc-danh-muc — Phần 2:
    /// nhóm Nhân viên (7 ô), Khu vực (1 ô), và kiểm Tải giữ chọn / rơi về "Tất cả" + phạm vi quyền Cửa hàng/Kho.
    /// </summary>
    public static partial class SelfTest
    {
        // Tiêu chí 1, 2, 3 & 7 (nhóm Nhân viên — 7 ô): LookupCombo + CatalogKeys.Employee + chặn Sửa mục rỗng/"Tất cả" + quyền nút.
        private static void ComboFilter_Test3_EmployeeCombos(string db, UserSession admin, UserSession viewOnly)
        {
            var failures = new List<string>();
            int checkedCount = 0;
            try
            {
                CheckEmployeeViews(db, admin, true, true, failures, ref checkedCount);
                CheckEmployeeViews(db, viewOnly, false, false, failures, ref checkedCount);
            }
            catch (Exception ex)
            {
                failures.Add("exception:" + ex.Message);
            }

            Check("ComboFilter (Nhân viên) Tiêu chí 1,2,3&7: đủ 7 ô Nhân viên (Purchase/StockDoc x2/SalaryAdvance/RewardPenalty/UserEdit/TouchUserEdit) đúng CatalogKeys.Employee & chặn Sửa rỗng",
                failures.Count == 0,
                FormatB1Detail(failures, checkedCount));
        }

        private static void CheckEmployeeViews(string db, UserSession session, bool expectAddEdit, bool fullSet, List<string> failures, ref int checkedCount)
        {
            AppSession.Current = session;
            string tag = expectAddEdit ? "adm" : "ro";
            int count = 0;

            var adv = new SalaryAdvanceListView(session) { SuppressPopup = true };
            RunInOffscreenHost(adv, delegate
            {
                VerifyFilterCombo(adv.EmployeeComboForTest, CatalogKeys.Employee, true, expectAddEdit, true, true, failures, "SalaryAdv.Emp." + tag);
                count++;
            });

            if (fullSet)
            {
                var pur = new PurchaseListView(session) { SuppressPopup = true };
                RunInOffscreenHost(pur, delegate { VerifyFilterCombo(pur.ImportEmployeeComboForTest, CatalogKeys.Employee, true, expectAddEdit, true, false, failures, "Purchase.ImpEmp"); count++; });

                var stockDoc = new StockDocumentListView(session, StockDocumentKind.Transfer) { SuppressPopup = true };
                RunInOffscreenHost(stockDoc, delegate
                {
                    VerifyFilterCombo(stockDoc.ExportEmployeeComboForTest, CatalogKeys.Employee, true, expectAddEdit, true, false, failures, "StockDoc.ExpEmp");
                    VerifyFilterCombo(stockDoc.ImportEmployeeComboForTest, CatalogKeys.Employee, true, expectAddEdit, true, false, failures, "StockDoc.ImpEmp");
                    count += 2;
                });

                string tpTableId = new CatalogRepository(db).FindIdByTable(RewardPenaltyText.TableName);
                var rp = new CatalogView(db, tpTableId, RewardPenaltyText.FunctionName) { SuppressRpPopupForTest = true };
                RunInOffscreenHost(rp, delegate { VerifyFilterCombo(rp.RpEmployeeFilterForTest, CatalogKeys.Employee, true, expectAddEdit, true, false, failures, "RewardPenalty.Emp"); count++; });

                using (var dlg = new UserEditDialog(session, null, null, null))
                {
                    ShowDialogOffscreen(dlg);
                    try
                    {
                        VerifyFilterCombo(dlg.EmployeeComboForTest, CatalogKeys.Employee, true, expectAddEdit, true, false, failures, "UserEdit.Emp");
                        count++;
                    }
                    finally { dlg.Close(); }
                }

                using (var dlg = new TouchUserEditForm(session, null, null, null))
                {
                    ShowDialogOffscreen(dlg);
                    try
                    {
                        VerifyFilterCombo(dlg.EmployeeComboForTest, CatalogKeys.Employee, true, expectAddEdit, true, false, failures, "TouchUserEdit.Emp");
                        count++;
                    }
                    finally { dlg.Close(); }
                }
            }
            checkedCount += count;
        }

        // Tiêu chí 1, 2, 3 & 7 (nhóm Khu vực — 1 ô): TvDeviceEditDialog._cboArea dùng AppSession.Current, CatalogKeys.Area, chặn Sửa "(Không)".
        private static void ComboFilter_Test4_AreaCombo(string db, UserSession admin, UserSession viewOnly)
        {
            var failures = new List<string>();
            int checkedCount = 0;
            try
            {
                List<AreaRow> areas = new AreaRepository(db).LoadAll();
                foreach (UserSession sess in new[] { admin, viewOnly })
                {
                    AppSession.Current = sess;
                    bool expectAddEdit = sess.IsAdmin;
                    string tag = expectAddEdit ? "adm" : "ro";
                    using (var dlg = new TvDeviceEditDialog(TvConfig.CreateDefault(), null, areas))
                    {
                        ShowDialogOffscreen(dlg);
                        try
                        {
                            VerifyFilterCombo(dlg.AreaComboForTest, CatalogKeys.Area, true, expectAddEdit, true, true, failures, "TvDevice.Area." + tag);
                            checkedCount++;
                        }
                        finally { dlg.Close(); }
                    }
                }
            }
            catch (Exception ex)
            {
                failures.Add("exception:" + ex.Message);
            }

            Check("ComboFilter (Khu vực) Tiêu chí 1,2,3&7: TvDeviceEditDialog._cboArea là LookupCombo, đúng CatalogKeys.Area, mục (Không) không sửa được & quyền nút",
                failures.Count == 0,
                FormatB1Detail(failures, checkedCount));
        }

        // Tiêu chí 4 & 5: Tải giữ chọn / rơi về "Tất cả" khi bản ghi vào thùng rác; ô giới hạn quyền CH/Kho chỉ trả tập được phép sau Tải.
        private static void ComboFilter_Test5_ReloadFallbackAndPermissionScope(string db)
        {
            string tag = DbHelper.NewId().Substring(0, 8);
            string storeA = DbHelper.NewId();
            string storeB = DbHelper.NewId();
            string whA = DbHelper.NewId();
            string whB = DbHelper.NewId();
            bool keepSelectionOk = false;
            bool trashFallbackOk = false;
            bool storeScopeOk = false;
            bool whScopeOk = false;
            string detail = "";

            try
            {
                BookingExec(db, "INSERT INTO DCUAHANG (ID, NAME, STATUS, USERCREATEDID) VALUES (@I, @N, 30, 'selftest_cf')",
                    "@I", storeA, "@N", "CH CF A " + tag);
                BookingExec(db, "INSERT INTO DCUAHANG (ID, NAME, STATUS, USERCREATEDID) VALUES (@I, @N, 30, 'selftest_cf')",
                    "@I", storeB, "@N", "CH CF B " + tag);
                BookingExec(db, "INSERT INTO DKHOHANG (ID, NAME, DCUAHANGID, CHOPHEPAMKHO, STATUS, USERCREATEDID, TIMECREATED) VALUES (@I, @N, @S, 0, 30, 'selftest_cf', @T)",
                    "@I", whA, "@N", "Kho CF A " + tag, "@S", storeA, "@T", DbHelper.Now());
                BookingExec(db, "INSERT INTO DKHOHANG (ID, NAME, DCUAHANGID, CHOPHEPAMKHO, STATUS, USERCREATEDID, TIMECREATED) VALUES (@I, @N, @S, 0, 30, 'selftest_cf', @T)",
                    "@I", whB, "@N", "Kho CF B " + tag, "@S", storeB, "@T", DbHelper.Now());

                UserSession admin = CreateComboFilterSession(db, true);
                AppSession.Current = admin;
                var vAdmin = new VoucherListView(admin, VoucherKind.Income) { SuppressPopup = true };
                RunInOffscreenHost(vAdmin, delegate
                {
                    var cbo = (LookupCombo)vAdmin.StoreComboForTest;
                    cbo.SelectId(storeB);
                    cbo.OpenPopup();
                    Application.DoEvents();
                    cbo.PopupForTest.ReloadButtonForTest.PerformClick();
                    Application.DoEvents();
                    keepSelectionOk = cbo.SelectedId == storeB;

                    BookingExec(db, "UPDATE DCUAHANG SET STATUS = -30 WHERE ID = @I", "@I", storeB);
                    if (!cbo.IsPopupOpen)
                    {
                        cbo.OpenPopup();
                        Application.DoEvents();
                    }
                    cbo.PopupForTest.ReloadButtonForTest.PerformClick();
                    Application.DoEvents();
                    trashFallbackOk = cbo.SelectedIndex == 0 && cbo.SelectedId == "" && !ComboContainsId(cbo, storeB);
                    cbo.ClosePopup();
                });

                BookingExec(db, "UPDATE DCUAHANG SET STATUS = 30 WHERE ID = @I", "@I", storeB);

                var limitedPerms = new FunctionPermissions(false);
                limitedPerms.Add("fn_pt", "Danh mục phiếu thu", RoleModes.View);
                limitedPerms.Add("fn_nk", PurchaseConstants.FunctionName, RoleModes.View);
                var userA = new UserSession
                {
                    UserId = "u_cf_a_" + tag,
                    UserName = "u_cf_a",
                    DisplayName = "User CF A",
                    IsAdmin = false,
                    DatabasePath = db,
                    Permissions = limitedPerms,
                    Stores = new List<StoreRecord> { new StoreRecord { Id = storeA, Name = "CH CF A " + tag } },
                    CurrentStore = new StoreRecord { Id = storeA, Name = "CH CF A " + tag }
                };
                AppSession.Current = userA;

                var vUser = new VoucherListView(userA, VoucherKind.Income) { SuppressPopup = true };
                RunInOffscreenHost(vUser, delegate
                {
                    var cbo = (LookupCombo)vUser.StoreComboForTest;
                    cbo.OpenPopup();
                    Application.DoEvents();
                    cbo.PopupForTest.ReloadButtonForTest.PerformClick();
                    Application.DoEvents();
                    storeScopeOk = ComboContainsId(cbo, "") && ComboContainsId(cbo, storeA) && !ComboContainsId(cbo, storeB);
                    cbo.ClosePopup();
                });

                var pUser = new PurchaseListView(userA) { SuppressPopup = true };
                RunInOffscreenHost(pUser, delegate
                {
                    var cbo = (LookupCombo)pUser.WarehouseComboForTest;
                    cbo.OpenPopup();
                    Application.DoEvents();
                    cbo.PopupForTest.ReloadButtonForTest.PerformClick();
                    Application.DoEvents();
                    whScopeOk = ComboContainsId(cbo, "") && ComboContainsId(cbo, whA) && !ComboContainsId(cbo, whB);
                    cbo.ClosePopup();
                });
                detail = "keep=" + keepSelectionOk + ", trash=" + trashFallbackOk + ", storeScope=" + storeScopeOk + ", whScope=" + whScopeOk;
            }
            catch (Exception ex)
            {
                detail = "exception:" + ex.Message.Replace("\r", " ").Replace("\n", " ");
            }
            finally
            {
                SafeDeleteById(db, "DKHOHANG", whA);
                SafeDeleteById(db, "DKHOHANG", whB);
                SafeDeleteById(db, "DCUAHANG", storeA);
                SafeDeleteById(db, "DCUAHANG", storeB);
            }

            Check("ComboFilter (Tải & quyền phạm vi) Tiêu chí 4&5: Tải giữ chọn / rơi về Tất cả khi xóa mềm; ô CH & Kho theo quyền chỉ trả tập được phép sau Tải",
                keepSelectionOk && trashFallbackOk && storeScopeOk && whScopeOk,
                detail);
        }

        private static bool ComboContainsId(ComboBox combo, string id)
        {
            foreach (object obj in combo.Items)
            {
                var li = obj as LookupItem;
                if (li != null && string.Equals(li.Id ?? "", id ?? "", StringComparison.Ordinal))
                    return true;
            }
            return false;
        }

        private static void TryDeleteTempDir(string dir)
        {
            try
            {
                if (!string.IsNullOrEmpty(dir) && Directory.Exists(dir))
                    Directory.Delete(dir, true);
            }
            catch
            {
            }
        }
    }
}
