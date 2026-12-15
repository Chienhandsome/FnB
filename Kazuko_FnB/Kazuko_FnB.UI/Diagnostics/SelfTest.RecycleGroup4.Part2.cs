using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.UI.Dialogs;

namespace Kazuko_FnB.UI.Diagnostics
{
    public static partial class SelfTest
    {
        private static void RecyclePrepaidCardTests(string db, UserSession admin)
        {
            var svc = new PrepaidCardService(admin);
            var grpSvc = new PrepaidCardGroupService(admin);
            var repo = new PrepaidCardRepository(db);
            string tag = DbHelper.NewId().Substring(0, 8);
            string grpId = null, orphanGrpId = null, cAId = null, cDupId = null, cOrphanId = null, cUiId = null;
            string topUpId = null, usageBillId = null;

            try
            {
                DateTime today = svc.GetServerDate();
                grpId = grpSvc.Save(new PrepaidCardGroupRow { Name = "NHÓM THẺ TR " + tag }).SavedId;
                orphanGrpId = grpSvc.Save(new PrepaidCardGroupRow { Name = "NHÓM THẺ XÓA " + tag }).SavedId;

                var cA = new PrepaidCardRow { Code = "TTTRA-" + tag, GroupId = grpId, ExpiryDate = today.AddDays(60) };
                cAId = svc.Save(cA).SavedId;
                if (string.IsNullOrEmpty(cAId))
                {
                    Check("Thùng rác Thẻ trả trước: tạo dữ liệu mẫu", false, "không lưu được thẻ mẫu");
                    return;
                }

                // Tạo 1 phiếu nạp 500.000 và 1 hóa đơn tiêu 120.000 -> còn lại 380.000.
                topUpId = DbHelper.NewId();
                BookingExec(db,
                    "INSERT INTO TTHUCHI (ID, NAME, NGAY, TIMECREATED, LOAI, THU, CHI, CHUYENKHOAN, DTHETRATRUOCID, STATUS, USERCREATEDID) " +
                    "VALUES (@I, @N, @D, @D, 0, 500000, 0, 0, @C, 30, 'selftest_tr4')",
                    "@I", topUpId, "@N", "PTTR-" + tag, "@D", today, "@C", cAId);
                usageBillId = DbHelper.NewId();
                BookingExec(db,
                    "INSERT INTO TDONHANG (ID, NAME, LOAI, STATUS, DATHANHTOAN, NGAY, DTHETRATRUOCID, THETRATRUOC, USERCREATEDID) " +
                    "VALUES (@I, @N, 0, 30, 30, @D, @C, 120000, 'selftest_tr4')",
                    "@I", usageBillId, "@N", "HDTT-" + tag, "@D", today, "@C", cAId);

                PrepaidCardRow beforeMove = repo.LoadById(cAId);

                // (a) MoveToRecycle -> STATUS = -30, ẩn nạp thường & bán hàng, hiện LoadRecycled, xóa vĩnh viễn bị chặn.
                PrepaidCardDeleteResult moved = svc.MoveToRecycle(cAId);
                PrepaidCardRow afterMove = repo.LoadById(cAId);
                bool inActive = svc.LoadAll().Exists(x => x.Id == cAId);
                bool inTrash = svc.LoadRecycled().Exists(x => x.Id == cAId);
                PrepaidCardInfo lookup = DbHelper.Read(db, conn =>
                    ServicePaymentRepository.ValidatePrepaidCardByCodeIn(conn, null, cA.Code, today, null));
                PrepaidCardDeleteResult permBlocked = svc.Delete(cAId);
                Check("Thùng rác Thẻ trả trước §5 (a): MoveToRecycle → STATUS=-30, ẩn nạp thường/bán hàng, hiện LoadRecycled, chặn xóa vĩnh viễn khi có giao dịch",
                    moved.Ok && afterMove != null && afterMove.Status == RecycleBin.RecycledStatus
                    && afterMove.ModifiedById == "selftest_tr4" && afterMove.ModifiedAt.HasValue
                    && !inActive && lookup != null && !lookup.IsValid && inTrash && !permBlocked.Ok,
                    SingleLine(moved.ErrorMessage ?? ("st=" + (afterMove == null ? 0 : afterMove.Status) + ", lookup=" + (lookup != null && lookup.IsValid) + ", permBlk=" + !permBlocked.Ok)));

                // (d) Thêm mới trùng mã với bản trong thùng rác KHÔNG bị chặn.
                PrepaidCardSaveResult sDup = svc.Save(new PrepaidCardRow { Code = cA.Code, GroupId = grpId });
                cDupId = sDup.SavedId;
                Check("Thùng rác Thẻ trả trước §5 (d): thêm mới trùng mã với bản trong thùng rác KHÔNG bị chặn",
                    sDup.Ok && !string.IsNullOrEmpty(cDupId), SingleLine(sDup.ErrorMessage));

                // (c) Restore bị chặn khi đã có thẻ đang dùng trùng mã.
                PrepaidCardDeleteResult resBlk = svc.Restore(cAId);
                PrepaidCardRow stillTrash = repo.LoadById(cAId);
                Check("Thùng rác Thẻ trả trước §5 (c): Restore bị chặn khi đã có thẻ đang dùng trùng mã",
                    !resBlk.Ok && resBlk.ErrorMessage == RecycleText.RestoreDuplicate("thẻ trả trước", cA.Code)
                    && stillTrash != null && stillTrash.Status == RecycleBin.RecycledStatus,
                    SingleLine(resBlk.ErrorMessage));

                // (b) + (f) Xóa bản trùng rồi Restore -> STATUS = 30, giữ nhóm cũ, số dư/nạp/tiêu & lịch sử trước-sau bằng nhau.
                svc.Delete(cDupId);
                cDupId = null;
                PrepaidCardDeleteResult restored = svc.Restore(cAId);
                PrepaidCardRow afterRestore = repo.LoadById(cAId);
                bool backActive = svc.LoadAll().Exists(x => x.Id == cAId);
                bool goneTrash = !svc.LoadRecycled().Exists(x => x.Id == cAId);
                bool historyKept = repo.LoadVoucherHistory(cAId).Count == 1 && repo.LoadUsageHistory(cAId).Count == 1;

                cOrphanId = svc.Save(new PrepaidCardRow { Code = "TTTRO-" + tag, GroupId = orphanGrpId }).SavedId;
                svc.MoveToRecycle(cOrphanId);
                SafeDeleteById(db, "DNHOMTHETRATRUOC", orphanGrpId);
                orphanGrpId = null;
                PrepaidCardDeleteResult resOrphan = svc.Restore(cOrphanId);
                bool orphanBack = svc.LoadAll().Exists(x => x.Id == cOrphanId);

                Check("Thùng rác Thẻ trả trước §5 (b,f): Restore → STATUS=30, đúng nhóm cũ, số dư/nạp/tiêu không đổi, nhóm đã xóa vẫn khôi phục",
                    restored.Ok && beforeMove != null && afterMove != null && afterRestore != null
                    && afterRestore.Status == RecycleBin.ActiveStatus && afterRestore.GroupId == grpId
                    && beforeMove.TotalLoaded == 500000m && beforeMove.TotalUsed == 120000m && beforeMove.Remaining == 380000m
                    && afterMove.TotalLoaded == beforeMove.TotalLoaded && afterMove.TotalUsed == beforeMove.TotalUsed && afterMove.Remaining == beforeMove.Remaining
                    && afterRestore.TotalLoaded == beforeMove.TotalLoaded && afterRestore.TotalUsed == beforeMove.TotalUsed && afterRestore.Remaining == beforeMove.Remaining
                    && historyKept && backActive && goneTrash && resOrphan.Ok && orphanBack,
                    SingleLine("bal=" + (afterRestore == null ? 0m : afterRestore.Remaining) + ", hist=" + historyKept + ", orph=" + resOrphan.Ok));

                // (e) UI CatalogView.
                var cUi = new PrepaidCardRow { Code = "TTTRUI-" + tag, GroupId = grpId };
                cUiId = svc.Save(cUi).SavedId;
                VerifyCatalogTrashUi(db, PrepaidCardText.TableName, PrepaidCardText.FunctionName, PrepaidCardText.FunctionName,
                    cUiId, cAId, cUi.Code,
                    id => { PrepaidCardRow r = repo.LoadById(id); return r == null ? (int?)null : r.Status; },
                    "Thùng rác Thẻ trả trước §5 (e)");
            }
            finally
            {
                if (usageBillId != null) SafeDeleteById(db, "TDONHANG", usageBillId);
                if (topUpId != null) SafeDeleteById(db, "TTHUCHI", topUpId);
                CleanupRecycleRows(db, "DTHETRATRUOC", cDupId, cUiId, cOrphanId, cAId);
                CleanupRecycleRows(db, "DNHOMTHETRATRUOC", orphanGrpId, grpId);
            }
        }

