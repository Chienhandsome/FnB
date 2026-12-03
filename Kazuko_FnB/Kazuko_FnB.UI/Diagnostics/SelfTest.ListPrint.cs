using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows.Forms;
using FastReport;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.UI.Printing;

namespace Kazuko_FnB.UI.Diagnostics
{
    /// <summary>
    /// Selftest chức năng "In danh sách" đợt 1 (docs/specs/in-danh-sach.md, docs/specs/in-dot-2.md §4.3 + mục 5 ký tự đặc biệt).
    /// Tự tạo dữ liệu mẫu trên bản sao CSDL và dọn sạch sau khi chạy; kiểm chữ thật trên trang đã dựng qua
    /// <see cref="FastReportEngine.ExtractPreparedPageTexts"/>.
    /// </summary>
    public static partial class SelfTest
    {
        private static void ListPrintTests(string db)
        {
            UserSession savedSession = AppSession.Current;
            var adminSession = new UserSession
            {
                UserId = "selftest_ids",
                UserName = "selftest_ids",
                DisplayName = "Selftest In Danh Sách",
                IsAdmin = true,
                DatabasePath = db,
                Permissions = new FunctionPermissions(true)
            };
            AppSession.Current = adminSession;

            ListPrintFixture fx = null;
            try
            {
                fx = CreateListPrintFixture(db);
                string productCatId = new CatalogRepository(db).FindIdByTable("DMATHANG");
                Dictionary<string, string> tplBefore = SnapshotStemplate(db);
                string countsBefore = SnapshotP3aDbState(db);

                ListPrint_Test1_DialogDefaultsAndWiring(db, productCatId);
                ListPrint_Test2_UncheckColumnNoSttBoolAndSkipCols(db, productCatId);
                ListPrint_Test3_FilteredOrderFormattingAlignmentAndWidths(db, productCatId);
                ListPrint_Test4_NoBuyPricePermissionBlocked(db, adminSession, productCatId);
                ListPrint_Test5_AllThreeTemplatesAndMissingTemplate(db, productCatId, tplBefore, countsBefore);
                ListPrint_Test6_SpecialCharsLiteral(db, productCatId);
            }
            catch (Exception ex)
            {
                Check("InDS: ngoại lệ không mong đợi", false, SingleLine(ex.GetType().Name + ": " + ex.Message));
            }
            finally
            {
                CleanupListPrintFixture(db, fx);
                AppSession.Current = savedSession;
            }
        }

