using System;
using System.Collections.Generic;
using System.Data;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;

namespace Kazuko_FnB.UI.Diagnostics
{
    /// <summary>
    /// Selftest phần lõi nghiệp vụ báo cáo tự sinh đợt B7 (docs/specs/bao-cao/b7-danh-muc-dat-hang-quy.md):
    /// - B7-2: Quỹ (6 báo cáo: phiếu thu LOAI=0, phiếu chi LOAI=1, D1 gom ngày, D3 15:00 ngày cuối, lọc lý do/cửa hàng).
    /// - B7-3: Đặt hàng (6 báo cáo: danh sách, tổng hợp, mặt hàng đúng số; lọc KH, nhóm KH, NV phụ trách, nhóm hàng, mặt hàng).
    /// - B7-4: D2' loại STATUS <> 30 cho TTHUCHI, TDATHANG, DKHACHHANG, DNHACUNGCAP, DMATHANG, DDOTKHUYENMAI, DTHETRATRUOC;
    ///   TLUUVET không lọc STATUS; chạy được cả 21 báo cáo tự sinh với lọc rỗng &amp; lọc có giá trị.
    /// - B7-5: Thẻ trả trước (76a32bd1) cột tự tính SOTIENCON = 500.000 - 120.000 = 380.000.
    /// </summary>
    public static partial class SelfTest
    {
        private static void ReportB7Tests(string db)
        {
            UserSession savedSession = AppSession.Current;
            ReportB7Fixture fx = null;
            Dictionary<string, string> srepBefore = SnapshotSreport(db);
            Dictionary<string, string> stplBefore = SnapshotSreportTemplate(db);
            try
            {
                UserSession adminSession = CreateReportB0AdminSession(db);
                AppSession.Current = adminSession;
                var autoSvc = new AutoReportService(db);
                var sqlSvc = new SqlReportService(db);

                fx = SeedReportB7Fixture(db);

                ReportB7_TestMenuAndRouting_B7_1(db);
                ReportB7_TestFundReports_B7_2(autoSvc, adminSession, fx);
                ReportB7_TestBookingReports_B7_3(autoSvc, adminSession, fx);
                ReportB7_TestD2StatusAndAll21AutoRun_B7_4(autoSvc, adminSession, fx);
                ReportB7_TestPrepaidCardCustomField_B7_5(autoSvc, adminSession, fx);
                ReportB7_TestBirthdayReport_B7_6(autoSvc, adminSession, fx);
                ReportB7_TestDeletedReducedReturnedItems_B7_7(autoSvc, adminSession, fx);
                ReportB7_TestSqlReports_B7_8(db, sqlSvc, adminSession, fx);
                ReportB7_TestPreviewPrintExcelAll_B7_9(db, adminSession, fx);
                ReportB7_TestArchitectureAndReadOnly_B7_10(db, autoSvc, sqlSvc, adminSession, fx, srepBefore, stplBefore);
            }
            finally
            {
                if (fx != null)
                    CleanupReportB7Fixture(db, fx);
                AppSession.Current = savedSession;
            }
        }

