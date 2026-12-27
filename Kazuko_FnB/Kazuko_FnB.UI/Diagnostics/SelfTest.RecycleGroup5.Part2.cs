using System;
using System.Collections.Generic;
using System.Windows.Forms;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;

namespace Kazuko_FnB.UI.Diagnostics
{
    public static partial class SelfTest
    {
        // ------------------------------------------------------------------ (c) Lý do thu chi ở VoucherListView

        private static void RecycleVoucherTreeReasonTests(string db, UserSession admin)
        {
            var repo = new CashReasonRepository(db);
            string tag = DbHelper.NewId().Substring(0, 8);
            string rMoveId = null, rPermId = null, rStaffId = null, rSysId = null;

            try
            {
                rMoveId = repo.Save(new CashReasonRow { Name = "LD Cây TR G5 " + tag, IsIncome = true }, "selftest_tr5").SavedId;
                rPermId = repo.Save(new CashReasonRow { Name = "LD Cây XH G5 " + tag, IsIncome = true }, "selftest_tr5").SavedId;
                rStaffId = repo.Save(new CashReasonRow { Name = "LD Cây NV G5 " + tag, IsIncome = true }, "selftest_tr5").SavedId;
                rSysId = DbHelper.NewId();
                BookingExec(db,
                    "INSERT INTO DLYDOTHUCHI (ID, NAME, LALYDOTHU, LOAILYDO, STATUS, USERCREATEDID) " +
                    "VALUES (@I, @N, 30, 0, 30, 'selftest_tr5')",
                    "@I", rSysId, "@N", "LD Hệ Thống G5 " + tag);

                if (string.IsNullOrEmpty(rMoveId) || string.IsNullOrEmpty(rPermId) || string.IsNullOrEmpty(rStaffId))
                {
                    Check("Thùng rác Nhóm 5 (c) VoucherListView: tạo lý do mẫu", false, "không lưu được lý do mẫu");
                    return;
                }

                // Admin: bấm nút Xóa trên cây -> STATUS = -30 (không DELETE), biến khỏi cây; Shift+Delete -> xóa hẳn; lý do hệ thống bị chặn.
                using (var host = MakeOffscreenHost())
                {
                    var view = new VoucherListView(admin, VoucherKind.Income)
                    {
                        Dock = DockStyle.Fill,
                        SuppressPopup = true
                    };
                    host.Controls.Add(view);
                    host.Show();
                    Application.DoEvents();
                    try
                    {
                        TreeView tree = view.GroupTreeForTest.TreeForTest;
                        TreeNode moveNode = FindTreeNodeByTag(tree.Nodes, rMoveId);
                        if (moveNode != null)
                            tree.SelectedNode = moveNode;
                        Application.DoEvents();
                        view.GroupTreeForTest.DeleteButtonForTest.PerformClick();
                        Application.DoEvents();

                        int? stAfterMove = ReadRowStatus(db, "DLYDOTHUCHI", rMoveId);
                        bool goneFromTree = FindTreeNodeByTag(tree.Nodes, rMoveId) == null;
                        bool inTrash = repo.LoadRecycledCashReasons().Exists(x => x.Id == rMoveId);
                        string moveAudit = ReadLatestAuditNote(db, rMoveId);
                        Check("Thùng rác Nhóm 5 (c) VoucherListView (nút Xóa cây lý do): chuyển STATUS=-30 (không DELETE), mất khỏi cây, hiện thùng rác, ghi lưu vết thùng rác",
                            moveNode != null && stAfterMove == RecycleBin.RecycledStatus && goneFromTree && inTrash
                            && moveAudit != null && moveAudit.StartsWith("Chuyển lý do thu chi vào thùng rác:", StringComparison.Ordinal),
                            SingleLine("st=" + stAfterMove + ", gone=" + goneFromTree + ", note=" + (moveAudit ?? "null")));

                        // Lý do hệ thống: nút Xóa mờ và không chuyển thùng rác được.
                        TreeNode sysNode = FindTreeNodeByTag(tree.Nodes, rSysId);
                        if (sysNode != null)
                            tree.SelectedNode = sysNode;
                        Application.DoEvents();
                        bool sysBtnDisabled = !view.GroupTreeForTest.DeleteButtonForTest.Enabled;
                        PressKeyOnFocusedTree(host, tree, view.ProcessTreeKeyForTest, Keys.Delete);
                        Application.DoEvents();
                        int? stSys = ReadRowStatus(db, "DLYDOTHUCHI", rSysId);
                        Check("Thùng rác Nhóm 5 (c) VoucherListView (lý do hệ thống): giữ luật chặn, STATUS giữ 30",
                            sysNode != null && sysBtnDisabled && stSys == RecycleBin.ActiveStatus,
                            "sysNode=" + (sysNode != null) + ", disabled=" + sysBtnDisabled + ", st=" + stSys);

                        // Shift+Delete (Admin): xóa vĩnh viễn lý do đang chọn trên cây.
                        TreeNode permNode = FindTreeNodeByTag(tree.Nodes, rPermId);
                        if (permNode != null)
                            tree.SelectedNode = permNode;
                        bool handled = PressKeyOnFocusedTree(host, tree, view.ProcessTreeKeyForTest, Keys.Shift | Keys.Delete);
                        Application.DoEvents();
                        int? stAfterPerm = ReadRowStatus(db, "DLYDOTHUCHI", rPermId);
                        Check("Thùng rác Nhóm 5 (c) VoucherListView (Shift+Delete Admin): xóa vĩnh viễn lý do khỏi DLYDOTHUCHI",
                            permNode != null && handled && stAfterPerm == null,
                            "handled=" + handled + ", st=" + stAfterPerm);
                    }
                    finally { host.Close(); }
                }

                // Shift+Delete với người không phải quản trị -> bị chặn, STATUS giữ 30.
                var staffPerms = new FunctionPermissions(false);
                staffPerms.Add("", VoucherConstants.FunctionListVoucher, RoleModes.View);
                staffPerms.Add("", VoucherConstants.FunctionReasonCatalog, RoleModes.View | RoleModes.Remove);
                var staff = new UserSession
                {
                    UserId = "selftest_tr5_vstaff",
                    UserName = "selftest_tr5_vstaff",
                    DisplayName = "Staff Voucher G5",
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
                        var view = new VoucherListView(staff, VoucherKind.Income)
                        {
                            Dock = DockStyle.Fill,
                            SuppressPopup = true
                        };
                        host.Controls.Add(view);
                        host.Show();
                        Application.DoEvents();
                        try
                        {
                            TreeView tree = view.GroupTreeForTest.TreeForTest;
                            TreeNode node = FindTreeNodeByTag(tree.Nodes, rStaffId);
                            if (node != null)
                                tree.SelectedNode = node;
                            PressKeyOnFocusedTree(host, tree, view.ProcessTreeKeyForTest, Keys.Shift | Keys.Delete);
                            Application.DoEvents();
                            int? stStaff = ReadRowStatus(db, "DLYDOTHUCHI", rStaffId);
                            Check("Thùng rác Nhóm 5 (c) VoucherListView (Shift+Delete không phải quản trị): bị chặn, STATUS giữ 30",
                                node != null && stStaff == RecycleBin.ActiveStatus
                                && view.LastWarningMessageForTest == RecycleText.PermanentDeleteAdminOnly,
                                SingleLine("st=" + stStaff + ", warn=" + (view.LastWarningMessageForTest ?? "null")));
                        }
                        finally { host.Close(); }
                    }
                }
                finally { AppSession.Current = prev; }
            }
            finally
            {
                CleanupRecycleRows(db, "DLYDOTHUCHI", rMoveId, rPermId, rStaffId, rSysId);
            }
        }

