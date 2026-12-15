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
        private static void RecycleGroup5Tests(string db)
        {
            UserSession saved = AppSession.Current;
            var cfgRepo = new ConfigRepository(db);
            bool oldAudit = SystemConfig.KichHoatLuuVetHoatDong;
            try
            {
                cfgRepo.Save(new[]
                {
                    new ConfigChange { Name = "KichHoatLuuVetHoatDong", DataType = 3, IntValue = 30 }
                }, "selftest_tr5");
                SystemConfig.Reload(db);

                var admin = new UserSession
                {
                    UserId = "selftest_tr5",
                    UserName = "selftest_tr5",
                    DisplayName = "Selftest Trash G5",
                    IsAdmin = true,
                    DatabasePath = db,
                    Permissions = new FunctionPermissions(true)
                };
                AppSession.Current = admin;

                RecyclePickerMenuTests(db, admin);
                RecycleBookingMethodTests(db, admin);
                RecycleVoucherTreeReasonTests(db, admin);
                RecycleProductQuickAddTests(db);
                RecycleAuditTextTests(db, admin);
            }
            finally
            {
                AppSession.Current = saved;
                cfgRepo.Save(new[]
                {
                    new ConfigChange { Name = "KichHoatLuuVetHoatDong", DataType = 3, IntValue = oldAudit ? 30 : 0 }
                }, "selftest_tr5");
                SystemConfig.Reload(db);
            }
        }

        // ------------------------------------------------------------------ (a) Menu chọn món (ServiceOrderView.PickerMenu)

        private static void RecyclePickerMenuTests(string db, UserSession admin)
        {
            var prodRepo = new ProductRepository(db);
            var groupRepo = new ProductGroupRepository(db);
            List<LookupItem> units = new FormRepository(db).LoadAll("DDONVITINH");
            if (units.Count == 0)
            {
                Check("Thùng rác Nhóm 5 (a) menu chọn món: có đơn vị tính để chạy test", false, "DDONVITINH rỗng");
                return;
            }
            string unitId = units[0].Id;
            string tag = DbHelper.NewId().Substring(0, 8);
            string groupId = null, prodRecId = null, prodPermId = null, prodStaffId = null;

            try
            {
                string gerr;
                groupId = groupRepo.Save(new ProductGroupRow { Name = "NHÓM PICKER G5 " + tag }, "selftest_tr5", out gerr);
                if (string.IsNullOrEmpty(groupId))
                {
                    Check("Thùng rác Nhóm 5 (a) menu chọn món: tạo nhóm mẫu", false, SingleLine(gerr));
                    return;
                }

                var opts = new ProductSaveOptions { CodeRequired = false, AllowDuplicateName = false };
                prodRecId = SaveSampleSaleProduct(prodRepo, "Món Picker TR " + tag, "PKR" + tag, groupId, unitId, opts);
                prodPermId = SaveSampleSaleProduct(prodRepo, "Món Picker XH " + tag, "PKP" + tag, groupId, unitId, opts);
                prodStaffId = SaveSampleSaleProduct(prodRepo, "Món Picker NV " + tag, "PKS" + tag, groupId, unitId, opts);
                if (string.IsNullOrEmpty(prodRecId) || string.IsNullOrEmpty(prodPermId) || string.IsNullOrEmpty(prodStaffId))
                {
                    Check("Thùng rác Nhóm 5 (a) menu chọn món: tạo mặt hàng mẫu", false, "không lưu được mặt hàng mẫu");
                    return;
                }

                // Admin: kiểm 2 mục menu, chạy "Chuyển thùng rác" -> STATUS = -30 và biến khỏi lưới, chạy "Xóa khỏi hệ thống" -> xóa hẳn.
                using (var host = MakeOffscreenHost())
                {
                    var view = new ServiceOrderView(admin) { Dock = DockStyle.Fill, SuppressPopup = true };
                    host.Controls.Add(view);
                    host.Show();
                    Application.DoEvents();
                    try
                    {
                        view.MenuPickerForTest.SelectProductById(prodRecId);
                        Application.DoEvents();

                        ContextMenuStrip menu = view.ProductMenuForTest;
                        menu.Show(view.MenuPickerForTest.ProductGridForTest, new Point(10, 10));
                        Application.DoEvents();

                        ToolStripMenuItem miOldDelete = FindMenuItem(menu, "Xóa");
                        ToolStripMenuItem miRecycle = FindMenuItem(menu, "Chuyển thùng rác");
                        ToolStripMenuItem miPermanent = FindMenuItem(menu, "Xóa khỏi hệ thống");
                        bool menuShapeOk = miOldDelete == null && miRecycle != null && miPermanent != null
                            && miRecycle.Enabled && miPermanent.Enabled;
                        menu.Close();
                        Application.DoEvents();

                        Check("Thùng rác Nhóm 5 (a) menu chọn món (Admin): thay 'Xóa' bằng 2 mục 'Chuyển thùng rác' và 'Xóa khỏi hệ thống', cả hai đều bật",
                            menuShapeOk,
                            "oldDel=" + (miOldDelete != null) + ", rec=" + (miRecycle != null && miRecycle.Enabled)
                            + ", perm=" + (miPermanent != null && miPermanent.Enabled));

                        if (miRecycle != null)
                            miRecycle.PerformClick();
                        Application.DoEvents();

                        int? stAfterRecycle = ReadRowStatus(db, "DMATHANG", prodRecId);
                        bool goneFromGrid = !PickerGridContainsProduct(view.MenuPickerForTest, prodRecId);
                        string recycleAudit = ReadLatestAuditNote(db, prodRecId);
                        Check("Thùng rác Nhóm 5 (a) menu chọn món (Chuyển thùng rác): thành STATUS=-30, biến khỏi lưới món, ghi lưu vết thùng rác",
                            stAfterRecycle == RecycleBin.RecycledStatus && goneFromGrid
                            && recycleAudit != null && recycleAudit.StartsWith("Chuyển mặt hàng vào thùng rác:", StringComparison.Ordinal),
                            SingleLine("st=" + stAfterRecycle + ", gone=" + goneFromGrid + ", note=" + (recycleAudit ?? "null")));

                        view.MenuPickerForTest.SelectProductById(prodPermId);
                        Application.DoEvents();
                        if (miPermanent != null)
                            miPermanent.PerformClick();
                        Application.DoEvents();

                        int? stAfterPerm = ReadRowStatus(db, "DMATHANG", prodPermId);
                        Check("Thùng rác Nhóm 5 (a) menu chọn món (Admin Xóa khỏi hệ thống): xóa vĩnh viễn mặt hàng khỏi DMATHANG",
                            stAfterPerm == null && !PickerGridContainsProduct(view.MenuPickerForTest, prodPermId),
                            "st=" + stAfterPerm);
                    }
                    finally { host.Close(); }
                }

                // Không phải quản trị (nhưng có đủ quyền Danh mục mặt hàng): "Chuyển thùng rác" bật, "Xóa khỏi hệ thống" mờ.
                var staffPerms = new FunctionPermissions(false);
                staffPerms.Add("", ProductText.FunctionName, RoleModes.View | RoleModes.Add | RoleModes.Edit | RoleModes.Remove);
                var staff = new UserSession
                {
                    UserId = "selftest_tr5_staff",
                    UserName = "selftest_tr5_staff",
                    DisplayName = "Staff G5",
                    IsAdmin = false,
                    DatabasePath = db,
                    Permissions = staffPerms
                };
                UserSession prev = AppSession.Current;
                AppSession.Current = staff;
                try
                {
                    using (var host = MakeOffscreenHost())
                    {
                        var view = new ServiceOrderView(staff) { Dock = DockStyle.Fill, SuppressPopup = true };
                        host.Controls.Add(view);
                        host.Show();
                        Application.DoEvents();
                        try
                        {
                            view.MenuPickerForTest.SelectProductById(prodStaffId);
                            Application.DoEvents();
                            ContextMenuStrip menu = view.ProductMenuForTest;
                            menu.Show(view.MenuPickerForTest.ProductGridForTest, new Point(10, 10));
                            Application.DoEvents();
                            ToolStripMenuItem miRecycle = FindMenuItem(menu, "Chuyển thùng rác");
                            ToolStripMenuItem miPermanent = FindMenuItem(menu, "Xóa khỏi hệ thống");
                            bool staffRuleOk = miRecycle != null && miRecycle.Enabled
                                && miPermanent != null && !miPermanent.Enabled;
                            menu.Close();
                            Application.DoEvents();
                            Check("Thùng rác Nhóm 5 (a) menu chọn món (không phải quản trị): 'Chuyển thùng rác' bật, 'Xóa khỏi hệ thống' mờ",
                                staffRuleOk,
                                "rec=" + (miRecycle != null && miRecycle.Enabled) + ", perm=" + (miPermanent != null && miPermanent.Enabled));
                        }
                        finally { host.Close(); }
                    }
                }
                finally { AppSession.Current = prev; }
            }
            finally
            {
                CleanupRecycleRows(db, "DMATHANG", prodRecId, prodPermId, prodStaffId);
                CleanupRecycleRows(db, "DNHOMMATHANG", groupId);
            }
        }

        // ------------------------------------------------------------------ (b) Phương thức đặt phòng (DPHUONGTHUCDAT)

        private static void RecycleBookingMethodTests(string db, UserSession admin)
        {
            var repo = new BookingMethodRepository(db);
            var bookingRepo = new BookingRepository(db);
            var formRepo = new FormRepository(db);
            string tag = DbHelper.NewId().Substring(0, 8);
            string parentId = null, childId = null, bookedId = null, dupId = null, uiId = null, bookingId = null;

            try
            {
                string err;
                parentId = repo.Save(new BookingMethodRow { Name = "PT Cha G5 " + tag }, "selftest_tr5", out err);
                childId = repo.Save(new BookingMethodRow { Name = "PT Con G5 " + tag, ParentId = parentId }, "selftest_tr5", out err);
                bookedId = repo.Save(new BookingMethodRow { Name = "PT Đã Đặt G5 " + tag }, "selftest_tr5", out err);
                uiId = repo.Save(new BookingMethodRow { Name = "PT UI G5 " + tag }, "selftest_tr5", out err);
                if (string.IsNullOrEmpty(parentId) || string.IsNullOrEmpty(childId)
                    || string.IsNullOrEmpty(bookedId) || string.IsNullOrEmpty(uiId))
                {
                    Check("Thùng rác Nhóm 5 (b) phương thức đặt: tạo dữ liệu mẫu", false, SingleLine(err));
                    return;
                }

                // Tạo phiếu đặt dùng bookedId: không được chặn chuyển thùng rác, nhưng chặn xóa vĩnh viễn.
                bookingId = DbHelper.NewId();
                DateTime bookDay = new DateTime(2096, 6, 15);
                BookingExec(db,
                    "INSERT INTO TDATHANG (ID, GUID, NAME, NGAY, TENKHACH, DPHUONGTHUCDATID, STATUS, USERCREATEDID) " +
                    "VALUES (@I, @G, @N, @D, 'Khách G5', @M, 30, 'selftest_tr5')",
                    "@I", bookingId, "@G", bookingId, "@N", "DH-G5-" + tag, "@D", bookDay, "@M", bookedId);

                // Có con đang dùng (STATUS = 30) -> CHẶN chuyển vào thùng rác, STATUS giữ 30.
                string parentBlk = repo.MoveToRecycle(parentId, "selftest_tr5");
                int? parentStatusAfterBlk = ReadRowStatus(db, "DPHUONGTHUCDAT", parentId);
                Check("Thùng rác Nhóm 5 (b) phương thức đặt (chặn khi còn con đang dùng): bị chặn và STATUS giữ 30",
                    parentBlk != null && parentStatusAfterBlk == RecycleBin.ActiveStatus,
                    SingleLine(parentBlk ?? ("st=" + parentStatusAfterBlk)));

                // Phương thức đang được phiếu đặt dùng -> đưa vào thùng rác được (-30), ẩn cây & combo, phiếu vẫn hiện ở 'Tất cả' kèm tên.
                string bookedMoveErr = repo.MoveToRecycle(bookedId, "selftest_tr5",
                    n => AuditText.BookingMethodRecycledEntries(db, admin, bookedId, n));
                int? bookedStatus = ReadRowStatus(db, "DPHUONGTHUCDAT", bookedId);
                bool inActive = repo.LoadAll().Exists(x => x.Id == bookedId);
                bool inCombo = formRepo.LoadAll(CatalogKeys.BookingMethod).Exists(x => x.Id == bookedId);
                bool inTrash = repo.LoadRecycled().Exists(x => x.Id == bookedId);
                List<BookingListRow> allBookings = bookingRepo.LoadBookings(new BookingFilter
                {
                    FromDate = bookDay,
                    ToDate = bookDay
                });
                BookingListRow bookedRow = allBookings.Find(x => x.Id == bookingId);
                string permDeleteBlocked = repo.Delete(bookedId);
                Check("Thùng rác Nhóm 5 (b) phương thức đặt (MoveToRecycle đang có phiếu đặt): thành -30, ẩn nạp/combo, hiện thùng rác, phiếu ở Tất cả vẫn hiện tên, xóa vĩnh viễn bị chặn",
                    bookedMoveErr == null && bookedStatus == RecycleBin.RecycledStatus && !inActive && !inCombo && inTrash
                    && bookedRow != null && bookedRow.MethodName == "PT Đã Đặt G5 " + tag && permDeleteBlocked != null,
                    SingleLine(bookedMoveErr ?? ("st=" + bookedStatus + ", mName=" + (bookedRow == null ? "null" : bookedRow.MethodName))));

                // Thêm trùng tên với bản -30 được phép; khôi phục bản -30 bị chặn trùng tên; xóa bản trùng -> khôi phục về 30.
                string dupErr;
                dupId = repo.Save(new BookingMethodRow { Name = "PT Đã Đặt G5 " + tag }, "selftest_tr5", out dupErr);
                string resBlk = repo.Restore(bookedId, "selftest_tr5");
                int? stStillTrash = ReadRowStatus(db, "DPHUONGTHUCDAT", bookedId);
                Check("Thùng rác Nhóm 5 (b) phương thức đặt (trùng tên khi khôi phục): thêm mới bỏ qua -30, Restore trùng tên bị chặn và giữ -30",
                    !string.IsNullOrEmpty(dupId) && dupErr == null
                    && resBlk == RecycleText.RestoreDuplicate("phương thức đặt", "PT Đã Đặt G5 " + tag)
                    && stStillTrash == RecycleBin.RecycledStatus,
                    SingleLine(resBlk ?? dupErr));

                repo.Delete(dupId);
                dupId = null;
                string resOk = repo.Restore(bookedId, "selftest_tr5");
                int? stAfterRestore = ReadRowStatus(db, "DPHUONGTHUCDAT", bookedId);
                Check("Thùng rác Nhóm 5 (b) phương thức đặt (Restore): về STATUS=30, hiện lại LoadAll và biến khỏi LoadRecycled",
                    resOk == null && stAfterRestore == RecycleBin.ActiveStatus
                    && repo.LoadAll().Exists(x => x.Id == bookedId) && !repo.LoadRecycled().Exists(x => x.Id == bookedId),
                    SingleLine(resOk ?? ("st=" + stAfterRestore)));

                // Đưa con vào thùng rác rồi đưa cha vào thùng rác; khôi phục con khi cha đang ở thùng rác -> khôi phục về gốc cây.
                string childMove = repo.MoveToRecycle(childId, "selftest_tr5");
                string parentMove = repo.MoveToRecycle(parentId, "selftest_tr5");
                string childRestore = repo.Restore(childId, "selftest_tr5");
                BookingMethodRow childBack = repo.Load(childId);
                Check("Thùng rác Nhóm 5 (b) phương thức đặt (cha trong thùng rác): con khôi phục về gốc cây (PARENTID/PARENTDIR rỗng)",
                    childMove == null && parentMove == null && childRestore == null
                    && childBack != null && childBack.Status == RecycleBin.ActiveStatus
                    && string.IsNullOrEmpty(childBack.ParentId) && string.IsNullOrEmpty(childBack.ParentDir),
                    SingleLine(childMove ?? parentMove ?? childRestore ?? ("pid=" + (childBack == null ? "null" : childBack.ParentId))));

                // UI BookingListView: nút Xóa trên cây -> -30 & mất khỏi cây; nút Thùng rác mở RecycleBinDialog đúng quyền.
                VerifyBookingListFolderTrashUi(db, admin, uiId, "PT UI G5 " + tag);
            }
            finally
            {
                if (bookingId != null) SafeDeleteById(db, "TDATHANG", bookingId);
                CleanupRecycleRows(db, "DPHUONGTHUCDAT", dupId, childId, parentId, bookedId, uiId);
            }
        }

        private static void VerifyBookingListFolderTrashUi(string db, UserSession admin, string targetId, string targetName)
        {
            UserSession prev = AppSession.Current;
            try
            {
                AppSession.Current = admin;
                using (var host = MakeOffscreenHost())
                {
                    var view = new BookingListView(db)
                    {
                        Dock = DockStyle.Fill,
                        SuppressFolderTrashConfirmForTest = true
                    };
                    host.Controls.Add(view);
                    host.Show();
                    Application.DoEvents();
                    try
                    {
                        TreeNode node = FindTreeNodeByTag(view.FolderTreeForTest.Nodes, targetId);
                        if (node != null)
                            view.FolderTreeForTest.SelectedNode = node;
                        Application.DoEvents();
                        view.FolderDeleteButtonForTest.PerformClick();
                        Application.DoEvents();

                        int? stAfter = ReadRowStatus(db, "DPHUONGTHUCDAT", targetId);
                        bool goneFromTree = FindTreeNodeByTag(view.FolderTreeForTest.Nodes, targetId) == null;
                        bool hasTrashBtn = view.FolderTrashButtonForTest != null && view.FolderTrashButtonForTest.Visible;
                        string folderAudit = ReadLatestAuditNote(db, targetId);
                        Check("Thùng rác Nhóm 5 (b) UI BookingListView: bấm Xóa trên cây → STATUS=-30, mất khỏi cây, có nút Thùng rác, ghi lưu vết thùng rác",
                            node != null && stAfter == RecycleBin.RecycledStatus && goneFromTree && hasTrashBtn
                            && folderAudit == "Chuyển cách đặt bàn vào thùng rác: " + targetName,
                            SingleLine("node=" + (node != null) + ", st=" + stAfter + ", gone=" + goneFromTree + ", btn=" + hasTrashBtn + ", note=" + (folderAudit ?? "null")));

                        bool admRow, admRes, admDel;
                        InspectRecycleDialog(view.CreateFolderTrashDialogForTest(), targetId, out admRow, out admRes, out admDel);

                        var staffPerms = new FunctionPermissions(false);
                        staffPerms.Add("", BookingText.FunctionName, RoleModes.View | RoleModes.Remove);
                        AppSession.Current = new UserSession
                        {
                            UserId = "u_staff_bm_g5", UserName = "staff", DisplayName = "Staff",
                            IsAdmin = false, DatabasePath = db, Permissions = staffPerms
                        };
                        bool stfRow, stfRes, stfDel;
                        InspectRecycleDialog(view.CreateFolderTrashDialogForTest(), targetId, out stfRow, out stfRes, out stfDel);

                        Check("Thùng rác Nhóm 5 (b) UI BookingListView (RecycleBinDialog & quyền): thấy bản -30, Admin có Khôi phục+Xóa vĩnh viễn, không phải admin ẩn Xóa vĩnh viễn",
                            admRow && admRes && admDel && stfRow && stfRes && !stfDel,
                            "adm=" + admRow + "/" + admRes + "/" + admDel + ", stf=" + stfRow + "/" + stfRes + "/" + stfDel);
                    }
                    finally { host.Close(); }
                }
            }
            finally { AppSession.Current = prev; }
        }
    }
}