        // Tiêu chí 1 (§4.3 #1): Hộp mở với tiêu đề "Mặt hàng", 3 mẫu, mọi cột đang hiện được tích, STT mặc định tích,
        // khung cột cuộn dọc không cuộn ngang, bỏ tích hết báo và không dựng; nối cả nút In và menu chuột phải.
        private static void ListPrint_Test1_DialogDefaultsAndWiring(string db, string productCatId)
        {
            using (Form host = MakeOffscreenHost())
            {
                var view = new CatalogView(db, productCatId, "Danh mục mặt hàng") { Dock = DockStyle.Fill };
                host.Controls.Add(view);
                host.Show();
                Application.DoEvents();
                try
                {
                    List<string> expectedHeaders = VisibleGridHeaders(view.GridForTest);
                    var cap = new ListPrintCapture();
                    view.ListPrintOutputForTest = cap;

                    bool titleOk = false, templatesOk = false, colsOk = false, sttOk = false, noHScroll = false, emptyBlocked = false;
                    int openCount = 0;

                    view.ListPrintDialogOpenerForTest = delegate (ListPrintConfigDialog dlg)
                    {
                        openCount++;
                        return DriveListPrintDialogOffscreen(dlg, delegate (ListPrintConfigDialog d)
                        {
                            titleOk = d.Text == ListPrintConstants.DialogTitle && d.TitleBoxForTest.Text == "Mặt hàng";
                            templatesOk = d.TemplateComboForTest.Items.Count == 3
                                && Convert.ToString(d.TemplateComboForTest.Items[0]) == "Mẫu 80"
                                && Convert.ToString(d.TemplateComboForTest.Items[1]) == "Mẫu A4 nằm ngang"
                                && Convert.ToString(d.TemplateComboForTest.Items[2]) == "Mẫu A4 thẳng đứng";
                            colsOk = d.ColumnCheckBoxesForTest.Count == expectedHeaders.Count;
                            for (int i = 0; colsOk && i < expectedHeaders.Count; i++)
                                colsOk = d.ColumnCheckBoxesForTest[i].Text == expectedHeaders[i] && d.ColumnCheckBoxesForTest[i].Checked;
                            sttOk = d.IncludeRowNumberCheckBoxForTest.Checked;
                            noHScroll = !d.ColumnScrollPanelForTest.HorizontalScroll.Visible;

                            for (int i = 0; i < d.ColumnCheckBoxesForTest.Count; i++)
                                d.ColumnCheckBoxesForTest[i].Checked = false;
                            d.ShowButtonForTest.PerformClick();
                            Application.DoEvents();
                            emptyBlocked = d.Visible && d.DialogResult != DialogResult.OK && d.Result == null
                                && d.LastValidationMessageForTest == ListPrintConstants.NoColumnSelectedMessage;
                            d.CloseButtonForTest.PerformClick();
                        });
                    };

                    view.PrintButtonForTest.PerformClick();
                    Application.DoEvents();

                    ToolStripMenuItem printMenuItem = FindMenuItemByText(view.ProductGridMenuForTest, "In danh sách");
                    if (printMenuItem != null)
                        printMenuItem.PerformClick();
                    Application.DoEvents();

                    bool ok = openCount == 2 && titleOk && templatesOk && colsOk && sttOk && noHScroll
                        && emptyBlocked && cap.PreviewCount == 0;
                    Check("InDS-1 (§4.3 #1): hộp Cấu hình trang in mở từ nút In & menu chuột phải với tiêu đề Mặt hàng, 3 mẫu, đủ cột tích sẵn, không cuộn ngang, bỏ tích hết bị chặn",
                        ok, SingleLine("opens=" + openCount + ", title=" + titleOk + ", tpl=" + templatesOk
                            + ", cols=" + colsOk + ", stt=" + sttOk + ", noH=" + noHScroll + ", emptyBlk=" + emptyBlocked + ", prev=" + cap.PreviewCount));
                }
                finally { host.Close(); }
            }
        }

        // Tiêu chí 2 (§4.3 #2): Bỏ tích 1 cột -> không có cột đó; tắt STT -> không có STT; bool in "x"/trống; bỏ cột ảnh/nút/ẩn.
        private static void ListPrint_Test2_UncheckColumnNoSttBoolAndSkipCols(string db, string productCatId)
        {
            using (Form host = MakeOffscreenHost())
            {
                var view = new CatalogView(db, productCatId, "Mặt hàng") { Dock = DockStyle.Fill };
                host.Controls.Add(view);
                host.Show();
                Application.DoEvents();
                try
                {
                    view.SetSearch("IDS-");
                    Application.DoEvents();

                    var cap = new ListPrintCapture();
                    view.ListPrintOutputForTest = cap;
                    view.ListPrintDialogOpenerForTest = delegate (ListPrintConfigDialog dlg)
                    {
                        return DriveListPrintDialogOffscreen(dlg, delegate (ListPrintConfigDialog d)
                        {
                            for (int i = 0; i < d.ColumnCheckBoxesForTest.Count; i++)
                            {
                                if (d.ColumnCheckBoxesForTest[i].Text == "Đơn vị tính")
                                    d.ColumnCheckBoxesForTest[i].Checked = false;
                            }
                            d.IncludeRowNumberCheckBoxForTest.Checked = false;
                            d.ShowButtonForTest.PerformClick();
                        });
                    };

                    view.PrintButtonForTest.PerformClick();
                    Application.DoEvents();

                    bool noRemovedCol = !HasListHeaderText(cap.LastTexts, "Đơn vị tính") && !PageTextsContain(cap.LastTexts, "LyIDS");
                    bool noStt = !HasListHeaderText(cap.LastTexts, "STT");
                    bool hasKeepCols = HasListHeaderText(cap.LastTexts, "Tên mặt hàng") && HasListHeaderText(cap.LastTexts, "Tạm khóa");
                    bool boolAsX = HasListCellText(cap.LastTexts, "x")
                        && !PageTextsContain(cap.LastTexts, "True")
                        && !PageTextsContain(cap.LastTexts, "False");

                    bool skipColsOk;
                    using (var testGrid = new DataGridView { AllowUserToAddRows = false })
                    {
                        testGrid.Columns.Add(new DataGridViewTextBoxColumn { Name = "c_name", HeaderText = "Tên" });
                        testGrid.Columns.Add(new DataGridViewImageColumn { Name = "c_img", HeaderText = "Ảnh" });
                        testGrid.Columns.Add(new DataGridViewButtonColumn { Name = "c_btn", HeaderText = "Thao tác" });
                        testGrid.Columns.Add(new DataGridViewTextBoxColumn { Name = "c_hid", HeaderText = "Ẩn", Visible = false });
                        List<ListPrintColumnSpec> collected = ListPrintBuilder.CollectColumns(testGrid);
                        skipColsOk = collected.Count == 1 && collected[0].HeaderText == "Tên";
                    }

                    bool ok = cap.PreviewCount == 1 && cap.Errors.Count == 0 && noRemovedCol && noStt
                        && hasKeepCols && boolAsX && skipColsOk;
                    Check("InDS-2 (§4.3 #2): bỏ tích cột & tắt STT không vào bản in; cột bool in x/trống; bỏ cột ảnh/nút/ẩn",
                        ok, SingleLine("prev=" + cap.PreviewCount + ", noCol=" + noRemovedCol + ", noStt=" + noStt
                            + ", boolX=" + boolAsX + ", skip=" + skipColsOk + ", err=" + string.Join(";", cap.Errors.ToArray())));
                }
                finally { host.Close(); }
            }
        }

