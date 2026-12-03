using System;
using System.Collections.Generic;
using System.Data;
using FastReport;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.UI.Printing;

namespace Kazuko_FnB.UI.Diagnostics
{
    /// <summary>
    /// Phần kiểm thử 4 phiếu kho (Nhập, Xuất, Chuyển, Kiểm kê) cho chức năng in-phieu:
    /// dựng đủ mọi mẫu STEMPLATE, số/tổng/tiền bằng chữ Q3 (1 lần đồng chẵn), thứ tự dòng và SL chưa quy đổi,
    /// Chuyển kho không nhân đôi dòng đối ứng, Kiểm kê bỏ mẫu A5 rỗng và tự cộng SUMSLHT/SUMSLTT,
    /// quyền Xem giá nhập Q2 (DataSet/Parameters null/DBNull, trang in trống giá & tiền bằng chữ), phiếu đã xóa/chưa lưu.
    /// </summary>
    public static partial class SelfTest
    {
        private static void SeedStockDocumentsForPrintTest(UserSession adminSession, VoucherStockPrintFixture fx)
        {
            var pSvc = new PurchaseService(adminSession);
            // Phiếu nhập: dòng 1 Sữa đặc 2 ThùngIP (quy đổi 12 -> SLNHAP=24, raw=2) x 120.000 = 240.000;
            // dòng 2 Trà xanh 13 LonIP x 12.500 = 162.500 -> TIENHANG = 402.500, giảm 10% = 40.300, thuế 10% = 36.220 -> TONGCONG = 398.420.
            PurchaseSaveResult pRes = pSvc.Save(new PurchaseRow
            {
                Name = "PN26/IP001",
                Date = new DateTime(2026, 12, 3),
                WarehouseId = fx.WhInId,
                SupplierId = fx.SupplierId,
                EmployeeId = fx.EmpImpId,
                Description = "Nhập kho mẫu in",
                Note = "Ghi chú nhập",
                TileGiamGia = 10m,
                TileThue = 10m,
                Lines = new List<PurchaseLine>
                {
                    new PurchaseLine
                    {
                        ProductId = fx.ProdTwoUnitId, ProductCode = "IP-2DVT", ProductName = "Sữa đặc 2 ĐVT",
                        UnitId = fx.UnitBigId, UnitName = "ThùngIP", BaseUnitId = fx.UnitBaseId, BaseUnitName = "LonIP",
                        BigUnitId = fx.UnitBigId, BigUnitName = "ThùngIP", QuyDoi = 12m,
                        RawQuantity = 2m, UnitPrice = 120000m, DiscountPct = 0m, Note = "Hàng 2 ĐVT"
                    },
                    new PurchaseLine
                    {
                        ProductId = fx.ProdSingleId, ProductCode = "IP-1DVT", ProductName = "Trà xanh nguyên liệu",
                        UnitId = fx.UnitBaseId, UnitName = "LonIP", BaseUnitId = fx.UnitBaseId, BaseUnitName = "LonIP",
                        QuyDoi = 0m, RawQuantity = 13m, UnitPrice = 12500m, DiscountPct = 0m, Note = ""
                    }
                }
            });
            fx.PurchaseId = pRes.SavedId;

            // Phiếu xuất khác: 3 ThùngIP (quy đổi 36) x 150.000 = 450.000 + 4 LonIP x 20.000 = 80.000 -> TONGCONG = 530.000.
            var expSvc = new StockDocumentService(adminSession, StockDocumentKind.Export);
            StockDocumentSaveResult eRes = expSvc.Save(new StockDocumentRow
            {
                Name = "PX26/IP001",
                Date = new DateTime(2026, 12, 3),
                Loai = StockDocumentConstants.ExportOrderType,
                SourceWarehouseId = fx.WhOutId,
                SupplierId = fx.SupplierId,
                ExportEmployeeId = fx.EmpExpId,
                Description = "Xuất kho mẫu in",
                Note = "Ghi chú xuất",
                Lines = new List<StockDocumentLine>
                {
                    new StockDocumentLine
                    {
                        ProductId = fx.ProdTwoUnitId, ProductCode = "IP-2DVT", ProductName = "Sữa đặc 2 ĐVT",
                        UnitId = fx.UnitBigId, UnitName = "ThùngIP", BaseUnitId = fx.UnitBaseId, BaseUnitName = "LonIP",
                        BigUnitId = fx.UnitBigId, BigUnitName = "ThùngIP", QuyDoi = 12m,
                        RawQuantity = 3m, UnitPrice = 150000m, DiscountPct = 0m, Note = ""
                    },
                    new StockDocumentLine
                    {
                        ProductId = fx.ProdSingleId, ProductCode = "IP-1DVT", ProductName = "Trà xanh nguyên liệu",
                        UnitId = fx.UnitBaseId, UnitName = "LonIP", BaseUnitId = fx.UnitBaseId, BaseUnitName = "LonIP",
                        QuyDoi = 0m, RawQuantity = 4m, UnitPrice = 20000m, DiscountPct = 0m, Note = ""
                    }
                }
            });
            fx.ExportId = eRes.SavedId;

            // Phiếu chuyển kho: 2 ThùngIP (quy đổi 24) x 150.000 = 300.000 + 5 LonIP x 20.000 = 100.000 -> TONGCONG = 400.000.
            // Trong DB lưu 4 dòng (2 nhập + 2 xuất đối ứng); in ra chỉ được lấy 2 dòng nhập.
            var trSvc = new StockDocumentService(adminSession, StockDocumentKind.Transfer);
            StockDocumentSaveResult tRes = trSvc.Save(new StockDocumentRow
            {
                Name = "CK26/IP001",
                Date = new DateTime(2026, 12, 3),
                Loai = StockDocumentConstants.TransferOrderType,
                SourceWarehouseId = fx.WhOutId,
                DestWarehouseId = fx.WhInId,
                ExportEmployeeId = fx.EmpExpId,
                ImportEmployeeId = fx.EmpImpId,
                Description = "Chuyển kho mẫu in",
                Note = "Ghi chú chuyển",
                Lines = new List<StockDocumentLine>
                {
                    new StockDocumentLine
                    {
                        ProductId = fx.ProdTwoUnitId, ProductCode = "IP-2DVT", ProductName = "Sữa đặc 2 ĐVT",
                        UnitId = fx.UnitBigId, UnitName = "ThùngIP", BaseUnitId = fx.UnitBaseId, BaseUnitName = "LonIP",
                        BigUnitId = fx.UnitBigId, BigUnitName = "ThùngIP", QuyDoi = 12m,
                        RawQuantity = 2m, UnitPrice = 150000m, DiscountPct = 0m, Note = ""
                    },
                    new StockDocumentLine
                    {
                        ProductId = fx.ProdSingleId, ProductCode = "IP-1DVT", ProductName = "Trà xanh nguyên liệu",
                        UnitId = fx.UnitBaseId, UnitName = "LonIP", BaseUnitId = fx.UnitBaseId, BaseUnitName = "LonIP",
                        QuyDoi = 0m, RawQuantity = 5m, UnitPrice = 20000m, DiscountPct = 0m, Note = ""
                    }
                }
            });
            fx.TransferId = tRes.SavedId;

            // Phiếu kiểm kê tại WhInId: dòng 1 Sữa đặc (tồn HT thực tế của kho), dòng 2 Trà xanh (chênh lệch = 0).
            var stSvc = new StockTakeService(adminSession);
            decimal bal1 = stSvc.GetStockBalance(fx.ProdTwoUnitId, fx.WhInId);
            decimal bal2 = stSvc.GetStockBalance(fx.ProdSingleId, fx.WhInId);
            StockTakeSaveResult kRes = stSvc.Save(new StockTakeRow
            {
                Name = "KK26/IP001",
                Date = new DateTime(2026, 12, 3),
                WarehouseId = fx.WhInId,
                Description = "Kiểm kê mẫu in",
                Note = "Ghi chú kiểm kê",
                Lines = new List<StockTakeLine>
                {
                    new StockTakeLine
                    {
                        ProductId = fx.ProdTwoUnitId, ProductCode = "IP-2DVT", ProductName = "Sữa đặc 2 ĐVT",
                        UnitId = fx.UnitBaseId, UnitName = "LonIP", BaseUnitId = fx.UnitBaseId, BaseUnitName = "LonIP",
                        SystemQuantity = bal1, RawActualQuantity = bal1 > 2m ? bal1 - 2m : bal1 + 3m, Note = ""
                    },
                    new StockTakeLine
                    {
                        ProductId = fx.ProdSingleId, ProductCode = "IP-1DVT", ProductName = "Trà xanh nguyên liệu",
                        UnitId = fx.UnitBaseId, UnitName = "LonIP", BaseUnitId = fx.UnitBaseId, BaseUnitName = "LonIP",
                        SystemQuantity = bal2, RawActualQuantity = bal2, Note = "Khớp tồn"
                    }
                }
            });
            fx.StockTakeId = kRes.SavedId;
        }

