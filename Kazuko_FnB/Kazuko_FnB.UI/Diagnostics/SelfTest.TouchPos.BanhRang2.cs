using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using FirebirdSql.Data.FirebirdClient;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Infrastructure;
using Kazuko_FnB.Services;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Touch;

namespace Kazuko_FnB.UI.Diagnostics
{
    /// <summary>
    /// Selftest chức năng "banh-rang-2" theo docs/specs/pos-cam-ung/banh-rang-2.md (§1–§4).
    /// Tự tạo dữ liệu mẫu trên bản sao DB, cô lập thư mục cấu hình touch-grids.xml và dọn sạch sau khi chạy.
    /// Phần kiểm cập nhật, lưu, đổi tab, hủy/chặn ẩn hết cột và quyền xem giá nằm ở SelfTest.TouchPos.BanhRang2.Ui.cs.
    /// </summary>
    public static partial class SelfTest
    {
        private sealed class TouchBanhRang2Fixture
        {
            public string Tag;
            public DateTime Day1;
            public string UserId;
            public string StoreId;
            public string WarehouseId;
            public string UnitId;
            public string AreaId;
            public string Table1Id;
            public string Table2Id;
            public string GroupId;
            public string ProdDefaultId;
            public string ProdColorId;
            public string ProdLockedId;
            public int ProdColorArgb;
            public string CustomerId;
            public string StockOrderId;
            public string OpenBillId;
            public string PaidBill1Id;
            public string PaidBill2Id;
            public string VoucherId;
        }

        private static void TouchPosBanhRang2Tests(string db)
        {
            var cfgRepo = new ConfigRepository(db);
            bool oldUsd = SystemConfig.GiaBanLeUsd;
            bool oldAreaPerm = SystemConfig.GetBool("PhanQuyenTruyCapTheoKhuVuc");

            string tag = DbHelper.NewId().Substring(0, 6);
            string prevGridDir = TouchGridSettingsStore.DirectoryOverride;
            string tempGridDir = Path.Combine(Path.GetTempPath(), "kazuko-st-br2-" + tag);
            TouchBanhRang2Fixture fx = SeedTouchBanhRang2Fixture(db, tag);

            UserSession admin = MakeStatsSession(
                db, fx.UserId, "br2_admin", "Quản trị BR2", true, new FunctionPermissions(true));

            var noPricePerms = new FunctionPermissions(false);
            noPricePerms.Add(ServiceOrderConstants.FuncThongKe, "Thống kê", RoleModes.View);
            UserSession noPriceUser = MakeStatsSession(
                db, fx.UserId, "br2_noprice", "Không xem giá BR2", false, noPricePerms);

            try
            {
                cfgRepo.Save(new[]
                {
                    new ConfigChange { Name = "GiaBanLeUsd", DataType = 3, IntValue = 0 },
                    new ConfigChange { Name = "PhanQuyenTruyCapTheoKhuVuc", DataType = 3, IntValue = 0 }
                }, "selftest");
                SystemConfig.Reload(db);
                TouchGridSettingsStore.DirectoryOverride = tempGridDir;

                BanhRang2DefaultAndCompatTests(db, admin, fx);
                BanhRang2UpdatePersistAndTabsTests(db, admin, fx);
                BanhRang2CancelAndEmptyBlockTests(db, admin, fx);
                BanhRang2IsolationAndNoPricePermTests(db, admin, noPriceUser, fx);
            }
            finally
            {
                TouchColumnChooserForm.PromptOverrideForTest = null;
                TouchGridSettingsStore.DirectoryOverride = prevGridDir;
                try { if (Directory.Exists(tempGridDir)) Directory.Delete(tempGridDir, true); } catch { }
                CleanupTouchBanhRang2Fixture(db, fx);
                cfgRepo.Save(new[]
                {
                    new ConfigChange { Name = "GiaBanLeUsd", DataType = 3, IntValue = oldUsd ? 30 : 0 },
                    new ConfigChange { Name = "PhanQuyenTruyCapTheoKhuVuc", DataType = 3, IntValue = oldAreaPerm ? 30 : 0 }
                }, "selftest");
                SystemConfig.Reload(db);
            }
        }

