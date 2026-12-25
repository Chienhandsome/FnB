using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Windows.Forms;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Services.MilkTea;

namespace Kazuko_FnB.UI.Printing
{
    /// <summary>
    /// Phần điều phối in tem ly của <see cref="KitchenPrintCoordinator"/> (docs/specs/kivaro-tra-sua/nghiep-vu.md §6):
    /// - Trạm ra tem thì in tem TRƯỚC, rồi mới in phiếu (nếu Cả hai hoặc có món thường/dòng hủy không ra tem).
    /// - Tem lỗi: không in phiếu, không ghi TINCHEBIEN, không gửi KDS, báo lỗi vào failedMessages; món vẫn chưa in.
    /// - Trạm chỉ ra tem và mọi món đều có tem: bỏ qua PrinterMissing của máy in phiếu và không in phiếu, vẫn ghi TINCHEBIEN.
    /// - Bản FnB và trạm chưa cài tem đi đúng nhánh cũ, không đổi một bước.
    /// - Cung cấp hàm dùng chung <see cref="ReprintCupLine"/> để in lại tem của một dòng ly (không ghi TINCHEBIEN, không KDS, có lưu vết).
    /// </summary>
    internal sealed partial class KitchenPrintCoordinator
    {
        private KitchenPrintPlan _activeLabelPlanSource;
        private DateTime _activeLabelPlanTime;
        private CupLabelPlan _activeLabelPlan;

        internal ICupLabelPrinter LabelPrinterOverrideForTest { get; set; }
        internal bool? MilkTeaLabelsEnabledOverrideForTest { get; set; }

        private bool IsMilkTeaLabelsEnabled
        {
            get { return MilkTeaLabelsEnabledOverrideForTest ?? MilkTeaService.IsMilkTeaEdition; }
        }