        // Tiêu chí 3 (§4.3 #3): Đúng số dòng & thứ tự đang lọc/sắp xếp, số định dạng như lưới & căn phải, bề rộng bằng ReportTitleBand.
        private static void ListPrint_Test3_FilteredOrderFormattingAlignmentAndWidths(string db, string productCatId)
        {
            using (Form host = MakeOffscreenHost())
            {
                var view = new CatalogView(db, productCatId, "Mặt hàng") { Dock = DockStyle.Fill };
                host.Controls.Add(view);
                host.Show();
                Application.DoEvents();
                try
                {
                    view.SetSearch("IDS-");
                    Application.DoEvents();
                    ToolStripMenuItem sortMenu = FindMenuItemByText(view.ProductGridMenuForTest, "Sắp xếp theo");
                    ToolStripMenuItem sortDesc = sortMenu == null ? null : FindSubMenuItemByText(sortMenu, "Giá bán (giảm dần)");
                    if (sortDesc != null)
                        sortDesc.PerformClick();
                    Application.DoEvents();

                    var cap = new ListPrintCapture();
                    view.ListPrintOutputForTest = cap;
                    view.ListPrintDialogOpenerForTest = delegate (ListPrintConfigDialog dlg)
                    {
                        return DriveListPrintDialogOffscreen(dlg, delegate (ListPrintConfigDialog d)
                        {
                            d.IncludeRowNumberCheckBoxForTest.Checked = true;
                            d.ShowButtonForTest.PerformClick();
                        });
                    };

                    view.PrintButtonForTest.PerformClick();
                    Application.DoEvents();

                    List<string> col0Values = ExtractListColumnCellValues(cap.LastTexts, "ListCell_0");
                    List<string> col1Values = ExtractListColumnCellValues(cap.LastTexts, "ListCell_1");
                    int sellColIdx = FindListHeaderColumnIndex(cap.LastTexts, "Giá bán");
                    List<string> sellValues = sellColIdx >= 0
                        ? ExtractListColumnCellValues(cap.LastTexts, "ListCell_" + sellColIdx.ToString(CultureInfo.InvariantCulture))
                        : new List<string>();
                    HorzAlign sellAlign;
                    bool sellRight = sellColIdx >= 0
                        && cap.LastAligns.TryGetValue("ListCell_" + sellColIdx.ToString(CultureInfo.InvariantCulture), out sellAlign)
                        && sellAlign == HorzAlign.Right;

                    bool rowCountOk = col0Values.Count == 3 && col0Values[0] == "1" && col0Values[1] == "2" && col0Values[2] == "3";
                    bool orderOk = col1Values.Count == 3
                        && col1Values[0].IndexOf("Cà phê", StringComparison.Ordinal) >= 0
                        && col1Values[1].IndexOf("Bánh flan", StringComparison.Ordinal) >= 0
                        && col1Values[2].IndexOf("Trà đào", StringComparison.Ordinal) >= 0;
                    bool formatOk = sellValues.Count == 3 && sellValues[0] == "25.000" && sellValues[1] == "15.000" && sellValues[2] == "1.250,5";
                    bool widthMatch = cap.LastTitleBandWidth > 100f && Math.Abs(cap.LastHeaderWidthSum - cap.LastTitleBandWidth) <= 1.0f;

                    bool ok = cap.PreviewCount == 1 && rowCountOk && orderOk && formatOk && sellRight && widthMatch;
                    Check("InDS-3 (§4.3 #3): đúng 3 dòng đang lọc & thứ tự sắp xếp, số định dạng vi-VN & căn phải, tổng rộng cột = ReportTitleBand",
                        ok, SingleLine("rows=" + col0Values.Count + ", ord=" + orderOk + ", fmt=" + string.Join("|", sellValues.ToArray())
                            + ", right=" + sellRight + ", w=" + cap.LastHeaderWidthSum.ToString("0.0", CultureInfo.InvariantCulture)
                            + "/" + cap.LastTitleBandWidth.ToString("0.0", CultureInfo.InvariantCulture)));
                }
                finally { host.Close(); }
            }
        }

