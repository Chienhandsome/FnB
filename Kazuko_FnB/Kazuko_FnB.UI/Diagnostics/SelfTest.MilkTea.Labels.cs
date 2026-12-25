using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using FastReport;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Services.MilkTea;
using Kazuko_FnB.UI.Printing;

namespace Kazuko_FnB.UI.Diagnostics
{
    public static partial class SelfTest
    {
        /// <summary>
        /// Kiểm thử tự động Kivaro Trà Sữa đợt 3 (Tem ly):
        /// D1 (3 ly -> 1/3..3/3, gọi thêm 1 ly -> chỉ 1 tem), SL 1.5 -> 2 tem, SL âm -> không ra tem vẫn ra phiếu hủy,
        /// D3 (lỗi máy in tem -> không ghi TINCHEBIEN, không KDS, lần sau ra lại),
        /// D4 (ly dài nhất cả 50x30 và 40x30 vẫn đủ size/đường/đá/topping, chỉ cắt ghi chú),
        /// món thường ở trạm chỉ tem vẫn ra phiếu, #027 từ số hóa đơn, in lại tem, nâng cấp v1->v2 và UI cài đặt.
        /// Tuyệt đối không in ra máy in thật (luôn dùng FakeCupLabelPrinter và FakePaperOutput).
        /// </summary>
        private static void MilkTeaLabelTests(string sourceDb)
        {
            MilkTeaLabelBuilderAndRendererTests();
            MilkTeaLabelStoreUpgradeAndUiTests(sourceDb);
            MilkTeaLabelFlowAndReprintTests(sourceDb);
        }

        private sealed class FakeCupLabelPrinter : ICupLabelPrinter
        {
            public bool FailNext { get; set; }
            public string FailMessage { get; set; }
            public List<CupLabelData> PrintedLabels { get; private set; }
            public List<string> PrintedPrinters { get; private set; }

            public FakeCupLabelPrinter()
            {
                PrintedLabels = new List<CupLabelData>();
                PrintedPrinters = new List<string>();
            }

            public bool PrintLabels(string stationName, string printerName, IList<CupLabelData> labels, out string errorMessage)
            {
                errorMessage = null;
                if (FailNext)
                {
                    errorMessage = string.IsNullOrEmpty(FailMessage)
                        ? ("Trạm \"" + stationName + "\": máy in tem \"" + (printerName ?? "") + "\" đã tắt.")
                        : FailMessage;
                    return false;
                }
                if (labels != null)
                {
                    for (int i = 0; i < labels.Count; i++)
                        PrintedLabels.Add(labels[i]);
                }
                PrintedPrinters.Add(printerName ?? "");
                return true;
            }
        }

        private sealed class FakeKitchenPaperOutput : IPrintOutputHandler
        {
            public int PrintCount { get; private set; }
            public List<string> PrintedPrinters { get; private set; }
            public List<string> Errors { get; private set; }

            public FakeKitchenPaperOutput()
            {
                PrintedPrinters = new List<string>();
                Errors = new List<string>();
            }

            public void ShowPreview(IWin32Window owner, Report preparedReport, PrintTemplateRecord template, string title) { }
            public void PrintToPrinter(Report preparedReport, PrintTemplateRecord template, string printerName)
            {
                PrintCount++;
                PrintedPrinters.Add(printerName ?? "");
            }
            public string PromptSaveFile(IWin32Window owner, PrintActionKind exportKind, string defaultFileName) { return null; }
            public void ExportExcel(Report preparedReport, PrintTemplateRecord template, string filePath) { }
            public void ExportPdf(Report preparedReport, PrintTemplateRecord template, string filePath) { }
            public bool ConfirmOpenFile(IWin32Window owner, string filePath) { return false; }
            public void OpenFile(string filePath) { }
            public void ShowError(IWin32Window owner, string message) { Errors.Add(message ?? ""); }
            public void ShowInfo(IWin32Window owner, string message) { }
        }