        private static void TestStockTemplatesAndRules(
            string db,
            UserSession adminSession,
            PrintTemplateRepository tplRepo,
            DocumentPrintRepository docRepo,
            CompanyPrintInfo company,
            VoucherStockPrintFixture fx)
        {
            List<PrintTemplateRecord> pTpls = tplRepo.LoadTemplatesForFormPrefix(PrintConstants.PurchaseFormIdPrefix);
            List<PrintTemplateRecord> eTpls = tplRepo.LoadTemplatesForFormPrefix(PrintConstants.StockExportFormIdPrefix);
            List<PrintTemplateRecord> tTpls = tplRepo.LoadTemplatesForFormPrefix(PrintConstants.StockTransferFormIdPrefix);
            List<PrintTemplateRecord> kTpls = tplRepo.LoadTemplatesForFormPrefix(PrintConstants.StockTakeFormIdPrefix);

            // Kiểm kê phải bỏ qua mẫu A5 không có nội dung -> chỉ lấy mẫu có nội dung XML (A4).
            bool kNonEmpty = kTpls.Count >= 1 && kTpls.TrueForAll(t => !string.IsNullOrWhiteSpace(t.TemplateXml));
            int pDefIdx;
            List<PrintTemplateRecord> pOrdered = PrintTemplateOrdering.OrderAndFindDefault(
                pTpls, PrintDialogOptions.ForStockReportDialog(PurchaseConstants.OrderType), out pDefIdx);
            bool pDefaultA4 = pOrdered.Count >= 4 && pDefIdx >= 0
                && pOrdered[pDefIdx].Name.IndexOf("A4", StringComparison.OrdinalIgnoreCase) >= 0;

            // 1. Phiếu nhập kho: dựng mọi mẫu, kiểm số tổng 398.420, Q3 1 lần "đồng chẵn", ĐVT chẵn in SL 2 (không 24), kho DKHOHANG2_NAME.
            StockPrintDocument pDoc = docRepo.LoadStockDocumentForPrint(fx.PurchaseId, PurchaseConstants.OrderType);
            bool pAllOk = pDoc != null && pDoc.Lines.Count == 2 && pDefaultA4;
            bool pQtyRawOk = false;
            bool pQ3Ok = true;
            bool pA4DetailsOk = false;
            string pErr = "";

            if (pDoc != null)
            {
                using (PrintJobData job = StockPrintDataBuilder.Build(pDoc, company, adminSession.DisplayName, true))
                {
                    DataTable dt = job.DataSet.Tables["Table0"];
                    pQtyRawOk = dt.Rows.Count == 2
                        && Convert.ToString(dt.Rows[0]["DMATHANG_NAME"]) == "Sữa đặc 2 ĐVT"
                        && Convert.ToString(dt.Rows[1]["DMATHANG_NAME"]) == "Trà xanh nguyên liệu"
                        && Convert.ToDecimal(dt.Rows[0]["SLNHAPCHUAQUYDOI"]) == 2m
                        && Convert.ToDecimal(dt.Rows[0]["SLNHAP"]) == 24m
                        && Convert.ToString(dt.Rows[0]["DDONVITINH_NAME"]) == "ThùngIP"
                        && Convert.ToString(job.Parameters["DKHOHANG2_NAME"]) == "KHO NHẬP IN PHIẾU"
                        && Convert.ToString(job.Parameters["DNHACUNGCAP_NAME"]) == "NCC In Phiếu"
                        && Convert.ToString(job.Parameters["DNHACUNGCAP_DIACHI"]) == "45 Nguyễn Huệ"
                        && Convert.ToString(job.Parameters["DNHACUNGCAP_DIENTHOAI"]) == "0901234567";

                    for (int i = 0; i < pOrdered.Count; i++)
                    {
                        Report rpt;
                        string err;
                        if (!FastReportEngine.TryPrepare(pOrdered[i], job, out rpt, out err))
                        {
                            pAllOk = false;
                            pErr += pOrdered[i].Name + ":" + SingleLineDetail(err) + "; ";
                            continue;
                        }
                        using (rpt)
                        {
                            List<KeyValuePair<string, string>> texts = FastReportEngine.ExtractPreparedPageTexts(rpt);
                            if (rpt.PreparedPages.Count < 1) pAllOk = false;
                            if (HasDuplicateDongChan(texts)) pQ3Ok = false;
                            if (pOrdered[i].Name.IndexOf("A4", StringComparison.OrdinalIgnoreCase) >= 0)
                            {
                                bool orderOk = IndexOfText(texts, "Sữa đặc 2 ĐVT") >= 0
                                    && IndexOfText(texts, "Trà xanh nguyên liệu") > IndexOfText(texts, "Sữa đặc 2 ĐVT");
                                bool hasWh = PageTextsContain(texts, "KHO NHẬP IN PHIẾU");
                                bool hasTotal = PageTextsContain(texts, "398");
                                bool hasSingleWords = PageTextsContain(texts, "đồng chẵn") && !HasDuplicateDongChan(texts);
                                bool hasUnitBig = PageTextsContain(texts, "ThùngIP") && !texts.Exists(kv => (kv.Value ?? "").Trim() == "24"); // số tiền như 240,000 vẫn chứa "24"
                                pA4DetailsOk = orderOk && hasWh && hasTotal && hasSingleWords && hasUnitBig;
                            }
                        }
                    }
                }
            }
            Check("In phiếu (TC1-3 & Q3 Nhập kho): dựng đủ mẫu 24399cd6, chọn sẵn A4, đúng thứ tự & SL chưa quy đổi (2 ThùngIP), kho DKHOHANG2, Q3 1 lần đồng chẵn",
                pAllOk && pQtyRawOk && pQ3Ok && pA4DetailsOk,
                SingleLineDetail("cnt=" + pOrdered.Count + ", all=" + pAllOk + ", raw=" + pQtyRawOk + ", q3=" + pQ3Ok + ", a4=" + pA4DetailsOk + (pErr.Length > 0 ? ", " + pErr : "")));

            // 2. Phiếu xuất kho (1f13b546): dựng mọi mẫu, kho xuất DKHOHANG_NAME, SLXUATCHUAQUYDOI = 3, không lặp đồng chẵn.
            StockPrintDocument eDoc = docRepo.LoadStockDocumentForPrint(fx.ExportId, StockDocumentConstants.ExportOrderType);
            bool eAllOk = eDoc != null && eDoc.Lines.Count == 2 && eTpls.Count >= 4;
            bool eQ3Ok = true;
            bool eDetailsOk = false;
            string eErr = "";
            if (eDoc != null)
            {
                using (PrintJobData job = StockPrintDataBuilder.Build(eDoc, company, adminSession.DisplayName, true))
                {
                    DataTable dt = job.DataSet.Tables["Table0"];
                    bool eDataOk = dt.Rows.Count == 2
                        && Convert.ToDecimal(dt.Rows[0]["SLXUATCHUAQUYDOI"]) == 3m
                        && Convert.ToDecimal(dt.Rows[0]["SLXUAT"]) == 36m
                        && Convert.ToString(job.Parameters["DKHOHANG_NAME"]) == "KHO XUẤT IN PHIẾU";
                    eAllOk = eAllOk && eDataOk;
                    for (int i = 0; i < eTpls.Count; i++)
                    {
                        Report rpt;
                        string err;
                        if (!FastReportEngine.TryPrepare(eTpls[i], job, out rpt, out err))
                        {
                            eAllOk = false;
                            eErr += eTpls[i].Name + ":" + SingleLineDetail(err) + "; ";
                            continue;
                        }
                        using (rpt)
                        {
                            List<KeyValuePair<string, string>> texts = FastReportEngine.ExtractPreparedPageTexts(rpt);
                            if (rpt.PreparedPages.Count < 1) eAllOk = false;
                            if (HasDuplicateDongChan(texts)) eQ3Ok = false;
                            if (PageTextsContain(texts, "PX26/IP001") && PageTextsContain(texts, "Sữa đặc 2 ĐVT") && PageTextsContain(texts, "530"))
                                eDetailsOk = true;
                        }
                    }
                }
            }
            Check("In phiếu (TC1-3 & Q3 Xuất kho): dựng đủ mẫu 1f13b546, SL chưa quy đổi (3 ThùngIP), kho xuất DKHOHANG, Q3 1 lần đồng chẵn",
                eAllOk && eQ3Ok && eDetailsOk,
                SingleLineDetail("cnt=" + eTpls.Count + ", all=" + eAllOk + ", q3=" + eQ3Ok + ", det=" + eDetailsOk + (eErr.Length > 0 ? ", " + eErr : "")));

            // 3. Phiếu chuyển kho (cc92bb29): chỉ lấy 2 dòng nhập (bỏ 2 dòng xuất đối ứng), đủ 2 kho DKHOHANG & DKHOHANG2, Q3 1 lần đồng chẵn.
            StockPrintDocument tDoc = docRepo.LoadStockDocumentForPrint(fx.TransferId, StockDocumentConstants.TransferOrderType);
            bool tAllOk = tDoc != null && tDoc.Lines.Count == 2 && tTpls.Count >= 1;
            bool tQ3Ok = true;
            bool tDetailsOk = false;
            string tErr = "";
            if (tDoc != null)
            {
                using (PrintJobData job = StockPrintDataBuilder.Build(tDoc, company, adminSession.DisplayName, true))
                {
                    DataTable dt = job.DataSet.Tables["Table0"];
                    bool tDataOk = dt.Rows.Count == 2
                        && Convert.ToDecimal(dt.Rows[0]["SLNHAPCHUAQUYDOI"]) == 2m
                        && Convert.ToString(job.Parameters["DKHOHANG_NAME"]) == "KHO XUẤT IN PHIẾU"
                        && Convert.ToString(job.Parameters["DKHOHANG2_NAME"]) == "KHO NHẬP IN PHIẾU";
                    tAllOk = tAllOk && tDataOk;
                    for (int i = 0; i < tTpls.Count; i++)
                    {
                        Report rpt;
                        string err;
                        if (!FastReportEngine.TryPrepare(tTpls[i], job, out rpt, out err))
                        {
                            tAllOk = false;
                            tErr += tTpls[i].Name + ":" + SingleLineDetail(err) + "; ";
                            continue;
                        }
                        using (rpt)
                        {
                            List<KeyValuePair<string, string>> texts = FastReportEngine.ExtractPreparedPageTexts(rpt);
                            if (rpt.PreparedPages.Count < 1) tAllOk = false;
                            if (HasDuplicateDongChan(texts)) tQ3Ok = false;
                            int countItem1 = CountTextMatches(texts, "Sữa đặc 2 ĐVT");
                            if (countItem1 == 1 && PageTextsContain(texts, "KHO XUẤT IN PHIẾU")
                                && PageTextsContain(texts, "KHO NHẬP IN PHIẾU") && PageTextsContain(texts, "400"))
                                tDetailsOk = true;
                        }
                    }
                }
            }
            Check("In phiếu (TC1-3 & Q3 Chuyển kho): dựng mẫu cc92bb29, không nhân đôi dòng đối ứng (2 dòng), đủ 2 kho, Q3 1 lần đồng chẵn",
                tAllOk && tQ3Ok && tDetailsOk,
                SingleLineDetail("cnt=" + tTpls.Count + ", lines=" + (tDoc == null ? -1 : tDoc.Lines.Count) + ", all=" + tAllOk + ", q3=" + tQ3Ok + ", det=" + tDetailsOk + (tErr.Length > 0 ? ", " + tErr : "")));

            // 4. Phiếu kiểm kê (93d9d7d4): bỏ mẫu A5 rỗng, dựng mẫu A4, giữ dòng chênh lệch = 0, Total SUMSLHT/SUMSLTT tự cộng.
            StockPrintDocument kDoc = docRepo.LoadStockDocumentForPrint(fx.StockTakeId, StockTakeConstants.OrderType);
            bool kAllOk = kDoc != null && kDoc.Lines.Count == 2 && kNonEmpty;
            bool kDetailsOk = false;
            string kErr = "";
            if (kDoc != null)
            {
                decimal sumHt = kDoc.Lines[0].SlHeThong + kDoc.Lines[1].SlHeThong;
                decimal sumTt = kDoc.Lines[0].SlThucTe + kDoc.Lines[1].SlThucTe;
                using (PrintJobData job = StockPrintDataBuilder.Build(kDoc, company, adminSession.DisplayName, true))
                {
                    bool noSumParam = !job.Parameters.ContainsKey("SUMSLHT") && !job.Parameters.ContainsKey("SUMSLTT");
                    kAllOk = kAllOk && noSumParam;
                    for (int i = 0; i < kTpls.Count; i++)
                    {
                        Report rpt;
                        string err;
                        if (!FastReportEngine.TryPrepare(kTpls[i], job, out rpt, out err))
                        {
                            kAllOk = false;
                            kErr += kTpls[i].Name + ":" + SingleLineDetail(err) + "; ";
                            continue;
                        }
                        using (rpt)
                        {
                            List<KeyValuePair<string, string>> texts = FastReportEngine.ExtractPreparedPageTexts(rpt);
                            if (rpt.PreparedPages.Count < 1) kAllOk = false;
                            if (PageTextsContain(texts, "KK26/IP001")
                                && PageTextsContain(texts, "Sữa đặc 2 ĐVT")
                                && PageTextsContain(texts, "Trà xanh nguyên liệu")
                                && PageTextsContain(texts, "KHO NHẬP IN PHIẾU")
                                && PageTextsContain(texts, sumHt.ToString("0"))
                                && PageTextsContain(texts, sumTt.ToString("0")))
                            {
                                kDetailsOk = true;
                            }
                        }
                    }
                }
            }
            Check("In phiếu (TC1-3 Kiểm kê): bỏ A5 rỗng, dựng mẫu 93d9d7d4, đủ 2 dòng gồm dòng khớp tồn, Total SUMSLHT/SUMSLTT tự cộng",
                kAllOk && kDetailsOk,
                SingleLineDetail("cnt=" + kTpls.Count + ", all=" + kAllOk + ", det=" + kDetailsOk + (kErr.Length > 0 ? ", " + kErr : "")));

            // 5. Q2 (TC5 Quyền Xem giá nhập): khi không có quyền, giá KHÔNG được đưa vào DataSet (DBNull) hay Parameters (null), trang in trống tiền & tiền bằng chữ.
            TestNoBuyPricePermissionQ2(db, pDoc, eDoc, tDoc, pOrdered, eTpls, tTpls, company, fx);

            // 6. TC4: Phiếu kho chưa lưu / đã xóa không in được, báo một câu rõ.
            var coord = new DocumentPrintCoordinator();
            var recErr = new CapturingPrintOutputRecorder();
            string mP = null, mE = null, mT = null, mK = null;
            bool rP = coord.PrintPurchase(null, null, db, adminSession, "khong-ton-tai", true, recErr, null, null, delegate (string m) { mP = m; });
            bool rE = coord.PrintStockDocument(null, null, db, adminSession, StockDocumentKind.Export, "", true, recErr, null, null, delegate (string m) { mE = m; });
            bool rT = coord.PrintStockDocument(null, null, db, adminSession, StockDocumentKind.Transfer, "khong-ton-tai", true, recErr, null, null, delegate (string m) { mT = m; });
            bool rK = coord.PrintStockTake(null, null, db, adminSession, "khong-ton-tai", true, recErr, null, null, delegate (string m) { mK = m; });
            Check("In phiếu (TC4 Phiếu kho chưa lưu/đã xóa): cả 4 loại trả false và báo câu chuẩn",
                !rP && !rE && !rT && !rK
                && mP == PurchaseConstants.NotFound
                && mE == StockDocumentConstants.ExportNotFound
                && mT == StockDocumentConstants.TransferNotFound
                && mK == StockTakeConstants.NotFound,
                SingleLineDetail("mP=" + (mP ?? "") + ", mK=" + (mK ?? "")));
        }