        private static void RecycleWifiPasswordTests(string db, UserSession admin)
        {
            var svc = new WifiPasswordService(admin);
            var grpSvc = new WifiGroupService(admin);
            var repo = new WifiPasswordRepository(db);
            string tag = DbHelper.NewId().Substring(0, 8);
            string grpId = null, orphanGrpId = null, wAId = null, wDupId = null, wOrphanId = null, wUiId = null;

            try
            {
                grpId = grpSvc.Save(new WifiGroupRow { Name = "NHÓM WF TR " + tag }).SavedId;
                orphanGrpId = grpSvc.Save(new WifiGroupRow { Name = "NHÓM WF XÓA " + tag }).SavedId;

                var wA = new WifiPasswordRow { Name = "WFTRA-" + tag, GroupId = grpId, Note = "Mẫu G4" };
                wAId = svc.Save(wA).SavedId;
                if (string.IsNullOrEmpty(wAId))
                {
                    Check("Thùng rác Wifi: tạo dữ liệu mẫu", false, "không lưu được mật khẩu wifi mẫu");
                    return;
                }

                // (a) MoveToRecycle -> STATUS = -30, ẩn nạp thường & lọc in bill, hiện LoadRecycled.
                WifiPasswordDeleteResult moved = svc.MoveToRecycle(wAId);
                WifiPasswordRow afterMove = repo.LoadById(wAId);
                bool inActive = svc.LoadAll().Exists(x => x.Id == wAId);
                bool inTrash = svc.LoadRecycled().Exists(x => x.Id == wAId);
                int inBillPool = BookingCount(db,
                    "SELECT COUNT(*) FROM DMATKHAUWIFI WHERE ID = @I AND COALESCE(STATUS, 0) = 30", "@I", wAId);
                Check("Thùng rác Wifi §5 (a): MoveToRecycle → STATUS=-30, ẩn nạp thường/in bill, hiện LoadRecycled",
                    moved.Ok && afterMove != null && afterMove.Status == RecycleBin.RecycledStatus
                    && afterMove.ModifiedById == "selftest_tr4" && afterMove.ModifiedAt.HasValue
                    && !inActive && inBillPool == 0 && inTrash,
                    SingleLine(moved.ErrorMessage ?? ("st=" + (afterMove == null ? 0 : afterMove.Status) + ", bill=" + inBillPool)));

                // (d) Thêm mới trùng tên với bản trong thùng rác KHÔNG bị chặn.
                WifiPasswordSaveResult sDup = svc.Save(new WifiPasswordRow { Name = wA.Name, GroupId = grpId });
                wDupId = sDup.SavedId;
                Check("Thùng rác Wifi §5 (d): thêm mới trùng mật khẩu với bản trong thùng rác KHÔNG bị chặn",
                    sDup.Ok && !string.IsNullOrEmpty(wDupId), SingleLine(sDup.ErrorMessage));

                // (c) Restore bị chặn khi đã có mật khẩu đang dùng trùng tên.
                WifiPasswordDeleteResult resBlk = svc.Restore(wAId);
                WifiPasswordRow stillTrash = repo.LoadById(wAId);
                Check("Thùng rác Wifi §5 (c): Restore bị chặn khi đã có mật khẩu đang dùng trùng tên",
                    !resBlk.Ok && resBlk.ErrorMessage == RecycleText.RestoreDuplicate("mật khẩu wifi", wA.Name)
                    && stillTrash != null && stillTrash.Status == RecycleBin.RecycledStatus,
                    SingleLine(resBlk.ErrorMessage));

                // (b) Xóa bản trùng rồi Restore -> STATUS = 30, đúng nhóm cũ; nhóm đã xóa vẫn khôi phục.
                svc.Delete(wDupId);
                wDupId = null;
                WifiPasswordDeleteResult restored = svc.Restore(wAId);
                WifiPasswordRow afterRestore = repo.LoadById(wAId);
                bool backActive = svc.LoadAll().Exists(x => x.Id == wAId);
                bool goneTrash = !svc.LoadRecycled().Exists(x => x.Id == wAId);

                wOrphanId = svc.Save(new WifiPasswordRow { Name = "WFTRO-" + tag, GroupId = orphanGrpId }).SavedId;
                svc.MoveToRecycle(wOrphanId);
                SafeDeleteById(db, "DNHOMWIFI", orphanGrpId);
                orphanGrpId = null;
                WifiPasswordDeleteResult resOrphan = svc.Restore(wOrphanId);
                bool orphanBack = svc.LoadAll().Exists(x => x.Id == wOrphanId);

                Check("Thùng rác Wifi §5 (b): Restore → STATUS=30, đúng nhóm cũ, hết trong LoadRecycled, nhóm đã xóa vẫn khôi phục",
                    restored.Ok && afterRestore != null && afterRestore.Status == RecycleBin.ActiveStatus
                    && afterRestore.GroupId == grpId && backActive && goneTrash && resOrphan.Ok && orphanBack,
                    SingleLine(restored.ErrorMessage ?? ("st=" + (afterRestore == null ? 0 : afterRestore.Status) + ", orph=" + resOrphan.Ok)));

                // (e) UI CatalogView.
                var wUi = new WifiPasswordRow { Name = "WFTRUI-" + tag, GroupId = grpId };
                wUiId = svc.Save(wUi).SavedId;
                VerifyCatalogTrashUi(db, WifiPasswordText.TableName, WifiPasswordText.FunctionName, WifiPasswordText.FunctionName,
                    wUiId, wAId, wUi.Name,
                    id => { WifiPasswordRow r = repo.LoadById(id); return r == null ? (int?)null : r.Status; },
                    "Thùng rác Wifi §5 (e)");
            }
            finally
            {
                CleanupRecycleRows(db, "DMATKHAUWIFI", wDupId, wUiId, wOrphanId, wAId);
                CleanupRecycleRows(db, "DNHOMWIFI", orphanGrpId, grpId);
            }
        }