        private static TouchBanhRang2Fixture SeedTouchBanhRang2Fixture(string db, string tag)
        {
            DateTime now = new TouchStatsRepository(db).GetServerTimestamp();
            var fx = new TouchBanhRang2Fixture
            {
                Tag = tag,
                Day1 = now.Date,
                UserId = "selftest-br2-" + tag,
                ProdColorArgb = Color.FromArgb(42, 130, 92).ToArgb()
            };

            DbHelper.InTransaction(db, (conn, tx) =>
            {
                fx.StoreId = DbHelper.Str(DbHelper.Scalar(conn, tx, "SELECT FIRST 1 ID FROM DCUAHANG WHERE STATUS = 30 ORDER BY NAME"));
                fx.UnitId = DbHelper.Str(DbHelper.Scalar(conn, tx, "SELECT FIRST 1 ID FROM DDONVITINH WHERE STATUS = 30 ORDER BY NAME"));

                fx.WarehouseId = DbHelper.NewId();
                DbHelper.Exec(conn, tx,
                    "INSERT INTO DKHOHANG (ID, NAME, STATUS, DCUAHANGID, USERCREATEDID, TIMECREATED) VALUES (@I, @N, 30, @S, @U, @T)",
                    "@I", fx.WarehouseId, "@N", "KHO BR2 " + tag, "@S", fx.StoreId, "@U", fx.UserId, "@T", now);

                fx.AreaId = DbHelper.NewId();
                DbHelper.Exec(conn, tx,
                    "INSERT INTO DKHUVUC (ID, NAME, DKHOHANGID, DGIAMATHANGID, CACHTINHGIO, TABHIENTHI, STATUS, PARENTID, PARENTDIR, SORTORDER, USERCREATEDID, TIMECREATED) " +
                    "VALUES (@I, @N, @W, '1', 1, 0, 30, '', '', 'ZZBR2', @U, @T)",
                    "@I", fx.AreaId, "@N", "KV BR2 " + tag, "@W", fx.WarehouseId, "@U", fx.UserId, "@T", now);

                fx.Table1Id = InsertTestTable(conn, tx, "BR2-B1-" + tag, fx.AreaId, 0, now);
                fx.Table2Id = InsertTestTable(conn, tx, "BR2-B2-" + tag, fx.AreaId, 0, now);

                fx.GroupId = DbHelper.NewId();
                DbHelper.Exec(conn, tx,
                    "INSERT INTO DNHOMMATHANG (ID, NAME, CODE, DLOAIDOID, PARENTID, PARENTDIR, SORTORDER, STATUS, USERCREATEDID, TIMECREATED) " +
                    "VALUES (@I, @N, '', '1', '', '', 'ZZBR2', 30, @U, @T)",
                    "@I", fx.GroupId, "@N", "Nhóm BR2 " + tag, "@U", fx.UserId, "@T", now);

                fx.ProdDefaultId = InsertTouchProduct(conn, tx, "BR2 Trà Đào " + tag, fx.GroupId, fx.UnitId, "0", 35000m, 35000m, 0, 0, null, now);
                fx.ProdColorId = InsertTouchProduct(conn, tx, "BR2 Matcha " + tag, fx.GroupId, fx.UnitId, "0", 45000m, 45000m, 0, 0, fx.ProdColorArgb, now);
                fx.ProdLockedId = InsertTouchProduct(conn, tx, "BR2 Tạm Khóa " + tag, fx.GroupId, fx.UnitId, "0", 25000m, 25000m, 30, 0, null, now);

                fx.CustomerId = DbHelper.NewId();
                DbHelper.Exec(conn, tx,
                    "INSERT INTO DKHACHHANG (ID, MAKHACH, NAME, DIACHI, DIENTHOAI, DIEMTICHLUYBANDAU, GIABAN, STATUS, USERCREATEDID, TIMECREATED) " +
                    "VALUES (@I, @M, @N, '123 BR2', '0909000111', 0, 0, 30, @U, @T)",
                    "@I", fx.CustomerId, "@M", "KHBR2-" + tag, "@N", "Khách BR2 " + tag, "@U", fx.UserId, "@T", now);

                fx.StockOrderId = DbHelper.NewId();
                DbHelper.Exec(conn, tx,
                    "INSERT INTO TDONHANG (ID, NAME, LOAI, STATUS, DATHANHTOAN, NGAY, DKHONHAPID, DCUAHANGID, USERCREATEDID, TIMECREATED) " +
                    "VALUES (@I, @N, 97, 30, 0, @D, @W, @S, @U, @T)",
                    "@I", fx.StockOrderId, "@N", "TONDAU-BR2-" + tag, "@D", fx.Day1, "@W", fx.WarehouseId, "@S", fx.StoreId, "@U", fx.UserId, "@T", now);
                InsertOpeningStockLine(conn, tx, fx.StockOrderId, fx.ProdDefaultId, fx.UnitId, fx.WarehouseId, 100m, now);
                InsertOpeningStockLine(conn, tx, fx.StockOrderId, fx.ProdColorId, fx.UnitId, fx.WarehouseId, 100m, now);

                // Hóa đơn đang mở (chưa thanh toán) gắn vào DBAN.TDONHANGID cho TouchOpenBillsDialog
                fx.OpenBillId = DbHelper.NewId();
                DbHelper.Exec(conn, tx,
                    "INSERT INTO TDONHANG (ID, NAME, SOHD, LOAI, STATUS, DATHANHTOAN, NGAY, BATDAU, DBANID, DCUAHANGID, TIENHANG, TONGCONG, USERCREATEDID, TIMECREATED) " +
                    "VALUES (@I, @N, 1, 0, 30, 0, @D, @B, @TB, @S, 70000, 70000, @U, @B)",
                    "@I", fx.OpenBillId, "@N", "BR2-OPEN-" + tag, "@D", fx.Day1, "@B", now, "@TB", fx.Table1Id, "@S", fx.StoreId, "@U", fx.UserId);
                InsertBanhRang2Line(conn, tx, fx.OpenBillId, fx.ProdDefaultId, "BR2 Trà Đào " + tag, fx.UnitId, fx.WarehouseId, 2m, 35000m, 0m, 70000m, "Ít đá", 0, now);
                DbHelper.Exec(conn, tx, "UPDATE DBAN SET TDONHANGID = @B WHERE ID = @T", "@B", fx.OpenBillId, "@T", fx.Table1Id);

                // 2 hóa đơn đã thanh toán trong ngày cho TouchStatsForm (hóa đơn 1 có dòng thường + dòng tặng khuyến mại)
                fx.PaidBill1Id = InsertBanhRang2PaidBill(conn, tx, fx, "BR2-HD01-" + tag, fx.Day1.AddHours(9), fx.Table1Id, 63000m, now);
                InsertBanhRang2Line(conn, tx, fx.PaidBill1Id, fx.ProdDefaultId, "BR2 Trà Đào " + tag, fx.UnitId, fx.WarehouseId, 2m, 35000m, 10m, 63000m, "Ít đá", 0, now);
                InsertBanhRang2Line(conn, tx, fx.PaidBill1Id, fx.ProdColorId, "BR2 Tặng KM " + tag, fx.UnitId, fx.WarehouseId, 1m, 0m, 0m, 0m, "Tặng kèm", 30, now.AddSeconds(1));

                fx.PaidBill2Id = InsertBanhRang2PaidBill(conn, tx, fx, "BR2-HD02-" + tag, fx.Day1.AddHours(10), fx.Table2Id, 45000m, now);
                InsertBanhRang2Line(conn, tx, fx.PaidBill2Id, fx.ProdColorId, "BR2 Matcha " + tag, fx.UnitId, fx.WarehouseId, 1m, 45000m, 0m, 45000m, "", 0, now);

                fx.VoucherId = DbHelper.NewId();
                DbHelper.Exec(conn, tx,
                    "INSERT INTO TTHUCHI (ID, NAME, NGAY, LOAI, TENDOITUONG, DIENGIAI, THU, CHI, STATUS, USERCREATEDID, TIMECREATED) " +
                    "VALUES (@I, @N, @D, 0, 'Khách BR2', 'Thu đầu ca BR2', 50000, 0, 30, @U, @T)",
                    "@I", fx.VoucherId, "@N", "BR2-PT01-" + tag, "@D", fx.Day1.AddHours(8), "@U", fx.UserId, "@T", now);
            });
            return fx;
        }