        /// <summary>
        /// Đặt con trỏ vào cây rồi bấm phím ngay. Không gọi DoEvents ở giữa: lúc đó cửa sổ khác có thể giành con trỏ,
        /// phím không tới cây và ca kiểm báo lỗi oan.
        /// </summary>
        private static bool PressKeyOnFocusedTree(Form form, TreeView tree, Func<Keys, bool> pressKey, Keys keyData)
        {
            form.ActiveControl = tree;
            tree.Focus();
            return pressKey(keyData);
        }

        // ------------------------------------------------------------------ (d) ProductQuickAddRepository.LoadSnapshot

        private static void RecycleProductQuickAddTests(string db)
        {
            var prodRepo = new ProductRepository(db);
            var groupRepo = new ProductGroupRepository(db);
            var quickRepo = new ProductQuickAddRepository(db);
            List<LookupItem> units = new FormRepository(db).LoadAll("DDONVITINH");
            if (units.Count == 0)
            {
                Check("Thùng rác Nhóm 5 (d) ProductQuickAdd: có đơn vị tính để chạy test", false, "DDONVITINH rỗng");
                return;
            }
            string unitId = units[0].Id;
            string tag = DbHelper.NewId().Substring(0, 8);
            string groupId = null, prodId = null;

            try
            {
                string gerr;
                groupId = groupRepo.Save(new ProductGroupRow { Name = "NHÓM QA G5 " + tag }, "selftest_tr5", out gerr);
                string name = "Món QA TR G5 " + tag;
                string code = "QAG5" + tag;
                var opts = new ProductSaveOptions { CodeRequired = false, AllowDuplicateName = false };
                prodId = SaveSampleSaleProduct(prodRepo, name, code, groupId, unitId, opts);
                if (string.IsNullOrEmpty(prodId))
                {
                    Check("Thùng rác Nhóm 5 (d) ProductQuickAdd: tạo mặt hàng mẫu", false, "không lưu được mặt hàng mẫu");
                    return;
                }

                string normName = ProductText.NormalizeName(name);
                ProductQuickAddLookupSnapshot snapActive = quickRepo.LoadSnapshot();
                prodRepo.MoveProductToRecycle(prodId, "selftest_tr5");
                ProductQuickAddLookupSnapshot snapRecycled = quickRepo.LoadSnapshot();

                Check("Thùng rác Nhóm 5 (d) ProductQuickAdd.LoadSnapshot: mặt hàng -30 không còn trong ExistingProductNames/Codes",
                    snapActive.ExistingProductNames.Contains(normName) && snapActive.ExistingProductCodes.Contains(code)
                    && !snapRecycled.ExistingProductNames.Contains(normName) && !snapRecycled.ExistingProductCodes.Contains(code),
                    "act=" + snapActive.ExistingProductNames.Contains(normName) + "/" + snapActive.ExistingProductCodes.Contains(code)
                    + ", rec=" + snapRecycled.ExistingProductNames.Contains(normName) + "/" + snapRecycled.ExistingProductCodes.Contains(code));
            }
            finally
            {
                CleanupRecycleRows(db, "DMATHANG", prodId);
                CleanupRecycleRows(db, "DNHOMMATHANG", groupId);
            }
        }

