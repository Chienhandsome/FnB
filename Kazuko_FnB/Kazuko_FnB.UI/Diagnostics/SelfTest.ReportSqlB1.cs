using System;
using System.Collections.Generic;
using System.Data;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;

namespace Kazuko_FnB.UI.Diagnostics
{
    /// <summary>
    /// Selftest báo cáo Công nợ &amp; Tồn quỹ đợt B1 (docs/specs/bao-cao/b1-cong-no-quy.md):
    /// - B1-2: CN-KH-KY, DC-KH, TH-KH, DC-NCC, CN-NCC-KY, TONQUY khớp số tính tay theo SQL/code gốc.
    /// - B1-3: TH-NCC sửa lỗi dấu phiếu chi (10.000.000 − 4.000.000 = 6.000.000) &amp; bỏ phiếu KHONGTHAYDOICONGNO = 30.
    /// - B1-4: TONQUY với phiếu LOAI = 2 có NCC giữ nguyên dấu gốc (trong kỳ Thu +50.000, kỳ sau tồn đầu −50.000).
    /// - B1-7: mọi cột tiền trong Table0 của 7 báo cáo là decimal, không double.
    /// Phần UI / Menu / Xem trước / In / Gỡ Total / Xuất Excel đặt ở <c>SelfTest.ReportSqlB1.Ui.cs</c>.
    /// </summary>
    public static partial class SelfTest
    {
        private sealed class ReportSqlB1Fixture
        {
            public readonly DateTime From = new DateTime(1999, 5, 1);
            public readonly DateTime To = new DateTime(1999, 5, 31);
            public readonly DateTime NextFrom = new DateTime(1999, 6, 1);
            public readonly DateTime NextTo = new DateTime(1999, 6, 30);

            public string StoreId;
            public string UnitId;
            public string ProdId;
            public string CustGroupId;
            public string CustId;
            public string CustCode;
            public string SupGroupId;
            public string SupId;
            public string SupCode;
            public string SupQ2GroupId;
            public string SupQ2Id;
            public string SupQ2Code;

            public readonly List<string> LineIds = new List<string>();
            public readonly List<string> OrderIds = new List<string>();
            public readonly List<string> VoucherIds = new List<string>();
        }

        private static void ReportSqlB1Tests(string db)
        {
            UserSession savedSession = AppSession.Current;
            ReportSqlB1Fixture fx = null;
            try
            {
                AppSession.Current = CreateReportB0AdminSession(db);
                var svc = new SqlReportService(db);

                // Đo tồn quỹ mốc trước khi seed (kỳ 05/1999 gần như luôn bằng 0).
                decimal baseFundOpen = ReadCashFundOpening(svc, new DateTime(1999, 5, 1), new DateTime(1999, 5, 31));

                fx = SeedReportSqlB1Fixture(db);

                ReportSqlB1_TestNumbers_B1_2(svc, fx, baseFundOpen);
                ReportSqlB1_TestSupplierSummaryFix_B1_3(svc, fx);
                ReportSqlB1_TestCashFundLoai2Sign_B1_4(svc, fx, baseFundOpen);
                ReportSqlB1_TestUiAndMenu_B1_1(db);
                ReportSqlB1_TestPreviewPrintAndTotals_B1_5(db, fx);
                ReportSqlB1_TestArchitectureAndTypes_B1_6_7(svc, fx);
            }
            finally
            {
                if (fx != null)
                    CleanupReportSqlB1Fixture(db, fx);
                AppSession.Current = savedSession;
            }
        }