        private static string InsertBanhRang2PaidBill(
            FbConnection conn, FbTransaction tx, TouchBanhRang2Fixture fx,
            string name, DateTime ngay, string tableId, decimal tongCong, DateTime now)
        {
            string id = DbHelper.NewId();
            DbHelper.Exec(conn, tx,
                "INSERT INTO TDONHANG (" +
                "ID, NAME, LOAI, STATUS, DATHANHTOAN, NGAY, BATDAU, KETTHUC, GIOTHANHTOAN, " +
                "DBANID, DKHACHHANGID, DCUAHANGID, SOKHACH, USERTHANHTOANID, " +
                "TIENHANG, TONGCONG, TIENMAT, CHUYENKHOAN, THE, VOUCHER, THETRATRUOC, TRUTICHLUY, CONGNO, TIENTHANHTOAN, " +
                "USERCREATEDID, TIMECREATED) " +
                "VALUES (" +
                "@I, @N, 0, 30, 30, @NG, @BD, @KT, @KT, " +
                "@TB, @KH, @CH, 2, @U, " +
                "@TC, @TC, @TC, 0, 0, 0, 0, 0, 0, @TC, " +
                "@U, @NOW)",
                "@I", id, "@N", name, "@NG", ngay, "@BD", ngay.AddMinutes(-20), "@KT", ngay,
                "@TB", tableId, "@KH", fx.CustomerId, "@CH", fx.StoreId, "@U", fx.UserId, "@TC", tongCong, "@NOW", now);
            return id;
        }