        private static void TestNoBuyPricePermissionQ2(
            string db,
            StockPrintDocument pDoc,
            StockPrintDocument eDoc,
            StockPrintDocument tDoc,
            List<PrintTemplateRecord> pTpls,
            List<PrintTemplateRecord> eTpls,
            List<PrintTemplateRecord> tTpls,
            CompanyPrintInfo company,
            VoucherStockPrintFixture fx)
        {
            bool dataStrippedOk = true;
            bool renderedCleanOk = true;
            string errDetail = "";

            StockPrintDocument[] docs = { pDoc, eDoc, tDoc };
            List<PrintTemplateRecord>[] tplGroups = { pTpls, eTpls, tTpls };
            string[] forbiddenMoneyStrings = { "120.000", "120,000", "240.000", "240,000", "398.420", "398,420", "150.000", "530.000", "400.000", "đồng chẵn" };

            for (int g = 0; g < docs.Length; g++)
            {
                if (docs[g] == null) { dataStrippedOk = false; continue; }
                using (PrintJobData job = StockPrintDataBuilder.Build(docs[g], company, "Nhân viên kho", false))
                {
                    if (!job.HideMoneyFields) dataStrippedOk = false;
                    foreach (string pk in new[] { "TIENHANG", "TILEGIAMGIA", "TIENGIAMGIA", "TILETHUE", "TIENTHUE", "PHIVANCHUYEN", "TONGCONG" })
                    {
                        if (job.Parameters[pk] != null)
                            dataStrippedOk = false;
                    }
                    DataTable dt = job.DataSet.Tables["Table0"];
                    foreach (DataRow r in dt.Rows)
                    {
                        if (!(r["DONGIA"] is DBNull) || !(r["THANHTIEN"] is DBNull) || !(r["TILEGIAMGIA"] is DBNull))
                            dataStrippedOk = false;
                    }

                    for (int t = 0; t < tplGroups[g].Count; t++)
                    {
                        Report rpt;
                        string err;
                        if (!FastReportEngine.TryPrepare(tplGroups[g][t], job, out rpt, out err))
                        {
                            renderedCleanOk = false;
                            errDetail += tplGroups[g][t].Name + ":" + SingleLineDetail(err) + "; ";
                            continue;
                        }
                        using (rpt)
                        {
                            List<KeyValuePair<string, string>> texts = FastReportEngine.ExtractPreparedPageTexts(rpt);
                            if (!PageTextsContain(texts, "Sữa đặc 2 ĐVT"))
                                renderedCleanOk = false;
                            for (int f = 0; f < forbiddenMoneyStrings.Length; f++)
                            {
                                if (PageTextsContain(texts, forbiddenMoneyStrings[f]))
                                {
                                    renderedCleanOk = false;
                                    errDetail += tplGroups[g][t].Name + " lộ " + forbiddenMoneyStrings[f] + "; ";
                                }
                            }
                        }
                    }
                }
            }

            // Kiểm qua DocumentPrintCoordinator với session không có quyền Xem giá nhập.
            var noBuyPerms = new FunctionPermissions(false);
            noBuyPerms.Add("fn_pn_ip", PurchaseConstants.FunctionName, RoleModes.View);
            var noBuySess = new UserSession
            {
                UserId = "u_nobuy_ip", UserName = "u_nobuy_ip", DisplayName = "Thủ kho không xem giá",
                IsAdmin = false, DatabasePath = db, Permissions = noBuyPerms
            };
            var rec = new CapturingPrintOutputRecorder();
            bool coordPrinted = new DocumentPrintCoordinator().PrintPurchase(
                null, null, db, noBuySess, fx.PurchaseId, true, rec, null, null, null);
            bool coordClean = coordPrinted && rec.PrintCount == 1
                && PageTextsContain(rec.LastPageTexts, "Sữa đặc 2 ĐVT")
                && !PageTextsContain(rec.LastPageTexts, "398")
                && !PageTextsContain(rec.LastPageTexts, "120.000")
                && !PageTextsContain(rec.LastPageTexts, "đồng chẵn");

            Check("In phiếu (Q2 quyền Xem giá nhập): không đưa giá vào DataSet/Parameters (DBNull/null), dựng được mọi mẫu kho với giá và tiền bằng chữ trống",
                dataStrippedOk && renderedCleanOk && coordClean,
                SingleLineDetail("data=" + dataStrippedOk + ", render=" + renderedCleanOk + ", coord=" + coordClean + (errDetail.Length > 0 ? ", " + errDetail : "")));
        }

        private static int IndexOfText(List<KeyValuePair<string, string>> texts, string needle)
        {
            if (texts == null || string.IsNullOrEmpty(needle))
                return -1;
            for (int i = 0; i < texts.Count; i++)
            {
                if ((texts[i].Value ?? "").IndexOf(needle, StringComparison.OrdinalIgnoreCase) >= 0)
                    return i;
            }
            return -1;
        }

        private static int CountTextMatches(List<KeyValuePair<string, string>> texts, string needle)
        {
            if (texts == null || string.IsNullOrEmpty(needle))
                return 0;
            int count = 0;
            for (int i = 0; i < texts.Count; i++)
            {
                if ((texts[i].Value ?? "").IndexOf(needle, StringComparison.OrdinalIgnoreCase) >= 0)
                    count++;
            }
            return count;
        }
    }
}
