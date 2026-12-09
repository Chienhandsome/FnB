using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows.Forms;
using FastReport;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.UI.Printing;

namespace Kazuko_FnB.UI.Diagnostics
{
    /// <summary>
    /// Selftest cho chức năng bảo vệ bề rộng cột số khi "In danh sách" (docs/specs/in-danh-sach-cot-so.md, C1–C3):
    /// kiểm hàm thuần bằng số, kiểm bề rộng ô thật trên trang FastReport đã Prepare so với bề rộng chữ đo được,
    /// kiểm A4 nằm ngang không gãy giữ nguyên bề rộng cũ, và kiểm cảnh báo + vẫn dựng được khi quá nhiều cột số.
    /// </summary>
    public static partial class SelfTest
    {
        private static void ListPrintNumericTests(string db)
        {
            Dictionary<string, string> tplBefore = SnapshotStemplate(db);
            try
            {
                ListPrintNumeric_TestPureMath();
                ListPrintNumeric_TestC1_A4PortraitAndTemplate80(db);
                ListPrintNumeric_TestC2_A4LandscapeUnchangedAndSumExact(db);
                ListPrintNumeric_TestC3_TooManyNumericColumnsWarningAndStillPrints(db, tplBefore);
            }
            catch (Exception ex)
            {
                Check("InDS-CotSo: ngoại lệ không mong đợi", false, SingleLine(ex.GetType().Name + ": " + ex.Message));
            }
        }

        private static void ListPrintNumeric_TestPureMath()
        {
            // 1. Không cột số nào dưới tối thiểu -> trả nguyên vẹn ComputeProportionalWidths.
            float[] rawNoWrap = { 200f, 150f, 150f };
            bool[] isNumNoWrap = { false, true, true };
            float[] minNoWrap = { 0f, 50f, 60f };
            bool ov1;
            float[] baseProp = ListPrintBuilder.ComputeProportionalWidths(rawNoWrap, 1000f);
            float[] safeNoWrap = ListPrintWidthLayout.ComputeNumericSafeWidths(rawNoWrap, isNumNoWrap, minNoWrap, 26f, 1000f, out ov1);
            bool unchanged = !ov1 && WidthArraysClose(baseProp, safeNoWrap, 0.01f);

            // 2. Có 1 cột số dưới tối thiểu, 1 cột số đã đủ rộng, 2 cột chữ:
            // cột số thiếu nâng lên tối thiểu, cột số đủ giữ nguyên, cột chữ trừ theo tỉ lệ, tổng bằng targetTotalWidth.
            float[] rawAdj = { 300f, 150f, 150f, 50f };
            bool[] isNumAdj = { false, false, true, true };
            float[] minAdj = { 0f, 0f, 80f, 120f };
            bool ov2;
            float[] propAdj = ListPrintBuilder.ComputeProportionalWidths(rawAdj, 650f);
            float[] safeAdj = ListPrintWidthLayout.ComputeNumericSafeWidths(rawAdj, isNumAdj, minAdj, 26f, 650f, out ov2);
            float sumAdj = SumWidths(safeAdj);
            bool adjOk = !ov2
                && Math.Abs(sumAdj - 650f) <= 0.02f
                && safeAdj[3] >= 120f - 0.01f
                && Math.Abs(safeAdj[2] - propAdj[2]) <= 0.02f
                && safeAdj[0] < propAdj[0] && safeAdj[1] < propAdj[1];

            // 3. Quá tải: tổng tối thiểu + sàn cột chữ > bề rộng bảng -> overflow = true, tổng vẫn bằng target.
            float[] rawOv = { 100f, 100f, 100f, 100f };
            bool[] isNumOv = { false, true, true, true };
            float[] minOv = { 0f, 95f, 95f, 95f };
            bool ov3;
            float[] safeOv = ListPrintWidthLayout.ComputeNumericSafeWidths(rawOv, isNumOv, minOv, 25f, 250f, out ov3);
            float sumOv = SumWidths(safeOv);
            bool ovOk = ov3 && Math.Abs(sumOv - 250f) <= 0.02f;

            Check("InDS-CotSo-Pure (C2): hàm thuần chia bề rộng giữ tỉ lệ khi đủ, trừ cột chữ khi thiếu, báo overflow & tổng khớp bề rộng bảng",
                unchanged && adjOk && ovOk,
                SingleLine("unchanged=" + unchanged + ", adj=" + adjOk + " (sum=" + sumAdj.ToString("0.00", CultureInfo.InvariantCulture)
                    + "), ov=" + ovOk + " (sum=" + sumOv.ToString("0.00", CultureInfo.InvariantCulture) + ")"));
        }

