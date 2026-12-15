using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Windows.Forms;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.UI.Printing;

namespace Kazuko_FnB.UI.Diagnostics
{
    /// <summary>
    /// Selftest chức năng "Tồn kho theo ngày" (docs/specs/ton-theo-ngay.md, T1–T4):
    /// kiểm hàm dùng chung GetStockBalanceIn &amp; InventoryRepository, mốc 23:59 vs 00:00 ngày sau,
    /// màn Tồn kho &amp; Tồn nhiều kho qua ô "Tồn đến ngày" thật, nhãn/ghi chú, Xuất Excel, In danh sách và chỉ đọc DB.
    /// </summary>
    public static partial class SelfTest
    {
        private static void InventoryByDateTests(string db)
        {
            UserSession savedSession = AppSession.Current;
            string tag = DbHelper.NewId().Substring(0, 8);
            string storeId = DbHelper.NewId();
            string wh1 = DbHelper.NewId();
            string wh2 = DbHelper.NewId();
            string unitId = DbHelper.NewId();
            string prodId = DbHelper.NewId();
            var orderIds = new List<string>();
            string dbDir = Path.GetDirectoryName(Path.GetFullPath(db)) ?? ".";
            string tempDir = Path.Combine(dbDir, "st-tonngay-" + tag);

            try
            {
                Directory.CreateDirectory(tempDir);
                DateTime today = DateTime.Today;
                DateTime dMinus4 = today.AddDays(-4);
                DateTime dMinus3 = today.AddDays(-3);
                DateTime dMinus2 = today.AddDays(-2);
                DateTime dMinus1 = today.AddDays(-1);
                DateTime dFuture = today.AddDays(2);

                DateTime now = DbHelper.Now();
                BookingExec(db, "INSERT INTO DCUAHANG (ID, NAME, STATUS, USERCREATEDID) VALUES (@I, @N, 30, 'selftest_tn')",
                    "@I", storeId, "@N", "CH TonNgay " + tag);
                BookingExec(db, "INSERT INTO DKHOHANG (ID, NAME, DCUAHANGID, CHOPHEPAMKHO, STATUS, USERCREATEDID, TIMECREATED) VALUES (@I, @N, @S, 30, 30, 'selftest_tn', @T)",
                    "@I", wh1, "@N", "Kho TN1 " + tag, "@S", storeId, "@T", now);
                BookingExec(db, "INSERT INTO DKHOHANG (ID, NAME, DCUAHANGID, CHOPHEPAMKHO, STATUS, USERCREATEDID, TIMECREATED) VALUES (@I, @N, @S, 30, 30, 'selftest_tn', @T)",
                    "@I", wh2, "@N", "Kho TN2 " + tag, "@S", storeId, "@T", now);
                BookingExec(db, "UPDATE DCUAHANG SET DKHOHANGID = @W WHERE ID = @I", "@W", wh1, "@I", storeId);
                BookingExec(db, "INSERT INTO DDONVITINH (ID, NAME, STATUS, USERCREATEDID) VALUES (@I, @N, 30, 'selftest_tn')",
                    "@I", unitId, "@N", "ChaiTN");
                BookingExec(db,
                    "INSERT INTO DMATHANG (ID, CODE, NAME, DLOAIMATHANGID, DDONVITINHID, GIANHAP, GIAVON, GIABAN, STATUS, USERCREATEDID, TIMECREATED) " +
                    "VALUES (@I, @C, @N, '0', @U, 10000, 12000, 20000, 30, 'selftest_tn', @T)",
                    "@I", prodId, "@C", "TN-" + tag, "@N", "Trà Tồn Ngày " + tag, "@U", unitId, "@T", now);

                // Seed giao dịch theo ngày cụ thể:
                // D-3 10:00: nhập +10 vào wh1, +5 vào wh2
                orderIds.Add(InsertDatedStockOrderLine(db, "PN-D3-W1-" + tag, 1, dMinus3.AddHours(10), wh1, null, storeId, prodId, unitId, 10m, 0m));
                orderIds.Add(InsertDatedStockOrderLine(db, "PN-D3-W2-" + tag, 1, dMinus3.AddHours(10), wh2, null, storeId, prodId, unitId, 5m, 0m));
                // D-1 23:59: xuất -4 khỏi wh1, -2 khỏi wh2 (T2: 23:59 ngày chốt phải được tính!)
                orderIds.Add(InsertDatedStockOrderLine(db, "PX-D1-W1-" + tag, 2, dMinus1.AddHours(23).AddMinutes(59), null, wh1, storeId, prodId, unitId, 0m, 4m));
                orderIds.Add(InsertDatedStockOrderLine(db, "PX-D1-W2-" + tag, 2, dMinus1.AddHours(23).AddMinutes(59), null, wh2, storeId, prodId, unitId, 0m, 2m));
                // D 00:00: nhập +7 vào wh1 (T2: 00:00 ngày sau KHÔNG được tính khi xem D-1!)
                orderIds.Add(InsertDatedStockOrderLine(db, "PN-D0-W1-" + tag, 1, today, wh1, null, storeId, prodId, unitId, 7m, 0m));
                // D+2 (tương lai): nhập +100 vào wh1 (mặc định hôm nay không lọc ngày nên vẫn tính như cũ!)
                orderIds.Add(InsertDatedStockOrderLine(db, "PN-FUT-W1-" + tag, 1, dFuture, wh1, null, storeId, prodId, unitId, 100m, 0m));
                // NGAY = NULL: nhập +50 vào wh1 (xem ngày trước không tính phiếu NGAY rỗng!)
                orderIds.Add(InsertDatedStockOrderLine(db, "PN-NULL-W1-" + tag, 1, null, wh1, null, storeId, prodId, unitId, 50m, 0m));

                var sess = new UserSession
                {
                    UserId = "selftest_tn",
                    UserName = "selftest_tn",
                    DisplayName = "Admin TonNgay",
                    IsAdmin = true,
                    DatabasePath = db,
                    Permissions = new FunctionPermissions(true),
                    Stores = new List<StoreRecord> { new StoreRecord { Id = storeId, Name = "CH TonNgay " + tag } },
                    CurrentStore = new StoreRecord { Id = storeId, Name = "CH TonNgay " + tag }
                };
                AppSession.Current = sess;

                string dbSnapBefore = SnapshotInventoryDbCounts(db);

                // T1 & T2 trên Repository/Service (dùng chung GetStockBalanceIn).
                var svc = new InventoryService(sess);
                decimal balDefault = svc.GetStockBalance(prodId, wh1);
                decimal balToday = svc.GetStockBalance(prodId, wh1, today);
                decimal balD4 = svc.GetStockBalance(prodId, wh1, dMinus4);
                decimal balD2 = svc.GetStockBalance(prodId, wh1, dMinus2);
                decimal balD1 = svc.GetStockBalance(prodId, wh1, dMinus1);
                decimal rawNoBound = DbHelper.Read(db, conn => ServiceOrderRepository.GetStockBalanceIn(conn, null, prodId, wh1, ""));
                decimal rawD1Bound = DbHelper.Read(db, conn => ServiceOrderRepository.GetStockBalanceIn(conn, null, prodId, wh1, "", today));

                Check("Tồn theo ngày T2: phiếu 23:59 ngày D-1 được tính (10-4=6), phiếu 00:00 ngày D (+7) và NGAY rỗng (+50) không tính; mặc định hôm nay giữ nguyên công thức cũ (+100 tương lai = 163)",
                    balDefault == 163m && balToday == 163m && rawNoBound == 163m
                    && balD4 == 0m && balD2 == 10m && balD1 == 6m && rawD1Bound == 6m,
                    SingleLine("def=" + balDefault + ", today=" + balToday + ", d4=" + balD4 + ", d2=" + balD2 + ", d1=" + balD1 + ", rawD1=" + rawD1Bound));

                // T1 trên UI thật: ô "Tồn đến ngày", nhãn "Tồn đến hết ngày dd/MM/yyyy", ghi chú giá hiện tại, Xuất Excel & In danh sách đúng số đang xem.
                string xlsPath = Path.Combine(tempDir, "ton-d2.xls");
                bool uiT1Ok = false;
                bool labelsOk = false;
                bool excelOk = false;
                string xlsDetail = "";
                bool printOk = false;
                using (Form host = MakeOffscreenHost())
                {
                    var view = new InventoryView(sess, false) { Dock = DockStyle.Fill, SuppressPopup = true };
                    host.Controls.Add(view);
                    host.Show();
                    Application.DoEvents();
                    try
                    {
                        view.SearchBoxForTest.Text = tag;
                        Application.DoEvents();

                        decimal uiDefault = ReadGridStock(view, prodId);
                        bool todayLabelOk = view.CutoffLabelForTest.Text == "Ngày chốt: hiện tại" && !view.PriceNoteLabelForTest.Visible;

                        view.AsOfDateBoxForTest.Value = dMinus4;
                        Application.DoEvents();
                        decimal uiD4 = ReadGridStock(view, prodId);

                        view.AsOfDateBoxForTest.Value = dMinus1;
                        Application.DoEvents();
                        decimal uiD1 = ReadGridStock(view, prodId);

                        view.AsOfDateBoxForTest.Value = dMinus2;
                        Application.DoEvents();
                        DataGridViewRow rowD2 = view.FindRowByProductIdForTest(prodId);
                        decimal uiD2 = rowD2 == null ? -999m : Convert.ToDecimal(rowD2.Cells["colStock"].Value);
                        decimal uiD2Cost = rowD2 == null ? -999m : Convert.ToDecimal(rowD2.Cells["colCostValue"].Value);
                        decimal uiD2Sell = rowD2 == null ? -999m : Convert.ToDecimal(rowD2.Cells["colSellValue"].Value);

                        string expectedCaption = "Tồn đến hết ngày " + dMinus2.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);
                        labelsOk = todayLabelOk
                            && view.CutoffLabelForTest.Text == expectedCaption
                            && view.PriceNoteLabelForTest.Visible
                            && view.PriceNoteLabelForTest.Text == InventoryConstants.HistoricalPriceNote;

                        uiT1Ok = uiDefault == 163m && uiD4 == 0m && uiD2 == 10m && uiD1 == 6m
                            && uiD2Cost == 120000m && uiD2Sell == 200000m;

                        // Xuất Excel khi đang xem D-2 (tồn = 10, giá trị vốn = 120.000).
                        var rec = new GridExportOutputRecorder { NextSavePath = xlsPath, ConfirmOpenResult = false };
                        view.GridExportOutputForTest = rec;
                        view.ExcelButtonForTest.PerformClick();
                        Application.DoEvents();
                        XlsSheetSnapshot snap = File.Exists(xlsPath) ? ReadFirstXlsSheet(xlsPath) : null;
                        // Tìm cột theo tiêu đề: cột "Tồn 2 ĐVT" tự ẩn khi không mặt hàng nào có 2 ĐVT (mục C 12/12) nên vị trí cột thay đổi.
                        int cStock = XlsHeaderIndex(snap, "Tồn kho");
                        int cCost = XlsHeaderIndex(snap, "Giá trị vốn");
                        bool xlsValuesOk = snap != null && snap.Rows.Count >= 2 && cStock >= 0 && cCost >= 0
                            && snap.Rows[1][cStock] != null && snap.Rows[1][cStock].DoubleValue.HasValue && Math.Abs(snap.Rows[1][cStock].DoubleValue.Value - 10d) < 0.001d
                            && snap.Rows[1][cCost] != null && snap.Rows[1][cCost].DoubleValue.HasValue && Math.Abs(snap.Rows[1][cCost].DoubleValue.Value - 120000d) < 0.01d;
                        excelOk = xlsValuesOk && rec.PromptSaveCount == 1
                            && XlsSheetContainsSubstring(snap, "TN-" + tag)
                            && !XlsSheetContainsSubstring(snap, "163");
                        xlsDetail = snap == null ? "noFile"
                            : "rows=" + snap.Rows.Count + "/cols=" + snap.ColCount
                                + "/stock=" + XlsCellDebug(snap, 1, cStock) + "/cost=" + XlsCellDebug(snap, 1, cCost)
                                + "/save=" + rec.PromptSaveCount + "/tag=" + XlsSheetContainsSubstring(snap, "TN-" + tag)
                                + "/has163=" + XlsSheetContainsSubstring(snap, "163");

                        // In danh sách khi đang xem D-2 -> tiêu đề mặc định chứa "Tồn đến hết ngày ...", bản in có số 10 & không có 163.
                        var cap = new ListPrintCapture();
                        view.ListPrintOutputForTest = cap;
                        string dialogTitleSeen = "";
                        view.ListPrintDialogOpenerForTest = dlg => DriveListPrintDialogOffscreen(dlg, d =>
                        {
                            dialogTitleSeen = d.TitleBoxForTest.Text;
                            d.ShowButtonForTest.PerformClick();
                        });
                        view.PrintListButtonForTest.PerformClick();
                        Application.DoEvents();
                        printOk = cap.PreviewCount == 1 && cap.Errors.Count == 0
                            && dialogTitleSeen.IndexOf(expectedCaption, StringComparison.Ordinal) >= 0
                            && PageTextsContain(cap.LastTexts, "TN-" + tag)
                            && PageTextsContain(cap.LastTexts, "120.000")
                            && !PageTextsContain(cap.LastTexts, "163");
                    }
                    finally { host.Close(); }
                }

                Check("Tồn theo ngày T1: UI màn Tồn kho xem D-4=0, D-2=10, D-1=6, mặc định=163; nhãn Tồn đến hết ngày & ghi chú giá hiện tại; Xuất Excel & In danh sách đúng số đang xem",
                    uiT1Ok && labelsOk && excelOk && printOk,
                    SingleLine("ui=" + uiT1Ok + ", lbl=" + labelsOk + ", xls=" + excelOk + "(" + xlsDetail + "), prt=" + printOk));

                // T3: Tồn nhiều kho và bảng chi tiết theo kho cùng đổi theo ngày đã chọn.
                bool multiWhOk = false;
                string multiDetail = "";
                using (Form host = MakeOffscreenHost())
                {
                    host.ClientSize = new Size(1366, 768);
                    var view = new InventoryView(sess, true) { Dock = DockStyle.Fill, SuppressPopup = true };
                    host.Controls.Add(view);
                    host.Show();
                    Application.DoEvents();
                    try
                    {
                        view.SearchBoxForTest.Text = tag;
                        Application.DoEvents();

                        // D-2: wh1=10, wh2=5 => tổng 15.
                        view.AsOfDateBoxForTest.Value = dMinus2;
                        Application.DoEvents();
                        decimal sumD2 = ReadGridStock(view, prodId);
                        view.SelectProductRowForTest(prodId);
                        view.RefreshWarehouseDetailForTest();
                        decimal detW1D2 = ReadDetailStock(view, wh1);
                        decimal detW2D2 = ReadDetailStock(view, wh2);

                        // D-1: wh1=6, wh2=3 => tổng 9.
                        view.AsOfDateBoxForTest.Value = dMinus1;
                        Application.DoEvents();
                        decimal sumD1 = ReadGridStock(view, prodId);
                        view.SelectProductRowForTest(prodId);
                        view.RefreshWarehouseDetailForTest();
                        decimal detW1D1 = ReadDetailStock(view, wh1);
                        decimal detW2D1 = ReadDetailStock(view, wh2);

                        multiWhOk = sumD2 == 15m && detW1D2 == 10m && detW2D2 == 5m
                            && sumD1 == 9m && detW1D1 == 6m && detW2D1 == 3m;
                        multiDetail = "D2=" + sumD2 + "(" + detW1D2 + "+" + detW2D2 + "), D1=" + sumD1 + "(" + detW1D1 + "+" + detW2D1 + ")";
                    }
                    finally { host.Close(); }
                }

                Check("Tồn theo ngày T3: màn Tồn nhiều kho và bảng chi tiết theo kho cùng tính đúng theo ngày đã chọn",
                    multiWhOk, SingleLine(multiDetail));

                // T4: không ghi gì vào CSDL.
                string dbSnapAfter = SnapshotInventoryDbCounts(db);
                Check("Tồn theo ngày T4: chỉ đọc, không ghi gì vào CSDL",
                    dbSnapBefore == dbSnapAfter,
                    SingleLine("before=" + dbSnapBefore + ", after=" + dbSnapAfter));
            }
            catch (Exception ex)
            {
                Check("Tồn theo ngày: ngoại lệ không mong đợi", false, SingleLine(ex.GetType().Name + ": " + ex.Message));
            }
            finally
            {
                AppSession.Current = savedSession;
                foreach (string oid in orderIds)
                {
                    BookingExec(db, "DELETE FROM TDONHANGCHITIET WHERE TDONHANGID = @I", "@I", oid);
                    SafeDeleteById(db, "TDONHANG", oid);
                }
                SafeDeleteById(db, "DMATHANG", prodId);
                SafeDeleteById(db, "DDONVITINH", unitId);
                BookingExec(db, "UPDATE DCUAHANG SET DKHOHANGID = NULL WHERE ID = @I", "@I", storeId);
                SafeDeleteById(db, "DKHOHANG", wh1);
                SafeDeleteById(db, "DKHOHANG", wh2);
                SafeDeleteById(db, "DCUAHANG", storeId);
                TryDeleteDirectoryRecursive(tempDir);
            }
        }