        private bool TryExecuteBatchWithCupLabels(
            IWin32Window owner,
            TableService service,
            string databasePath,
            KitchenPrintPlan plan,
            KitchenPrintBatch batch,
            ref int printSeq,
            PrintTemplateRecord template,
            Dictionary<string, bool> configFlags,
            CompanyPrintInfo company,
            string printedBy,
            string device,
            DateTime now,
            KitchenPrintSettings settings,
            string counterPrinter,
            bool autoPrint,
            IPrintOutputHandler output,
            Action<string> recordMessage,
            List<string> failedMessages,
            ref bool allOk,
            ref string firstKdsError)
        {
            if (!IsMilkTeaLabelsEnabled)
                return false;

            CupLabelBatchPlan labelBatch = ResolveLabelBatchForPlan(databasePath, plan, batch, now);
            if (labelBatch == null || labelBatch.Setting == null || !labelBatch.Setting.UsesLabel)
                return false;

            // 1. In tem TRƯỚC (nếu batch có ly ra tem). Tem lỗi thì dừng hẳn batch này.
            if (labelBatch.Labels.Count > 0)
            {
                ICupLabelPrinter printer = LabelPrinterOverrideForTest ?? new PrintDocumentCupLabelPrinter();
                string labelErr;
                bool labelOk = printer.PrintLabels(
                    batch.Caption,
                    labelBatch.Setting.LabelPrinterName,
                    labelBatch.Labels,
                    out labelErr);
                if (!labelOk)
                {
                    allOk = false;
                    failedMessages.Add(string.IsNullOrEmpty(labelErr)
                        ? ("In tem trạm \"" + (batch.Caption ?? "") + "\" không thành công.")
                        : labelErr);
                    return true;
                }
            }

            bool usesPaper = KdsRules.UsesPaper(batch.DisplayMode);
            bool usesScreen = KdsRules.UsesScreen(batch.DisplayMode);
            bool needsPaperSlip = usesPaper && labelBatch.PaperItems.Count > 0;

            // 2. Trạm chỉ ra tem (mọi món đều đã có tem) hoặc trạm màn hình không in giấy: không đòi máy in phiếu, không in phiếu.
            if (!needsPaperSlip)
            {
                if (!usesPaper && usesScreen && labelBatch.Labels.Count == 0)
                {
                    if (!TrySendBatchToKds(databasePath, plan, batch, printedBy, device, ref firstKdsError))
                    {
                        allOk = false;
                        return true;
                    }
                    RecordBatchPrinted(owner, service, plan, batch, ref printSeq, autoPrint, output, recordMessage, failedMessages, ref allOk);
                    return true;
                }

                bool recorded = RecordBatchPrinted(owner, service, plan, batch, ref printSeq, autoPrint, output, recordMessage, failedMessages, ref allOk);
                if (recorded && usesScreen)
                    TrySendBatchToKds(databasePath, plan, batch, printedBy, device, ref firstKdsError);
                return true;
            }

            // 3. Cần in phiếu (Cả hai, hoặc trạm chỉ ra tem nhưng có món thường / dòng hủy).
            KitchenPrintBatch paperBatch = BuildPaperSubBatch(batch, labelBatch.PaperItems);
            bool paperOk = false;
            if (paperBatch.PrinterMissing)
            {
                allOk = false;
                string missMsg = !string.IsNullOrEmpty(paperBatch.ErrorMessage)
                    ? paperBatch.ErrorMessage
                    : ("Trạm \"" + (paperBatch.Caption ?? "") + "\": không tìm thấy máy in \"" + (paperBatch.PrinterName ?? "") + "\".");
                failedMessages.Add(missMsg);
            }
            else
            {
                paperOk = PrintSingleBatch(
                    owner,
                    plan,
                    paperBatch,
                    printSeq,
                    template,
                    configFlags,
                    company,
                    printedBy,
                    now,
                    settings,
                    counterPrinter,
                    output);
                if (!paperOk)
                {
                    allOk = false;
                    failedMessages.Add("In trạm \"" + (paperBatch.Caption ?? "") + "\" không thành công.");
                }
            }

            if (paperOk)
            {
                bool recorded = RecordBatchPrinted(owner, service, plan, batch, ref printSeq, autoPrint, output, recordMessage, failedMessages, ref allOk);
                if (recorded && usesScreen)
                    TrySendBatchToKds(databasePath, plan, batch, printedBy, device, ref firstKdsError);
                return true;
            }

            if (usesScreen)
            {
                if (TrySendBatchToKds(databasePath, plan, batch, printedBy, device, ref firstKdsError))
                    RecordBatchPrinted(owner, service, plan, batch, ref printSeq, autoPrint, output, recordMessage, failedMessages, ref allOk);
                return true;
            }

            // Trạm chỉ ra tem nhưng có món thường in phiếu lỗi: ghi TINCHEBIEN cho riêng các ly đã in tem thành công
            // để bấm gửi lại chỉ in phần phiếu bị lỗi mà không in trùng tem.
            if (labelBatch.Setting.OutputMode == CupLabelOutputMode.LabelOnly && labelBatch.LabeledItems.Count > 0)
            {
                KitchenPrintBatch labeledSub = BuildPaperSubBatch(batch, labelBatch.LabeledItems);
                RecordBatchPrinted(owner, service, plan, labeledSub, ref printSeq, autoPrint, output, recordMessage, failedMessages, ref allOk);
            }
            return true;
        }

        private bool RecordBatchPrinted(
            IWin32Window owner,
            TableService service,
            KitchenPrintPlan plan,
            KitchenPrintBatch batch,
            ref int printSeq,
            bool autoPrint,
            IPrintOutputHandler output,
            Action<string> recordMessage,
            List<string> failedMessages,
            ref bool allOk)
        {
            string recErr = service.RecordKitchenPrintedBatch(plan.BillId, plan.TableName, batch, printSeq, autoPrint);
            printSeq++;
            if (!string.IsNullOrEmpty(recErr))
            {
                if (recordMessage != null)
                    recordMessage(recErr);
                if (!autoPrint)
                    output.ShowError(owner, recErr);
                else if (!string.Equals(recErr, ServicePrintConstants.KitchenBillAlreadyPaid, StringComparison.Ordinal))
                    failedMessages.Add(recErr);
                allOk = false;
                return false;
            }
            LastPrintedBatchCount++;
            return true;
        }