        private static void ListPrintNumeric_TestC1_A4PortraitAndTemplate80(string db)
        {
            var repo = new PrintTemplateRepository(db);
            PrintTemplateRecord tplA4P = repo.LoadBaseTemplateByName(ListPrintConstants.TemplateA4Portrait);
            PrintTemplateRecord tpl80 = repo.LoadBaseTemplateByName(ListPrintConstants.Template80);

            bool a4Ok = false;
            string a4Detail = "";
            using (var grid = new DataGridView { AllowUserToAddRows = false })
            {
                grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "c_name", HeaderText = "Tên mặt hàng", Width = 280 });
                for (int i = 1; i <= 6; i++)
                {
                    var col = new DataGridViewTextBoxColumn
                    {
                        Name = "c_num" + i,
                        HeaderText = "Cột tiền " + i,
                        Width = 70
                    };
                    col.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
                    grid.Columns.Add(col);
                }
                grid.Rows.Add("Trà sữa trân châu đường đen đặc biệt",
                    "12.345.678.901", "9.876.543.210", "1.234.567.890",
                    "12.345.678.901", "5.555.555.555", "10.000.000.000");

                var cfg = new ListPrintConfig
                {
                    Title = "Kiểm thử 6 cột tiền A4 đứng",
                    TemplateName = ListPrintConstants.TemplateA4Portrait,
                    IncludeRowNumber = true,
                    SelectedColumns = ListPrintBuilder.CollectColumns(grid)
                };

                Report prepared;
                PrintJobData job;
                bool hasOv;
                string err;
                if (ListPrintBuilder.TryBuildAndPrepare(grid, cfg, tplA4P, new CompanyPrintInfo(), out prepared, out job, out hasOv, out err))
                {
                    using (job)
                    using (prepared)
                    {
                        a4Ok = !hasOv && VerifyPreparedNumericCellsSingleLine(prepared, out a4Detail);
                    }
                }
                else
                {
                    a4Detail = err ?? "prepare failed";
                }
            }

