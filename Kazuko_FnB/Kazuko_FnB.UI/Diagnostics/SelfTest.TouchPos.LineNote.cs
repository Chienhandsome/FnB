using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Infrastructure;
using Kazuko_FnB.Services;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Dialogs;
using Kazuko_FnB.UI.Touch;

namespace Kazuko_FnB.UI.Diagnostics
{
    /// <summary>
    /// Selftest chức năng "pos-ghi-chu" theo docs/specs/pos-cam-ung/ghi-chu.md (Nghiệm thu 1..3;
    /// Nghiệm thu 4..6 nằm ở SelfTest.TouchPos.LineNote.Catalog.cs).
    /// Tự tạo dữ liệu mẫu trên bản sao DB và dọn sạch sau khi chạy.
    /// </summary>
    public static partial class SelfTest
    {
        private sealed class TouchLineNoteFixture
        {
            public string Tag;
            public string ActorId;
            public string StoreId;
            public string WarehouseId;
            public string UnitId;
            public string AreaId;
            public string TableId;
            public string GroupId;
            public string ProductId;
            public string StockOrderId;
            public string BillId;
            public string RootNoteId;
            public string ChildNoteId;
            public string InactiveNoteId;
            public readonly List<string> ExtraNoteIds = new List<string>();
        }

        private static void TouchPosLineNoteTests(string db)
        {
            string tag = DbHelper.NewId().Substring(0, 6);
            string actorId = "selftest-tln-" + tag;
            var admin = new UserSession
            {
                UserId = actorId,
                UserName = "tln_admin",
                DisplayName = "Quản trị ghi chú",
                RoleText = "Quản trị viên",
                IsAdmin = true,
                DatabasePath = db,
                Permissions = new FunctionPermissions(true)
            };
            var staff = new UserSession
            {
                UserId = "selftest-tln-staff-" + tag,
                UserName = "tln_staff",
                DisplayName = "Nhân viên thường",
                RoleText = "Phục vụ",
                IsAdmin = false,
                DatabasePath = db,
                Permissions = new FunctionPermissions(false)
            };

            string prevGridDir = TouchGridSettingsStore.DirectoryOverride;
            string tempGridDir = Path.Combine(Path.GetTempPath(), "kazuko-st-linenote-" + tag);
            TouchLineNoteFixture fx = SeedTouchLineNoteFixture(db, tag, actorId);
            try
            {
                TouchGridSettingsStore.DirectoryOverride = tempGridDir;

                TouchLineNotePreviewAndSelectTests(db, admin, fx);
                TouchLineNoteCancelAndOtherTests(db, admin, fx);
                TouchLineNoteNumpadIntegrationTests(db, fx);
                TouchLineNoteCatalogAndRoleTests(db, admin, staff, fx);
                TouchLineNoteGearSettingsTests(db, admin, fx);
                TouchLineNoteWordingTests(db, admin, fx);
            }
            finally
            {
                ResetTouchLineNoteHooks();
                TouchGridSettingsStore.DirectoryOverride = prevGridDir;
                try { if (Directory.Exists(tempGridDir)) Directory.Delete(tempGridDir, true); } catch { }
                CleanupTouchLineNoteFixture(db, fx);
            }
        }

        private static void ResetTouchLineNoteHooks()
        {
            TouchLineNoteDialog.PromptOverrideForTest = null;
            TouchTextPromptDialog.PromptOverrideForTest = null;
            TouchConfirmDialog.ConfirmOverrideForTest = null;
            TouchColumnChooserForm.PromptOverrideForTest = null;
            TouchNumpadDialog.PromptOverrideForTest = null;
            TouchLineEditDialog.PromptOverrideForTest = null;
        }