        private static void ReportSqlB1_TestNumbers_B1_2(SqlReportService svc, ReportSqlB1Fixture fx, decimal baseFundOpen)
        {
            // 1) CN-KH-KY: đầu kỳ 120.000 (bill 200k trả 50k - PT 30k), trong kỳ mua 100.000, TT 50.000 (bill 40k + PT 10k) -> cuối 170.000.
            using (SqlReportResult cnKh = ExecB1(svc, SqlReportCode.CustomerDebtPeriod, fx.From, fx.To, "@DNHOMKHACHID", fx.CustGroupId))
            {
                DataRow r = FindRowByString(cnKh.Table, "ID", fx.CustId);
                bool ok = cnKh.Table.Rows.Count == 1 && r != null
                    && DbHelper.Dec(r["NODAU"]) == 120000m
                    && DbHelper.Dec(r["MUA"]) == 100000m
                    && DbHelper.Dec(r["THANHTOAN"]) == 50000m
                    && DbHelper.Dec(r["NOCUOI"]) == 170000m;
                Check("Báo cáo B1 (B1-2 CN-KH-KY): khớp số tính tay (Nợ đầu 120.000, Mua 100.000, TT 50.000, Nợ cuối 170.000; bỏ bill chưa TT & vãng lai)",
                    ok,
                    SingleLine("rows=" + cnKh.Table.Rows.Count
                        + (r == null ? ", missing" : ", dau=" + r["NODAU"] + ", mua=" + r["MUA"] + ", tt=" + r["THANHTOAN"] + ", cuoi=" + r["NOCUOI"])));
            }

            // 2) DC-KH: 1 dòng hàng hóa (LOAI=0) + 1 dòng phiếu thu (LOAI=1) + 4 dòng tổng (LOAI=2: 120k / 100k / 50k / 170k).
            using (SqlReportResult dcKh = ExecB1(svc, SqlReportCode.CustomerDebtReconcile, fx.From, fx.To, "@DKHACHHANGID", fx.CustId))
            {
                DataRow rItem = FindRowByIntAndString(dcKh.Table, "LOAI", 0, "SO", "B1-HD-KY");
                DataRow rPt = FindRowByIntAndString(dcKh.Table, "LOAI", 1, "SO", "B1-PT-KY");
                decimal dau = ReadSummaryRowVal(dcKh.Table, SqlReportPostProcessor.RowOpeningDebt);
                decimal ps = ReadSummaryRowVal(dcKh.Table, SqlReportPostProcessor.RowPeriodBuy);
                decimal tt = ReadSummaryRowVal(dcKh.Table, SqlReportPostProcessor.RowPeriodPaid);
                decimal cuoi = ReadSummaryRowVal(dcKh.Table, SqlReportPostProcessor.RowClosingDebt);
                bool ok = dcKh.Table.Rows.Count == 6
                    && rItem != null && DbHelper.Dec(rItem["TONGCONG"]) == 100000m && DbHelper.Dec(rItem["THANHTOAN"]) == 40000m
                    && DbHelper.Dec(rItem["SOLUONG"]) == 2m && DbHelper.Dec(rItem["THANHTIEN"]) == 100000m
                    && rPt != null && DbHelper.Dec(rPt["THU"]) == 10000m && DbHelper.Dec(rPt["CHI"]) == 0m
                    && dau == 120000m && ps == 100000m && tt == 50000m && cuoi == 170000m;
                Check("Báo cáo B1 (B1-2 DC-KH): khớp chi tiết + AfterGetData (Nợ đầu 120.000, PS mua 100.000, TT suy ngược 50.000, Nợ cuối 170.000)",
                    ok,
                    SingleLine("rows=" + dcKh.Table.Rows.Count + ", dau=" + dau + ", ps=" + ps + ", tt=" + tt + ", cuoi=" + cuoi));
            }

            // 3) TH-KH: tổng nợ 170.000.
            using (SqlReportResult thKh = ExecB1(svc, SqlReportCode.CustomerDebtSummary, fx.From, fx.To, "@DNHOMKHACHID", fx.CustGroupId))
            {
                DataRow r = FindRowByString(thKh.Table, "MAKHACH", fx.CustCode);
                bool ok = thKh.Table.Rows.Count == 1 && r != null && DbHelper.Dec(r["TONGNO"]) == 170000m;
                Check("Báo cáo B1 (B1-2 TH-KH): khớp tổng nợ khách hàng = 170.000",
                    ok,
                    SingleLine("rows=" + thKh.Table.Rows.Count + ", tongNo=" + (r == null ? "null" : Convert.ToString(r["TONGNO"]))));
            }

            // 4) CN-NCC-KY: đầu 400.000 (PN trước 500k trả 100k), trong kỳ mua 250.000 (PN 300k - trả 50k), TT 80.000 (100k - 50k + PC 30k), cuối 570.000.
            using (SqlReportResult cnNcc = ExecB1(svc, SqlReportCode.SupplierDebtPeriod, fx.From, fx.To, "@DNHOMKHACHID", fx.SupGroupId))
            {
                DataRow r = FindRowByString(cnNcc.Table, "ID", fx.SupId);
                bool ok = cnNcc.Table.Rows.Count == 1 && r != null
                    && DbHelper.Dec(r["NODAU"]) == 400000m
                    && DbHelper.Dec(r["MUA"]) == 250000m
                    && DbHelper.Dec(r["THANHTOAN"]) == 80000m
                    && DbHelper.Dec(r["NOCUOI"]) == 570000m;
                Check("Báo cáo B1 (B1-2 CN-NCC-KY): khớp số tính tay (Nợ đầu 400.000, Mua 250.000, TT 80.000, Nợ cuối 570.000)",
                    ok,
                    SingleLine("rows=" + cnNcc.Table.Rows.Count
                        + (r == null ? ", missing" : ", dau=" + r["NODAU"] + ", mua=" + r["MUA"] + ", tt=" + r["THANHTOAN"] + ", cuoi=" + r["NOCUOI"])));
            }

            // 5) DC-NCC: 2 dòng chứng từ (PN-KY +300k/100k, TRA-KY -50k/-50k) + 1 dòng PC-KY (CHI 30k) + 4 dòng tổng (400k / 250k / 80k / 570k).
            using (SqlReportResult dcNcc = ExecB1(svc, SqlReportCode.SupplierDebtReconcile, fx.From, fx.To, "@DNHACUNGCAPID", fx.SupId))
            {
                DataRow rPn = FindRowByIntAndString(dcNcc.Table, "LOAI", 0, "SO", "B1-PN-KY");
                DataRow rTra = FindRowByIntAndString(dcNcc.Table, "LOAI", 0, "SO", "B1-TRA-KY");
                DataRow rPc = FindRowByIntAndString(dcNcc.Table, "LOAI", 1, "SO", "B1-PC-KY");
                decimal dau = ReadSummaryRowVal(dcNcc.Table, SqlReportPostProcessor.RowOpeningDebt);
                decimal ps = ReadSummaryRowVal(dcNcc.Table, SqlReportPostProcessor.RowPeriodBuy);
                decimal tt = ReadSummaryRowVal(dcNcc.Table, SqlReportPostProcessor.RowPeriodPaid);
                decimal cuoi = ReadSummaryRowVal(dcNcc.Table, SqlReportPostProcessor.RowClosingDebt);
                bool ok = dcNcc.Table.Rows.Count == 7
                    && rPn != null && DbHelper.Dec(rPn["TONGCONG"]) == 300000m && DbHelper.Dec(rPn["THANHTOAN"]) == 100000m
                    && rTra != null && DbHelper.Dec(rTra["TONGCONG"]) == -50000m && DbHelper.Dec(rTra["THANHTOAN"]) == -50000m
                    && rPc != null && DbHelper.Dec(rPc["CHI"]) == 30000m && DbHelper.Dec(rPc["THU"]) == 0m
                    && dau == 400000m && ps == 250000m && tt == 80000m && cuoi == 570000m;
                Check("Báo cáo B1 (B1-2 DC-NCC): khớp chi tiết + AfterGetData (Nợ đầu 400.000, PS mua 250.000, TT suy ngược 80.000, Nợ cuối 570.000)",
                    ok,
                    SingleLine("rows=" + dcNcc.Table.Rows.Count + ", dau=" + dau + ", ps=" + ps + ", tt=" + tt + ", cuoi=" + cuoi));
            }

            // 6) TONQUY (05/1999): mở kỳ base - 20.000; trong kỳ: PN -100k, HD +40k, PT +10k, TRA +50k, PC -30k, HD-VL +120k -> cuối kỳ base + 70.000.
            using (SqlReportResult tq = ExecCashFund(svc, fx.From, fx.To, "", ""))
            {
                decimal openTon = tq.Table.Rows.Count > 0 ? DbHelper.Dec(tq.Table.Rows[0]["TON"]) : decimal.MinValue;
                decimal closeTon = tq.Table.Rows.Count > 0 ? DbHelper.Dec(tq.Table.Rows[tq.Table.Rows.Count - 1]["TON"]) : decimal.MinValue;
                DataRow rHdKy = FindRowByString(tq.Table, "SOPHIEU", "B1-HD-KY");
                DataRow rPtKy = FindRowByString(tq.Table, "SOPHIEU", "B1-PT-KY");
                DataRow rHdVl = FindRowByString(tq.Table, "SOPHIEU", "B1-HD-VL");
                bool ok = tq.Table.Rows.Count >= 7
                    && DbHelper.Int(tq.Table.Rows[0]["LOAI"]) == 0
                    && DbHelper.Str(tq.Table.Rows[0]["DIENGIAI"]) == SqlReportPostProcessor.RowOpeningFund
                    && openTon == baseFundOpen - 20000m
                    && closeTon == baseFundOpen + 70000m
                    && rHdKy != null && DbHelper.Dec(rHdKy["THU"]) == 40000m
                    && rPtKy != null && DbHelper.Dec(rPtKy["THU"]) == 10000m
                    && rHdVl != null && DbHelper.Dec(rHdVl["THU"]) == 120000m;
                Check("Báo cáo B1 (B1-2 TONQUY): khớp tồn đầu, từng dòng thu/chi và tồn lũy kế cuối kỳ (mở -20.000, cuối +70.000 so với mốc)",
                    ok,
                    SingleLine("rows=" + tq.Table.Rows.Count + ", openDelta=" + (openTon - baseFundOpen) + ", closeDelta=" + (closeTon - baseFundOpen)));
            }
        }