        private static void ReportB7_TestFundReports_B7_2(
            AutoReportService svc, UserSession session, ReportB7Fixture fx)
        {
            // 1) Phiếu thu theo ngày (dca65e7d) & theo lý do (c1efc60a): chỉ LOAI = 0 (PT10A 100k + PT10B 50k = 150k), không có PC10A.
            bool thuDayOk;
            decimal thuDaySum = -1m;
            AutoReportContext ctxThuDay = svc.LoadContext(svc.FindReportIdByPrefix(AutoReportRegistry.IncomeVoucherListByDayPrefix));
            using (AutoReportResult r = svc.Execute(ctxThuDay, ctxThuDay.Definition.DefaultTemplate, BuildDateOnlyFilters(ctxThuDay, fx.Day10, fx.Day10), "dca65e7d", session))
            {
                thuDaySum = SumColumn(r.Table, "THU");
                thuDayOk = r.Table != null && r.Table.Rows.Count == 2
                    && FindRowBySubstring(r.Table, fx.Pt10ANumber) != null
                    && FindRowBySubstring(r.Table, fx.Pt10BNumber) != null
                    && FindRowBySubstring(r.Table, fx.Pc10ANumber) == null
                    && thuDaySum == 150000m;
            }

            bool thuReasonOk;
            AutoReportContext ctxThuReason = svc.LoadContext(svc.FindReportIdByPrefix(AutoReportRegistry.IncomeVoucherListByReasonPrefix));
            using (AutoReportResult r = svc.Execute(ctxThuReason, ctxThuReason.Definition.DefaultTemplate, BuildDateOnlyFilters(ctxThuReason, fx.Day10, fx.Day10), "c1efc60a", session))
            {
                thuReasonOk = r.Table != null && r.Table.Rows.Count == 2
                    && FindRowBySubstring(r.Table, fx.Pc10ANumber) == null
                    && SumColumn(r.Table, "THU") == 150000m;
            }

            // 2) Phiếu chi theo ngày (434e4e68) & theo lý do (083ee655): chỉ LOAI = 1 (PC10A 40k), không có PT.
            bool chiDayOk;
            decimal chiDaySum = -1m;
            AutoReportContext ctxChiDay = svc.LoadContext(svc.FindReportIdByPrefix(AutoReportRegistry.ExpenseVoucherListByDayPrefix));
            using (AutoReportResult r = svc.Execute(ctxChiDay, ctxChiDay.Definition.DefaultTemplate, BuildDateOnlyFilters(ctxChiDay, fx.Day10, fx.Day10), "434e4e68", session))
            {
                chiDaySum = SumColumn(r.Table, "CHI");
                chiDayOk = r.Table != null && r.Table.Rows.Count == 1
                    && FindRowBySubstring(r.Table, fx.Pc10ANumber) != null
                    && FindRowBySubstring(r.Table, fx.Pt10ANumber) == null
                    && chiDaySum == 40000m;
            }

            bool chiReasonOk;
            AutoReportContext ctxChiReason = svc.LoadContext(svc.FindReportIdByPrefix(AutoReportRegistry.ExpenseVoucherListByReasonPrefix));
            using (AutoReportResult r = svc.Execute(ctxChiReason, ctxChiReason.Definition.DefaultTemplate, BuildDateOnlyFilters(ctxChiReason, fx.Day10, fx.Day10), "083ee655", session))
            {
                chiReasonOk = r.Table != null && r.Table.Rows.Count == 1
                    && FindRowBySubstring(r.Table, fx.Pt10ANumber) == null
                    && SumColumn(r.Table, "CHI") == 40000m;
            }

            // 3) Tổng hợp thu chi theo ngày (5321829a): D1 gom PT10A (10:00) + PT10B (15:00) + PC10A (11:00) thành 1 dòng (THU=150k, CHI=40k);
            //    D3 ngày 25/05 lấy phiếu 15:00 (35k).
            bool sumDayD1Ok;
            bool sumDayD3Ok;
            AutoReportContext ctxSumDay = svc.LoadContext(svc.FindReportIdByPrefix(AutoReportRegistry.CashFlowSummaryByDayPrefix));
            using (AutoReportResult r10 = svc.Execute(ctxSumDay, ctxSumDay.Definition.DefaultTemplate, BuildDateOnlyFilters(ctxSumDay, fx.Day10, fx.Day10), "5321829a-d1", session))
            {
                sumDayD1Ok = r10.HasGroupBy && r10.Table != null && r10.Table.Rows.Count == 1
                    && SumColumn(r10.Table, "THU") == 150000m
                    && SumColumn(r10.Table, "CHI") == 40000m;
            }
            using (AutoReportResult r25 = svc.Execute(ctxSumDay, ctxSumDay.Definition.DefaultTemplate, BuildDateOnlyFilters(ctxSumDay, fx.Day25, fx.Day25), "5321829a-d3", session))
            {
                sumDayD3Ok = r25.Table != null && r25.Table.Rows.Count == 1
                    && SumColumn(r25.Table, "THU") == 35000m;
            }

            // 4) Lọc lý do thu chi (DLYDOTHUCHIID) và lọc cửa hàng (DCUAHANGID).
            bool filterReasonOk = VerifyB7SingleFilterSum(svc, session, AutoReportRegistry.CashFlowSummaryByReasonPrefix,
                fx.Day10, fx.Day10, "TTHUCHI", "DLYDOTHUCHIID", fx.ReasonThu1Id, "THU", 100000m);
            bool filterStoreOk = VerifyB7SingleFilterSum(svc, session, AutoReportRegistry.CashFlowSummaryByDayPrefix,
                fx.Day10, fx.Day10, "TTHUCHI", "DCUAHANGID", fx.StoreAId, "THU", 100000m);

            Check("B7-2 quỹ: phiếu thu chỉ LOAI=0, phiếu chi chỉ LOAI=1, tổng hợp theo ngày gom 2 phiếu cùng ngày (D1), lấy phiếu 15:00 ngày cuối (D3), lọc lý do & cửa hàng",
                thuDayOk && thuReasonOk && chiDayOk && chiReasonOk && sumDayD1Ok && sumDayD3Ok && filterReasonOk && filterStoreOk,
                SingleLine("thu=" + thuDayOk + "(" + thuDaySum + ")/" + thuReasonOk + ", chi=" + chiDayOk + "(" + chiDaySum + ")/" + chiReasonOk
                    + ", d1=" + sumDayD1Ok + ", d3=" + sumDayD3Ok + ", rsn=" + filterReasonOk + ", store=" + filterStoreOk));
        }