        private static TouchLineNoteFixture SeedTouchLineNoteFixture(string db, string tag, string actorId)
        {
            var fx = new TouchLineNoteFixture { Tag = tag, ActorId = actorId };
            DateTime now = new InvoiceNumberRepository(db).GetServerTimestamp();
            DbHelper.InTransaction(db, (conn, tx) =>
            {
                fx.StoreId = DbHelper.Str(DbHelper.Scalar(conn, tx, "SELECT FIRST 1 ID FROM DCUAHANG WHERE STATUS = 30 ORDER BY NAME"));
                fx.UnitId = DbHelper.Str(DbHelper.Scalar(conn, tx, "SELECT FIRST 1 ID FROM DDONVITINH WHERE STATUS = 30 ORDER BY NAME"));

                fx.WarehouseId = DbHelper.NewId();
                DbHelper.Exec(conn, tx,
                    "INSERT INTO DKHOHANG (ID, NAME, STATUS, DCUAHANGID, USERCREATEDID, TIMECREATED) VALUES (@I, @N, 30, @S, @U, @T)",
                    "@I", fx.WarehouseId, "@N", "KHO TLN " + tag, "@S", fx.StoreId, "@U", actorId, "@T", now);

                fx.AreaId = DbHelper.NewId();
                DbHelper.Exec(conn, tx,
                    "INSERT INTO DKHUVUC (ID, NAME, DKHOHANGID, DGIAMATHANGID, CACHTINHGIO, TABHIENTHI, STATUS, PARENTID, PARENTDIR, SORTORDER, USERCREATEDID, TIMECREATED) " +
                    "VALUES (@I, @N, @W, '1', 1, 0, 30, '', '', 'ZZLN', @U, @T)",
                    "@I", fx.AreaId, "@N", "KV TLN " + tag, "@W", fx.WarehouseId, "@U", actorId, "@T", now);

                fx.TableId = InsertTestTable(conn, tx, "TLN-B1-" + tag, fx.AreaId, 0, now);

                fx.GroupId = DbHelper.NewId();
                DbHelper.Exec(conn, tx,
                    "INSERT INTO DNHOMMATHANG (ID, NAME, CODE, DLOAIDOID, PARENTID, PARENTDIR, SORTORDER, STATUS, USERCREATEDID, TIMECREATED) " +
                    "VALUES (@I, @N, '', '1', '', '', 'ZZLN', 30, @U, @T)",
                    "@I", fx.GroupId, "@N", "Nhom TLN " + tag, "@U", actorId, "@T", now);

                fx.ProductId = InsertTouchProduct(conn, tx, "Trà đào cam sả " + tag, fx.GroupId, fx.UnitId, "0", 35000m, 40000m, 0, 0, null, now);

                fx.StockOrderId = DbHelper.NewId();
                DbHelper.Exec(conn, tx,
                    "INSERT INTO TDONHANG (ID, NAME, LOAI, STATUS, DATHANHTOAN, NGAY, DKHONHAPID, DCUAHANGID, USERCREATEDID, TIMECREATED) " +
                    "VALUES (@I, @N, 97, 30, 0, @D, @W, @S, @U, @T)",
                    "@I", fx.StockOrderId, "@N", "TONDAU-TLN-" + tag, "@D", now.Date, "@W", fx.WarehouseId, "@S", fx.StoreId, "@U", actorId, "@T", now);
                InsertOpeningStockLine(conn, tx, fx.StockOrderId, fx.ProductId, fx.UnitId, fx.WarehouseId, 100m, now);

                fx.RootNoteId = DbHelper.NewId();
                fx.ChildNoteId = DbHelper.NewId();
                fx.InactiveNoteId = DbHelper.NewId();
                DbHelper.Exec(conn, tx,
                    "INSERT INTO DGHICHUPHACHE (ID, NAME, STATUS, SORTORDER, PARENTID, PARENTDIR, USERCREATEDID, TIMECREATED) " +
                    "VALUES (@I, @N, 30, 'AA01', '', '', @U, @T)",
                    "@I", fx.RootNoteId, "@N", "Đường TLN " + tag, "@U", actorId, "@T", now);
                DbHelper.Exec(conn, tx,
                    "INSERT INTO DGHICHUPHACHE (ID, NAME, STATUS, SORTORDER, PARENTID, PARENTDIR, USERCREATEDID, TIMECREATED) " +
                    "VALUES (@I, @N, 30, 'AA02', @P, @PD, @U, @T)",
                    "@I", fx.ChildNoteId, "@N", "Ít đường TLN " + tag, "@P", fx.RootNoteId, "@PD", fx.RootNoteId + ":", "@U", actorId, "@T", now);
                DbHelper.Exec(conn, tx,
                    "INSERT INTO DGHICHUPHACHE (ID, NAME, STATUS, SORTORDER, PARENTID, PARENTDIR, USERCREATEDID, TIMECREATED) " +
                    "VALUES (@I, @N, 0, 'AA03', '', '', @U, @T)",
                    "@I", fx.InactiveNoteId, "@N", "Ghi chú ẩn " + tag, "@U", actorId, "@T", now);

                for (int i = 1; i <= 20; i++)
                {
                    string id = DbHelper.NewId();
                    fx.ExtraNoteIds.Add(id);
                    DbHelper.Exec(conn, tx,
                        "INSERT INTO DGHICHUPHACHE (ID, NAME, STATUS, SORTORDER, PARENTID, PARENTDIR, USERCREATEDID, TIMECREATED) " +
                        "VALUES (@I, @N, 30, @SO, '', '', @U, @T)",
                        "@I", id, "@N", "Mẫu " + i.ToString("00") + " " + tag, "@SO", "AB" + i.ToString("00"), "@U", actorId, "@T", now);
                }
            });
            return fx;
        }