        // ------------------------------------------------------------------ (e) Lưu vết MoveToRecycle

        private static void RecycleAuditTextTests(string db, UserSession admin)
        {
            var custRepo = new CustomerRepository(db);
            var prodRepo = new ProductRepository(db);
            var groupRepo = new ProductGroupRepository(db);
            List<LookupItem> units = new FormRepository(db).LoadAll("DDONVITINH");
            if (units.Count == 0)
            {
                Check("Thùng rác Nhóm 5 (e) lưu vết: có đơn vị tính để chạy test", false, "DDONVITINH rỗng");
                return;
            }
            string unitId = units[0].Id;
            string tag = DbHelper.NewId().Substring(0, 8);
            string custId = null, groupId = null, prodId = null;

            try
            {
                string custName = "Khách Lưu Vết G5 " + tag;
                string custCode = "KHG5" + tag;
                CustomerSaveResult cSave = custRepo.SaveCustomer(
                    new CustomerRow { Name = custName, Code = custCode },
                    "selftest_tr5",
                    new CustomerSaveOptions());
                custId = cSave.SavedId;

                string gerr;
                groupId = groupRepo.Save(new ProductGroupRow { Name = "NHÓM LV G5 " + tag }, "selftest_tr5", out gerr);
                string prodName = "Món Lưu Vết G5 " + tag;
                prodId = SaveSampleSaleProduct(
                    prodRepo, prodName, "LVG5" + tag, groupId, unitId,
                    new ProductSaveOptions { CodeRequired = false, AllowDuplicateName = false });

                if (string.IsNullOrEmpty(custId) || string.IsNullOrEmpty(prodId))
                {
                    Check("Thùng rác Nhóm 5 (e) lưu vết: tạo dữ liệu mẫu", false, "không lưu được khách hàng/mặt hàng mẫu");
                    return;
                }

                CustomerDeleteResult cMoved = custRepo.MoveCustomerToRecycle(
                    custId,
                    admin.UserId,
                    (name, code) => AuditText.CustomerRecycledEntries(db, admin, custId, name, code));
                ProductDeleteResult pMoved = prodRepo.MoveProductToRecycle(
                    prodId,
                    admin.UserId,
                    name => AuditText.ProductRecycledEntries(db, admin, prodId, name));

                string custNote = ReadLatestAuditNote(db, custId);
                string prodNote = ReadLatestAuditNote(db, prodId);
                string bankNote = AuditText.BankAccountRecycled("VCB 1234567890");
                string roomNote = AuditText.RoomRecycled("Bàn 01");
                string reasonNote = AuditText.CashReasonRecycled("Thu khác");

                Check("Thùng rác Nhóm 5 (e) lưu vết MoveToRecycle: khách hàng và mặt hàng ghi đúng chữ 'Chuyển ... vào thùng rác' (và che STK ngân hàng)",
                    cMoved.Ok && pMoved.Ok
                    && custNote == "Chuyển khách hàng vào thùng rác: " + custName + " (" + custCode + ")"
                    && prodNote == "Chuyển mặt hàng vào thùng rác: " + prodName
                    && roomNote == "Chuyển bàn vào thùng rác: Bàn 01"
                    && reasonNote == "Chuyển lý do thu chi vào thùng rác: Thu khác"
                    && bankNote.StartsWith("Chuyển tài khoản ngân hàng vào thùng rác:", StringComparison.Ordinal)
                    && bankNote.IndexOf("1234567890", StringComparison.Ordinal) < 0,
                    SingleLine("cust=" + (custNote ?? "null") + " | prod=" + (prodNote ?? "null") + " | bank=" + bankNote));
            }
            finally
            {
                CleanupRecycleRows(db, "DKHACHHANG", custId);
                CleanupRecycleRows(db, "DMATHANG", prodId);
                CleanupRecycleRows(db, "DNHOMMATHANG", groupId);
            }
        }

