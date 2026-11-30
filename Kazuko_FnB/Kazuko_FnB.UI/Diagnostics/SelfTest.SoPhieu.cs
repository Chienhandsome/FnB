using System;
using System.Collections.Generic;
using System.Data;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;

namespace Kazuko_FnB.UI.Diagnostics
{
    /// <summary>
    /// Selftest chức năng "Số phiếu" (docs/specs/so-phieu.md B.6-1 đến B.6-5, B.6-7, B.6-8).
    /// Phần kiểm UI đi qua sự kiện thật của ConfigDialog &amp; NumberTemplateDialog nằm ở <c>SelfTest.SoPhieu.Ui.cs</c>.
    /// </summary>
    public static partial class SelfTest
    {
        private sealed class TemplateRowSnapshot
        {
            public string Table;
            public string Key;
            public string Id;
            public object NoTemplate;
            public object TimeModified;
            public object UserModifiedId;
            public int Status;
            public bool Exists;
        }

        private static void SoPhieuTests(string db)
        {
            SoPhieuDomainTests();
            SoPhieuRolloverAndRuleTests(db);
            SoPhieuAllDocumentsTests(db);
            SoPhieuUiTests(db);
        }

        // ------------------------------------------------------------------ B.6-1 (thuần Domain)

        private static void SoPhieuDomainTests()
        {
            var d = new DateTime(2026, 11, 29);

            string s1 = DocumentNumber.Format("PT(yy)/(*****)", d, 1);
            string s2 = DocumentNumber.Format("PTX(yyyy)(MM)-(***)", d, 7);
            string s3 = DocumentNumber.Format("PNK(dd)(MM)(yy)-(****)", d, 42);
            string s4 = DocumentNumber.Format("PCH-(yyyy)-(**)", d, 9);
            string s5 = DocumentNumber.Format("A(**)B", d, 5);
            string s6 = DocumentNumber.Format("A(**)B(**)", d, 5);

            DocumentNumberPattern patSuffix = DocumentNumber.Parse("A(**)B", d);
            DocumentNumberPattern patTwo = DocumentNumber.Parse("A(**)B(**)", d);
            DocumentNumberPattern patFull = DocumentNumber.Parse("PNK(dd)(MM)(yy)-(****)", d);

            bool fmtOk = s1 == "PT26/00001"
                && s2 == "PTX202611-007"
                && s3 == "PNK291126-0042"
                && s4 == "PCH-2026-09"
                && s5 == "A05B"
                && s6 == "A05B(**)"
                && patSuffix.ExtractSequence("A05B") == 5
                && patSuffix.ExtractSequence("A05C") == -1
                && patSuffix.ExtractSequence("A005B") == -1
                && patTwo.ExtractSequence("A12B(**)") == 12
                && patFull.HasYear && patFull.HasMonth && patFull.HasDay
                && !patSuffix.HasYear && !patSuffix.HasMonth && !patSuffix.HasDay;

            Check("Số phiếu B.6-1: phân tích mẫu (yy)/(yyyy)/(MM)/(dd), hậu tố A(**)B, hai nhóm (*) chỉ tính nhóm đầu",
                fmtOk,
                SingleLine("s1=" + s1 + ", s2=" + s2 + ", s3=" + s3 + ", s4=" + s4 + ", s5=" + s5 + ", s6=" + s6));

            DocumentNumberValidation vEmpty = DocumentNumber.Validate("");
            DocumentNumberValidation vNoStar = DocumentNumber.Validate("PT(yy)");
            DocumentNumberValidation vMixed = DocumentNumber.Validate("PT(*a*)");
            DocumentNumberValidation vReversed = DocumentNumber.Validate("PT*)A(*");
            DocumentNumberValidation vTenStars = DocumentNumber.Validate("PT(**********)");
            DocumentNumberValidation vTooLong = DocumentNumber.Validate("ABCDEFGHIJ1234567890ABCDEFGHIJ12(***)");
            DocumentNumberValidation vInfo1 = DocumentNumber.Validate("PTX(yyyy)(MM)-(***)");
            DocumentNumberValidation vInfo2 = DocumentNumber.Validate("A(**)B(**)");
            DocumentNumberValidation vInfo3 = DocumentNumber.Validate("PCH-(yyyy)-(**)");

            string expectedMissing = "Mặt nạ cần phải chứa chuỗi biến đổi (*)";
            string expectedMax9 = "(*) có độ dài tối đa là 9";
            bool valOk = !vEmpty.IsValid && vEmpty.ErrorMessage == expectedMissing
                && !vNoStar.IsValid && vNoStar.ErrorMessage == expectedMissing
                && !vMixed.IsValid && vMixed.ErrorMessage == expectedMissing
                && !vReversed.IsValid && vReversed.ErrorMessage == expectedMissing
                && !vTenStars.IsValid && vTenStars.ErrorMessage == expectedMax9
                && !vTooLong.IsValid && !string.IsNullOrEmpty(vTooLong.ErrorMessage)
                && vInfo1.IsValid && vInfo1.InfoText == "Có 999 chuỗi từ PTX(yyyy)(MM)-001 đến PTX(yyyy)(MM)-999"
                && vInfo2.IsValid && vInfo2.InfoText == "Có 99 chuỗi từ A01B(**) đến A99B(**)"
                && vInfo3.IsValid && vInfo3.InfoText == "Có 99 chuỗi từ PCH-(yyyy)-01 đến PCH-(yyyy)-99";

            Check("Số phiếu B.6-1: validator lý do đúng chữ (thiếu (*), 10 sao, >36 ký tự) và dòng thông tin giữ token ngày",
                valOk,
                SingleLine("noStar=" + vNoStar.ErrorMessage + ", ten=" + vTenStars.ErrorMessage + ", info1=" + vInfo1.InfoText));
        }