        // Tiêu chí 4 (§4.3 #4): Không có quyền Xem giá nhập -> không có cột Giá nhập ở hộp lẫn bản in, không lộ 777.777.
        private static void ListPrint_Test4_NoBuyPricePermissionBlocked(string db, UserSession adminSession, string productCatId)
        {
            var noBuyPerms = new FunctionPermissions(false);
            noBuyPerms.Add("fn_mh_ids", ProductText.FunctionName, RoleModes.View);
            AppSession.Current = new UserSession
            {
                UserId = "u_nobuy_ids",
                UserName = "u_nobuy_ids",
                IsAdmin = false,
                DatabasePath = db,
                Permissions = noBuyPerms
            };

            try
            {
                using (Form host = MakeOffscreenHost())
                {
                    var view = new CatalogView(db, productCatId, "Mặt hàng") { Dock = DockStyle.Fill };
                    host.Controls.Add(view);
                    host.Show();
                    Application.DoEvents();
                    try
                    {
                        view.SetSearch("IDS-");
                        Application.DoEvents();

                        bool noBuyInDialog = true;
                        var cap = new ListPrintCapture();
                        view.ListPrintOutputForTest = cap;
                        view.ListPrintDialogOpenerForTest = delegate (ListPrintConfigDialog dlg)
                        {
                            return DriveListPrintDialogOffscreen(dlg, delegate (ListPrintConfigDialog d)
                            {
                                for (int i = 0; i < d.ColumnCheckBoxesForTest.Count; i++)
                                {
                                    if (string.Equals(d.ColumnCheckBoxesForTest[i].Text, "Giá nhập", StringComparison.OrdinalIgnoreCase))
                                        noBuyInDialog = false;
                                }
                                d.ShowButtonForTest.PerformClick();
                            });
                        };

                        view.PrintButtonForTest.PerformClick();
                        Application.DoEvents();

                        bool noBuyInPrint = !PageTextsContain(cap.LastTexts, "Giá nhập")
                            && !PageTextsContain(cap.LastTexts, "777.777")
                            && !PageTextsContain(cap.LastTexts, "777777");
                        bool hasProduct = PageTextsContain(cap.LastTexts, "IDS Trà đào");
                        Check("InDS-4 (§4.3 #4): người không có quyền Xem giá nhập không thấy cột Giá nhập ở hộp lẫn bản in",
                            cap.PreviewCount == 1 && noBuyInDialog && noBuyInPrint && hasProduct,
                            SingleLine("prev=" + cap.PreviewCount + ", dlgOk=" + noBuyInDialog + ", prtOk=" + noBuyInPrint + ", hasProd=" + hasProduct));
                    }
                    finally { host.Close(); }
                }
            }
            finally
            {
                AppSession.Current = adminSession;
            }
        }