        private static void ReportB7_TestBookingReports_B7_3(
            AutoReportService svc, UserSession session, ReportB7Fixture fx)
        {
            // 1) Danh sách đặt hàng theo ngày (e4b09d18) & theo KH (e877d080): 2 phiếu ngày 10 (120k + 80k = 200k).
            bool listDayOk;
            AutoReportContext ctxListDay = svc.LoadContext(svc.FindReportIdByPrefix(AutoReportRegistry.BookingListByDayPrefix));
            using (AutoReportResult r = svc.Execute(ctxListDay, ctxListDay.Definition.DefaultTemplate, BuildDateOnlyFilters(ctxListDay, fx.Day10, fx.Day10), "e4b09d18", session))
            {
                listDayOk = r.Table != null && r.Table.Rows.Count == 2
                    && FindRowBySubstring(r.Table, fx.Dh10ANumber) != null
                    && FindRowBySubstring(r.Table, fx.Dh10BNumber) != null
                    && SumColumn(r.Table, "TONGCONG") == 200000m;
            }

            // 2) Tổng hợp đặt hàng theo ngày (e19289ea): D1 gom 2 đơn 10:00 + 15:00 thành 1 dòng 200.000; D3 ngày 25 lấy 15:00 (45.000).
            bool sumDayOk;
            bool sumD3Ok;
            AutoReportContext ctxSumDay = svc.LoadContext(svc.FindReportIdByPrefix(AutoReportRegistry.BookingSummaryByDayPrefix));
            using (AutoReportResult r10 = svc.Execute(ctxSumDay, ctxSumDay.Definition.DefaultTemplate, BuildDateOnlyFilters(ctxSumDay, fx.Day10, fx.Day10), "e19289ea-d1", session))
            {
                sumDayOk = r10.HasGroupBy && r10.Table != null && r10.Table.Rows.Count == 1
                    && SumColumn(r10.Table, "TONGCONG") == 200000m;
            }
            using (AutoReportResult r25 = svc.Execute(ctxSumDay, ctxSumDay.Definition.DefaultTemplate, BuildDateOnlyFilters(ctxSumDay, fx.Day25, fx.Day25), "e19289ea-d3", session))
            {
                sumD3Ok = r25.Table != null && r25.Table.Rows.Count == 1
                    && SumColumn(r25.Table, "TONGCONG") == 45000m;
            }

            // 3) Tổng hợp đặt hàng theo KH (f1c65c5a): 2 dòng KH (120k + 80k = 200k).
            bool sumCustOk;
            AutoReportContext ctxSumCust = svc.LoadContext(svc.FindReportIdByPrefix(AutoReportRegistry.BookingSummaryByCustomerPrefix));
            using (AutoReportResult r = svc.Execute(ctxSumCust, ctxSumCust.Definition.DefaultTemplate, BuildDateOnlyFilters(ctxSumCust, fx.Day10, fx.Day10), "f1c65c5a", session))
            {
                sumCustOk = r.HasGroupBy && r.Table != null && r.Table.Rows.Count == 2
                    && SumColumn(r.Table, "TONGCONG") == 200000m;
            }

            // 4) Tổng hợp mặt hàng đặt theo KH (26b318fb) & theo ngày (13a7e71b): Prod1 (SL=2, 120k) + Prod2 (SL=4, 80k) = 200k.
            bool itemCustOk;
            AutoReportContext ctxItemCust = svc.LoadContext(svc.FindReportIdByPrefix(AutoReportRegistry.BookingItemSummaryByCustomerPrefix));
            using (AutoReportResult r = svc.Execute(ctxItemCust, ctxItemCust.Definition.DefaultTemplate, BuildDateOnlyFilters(ctxItemCust, fx.Day10, fx.Day10), "26b318fb", session))
            {
                itemCustOk = r.Table != null && r.Table.Rows.Count == 2
                    && SumColumn(r.Table, "THANHTIEN") == 200000m
                    && SumColumn(r.Table, "SOLUONG") == 6m;
            }

            bool itemDayOk;
            AutoReportContext ctxItemDay = svc.LoadContext(svc.FindReportIdByPrefix(AutoReportRegistry.BookingItemSummaryByDayPrefix));
            using (AutoReportResult r = svc.Execute(ctxItemDay, ctxItemDay.Definition.DefaultTemplate, BuildDateOnlyFilters(ctxItemDay, fx.Day10, fx.Day10), "13a7e71b", session))
            {
                itemDayOk = r.Table != null && r.Table.Rows.Count == 2
                    && SumColumn(r.Table, "THANHTIEN") == 200000m;
            }

            // 5) Lọc KH, nhóm KH, NV phụ trách, nhóm hàng, mặt hàng.
            bool fCustOk = VerifyB7FilterAcrossBookings(svc, session, AutoReportRegistry.BookingListByDayPrefix,
                fx.Day10, fx.Day10, "TDATHANG", "DKHACHHANGID", fx.Cust1Id, "TONGCONG", 120000m);
            bool fCustGrpOk = VerifyB7FilterAcrossBookings(svc, session, AutoReportRegistry.BookingListByDayPrefix,
                fx.Day10, fx.Day10, "DKHACHHANG", "DNHOMKHACHHANGID", fx.CustGrp1Id, "TONGCONG", 120000m);
            bool fEmpOk = VerifyB7FilterAcrossBookings(svc, session, AutoReportRegistry.BookingListByDayPrefix,
                fx.Day10, fx.Day10, "DKHACHHANG", "DNHANVIENID", fx.Emp1Id, "TONGCONG", 120000m);
            bool fProdGrpOk = VerifyB7FilterAcrossBookings(svc, session, AutoReportRegistry.BookingItemSummaryByCustomerPrefix,
                fx.Day10, fx.Day10, "DMATHANG", "DNHOMMATHANGID", fx.ProdGrp1Id, "THANHTIEN", 120000m);
            bool fProdOk = VerifyB7FilterAcrossBookings(svc, session, AutoReportRegistry.BookingItemSummaryByCustomerPrefix,
                fx.Day10, fx.Day10, "TDATHANGCHITIET", "DMATHANGID", fx.Prod2Id, "THANHTIEN", 80000m);

            Check("B7-3 đặt hàng: danh sách, tổng hợp (D1/D3), mặt hàng đúng số; lọc KH, nhóm KH, NV phụ trách, nhóm hàng, mặt hàng",
                listDayOk && sumDayOk && sumD3Ok && sumCustOk && itemCustOk && itemDayOk
                    && fCustOk && fCustGrpOk && fEmpOk && fProdGrpOk && fProdOk,
                SingleLine("list=" + listDayOk + ", sumD=" + sumDayOk + ", d3=" + sumD3Ok + ", sumC=" + sumCustOk
                    + ", item=" + itemCustOk + "/" + itemDayOk + ", fKH=" + fCustOk + ", fNKH=" + fCustGrpOk
                    + ", fNV=" + fEmpOk + ", fNH=" + fProdGrpOk + ", fMH=" + fProdOk));
        }