        private static void ReportSqlB1_TestSupplierSummaryFix_B1_3(SqlReportService svc, ReportSqlB1Fixture fx)
        {
            // B1-3 (Q2): NCC mua chịu 10.000.000, trả 4.000.000 bằng phiếu chi -> nợ 6.000.000;
            // phiếu chi 3.000.000 có KHONGTHAYDOICONGNO = 30 không làm đổi số.
            using (SqlReportResult thNcc = ExecB1(svc, SqlReportCode.SupplierDebtSummary, fx.From, fx.To, "@DNHOMNHACUNGCAPID", fx.SupQ2GroupId))
            {
                DataRow r = FindRowByString(thNcc.Table, "MAKHACH", fx.SupQ2Code);
                decimal actual = r == null ? -1m : DbHelper.Dec(r["TONGNO"]);
                bool ok = thNcc.Table.Rows.Count == 1 && r != null && actual == 6000000m;
                Check("Báo cáo B1 (B1-3 TH-NCC: sửa dấu phiếu chi): PN 10.000.000 trả PC 4.000.000 -> nợ 6.000.000; bỏ qua phiếu KHONGTHAYDOICONGNO = 30",
                    ok,
                    SingleLine("rows=" + thNcc.Table.Rows.Count + ", expected=6000000, actual=" + actual));
            }
        }