        // Tiêu chí 5 (§4.3 #5): Cả 3 mẫu thật dựng được, tiêu đề cửa sổ "In danh sách", đủ tiêu đề cột; thiếu mẫu báo lỗi; DB không đổi.
        private static void ListPrint_Test5_AllThreeTemplatesAndMissingTemplate(
            string db, string productCatId, Dictionary<string, string> tplBefore, string countsBefore)
        {
            using (Form host = MakeOffscreenHost())
            {
                var view = new CatalogView(db, productCatId, "Mặt hàng") { Dock = DockStyle.Fill };
                host.Controls.Add(view);
                host.Show();
                Application.DoEvents();
                try
                {
                    view.SetSearch("IDS-");
                    Application.DoEvents();
                    List<string> expectedHeaders = VisibleGridHeaders(view.GridForTest);

                    int okCount = 0;
                    string errs = "";
                    for (int t = 0; t < ListPrintConstants.AllTemplateNames.Length; t++)
                    {
                        string tplName = ListPrintConstants.AllTemplateNames[t];
                        var cap = new ListPrintCapture();
                        view.ListPrintOutputForTest = cap;
                        view.ListPrintTemplateLoaderForTest = null;
                        view.ListPrintDialogOpenerForTest = delegate (ListPrintConfigDialog dlg)
                        {
                            return DriveListPrintDialogOffscreen(dlg, delegate (ListPrintConfigDialog d)
                            {
                                d.TemplateComboForTest.SelectedItem = tplName;
                                d.ShowButtonForTest.PerformClick();
                            });
                        };

                        view.PrintButtonForTest.PerformClick();
                        Application.DoEvents();

                        bool allHeaders = HasListHeaderText(cap.LastTexts, "STT");
                        for (int h = 0; allHeaders && h < expectedHeaders.Count; h++)
                            allHeaders = HasListHeaderText(cap.LastTexts, expectedHeaders[h]);

                        if (cap.PreviewCount == 1 && cap.LastPageCount >= 1
                            && cap.LastPreviewTitle == ListPrintConstants.PreviewTitle
                            && allHeaders && PageTextsContain(cap.LastTexts, "IDS Trà đào"))
                        {
                            okCount++;
                        }
                        else
                        {
                            errs += tplName + "(" + cap.PreviewCount + "," + cap.LastPageCount + "," + string.Join("|", cap.Errors.ToArray()) + "); ";
                        }
                    }

                    var missingCap = new ListPrintCapture();
                    view.ListPrintOutputForTest = missingCap;
                    view.ListPrintTemplateLoaderForTest = delegate { return null; };
                    view.ListPrintDialogOpenerForTest = delegate (ListPrintConfigDialog dlg)
                    {
                        return DriveListPrintDialogOffscreen(dlg, delegate (ListPrintConfigDialog d) { d.ShowButtonForTest.PerformClick(); });
                    };
                    view.PrintButtonForTest.PerformClick();
                    Application.DoEvents();
                    bool missingReported = missingCap.PreviewCount == 0 && missingCap.Errors.Count == 1
                        && missingCap.Errors[0].IndexOf("Không tìm thấy mẫu in", StringComparison.OrdinalIgnoreCase) >= 0;

                    Dictionary<string, string> tplAfter = SnapshotStemplate(db);
                    string countsAfter = SnapshotP3aDbState(db);
                    bool dbUntouched = SnapshotsEqual(tplBefore, tplAfter) && countsBefore == countsAfter;

                    Check("InDS-5 (§4.3 #5): cả 3 mẫu thật dựng được với tiêu đề xem trước In danh sách và đủ tiêu đề cột; thiếu mẫu báo lỗi; CSDL không đổi",
                        okCount == 3 && missingReported && dbUntouched,
                        SingleLine("tplOk=" + okCount + "/3, missing=" + missingReported + ", dbOk=" + dbUntouched + (errs.Length > 0 ? ", " + errs : "")));
                }
                finally { host.Close(); }
            }
        }