        private static void ReportB7_TestD2StatusAndAll21AutoRun_B7_4(
            AutoReportService svc, UserSession session, ReportB7Fixture fx)
        {
            // 1) Quỹ STATUS = 0 (Day20) không xuất hiện ở cả 6 báo cáo quỹ.
            string[] fundPrefixes =
            {
                AutoReportRegistry.IncomeVoucherListByDayPrefix,
                AutoReportRegistry.IncomeVoucherListByReasonPrefix,
                AutoReportRegistry.ExpenseVoucherListByDayPrefix,
                AutoReportRegistry.ExpenseVoucherListByReasonPrefix,
                AutoReportRegistry.CashFlowSummaryByDayPrefix,
                AutoReportRegistry.CashFlowSummaryByReasonPrefix
            };
            int fundClean = CountCleanOnDay20(svc, session, fundPrefixes, fx.Day20, "TTHUCHI.STATUS = 30");

            // 2) Đặt hàng STATUS = 0 (Day20) không xuất hiện ở cả 6 báo cáo đặt hàng (cả gốc TDATHANG và nối từ TDATHANGCHITIET).
            string[] bookPrefixes =
            {
                AutoReportRegistry.BookingListByDayPrefix,
                AutoReportRegistry.BookingListByCustomerPrefix,
                AutoReportRegistry.BookingSummaryByDayPrefix,
                AutoReportRegistry.BookingSummaryByCustomerPrefix,
                AutoReportRegistry.BookingItemSummaryByCustomerPrefix,
                AutoReportRegistry.BookingItemSummaryByDayPrefix
            };
            int bookClean = CountCleanOnDay20(svc, session, bookPrefixes, fx.Day20, "TDATHANG.STATUS = 30");

            // 3) Danh mục gốc STATUS = 0 bị loại khỏi báo cáo danh mục tương ứng; bản ghi STATUS = 30 vẫn có.
            bool custD2Ok = VerifyCatalogActiveIncludedInactiveExcluded(svc, session, AutoReportRegistry.CustomerListByGroupPrefix,
                "DKHACHHANG.STATUS = 30", fx.Cust1Name, fx.CustSt0Name);
            bool suppD2Ok = VerifyCatalogActiveIncludedInactiveExcluded(svc, session, AutoReportRegistry.SupplierListByGroupPrefix,
                "DNHACUNGCAP.STATUS = 30", fx.Supp1Name, fx.SuppSt0Name);
            bool promoD2Ok = VerifyCatalogActiveIncludedInactiveExcluded(svc, session, AutoReportRegistry.PromotionListPrefix,
                "DDOTKHUYENMAI.STATUS = 30", fx.Promo1Name, fx.PromoSt0Name);
            bool prodD2Ok = VerifyCatalogActiveIncludedInactiveExcluded(svc, session, AutoReportRegistry.ProductListByGroupPrefix,
                "DMATHANG.STATUS = 30", fx.Prod1Name, fx.ProdSt0Name);
            bool cardD2Ok = VerifyCatalogActiveIncludedInactiveExcluded(svc, session, AutoReportRegistry.PrepaidCardListPrefix,
                "DTHETRATRUOC.STATUS = 30", fx.Card1Name, fx.CardSt0Name);

            // 4) TLUUVET (cf342e23): KHÔNG thêm TLUUVET.STATUS = 30 và dòng STATUS = 0 (LogReduceItemName) VẪN hiện!
            bool logNoStatusFilterOk = false;
            AutoReportContext ctxLog = svc.LoadContext(svc.FindReportIdByPrefix(AutoReportRegistry.DeletedReducedReturnedItemsPrefix));
            using (AutoReportResult rLog = svc.Execute(ctxLog, ctxLog.Definition.DefaultTemplate, BuildDateOnlyFilters(ctxLog, fx.Day12, fx.Day12), "cf342e23-d2", session))
            {
                bool noStatusClause = rLog.BuiltQuery != null
                    && rLog.BuiltQuery.Sql.IndexOf("TLUUVET.STATUS = 30", StringComparison.OrdinalIgnoreCase) < 0;
                bool hasStatus0Row = FindRowBySubstring(rLog.Table, fx.LogReduceItemName) != null;
                logNoStatusFilterOk = noStatusClause && hasStatus0Row;
            }

            // 5) Toàn bộ 21 báo cáo tự sinh B7 chạy không lỗi Firebird với lọc rỗng & lọc có giá trị.
            List<AutoReportEntry> b7Entries = AutoReportRegistry.GetByBatch(7);
            int emptyOk = 0;
            int filledOk = 0;
            string runErr = "";
            for (int i = 0; i < b7Entries.Count; i++)
            {
                string prefix = b7Entries[i].ReportIdPrefix;
                string rid = svc.FindReportIdByPrefix(prefix);
                if (string.IsNullOrEmpty(rid))
                {
                    runErr += prefix + ":noId; ";
                    continue;
                }
                AutoReportContext ctx = svc.LoadContext(rid);
                try
                {
                    using (AutoReportResult r1 = svc.Execute(ctx, ctx.Definition.DefaultTemplate,
                        new Dictionary<string, AutoReportFilterValue>(StringComparer.OrdinalIgnoreCase), prefix, session))
                    {
                        if (string.IsNullOrEmpty(r1.ErrorMessage) && r1.Table != null)
                            emptyOk++;
                        else
                            runErr += prefix + "(e):" + SanitizeDetailToken(r1.ErrorMessage) + "; ";
                    }
                }
                catch (Exception ex)
                {
                    runErr += prefix + "(e):" + SanitizeDetailToken(ex.Message) + "; ";
                }
                try
                {
                    Dictionary<string, AutoReportFilterValue> vals = BuildPopulatedFiltersForB7(ctx, fx);
                    using (AutoReportResult r2 = svc.Execute(ctx, ctx.Definition.DefaultTemplate, vals, prefix, session))
                    {
                        if (string.IsNullOrEmpty(r2.ErrorMessage) && r2.Table != null)
                            filledOk++;
                        else
                            runErr += prefix + "(f):" + SanitizeDetailToken(r2.ErrorMessage) + "; ";
                    }
                }
                catch (Exception ex)
                {
                    runErr += prefix + "(f):" + SanitizeDetailToken(ex.Message) + "; ";
                }
            }

            Check("B7-4 D2': loại STATUS<>30 ở quỹ (6/6), đặt hàng (6/6), KH/NCC/KM/MH/Thẻ; không lọc TLUUVET; 21/21 tự sinh chạy không lỗi",
                fundClean == 6 && bookClean == 6 && custD2Ok && suppD2Ok && promoD2Ok && prodD2Ok && cardD2Ok
                    && logNoStatusFilterOk && emptyOk == 21 && filledOk == 21,
                SingleLine("fund=" + fundClean + "/6, book=" + bookClean + "/6, cat=" + custD2Ok + "/" + suppD2Ok + "/" + promoD2Ok
                    + "/" + prodD2Ok + "/" + cardD2Ok + ", logNoSt=" + logNoStatusFilterOk
                    + ", run=" + emptyOk + "/" + filledOk + "/21" + (runErr.Length > 0 ? ", err=" + runErr : "")));
        }

