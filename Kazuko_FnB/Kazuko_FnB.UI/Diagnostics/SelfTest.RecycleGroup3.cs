using System;
using System.Collections.Generic;
using System.Data;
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
        private static void RecycleGroup3Tests(string db)
        {
            UserSession saved = AppSession.Current;
            try
            {
                var admin = new UserSession
                {
                    UserId = "selftest_tr3",
                    UserName = "selftest_tr3",
                    DisplayName = "Selftest Trash G3",
                    IsAdmin = true,
                    DatabasePath = db,
                    Permissions = new FunctionPermissions(true)
                };
                AppSession.Current = admin;
                RecycleBookingPurposeTests(db, admin);
                RecycleRoomTypeTests(db, admin);
                RecycleProvinceTests(db, admin);
            }
            finally { AppSession.Current = saved; }
        }

        private static void RecycleBookingPurposeTests(string db, UserSession admin)
        {
            var repo = new BookingPurposeRepository(db);
            var formRepo = new FormRepository(db);
            string tag = DbHelper.NewId().Substring(0, 8);
            string pAId = null, pDupId = null, pUiId = null;
            try
            {
                string err;
                var pA = new BookingPurposeRow { Name = "MĐĐ Thùng Rác A " + tag, Note = "Mẫu G3" };
                pAId = repo.Save(pA, "selftest_tr3", out err, null);
                if (string.IsNullOrEmpty(pAId))
                {
                    Check("Thùng rác MĐĐ: tạo dữ liệu mẫu", false, SingleLine(err));
                    return;
                }

                // (a) MoveToRecycle -> STATUS = -30, ẩn nạp thường/combo, hiện ở LoadRecycled.
                string moveErr = repo.MoveToRecycle(pAId, "selftest_tr3",
                    n => AuditText.BookingPurposeRecycledEntries(db, admin, pAId, n));
                int? stAfterMove;
                string modBy;
                bool hasModTime;
                ReadRecycleStamp(db, "DMUCDICHDAT", pAId, out stAfterMove, out modBy, out hasModTime);
                bool inActive = repo.LoadAll().Exists(x => x.Id == pAId);
                bool inCombo = formRepo.LoadAll(CatalogKeys.BookingPurpose).Exists(x => x.Id == pAId);
                bool inTrash = repo.LoadRecycled().Exists(x => x.Id == pAId);
                Check("Thùng rác MĐĐ §5 (a): MoveToRecycle → STATUS=-30, ẩn nạp thường/combo, hiện LoadRecycled",
                    moveErr == null && stAfterMove == RecycleBin.RecycledStatus && modBy == "selftest_tr3" && hasModTime
                    && !inActive && !inCombo && inTrash,
                    SingleLine(moveErr ?? ("st=" + stAfterMove + ", act=" + inActive + ", cmb=" + inCombo + ", tr=" + inTrash)));

                // (d) Thêm mới trùng tên với bản trong thùng rác KHÔNG bị chặn.
                string dupErr;
                pDupId = repo.Save(new BookingPurposeRow { Name = pA.Name }, "selftest_tr3", out dupErr, null);
                Check("Thùng rác MĐĐ §5 (d): thêm mới trùng tên với bản trong thùng rác KHÔNG bị chặn",
                    !string.IsNullOrEmpty(pDupId) && dupErr == null, SingleLine(dupErr));

                // (c) Restore bị chặn khi đã có bản đang dùng trùng tên.
                string resBlk = repo.Restore(pAId, "selftest_tr3");
                int? stStillTrash = ReadRowStatus(db, "DMUCDICHDAT", pAId);
                Check("Thùng rác MĐĐ §5 (c): Restore bị chặn khi đã có mục đích đặt đang dùng trùng tên",
                    resBlk == RecycleText.RestoreDuplicate("mục đích đặt", pA.Name) && stStillTrash == RecycleBin.RecycledStatus,
                    SingleLine(resBlk ?? ("st=" + stStillTrash)));

                // (b) Xóa bản trùng rồi Restore -> STATUS = 30.
                repo.Delete(pDupId, null);
                pDupId = null;
                string resErr = repo.Restore(pAId, "selftest_tr3");
                int? stAfterRestore = ReadRowStatus(db, "DMUCDICHDAT", pAId);
                bool backActive = repo.LoadAll().Exists(x => x.Id == pAId);
                bool goneTrash = !repo.LoadRecycled().Exists(x => x.Id == pAId);
                Check("Thùng rác MĐĐ §5 (b): Restore → STATUS=30, hiện lại LoadAll, hết trong LoadRecycled",
                    resErr == null && stAfterRestore == RecycleBin.ActiveStatus && backActive && goneTrash,
                    SingleLine(resErr ?? ("st=" + stAfterRestore)));

                // (e) UI: bấm Xóa trên View -> STATUS=-30, biến khỏi lưới; kiểm quyền RecycleBinDialog.
                string uiErr;
                pUiId = repo.Save(new BookingPurposeRow { Name = "MĐĐ UI TR " + tag }, "selftest_tr3", out uiErr, null);
                VerifySmallCatalogViewDeleteAndDialog(db, admin, "DMUCDICHDAT", pUiId, null,
                    s => new BookingPurposeCatalogView(s), v => v.GridForTest, v => v.RemoveButtonForTest,
                    v => v.TrashButtonForTest, v => { v.SuppressPopupForTest = true; },
                    v => v.CreateTrashDialogForTest(), "Thùng rác MĐĐ §5 (e)");
            }
            finally { CleanupRecycleRows(db, "DMUCDICHDAT", pDupId, pUiId, pAId); }
        }

        private static void RecycleRoomTypeTests(string db, UserSession admin)
        {
            var repo = new RoomTypeRepository(db);
            var formRepo = new FormRepository(db);
            var repairRepo = new RepairNoticeRepository(db);
            var calRepo = new BookingCalendarRepository(db);
            string tag = DbHelper.NewId().Substring(0, 8);
            string rtAId = null, rtDupId = null, rtUiId = null;
            try
            {
                string err;
                var rtA = new RoomTypeRow { Name = "LP Thùng Rác A " + tag, Note = "Mẫu G3" };
                rtAId = repo.Save(rtA, "selftest_tr3", out err, null);
                if (string.IsNullOrEmpty(rtAId))
                {
                    Check("Thùng rác Loại phòng: tạo dữ liệu mẫu", false, SingleLine(err));
                    return;
                }

                // (a) MoveToRecycle -> STATUS = -30, ẩn nạp thường & mọi combo, hiện ở LoadRecycled.
                string moveErr = repo.MoveToRecycle(rtAId, "selftest_tr3",
                    n => AuditText.RoomTypeRecycledEntries(db, admin, rtAId, n));
                int? stAfterMove;
                string modBy;
                bool hasModTime;
                ReadRecycleStamp(db, "DLOAIPHONG", rtAId, out stAfterMove, out modBy, out hasModTime);
                bool inActive = repo.LoadAll().Exists(x => x.Id == rtAId);
                bool inCombo = repo.LoadLookupItems().Exists(x => x.Id == rtAId)
                    || formRepo.LoadAll(CatalogKeys.RoomType).Exists(x => x.Id == rtAId)
                    || repairRepo.LoadActiveRoomTypes().Exists(x => x.Id == rtAId)
                    || calRepo.LoadTypes(null).Types.Exists(x => x.Id == rtAId);
                bool inTrash = repo.LoadRecycled().Exists(x => x.Id == rtAId);
                Check("Thùng rác Loại phòng §5 (a): MoveToRecycle → STATUS=-30, ẩn nạp thường/combo, hiện LoadRecycled",
                    moveErr == null && stAfterMove == RecycleBin.RecycledStatus && modBy == "selftest_tr3" && hasModTime
                    && !inActive && !inCombo && inTrash,
                    SingleLine(moveErr ?? ("st=" + stAfterMove + ", act=" + inActive + ", cmb=" + inCombo + ", tr=" + inTrash)));

                // (d) Thêm mới trùng tên với bản trong thùng rác KHÔNG bị chặn.
                string dupErr;
                rtDupId = repo.Save(new RoomTypeRow { Name = rtA.Name }, "selftest_tr3", out dupErr, null);
                Check("Thùng rác Loại phòng §5 (d): thêm mới trùng tên với bản trong thùng rác KHÔNG bị chặn",
                    !string.IsNullOrEmpty(rtDupId) && dupErr == null, SingleLine(dupErr));

                // (c) Restore bị chặn khi đã có loại phòng đang dùng trùng tên.
                string resBlk = repo.Restore(rtAId, "selftest_tr3");
                int? stStillTrash = ReadRowStatus(db, "DLOAIPHONG", rtAId);
                Check("Thùng rác Loại phòng §5 (c): Restore bị chặn khi đã có loại phòng đang dùng trùng tên",
                    resBlk == RecycleText.RestoreDuplicate("loại phòng", rtA.Name) && stStillTrash == RecycleBin.RecycledStatus,
                    SingleLine(resBlk ?? ("st=" + stStillTrash)));

                // (b) Xóa bản trùng rồi Restore -> STATUS = 30.
                repo.Delete(rtDupId, null);
                rtDupId = null;
                string resErr = repo.Restore(rtAId, "selftest_tr3");
                int? stAfterRestore = ReadRowStatus(db, "DLOAIPHONG", rtAId);
                bool backActive = repo.LoadAll().Exists(x => x.Id == rtAId);
                bool goneTrash = !repo.LoadRecycled().Exists(x => x.Id == rtAId);
                Check("Thùng rác Loại phòng §5 (b): Restore → STATUS=30, hiện lại LoadAll, hết trong LoadRecycled",
                    resErr == null && stAfterRestore == RecycleBin.ActiveStatus && backActive && goneTrash,
                    SingleLine(resErr ?? ("st=" + stAfterRestore)));

                // (e) UI: bấm Xóa trên RoomTypeCatalogView -> STATUS=-30, biến khỏi lưới; kiểm quyền RecycleBinDialog.
                string uiErr;
                rtUiId = repo.Save(new RoomTypeRow { Name = "LP UI TR " + tag }, "selftest_tr3", out uiErr, null);
                VerifySmallCatalogViewDeleteAndDialog(db, admin, "DLOAIPHONG", rtUiId, RoomRules.FunctionName,
                    s => new RoomTypeCatalogView(s), v => v.GridForTest, v => v.RemoveButtonForTest,
                    v => v.TrashButtonForTest, v => { v.SuppressPopupForTest = true; },
                    v => v.CreateTrashDialogForTest(), "Thùng rác Loại phòng §5 (e)");
            }
            finally { CleanupRecycleRows(db, "DLOAIPHONG", rtDupId, rtUiId, rtAId); }
        }

        private static void RecycleProvinceTests(string db, UserSession admin)
        {
            var repo = new ProvinceRepository(db);
            var formRepo = new FormRepository(db);
            string tag = DbHelper.NewId().Substring(0, 8);
            string prAId = null, prDupId = null, prUiId = null;
            string oldDefaultId = ReadTableDefaultId(db, CatalogKeys.Province);
            try
            {
                string err;
                var prA = new ProvinceRow { Name = "TT Thùng Rác A " + tag, Note = "Mẫu G3" };
                prAId = repo.Save(prA, "selftest_tr3", out err, null);
                if (string.IsNullOrEmpty(prAId))
                {
                    Check("Thùng rác Tỉnh thành: tạo dữ liệu mẫu", false, SingleLine(err));
                    return;
                }

                // Đặt làm giá trị mặc định để kiểm MoveToRecycle xóa STABLEDESC.DEFAULTID như UnitRepository.
                repo.SaveDefaultId(prAId);

                // (a) MoveToRecycle -> STATUS = -30, xóa mặc định, ẩn nạp thường/combo, hiện LoadRecycled.
                string moveErr = repo.MoveToRecycle(prAId, "selftest_tr3",
                    n => AuditText.ProvinceRecycledEntries(db, admin, prAId, n));
                int? stAfterMove;
                string modBy;
                bool hasModTime;
                ReadRecycleStamp(db, "DTINHTHANH", prAId, out stAfterMove, out modBy, out hasModTime);
                string defAfterMove = ReadTableDefaultId(db, CatalogKeys.Province);
                bool inActive = repo.LoadAll().Exists(x => x.Id == prAId);
                bool inCombo = repo.LoadLookup(null).Exists(x => x.Id == prAId)
                    || formRepo.LoadAll(CatalogKeys.Province).Exists(x => x.Id == prAId);
                bool inTrash = repo.LoadRecycled().Exists(x => x.Id == prAId);
                Check("Thùng rác Tỉnh thành §5 (a): MoveToRecycle → STATUS=-30, xóa mặc định, ẩn nạp thường/combo, hiện LoadRecycled",
                    moveErr == null && stAfterMove == RecycleBin.RecycledStatus && modBy == "selftest_tr3" && hasModTime
                    && string.IsNullOrEmpty(defAfterMove) && !inActive && !inCombo && inTrash,
                    SingleLine(moveErr ?? ("st=" + stAfterMove + ", def=" + (defAfterMove ?? "null") + ", act=" + inActive + ", cmb=" + inCombo + ", tr=" + inTrash)));

                // (d) Thêm mới trùng tên với bản trong thùng rác KHÔNG bị chặn.
                string dupErr;
                prDupId = repo.Save(new ProvinceRow { Name = prA.Name }, "selftest_tr3", out dupErr, null);
                Check("Thùng rác Tỉnh thành §5 (d): thêm mới trùng tên với bản trong thùng rác KHÔNG bị chặn",
                    !string.IsNullOrEmpty(prDupId) && dupErr == null, SingleLine(dupErr));

                // (c) Restore bị chặn khi đã có tỉnh thành đang dùng trùng tên.
                string resBlk = repo.Restore(prAId, "selftest_tr3");
                int? stStillTrash = ReadRowStatus(db, "DTINHTHANH", prAId);
                Check("Thùng rác Tỉnh thành §5 (c): Restore bị chặn khi đã có tỉnh thành đang dùng trùng tên",
                    resBlk == RecycleText.RestoreDuplicate("tỉnh thành", prA.Name) && stStillTrash == RecycleBin.RecycledStatus,
                    SingleLine(resBlk ?? ("st=" + stStillTrash)));

                // (b) Xóa bản trùng rồi Restore -> STATUS = 30.
                repo.Delete(prDupId, null);
                prDupId = null;
                string resErr = repo.Restore(prAId, "selftest_tr3");
                int? stAfterRestore = ReadRowStatus(db, "DTINHTHANH", prAId);
                bool backActive = repo.LoadAll().Exists(x => x.Id == prAId);
                bool goneTrash = !repo.LoadRecycled().Exists(x => x.Id == prAId);
                Check("Thùng rác Tỉnh thành §5 (b): Restore → STATUS=30, hiện lại LoadAll, hết trong LoadRecycled",
                    resErr == null && stAfterRestore == RecycleBin.ActiveStatus && backActive && goneTrash,
                    SingleLine(resErr ?? ("st=" + stAfterRestore)));

                // (e) UI: bấm Xóa trên ProvinceCatalogView -> STATUS=-30, biến khỏi lưới; kiểm quyền RecycleBinDialog.
                string uiErr;
                prUiId = repo.Save(new ProvinceRow { Name = "TT UI TR " + tag }, "selftest_tr3", out uiErr, null);
                VerifySmallCatalogViewDeleteAndDialog(db, admin, "DTINHTHANH", prUiId, null,
                    s => new ProvinceCatalogView(s), v => v.GridForTest, v => v.RemoveButtonForTest,
                    v => v.TrashButtonForTest, v => { v.SuppressPopupForTest = true; },
                    v => v.CreateTrashDialogForTest(), "Thùng rác Tỉnh thành §5 (e)");
            }
            finally
            {
                SetTableDefaultId(db, CatalogKeys.Province, oldDefaultId);
                CleanupRecycleRows(db, "DTINHTHANH", prDupId, prUiId, prAId);
            }
        }

        private static void VerifySmallCatalogViewDeleteAndDialog<TView>(
            string db, UserSession admin, string tableName, string targetId, string permissionFunction,
            Func<UserSession, TView> createView, Func<TView, DataGridView> getGrid, Func<TView, FlatButton> getRemoveBtn,
            Func<TView, FlatButton> getTrashBtn, Action<TView> suppressConfirm,
            Func<TView, RecycleBinDialog> createTrashDialog, string prefix)
            where TView : Control
        {
            UserSession prev = AppSession.Current;
            try
            {
                AppSession.Current = admin;
                using (var host = MakeOffscreenHost())
                {
                    TView view = createView(admin);
                    view.Dock = DockStyle.Fill;
                    suppressConfirm(view);
                    host.Controls.Add(view);
                    host.Show();
                    Application.DoEvents();
                    try
                    {
                        DataGridView grid = getGrid(view);
                        bool selected = SelectTaggedRowById(grid, targetId);
                        Application.DoEvents();
                        getRemoveBtn(view).PerformClick();
                        Application.DoEvents();

                        int? statusAfter = ReadRowStatus(db, tableName, targetId);
                        bool goneFromGrid = !HasTaggedRow(grid, targetId);
                        bool trashBtnOk = getTrashBtn(view).Visible && getTrashBtn(view).Text == RecycleText.TrashNodeTitle;
                        Check(prefix + " (bấm Xóa trên View): bản ghi thành STATUS=-30, biến khỏi lưới, có nút Thùng rác",
                            selected && statusAfter == RecycleBin.RecycledStatus && goneFromGrid && trashBtnOk,
                            "sel=" + selected + ", st=" + statusAfter + ", gone=" + goneFromGrid + ", trashBtn=" + trashBtnOk);

                        bool adminHasRow, adminRestore, adminDel;
                        InspectRecycleDialog(createTrashDialog(view), targetId, out adminHasRow, out adminRestore, out adminDel);

                        var staffPerms = new FunctionPermissions(false);
                        if (!string.IsNullOrEmpty(permissionFunction))
                            staffPerms.Add("", permissionFunction, RoleModes.View | RoleModes.Remove);
                        var staffSess = new UserSession
                        {
                            UserId = "u_staff_tr3", UserName = "staff", DisplayName = "Staff",
                            IsAdmin = false, DatabasePath = db, Permissions = staffPerms
                        };
                        AppSession.Current = staffSess;
                        bool staffHasRow, staffRestore, staffDel;
                        using (TView staffView = createView(staffSess))
                            InspectRecycleDialog(createTrashDialog(staffView), targetId, out staffHasRow, out staffRestore, out staffDel);

                        bool viewOnlyOk = true;
                        if (!string.IsNullOrEmpty(permissionFunction))
                        {
                            var viewOnlyPerms = new FunctionPermissions(false);
                            viewOnlyPerms.Add("", permissionFunction, RoleModes.View);
                            var viewOnlySess = new UserSession
                            {
                                UserId = "u_view_tr3", UserName = "viewer", DisplayName = "Viewer",
                                IsAdmin = false, DatabasePath = db, Permissions = viewOnlyPerms
                            };
                            AppSession.Current = viewOnlySess;
                            bool vHasRow, vRestore, vDel;
                            using (TView viewOnlyView = createView(viewOnlySess))
                                InspectRecycleDialog(createTrashDialog(viewOnlyView), targetId, out vHasRow, out vRestore, out vDel);
                            viewOnlyOk = vHasRow && !vRestore && !vDel;
                        }

                        Check(prefix + " (RecycleBinDialog & quyền §5): thấy bản ghi -30; không phải admin ẩn Xóa vĩnh viễn; Khôi phục theo quyền Xóa",
                            adminHasRow && adminRestore && adminDel && staffHasRow && staffRestore && !staffDel && viewOnlyOk,
                            "adm=" + adminHasRow + "/" + adminRestore + "/" + adminDel
                            + ", stf=" + staffHasRow + "/" + staffRestore + "/" + staffDel + ", vo=" + viewOnlyOk);
                    }
                    finally { host.Close(); }
                }
            }
            finally { AppSession.Current = prev; }
        }

        private static void InspectRecycleDialog(
            RecycleBinDialog dlg, string targetId, out bool hasTarget, out bool restoreVisible, out bool deleteVisible)
        {
            hasTarget = restoreVisible = deleteVisible = false;
            using (dlg)
            {
                ShowDialogOffscreen(dlg);
                try
                {
                    hasTarget = HasTaggedRow(dlg.GridForTest, targetId);
                    FlatButton btnRestore = FindButtonByText(dlg, RecycleText.RestoreMenu);
                    FlatButton btnDelete = FindButtonByText(dlg, RecycleText.PermanentDeleteMenu);
                    restoreVisible = btnRestore != null && btnRestore.Visible;
                    deleteVisible = btnDelete != null && btnDelete.Visible;
                }
                finally { if (!dlg.IsDisposed) dlg.Close(); }
            }
        }

        private static FlatButton FindButtonByText(Control root, string text)
        {
            foreach (Control c in root.Controls)
            {
                var b = c as FlatButton;
                if (b != null && b.Text == text)
                    return b;
                FlatButton nested = FindButtonByText(c, text);
                if (nested != null)
                    return nested;
            }
            return null;
        }

        private static bool SelectTaggedRowById(DataGridView grid, string id)
        {
            if (grid == null || string.IsNullOrEmpty(id))
                return false;
            for (int i = 0; i < grid.Rows.Count; i++)
            {
                if (string.Equals(grid.Rows[i].Tag as string, id, StringComparison.Ordinal))
                {
                    grid.ClearSelection();
                    grid.CurrentCell = grid.Rows[i].Cells[0];
                    grid.Rows[i].Selected = true;
                    return true;
                }
            }
            return false;
        }

        private static bool HasTaggedRow(DataGridView grid, string id)
        {
            if (grid == null || string.IsNullOrEmpty(id))
                return false;
            for (int i = 0; i < grid.Rows.Count; i++)
                if (string.Equals(grid.Rows[i].Tag as string, id, StringComparison.Ordinal))
                    return true;
            return false;
        }

        private static int? ReadRowStatus(string db, string tableName, string id)
        {
            return DbHelper.Read(db, conn =>
            {
                object v = DbHelper.Scalar(conn, null, "SELECT STATUS FROM " + tableName + " WHERE ID = @I", "@I", id);
                return v == null || v is DBNull ? (int?)null : Convert.ToInt32(v);
            });
        }

        private static void ReadRecycleStamp(
            string db, string tableName, string id, out int? status, out string modBy, out bool hasModTime)
        {
            int? st = null;
            string by = null;
            bool hasTime = false;
            DbHelper.Read(db, conn =>
            {
                DataTable dt = DbHelper.Table(conn, null,
                    "SELECT STATUS, USERMODIFIEDID, TIMEMODIFIED FROM " + tableName + " WHERE ID = @I", "@I", id);
                if (dt.Rows.Count > 0)
                {
                    DataRow r = dt.Rows[0];
                    st = r["STATUS"] is DBNull ? (int?)null : Convert.ToInt32(r["STATUS"]);
                    by = DbHelper.Str(r["USERMODIFIEDID"]);
                    hasTime = !(r["TIMEMODIFIED"] is DBNull);
                }
                return 0;
            });
            status = st;
            modBy = by;
            hasModTime = hasTime;
        }

        private static void CleanupRecycleRows(string db, string tableName, params string[] ids)
        {
            foreach (string id in ids)
            {
                if (string.IsNullOrEmpty(id)) continue;
                BookingExec(db, "DELETE FROM TLUUVET WHERE SODONHANG = @I", "@I", id);
                SafeDeleteById(db, tableName, id);
            }
        }
    }
}