        private static void RecycleLineNoteTests(string db, UserSession admin)
        {
            var svc = new LineNoteService(db);
            var repo = new LineNoteRepository(db);
            string tag = DbHelper.NewId().Substring(0, 8);
            string parentId = null, childId = null, dupId = null, uiId = null, orphanParentId = null, orphanChildId = null;

            try
            {
                string parentName = "GC Cha TR " + tag;
                string childName = "GC Con TR " + tag;
                parentId = svc.Add(parentName, "", admin).SavedId;
                childId = svc.Add(childName, parentId, admin).SavedId;
                if (string.IsNullOrEmpty(parentId) || string.IsNullOrEmpty(childId))
                {
                    Check("Thùng rác Ghi chú pha chế: tạo dữ liệu mẫu", false, "không thêm được ghi chú mẫu");
                    return;
                }

                // (a) MoveToRecycle -> STATUS = -30, ẩn khỏi LoadAll, hiện ở LoadRecycled.
                LineNoteOpResult moved = svc.MoveToRecycle(childId, admin);
                int? stAfterMove;
                string modBy;
                bool hasModTime;
                ReadRecycleStamp(db, "DGHICHUPHACHE", childId, out stAfterMove, out modBy, out hasModTime);
                bool inActive = repo.LoadAll().Exists(x => x.Id == childId);
                bool inTrash = repo.LoadRecycled().Exists(x => x.Id == childId);
                Check("Thùng rác Ghi chú pha chế §5 (a): MoveToRecycle → STATUS=-30, ẩn khỏi LoadAll, hiện ở LoadRecycled",
                    moved.Ok && stAfterMove == RecycleBin.RecycledStatus && modBy == "selftest_tr4" && hasModTime
                    && !inActive && inTrash,
                    SingleLine(moved.ErrorMessage ?? ("st=" + stAfterMove + ", act=" + inActive + ", tr=" + inTrash)));

                // (d) Thêm mới trùng tên với bản trong thùng rác KHÔNG bị chặn.
                LineNoteOpResult sDup = svc.Add(childName, parentId, admin);
                dupId = sDup.SavedId;
                Check("Thùng rác Ghi chú pha chế §5 (d): thêm mới trùng tên với bản trong thùng rác KHÔNG bị chặn",
                    sDup.Ok && !string.IsNullOrEmpty(dupId), SingleLine(sDup.ErrorMessage));

                // (c) Restore bị chặn khi đã có ghi chú đang dùng trùng tên.
                LineNoteOpResult resBlk = svc.Restore(childId, admin);
                int? stStillTrash = ReadRowStatus(db, "DGHICHUPHACHE", childId);
                Check("Thùng rác Ghi chú pha chế §5 (c): Restore bị chặn khi đã có ghi chú đang dùng trùng tên",
                    !resBlk.Ok && resBlk.ErrorMessage == RecycleText.RestoreDuplicate("ghi chú pha chế", childName)
                    && stStillTrash == RecycleBin.RecycledStatus,
                    SingleLine(resBlk.ErrorMessage));

                // (b) Xóa bản trùng rồi Restore -> STATUS = 30, giữ nguyên nút cha cũ; cha đã xóa vẫn khôi phục.
                svc.DeleteSubtree(dupId, admin);
                dupId = null;
                LineNoteOpResult restored = svc.Restore(childId, admin);
                LineNoteNode restoredNode = repo.LoadAll().Find(x => x.Id == childId);
                bool goneTrash = !repo.LoadRecycled().Exists(x => x.Id == childId);

                orphanParentId = svc.Add("GC Cha Xóa " + tag, "", admin).SavedId;
                orphanChildId = svc.Add("GC Con Mồ Côi " + tag, orphanParentId, admin).SavedId;
                svc.MoveToRecycle(orphanChildId, admin);
                SafeDeleteById(db, "DGHICHUPHACHE", orphanParentId);
                orphanParentId = null;
                LineNoteOpResult resOrphan = svc.Restore(orphanChildId, admin);
                bool orphanBack = repo.LoadAll().Exists(x => x.Id == orphanChildId);

                Check("Thùng rác Ghi chú pha chế §5 (b): Restore → STATUS=30, đúng nhóm cha cũ, cha đã xóa vẫn khôi phục",
                    restored.Ok && restoredNode != null && restoredNode.ParentId == parentId && goneTrash
                    && resOrphan.Ok && orphanBack,
                    SingleLine(restored.ErrorMessage ?? ("parent=" + (restoredNode == null ? "" : restoredNode.ParentId) + ", orph=" + resOrphan.Ok)));

                // (e) UI LineNoteDialog: bấm Xóa -> -30 & biến khỏi cây; nút Thùng rác mở RecycleBinDialog thấy bản ghi; quyền Admin vs Staff.
                string uiName = "GC UI TR " + tag;
                uiId = svc.Add(uiName, parentId, admin).SavedId;
                VerifyLineNoteDialogTrashUi(db, admin, uiId, uiName);
            }
            finally
            {
                CleanupRecycleRows(db, "DGHICHUPHACHE", dupId, uiId, childId, orphanChildId, orphanParentId, parentId);
            }
        }