        private static void TouchLineNotePreviewAndSelectTests(string db, UserSession admin, TouchLineNoteFixture fx)
        {
            bool previewTypesOk = false;
            bool noScroll = true;
            string clip = "";
            using (Form fPick = ScreenFactory.Create("cam-ung-ghi-chu", admin))
            using (Form fInput = ScreenFactory.Create("cam-ung-nhap-ghi-chu", admin))
            using (Form fCat = ScreenFactory.Create("cam-ung-danh-muc-ghi-chu", admin))
            {
                previewTypesOk = fPick is TouchLineNoteDialog
                    && fInput is TouchTextPromptDialog
                    && fCat is TouchLineNoteCatalogForm;
                foreach (Form f in new[] { fPick, fInput, fCat })
                {
                    if (f == null) continue;
                    ShowFormOffscreen(f, f.Size);
                    try
                    {
                        if (HasWindowsScrollBar(f))
                            noScroll = false;
                        string c = FindClippedControls(f);
                        if (!string.IsNullOrEmpty(c))
                            clip += f.GetType().Name + ":" + c + "; ";
                    }
                    finally { f.Close(); }
                }
            }
            Check("POS Ghi chú (Nghiệm thu 1): ScreenFactory 3 id (cam-ung-ghi-chu, cam-ung-nhap-ghi-chu, cam-ung-danh-muc-ghi-chu), không cắt chữ, không scrollbar",
                previewTypesOk && noScroll && string.IsNullOrEmpty(clip),
                "types=" + previewTypesOk + ", noScroll=" + noScroll + ", clip=" + OneLine(clip));

            List<LineNoteNode> loaded = new LineNoteService(db).LoadAll();
            bool maxStateOk = false;
            bool headerOk = false;
            bool flatOrderOk = false;
            bool pagerOk = false;
            bool tapCloseOk = false;
            using (var dlg = new TouchLineNoteDialog(db, admin, "Trà đào", "Cũ", loaded))
            {
                maxStateOk = dlg.WindowState == FormWindowState.Maximized
                    && dlg.PresetGridForTest.Columns == 4 && dlg.PresetGridForTest.Rows == 5;
                headerOk = dlg.TitleLabelForTest.Text == "CHỌN GHI CHÚ PHA CHẾ"
                    && dlg.TitleLabelForTest.BackColor == TouchPalette.DarkRedBannerBack;
                ShowFormOffscreen(dlg, new Size(1366, 768));
                try
                {
                    int rootIdx = dlg.FindPresetIndexForTest(fx.RootNoteId);
                    int childIdx = dlg.FindPresetIndexForTest(fx.ChildNoteId);
                    int hiddenIdx = dlg.FindPresetIndexForTest(fx.InactiveNoteId);
                    flatOrderOk = rootIdx >= 0 && childIdx > rootIdx && hiddenIdx < 0;

                    bool hasPager = dlg.PresetGridForTest.HasPager && dlg.PresetGridForTest.PageCount >= 2;
                    dlg.PresetGridForTest.TapNextPageForTest();
                    pagerOk = hasPager && dlg.PresetGridForTest.PageIndex == 1;

                    dlg.PresetGridForTest.TapItemByIndexForTest(childIdx);
                    Application.DoEvents();
                    tapCloseOk = dlg.DialogResult == DialogResult.OK
                        && dlg.Result == "Ít đường TLN " + fx.Tag
                        && (dlg.IsDisposed || !dlg.Visible);
                }
                finally { if (!dlg.IsDisposed) dlg.Close(); }
            }

            // Kiểm qua TouchOrderForm: chọn dòng -> Khác -> Sửa ghi chú -> lưu DB
            var svc = new TableService(admin);
            ServiceOpResult openRes = svc.OpenTable(fx.TableId, false);
            fx.BillId = openRes.Bill.Id;
            svc.AddItem(fx.BillId, fx.TableId, fx.ProductId, 1m);
            ServiceTableInfo tbl = svc.LoadTables().Find(t => t.Id == fx.TableId);
            bool orderNoteSaved = false;
            using (var orderForm = new TouchOrderForm(admin, svc, tbl, svc.LoadBill(fx.BillId)))
            {
                orderForm.SuppressPopup = true;
                ShowFormOffscreen(orderForm, new Size(1366, 768));
                try
                {
                    orderForm.LineGridForTest.TapItemByIndexForTest(0);
                    TouchLineEditDialog.PromptOverrideForTest = l => new TouchLineEditChoice { Action = TouchLineEditAction.ChangeNote };
                    TouchLineNoteDialog.PromptOverrideForTest = (n, init) => "Ít đường TLN " + fx.Tag;
                    orderForm.LineMoreButtonForTest.PerformClick();
                    Application.DoEvents();
                    ServiceOrderHeader fresh = svc.LoadBill(fx.BillId);
                    orderNoteSaved = fresh != null && fresh.Lines.Count == 1 && fresh.Lines[0].Note == "Ít đường TLN " + fx.Tag;
                }
                finally
                {
                    ResetTouchLineNoteHooks();
                    orderForm.Close();
                }
            }

            Check("POS Ghi chú (Nghiệm thu 1): Màn chọn toàn màn hình 4x5, nạp phẳng cả con, phân trang, chạm ô nhận ngay và lưu dòng hóa đơn",
                maxStateOk && headerOk && flatOrderOk && pagerOk && tapCloseOk && orderNoteSaved,
                "max=" + maxStateOk + ", hdr=" + headerOk + ", flat=" + flatOrderOk + ", pager=" + pagerOk + ", tap=" + tapCloseOk + ", order=" + orderNoteSaved);
        }