        // ------------------------------------------------------------------ Phụ trợ Nhóm 5

        private static string SaveSampleSaleProduct(
            ProductRepository repo, string name, string code, string groupId, string unitId, ProductSaveOptions opts)
        {
            ProductRow row = ProductRow.NewDefault();
            row.Name = name;
            row.Code = code;
            row.TypeId = "0";
            row.UnitId = unitId;
            row.GroupId = groupId;
            row.SellPrice = 30000m;
            return repo.SaveProduct(row, new List<RecipeLine>(), "selftest_tr5", opts).SavedId;
        }

        private static bool PickerGridContainsProduct(MenuPickerView picker, string productId)
        {
            if (picker == null || string.IsNullOrEmpty(productId))
                return false;
            picker.SelectProductById(productId);
            ServiceMenuItem sel = picker.SelectedItem;
            return sel != null && string.Equals(sel.Id, productId, StringComparison.Ordinal);
        }

        private static string ReadLatestAuditNote(string db, string billId)
        {
            if (string.IsNullOrEmpty(billId))
                return null;
            return DbHelper.Read(db, conn => DbHelper.Str(DbHelper.Scalar(conn, null,
                "SELECT FIRST 1 NOTE FROM TLUUVET WHERE SODONHANG = @I ORDER BY TIMECREATED DESC, GIO DESC",
                "@I", billId)));
        }
    }
}