        private static void VerifyLineNoteDialogTrashUi(string db, UserSession admin, string targetId, string targetName)
        {
            var svc = new LineNoteService(db);
            UserSession prev = AppSession.Current;
            try
            {
                AppSession.Current = admin;
                using (var dlg = new LineNoteDialog(db, true, admin, "Trà đào", "", svc.LoadAll()))
                {
                    dlg.SuppressTrashConfirmForTest = true;
                    dlg.StartPosition = FormStartPosition.Manual;
                    dlg.ShowInTaskbar = false;
                    dlg.Location = new Point(-20000, -20000);
                    dlg.Show();
                    Application.DoEvents();
                    try
                    {
                        TreeNode node = FindTreeNodeByText(dlg.NoteTree.Nodes, targetName);
                        if (node != null)
                            dlg.NoteTree.SelectedNode = node;
                        // Mục "Xóa" chỉ bật khi menu mở (Opening): mở rồi đóng như người dùng bấm chuột phải.
                        dlg.TreeMenuForTest.Show(dlg.NoteTree, new Point(10, 10));
                        Application.DoEvents();
                        dlg.TreeMenuForTest.Close();
                        Application.DoEvents();
                        ToolStripMenuItem miDel = FindMenuItem(dlg.TreeMenuForTest, "Xóa");
                        if (miDel != null)
                            miDel.PerformClick();
                        Application.DoEvents();

                        int? statusAfter = ReadRowStatus(db, "DGHICHUPHACHE", targetId);
                        bool goneFromTree = FindTreeNodeByText(dlg.NoteTree.Nodes, targetName) == null;
                        bool trashBtnOk = dlg.TrashButtonForTest != null
                            && dlg.TrashButtonForTest.Visible
                            && dlg.TrashButtonForTest.Text == RecycleText.TrashNodeTitle;
                        Check("Thùng rác Ghi chú pha chế §5 (e) (Xóa trên LineNoteDialog): thành STATUS=-30, biến khỏi cây, có nút Thùng rác",
                            node != null && statusAfter == RecycleBin.RecycledStatus && goneFromTree && trashBtnOk,
                            "node=" + (node != null) + ", st=" + statusAfter + ", gone=" + goneFromTree + ", btn=" + trashBtnOk);

                        bool adminHasRow, adminRestore, adminDel;
                        InspectRecycleDialog(dlg.CreateTrashDialogForTest(), targetId, out adminHasRow, out adminRestore, out adminDel);

                        AppSession.Current = new UserSession
                        {
                            UserId = "u_staff_tr4", UserName = "staff", DisplayName = "Staff",
                            IsAdmin = false, DatabasePath = db, Permissions = new FunctionPermissions(false)
                        };
                        bool staffHasRow, staffRestore, staffDel;
                        InspectRecycleDialog(dlg.CreateTrashDialogForTest(), targetId, out staffHasRow, out staffRestore, out staffDel);

                        bool staffNoBtn = false;
                        using (var staffDlg = new LineNoteDialog(db, false, AppSession.Current, "Trà đào", "", svc.LoadAll()))
                            staffNoBtn = staffDlg.TrashButtonForTest == null;

                        Check("Thùng rác Ghi chú pha chế §5 (e) (RecycleBinDialog & quyền): thấy bản ghi -30; không phải admin ẩn Xóa vĩnh viễn và nút Thùng rác",
                            adminHasRow && adminRestore && adminDel && staffHasRow && staffRestore && !staffDel && staffNoBtn,
                            "adm=" + adminHasRow + "/" + adminRestore + "/" + adminDel + ", stf=" + staffHasRow + "/" + staffRestore + "/" + staffDel + ", noBtn=" + staffNoBtn);
                    }
                    finally { dlg.Close(); }
                }
            }
            finally { AppSession.Current = prev; }
        }
    }
}