        private static void ReportSqlB1_TestCashFundLoai2Sign_B1_4(SqlReportService svc, ReportSqlB1Fixture fx, decimal baseFundOpen)
        {
            // B1-4 (Q3): phiếu LOAI = 2 có NCC (B1-TRA-KY, 50.000) trong kỳ 05/1999 tính vào cột THU (+50.000);
            // sang kỳ 06/1999, tồn đầu kỳ tính trừ (-50.000) nên chênh đúng 100.000 so với tồn cuối 05/1999 (giữ y hệt gốc).
            using (SqlReportResult may = ExecCashFund(svc, fx.From, fx.To, "", ""))
            using (SqlReportResult jun = ExecCashFund(svc, fx.NextFrom, fx.NextTo, "", ""))
            {
                DataRow rTra = FindRowByString(may.Table, "SOPHIEU", "B1-TRA-KY");
                decimal mayClose = may.Table.Rows.Count > 0 ? DbHelper.Dec(may.Table.Rows[may.Table.Rows.Count - 1]["TON"]) : decimal.MinValue;
                decimal junOpen = jun.Table.Rows.Count > 0 ? DbHelper.Dec(jun.Table.Rows[0]["TON"]) : decimal.MinValue;
                bool inPeriodThu = rTra != null && DbHelper.Dec(rTra["THU"]) == 50000m && DbHelper.Dec(rTra["CHI"]) == 0m;
                bool nextOpenMinus = junOpen == mayClose - 100000m && junOpen == baseFundOpen - 30000m;
                Check("Báo cáo B1 (B1-4 TONQUY LOAI = 2 có NCC giữ dấu gốc Q3): trong kỳ 05/1999 vào Thu +50.000, tồn đầu kỳ sau 06/1999 tính trừ -50.000 (lệch 100.000)",
                    inPeriodThu && nextOpenMinus,
                    SingleLine("inPeriodThu=" + inPeriodThu + ", mayCloseDelta=" + (mayClose - baseFundOpen) + ", junOpenDelta=" + (junOpen - baseFundOpen)));
            }
        }