        private static void MilkTeaLabelBuilderAndRendererTests()
        {
            // 1. #027 từ số hóa đơn (khu vực Tại quầy), đơn bàn dùng tên bàn, đánh số i/N liên tục qua 2 trạm, SL 1.5 -> 2 tem, SL âm -> 0 tem + ra phiếu.
            MilkTeaCatalogSnapshot cat = BuildDialogTestCatalog();
            var plan = new KitchenPrintPlan
            {
                Ok = true,
                BillId = "B1",
                BillName = "251200027",
                TableName = "Quầy 1",
                AreaId = MilkTeaConstants.CounterAreaId,
                Batches = new List<KitchenPrintBatch>
                {
                    new KitchenPrintBatch
                    {
                        StationId = "ST-1",
                        Caption = "Quầy trà",
                        Items = new List<KitchenPendingItem>
                        {
                            new KitchenPendingItem { ProductId = "ITEM-L", ItemName = "Trà sữa truyền thống (L)", Note = "50% đường, Ít đá, + Trân châu x2, ít ngọt", UnitPrice = 48000m, Quantity = 1.5m },
                            new KitchenPendingItem { ProductId = "ITEM-M", ItemName = "Trà sữa truyền thống (M)", Note = "100% đường, Đá thường", UnitPrice = 30000m, Quantity = -1m },
                            new KitchenPendingItem { ProductId = "CAKE-1", ItemName = "Bánh ngọt", Note = "", UnitPrice = 20000m, Quantity = 1m }
                        }
                    },
                    new KitchenPrintBatch
                    {
                        StationId = "ST-2",
                        Caption = "Quầy 2",
                        Items = new List<KitchenPendingItem>
                        {
                            new KitchenPendingItem { ProductId = "ITEM-M", ItemName = "Trà sữa truyền thống (M)", Note = "70% đường, Không đá", BillUnitPrice = 30000m, Quantity = 1m }
                        }
                    }
                }
            };
            var cfg = new Dictionary<string, StationLabelSetting>(StringComparer.Ordinal)
            {
                { "ST-1", new StationLabelSetting { StationId = "ST-1", OutputMode = CupLabelOutputMode.LabelOnly, LabelSize = CupLabelSize.Size50x30, LabelPrinterName = "LP-1", ShowPrice = true } },
                { "ST-2", new StationLabelSetting { StationId = "ST-2", OutputMode = CupLabelOutputMode.Both, LabelSize = CupLabelSize.Size40x30, LabelPrinterName = "LP-2", ShowPrice = false } }
            };

            DateTime at = new DateTime(2026, 12, 25, 14, 5, 0);
            CupLabelPlan built = CupLabelBuilder.Build(plan, cat, cfg, at);
            CupLabelBatchPlan b1 = built.ByStationId["ST-1"];
            CupLabelBatchPlan b2 = built.ByStationId["ST-2"];

            bool counterOk = built.TotalLabels == 3
                && b1.Labels.Count == 2 && b2.Labels.Count == 1
                && b1.Labels[0].HeaderLeft == "#027"
                && b1.Labels[0].CounterText == "1/3" && b1.Labels[1].CounterText == "2/3" && b2.Labels[0].CounterText == "3/3"
                && CupLabelBuilder.FormatCounterOrderNumber("HD-7") == "#007"
                && CupLabelBuilder.FormatHeaderLeft("AREA-OTHER", "Bàn 5", "251200027") == "Bàn 5";

            bool contentOk = b1.Labels[0].ProductTitle == "TRÀ SỮA TRUYỀN THỐNG (L)"
                && b1.Labels[0].OptionsLine == "50% đường, Ít đá"
                && b1.Labels[0].ToppingsLine == "+ Trân châu x2"
                && b1.Labels[0].NoteLine == "Ghi chú: ít ngọt"
                && b1.Labels[0].PriceText == "48,000"
                && b1.Labels[0].TimeText == "25/12 14:05"
                && b2.Labels[0].PriceText == ""
                && b1.PaperItems.Count == 2
                && b1.PaperItems.Exists(x => x.ProductId == "ITEM-M" && x.Quantity == -1m)
                && b1.PaperItems.Exists(x => x.ProductId == "CAKE-1")
                && b2.PaperItems.Count == 1;

            Check("Trà sữa [CupLabelBuilder / #027 / SL 1.5 / SL âm]: #027 từ BillName, i/N liên tục 1/3..3/3 qua 2 trạm, SL 1.5 ra 2 tem, SL âm và món thường vẫn ra phiếu",
                counterOk && contentOk,
                SingleLine("total=" + built.TotalLabels + ", hdr=" + (b1.Labels.Count > 0 ? b1.Labels[0].HeaderLeft : "")
                    + ", paper1=" + b1.PaperItems.Count + ", title=" + (b1.Labels.Count > 0 ? b1.Labels[0].ProductTitle : "")));

            // 2. Tiêu chí D4: ly dài nhất trên cả hai khổ 50x30 và 40x30 vừa chiều cao (FitsHeight & mọi dòng YMm + HeightMm <= HeightMm), giữ đủ size/đường/đá/topping, chỉ cắt/bỏ ghi chú.
            bool d4Ok50 = CheckLongCupLayout(CupLabelSize.Size50x30, false);
            bool d4Ok40 = CheckLongCupLayout(CupLabelSize.Size40x30, false);
            bool d4Trunc50 = CheckLongCupLayout(CupLabelSize.Size50x30, true);
            bool d4Trunc40 = CheckLongCupLayout(CupLabelSize.Size40x30, true);
            Check("Trà sữa [D4 Bố cục tem 50x30 & 40x30]: vừa khổ (FitsHeight, mọi dòng YMm+HeightMm <= HeightMm), giữ đủ size/đường/đá/topping, ghi chú dài thật sự bị cắt/bỏ (NoteTruncated)",
                d4Ok50 && d4Ok40 && d4Trunc50 && d4Trunc40,
                SingleLine("50x30=" + d4Ok50 + ", 40x30=" + d4Ok40 + ", trunc50=" + d4Trunc50 + ", trunc40=" + d4Trunc40));

            // 3. Kiểm tra ValidatePrinter: thiếu tên, không nằm trong danh sách cài đặt, IsValid=false đều báo rõ tên trạm & tên máy in.
            string matched, errEmpty, errMissing, errInvalid;
            bool v1 = !PrintDocumentCupLabelPrinter.ValidatePrinter("Quầy bar", "", new[] { "XP-350B" }, _ => true, out matched, out errEmpty);
            bool v2 = !PrintDocumentCupLabelPrinter.ValidatePrinter("Quầy bar", "XP-OFF", new[] { "XP-350B" }, _ => true, out matched, out errMissing);
            bool v3 = !PrintDocumentCupLabelPrinter.ValidatePrinter("Quầy bar", "XP-350B", new[] { "XP-350B" }, _ => false, out matched, out errInvalid);
            Check("Trà sữa [CupLabelPrinter kiểm máy in]: máy in tem trống, không cài đặt hoặc IsValid=false đều báo rõ tên trạm và tên máy in",
                v1 && (errEmpty ?? "").Contains("Quầy bar")
                && v2 && (errMissing ?? "").Contains("Quầy bar") && (errMissing ?? "").Contains("XP-OFF")
                && v3 && (errInvalid ?? "").Contains("Quầy bar") && (errInvalid ?? "").Contains("XP-350B"),
                SingleLine("e1=" + (errEmpty ?? "") + " | e2=" + (errMissing ?? "") + " | e3=" + (errInvalid ?? "")));
        }