        private CupLabelBatchPlan ResolveLabelBatchForPlan(
            string databasePath,
            KitchenPrintPlan plan,
            KitchenPrintBatch batch,
            DateTime now)
        {
            if (plan == null || batch == null || string.IsNullOrWhiteSpace(databasePath))
                return null;

            if (_activeLabelPlan == null
                || !ReferenceEquals(_activeLabelPlanSource, plan)
                || _activeLabelPlanTime != now
                || IsFirstNonEmptyBatch(plan, batch))
            {
                _activeLabelPlanSource = plan;
                _activeLabelPlanTime = now;
                _activeLabelPlan = BuildLabelPlanForDatabase(databasePath, plan, now);
            }

            string sid = (batch.StationId ?? "").Trim();
            CupLabelBatchPlan found;
            return sid.Length > 0 && _activeLabelPlan != null && _activeLabelPlan.ByStationId.TryGetValue(sid, out found)
                ? found
                : null;
        }

        private static CupLabelPlan BuildLabelPlanForDatabase(string databasePath, KitchenPrintPlan plan, DateTime now)
        {
            Dictionary<string, StationLabelSetting> settings = new MilkTeaLabelSettingRepository(databasePath).LoadAll();
            bool anyUsesLabel = false;
            foreach (StationLabelSetting s in settings.Values)
            {
                if (s != null && s.UsesLabel)
                {
                    anyUsesLabel = true;
                    break;
                }
            }
            if (!anyUsesLabel)
                return new CupLabelPlan();

            MilkTeaCatalogSnapshot catalog = new MilkTeaRepository(databasePath).LoadCatalog(forSale: false);
            return CupLabelBuilder.Build(plan, catalog, settings, now);
        }

        private static bool IsFirstNonEmptyBatch(KitchenPrintPlan plan, KitchenPrintBatch current)
        {
            if (plan == null || plan.Batches == null)
                return false;
            for (int i = 0; i < plan.Batches.Count; i++)
            {
                KitchenPrintBatch b = plan.Batches[i];
                if (b != null && b.Items != null && b.Items.Count > 0)
                    return ReferenceEquals(b, current);
            }
            return false;
        }

        private static KitchenPrintBatch BuildPaperSubBatch(KitchenPrintBatch source, List<KitchenPendingItem> items)
        {
            return new KitchenPrintBatch
            {
                StationId = source.StationId,
                Caption = source.Caption,
                DisplayMode = source.DisplayMode,
                PrinterName = source.PrinterName,
                Copies = source.Copies,
                PrinterMissing = source.PrinterMissing,
                ErrorMessage = source.ErrorMessage,
                DrinkTypeIds = source.DrinkTypeIds != null ? new List<string>(source.DrinkTypeIds) : new List<string>(),
                Items = items ?? new List<KitchenPendingItem>()
            };
        }

        // ------------------------------------------------------------------ In lại tem ly & In thử tem