        // ------------------------------------------------------------------ B.6-2, B.6-3, B.6-4, B.6-5 (DB thật)

        private static void SoPhieuRolloverAndRuleTests(string db)
        {
            var createdVoucherIds = new List<string>();
            try
            {
                // B.6-2: Quay vòng theo năm (yy), tháng (MM), ngày (dd), và không token ngày đếm tiếp qua năm.
                // Dùng các năm 2090-2092 tách biệt hoàn toàn dữ liệu mẫu để không va chạm.
                DateTime y1End = new DateTime(2090, 12, 31);
                DateTime y2Start = new DateTime(2091, 1, 1);
                createdVoucherIds.Add(InsertTestCashRow(db, "SP2Y90/00007", y1End));
                string yrSame = GenWithTemplate(db, "SP2Y(yy)/(*****)", "TTHUCHI", y1End);
                string yrNext = GenWithTemplate(db, "SP2Y(yy)/(*****)", "TTHUCHI", y2Start);

                DateTime m1End = new DateTime(2090, 3, 31);
                DateTime m2Start = new DateTime(2090, 4, 1);
                createdVoucherIds.Add(InsertTestCashRow(db, "SP2M209003-004", m1End));
                string moSame = GenWithTemplate(db, "SP2M(yyyy)(MM)-(***)", "TTHUCHI", m1End);
                string moNext = GenWithTemplate(db, "SP2M(yyyy)(MM)-(***)", "TTHUCHI", m2Start);

                DateTime d1 = new DateTime(2090, 5, 10);
                DateTime d2 = new DateTime(2090, 5, 11);
                createdVoucherIds.Add(InsertTestCashRow(db, "SP2D100590-003", d1));
                string daySame = GenWithTemplate(db, "SP2D(dd)(MM)(yy)-(***)", "TTHUCHI", d1);
                string dayNext = GenWithTemplate(db, "SP2D(dd)(MM)(yy)-(***)", "TTHUCHI", d2);

                // Mẫu không có token ngày: phiếu ở 2090 vẫn được đếm tiếp khi lập phiếu ở 2091.
                createdVoucherIds.Add(InsertTestCashRow(db, "SP2N05X", y1End));
                string noDateNext = GenWithTemplate(db, "SP2N(**)X", "TTHUCHI", y2Start);

                // Kiểm thêm: hai phiếu cùng tiền tố nhưng khác năm trên cột NGAY khi mẫu có (yyyy) không lẫn vào nhau
                // và hậu tố khác ("SP2N09Y") không làm tăng dãy "SP2N(**)X".
                createdVoucherIds.Add(InsertTestCashRow(db, "SP2N09Y", y1End));
                string suffixFilter = GenWithTemplate(db, "SP2N(**)X", "TTHUCHI", y2Start);

                Check("Số phiếu B.6-2: quay vòng đầu năm (yy), đầu tháng (MM), đầu ngày (dd); mẫu không token ngày đếm tiếp qua năm",
                    yrSame == "SP2Y90/00008" && yrNext == "SP2Y91/00001"
                    && moSame == "SP2M209003-005" && moNext == "SP2M209004-001"
                    && daySame == "SP2D100590-004" && dayNext == "SP2D110590-001"
                    && noDateNext == "SP2N06X" && suffixFilter == "SP2N06X",
                    SingleLine("yr=" + yrSame + "/" + yrNext + ", mo=" + moSame + "/" + moNext + ", dy=" + daySame + "/" + dayNext + ", nd=" + noDateNext));

                // B.6-3: Lập phiếu ngày cũ (2088) lấy đúng dãy của năm 2088 dù đã có phiếu ở 2090 / ngày hiện tại.
                DateTime oldDate = new DateTime(2088, 6, 15);
                DateTime newerDate = new DateTime(2090, 6, 15);
                createdVoucherIds.Add(InsertTestCashRow(db, "SP3-88-012", oldDate));
                createdVoucherIds.Add(InsertTestCashRow(db, "SP3-90-099", newerDate));
                string oldNext = GenWithTemplate(db, "SP3-(yy)-(***)", "TTHUCHI", oldDate);
                // Mẫu chỉ có (yyyy) trong hậu tố, tiền tố cố định: cột NGAY vẫn quyết định năm nào được đếm.
                createdVoucherIds.Add(InsertTestCashRow(db, "SP3B-04-2088", oldDate));
                createdVoucherIds.Add(InsertTestCashRow(db, "SP3B-50-2090", newerDate));
                string oldSuffixYr = GenWithTemplate(db, "SP3B-(**)-(yyyy)", "TTHUCHI", oldDate);

                Check("Số phiếu B.6-3: lập phiếu ngày cũ lấy đúng dãy của năm chứng từ, không dùng ngày hiện tại",
                    oldNext == "SP3-88-013" && oldSuffixYr == "SP3B-05-2088",
                    SingleLine("oldNext=" + oldNext + ", oldSuffixYr=" + oldSuffixYr));

                // B.6-4: Xóa phiếu cuối rồi sinh lại → trùng số vừa xóa; số cũ khác mẫu không làm tăng số mới.
                DateTime d4 = new DateTime(2089, 8, 20);
                string id4a = InsertTestCashRow(db, "SP4-89/0001", d4);
                string id4b = InsertTestCashRow(db, "SP4-89/0002", d4);
                string id4OtherPrefix = InsertTestCashRow(db, "OLD-89/9999", d4);
                string id4OtherLen = InsertTestCashRow(db, "SP4-89/000099", d4);
                createdVoucherIds.Add(id4a);
                createdVoucherIds.Add(id4b);
                createdVoucherIds.Add(id4OtherPrefix);
                createdVoucherIds.Add(id4OtherLen);

                string beforeDel = GenWithTemplate(db, "SP4-(yy)/(****)", "TTHUCHI", d4);
                BookingExec(db, "DELETE FROM TTHUCHI WHERE ID = @I", "@I", id4b);
                createdVoucherIds.Remove(id4b);
                string afterDel = GenWithTemplate(db, "SP4-(yy)/(****)", "TTHUCHI", d4);

                Check("Số phiếu B.6-4: xóa phiếu cuối sinh lại đúng số vừa xóa; số cũ khác mẫu/độ dài không làm tăng số mới",
                    beforeDel == "SP4-89/0003" && afterDel == "SP4-89/0002",
                    SingleLine("before=" + beforeDel + ", after=" + afterDel));

                // B.6-5: Hết chỗ (1 sao đã tới 9 và 5 sao đã tới 99999) → ném InvalidOperationException đúng thông báo, rollback giao dịch.
                DateTime d5 = new DateTime(2091, 9, 1);
                createdVoucherIds.Add(InsertTestCashRow(db, "SP5A91/9", d5));
                createdVoucherIds.Add(InsertTestCashRow(db, "SP5B91/99999", d5));

                string dummyRollbackId = DbHelper.NewId();
                string err1Star = null;
                try
                {
                    DbHelper.InTransaction(db, (conn, tx) =>
                    {
                        DbHelper.Exec(conn, tx,
                            "INSERT INTO TTHUCHI (ID, NAME, NGAY, LOAI, THU, CHI, STATUS, USERCREATEDID, TIMECREATED) " +
                            "VALUES (@I, @N, @D, 0, 1000, 0, 30, 'selftest_sp', @T)",
                            "@I", dummyRollbackId, "@N", "SP5-ROLLBACK", "@D", d5, "@T", DbHelper.Now());
                        DocumentNumberRepository.GenerateNextWithTemplateIn(
                            conn, tx, "SP5A(yy)/(*)", "TTHUCHI", "NAME", "NGAY", d5);
                    });
                }
                catch (InvalidOperationException ex)
                {
                    err1Star = ex.Message;
                }

                string err5Star = null;
                try
                {
                    GenWithTemplate(db, "SP5B(yy)/(*****)", "TTHUCHI", d5);
                }
                catch (InvalidOperationException ex)
                {
                    err5Star = ex.Message;
                }

                int rollbackCount = BookingCount(db, "SELECT COUNT(*) FROM TTHUCHI WHERE ID = @I", "@I", dummyRollbackId);
                if (rollbackCount > 0)
                    createdVoucherIds.Add(dummyRollbackId);

                Check("Số phiếu B.6-5: hết chỗ (9 với 1 sao và 99999 với 5 sao) báo đúng lỗi và hủy giao dịch không lưu phiếu",
                    err1Star == "Đã hết số của mẫu SP5A(yy)/(*), đổi mẫu có nhiều chữ số hơn"
                    && err5Star == "Đã hết số của mẫu SP5B(yy)/(*****), đổi mẫu có nhiều chữ số hơn"
                    && rollbackCount == 0,
                    SingleLine("err1=" + err1Star + ", err5=" + err5Star + ", rbCount=" + rollbackCount));
            }
            finally
            {
                foreach (string id in createdVoucherIds)
                    BookingExec(db, "DELETE FROM TTHUCHI WHERE ID = @I", "@I", id);
            }
        }