        private static bool CheckLongCupLayout(CupLabelSize size, bool requireTruncatedNote)
        {
            string noteText = requireTruncatedNote
                ? "Ghi chú: khách yêu cầu đóng nắp thật chặt, tách riêng túi đá, không lấy túi nilon, kèm hai ống hút to và giấy ăn, giao trước cổng bảo vệ gọi điện thoại hai lần khi tới nơi để xuống nhận ngay lập tức trong giờ nghỉ trưa hôm nay"
                : "Ghi chú: khách yêu cầu đóng nắp thật chặt, tách riêng túi đá, kèm ống hút to và giấy ăn mang về ngay lúc giao hàng";

            var data = new CupLabelData
            {
                LabelSize = size,
                ShowPrice = true,
                HeaderLeft = "#027",
                Index = 1,
                TotalCount = 3,
                ProductTitle = "TRÀ SỮA Ô LONG KEM PHÔ MAI NƯỚNG ĐẶC BIỆT (XL)",
                OptionsLine = "100% đường, Đá thường",
                ToppingsLine = "+ Trân châu đen x2, + Thạch dừa x2, + Pudding trứng",
                NoteLine = noteText,
                PriceText = "62,000",
                TimeText = "25/12 14:05"
            };

            CupLabelLayout layout;
            bool hasBlackPixels = false;
            using (Bitmap bmp = CupLabelRenderer.RenderToBitmap(data, out layout, 203f))
            {
                for (int y = 0; y < bmp.Height && !hasBlackPixels; y += 3)
                {
                    for (int x = 0; x < bmp.Width; x += 3)
                    {
                        Color c = bmp.GetPixel(x, y);
                        if (c.R < 64 && c.G < 64 && c.B < 64)
                        {
                            hasBlackPixels = true;
                            break;
                        }
                    }
                }
            }

            bool allLinesWithinHeight = layout.Lines.Count > 0;
            for (int i = 0; i < layout.Lines.Count; i++)
            {
                CupLabelPlacedLine ln = layout.Lines[i];
                if (ln.YMm < 0f || ln.YMm + ln.HeightMm > layout.HeightMm + 0.05f)
                {
                    allLinesWithinHeight = false;
                    break;
                }
            }

            string titleJoined = JoinLinesByRole(layout, CupLabelLineRole.Title);
            string optJoined = JoinLinesByRole(layout, CupLabelLineRole.Options);
            string topJoined = JoinLinesByRole(layout, CupLabelLineRole.Toppings);
            string noteJoined = JoinLinesByRole(layout, CupLabelLineRole.Note);

            bool coreIntact = titleJoined.Contains("(XL)")
                && optJoined.Contains("100% đường") && optJoined.Contains("Đá thường")
                && topJoined.Contains("+ Trân châu đen x2")
                && topJoined.Contains("+ Thạch dừa x2")
                && topJoined.Contains("+ Pudding trứng");
            bool noteHandled = requireTruncatedNote
                ? (layout.NoteTruncated && (layout.NoteDropped || noteJoined.EndsWith("…", StringComparison.Ordinal)))
                : (!layout.NoteTruncated || layout.NoteDropped || noteJoined.EndsWith("…", StringComparison.Ordinal));

            return layout.FitsHeight
                && allLinesWithinHeight
                && layout.BodyFontSizePt >= CupLabelRenderer.MinFontSizePt
                && coreIntact
                && noteHandled
                && hasBlackPixels;
        }