        // Mục 5 prompt: tiêu đề, ghi chú, tên cột và tên hàng chứa [x] & < > " ' hiện nguyên văn, không lỗi FastReport.
        private static void ListPrint_Test6_SpecialCharsLiteral(string db, string productCatId)
        {
            const string specialTitle = "Mặt hàng [x] & < > \" '";
            const string specialNote = "Ghi chú [x] & < > \" '";
            const string specialItem = "IDS Cà phê [x] & < > \" '";
            const string specialCol = "Cột [x] & < > \" '";

            bool productLiteralOk = false;
            string err1 = "";
            using (Form host = MakeOffscreenHost())
            {
                var view = new CatalogView(db, productCatId, "Mặt hàng") { Dock = DockStyle.Fill };
                host.Controls.Add(view);
                host.Show();
                Application.DoEvents();
                try
                {
                    view.SetSearch("IDS-A");
                    Application.DoEvents();

                    var cap = new ListPrintCapture();
                    view.ListPrintOutputForTest = cap;
                    view.ListPrintDialogOpenerForTest = delegate (ListPrintConfigDialog dlg)
                    {
                        return DriveListPrintDialogOffscreen(dlg, delegate (ListPrintConfigDialog d)
                        {
                            d.TitleBoxForTest.Text = specialTitle;
                            d.NoteBoxForTest.Text = specialNote;
                            d.TemplateComboForTest.SelectedItem = ListPrintConstants.TemplateA4Portrait;
                            d.ShowButtonForTest.PerformClick();
                        });
                    };

                    view.PrintButtonForTest.PerformClick();
                    Application.DoEvents();

                    productLiteralOk = cap.PreviewCount == 1 && cap.Errors.Count == 0
                        && PageTextsContain(cap.LastTexts, specialTitle)
                        && PageTextsContain(cap.LastTexts, specialNote)
                        && PageTextsContain(cap.LastTexts, specialItem);
                    err1 = string.Join(";", cap.Errors.ToArray());
                }
                finally { host.Close(); }
            }

            bool colHeaderLiteralOk = false;
            string err2 = "";
            using (var customGrid = new DataGridView { AllowUserToAddRows = false })
            {
                customGrid.Columns.Add(new DataGridViewTextBoxColumn { Name = "c0", HeaderText = specialCol, Width = 200 });
                customGrid.Rows.Add("Giá trị [y] & < > \" '");
                PrintTemplateRecord tpl = new PrintTemplateRepository(db).LoadBaseTemplateByName(ListPrintConstants.TemplateA4Portrait);
                var cfg = new ListPrintConfig
                {
                    Title = specialTitle,
                    Note = specialNote,
                    TemplateName = ListPrintConstants.TemplateA4Portrait,
                    IncludeRowNumber = false,
                    SelectedColumns = ListPrintBuilder.CollectColumns(customGrid)
                };
                Report prepared;
                PrintJobData job;
                string prepErr;
                if (ListPrintBuilder.TryBuildAndPrepare(customGrid, cfg, tpl, new CompanyPrintInfo(), out prepared, out job, out prepErr))
                {
                    using (job)
                    using (prepared)
                    {
                        List<KeyValuePair<string, string>> texts = FastReportEngine.ExtractPreparedPageTexts(prepared);
                        colHeaderLiteralOk = HasListHeaderText(texts, specialCol)
                            && HasListCellText(texts, "Giá trị [y] & < > \" '");
                    }
                }
                else
                {
                    err2 = prepErr ?? "";
                }
            }

            Check("InDS-6 (ký tự đặc biệt): tiêu đề, ghi chú, tên cột và tên hàng chứa [x] & < > \" ' in nguyên văn không lỗi biểu thức",
                productLiteralOk && colHeaderLiteralOk,
                SingleLine("prod=" + productLiteralOk + ", col=" + colHeaderLiteralOk + ", err1=" + err1 + ", err2=" + err2));
        }
    }
}