        private static void ReportB7_TestPrepaidCardCustomField_B7_5(
            AutoReportService svc, UserSession session, ReportB7Fixture fx)
        {
            bool pureCustomOk = VerifyCustomFieldSqlBuilderPure();

            string rid = svc.FindReportIdByPrefix(AutoReportRegistry.PrepaidCardListPrefix);
            AutoReportContext ctx = svc.LoadContext(rid);
            Dictionary<string, AutoReportFilterValue> vals = new Dictionary<string, AutoReportFilterValue>(StringComparer.OrdinalIgnoreCase);
            SetFilterByTableCol(ctx, vals, "DTHETRATRUOC", "DNHOMTHETRATRUOCID", fx.CardGrpId);

            bool dbCardOk = false;
            decimal actualBalance = -1m;
            bool hasCol = false;
            using (AutoReportResult res = svc.Execute(ctx, ctx.Definition.DefaultTemplate, vals, "76a32bd1", session))
            {
                hasCol = res.Table != null && res.Table.Columns.Contains("SOTIENCON");
                DataRow cardRow = FindRowBySubstring(res.Table, fx.Card1Name);
                DataRow inactiveRow = FindRowBySubstring(res.Table, fx.CardSt0Name);
                if (cardRow != null && hasCol)
                    actualBalance = DbHelper.Dec(cardRow["SOTIENCON"]);
                bool visibleHasCol = res.VisibleColumns.Exists(c =>
                    string.Equals(c.DataField, "SOTIENCON", StringComparison.OrdinalIgnoreCase));
                bool sqlHasAlias = res.BuiltQuery != null
                    && res.BuiltQuery.Sql.IndexOf("AS SOTIENCON", StringComparison.OrdinalIgnoreCase) >= 0;
                dbCardOk = hasCol && visibleHasCol && sqlHasAlias && cardRow != null && inactiveRow == null
                    && actualBalance == 380000m;
            }

            Check("B7-5 thẻ trả trước: cột tự tính SOTIENCON = nạp (200k+300k) - dùng (50k+70k) = 380.000 và dựng SQL thuần (<REPLACE>) AS <ALIAS>",
                pureCustomOk && dbCardOk,
                SingleLine("pure=" + pureCustomOk + ", hasCol=" + hasCol + ", sotiencon=" + actualBalance));
        }

