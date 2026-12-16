using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.UI.Controls;

namespace Kazuko_FnB.UI.Diagnostics
{
    /// <summary>
    /// Selftest giao diện thật cho Thùng rác phiếu thu, phiếu chi (<see cref="VoucherListView"/> &amp; <see cref="FilterTree"/>):
    /// dựng màn trên Form đã Show ngoài màn hình, bấm nút/menu/cây/phím tắt thật.
    /// </summary>
    public static partial class SelfTest
    {
        private static void VoucherTrashUiTests(string db, UserSession admin)
        {
            string tag = DbHelper.NewId().Substring(0, 8).ToUpperInvariant();
            DateTime oldDate = new DateTime(2002, 6, 10);
            string storeAId = DbHelper.NewId();
            string storeBId = DbHelper.NewId();
            string incReasonId = DbHelper.NewId();
            string expReasonId = DbHelper.NewId();
            var voucherIds = new List<string>();

            try
            {
                BookingExec(db, "INSERT INTO DCUAHANG (ID, NAME, STATUS, USERCREATEDID) VALUES (@I, @N, 30, 'selftest_vtr')",
                    "@I", storeAId, "@N", "CH VTR A " + tag);
                BookingExec(db, "INSERT INTO DCUAHANG (ID, NAME, STATUS, USERCREATEDID) VALUES (@I, @N, 30, 'selftest_vtr')",
                    "@I", storeBId, "@N", "CH VTR B " + tag);
                BookingExec(db, "INSERT INTO DLYDOTHUCHI (ID, NAME, LALYDOTHU, LOAILYDO, STATUS, USERCREATEDID) VALUES (@I, @N, 30, -1, 30, 'selftest_vtr')",
                    "@I", incReasonId, "@N", "LD Thu UI VTR " + tag);
                BookingExec(db, "INSERT INTO DLYDOTHUCHI (ID, NAME, LALYDOTHU, LOAILYDO, STATUS, USERCREATEDID) VALUES (@I, @N, 0, 2, 30, 'selftest_vtr')",
                    "@I", expReasonId, "@N", "LD Chi UI VTR " + tag);

                var svc = new VoucherService(admin);
                var ptA = new VoucherRow
                {
                    Name = "PT-VTR-A-" + tag, Date = oldDate, Kind = VoucherKind.Income,
                    ObjectName = "Khách A VTR " + tag, StoreId = storeAId, ReasonId = incReasonId,
                    Amount = 120000m, Description = "Thu UI A " + tag
                };
                var ptB = new VoucherRow
                {
                    Name = "PT-VTR-B-" + tag, Date = oldDate, Kind = VoucherKind.Income,
                    ObjectName = "Khách B VTR " + tag, StoreId = storeBId, ReasonId = incReasonId,
                    Amount = 90000m, Description = "Thu UI B " + tag
                };
                var pcA = new VoucherRow
                {
                    Name = "PC-VTR-A-" + tag, Date = oldDate, Kind = VoucherKind.Expense,
                    ObjectName = "Chi A VTR " + tag, StoreId = storeAId, ReasonId = expReasonId,
                    Amount = 30000m, Description = "Chi UI A " + tag
                };
                if (svc.Save(ptA).Ok) voucherIds.Add(ptA.Id);
                if (svc.Save(ptB).Ok) voucherIds.Add(ptB.Id);
                if (svc.Save(pcA).Ok) voucherIds.Add(pcA.Id);

                // Đưa trước phiếu chi pcA và phiếu thu ptB vào thùng rác để kiểm lọc đúng loại & giới hạn cửa hàng.
                svc.MoveToRecycle(pcA.Id);
                svc.MoveToRecycle(ptB.Id);

                // 1. Màn Admin: nút Thùng rác, xóa thường -> -30, bỏ qua ngày/cửa hàng chọn, nút mờ đúng, menu Khôi phục/Xóa vĩnh viễn, rời Thùng rác nút phục hồi, Shift+Delete xóa hẳn.
                using (Form host = MakeOffscreenHost())
                {
                    var view = new VoucherListView(admin, VoucherKind.Income) { Dock = DockStyle.Fill, SuppressPopup = true };
                    int dialogOpened = 0;
                    view.DialogOpenerForTest = delegate { dialogOpened++; return DialogResult.Cancel; };
                    host.Controls.Add(view);
                    host.Show();
                    Application.DoEvents();
                    try
                    {
                        TreeView tree = view.GroupTreeForTest.TreeForTest;
                        TreeNode trashNode = view.GroupTreeForTest.TrashNodeForTest;
                        bool trashIsLastSibling = trashNode != null && tree.Nodes.Count > 0
                            && ReferenceEquals(tree.Nodes[0].LastNode, trashNode)
                            && trashNode.Text == RecycleText.TrashNodeTitle;

                        // Menu lưới thường không hiện Khôi phục / Xóa vĩnh viễn.
                        view.GridMenuForTest.Show(view.GridForTest, new Point(10, 10));
                        Application.DoEvents();
                        ToolStripMenuItem miRestoreNormal = FindMenuItemByText(view.GridMenuForTest, RecycleText.RestoreMenu);
                        ToolStripMenuItem miPermNormal = FindMenuItemByText(view.GridMenuForTest, RecycleText.PermanentDeleteMenu);
                        bool normalMenuHidden = miRestoreNormal != null && !miRestoreNormal.Visible
                            && miPermNormal != null && !miPermNormal.Visible;
                        view.GridMenuForTest.Close();

                        // Mở khoảng ngày chứa oldDate để chọn ptA; kiểm Delete & Shift+Delete từ ô Tìm kiếm / ô Ngày không chuyển hay xóa phiếu.
                        view.FromDateBoxForTest.Value = oldDate.AddDays(-1);
                        view.ToDateBoxForTest.Value = oldDate.AddDays(1);
                        view.FilterButtonForTest.PerformClick();
                        Application.DoEvents();
                        bool selA = view.SelectRowByIdForTest(ptA.Id);

                        host.ActiveControl = view.SearchBoxForTest.Inner;
                        view.SearchBoxForTest.Inner.Focus();
                        Application.DoEvents();
                        view.DispatchKeyDownForTest(view.SearchBoxForTest.Inner, Keys.Delete);
                        view.DispatchKeyDownForTest(view.SearchBoxForTest.Inner, Keys.Shift | Keys.Delete);
                        view.ProcessTreeKeyForTest(Keys.Delete);
                        view.ProcessTreeKeyForTest(Keys.Shift | Keys.Delete);
                        view.DispatchKeyDownForTest(view.FromDateBoxForTest.Inner, Keys.Delete);
                        view.DispatchKeyDownForTest(view.FromDateBoxForTest.Inner, Keys.Shift | Keys.Delete);
                        view.DispatchKeyDownForTest(view.ToDateBoxForTest.Inner, Keys.Delete);
                        view.DispatchKeyDownForTest(view.ToDateBoxForTest.Inner, Keys.Shift | Keys.Delete);
                        Application.DoEvents();
                        VoucherRow ptAAfterNormalEditorKeys = svc.LoadById(ptA.Id);
                        bool normalEditorKeysSafe = ptAAfterNormalEditorKeys != null
                            && ptAAfterNormalEditorKeys.Status == VoucherRepository.ActiveStatus;

                        view.RemoveButtonForTest.PerformClick();
                        Application.DoEvents();
                        VoucherRow ptAAfterUiMove = svc.LoadById(ptA.Id);

                        // Đặt ngày hẹp hôm nay (không chứa oldDate) và chọn cửa hàng B, rồi chọn nút Thùng rác.
                        view.FromDateBoxForTest.Value = DateTime.Today;
                        view.ToDateBoxForTest.Value = DateTime.Today;
                        SelectLookupComboById(view.StoreComboForTest, storeBId);
                        Application.DoEvents();
                        if (trashNode != null)
                            tree.SelectedNode = trashNode;
                        Application.DoEvents();

                        bool hasPtAInTrash = GridContainsVoucherId(view.GridForTest, ptA.Id);
                        bool hasPtBInTrash = GridContainsVoucherId(view.GridForTest, ptB.Id);
                        bool excludesExpenseInIncomeTrash = !GridContainsVoucherId(view.GridForTest, pcA.Id);

                        // Ô Tìm kiếm vẫn lọc trong thùng rác.
                        view.SearchBoxForTest.Text = "Khách A VTR " + tag;
                        Application.DoEvents();
                        bool searchInTrashOk = view.GridForTest.Rows.Count == 1
                            && GridContainsVoucherId(view.GridForTest, ptA.Id);

                        // Trạng thái nút thanh công cụ + cây khi đứng ở Thùng rác.
                        bool selInTrash = view.SelectRowByIdForTest(ptA.Id);
                        Application.DoEvents();
                        bool trashButtonsOk = view.IsTrashView
                            && !view.AddButtonForTest.Enabled
                            && !view.EditButtonForTest.Enabled
                            && !view.PrintButtonForTest.Enabled
                            && view.RemoveButtonForTest.Enabled
                            && view.ExcelButtonForTest.Enabled
                            && !view.GroupTreeForTest.EditButtonForTest.Enabled
                            && !view.GroupTreeForTest.DeleteButtonForTest.Enabled;

                        // Phím tắt & In trong thùng rác đi qua KeyDown của lưới không làm gì; Delete/Shift+Delete từ ô Tìm kiếm/Ngày & trên cây ở nút Thùng rác không xóa phiếu.
                        int dlgBefore = dialogOpened;
                        host.ActiveControl = view.GridForTest;
                        view.GridForTest.Focus();
                        Application.DoEvents();
                        view.DispatchKeyDownForTest(view.GridForTest, Keys.Insert);
                        view.DispatchKeyDownForTest(view.GridForTest, Keys.F4);
                        view.DispatchKeyDownForTest(view.GridForTest, Keys.Control | Keys.P);
                        bool printBlocked = !view.PrintList();

                        host.ActiveControl = view.SearchBoxForTest.Inner;
                        view.SearchBoxForTest.Inner.Focus();
                        Application.DoEvents();
                        view.DispatchKeyDownForTest(view.SearchBoxForTest.Inner, Keys.Delete);
                        view.DispatchKeyDownForTest(view.SearchBoxForTest.Inner, Keys.Shift | Keys.Delete);
                        view.ProcessTreeKeyForTest(Keys.Delete);
                        view.ProcessTreeKeyForTest(Keys.Shift | Keys.Delete);
                        view.DispatchKeyDownForTest(view.FromDateBoxForTest.Inner, Keys.Delete);
                        view.DispatchKeyDownForTest(view.FromDateBoxForTest.Inner, Keys.Shift | Keys.Delete);
                        view.DispatchKeyDownForTest(view.ToDateBoxForTest.Inner, Keys.Delete);
                        view.DispatchKeyDownForTest(view.ToDateBoxForTest.Inner, Keys.Shift | Keys.Delete);

                        host.ActiveControl = tree;
                        tree.Focus();
                        Application.DoEvents();
                        view.ProcessTreeKeyForTest(Keys.Delete);
                        view.ProcessTreeKeyForTest(Keys.Shift | Keys.Delete);
                        Application.DoEvents();
                        VoucherRow ptAAfterTrashEditorKeys = svc.LoadById(ptA.Id);
                        bool trashEditorKeysSafe = ptAAfterTrashEditorKeys != null
                            && ptAAfterTrashEditorKeys.Status == VoucherRepository.DeletedStatus;
                        bool blockedActionsOk = dialogOpened == dlgBefore && printBlocked && trashEditorKeysSafe;

                        // Menu chuột phải ở Thùng rác: Thêm/Sửa/In mờ, Khôi phục & Xóa vĩnh viễn hiện và bật; bấm Khôi phục đưa ptA về 30.
                        view.GridMenuForTest.Show(view.GridForTest, new Point(10, 10));
                        Application.DoEvents();
                        ToolStripMenuItem miAddTr = FindMenuItemByText(view.GridMenuForTest, "Thêm mới");
                        ToolStripMenuItem miEditTr = FindMenuItemByText(view.GridMenuForTest, "Chỉnh sửa");
                        ToolStripMenuItem miPrintTr = FindMenuItemByText(view.GridMenuForTest, "In danh sách");
                        ToolStripMenuItem miRestoreTr = FindMenuItemByText(view.GridMenuForTest, RecycleText.RestoreMenu);
                        ToolStripMenuItem miPermTr = FindMenuItemByText(view.GridMenuForTest, RecycleText.PermanentDeleteMenu);
                        bool trashMenuOk = miAddTr != null && !miAddTr.Enabled
                            && miEditTr != null && !miEditTr.Enabled
                            && miPrintTr != null && !miPrintTr.Enabled
                            && miRestoreTr != null && miRestoreTr.Visible && miRestoreTr.Enabled
                            && miPermTr != null && miPermTr.Visible && miPermTr.Enabled;
                        if (miRestoreTr != null)
                            miRestoreTr.PerformClick();
                        view.GridMenuForTest.Close();
                        Application.DoEvents();
                        VoucherRow ptAAfterRestore = svc.LoadById(ptA.Id);

                        // Rời nút Thùng rác -> các nút trở lại đúng trạng thái; Shift+Delete đi qua KeyDown của lưới thường xóa vĩnh viễn ptA.
                        view.SearchBoxForTest.Text = "";
                        view.FromDateBoxForTest.Value = oldDate.AddDays(-1);
                        view.ToDateBoxForTest.Value = oldDate.AddDays(1);
                        SelectLookupComboById(view.StoreComboForTest, "");
                        tree.SelectedNode = tree.Nodes[0];
                        Application.DoEvents();
                        bool selBackA = view.SelectRowByIdForTest(ptA.Id);
                        Application.DoEvents();
                        bool leaveButtonsOk = !view.IsTrashView
                            && view.AddButtonForTest.Enabled
                            && view.EditButtonForTest.Enabled
                            && view.PrintButtonForTest.Enabled
                            && view.RemoveButtonForTest.Enabled;

                        host.ActiveControl = view.GridForTest;
                        view.GridForTest.Focus();
                        Application.DoEvents();
                        view.DispatchKeyDownForTest(view.GridForTest, Keys.Shift | Keys.Delete);
                        Application.DoEvents();
                        bool shiftDelPermOk = svc.LoadById(ptA.Id) == null;

                        Check("Thùng rác phiếu UI (Admin): nút Thùng rác cuối cây, bỏ qua ngày/cửa hàng chọn, lọc tìm kiếm, nút & menu mờ đúng, Khôi phục & rời Thùng rác & Shift+Delete lưới thường",
                            trashIsLastSibling && normalMenuHidden && selA
                            && ptAAfterUiMove != null && ptAAfterUiMove.Status == VoucherRepository.DeletedStatus
                            && hasPtAInTrash && hasPtBInTrash && excludesExpenseInIncomeTrash && searchInTrashOk
                            && selInTrash && trashButtonsOk && blockedActionsOk && trashMenuOk
                            && ptAAfterRestore != null && ptAAfterRestore.Status == VoucherRepository.ActiveStatus
                            && selBackA && leaveButtonsOk && shiftDelPermOk,
                            SingleLine("node=" + trashIsLastSibling + ", normMenu=" + normalMenuHidden
                                + ", trRows=" + hasPtAInTrash + "/" + hasPtBInTrash + "/" + excludesExpenseInIncomeTrash
                                + ", srch=" + searchInTrashOk + ", btns=" + trashButtonsOk
                                + ", blk=" + blockedActionsOk + ", trMenu=" + trashMenuOk
                                + ", leave=" + leaveButtonsOk + ", sDel=" + shiftDelPermOk));

                        Check("Thùng rác phiếu UI (Delete & Shift+Delete từ ô Tìm kiếm và ô Ngày): không chuyển thùng rác và không xóa phiếu ở cả lưới thường lẫn Thùng rác",
                            normalEditorKeysSafe && trashEditorKeysSafe,
                            "normalSafe=" + normalEditorKeysSafe + ", trashSafe=" + trashEditorKeysSafe);
                    }
                    finally { host.Close(); }
                }

                // 2. Phân quyền UI: không có quyền Xóa -> ẩn nút Thùng rác; nhân viên có quyền Xóa + giới hạn Store A -> chỉ thấy Store A trong thùng rác & nút Xóa vĩnh viễn mờ.
                var ptA2 = new VoucherRow
                {
                    Name = "PT-VTR-A2-" + tag, Date = oldDate, Kind = VoucherKind.Income,
                    ObjectName = "Khách A2 VTR " + tag, StoreId = storeAId, ReasonId = incReasonId,
                    Amount = 50000m, Description = "Thu UI A2 " + tag
                };
                if (svc.Save(ptA2).Ok) voucherIds.Add(ptA2.Id);
                svc.MoveToRecycle(ptA2.Id);

                var viewOnlyPerms = new FunctionPermissions(false);
                viewOnlyPerms.Add("fn_v", VoucherConstants.FunctionListVoucher, RoleModes.View);
                var viewOnlySess = new UserSession
                {
                    UserId = "u_vtr_ro", UserName = "u_vtr_ro", DisplayName = "Chỉ xem",
                    IsAdmin = false, DatabasePath = db, Permissions = viewOnlyPerms,
                    Stores = new List<StoreRecord> { new StoreRecord { Id = storeAId, Name = "CH VTR A " + tag } }
                };
                bool hiddenWhenNoRemovePerm;
                using (Form host = MakeOffscreenHost())
                {
                    var view = new VoucherListView(viewOnlySess, VoucherKind.Income) { Dock = DockStyle.Fill, SuppressPopup = true };
                    host.Controls.Add(view);
                    host.Show();
                    Application.DoEvents();
                    hiddenWhenNoRemovePerm = view.GroupTreeForTest.TrashNodeForTest == null;
                    host.Close();
                }

                var staffPerms = new FunctionPermissions(false);
                staffPerms.Add("fn_v", VoucherConstants.FunctionListVoucher, RoleModes.View | RoleModes.Remove);
                var staffSess = new UserSession
                {
                    UserId = "u_vtr_st", UserName = "u_vtr_st", DisplayName = "Nhân viên Store A",
                    IsAdmin = false, DatabasePath = db, Permissions = staffPerms,
                    Stores = new List<StoreRecord> { new StoreRecord { Id = storeAId, Name = "CH VTR A " + tag } }
                };
                bool staffTrashOk = false;
                using (Form host = MakeOffscreenHost())
                {
                    var view = new VoucherListView(staffSess, VoucherKind.Income) { Dock = DockStyle.Fill, SuppressPopup = true };
                    host.Controls.Add(view);
                    host.Show();
                    Application.DoEvents();
                    try
                    {
                        TreeNode tr = view.GroupTreeForTest.TrashNodeForTest;
                        if (tr != null)
                            view.GroupTreeForTest.TreeForTest.SelectedNode = tr;
                        Application.DoEvents();
                        bool seesStoreAOnly = GridContainsVoucherId(view.GridForTest, ptA2.Id)
                            && !GridContainsVoucherId(view.GridForTest, ptB.Id);
                        view.SelectRowByIdForTest(ptA2.Id);
                        Application.DoEvents();
                        bool removeDisabled = !view.RemoveButtonForTest.Enabled;
                        view.GridMenuForTest.Show(view.GridForTest, new Point(10, 10));
                        Application.DoEvents();
                        ToolStripMenuItem miRest = FindMenuItemByText(view.GridMenuForTest, RecycleText.RestoreMenu);
                        ToolStripMenuItem miPerm = FindMenuItemByText(view.GridMenuForTest, RecycleText.PermanentDeleteMenu);
                        bool menuStateOk = miRest != null && miRest.Visible && miRest.Enabled
                            && miPerm != null && miPerm.Visible && !miPerm.Enabled;
                        view.GridMenuForTest.Close();

                        // Phím Delete trên lưới trong thùng rác với nhân viên bị chặn bằng RecycleText.PermanentDeleteAdminOnly.
                        host.ActiveControl = view.GridForTest;
                        view.GridForTest.Focus();
                        Application.DoEvents();
                        view.DispatchKeyDownForTest(view.GridForTest, Keys.Delete);
                        Application.DoEvents();
                        bool keyBlocked = view.LastWarningMessageForTest == RecycleText.PermanentDeleteAdminOnly
                            && svc.LoadById(ptA2.Id) != null;

                        staffTrashOk = tr != null && seesStoreAOnly && removeDisabled && menuStateOk && keyBlocked;
                    }
                    finally { host.Close(); }
                }

                // 3. FilterTree ở màn phiếu kho không bật cờ nên không hiện nút Thùng rác.
                bool stockTreeUnchanged;
                using (Form host = MakeOffscreenHost())
                {
                    var stockView = new StockDocumentListView(admin, StockDocumentKind.Export) { Dock = DockStyle.Fill, SuppressPopup = true };
                    host.Controls.Add(stockView);
                    host.Show();
                    Application.DoEvents();
                    stockTreeUnchanged = !stockView.GroupTreeForTest.ShowTrashNode
                        && stockView.GroupTreeForTest.TrashNodeForTest == null;
                    host.Close();
                }

                Check("Thùng rác phiếu UI (phân quyền, giới hạn cửa hàng & FilterTree màn phiếu kho): thiếu quyền Xóa ẩn nút; nhân viên chỉ thấy CH mình và bị chặn xóa vĩnh viễn; màn phiếu kho không đổi",
                    hiddenWhenNoRemovePerm && staffTrashOk && stockTreeUnchanged,
                    "noPermHide=" + hiddenWhenNoRemovePerm + ", staff=" + staffTrashOk + ", stock=" + stockTreeUnchanged);
            }
            finally
            {
                foreach (string vid in voucherIds)
                {
                    BookingExec(db, "DELETE FROM TLUUVET WHERE SODONHANG = @I", "@I", vid);
                    SafeDeleteById(db, "TTHUCHI", vid);
                }
                SafeDeleteById(db, "DLYDOTHUCHI", incReasonId);
                SafeDeleteById(db, "DLYDOTHUCHI", expReasonId);
                SafeDeleteById(db, "DCUAHANG", storeAId);
                SafeDeleteById(db, "DCUAHANG", storeBId);
            }
        }

        private static bool GridContainsVoucherId(DataGridView grid, string id)
        {
            if (grid == null || string.IsNullOrEmpty(id))
                return false;
            foreach (DataGridViewRow r in grid.Rows)
            {
                var row = r.Tag as VoucherRow;
                if (row != null && string.Equals(row.Id, id, StringComparison.Ordinal))
                    return true;
            }
            return false;
        }

        private static void SelectLookupComboById(ComboBox combo, string id)
        {
            if (combo == null)
                return;
            for (int i = 0; i < combo.Items.Count; i++)
            {
                var item = combo.Items[i] as LookupItem;
                if (item != null && string.Equals(item.Id ?? "", id ?? "", StringComparison.Ordinal))
                {
                    combo.SelectedIndex = i;
                    return;
                }
            }
        }
    }
}