        // ------------------------------------------------------------------ Helpers & Seed/Cleanup

        private static SqlReportResult ExecB1(
            SqlReportService svc,
            SqlReportCode code,
            DateTime from,
            DateTime to,
            string extraParamName,
            string extraParamVal)
        {
            var req = new SqlReportRequest { Code = code };
            req.ParamValues["@FromDate"] = from.Date;
            req.ParamValues["@ToDate"] = to.Date;
            if (!string.IsNullOrEmpty(extraParamName))
                req.ParamValues[extraParamName] = extraParamVal ?? "";
            return svc.Execute(req);
        }

        private static SqlReportResult ExecCashFund(
            SqlReportService svc,
            DateTime from,
            DateTime to,
            string fundTypeId,
            string bankId)
        {
            var req = new SqlReportRequest { Code = SqlReportCode.CashFundBalance };
            req.ParamValues["@FromDate"] = from.Date;
            req.ParamValues["@ToDate"] = to.Date;
            req.ParamValues["@DLOAIQUYID"] = fundTypeId ?? "";
            req.ParamValues["@DNGANHANGID"] = bankId ?? "";
            return svc.Execute(req);
        }

        private static decimal ReadCashFundOpening(SqlReportService svc, DateTime from, DateTime to)
        {
            using (SqlReportResult r = ExecCashFund(svc, from, to, "", ""))
            {
                return r.Table.Rows.Count > 0 ? DbHelper.Dec(r.Table.Rows[0]["TON"]) : 0m;
            }
        }

        private static DataRow FindRowByString(DataTable dt, string col, string expected)
        {
            foreach (DataRow r in dt.Rows)
            {
                if (string.Equals((DbHelper.Str(r[col]) ?? "").Trim(), expected, StringComparison.OrdinalIgnoreCase))
                    return r;
            }
            return null;
        }

        private static DataRow FindRowByIntAndString(DataTable dt, string intCol, int expectedInt, string strCol, string expectedStr)
        {
            foreach (DataRow r in dt.Rows)
            {
                if (DbHelper.Int(r[intCol]) == expectedInt
                    && string.Equals((DbHelper.Str(r[strCol]) ?? "").Trim(), expectedStr, StringComparison.OrdinalIgnoreCase))
                {
                    return r;
                }
            }
            return null;
        }

        private static decimal ReadSummaryRowVal(DataTable dt, string label)
        {
            DataRow r = FindRowByIntAndString(dt, "LOAI", 2, "TENHANG", label);
            return r == null ? decimal.MinValue : DbHelper.Dec(r["TONGCONG"]);
        }