        private static void TouchLineNoteCancelAndOtherTests(string db, UserSession admin, TouchLineNoteFixture fx)
        {
            List<LineNoteNode> loaded = new LineNoteService(db).LoadAll();
            bool cancelBtnOk = false;
            bool escOk = false;
            using (var d1 = new TouchLineNoteDialog(db, admin, "Trà đào", "Cũ", loaded))
            {
                ShowFormOffscreen(d1, new Size(1366, 768));
                try
                {
                    d1.CancelButtonForTest.PerformClick();
                    cancelBtnOk = d1.DialogResult == DialogResult.Cancel && d1.Result == null && (d1.IsDisposed || !d1.Visible);
                }
                finally { if (!d1.IsDisposed) d1.Close(); }
            }
            using (var d2 = new TouchLineNoteDialog(db, admin, "Trà đào", "Cũ", loaded))
            {
                ShowFormOffscreen(d2, new Size(1366, 768));
                try
                {
                    d2.PressEscapeForTest();
                    escOk = d2.DialogResult == DialogResult.Cancel && d2.Result == null && (d2.IsDisposed || !d2.Visible);
                }
                finally { if (!d2.IsDisposed) d2.Close(); }
            }

            bool inputEmptyAndMaxOk = false;
            bool inputTypeOk = false;
            bool inputClearOk = false;
            using (var inp1 = TouchLineNoteDialog.CreateOtherNoteDialog("Trà đào"))
            {
                ShowFormOffscreen(inp1, inp1.Size);
                try
                {
                    inputEmptyAndMaxOk = inp1.TitleLabelForTest.Text == "NHẬP GHI CHÚ"
                        && inp1.InputBoxForTest.Text == ""
                        && inp1.InputBoxForTest.MaxLength == 255;
                    inp1.KeyboardForTest.FindKeyForTest("i").PerformClick();
                    inp1.KeyboardForTest.FindKeyForTest("t").PerformClick();
                    inp1.OkButtonForTest.PerformClick();
                    inputTypeOk = inp1.DialogResult == DialogResult.OK && inp1.Result == "it";
                }
                finally { if (!inp1.IsDisposed) inp1.Close(); }
            }
            using (var inp2 = TouchLineNoteDialog.CreateOtherNoteDialog("Trà đào"))
            {
                ShowFormOffscreen(inp2, inp2.Size);
                try
                {
                    inp2.OkButtonForTest.PerformClick();
                    inputClearOk = inp2.DialogResult == DialogResult.OK && inp2.Result == "";
                }
                finally { if (!inp2.IsDisposed) inp2.Close(); }
            }

            bool otherCancelStays = false;
            bool otherTextCloses = false;
            bool otherEmptyClears = false;
            using (var dlg = new TouchLineNoteDialog(db, admin, "Trà đào", "Cũ", loaded))
            {
                dlg.SuppressPopup = true;
                ShowFormOffscreen(dlg, new Size(1366, 768));
                try
                {
                    TouchTextPromptDialog.PromptOverrideForTest = (t, p) => null;
                    dlg.OtherButtonForTest.PerformClick();
                    otherCancelStays = !dlg.IsDisposed && dlg.Visible && dlg.Result == null;

                    TouchTextPromptDialog.PromptOverrideForTest = (t, p) => "Ghi chu moi";
                    dlg.OtherButtonForTest.PerformClick();
                    otherTextCloses = dlg.DialogResult == DialogResult.OK && dlg.Result == "Ghi chu moi" && (dlg.IsDisposed || !dlg.Visible);
                }
                finally
                {
                    TouchTextPromptDialog.PromptOverrideForTest = null;
                    if (!dlg.IsDisposed) dlg.Close();
                }
            }
            using (var dlg2 = new TouchLineNoteDialog(db, admin, "Trà đào", "Cũ", loaded))
            {
                dlg2.SuppressPopup = true;
                ShowFormOffscreen(dlg2, new Size(1366, 768));
                try
                {
                    TouchTextPromptDialog.PromptOverrideForTest = (t, p) => "";
                    dlg2.OtherButtonForTest.PerformClick();
                    otherEmptyClears = dlg2.DialogResult == DialogResult.OK && dlg2.Result == "";
                }
                finally
                {
                    TouchTextPromptDialog.PromptOverrideForTest = null;
                    if (!dlg2.IsDisposed) dlg2.Close();
                }
            }

            var svc = new TableService(admin);
            ServiceTableInfo tbl = svc.LoadTables().Find(t => t.Id == fx.TableId);
            bool orderKeepOld = false;
            bool orderCleared = false;
            using (var orderForm = new TouchOrderForm(admin, svc, tbl, svc.LoadBill(fx.BillId)))
            {
                orderForm.SuppressPopup = true;
                ShowFormOffscreen(orderForm, new Size(1366, 768));
                try
                {
                    orderForm.LineGridForTest.TapItemByIndexForTest(0);
                    TouchLineEditDialog.PromptOverrideForTest = l => new TouchLineEditChoice { Action = TouchLineEditAction.ChangeNote };
                    TouchLineNoteDialog.PromptOverrideForTest = (n, init) => null;
                    orderForm.LineMoreButtonForTest.PerformClick();
                    orderKeepOld = svc.LoadBill(fx.BillId).Lines[0].Note == "Ít đường TLN " + fx.Tag;

                    TouchLineNoteDialog.PromptOverrideForTest = (n, init) => "";
                    orderForm.LineMoreButtonForTest.PerformClick();
                    orderCleared = svc.LoadBill(fx.BillId).Lines[0].Note == "";
                }
                finally
                {
                    ResetTouchLineNoteHooks();
                    orderForm.Close();
                }
            }

            Check("POS Ghi chú (Nghiệm thu 2): Hủy/Esc giữ ghi chú cũ; GHI CHÚ KHÁC để trống, tối đa 255, nhập/xóa/hủy đúng",
                cancelBtnOk && escOk && inputEmptyAndMaxOk && inputTypeOk && inputClearOk
                && otherCancelStays && otherTextCloses && otherEmptyClears && orderKeepOld && orderCleared,
                "cancel=" + cancelBtnOk + ", esc=" + escOk + ", inp=" + inputEmptyAndMaxOk + "/" + inputTypeOk + "/" + inputClearOk
                + ", other=" + otherCancelStays + "/" + otherTextCloses + "/" + otherEmptyClears + ", ord=" + orderKeepOld + "/" + orderCleared);
        }