        private static bool VerifyCustomFieldSqlBuilderPure()
        {
            var schema = new AutoReportSchemaCatalog();
            schema.TablesById["T_CARD"] = new AutoReportTableMeta { Id = "T_CARD", Name = "DTHETRATRUOC" };
            schema.ColumnsById["C_NAME"] = new AutoReportColumnMeta { Id = "C_NAME", Name = "NAME", TableDescId = "T_CARD" };

            var def = new AutoReportDefinition { ReportId = "pure-b7-custom", ReportName = "Pure Custom" };
            def.MasterFields.Add(new AutoReportMasterField { Checked = true, ColId = "C_NAME", TableId = "T_CARD", OrderIndex = 0 });
            def.MasterFields.Add(new AutoReportMasterField
            {
                Checked = true,
                CustomField = true,
                ColId = "",
                Alias = "SOTIENCON",
                Replace = "COALESCE((SELECT SUM(THU) FROM TTHUCHI WHERE DTHETRATRUOCID = DTHETRATRUOC.ID), 0)",
                OrderIndex = 1
            });

            AutoReportBuiltQuery q = AutoReportSqlBuilder.Build(def, null, schema, null);
            return q.BaseTableName == "DTHETRATRUOC"
                && q.Sql.IndexOf("(COALESCE((SELECT SUM(THU) FROM TTHUCHI WHERE DTHETRATRUOCID = DTHETRATRUOC.ID), 0)) AS SOTIENCON", StringComparison.OrdinalIgnoreCase) >= 0
                && q.Sql.IndexOf("DTHETRATRUOC.STATUS = 30", StringComparison.OrdinalIgnoreCase) >= 0
                && q.SelectedColumnNames.Count == 2;
        }
    }
}