        // ------------------------------------------------------------------ B.6-7 (mọi chứng từ B.3 + thiếu/rỗng NOTEMPLATE + reserved)

        private static void SoPhieuAllDocumentsTests(string db)
        {
            var snapshots = new List<TemplateRowSnapshot>();
            var cleanupRepairIds = new List<string>();
            DateTime testDate = new DateTime(2093, 4, 15);
            var numRepo = new DocumentNumberRepository(db);

            try
            {
                // Chụp toàn bộ dòng NOTEMPLATE có lưu DB trước khi sửa để hoàn lại nguyên vẹn trong finally.
                foreach (DocumentNumberEntry entry in DocumentNumberCatalog.All)
                {
                    if (entry.Storage == DocumentNumberStorage.None)
                        continue;
                    string tbl = entry.Storage == DocumentNumberStorage.TableDesc ? "STABLEDESC" : "SFORM";
                    snapshots.Add(SnapshotTemplateRow(db, tbl, entry.StorageKey));
                }

                // 1. Đổi NOTEMPLATE từng chứng từ B.3 rồi sinh số qua chính repository của chứng từ đó.
                SetTemplateRaw(db, "STABLEDESC", "TBAOGIA", "QBG(yyyy)-(***)");
                string qNum = new QuoteRepository(db).GenerateNumber(testDate);

                SetTemplateRaw(db, "STABLEDESC", "TDATHANG", "QDH(yyyy)-(***)");
                string bNum = new BookingRepository(db).GenerateNumber(testDate);

                SetTemplateRaw(db, "SFORM", "Phiếu thu", "QPT(yyyy)-(***)");
                string ptNum1 = new PhieuThuRepository(db).GenerateNumber(testDate);
                string ptNum2 = new VoucherRepository(db).GenerateNumber(VoucherKind.Income, testDate);

                SetTemplateRaw(db, "SFORM", "Phiếu chi", "QPC(yyyy)-(***)");
                string pcNum1 = new PhieuThuRepository(db).GenerateExpenseNumber(testDate);
                string pcNum2 = new VoucherRepository(db).GenerateNumber(VoucherKind.Expense, testDate);

                SetTemplateRaw(db, "SFORM", "Phiếu thu công nợ", "QCN(yyyy)-(***)");
                string cnNum = new VoucherRepository(db).GenerateDebtReceiptNumber(testDate);

                SetTemplateRaw(db, "SFORM", "Phiếu nhập kho", "QPN(yyyy)-(***)");
                string pnNum = new PurchaseRepository(db).GenerateNumber(testDate);

                SetTemplateRaw(db, "SFORM", "Phiếu xuất kho", "QPX(yyyy)-(***)");
                string pxNum = new StockDocumentRepository(db).GenerateNumber(StockDocumentKind.Export, testDate);

                SetTemplateRaw(db, "SFORM", "Phiếu chuyển kho", "QCK(yyyy)-(***)");
                string ckNum = new StockDocumentRepository(db).GenerateNumber(StockDocumentKind.Transfer, testDate);

                SetTemplateRaw(db, "SFORM", "Phiếu kiểm kê", "QKK(yyyy)-(***)");
                string kkNum = new StockTakeRepository(db).GenerateNumber(testDate);

                SetTemplateRaw(db, "STABLEDESC", "TTANGGIAMDIEM", "QTG(yyyy)-(***)");
                string tgNum = new LoyaltyRepository(db).GenerateNumber(testDate);

                SetTemplateRaw(db, "STABLEDESC", "TTHUONGPHAT", "QTP(yyyy)-(***)");
                string tpNum = new RewardPenaltyRepository(db).GenerateNumber(testDate);

                // RepairNotice: không đọc DB, luôn dùng SC(yy)/(*****) qua bộ sinh chung và lọc STATUS <> DeletedStatus.
                string scActiveId = DbHelper.NewId();
                string scDelId = DbHelper.NewId();
                cleanupRepairIds.Add(scActiveId);
                cleanupRepairIds.Add(scDelId);
                BookingExec(db,
                    "INSERT INTO TSUACHUA (ID, NAME, NGAY, STATUS, USERCREATEDID, TIMECREATED) VALUES (@I, @N, @D, 30, 'selftest_sp', @T)",
                    "@I", scActiveId, "@N", "SC93/00004", "@D", testDate, "@T", DbHelper.Now());
                BookingExec(db,
                    "INSERT INTO TSUACHUA (ID, NAME, NGAY, STATUS, USERCREATEDID, TIMECREATED) VALUES (@I, @N, @D, -30, 'selftest_sp', @T)",
                    "@I", scDelId, "@N", "SC93/00009", "@D", testDate, "@T", DbHelper.Now());
                string scNum = new RepairNoticeRepository(db).GenerateNumber(testDate);

                bool allModifiedOk = qNum == "QBG2093-001"
                    && bNum == "QDH2093-001"
                    && ptNum1 == "QPT2093-001" && ptNum2 == "QPT2093-001"
                    && pcNum1 == "QPC2093-001" && pcNum2 == "QPC2093-001"
                    && cnNum == "QCN2093-001"
                    && pnNum == "QPN2093-001"
                    && pxNum == "QPX2093-001"
                    && ckNum == "QCK2093-001"
                    && kkNum == "QKK2093-001"
                    && tgNum == "QTG2093-001"
                    && tpNum == "QTP2093-001"
                    && scNum == "SC93/00005";

                Check("Số phiếu B.6-7: mọi chứng từ B.3 sinh số theo NOTEMPLATE đã sửa (kể cả SC lọc bản ghi xóa)",
                    allModifiedOk,
                    SingleLine("BG=" + qNum + ", DH=" + bNum + ", PT=" + ptNum1 + ", PC=" + pcNum1 + ", CN=" + cnNum
                        + ", PN=" + pnNum + ", PX=" + pxNum + ", CK=" + ckNum + ", KK=" + kkNum
                        + ", TG=" + tgNum + ", TP=" + tpNum + ", SC=" + scNum));

                // 2. Dòng rỗng NOTEMPLATE hoặc thiếu dòng (STATUS <> 30) → dùng mặc định, không ném lỗi.
                SetTemplateRaw(db, "STABLEDESC", "TDATHANG", null);
                SetTemplateRaw(db, "SFORM", "Phiếu thu", "");
                BookingExec(db, "UPDATE SFORM SET STATUS = 0 WHERE NAME = 'Phiếu kiểm kê' AND STATUS = 30");

                string dhFallback = new BookingRepository(db).GenerateNumber(testDate);
                string ptFallback = new PhieuThuRepository(db).GenerateNumber(testDate);
                string kkFallback = new StockTakeRepository(db).GenerateNumber(testDate);

                // 3. Cơ chế reserved của đoàn đặt hàng: số sau luôn lớn hơn số đã giữ trong cùng lô.
                var reserved = new HashSet<string>(StringComparer.Ordinal) { "DH93/00001", "DH93/00004" };
                string reservedNext = DbHelper.Read(db, conn =>
                    DocumentNumberRepository.GenerateNextIn(
                        conn, null, DocumentNumberKind.Booking, "TDATHANG", "NAME", "NGAY", testDate, reserved));

                // 4. SaveTemplate từ chối mẫu sai và chứng từ không cho sửa (Hóa đơn nhà hàng, Bảng lương).
                bool blockedInvalid = false;
                try { numRepo.SaveTemplate(DocumentNumberKind.Quote, "BG-NO-STAR", "selftest"); }
                catch (InvalidOperationException ex) { blockedInvalid = ex.Message == DocumentNumber.MissingPlaceholderError; }

                bool blockedPayroll = false;
                try { numRepo.SaveTemplate(DocumentNumberKind.Payroll, "BL(yy)/(***)", "selftest"); }
                catch (InvalidOperationException) { blockedPayroll = true; }

                Check("Số phiếu B.6-7: dòng thiếu/rỗng NOTEMPLATE dùng mặc định không lỗi, reserved tăng đúng, chặn lưu mẫu sai",
                    dhFallback == "DH93/00001" && ptFallback == "PT93/00001" && kkFallback == "PKK93/00001"
                    && reservedNext == "DH93/00005" && blockedInvalid && blockedPayroll,
                    SingleLine("dh=" + dhFallback + ", pt=" + ptFallback + ", kk=" + kkFallback + ", res=" + reservedNext));
            }
            finally
            {
                foreach (TemplateRowSnapshot snap in snapshots)
                    RestoreTemplateRow(db, snap);
                foreach (string id in cleanupRepairIds)
                    BookingExec(db, "DELETE FROM TSUACHUA WHERE ID = @I", "@I", id);
            }
        }