        private static string JoinLinesByRole(CupLabelLayout layout, CupLabelLineRole role)
        {
            var parts = new List<string>();
            for (int i = 0; i < layout.Lines.Count; i++)
            {
                if (layout.Lines[i].Role == role && !string.IsNullOrEmpty(layout.Lines[i].LeftText))
                    parts.Add(layout.Lines[i].LeftText);
            }
            return string.Join(" ", parts.ToArray());
        }

        private static void MilkTeaLabelFlowAndReprintTests(string sourceDb)
        {
            WithClonedMilkTeaDb(sourceDb, "labels", (db, tempDir) =>
            {
                ConfigureOrderTestConfig(db);
                // Bật lưu vết để kiểm ca "In lại tem" ghi đúng vào TLUUVET.
                new ConfigRepository(db).Save(new[]
                {
                    new ConfigChange { Name = ActivityConstants.ConfigKey, DataType = 3, IntValue = ActivityConstants.ConfigEnabledValue }
                }, "selftest");
                SystemConfig.Reload(db);

                var admin = new UserSession
                {
                    UserId = "st-lbl-admin", UserName = "st_lbl", DisplayName = "Admin LBL",
                    IsAdmin = true, DatabasePath = db, Permissions = new FunctionPermissions(true)
                };
                AppSession.Current = admin;
                KitchenStationCache.Invalidate();

                string tag = "LBL-" + Guid.NewGuid().ToString("N").Substring(0, 6);
                string storeId = DbHelper.Read(db, conn => DbHelper.Str(DbHelper.Scalar(conn, null, "SELECT FIRST 1 ID FROM DCUAHANG WHERE STATUS = 30")));
                string unitId = DbHelper.Read(db, conn => DbHelper.Str(DbHelper.Scalar(conn, null, "SELECT FIRST 1 ID FROM DDONVITINH WHERE STATUS = 30")));
                string groupId = DbHelper.Read(db, conn => DbHelper.Str(DbHelper.Scalar(conn, null, "SELECT FIRST 1 ID FROM DNHOMMATHANG WHERE STATUS = 30 AND COALESCE(DLOAIDOID, '1') = '1'")));
                string whId = DbHelper.NewId(), areaId = DbHelper.NewId(), tbId = DbHelper.NewId();
                BookingExec(db, "INSERT INTO DKHOHANG (ID, NAME, STATUS, DCUAHANGID, CHOPHEPAMKHO, USERCREATEDID, TIMECREATED) VALUES (@I, @N, 30, @S, 30, 'selftest', CURRENT_TIMESTAMP)", "@I", whId, "@N", "Kho " + tag, "@S", storeId);
                InsertOrderTestArea(db, areaId, "KV " + tag, whId, "1");
                InsertOrderTestTable(db, tbId, "B-" + tag, areaId);

                string idSzL = DbHelper.NewId(), idTop = DbHelper.NewId(), idCake = DbHelper.NewId();
                InsertOrderTestItem(db, idSzL, unitId, groupId, "1", tag + "-L", "Trà sữa L " + tag, 38000m, 42000m, 12000m);
                InsertOrderTestItem(db, idTop, unitId, groupId, "0", tag + "-TC", "Trân châu " + tag, 5000m, 6000m, 1500m);
                InsertOrderTestItem(db, idCake, unitId, groupId, "0", tag + "-CK", "Bánh " + tag, 20000m, 20000m, 8000m);

                // Tạo trạm chế biến KHÔNG đặt máy in phiếu, bật KDS + Chỉ ra tem (LabelOnly) với máy in tem "XP-LABEL".
                var stSvc = new KitchenStationService(db);
                string stErr;
                string stId = stSvc.SaveStation(new KitchenStation
                {
                    Name = "Quầy tem " + tag,
                    PrinterName = "",
                    Copies = 1,
                    Active = true,
                    DisplayMode = KitchenDisplayMode.PaperAndScreen
                }, out stErr);
                stSvc.SaveGroupSetting(groupId, stId, null);

                var lblSvc = new MilkTeaLabelSettingService(db, isMilkTeaEnabled: true);
                string lblErr;
                lblSvc.Save(new StationLabelSetting
                {
                    StationId = stId,
                    OutputMode = CupLabelOutputMode.LabelOnly,
                    LabelSize = CupLabelSize.Size50x30,
                    LabelPrinterName = "XP-LABEL",
                    ShowPrice = true
                }, "Quầy tem " + tag, out lblErr, admin);

                var mtSvc = new MilkTeaService(db, isMilkTeaEnabled: true);
                string topErr;
                mtSvc.SaveToppings(new List<MilkTeaTopping> { new MilkTeaTopping { ProductId = idTop, MaxPerCup = 3 } }, out topErr, admin);
                MilkTeaProductSaveResult pRes = mtSvc.SaveProduct(new MilkTeaProduct
                {
                    Name = "Trà sữa " + tag, UsesSugar = true, UsesIce = true,
                    Sizes = new List<MilkTeaSize> { new MilkTeaSize { ProductId = idSzL, SizeName = "L", IsDefault = true } },
                    ToppingProductIds = new List<string> { idTop }
                }, admin);
                MilkTeaCatalogSnapshot cat = mtSvc.LoadCatalog(forSale: false);
                MilkTeaProduct mtProd = cat.Products.Find(p => p.Id == pRes.SavedId);
                MilkTeaOption s50 = cat.Options.Find(o => o.Group == MilkTeaOptionGroupKind.Sugar && o.Name == "50%");
                MilkTeaOption iLess = cat.Options.Find(o => o.Group == MilkTeaOptionGroupKind.Ice && o.Name == "Ít đá");

                var ts = new TableService(admin) { MilkTeaPrintOverrideForTest = true };
                ServiceOpResult open = ts.OpenTable(tbId);
                string billId = open.Bill.Id;
                ts.AddCup(billId, tbId, new MilkTeaCupChoice
                {
                    Product = mtProd, Size = mtProd.Sizes[0], SugarOption = s50, IceOption = iLess,
                    Toppings = new List<MilkTeaToppingChoice> { new MilkTeaToppingChoice { Topping = cat.Toppings[0], Quantity = 2 } },
                    CupCount = 3m
                });

                // 1. Tiêu chí D3: máy in tem lỗi -> không in phiếu, không ghi TINCHEBIEN, không gửi KDS; bật lại gửi lần nữa -> ra đủ 3 tem 1/3..3/3, bỏ qua PrinterMissing của máy in phiếu!
                var fakeLbl = new FakeCupLabelPrinter { FailNext = true };
                var fakePaper = new FakeKitchenPaperOutput();
                var coord = new KitchenPrintCoordinator
                {
                    MilkTeaLabelsEnabledOverrideForTest = true,
                    LabelPrinterOverrideForTest = fakeLbl
                };
                KitchenPrintPlan plan1 = ts.BuildKitchenPrintPlan(billId, new[] { "OTHER-PRN" }, "");
                bool d3FailRes = coord.ExecuteBatches(null, null, ts, db, admin, plan1, false, fakePaper, null, null);
                int tinAfterFail = CountRowsByColumn(db, "TINCHEBIEN", "TDONHANGID", billId);
                int kdsAfterFail = CountKdsRows(db, billId);
                bool d3HasErr = !d3FailRes && coord.LastErrors.Count > 0 && coord.LastErrors[0].Contains("XP-LABEL")
                    && fakePaper.PrintCount == 0 && tinAfterFail == 0 && kdsAfterFail == 0;

                fakeLbl.FailNext = false;
                bool d3RetryRes = coord.ExecuteBatches(null, null, ts, db, admin, plan1, false, fakePaper, null, null);
                int tinAfterRetry = CountRowsByColumn(db, "TINCHEBIEN", "TDONHANGID", billId);
                bool d1First3Ok = d3RetryRes && fakeLbl.PrintedLabels.Count == 3
                    && fakeLbl.PrintedLabels[0].CounterText == "1/3"
                    && fakeLbl.PrintedLabels[1].CounterText == "2/3"
                    && fakeLbl.PrintedLabels[2].CounterText == "3/3"
                    && fakeLbl.PrintedLabels[0].PriceText == "48,000"
                    && fakePaper.PrintCount == 0 && tinAfterRetry > 0;

                Check("Trà sữa [D3 Lỗi máy in tem]: tem lỗi không ghi TINCHEBIEN/KDS và báo rõ máy in; bật lại gửi lần nữa ra đủ tem và bỏ qua thiếu máy in phiếu ở trạm chỉ tem",
                    d3HasErr && d1First3Ok,
                    SingleLine("fail=" + d3HasErr + ", retry=" + d1First3Ok + ", tin=" + tinAfterFail + "->" + tinAfterRetry));

                // 2. Tiêu chí D1 (phần 2): gọi thêm 1 ly -> gửi bếp chỉ ra đúng 1 tem 1/1.
                ts.AddCup(billId, tbId, new MilkTeaCupChoice
                {
                    Product = mtProd, Size = mtProd.Sizes[0], SugarOption = s50, IceOption = iLess,
                    Toppings = new List<MilkTeaToppingChoice> { new MilkTeaToppingChoice { Topping = cat.Toppings[0], Quantity = 2 } },
                    CupCount = 1m
                });
                fakeLbl.PrintedLabels.Clear();
                KitchenPrintPlan plan2 = ts.BuildKitchenPrintPlan(billId, new[] { "OTHER-PRN" }, "");
                bool add1Ok = coord.ExecuteBatches(null, null, ts, db, admin, plan2, false, fakePaper, null, null);
                Check("Trà sữa [D1 Gọi thêm 1 ly]: gửi 3 ly ra 1/3..3/3, gọi thêm 1 ly chỉ ra 1 tem 1/1",
                    d1First3Ok && add1Ok && fakeLbl.PrintedLabels.Count == 1 && fakeLbl.PrintedLabels[0].CounterText == "1/1",
                    SingleLine("add1Count=" + fakeLbl.PrintedLabels.Count + ", ctr=" + (fakeLbl.PrintedLabels.Count > 0 ? fakeLbl.PrintedLabels[0].CounterText : "")));

                // 3. Món thường ở trạm chỉ ra tem vẫn ra phiếu (khi có máy in phiếu), không mất món.
                stSvc.SaveStation(new KitchenStation
                {
                    Id = stId, Name = "Quầy tem " + tag, PrinterName = "TICKET-PRN", Copies = 1, Active = true, DisplayMode = KitchenDisplayMode.Paper
                }, out stErr);
                ts.AddItem(billId, tbId, idCake, 1m);
                fakeLbl.PrintedLabels.Clear();
                int paperBeforeCake = fakePaper.PrintCount;
                KitchenPrintPlan planCake = ts.BuildKitchenPrintPlan(billId, new[] { "TICKET-PRN" }, "");
                bool cakeOk = coord.ExecuteBatches(null, null, ts, db, admin, planCake, false, fakePaper, null, null);
                Check("Trà sữa [Món thường ở trạm chỉ tem]: món không phải trà sữa ở trạm chỉ ra tem vẫn ra phiếu bếp, không ra tem",
                    cakeOk && fakeLbl.PrintedLabels.Count == 0 && fakePaper.PrintCount == paperBeforeCake + 1,
                    SingleLine("lbls=" + fakeLbl.PrintedLabels.Count + ", paperDelta=" + (fakePaper.PrintCount - paperBeforeCake)));

                // 4. In lại tem: ra đủ 4 tem 1/4..4/4 của dòng, KHÔNG ghi thêm TINCHEBIEN, KHÔNG gửi thêm KDS, CÓ lưu vết "In lại tem".
                ServiceOrderHeader curBill = ts.LoadBill(billId);
                ServiceOrderLine cupLine = curBill.Lines.Find(l => !l.IsComboChild && l.ProductId == idSzL);
                int tinBeforeReprint = CountRowsByColumn(db, "TINCHEBIEN", "TDONHANGID", billId);
                int kdsBeforeReprint = CountKdsRows(db, billId);
                fakeLbl.PrintedLabels.Clear();
                string repErr;
                bool repOk = KitchenPrintCoordinator.ReprintCupLine(db, admin, curBill, cupLine, out repErr, fakeLbl, new DateTime(2026, 12, 25, 15, 0, 0), true);
                int tinAfterReprint = CountRowsByColumn(db, "TINCHEBIEN", "TDONHANGID", billId);
                int kdsAfterReprint = CountKdsRows(db, billId);
                List<ActivityLogEntry> logs = new ActivityLogger(db).LoadLogs(billId, "");
                bool hasReprintAudit = logs.Exists(l => (l.Note ?? "").Contains("In lại tem"));
                Check("Trà sữa [In lại tem]: ra đủ 1/N..N/N của dòng ly, không ghi TINCHEBIEN, không gửi KDS, có lưu vết 'In lại tem'",
                    repOk && fakeLbl.PrintedLabels.Count == 4
                    && fakeLbl.PrintedLabels[0].CounterText == "1/4" && fakeLbl.PrintedLabels[3].CounterText == "4/4"
                    && tinAfterReprint == tinBeforeReprint && kdsAfterReprint == kdsBeforeReprint && hasReprintAudit,
                    SingleLine("ok=" + repOk + ", cnt=" + fakeLbl.PrintedLabels.Count + ", audit=" + hasReprintAudit + ", err=" + (repErr ?? "")));
            });
        }

        private static int CountRowsByColumn(string db, string table, string col, string val)
        {
            return DbHelper.Read(db, conn =>
                DbHelper.Int(DbHelper.Scalar(conn, null, "SELECT COUNT(*) FROM " + table + " WHERE " + col + " = @V", "@V", val)));
        }

        private static int CountKdsRows(string db, string billId)
        {
            if (!KitchenStationStore.Exists(db))
                return 0;
            return DbHelper.Read(KitchenStationStore.PathFor(db), conn =>
                DbHelper.Int(DbHelper.Scalar(conn, null, "SELECT COUNT(*) FROM TR_KDS_MON WHERE TDONHANGID = @B", "@B", billId)));
        }
    }
}