        private static void TouchLineNoteNumpadIntegrationTests(string db, TouchLineNoteFixture fx)
        {
            bool pickedOk = false;
            bool cancelKept = false;
            bool clearedOk = false;
            using (var num = new TouchNumpadDialog(new TouchNumpadRequest
            {
                Title = "NHẬP SỐ LƯỢNG",
                Subtitle = "Trà đào",
                InitialValue = 2m,
                MinValue = 0.01m,
                MaxValue = 99999m,
                AllowDecimal = true,
                DecimalPlaces = 2,
                ShowNote = true,
                InitialNote = "Ban đầu",
                DatabasePath = db
            }))
            {
                ShowFormOffscreen(num, num.Size);
                try
                {
                    int askCalls = 0;
                    TouchLineNoteDialog.PromptOverrideForTest = (n, init) => { askCalls++; return "Ít đá chọn mẫu"; };
                    num.PickNoteButtonForTest.PerformClick();
                    pickedOk = askCalls == 1 && num.NoteBoxForTest.Text == "Ít đá chọn mẫu";

                    TouchLineNoteDialog.PromptOverrideForTest = (n, init) => null;
                    num.PickNoteButtonForTest.PerformClick();
                    cancelKept = num.NoteBoxForTest.Text == "Ít đá chọn mẫu";

                    TouchLineNoteDialog.PromptOverrideForTest = (n, init) => "";
                    num.PickNoteButtonForTest.PerformClick();
                    num.OkButtonForTest.PerformClick();
                    clearedOk = num.DialogResult == DialogResult.OK && num.Note == "";
                }
                finally
                {
                    TouchLineNoteDialog.PromptOverrideForTest = null;
                    if (!num.IsDisposed) num.Close();
                }
            }
            Check("POS Ghi chú (Nghiệm thu 3): Ô ghi chú khi nhập số lượng mở cùng TouchLineNoteDialog và nhận/giữ/xóa đúng",
                pickedOk && cancelKept && clearedOk,
                "pick=" + pickedOk + ", cancel=" + cancelKept + ", clear=" + clearedOk);
        }