        private static ReportSqlB1Fixture SeedReportSqlB1Fixture(string db)
        {
            string tag = DbHelper.NewId().Substring(0, 6).ToUpperInvariant();
            DateTime now = DbHelper.Now();
            var fx = new ReportSqlB1Fixture
            {
                StoreId = DbHelper.NewId(),
                UnitId = DbHelper.NewId(),
                ProdId = DbHelper.NewId(),
                CustGroupId = DbHelper.NewId(),
                CustId = DbHelper.NewId(),
                CustCode = "KHB1_" + tag,
                SupGroupId = DbHelper.NewId(),
                SupId = DbHelper.NewId(),
                SupCode = "NCCB1_" + tag,
                SupQ2GroupId = DbHelper.NewId(),
                SupQ2Id = DbHelper.NewId(),
                SupQ2Code = "NCCQ2_" + tag
            };

            BookingExec(db, "INSERT INTO DCUAHANG (ID, NAME, STATUS, USERCREATEDID) VALUES (@I, @N, 30, 'selftest')",
                "@I", fx.StoreId, "@N", "CH B1 " + tag);
            BookingExec(db, "INSERT INTO DDONVITINH (ID, NAME, STATUS, USERCREATEDID) VALUES (@I, @N, 30, 'selftest')",
                "@I", fx.UnitId, "@N", "Ly B1");
            BookingExec(db, "INSERT INTO DMATHANG (ID, CODE, NAME, DDONVITINHID, DLOAIMATHANGID, GIABAN, STATUS, USERCREATEDID) VALUES (@I, @C, @N, @U, '0', 50000, 30, 'selftest')",
                "@I", fx.ProdId, "@C", "MHB1_" + tag, "@N", "Cà phê B1 " + tag, "@U", fx.UnitId);

            BookingExec(db, "INSERT INTO DNHOMKHACHHANG (ID, NAME, STATUS, USERCREATEDID, TIMECREATED) VALUES (@I, @N, 30, 'selftest', @T)",
                "@I", fx.CustGroupId, "@N", "Nhóm KH B1 " + tag, "@T", now);
            BookingExec(db, "INSERT INTO DKHACHHANG (ID, MAKHACH, NAME, DNHOMKHACHHANGID, DIACHI, DIENTHOAI, EMAIL, STATUS, USERCREATEDID, TIMECREATED) VALUES (@I, @C, @N, @G, '10 Trần Phú', '0900000001', 'b1@test.vn', 30, 'selftest', @T)",
                "@I", fx.CustId, "@C", fx.CustCode, "@N", "Khách B1 " + tag, "@G", fx.CustGroupId, "@T", now);

            BookingExec(db, "INSERT INTO DNHOMNHACUNGCAP (ID, NAME, STATUS, USERCREATEDID, TIMECREATED) VALUES (@I, @N, 30, 'selftest', @T)",
                "@I", fx.SupGroupId, "@N", "Nhóm NCC B1 " + tag, "@T", now);
            BookingExec(db, "INSERT INTO DNHACUNGCAP (ID, MANHACUNGCAP, NAME, DNHOMNHACUNGCAPID, DIACHI, DIENTHOAI, EMAIL, STATUS, USERCREATEDID, TIMECREATED) VALUES (@I, @C, @N, @G, '20 Lê Lợi', '0900000002', 'ncc@test.vn', 30, 'selftest', @T)",
                "@I", fx.SupId, "@C", fx.SupCode, "@N", "NCC B1 " + tag, "@G", fx.SupGroupId, "@T", now);

            BookingExec(db, "INSERT INTO DNHOMNHACUNGCAP (ID, NAME, STATUS, USERCREATEDID, TIMECREATED) VALUES (@I, @N, 30, 'selftest', @T)",
                "@I", fx.SupQ2GroupId, "@N", "Nhóm NCC Q2 " + tag, "@T", now);
            BookingExec(db, "INSERT INTO DNHACUNGCAP (ID, MANHACUNGCAP, NAME, DNHOMNHACUNGCAPID, DIACHI, DIENTHOAI, EMAIL, STATUS, USERCREATEDID, TIMECREATED) VALUES (@I, @C, @N, @G, '30 Hai Bà Trưng', '0900000003', 'q2@test.vn', 30, 'selftest', @T)",
                "@I", fx.SupQ2Id, "@C", fx.SupQ2Code, "@N", "NCC Q2 " + tag, "@G", fx.SupQ2GroupId, "@T", now);

            // --- Dữ liệu khách hàng B1 ---
            // Trước kỳ (1999-04-20): bill 200k trả mặt 50k + PT 30k -> nợ đầu 120k.
            InsertB1Order(db, fx, "B1-HD-TRUOC", 0, 30, new DateTime(1999, 4, 20, 10, 0, 0), fx.CustId, null, 200000m, 50000m, 50000m, 0m, 0m);
            InsertB1Voucher(db, fx, "B1-PT-TRUOC", new DateTime(1999, 4, 25, 9, 0, 0), fx.CustId, null, 30000m, 0m, 0, 0);
            // Trong kỳ (1999-05-10): bill 100k trả mặt 40k (kèm chi tiết 2 x 50k) + PT 10k (1999-05-15).
            string hdKyId = InsertB1Order(db, fx, "B1-HD-KY", 0, 30, new DateTime(1999, 5, 10, 10, 0, 0), fx.CustId, null, 100000m, 40000m, 40000m, 0m, 0m);
            InsertB1OrderLine(db, fx, hdKyId, 2m, 0m, 50000m, 100000m);
            InsertB1Voucher(db, fx, "B1-PT-KY", new DateTime(1999, 5, 15, 11, 0, 0), fx.CustId, null, 10000m, 0m, 0, 0);
            // Bill chưa thanh toán (bỏ qua) và bill vãng lai 120k (không vào công nợ KH, có vào tồn quỹ).
            InsertB1Order(db, fx, "B1-HD-UNPAID", 0, 0, new DateTime(1999, 5, 18, 12, 0, 0), fx.CustId, null, 500000m, 0m, 0m, 0m, 0m);
            InsertB1Order(db, fx, "B1-HD-VL", 0, 30, new DateTime(1999, 5, 27, 14, 0, 0), null, null, 120000m, 120000m, 120000m, 0m, 0m);

            // --- Dữ liệu NCC B1 ---
            // Trước kỳ (1999-04-20): PN 500k trả 100k -> nợ đầu 400k.
            InsertB1Order(db, fx, "B1-PN-TRUOC", 1, 0, new DateTime(1999, 4, 20, 15, 0, 0), null, fx.SupId, 500000m, 100000m, 100000m, 0m, 0m);
            // Trong kỳ: PN 300k trả 100k (05/05), TRA LOAI=2 50k trả 50k (22/05), PC 30k (25/05).
            string pnKyId = InsertB1Order(db, fx, "B1-PN-KY", 1, 0, new DateTime(1999, 5, 5, 8, 0, 0), null, fx.SupId, 300000m, 100000m, 100000m, 0m, 0m);
            InsertB1OrderLine(db, fx, pnKyId, 0m, 3m, 100000m, 300000m);
            string traKyId = InsertB1Order(db, fx, "B1-TRA-KY", 2, 0, new DateTime(1999, 5, 22, 9, 0, 0), null, fx.SupId, 50000m, 50000m, 50000m, 0m, 0m);
            InsertB1OrderLine(db, fx, traKyId, 1m, 0m, 50000m, 50000m);
            InsertB1Voucher(db, fx, "B1-PC-KY", new DateTime(1999, 5, 25, 16, 0, 0), null, fx.SupId, 0m, 30000m, 0, 0);

            // --- Dữ liệu NCC Q2 (đặt năm 2000 để không ảnh hưởng tồn quỹ 05-06/1999) ---
            InsertB1Order(db, fx, "B1-Q2-PN", 1, 0, new DateTime(2000, 1, 10, 9, 0, 0), null, fx.SupQ2Id, 10000000m, 0m, 0m, 0m, 0m);
            InsertB1Voucher(db, fx, "B1-Q2-PC", new DateTime(2000, 1, 12, 9, 0, 0), null, fx.SupQ2Id, 0m, 4000000m, 0, 0);
            InsertB1Voucher(db, fx, "B1-Q2-NDC", new DateTime(2000, 1, 13, 9, 0, 0), null, fx.SupQ2Id, 0m, 3000000m, 0, 30);

            return fx;
        }