        // ------------------------------------------------------------------ Helpers

        private static string InsertTestCashRow(string db, string number, DateTime date)
        {
            string id = DbHelper.NewId();
            BookingExec(db,
                "INSERT INTO TTHUCHI (ID, NAME, NGAY, LOAI, THU, CHI, STATUS, USERCREATEDID, TIMECREATED) " +
                "VALUES (@I, @N, @D, 0, 1000, 0, 30, 'selftest_sp', @T)",
                "@I", id, "@N", number, "@D", date.Date, "@T", DbHelper.Now());
            return id;
        }

        private static string GenWithTemplate(string db, string template, string table, DateTime date)
        {
            return DbHelper.Read(db, conn =>
                DocumentNumberRepository.GenerateNextWithTemplateIn(conn, null, template, table, "NAME", "NGAY", date));
        }

        private static TemplateRowSnapshot SnapshotTemplateRow(string db, string table, string key)
        {
            var snap = new TemplateRowSnapshot { Table = table, Key = key };
            DbHelper.Read(db, conn =>
            {
                DataTable dt = DbHelper.Table(conn, null,
                    "SELECT FIRST 1 ID, NOTEMPLATE, TIMEMODIFIED, USERMODIFIEDID, STATUS FROM " + table +
                    " WHERE NAME = @N AND STATUS = 30",
                    "@N", key);
                if (dt.Rows.Count > 0)
                {
                    snap.Exists = true;
                    snap.Id = DbHelper.Str(dt.Rows[0]["ID"]);
                    snap.NoTemplate = dt.Rows[0]["NOTEMPLATE"] is DBNull ? null : dt.Rows[0]["NOTEMPLATE"];
                    snap.TimeModified = dt.Rows[0]["TIMEMODIFIED"] is DBNull ? null : dt.Rows[0]["TIMEMODIFIED"];
                    snap.UserModifiedId = dt.Rows[0]["USERMODIFIEDID"] is DBNull ? null : dt.Rows[0]["USERMODIFIEDID"];
                    snap.Status = DbHelper.Int(dt.Rows[0]["STATUS"]);
                }
                return 0;
            });
            return snap;
        }

        private static void RestoreTemplateRow(string db, TemplateRowSnapshot snap)
        {
            if (snap == null || !snap.Exists || string.IsNullOrEmpty(snap.Id))
                return;
            BookingExec(db,
                "UPDATE " + snap.Table + " SET NOTEMPLATE = @Tpl, TIMEMODIFIED = @Tm, USERMODIFIEDID = @Um, STATUS = @St WHERE ID = @I",
                "@Tpl", snap.NoTemplate,
                "@Tm", snap.TimeModified,
                "@Um", snap.UserModifiedId,
                "@St", snap.Status,
                "@I", snap.Id);
        }

        private static void SetTemplateRaw(string db, string table, string key, string value)
        {
            BookingExec(db,
                "UPDATE " + table + " SET NOTEMPLATE = @Tpl WHERE NAME = @N AND STATUS = 30",
                "@Tpl", value, "@N", key);
        }
    }
}