        private static void InsertBanhRang2Line(
            FbConnection conn, FbTransaction tx, string billId, string prodId, string itemName,
            string unitId, string warehouseId, decimal qty, decimal price, decimal discRate, decimal amt,
            string note, int khuyenMai, DateTime now)
        {
            DbHelper.Exec(conn, tx,
                "INSERT INTO TDONHANGCHITIET (" +
                "ID, TDONHANGID, DMATHANGID, TENHANG, DDONVITINHID, DKHOHANGID, " +
                "SLXUAT, SLXUATCHUAQUYDOI, SLNHAP, SLNHAPCHUAQUYDOI, DONGIA, TILEGIAMGIA, THANHTIEN, " +
                "NOTE, COMBOPARENTID, XUATVATTU, KHUYENMAI, STATUS, USERCREATEDID, TIMECREATED) " +
                "VALUES (@I, @B, @P, @N, @U, @W, @Q, @Q, 0, 0, @DG, @GG, @TT, @NT, '', 0, @KM, 30, 'selftest', @T)",
                "@I", DbHelper.NewId(), "@B", billId, "@P", prodId, "@N", itemName,
                "@U", unitId, "@W", warehouseId, "@Q", qty, "@DG", price, "@GG", discRate, "@TT", amt,
                "@NT", note ?? "", "@KM", khuyenMai, "@T", now);
        }