        private static string InsertDatedStockOrderLine(
            string db, string name, int loai, DateTime? ngay,
            string whIn, string whOut, string storeId, string prodId, string unitId,
            decimal slNhap, decimal slXuat)
        {
            string orderId = DbHelper.NewId();
            string lineWh = !string.IsNullOrEmpty(whIn) ? whIn : whOut;
            DateTime now = DbHelper.Now();
            BookingExec(db,
                "INSERT INTO TDONHANG (ID, NAME, LOAI, STATUS, DATHANHTOAN, NGAY, DKHONHAPID, DKHOXUATID, DCUAHANGID, USERCREATEDID, TIMECREATED) " +
                "VALUES (@I, @N, @L, 30, 30, @D, @WN, @WX, @ST, 'selftest_tn', @T)",
                "@I", orderId, "@N", name, "@L", loai, "@D", ngay.HasValue ? (object)ngay.Value : null,
                "@WN", whIn, "@WX", whOut, "@ST", storeId, "@T", now);
            BookingExec(db,
                "INSERT INTO TDONHANGCHITIET (ID, TDONHANGID, DMATHANGID, TENHANG, DDONVITINHID, DKHOHANGID, SLNHAP, SLNHAPCHUAQUYDOI, SLXUAT, SLXUATCHUAQUYDOI, STATUS, USERCREATEDID, TIMECREATED) " +
                "VALUES (@I, @O, @M, @N, @U, @W, @SN, @SN, @SX, @SX, 30, 'selftest_tn', @T)",
                "@I", DbHelper.NewId(), "@O", orderId, "@M", prodId, "@N", name,
                "@U", unitId, "@W", lineWh, "@SN", slNhap, "@SX", slXuat, "@T", now);
            return orderId;
        }

        private static decimal ReadGridStock(InventoryView view, string prodId)
        {
            DataGridViewRow r = view.FindRowByProductIdForTest(prodId);
            return r == null ? -999m : Convert.ToDecimal(r.Cells["colStock"].Value);
        }

        private static decimal ReadDetailStock(InventoryView view, string whId)
        {
            DataGridViewRow r = view.FindDetailRowByWarehouseIdForTest(whId);
            return r == null ? -999m : Convert.ToDecimal(r.Cells["colDetailStock"].Value);
        }

        private static string SnapshotInventoryDbCounts(string db)
        {
            return BookingCount(db, "SELECT COUNT(*) FROM TDONHANG") + "|"
                + BookingCount(db, "SELECT COUNT(*) FROM TDONHANGCHITIET") + "|"
                + BookingCount(db, "SELECT COUNT(*) FROM DMATHANG") + "|"
                + BookingCount(db, "SELECT COUNT(*) FROM TLUUVET");
        }
    }
}