        /// <summary>
        /// In lại đủ số tem (1/N) của một dòng ly đang chọn trên hóa đơn:
        /// KHÔNG ghi TINCHEBIEN, KHÔNG gửi màn hình bếp KDS, CÓ ghi lưu vết "In lại tem".
        /// </summary>
        public static bool ReprintCupLine(
            string databasePath,
            UserSession session,
            ServiceOrderHeader bill,
            ServiceOrderLine line,
            out string errorMessage,
            ICupLabelPrinter printerOverride = null,
            DateTime? nowOverride = null,
            bool? isMilkTeaOverride = null)
        {
            errorMessage = null;
            bool enabled = isMilkTeaOverride ?? MilkTeaService.IsMilkTeaEdition;
            if (!enabled)
            {
                errorMessage = "Chức năng chỉ dùng trên bản Kivaro Trà Sữa.";
                return false;
            }
            if (string.IsNullOrWhiteSpace(databasePath))
            {
                errorMessage = "Thiếu đường dẫn cơ sở dữ liệu.";
                return false;
            }
            if (bill == null || line == null)
            {
                errorMessage = "Mời bạn chọn dòng ly cần in lại tem.";
                return false;
            }
            if (line.Quantity <= 0m)
            {
                errorMessage = "Không thể in lại tem cho dòng có số lượng âm hoặc bằng 0.";
                return false;
            }

            MilkTeaCatalogSnapshot catalog = new MilkTeaRepository(databasePath).LoadCatalog(forSale: false);
            bool isCup = CupLabelBuilder.IsDeclaredMilkTeaSize(catalog, line.ProductId)
                || MilkTeaLineRules.IsCupWithToppings(line, bill.Lines);
            if (!isCup)
            {
                errorMessage = "Mặt hàng đang chọn không phải ly trà sữa.";
                return false;
            }

            KitchenStationSnapshot snap = KitchenStationCache.GetSnapshot(databasePath);
            if (snap.HasError)
            {
                errorMessage = snap.LoadError;
                return false;
            }
            KitchenStation station = snap.ResolveActiveStation(line.ProductGroupId);
            if (station == null)
            {
                errorMessage = "Không tìm thấy trạm chế biến cho món đang chọn.";
                return false;
            }

            StationLabelSetting setting = new MilkTeaLabelSettingRepository(databasePath).LoadForStation(station.Id);
            if (setting == null || !setting.UsesLabel)
            {
                errorMessage = "Trạm \"" + station.Name + "\" chưa bật in tem ly.";
                return false;
            }

            DateTime printedAt = nowOverride ?? ServerClock.Now;
            List<CupLabelData> labels = CupLabelBuilder.BuildForReprint(bill, line, catalog, setting, station.Name, printedAt);
            if (labels.Count == 0)
            {
                errorMessage = "Không có tem nào để in lại.";
                return false;
            }

            ICupLabelPrinter printer = printerOverride ?? new PrintDocumentCupLabelPrinter();
            if (!printer.PrintLabels(station.Name, setting.LabelPrinterName, labels, out errorMessage))
                return false;

            TryAuditReprintLabel(databasePath, session, bill, line, labels.Count);
            return true;
        }

        /// <summary>In thử một tem mẫu từ hộp sửa trạm chế biến (không ghi TINCHEBIEN, không lưu vết).</summary>
        public static bool PrintTestCupLabel(
            string stationName,
            StationLabelSetting setting,
            out string errorMessage,
            ICupLabelPrinter printerOverride = null,
            DateTime? nowOverride = null)
        {
            errorMessage = null;
            if (setting == null || !setting.UsesLabel)
            {
                errorMessage = "Hãy chọn chế độ Ra tem hoặc Cả hai trước khi in thử tem.";
                return false;
            }
            CupLabelData sample = CupLabelBuilder.BuildSampleLabel(stationName, setting, nowOverride ?? ServerClock.Now);
            ICupLabelPrinter printer = printerOverride ?? new PrintDocumentCupLabelPrinter();
            return printer.PrintLabels(stationName, setting.LabelPrinterName, new List<CupLabelData> { sample }, out errorMessage);
        }

        private static void TryAuditReprintLabel(
            string databasePath,
            UserSession session,
            ServiceOrderHeader bill,
            ServiceOrderLine line,
            int labelCount)
        {
            try
            {
                UserSession actor = session ?? AppSession.Current;
                var logger = new ActivityLogger(
                    databasePath,
                    AuditText.ResolveAccount(actor),
                    AuditText.ResolveUserId(actor));
                logger.Write(
                    ActivityConstants.FuncSuDungDichVu,
                    ActivityKind.InCheBien,
                    bill.Id ?? "",
                    AuditText.Clip(bill.TableName ?? ""),
                    AuditText.CupLabelReprinted(line.ItemName, labelCount),
                    AuditText.Clip(line.ItemName ?? ""),
                    line.Quantity,
                    line.UnitPrice,
                    line.Amount);
            }
            catch (Exception ex)
            {
                Trace.TraceWarning("ReprintCupLine audit log failed: " + ex.Message);
            }
        }
    }
}