            bool m80Ok = false;
            string m80Detail = "";
            using (var grid = new DataGridView { AllowUserToAddRows = false })
            {
                grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "c_name", HeaderText = "Mặt hàng", Width = 180 });
                for (int i = 1; i <= 3; i++)
                {
                    var col = new DataGridViewTextBoxColumn
                    {
                        Name = "c_num" + i,
                        HeaderText = "Số " + i,
                        Width = 60
                    };
                    col.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
                    grid.Columns.Add(col);
                }
                grid.Rows.Add("Cà phê sữa đá lớn", "12.345.678.901", "9.876.543.210", "1.234.567.890");

                var cfg = new ListPrintConfig
                {
                    Title = "Kiểm thử 3 cột tiền Mẫu 80",
                    TemplateName = ListPrintConstants.Template80,
                    IncludeRowNumber = false,
                    SelectedColumns = ListPrintBuilder.CollectColumns(grid)
                };

                Report prepared;
                PrintJobData job;
                bool hasOv;
                string err;
                if (ListPrintBuilder.TryBuildAndPrepare(grid, cfg, tpl80, new CompanyPrintInfo(), out prepared, out job, out hasOv, out err))
                {
                    using (job)
                    using (prepared)
                    {
                        m80Ok = !hasOv && VerifyPreparedNumericCellsSingleLine(prepared, out m80Detail);
                    }
                }
                else
                {
                    m80Detail = err ?? "prepare failed";
                }
            }

            Check("InDS-CotSo C1: 6 cột số hàng tỷ trên A4 thẳng đứng và 3 cột số trên Mẫu 80 mọi ô số nằm trên một dòng (đo bề rộng thật trên trang đã dựng)",
                a4Ok && m80Ok,
                SingleLine("A4P=" + a4Ok + " (" + a4Detail + "), M80=" + m80Ok + " (" + m80Detail + ")"));
        }

        private static void ListPrintNumeric_TestC2_A4LandscapeUnchangedAndSumExact(string db)
        {
            var repo = new PrintTemplateRepository(db);
            PrintTemplateRecord tplA4L = repo.LoadBaseTemplateByName(ListPrintConstants.TemplateA4Landscape);
            bool ok = false;
            string detail = "";

            using (var grid = new DataGridView { AllowUserToAddRows = false })
            {
                grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "c_code", HeaderText = "Mã", Width = 120 });
                grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "c_name", HeaderText = "Tên hàng", Width = 300 });
                var cQty = new DataGridViewTextBoxColumn { Name = "c_qty", HeaderText = "SL", Width = 100 };
                cQty.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
                grid.Columns.Add(cQty);
                var cPrice = new DataGridViewTextBoxColumn { Name = "c_price", HeaderText = "Đơn giá", Width = 140 };
                cPrice.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
                grid.Columns.Add(cPrice);
                grid.Rows.Add("MH01", "Trà đào", "12", "25.000");

                var cfg = new ListPrintConfig
                {
                    Title = "A4 ngang không gãy",
                    TemplateName = ListPrintConstants.TemplateA4Landscape,
                    IncludeRowNumber = true,
                    SelectedColumns = ListPrintBuilder.CollectColumns(grid)
                };

                Report prepared;
                PrintJobData job;
                bool hasOv;
                string err;
                if (ListPrintBuilder.TryBuildAndPrepare(grid, cfg, tplA4L, new CompanyPrintInfo(), out prepared, out job, out hasOv, out err))
                {
                    using (job)
                    using (prepared)
                    {
                        float titleW;
                        float[] hdrWidths = ExtractHeaderWidthsFromPrepared(prepared, out titleW);
                        // STT cố định như app gốc; các cột lưới chia phần còn lại theo tỉ lệ.
                        float[] gridProp = ListPrintBuilder.ComputeProportionalWidths(
                            new[] { 120f, 300f, 100f, 140f }, titleW - ListPrintWidthLayout.RowNumberRawWidth);
                        var expectedProp = new float[gridProp.Length + 1];
                        expectedProp[0] = ListPrintWidthLayout.RowNumberRawWidth;
                        Array.Copy(gridProp, 0, expectedProp, 1, gridProp.Length);
                        float sum = SumWidths(hdrWidths);
                        bool sumOk = titleW > 500f && Math.Abs(sum - titleW) <= 1.0f;
                        bool sameAsOld = WidthArraysClose(hdrWidths, expectedProp, 0.25f);
                        ok = !hasOv && sumOk && sameAsOld;
                        detail = "titleW=" + titleW.ToString("0.0", CultureInfo.InvariantCulture)
                            + ", sum=" + sum.ToString("0.0", CultureInfo.InvariantCulture) + ", same=" + sameAsOld;
                    }
                }
                else
                {
                    detail = err ?? "prepare failed";
                }
            }

            Check("InDS-CotSo C2: tổng bề rộng cột bằng bề rộng bảng; A4 nằm ngang không gãy giữ nguyên bề rộng cũ",
                ok, SingleLine(detail));
        }

        private static void ListPrintNumeric_TestC3_TooManyNumericColumnsWarningAndStillPrints(
            string db, Dictionary<string, string> tplBefore)
        {
            bool liveWarnVisible = false;
            bool submitWarnRecorded = false;
            int previewCount = 0;
            int pageCount = 0;
            string errDetail = "";

            using (Form host = MakeOffscreenHost())
            using (var grid = new DataGridView { AllowUserToAddRows = false, Dock = DockStyle.Fill })
            {
                grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "c_name", HeaderText = "Tên", Width = 120 });
                for (int i = 1; i <= 8; i++)
                {
                    var col = new DataGridViewTextBoxColumn { Name = "c_n" + i, HeaderText = "T" + i, Width = 80 };
                    col.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
                    grid.Columns.Add(col);
                }
                grid.Rows.Add("Sản phẩm A",
                    "12.345.678.901", "12.345.678.901", "12.345.678.901", "12.345.678.901",
                    "12.345.678.901", "12.345.678.901", "12.345.678.901", "12.345.678.901");

                host.Controls.Add(grid);
                host.Show();
                Application.DoEvents();
                try
                {
                    var cap = new ListPrintCapture();
                    var coordinator = new ListPrintCoordinator();
                    bool printed = coordinator.Print(
                        host,
                        null,
                        db,
                        grid,
                        "Quá nhiều cột số",
                        null,
                        cap,
                        delegate (ListPrintConfigDialog dlg)
                        {
                            return DriveListPrintDialogOffscreen(dlg, delegate (ListPrintConfigDialog d)
                            {
                                d.TemplateComboForTest.SelectedItem = ListPrintConstants.Template80;
                                Application.DoEvents();
                                liveWarnVisible = d.OverflowWarningLabelForTest.Visible
                                    && d.OverflowWarningLabelForTest.Text == ListPrintConstants.TooManyNumericColumnsWarning;
                                d.ShowButtonForTest.PerformClick();
                                Application.DoEvents();
                                submitWarnRecorded = d.LastWarningMessageForTest == ListPrintConstants.TooManyNumericColumnsWarning;
                            });
                        });

                    previewCount = cap.PreviewCount;
                    pageCount = cap.LastPageCount;
                    errDetail = string.Join(";", cap.Errors.ToArray());
                    if (!printed && errDetail.Length == 0)
                        errDetail = "Print returned false";
                }
                finally { host.Close(); }
            }

            Dictionary<string, string> tplAfter = SnapshotStemplate(db);
            bool dbUntouched = SnapshotsEqual(tplBefore, tplAfter);

            Check("InDS-CotSo C3: quá nhiều cột số trên Mẫu 80 hiện đúng cảnh báo ở hộp cấu hình in, vẫn dựng được bản in và không ghi DB",
                liveWarnVisible && submitWarnRecorded && previewCount == 1 && pageCount >= 1 && dbUntouched,
                SingleLine("liveWarn=" + liveWarnVisible + ", submitWarn=" + submitWarnRecorded
                    + ", prev=" + previewCount + ", pages=" + pageCount + ", dbOk=" + dbUntouched
                    + (errDetail.Length > 0 ? ", err=" + errDetail : "")));
        }

        private static bool VerifyPreparedNumericCellsSingleLine(Report prepared, out string detail)
        {
            detail = "";
            if (prepared == null || prepared.PreparedPages == null || prepared.PreparedPages.Count == 0)
            {
                detail = "no prepared pages";
                return false;
            }

            ReportPage page0 = prepared.PreparedPages.GetPage(0);
            if (page0 == null)
            {
                detail = "page0 null";
                return false;
            }

            float titleW = 0f;
            float hdrSum = 0f;
            var summedHdrs = new HashSet<string>(StringComparer.Ordinal);
            var sttColIndices = new HashSet<int>();
            int checkedCells = 0;

            foreach (Base obj in page0.AllObjects)
            {
                var tb = obj as ReportTitleBand;
                if (tb != null && titleW <= 0f)
                    titleW = tb.Width;
                var txt = obj as TextObject;
                if (txt != null && !string.IsNullOrEmpty(txt.Name) && txt.Name.StartsWith("ListHdr_", StringComparison.Ordinal))
                {
                    if (summedHdrs.Add(txt.Name))
                        hdrSum += txt.Width;
                    if (string.Equals((txt.Text ?? "").Trim(), ListPrintConstants.RowNumberColumnHeader, StringComparison.OrdinalIgnoreCase))
                    {
                        int colIdx;
                        if (int.TryParse(txt.Name.Substring("ListHdr_".Length), NumberStyles.Integer, CultureInfo.InvariantCulture, out colIdx))
                            sttColIndices.Add(colIdx);
                    }
                }
            }

            foreach (Base obj in page0.AllObjects)
            {
                var txt = obj as TextObject;
                if (txt == null || string.IsNullOrEmpty(txt.Name) || !txt.Name.StartsWith("ListCell_", StringComparison.Ordinal))
                    continue;
                int colIdx;
                if (!int.TryParse(txt.Name.Substring("ListCell_".Length), NumberStyles.Integer, CultureInfo.InvariantCulture, out colIdx))
                    continue;

                bool isNumericCell = txt.HorzAlign == HorzAlign.Right || sttColIndices.Contains(colIdx);
                if (!isNumericCell || string.IsNullOrEmpty(txt.Text))
                    continue;

                checkedCells++;
                float fontPt = txt.Font != null ? txt.Font.Size : 8.5f;
                float measured = txt.Font != null
                    ? ListPrintWidthLayout.MeasureTextWidthPx(txt.Text, txt.Font.Name, fontPt, txt.Font.Style)
                    : ListPrintWidthLayout.MeasureTextWidthPx(txt.Text, fontPt);
                float required = measured + ListPrintWidthLayout.FastReportCellHorizontalPaddingPx;
                if (txt.Width < required)
                {
                    detail = txt.Name + " w=" + txt.Width.ToString("0.0", CultureInfo.InvariantCulture)
                        + " < req=" + required.ToString("0.0", CultureInfo.InvariantCulture)
                        + " (pt=" + fontPt.ToString("0.0", CultureInfo.InvariantCulture) + ", text=" + txt.Text + ")";
                    return false;
                }
            }

            bool sumOk = titleW > 50f && Math.Abs(hdrSum - titleW) <= 1.0f;
            detail = "cells=" + checkedCells + ", hdrSum=" + hdrSum.ToString("0.0", CultureInfo.InvariantCulture)
                + "/" + titleW.ToString("0.0", CultureInfo.InvariantCulture);
            return checkedCells > 0 && sumOk;
        }

        private static float[] ExtractHeaderWidthsFromPrepared(Report prepared, out float titleWidth)
        {
            titleWidth = 0f;
            var byIdx = new SortedDictionary<int, float>();
            if (prepared != null && prepared.PreparedPages != null && prepared.PreparedPages.Count > 0)
            {
                ReportPage page0 = prepared.PreparedPages.GetPage(0);
                if (page0 != null)
                {
                    foreach (Base obj in page0.AllObjects)
                    {
                        var tb = obj as ReportTitleBand;
                        if (tb != null && titleWidth <= 0f)
                            titleWidth = tb.Width;
                        var txt = obj as TextObject;
                        if (txt != null && !string.IsNullOrEmpty(txt.Name) && txt.Name.StartsWith("ListHdr_", StringComparison.Ordinal))
                        {
                            int idx;
                            if (int.TryParse(txt.Name.Substring("ListHdr_".Length), NumberStyles.Integer, CultureInfo.InvariantCulture, out idx)
                                && !byIdx.ContainsKey(idx))
                            {
                                byIdx[idx] = txt.Width;
                            }
                        }
                    }
                }
            }
            var list = new List<float>(byIdx.Values);
            return list.ToArray();
        }

        private static float SumWidths(float[] arr)
        {
            float sum = 0f;
            if (arr == null) return 0f;
            for (int i = 0; i < arr.Length; i++)
                sum += arr[i];
            return sum;
        }

        private static bool WidthArraysClose(float[] a, float[] b, float tolerance)
        {
            if (a == null || b == null || a.Length != b.Length)
                return false;
            for (int i = 0; i < a.Length; i++)
            {
                if (Math.Abs(a[i] - b[i]) > tolerance)
                    return false;
            }
            return true;
        }
    }
}
