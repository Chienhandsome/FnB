using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Windows.Forms;
using FirebirdSql.Data.FirebirdClient;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Controls;

namespace Kazuko_FnB.UI.Diagnostics
{
    /// <summary>
    /// Selftest cho phiếu hddt-kzpos-c (docs/specs/hddt-appfood-kzpos/index.md §2.6, AC6):
    /// 4 ô tổng trên Danh sách HĐĐT (chỉ cộng dòng Thành công, không cộng Đã bị thay thế/Lỗi/Chưa xuất,
    /// lấy từ Record đã lưu với số lẻ decimal), đổi bộ lọc trạng thái/ô tìm/cửa hàng cập nhật nhãn thật,
    /// xuất Excel lưới đang lọc và lưới rỗng qua GridExcelExporter, bố cục 1 hàng và 5 bảng màu.
    /// </summary>
    public static partial class SelfTest
    {
        private static void HddtKzposCTests(string sourceDb)
        {
            string tempDir = Path.Combine(Path.GetTempPath(), "kazuko-hddt-kzpos-c-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tempDir);
            ThemeTokens oldTheme = ThemeManager.Current;
            try
            {
                HddtKzposCCalculatorTest();
                HddtKzposCUiAndExcelTests(sourceDb, tempDir);
            }
            catch (Exception ex)
            {
                Check("hddt-kzpos-c selftest không văng lỗi", false, SingleLine(ex.Message));
            }
            finally
            {
                ThemeManager.Apply(oldTheme);
                try
                {
                    FbConnection.ClearAllPools();
                    if (Directory.Exists(tempDir))
                        Directory.Delete(tempDir, true);
                }
                catch
                {
                }
            }
        }

        private static void HddtKzposCCalculatorTest()
        {
            var rows = new List<EInvoiceListRow>
            {
                HddtKzposCMakeRow("B1", 999999m, EInvoiceStatus.Succeeded, 46296.2963m, 3703.7037m, 50000m),
                HddtKzposCMakeRow("B2", 108000m, EInvoiceStatus.Succeeded, 100000m, 8000m, 108000m),
                HddtKzposCMakeRow("B3", 220000m, EInvoiceStatus.Replaced, 200000m, 20000m, 220000m),
                HddtKzposCMakeRow("B4", 33000m, EInvoiceStatus.Failed, 30000m, 3000m, 33000m),
                HddtKzposCMakeRow("B5", 10800m, EInvoiceStatus.Sending, 10000m, 800m, 10800m),
                HddtKzposCMakeRow("B6", 10800m, EInvoiceStatus.Unknown, 10000m, 800m, 10800m),
                HddtKzposCMakeRow("B7", 10800m, EInvoiceStatus.Created, 10000m, 800m, 10800m),
                HddtKzposCMakeRow("B8", 10800m, EInvoiceStatus.Rejected, 10000m, 800m, 10800m),
                HddtKzposCMakeRow("B9", 10800m, EInvoiceStatus.Abandoned, 10000m, 800m, 10800m),
                new EInvoiceListRow
                {
                    Bill = new EInvoiceBillSummary { Id = "B10", BillNumber = "HD10", TongCong = 75000m },
                    Record = null
                }
            };

            EInvoiceListSummary s = EInvoiceListSummaryCalculator.Calculate(rows);
            bool exactOk = s.IssuedBillCount == 2
                && s.Subtotal == 146296.2963m
                && s.TaxAmount == 11703.7037m
                && s.Total == 158000m;
            bool fmtOk = EInvoiceListSummaryCalculator.FormatCount(s.IssuedBillCount) == "2"
                && EInvoiceListSummaryCalculator.FormatMoney(s.Subtotal) == "146,296.2963"
                && EInvoiceListSummaryCalculator.FormatMoney(s.Total) == "158,000"
                && EInvoiceListSummaryCalculator.FormatMoney(s.TaxAmount) == "11,703.7037";

            Check("hddt-kzpos-c AC6 (tính tổng thuần): cộng đúng 2 dòng Thành công số lẻ từ Record, bỏ qua Replaced/Lỗi/Chưa xuất",
                exactOk && fmtOk,
                "cnt=" + s.IssuedBillCount + ", sub=" + s.Subtotal + ", tax=" + s.TaxAmount + ", tot=" + s.Total);

            // Kiểm biên: danh sách rỗng/null và đếm bill khác nhau khi trùng BillId.
            EInvoiceListSummary empty = EInvoiceListSummaryCalculator.Calculate(null);
            EInvoiceListSummary dup = EInvoiceListSummaryCalculator.Calculate(new[]
            {
                HddtKzposCMakeRow("SAME", 50000m, EInvoiceStatus.Succeeded, 40000m, 4000m, 44000m),
                HddtKzposCMakeRow("SAME", 50000m, EInvoiceStatus.Succeeded, 10000m, 1000m, 11000m)
            });
            Check("hddt-kzpos-c AC6 (biên): danh sách rỗng trả 0; Số bill có HĐĐT đếm bill khác nhau",
                empty.IssuedBillCount == 0 && empty.Subtotal == 0m && empty.Total == 0m && empty.TaxAmount == 0m
                && dup.IssuedBillCount == 1,
                "emptyCnt=" + empty.IssuedBillCount + ", dupCnt=" + dup.IssuedBillCount);
        }

        private static EInvoiceListRow HddtKzposCMakeRow(
            string billId,
            decimal billTotal,
            EInvoiceStatus status,
            decimal subtotal,
            decimal tax,
            decimal total)
        {
            return new EInvoiceListRow
            {
                Bill = new EInvoiceBillSummary { Id = billId, BillNumber = "HD-" + billId, TongCong = billTotal },
                Record = new EInvoiceRecord
                {
                    Id = "REC-" + billId,
                    BillId = billId,
                    Status = status,
                    Subtotal = subtotal,
                    TaxAmount = tax,
                    Total = total
                }
            };
        }

        private static void HddtKzposCUiAndExcelTests(string sourceDb, string tempDir)
        {
            string tempDb = Path.Combine(tempDir, "MAIN_C.FDB");
            File.Copy(sourceDb, tempDb, true);

            DateTime sampleDay = new DateTime(2002, 5, 10);
            string storeA = "ST-HDDTC-A";
            string storeB = "ST-HDDTC-B";
            HddtKzposCSeedData(tempDb, sampleDay, storeA, storeB);

            var session = new UserSession
            {
                UserId = "selftest-c-admin",
                UserName = "admin_c",
                DisplayName = "Admin C",
                IsAdmin = true,
                DatabasePath = tempDb,
                Stores = new List<StoreRecord>
                {
                    new StoreRecord { Id = storeA, Name = "Cửa hàng A" },
                    new StoreRecord { Id = storeB, Name = "Cửa hàng B" }
                },
                Permissions = new FunctionPermissions(true)
            };

            string xlsPath = Path.Combine(tempDir, "export-hddt-c.xls");
            using (var host = new Form
            {
                StartPosition = FormStartPosition.Manual,
                ShowInTaskbar = false,
                Location = new Point(-20000, -20000),
                ClientSize = new Size(1340, 720)
            })
            {
                var view = new EInvoiceListView(session) { Dock = DockStyle.Fill };
                host.Controls.Add(view);
                host.Show();
                Application.DoEvents();
                try
                {
                    view.ToDateBoxForTest.Value = sampleDay;
                    view.FromDateBoxForTest.Value = sampleDay;
                    Application.DoEvents();

                    // Kiểm nhãn tiêu đề + số tổng thực tế trên 4 ô tổng khi hiện đủ 5 dòng (2 Thành công, 1 Đã bị thay thế, 1 Lỗi, 1 Chưa xuất).
                    Label[] caps = view.SummaryCaptionLabelsForTest;
                    bool captionsOk = caps.Length == 4
                        && caps[0].Text == "Số bill có HĐĐT"
                        && caps[1].Text == "Tiền hàng trước thuế"
                        && caps[2].Text == "Tổng tiền có thuế"
                        && caps[3].Text == "Tổng thuế";

                    bool allTotalsOk = view.GridForTest.Rows.Count == 5
                        && view.IssuedCountValueLabelForTest.Text == "2"
                        && view.SubtotalValueLabelForTest.Text == "146,296.2963"
                        && view.TotalValueLabelForTest.Text == "158,000"
                        && view.TaxValueLabelForTest.Text == "11,703.7037";

                    Check("hddt-kzpos-c AC6 (nhãn thật trên EInvoiceListView): đủ 4 ô tổng và khớp tổng dòng Thành công, không cộng Replaced/Lỗi/Chưa xuất",
                        captionsOk && allTotalsOk,
                        "rows=" + view.GridForTest.Rows.Count + ", vals=" + view.IssuedCountValueLabelForTest.Text
                        + "/" + view.SubtotalValueLabelForTest.Text + "/" + view.TotalValueLabelForTest.Text
                        + "/" + view.TaxValueLabelForTest.Text);

                    // Đổi bộ lọc trạng thái sang Đã bị thay thế -> 4 ô tổng đều về 0.
                    bool selReplaced = HddtKzposCSelectComboText(view.StatusComboForTest, EInvoiceStatusText.Of(EInvoiceStatus.Replaced));
                    Application.DoEvents();
                    bool replacedZeroOk = selReplaced
                        && view.GridForTest.Rows.Count == 1
                        && view.IssuedCountValueLabelForTest.Text == "0"
                        && view.SubtotalValueLabelForTest.Text == "0"
                        && view.TotalValueLabelForTest.Text == "0"
                        && view.TaxValueLabelForTest.Text == "0";

                    // Đổi bộ lọc trạng thái sang Thành công -> 2 dòng, tổng khớp 2 dòng Thành công.
                    bool selSucceeded = HddtKzposCSelectComboText(view.StatusComboForTest, EInvoiceStatusText.Of(EInvoiceStatus.Succeeded));
                    Application.DoEvents();
                    bool succeededOk = selSucceeded
                        && view.GridForTest.Rows.Count == 2
                        && view.IssuedCountValueLabelForTest.Text == "2"
                        && view.SubtotalValueLabelForTest.Text == "146,296.2963"
                        && view.TotalValueLabelForTest.Text == "158,000"
                        && view.TaxValueLabelForTest.Text == "11,703.7037";

                    // Gõ ô tìm "Alpha" trên InputBox thật -> còn 1 dòng 9100001, 4 ô tổng đổi theo.
                    view.SearchBoxForTest.Text = "Alpha";
                    Application.DoEvents();
                    bool searchOk = view.GridForTest.Rows.Count == 1
                        && view.IssuedCountValueLabelForTest.Text == "1"
                        && view.SubtotalValueLabelForTest.Text == "46,296.2963"
                        && view.TotalValueLabelForTest.Text == "50,000"
                        && view.TaxValueLabelForTest.Text == "3,703.7037";

                    // Xóa ô tìm, về trạng thái Tất cả, lọc Cửa hàng B -> còn 1 dòng 9100002, 4 ô tổng đổi theo.
                    view.SearchBoxForTest.Text = "";
                    HddtKzposCSelectComboText(view.StatusComboForTest, "Tất cả");
                    bool selStoreB = HddtKzposCSelectStore(view.StoreComboForTest, storeB);
                    Application.DoEvents();
                    bool storeOk = selStoreB
                        && view.GridForTest.Rows.Count == 1
                        && view.IssuedCountValueLabelForTest.Text == "1"
                        && view.SubtotalValueLabelForTest.Text == "100,000"
                        && view.TotalValueLabelForTest.Text == "108,000"
                        && view.TaxValueLabelForTest.Text == "8,000";

                    Check("hddt-kzpos-c AC6 (đổi bộ lọc thật): đổi Trạng thái, ô Tìm và Cửa hàng cập nhật 4 nhãn tổng đúng ngay",
                        replacedZeroOk && succeededOk && searchOk && storeOk,
                        "rep=" + replacedZeroOk + ", ok=" + succeededOk + ", find=" + searchOk + ", store=" + storeOk);

                    // Xuất Excel lưới đang lọc (chọn Tất cả cửa hàng + trạng thái Thành công -> 2 dòng).
                    HddtKzposCSelectStore(view.StoreComboForTest, "");
                    HddtKzposCSelectComboText(view.StatusComboForTest, EInvoiceStatusText.Of(EInvoiceStatus.Succeeded));
                    Application.DoEvents();

                    var rec = new GridExportOutputRecorder { NextSavePath = xlsPath, ConfirmOpenResult = false };
                    view.GridExportOutputForTest = rec;
                    view.ExportExcelButtonForTest.PerformClick();
                    Application.DoEvents();

                    XlsSheetSnapshot snap = File.Exists(xlsPath) ? ReadFirstXlsSheet(xlsPath) : null;
                    bool fileNameOk = rec.LastDefaultFileName != null
                        && rec.LastDefaultFileName.IndexOf("HDDT", StringComparison.Ordinal) >= 0
                        && rec.LastDefaultFileName.IndexOf("20020510", StringComparison.Ordinal) >= 0;
                    bool excelFilteredOk = rec.PromptSaveCount == 1
                        && fileNameOk
                        && snap != null
                        && HeadersMatch(snap, VisibleGridHeaders(view.GridForTest))
                        && snap.RowCount == CountVisibleGridRows(view.GridForTest) + 1
                        && snap.RowCount == 3
                        && XlsSheetContainsSubstring(snap, "9100001")
                        && XlsSheetContainsSubstring(snap, "9100002")
                        && !XlsSheetContainsSubstring(snap, "9100003")
                        && !XlsSheetContainsSubstring(snap, "9100005");

                    Check("hddt-kzpos-c §2.6 Xuất Excel: xuất đúng số dòng lưới đang lọc, tên file có HDDT và khoảng ngày",
                        excelFilteredOk,
                        "name=" + SingleLine(rec.LastDefaultFileName) + ", rows=" + (snap == null ? -1 : snap.RowCount));

                    // Lưới rỗng bấm Xuất Excel -> báo nhẹ, không mở hộp lưu, không văng.
                    view.SearchBoxForTest.Text = "KHONG-TON-TAI-HDDT-C";
                    Application.DoEvents();
                    var recEmpty = new GridExportOutputRecorder { NextSavePath = xlsPath, ConfirmOpenResult = false };
                    view.GridExportOutputForTest = recEmpty;
                    int msgBeforeEmpty = Msg.CallsForTest;
                    view.ExportExcelButtonForTest.PerformClick();
                    Application.DoEvents();
                    bool emptyExcelOk = view.GridForTest.Rows.Count == 0
                        && recEmpty.PromptSaveCount == 0
                        && Msg.CallsForTest == msgBeforeEmpty + 1
                        && !string.IsNullOrWhiteSpace(view.LastMessageForTest);
                    Check("hddt-kzpos-c §2.6 Xuất Excel rỗng: báo nhẹ, không mở hộp lưu file và không văng",
                        emptyExcelOk,
                        "prompt=" + recEmpty.PromptSaveCount + ", msg=" + SingleLine(view.LastMessageForTest));

                    // Bố cục gọn 1 hàng không chồng lấn, không AutoScroll cả màn, và 5 bảng màu.
                    view.SearchBoxForTest.Text = "";
                    HddtKzposCSelectComboText(view.StatusComboForTest, "Tất cả");
                    Application.DoEvents();
                    CardPanel[] cards = view.SummaryCardsForTest;
                    bool layoutOk = !view.AutoScroll && view.GridForTest.Height > 100 && cards.Length == 4;
                    for (int i = 0; layoutOk && i < cards.Length; i++)
                    {
                        if (!cards[i].Visible || cards[i].Width <= 0 || cards[i].Height <= 0)
                            layoutOk = false;
                        if (i > 0 && (cards[i].Top != cards[0].Top || cards[i].Left < cards[i - 1].Right))
                            layoutOk = false;
                    }

                    bool themesOk = true;
                    foreach (ThemeTokens t in BuiltInThemes.All())
                    {
                        ThemeManager.Apply(t);
                        Application.DoEvents();
                        if (view.ExportExcelButtonForTest.FillColor != t.RoleExcel
                            || view.SummaryStripForTest.BackColor != t.Background
                            || cards[0].CardColor != t.Surface
                            || cards[2].CardColor != Draw.Mix(t.Surface, t.Primary, 0.08f)
                            || view.TotalValueLabelForTest.ForeColor != t.Primary
                            || view.IssuedCountValueLabelForTest.ForeColor != t.Text)
                        {
                            themesOk = false;
                            break;
                        }
                    }
                    Check("hddt-kzpos-c bố cục & 5 bảng màu: 4 ô tổng nằm gọn 1 hàng không chồng, không cuộn cả màn, đổi màu đúng 5 theme",
                        layoutOk && themesOk,
                        "layout=" + layoutOk + ", themes=" + themesOk + ", gridH=" + view.GridForTest.Height);
                }
                finally
                {
                    view.GridExportOutputForTest = null;
                    host.Close();
                    SafeDeleteFile(xlsPath);
                }
            }
        }

        private static void HddtKzposCSeedData(string mainDbPath, DateTime sampleDay, string storeA, string storeB)
        {
            DbHelper.InTransaction(mainDbPath, (conn, tx) =>
            {
                DbHelper.Exec(conn, tx, "INSERT INTO DCUAHANG (ID, NAME, STATUS, USERCREATEDID) VALUES (@I, @N, 30, 'selftest-c')", "@I", storeA, "@N", "Cửa hàng A");
                DbHelper.Exec(conn, tx, "INSERT INTO DCUAHANG (ID, NAME, STATUS, USERCREATEDID) VALUES (@I, @N, 30, 'selftest-c')", "@I", storeB, "@N", "Cửa hàng B");
                HddtKzposCInsertBill(conn, tx, "B-C01", 9100001, sampleDay.AddHours(9), storeA, 50000m);
                HddtKzposCInsertBill(conn, tx, "B-C02", 9100002, sampleDay.AddHours(10), storeB, 108000m);
                HddtKzposCInsertBill(conn, tx, "B-C03", 9100003, sampleDay.AddHours(11), storeA, 220000m);
                HddtKzposCInsertBill(conn, tx, "B-C04", 9100004, sampleDay.AddHours(12), storeA, 33000m);
                HddtKzposCInsertBill(conn, tx, "B-C05", 9100005, sampleDay.AddHours(13), storeA, 75000m);
            });

            var repo = new EInvoiceRepository(EInvoiceStore.EnsureCreated(mainDbPath));
            // Bill 1 từng có HĐ cũ Đã bị thay thế (990.000) và HĐ thay thế Thành công số lẻ 46.296,2963.
            HddtKzposCInsertRec(repo, "R-C01-OLD", "B-C01", "9100001", sampleDay.AddHours(9), storeA, 1, "0000001", EInvoiceStatus.Replaced, 900000m, 90000m, 990000m, "Cty Alpha", null, null);
            HddtKzposCInsertRec(repo, "R-C01-NEW", "B-C01", "9100001", sampleDay.AddHours(9).AddMinutes(5), storeA, 2, "0000002", EInvoiceStatus.Succeeded, 46296.2963m, 3703.7037m, 50000m, "Cty Alpha", "R-C01-OLD", null);
            // Bill 2 Thành công (cửa hàng B); Bill 3 Đã bị thay thế; Bill 4 Lỗi; Bill 5 chưa xuất.
            HddtKzposCInsertRec(repo, "R-C02", "B-C02", "9100002", sampleDay.AddHours(10), storeB, 1, "0000003", EInvoiceStatus.Succeeded, 100000m, 8000m, 108000m, "Cty Beta", null, null);
            HddtKzposCInsertRec(repo, "R-C03", "B-C03", "9100003", sampleDay.AddHours(11), storeA, 1, "0000004", EInvoiceStatus.Replaced, 200000m, 20000m, 220000m, "Cty Cu", null, null);
            HddtKzposCInsertRec(repo, "R-C04", "B-C04", "9100004", sampleDay.AddHours(12), storeA, 1, null, EInvoiceStatus.Failed, 30000m, 3000m, 33000m, "Cty Loi", null, "Lỗi kết nối mẫu");
        }

        private static void HddtKzposCInsertRec(
            EInvoiceRepository repo,
            string id,
            string billId,
            string billNo,
            DateTime time,
            string storeId,
            int attempt,
            string invoiceNo,
            EInvoiceStatus status,
            decimal subtotal,
            decimal tax,
            decimal total,
            string company,
            string replacesId,
            string error)
        {
            repo.InsertRecord(new EInvoiceRecord
            {
                Id = id,
                BillId = billId,
                BillNumber = billNo,
                BillDate = time,
                StoreId = storeId,
                ProviderCode = SimulatedEInvoiceProvider.ProviderCode,
                DedupKey = "K-" + id,
                Attempt = attempt,
                Symbol = "1C26MGL",
                TemplateCode = "1",
                InvoiceNumber = invoiceNo,
                TaxAuthorityCode = string.IsNullOrEmpty(invoiceNo) ? null : "CQT-" + invoiceNo,
                Status = status,
                Subtotal = subtotal,
                TaxAmount = tax,
                Total = total,
                TaxCode = "8",
                Buyer = new EInvoiceBuyer { IsWalkIn = false, CompanyName = company },
                ReplacesId = replacesId,
                LastError = error,
                CreatedBy = "admin_c",
                CreatedAt = time
            });
        }

        private static void HddtKzposCInsertBill(FbConnection conn, FbTransaction tx, string id, int billNo, DateTime date, string storeId, decimal total)
        {
            string billText = billNo.ToString(CultureInfo.InvariantCulture);
            DbHelper.Exec(conn, tx,
                "INSERT INTO TDONHANG (ID, NAME, SOHD, LOAI, STATUS, DATHANHTOAN, NGAY, GIOTHANHTOAN, TONGCONG, TIENMAT, DCUAHANGID, USERCREATEDID, TIMECREATED) " +
                "VALUES (@I, @N, @S, 0, 30, 30, @D, @D, @T, @T, @ST, 'selftest-c', @D)",
                "@I", id, "@N", billText, "@S", billNo, "@D", date, "@T", total, "@ST", storeId);
        }

        private static bool HddtKzposCSelectComboText(ComboBox combo, string text)
        {
            for (int i = 0; i < combo.Items.Count; i++)
            {
                if (string.Equals(combo.Items[i].ToString(), text, StringComparison.Ordinal))
                {
                    combo.SelectedIndex = i;
                    return true;
                }
            }
            return false;
        }

        private static bool HddtKzposCSelectStore(ComboBox combo, string storeId)
        {
            for (int i = 0; i < combo.Items.Count; i++)
            {
                var li = combo.Items[i] as LookupItem;
                string itemId = li != null ? li.Id : (combo.Items[i] is StoreRecord ? ((StoreRecord)combo.Items[i]).Id : null);
                if (itemId != null && string.Equals(itemId, storeId ?? "", StringComparison.OrdinalIgnoreCase))
                {
                    combo.SelectedIndex = i;
                    return true;
                }
            }
            return false;
        }
    }
}