        private static void BanhRang2DefaultAndCompatTests(string db, UserSession admin, TouchBanhRang2Fixture fx)
        {
            // Kiểm mặc định 4 lưới theo §1 và HasCustomColumns
            TouchGridConfig dOpen = TouchGridDefaults.CreateOpenBillsDefault();
            TouchGridConfig dBills = TouchGridDefaults.CreateStatsBillsDefault();
            TouchGridConfig dLines = TouchGridDefaults.CreateStatsLinesDefault();
            TouchGridConfig dSearch = TouchGridDefaults.CreateSearchItemDefault();

            bool defaultsOk = dOpen.GridKey == "touch.openBills" && dOpen.RowCount == 5 && dOpen.ColumnCount == 2
                && dOpen.Columns.Count == 2 && dOpen.Columns[0].Caption == "Bàn" && dOpen.Columns[0].Align == TouchGridColumnAlign.Left
                && dOpen.Columns[1].Caption == "Tổng tiền" && dOpen.Columns[1].Align == TouchGridColumnAlign.Right
                && !TouchGridDefaults.HasCustomColumns(dOpen)
                && dBills.GridKey == "touch.statsBills" && dBills.RowCount == 8 && dBills.ColumnCount == 2
                && dBills.Columns.Count == 3 && dBills.Columns[0].Caption == "Số hóa đơn" && dBills.Columns[1].Caption == "Bàn"
                && dBills.Columns[2].Caption == "Tổng cộng" && dBills.Columns[2].Align == TouchGridColumnAlign.Right
                && !TouchGridDefaults.HasCustomColumns(dBills)
                && dLines.GridKey == "touch.statsLines" && dLines.RowCount == 8 && dLines.ColumnCount == 1
                && dLines.Columns.Count == 6 && dLines.Columns[0].Caption == "Đơn giá" && dLines.Columns[1].Caption == "Số lượng"
                && dLines.Columns[2].Caption == "Tên hàng" && dLines.Columns[3].Caption == "Ghi chú"
                && dLines.Columns[4].Caption == "Giảm giá %" && dLines.Columns[5].Caption == "Thành tiền"
                && !TouchGridDefaults.HasCustomColumns(dLines)
                && dSearch.GridKey == "touch.searchItem" && dSearch.RowCount == 5 && dSearch.ColumnCount == 4
                && dSearch.Columns.Count == 2 && dSearch.Columns[0].Caption == "Mặt hàng"
                && dSearch.Columns[1].Caption == "Giá bán" && dSearch.Columns[1].Align == TouchGridColumnAlign.Right
                && !TouchGridDefaults.HasCustomColumns(dSearch);

            // Lưu sẵn thiết lập cũ của lưới khác để kiểm tương thích file lưu
            TouchGridConfig legacyItem = TouchGridDefaults.CreateItemDefault();
            legacyItem.RowCount = 6;
            legacyItem.ColumnCount = 3;
            TouchGridSettingsStore.Save(legacyItem);

            // Mở 4 lưới khi chưa có thiết lập riêng -> hiện đúng như trước, nút bánh răng hiện đúng chỗ
            var svc = new TableService(admin);
            bool openDefOk = false;
            using (var openDlg = new TouchOpenBillsDialog(svc))
            {
                openDlg.SuppressPopup = true;
                ShowFormOffscreen(openDlg, new Size(1366, 768));
                try
                {
                    int idx = openDlg.FindBillIndexByTableIdForTest(fx.Table1Id);
                    TouchGridTile tile = openDlg.BillGridForTest.GetItemAt(idx);
                    openDefOk = openDlg.BillGridForTest.Columns == TouchOpenBillsDialog.DefaultColumns
                        && openDlg.BillGridForTest.Rows == TouchOpenBillsDialog.DefaultRows
                        && openDlg.BillGridForTest.GridConfig == null
                        && openDlg.BillGridForTest.ShowSettingsButton
                        && !openDlg.BillGridForTest.GearRectForTest.IsEmpty
                        && idx >= 0 && tile != null && tile.RightTopText == "70.000"
                        && openDlg.BillGridForTest.GetRenderedBackColorForTest(idx) == TouchPalette.OpenBillTileBack;
                }
                finally { openDlg.Close(); }
            }

            bool statsDefOk = false;
            using (var statsForm = new TouchStatsForm(admin))
            {
                statsForm.SuppressPopup = true;
                ShowFormOffscreen(statsForm, new Size(1366, 768));
                try
                {
                    int bIdx = statsForm.FindBillIndexByIdForTest(fx.PaidBill1Id);
                    statsForm.ListGridForTest.TapItemByIndexForTest(bIdx);
                    Application.DoEvents();
                    TouchGridTile bTile = statsForm.ListGridForTest.GetItemAt(bIdx);
                    TouchGridTile l0 = statsForm.DetailLineGridForTest.GetItemAt(0);
                    TouchGridTile l1 = statsForm.DetailLineGridForTest.GetItemAt(1);

                    bool billsOk = statsForm.ListGridForTest.Columns == TouchStatsForm.BillGridColumns
                        && statsForm.ListGridForTest.Rows == TouchStatsForm.BillGridRows
                        && statsForm.ListGridForTest.GridConfig == null
                        && statsForm.ListGridForTest.ShowSettingsButton
                        && !statsForm.ListGridForTest.GearRectForTest.IsEmpty
                        && bTile != null && bTile.RightTopText == "63.000"
                        && statsForm.ListGridForTest.GetRenderedBackColorForTest(bIdx) == TouchPalette.StatsBillSelectedBack;

                    // Dòng hóa đơn mặc định giữ số lượng ở cột trái (LeftColText) và màu dòng khuyến mại
                    bool linesOk = statsForm.DetailLineGridForTest.Columns == 1
                        && statsForm.DetailLineGridForTest.Rows == TouchStatsForm.DetailLineRows
                        && statsForm.DetailLineGridForTest.GridConfig == null
                        && statsForm.DetailLineGridForTest.ShowSettingsButton
                        && !statsForm.DetailLineGridForTest.GearRectForTest.IsEmpty
                        && l0 != null && l0.LeftColText == "2" && l0.RightTopText == "63.000" && l0.RightBottomText == "-10%"
                        && l1 != null && l1.ForeColor == TouchPalette.PromoFore && l1.HasStatusForeColor;

                    // Tab Thu chi & Mặt hàng: ẩn nút bánh răng
                    statsForm.CashFlowTabButtonForTest.PerformClick();
                    Application.DoEvents();
                    bool cfHidden = !statsForm.ListGridForTest.ShowSettingsButton
                        && statsForm.ListGridForTest.GearRectForTest.IsEmpty
                        && statsForm.ListGridForTest.Columns == 1 && statsForm.ListGridForTest.Rows == TouchStatsForm.TableGridRows;

                    statsForm.ItemsTabButtonForTest.PerformClick();
                    Application.DoEvents();
                    bool itemsHidden = !statsForm.ListGridForTest.ShowSettingsButton
                        && statsForm.ListGridForTest.GearRectForTest.IsEmpty
                        && statsForm.ListGridForTest.Columns == 1 && statsForm.ListGridForTest.Rows == TouchStatsForm.TableGridRows;

                    statsDefOk = billsOk && linesOk && cfHidden && itemsHidden;
                }
                finally { statsForm.Close(); }
            }

            bool searchDefOk = false;
            List<ServiceMenuItem> allItems = svc.LoadMenuItems();
            using (var searchDlg = new TouchSearchItemDialog(allItems, "1", true))
            {
                searchDlg.SuppressPopup = true;
                ShowFormOffscreen(searchDlg, new Size(1366, 768));
                try
                {
                    int iDef = searchDlg.FindResultIndexForTest(fx.ProdDefaultId);
                    int iCol = searchDlg.FindResultIndexForTest(fx.ProdColorId);
                    int iLock = searchDlg.FindResultIndexForTest(fx.ProdLockedId);
                    searchDefOk = searchDlg.ResultGridForTest.Columns == TouchSearchItemDialog.ResultColumns
                        && searchDlg.ResultGridForTest.Rows == TouchSearchItemDialog.ResultRows
                        && searchDlg.ResultGridForTest.GridConfig == null
                        && searchDlg.ResultGridForTest.ShowSettingsButton
                        && !searchDlg.ResultGridForTest.GearRectForTest.IsEmpty
                        && iDef >= 0 && searchDlg.ResultGridForTest.GetRenderedBackColorForTest(iDef) == TouchPalette.DefaultItemBack
                        && iCol >= 0 && searchDlg.ResultGridForTest.GetRenderedBackColorForTest(iCol) == Color.FromArgb(fx.ProdColorArgb)
                        && iLock >= 0 && searchDlg.ResultGridForTest.GetRenderedBackColorForTest(iLock) == TouchPalette.TempLockedItemBack;
                }
                finally { searchDlg.Close(); }
            }

            Check("Bánh răng 2 (Nghiệm thu 1): Chưa đổi gì 4 lưới hiện như trước (5x2, 8x2, 8x1 giữ SL trái, 5x4), tab Thu chi/Mặt hàng ẩn bánh răng",
                defaultsOk && openDefOk && statsDefOk && searchDefOk,
                "def=" + defaultsOk + ", open=" + openDefOk + ", stats=" + statsDefOk + ", search=" + searchDefOk);
        }