        private static void CleanupTouchLineNoteFixture(string db, TouchLineNoteFixture fx)
        {
            if (fx == null) return;
            try
            {
                if (!string.IsNullOrEmpty(fx.BillId))
                {
                    BookingExec(db, "DELETE FROM TLUUVET WHERE SODONHANG = @I", "@I", fx.BillId);
                    BookingExec(db, "DELETE FROM TDONHANGCHITIET WHERE TDONHANGID = @I", "@I", fx.BillId);
                    BookingExec(db, "DELETE FROM TDONHANG WHERE ID = @I", "@I", fx.BillId);
                }
                if (!string.IsNullOrEmpty(fx.StockOrderId))
                {
                    BookingExec(db, "DELETE FROM TDONHANGCHITIET WHERE TDONHANGID = @I", "@I", fx.StockOrderId);
                    BookingExec(db, "DELETE FROM TDONHANG WHERE ID = @I", "@I", fx.StockOrderId);
                }
                BookingExec(db, "DELETE FROM TLUUVET WHERE USERCREATEDID = @U", "@U", fx.ActorId);
                BookingExec(db, "DELETE FROM DGHICHUPHACHE WHERE USERCREATEDID = @U", "@U", fx.ActorId);
                if (!string.IsNullOrEmpty(fx.ProductId))
                    BookingExec(db, "DELETE FROM DMATHANG WHERE ID = @I", "@I", fx.ProductId);
                if (!string.IsNullOrEmpty(fx.GroupId))
                    BookingExec(db, "DELETE FROM DNHOMMATHANG WHERE ID = @I", "@I", fx.GroupId);
                if (!string.IsNullOrEmpty(fx.TableId))
                    BookingExec(db, "DELETE FROM DBAN WHERE ID = @I", "@I", fx.TableId);
                if (!string.IsNullOrEmpty(fx.AreaId))
                    BookingExec(db, "DELETE FROM DKHUVUC WHERE ID = @I", "@I", fx.AreaId);
                if (!string.IsNullOrEmpty(fx.WarehouseId))
                    BookingExec(db, "DELETE FROM DKHOHANG WHERE ID = @I", "@I", fx.WarehouseId);
            }
            catch { }
        }
    }
}