        private static string InsertB1Order(
            string db, ReportSqlB1Fixture fx, string name, int loai, int paidFlag, DateTime ngay,
            string custId, string supId, decimal tongCong, decimal tienThanhToan,
            decimal tienMat, decimal chuyenKhoan, decimal the)
        {
            string id = DbHelper.NewId();
            fx.OrderIds.Add(id);
            BookingExec(db,
                "INSERT INTO TDONHANG (ID, NAME, LOAI, DATHANHTOAN, STATUS, NGAY, TIMECREATED, DIENGIAI, " +
                "DKHACHHANGID, DNHACUNGCAPID, DCUAHANGID, TONGCONG, TIENTHANHTOAN, TIENMAT, CHUYENKHOAN, THE, USERCREATEDID) " +
                "VALUES (@I, @N, @L, @P, 30, @D, @D, @DG, @KH, @NCC, @CH, @TC, @TT, @TM, @CK, @THE, 'selftest')",
                "@I", id, "@N", name, "@L", loai, "@P", paidFlag, "@D", ngay, "@DG", "Diễn giải " + name,
                "@KH", custId, "@NCC", supId, "@CH", fx.StoreId,
                "@TC", tongCong, "@TT", tienThanhToan, "@TM", tienMat, "@CK", chuyenKhoan, "@THE", the);
            return id;
        }