        private static void CleanupTouchBanhRang2Fixture(string db, TouchBanhRang2Fixture fx)
        {
            if (fx == null)
                return;
            try
            {
                if (!string.IsNullOrEmpty(fx.Table1Id))
                    BookingExec(db, "UPDATE DBAN SET TDONHANGID = NULL WHERE ID = @I", "@I", fx.Table1Id);
                if (!string.IsNullOrEmpty(fx.VoucherId))
                    BookingExec(db, "DELETE FROM TTHUCHI WHERE ID = @I", "@I", fx.VoucherId);
                foreach (string bid in new[] { fx.OpenBillId, fx.PaidBill1Id, fx.PaidBill2Id, fx.StockOrderId })
                {
                    if (string.IsNullOrEmpty(bid)) continue;
                    BookingExec(db, "DELETE FROM TLUUVET WHERE SODONHANG = @I", "@I", bid);
                    BookingExec(db, "DELETE FROM TDONHANGCHITIET WHERE TDONHANGID = @I", "@I", bid);
                    BookingExec(db, "DELETE FROM TDONHANG WHERE ID = @I", "@I", bid);
                }
                if (!string.IsNullOrEmpty(fx.CustomerId))
                    BookingExec(db, "DELETE FROM DKHACHHANG WHERE ID = @I", "@I", fx.CustomerId);
                foreach (string pid in new[] { fx.ProdDefaultId, fx.ProdColorId, fx.ProdLockedId })
                    if (!string.IsNullOrEmpty(pid)) BookingExec(db, "DELETE FROM DMATHANG WHERE ID = @I", "@I", pid);
                if (!string.IsNullOrEmpty(fx.GroupId))
                    BookingExec(db, "DELETE FROM DNHOMMATHANG WHERE ID = @I", "@I", fx.GroupId);
                foreach (string tid in new[] { fx.Table1Id, fx.Table2Id })
                    if (!string.IsNullOrEmpty(tid)) BookingExec(db, "DELETE FROM DBAN WHERE ID = @I", "@I", tid);
                if (!string.IsNullOrEmpty(fx.AreaId))
                    BookingExec(db, "DELETE FROM DKHUVUC WHERE ID = @I", "@I", fx.AreaId);
                if (!string.IsNullOrEmpty(fx.WarehouseId))
                    BookingExec(db, "DELETE FROM DKHOHANG WHERE ID = @I", "@I", fx.WarehouseId);
            }
            catch { }
        }
    }
}
