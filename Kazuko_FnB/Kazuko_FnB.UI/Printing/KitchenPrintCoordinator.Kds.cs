using System;
using System.Collections.Generic;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;

namespace Kazuko_FnB.UI.Printing
{
    /// <summary>
    /// Phần điều phối KDS của <see cref="KitchenPrintCoordinator"/> (docs/specs/kds/nghiep-vu.md §1, §3):
    /// - Trạm Screen: không in giấy, không coi là thiếu máy in, vẫn ghi TINCHEBIEN rồi ghi KDS.
    /// - Trạm PaperAndScreen: in như cũ; in lỗi hoặc thiếu máy in vẫn ghi KDS và ghi TINCHEBIEN.
    /// - Trạm Paper: giữ nguyên hành vi cũ.
    /// - Lỗi ghi KDS: báo một lần "Không gửi được lên màn hình bếp: …", không chặn việc in giấy.
    /// </summary>
    internal sealed partial class KitchenPrintCoordinator
    {
        private static bool AnyBatchUsesPaper(IList<KitchenPrintBatch> batches)
        {
            if (batches == null)
                return false;
            for (int i = 0; i < batches.Count; i++)
            {
                KitchenPrintBatch b = batches[i];
                if (b != null && b.Items != null && b.Items.Count > 0 && KdsRules.UsesPaper(b.DisplayMode))
                    return true;
            }
            return false;
        }

        private static bool _planNoticeShown;

        /// <summary>Báo một lần mỗi lần mở app: trạm màn hình đang in ra máy in mặc định. In tự động thì không bật hộp.</summary>
        private static void ShowPlanNotice(
            IWin32Window owner, KitchenPrintBatch batch, bool autoPrint, IPrintOutputHandler output, Action<string> recordMessage)
        {
            if (_planNoticeShown || string.IsNullOrEmpty(batch.Notice))
                return;
            if (!autoPrint)
                output.ShowInfo(owner, batch.Notice);
            else if (recordMessage != null)
                recordMessage(batch.Notice);
            else
                return;
            _planNoticeShown = true;
        }

        private static string ResolveKdsDevice(TableService service)
        {
            if (service != null && !string.IsNullOrWhiteSpace(service.ActivityDevice))
                return service.ActivityDevice.Trim();
            return Environment.MachineName;
        }

        private void ExecuteSingleBatchWithKds(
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
            if (TryExecuteBatchWithCupLabels(
                owner,
                service,
                databasePath,
                plan,
                batch,
                ref printSeq,
                template,
                configFlags,
                company,
                printedBy,
                device,
                now,
                settings,
                counterPrinter,
                autoPrint,
                output,
                recordMessage,
                failedMessages,
                ref allOk,
                ref firstKdsError))
            {
                return;
            }

            bool usesPaper = KdsRules.UsesPaper(batch.DisplayMode);
            bool usesScreen = KdsRules.UsesScreen(batch.DisplayMode);

            if (!usesPaper && usesScreen)
            {
                // Ghi KDS trước: lỗi KDS thì không ghi TINCHEBIEN để món vẫn còn chờ gửi, bấm F10 lại được.
                if (!TrySendBatchToKds(databasePath, plan, batch, printedBy, device, ref firstKdsError))
                {
                    allOk = false;
                    return;
                }
                string recErr = service.RecordKitchenPrintedBatch(plan.BillId, plan.TableName, batch, printSeq, autoPrint);
                if (!string.IsNullOrEmpty(recErr))
                {
                    if (recordMessage != null)
                        recordMessage(recErr);
                    if (!autoPrint)
                        output.ShowError(owner, recErr);
                    else if (!string.Equals(recErr, ServicePrintConstants.KitchenBillAlreadyPaid, StringComparison.Ordinal))
                        failedMessages.Add(recErr);
                    allOk = false;
                }
                else
                {
                    LastPrintedBatchCount++;
                }
                printSeq++;
                return;
            }

            bool paperOk = false;
            if (batch.PrinterMissing)
            {
                allOk = false;
                string missMsg = !string.IsNullOrEmpty(batch.ErrorMessage)
                    ? batch.ErrorMessage
                    : ("Trạm \"" + (batch.Caption ?? "") + "\": không tìm thấy máy in \"" + (batch.PrinterName ?? "") + "\".");
                failedMessages.Add(missMsg);
            }
            else
            {
                paperOk = PrintSingleBatch(
                    owner,
                    plan,
                    batch,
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
                    failedMessages.Add("In trạm \"" + (batch.Caption ?? "") + "\" không thành công.");
                }
            }

            if (paperOk)
            {
                string recErr = service.RecordKitchenPrintedBatch(plan.BillId, plan.TableName, batch, printSeq, autoPrint);
                if (!string.IsNullOrEmpty(recErr))
                {
                    if (recordMessage != null)
                        recordMessage(recErr);
                    if (!autoPrint)
                        output.ShowError(owner, recErr);
                    else if (!string.Equals(recErr, ServicePrintConstants.KitchenBillAlreadyPaid, StringComparison.Ordinal))
                        failedMessages.Add(recErr);
                    allOk = false;
                }
                else
                {
                    LastPrintedBatchCount++;
                    ShowPlanNotice(owner, batch, autoPrint, output, recordMessage);
                    if (usesScreen)
                        TrySendBatchToKds(databasePath, plan, batch, printedBy, device, ref firstKdsError);
                }
                printSeq++;
                return;
            }

            if (usesScreen)
            {
                // Trạm In + Màn hình nhưng in giấy lỗi/thiếu máy in: vẫn gửi KDS và vẫn ghi TINCHEBIEN (nghiep-vu.md §3 mục 1).
                bool kdsOk = TrySendBatchToKds(databasePath, plan, batch, printedBy, device, ref firstKdsError);
                if (kdsOk)
                {
                    string recErr = service.RecordKitchenPrintedBatch(plan.BillId, plan.TableName, batch, printSeq, autoPrint);
                    if (!string.IsNullOrEmpty(recErr))
                    {
                        if (recordMessage != null)
                            recordMessage(recErr);
                        if (!autoPrint)
                            output.ShowError(owner, recErr);
                        else if (!string.Equals(recErr, ServicePrintConstants.KitchenBillAlreadyPaid, StringComparison.Ordinal))
                            failedMessages.Add(recErr);
                        allOk = false;
                    }
                    else
                    {
                        LastPrintedBatchCount++;
                    }
                    printSeq++;
                }
            }
        }

        private static bool TrySendBatchToKds(
            string databasePath,
            KitchenPrintPlan plan,
            KitchenPrintBatch batch,
            string printedBy,
            string device,
            ref string firstKdsError)
        {
            try
            {
                new KdsService(databasePath).SendTableBatch(plan, batch, printedBy, device);
                return true;
            }
            catch (Exception ex)
            {
                if (firstKdsError == null)
                    firstKdsError = "Không gửi được lên màn hình bếp: " + UserError.Text(ex);
                return false;
            }
        }
    }
}