        private static void InsertB1OrderLine(
            string db, ReportSqlB1Fixture fx, string orderId,
            decimal slXuat, decimal slNhap, decimal donGia, decimal thanhTien)
        {
            string id = DbHelper.NewId();
            fx.LineIds.Add(id);
            BookingExec(db,
                "INSERT INTO TDONHANGCHITIET (ID, TDONHANGID, DMATHANGID, TENHANG, DDONVITINHID, " +
                "SLXUATCHUAQUYDOI, SLNHAPCHUAQUYDOI, DONGIA, TILEGIAMGIA, THANHTIEN, XUATVATTU, STATUS, USERCREATEDID) " +
                "VALUES (@I, @O, @P, 'Cà phê B1', @U, @SX, @SN, @DG, 0, @TT, 0, 30, 'selftest')",
                "@I", id, "@O", orderId, "@P", fx.ProdId, "@U", fx.UnitId,
                "@SX", slXuat, "@SN", slNhap, "@DG", donGia, "@TT", thanhTien);
        }

        private static void InsertB1Voucher(
            string db, ReportSqlB1Fixture fx, string name, DateTime ngay,
            string custId, string supId, decimal thu, decimal chi, int chuyenKhoan, int noDebtChange)
        {
            string id = DbHelper.NewId();
            fx.VoucherIds.Add(id);
            BookingExec(db,
                "INSERT INTO TTHUCHI (ID, NAME, NGAY, TIMECREATED, DIENGIAI, DKHACHHANGID, DNHACUNGCAPID, " +
                "DCUAHANGID, THU, CHI, CHUYENKHOAN, KHONGTHAYDOICONGNO, STATUS, USERCREATEDID) " +
                "VALUES (@I, @N, @D, @D, @DG, @KH, @NCC, @CH, @THU, @CHI, @CK, @NDC, 30, 'selftest')",
                "@I", id, "@N", name, "@D", ngay, "@DG", "Diễn giải " + name,
                "@KH", custId, "@NCC", supId, "@CH", fx.StoreId,
                "@THU", thu, "@CHI", chi, "@CK", chuyenKhoan, "@NDC", noDebtChange);
        }

        private static void CleanupReportSqlB1Fixture(string db, ReportSqlB1Fixture fx)
        {
            foreach (string id in fx.LineIds)
                SafeDeleteById(db, "TDONHANGCHITIET", id);
            foreach (string id in fx.OrderIds)
                SafeDeleteById(db, "TDONHANG", id);
            foreach (string id in fx.VoucherIds)
                SafeDeleteById(db, "TTHUCHI", id);
            SafeDeleteById(db, "DMATHANG", fx.ProdId);
            SafeDeleteById(db, "DDONVITINH", fx.UnitId);
            SafeDeleteById(db, "DKHACHHANG", fx.CustId);
            SafeDeleteById(db, "DNHOMKHACHHANG", fx.CustGroupId);
            SafeDeleteById(db, "DNHACUNGCAP", fx.SupId);
            SafeDeleteById(db, "DNHOMNHACUNGCAP", fx.SupGroupId);
            SafeDeleteById(db, "DNHACUNGCAP", fx.SupQ2Id);
            SafeDeleteById(db, "DNHOMNHACUNGCAP", fx.SupQ2GroupId);
            SafeDeleteById(db, "DCUAHANG", fx.StoreId);
        }
    }
}
