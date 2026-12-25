using System;
using System.Collections.Generic;
using System.Drawing.Printing;
using System.Windows.Forms;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;

namespace Kazuko_FnB.UI.Printing
{
    /// <summary>
    /// Điều phối thực thi in bếp / chế biến cho danh sách <see cref="KitchenPrintBatch"/>:
    /// nạp mẫu từ STEMPLATE theo MauInCheBien (hoặc dùng mẫu 80mm tối giản dựng sẵn), in ra từng máy in bếp
    /// (hỗ trợ InMoiDoRa1To, SoLienInCheBien, InThem1LienTaiQuay), và ghi nhận TINCHEBIEN sau khi in thành công.
    /// </summary>
    internal sealed partial class KitchenPrintCoordinator
    {
        private bool _isBusy;
        private readonly List<string> _lastErrors = new List<string>();

        public bool IsBusy
        {
            get { return _isBusy; }
        }

        public int LastPrintedBatchCount { get; private set; }

        public IList<string> LastErrors
        {
            get { return _lastErrors.AsReadOnly(); }
        }

        public static bool IsAutoPrintEnabled()
        {
            return SystemConfig.SuDungChucNangInXuongBep && SystemConfig.TuDongInPhaCheSauKhiGoiMon;
        }

        public static int AutoPrintDelaySeconds
        {
            get { return Math.Max(0, SystemConfig.ThoiGianTuDongIn); }
        }

        public static IKitchenPrinterStore CreateDefaultPrinterStore()
        {
            return new FileKitchenPrinterStore(LoadInstalledPrinters);
        }

        public static string GetDefaultWindowsPrinter()
        {
            try
            {
                var settings = new PrinterSettings();
                if (!settings.IsValid)
                    return "";
                return (settings.PrinterName ?? "").Trim();
            }
            catch
            {
                return "";
            }
        }

        public static List<string> LoadInstalledPrinters()
        {
            var list = new List<string>();
            try
            {
                foreach (string p in PrinterSettings.InstalledPrinters)
                {
                    if (!string.IsNullOrWhiteSpace(p))
                        list.Add(p);
                }
            }
            catch
            {
            }
            return list;
        }

        /// <summary>
        /// Thực thi in tất cả các nhóm phiếu bếp trong kế hoạch. Mỗi nhóm in xong sẽ ghi nhận vào TINCHEBIEN.
        /// Nếu một nhóm in lỗi (không có máy in/mẫu hỏng), báo lỗi rõ tên mẫu, không văng và KHÔNG đánh dấu TINCHEBIEN cho nhóm lỗi.
        /// </summary>
        public bool ExecuteBatches(
            Control hostControl,
            Control triggerButton,
            TableService service,
            string databasePath,
            UserSession session,
            KitchenPrintPlan plan,
            bool autoPrint,
            IPrintOutputHandler outputOverride,
            Func<PrintTemplateRecord> templateOverride,
            Action<string> recordMessage)
        {
            if (_isBusy)
                return false;

            _lastErrors.Clear();
            LastPrintedBatchCount = 0;

            IPrintOutputHandler baseOutput = outputOverride ?? new WinFormsPrintOutputHandler();
            IPrintOutputHandler output = autoPrint && outputOverride == null
                ? (IPrintOutputHandler)new AutoPrintSilentOutputWrapper(baseOutput)
                : baseOutput;
            IWin32Window owner = hostControl == null ? null : hostControl.FindForm();
            if (plan == null || !plan.Ok || plan.Batches == null || plan.Batches.Count == 0)
            {
                string msg = plan != null && !string.IsNullOrEmpty(plan.ErrorMessage)
                    ? plan.ErrorMessage
                    : ServicePrintConstants.KitchenNoRemainingItem;
                if (!autoPrint)
                {
                    if (recordMessage != null)
                        recordMessage(msg);
                    output.ShowInfo(owner, msg);
                }
                return false;
            }

            if (IsBlockedElsewhere(service, plan, autoPrint, output, owner, recordMessage))
                return false;
            _isBusy = true;
            bool oldEnabled = triggerButton != null && triggerButton.Enabled;
            Cursor oldCursor = hostControl != null ? hostControl.Cursor : Cursors.Default;
            try
            {
                if (triggerButton != null)
                    triggerButton.Enabled = false;
                if (hostControl != null)
                    hostControl.Cursor = Cursors.WaitCursor;

                KitchenPrintSettings settings = TableService.ReadKitchenSettings();
                bool anyUsesPaper = AnyBatchUsesPaper(plan.Batches);
                PrintTemplateRecord template = anyUsesPaper ? ResolveKitchenTemplate(databasePath, settings.IncludeUnitPrice, templateOverride) : null;
                Dictionary<string, bool> configFlags = anyUsesPaper ? new PrintTemplateRepository(databasePath).LoadConfigVisibilityForTemplate(template) : null;
                CompanyPrintInfo company = anyUsesPaper ? FormPrintCoordinator.LoadCompanyInfoSafe(databasePath) : null;
                string printedBy = DocumentPrintCoordinator.ResolvePrintedBy(session);
                string device = ResolveKdsDevice(service);
                int printSeq = service.GetNextKitchenPrintSeq(plan.BillId);
                DateTime now = ServerClock.Now;
                string counterPrinter = anyUsesPaper ? ServiceInvoicePrintCoordinator.GetDefaultWindowsPrinter() : "";

                bool allOk = true;
                LastPrintedBatchCount = 0;
                var failedMessages = new List<string>();
                string firstKdsError = null;
                for (int b = 0; b < plan.Batches.Count; b++)
                {
                    KitchenPrintBatch batch = plan.Batches[b];
                    if (batch == null || batch.Items == null || batch.Items.Count == 0)
                        continue;

                    ExecuteSingleBatchWithKds(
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
                        ref firstKdsError);
                }

                if (!string.IsNullOrEmpty(firstKdsError))
                    failedMessages.Add(firstKdsError);

                if (failedMessages.Count > 0)
                {
                    _lastErrors.AddRange(failedMessages);
                    string summary = string.Join(Environment.NewLine, failedMessages.ToArray());
                    if (recordMessage != null)
                        recordMessage(summary);
                    if (!autoPrint)
                        output.ShowError(owner, summary);
                }

                return allOk;
            }
            catch (Exception ex)
            {
                string msg = "Không thể in chế biến: " + UserError.Text(ex);
                _lastErrors.Add(msg);
                if (recordMessage != null)
                    recordMessage(msg);
                if (!autoPrint)
                    output.ShowError(owner, msg);
                return false;
            }
            finally
            {
                if (triggerButton != null)
                    triggerButton.Enabled = oldEnabled;
                if (hostControl != null)
                    hostControl.Cursor = oldCursor;
                _isBusy = false;
            }
        }

        /// <summary>
        /// In phiếu chế biến cho đơn ngoài bàn (AppFood) theo Trạm chế biến: dùng chung mẫu in bếp, KHÔNG ghi TINCHEBIEN.
        /// Món không biết nhóm hoặc không thuộc trạm đang dùng sẽ không in và được báo lại qua <paramref name="message"/>.
        /// </summary>
        public static bool PrintExternal(
            Control host,
            string databasePath,
            UserSession session,
            string title,
            string caption,
            IList<KitchenPendingItem> items,
            out string message)
        {
            message = null;
            try
            {
                KitchenPrintSettings settings = TableService.ReadKitchenSettings();
                if (!settings.Enabled)
                {
                    message = ServicePrintConstants.KitchenFeatureDisabled;
                    return false;
                }
                KitchenStationSnapshot snap = KitchenStationCache.GetSnapshot(databasePath);
                if (snap.HasError)
                {
                    message = snap.LoadError;
                    return false;
                }

                int skippedCount;
                List<KitchenPrintBatch> batches = KitchenPrintRules.BuildBatches(
                    settings,
                    items,
                    snap.Stations,
                    snap.ResolveStationId,
                    LoadInstalledPrinters(),
                    out skippedCount,
                    GetDefaultWindowsPrinter());
                if (batches.Count == 0)
                {
                    message = skippedCount > 0
                        ? ServicePrintConstants.KitchenNoStationItems
                        : "Không có món để in.";
                    return false;
                }

                bool anyUsesPaper = AnyBatchUsesPaper(batches);
                PrintTemplateRecord template = anyUsesPaper ? ResolveKitchenTemplate(databasePath, settings.IncludeUnitPrice, null) : null;
                Dictionary<string, bool> flags = anyUsesPaper ? new PrintTemplateRepository(databasePath).LoadConfigVisibilityForTemplate(template) : null;
                CompanyPrintInfo company = anyUsesPaper ? FormPrintCoordinator.LoadCompanyInfoSafe(databasePath) : null;
                string printedBy = DocumentPrintCoordinator.ResolvePrintedBy(session);
                var plan = new KitchenPrintPlan { BillName = title, TableName = caption, AreaName = "" };
                IWin32Window owner = host == null ? null : host.FindForm();
                IPrintOutputHandler output = new WinFormsPrintOutputHandler();
                DateTime now = ServerClock.Now;
                string counterPrinter = anyUsesPaper ? ServiceInvoicePrintCoordinator.GetDefaultWindowsPrinter() : "";

                var errors = new List<string>();
                int printedCount = 0;
                int screenOnlyCount = 0;
                for (int i = 0; i < batches.Count; i++)
                {
                    KitchenPrintBatch batch = batches[i];
                    if (!KdsRules.UsesPaper(batch.DisplayMode))
                    {
                        screenOnlyCount++;
                        continue;
                    }
                    if (batch.PrinterMissing)
                    {
                        errors.Add(batch.ErrorMessage ?? ("Trạm \"" + batch.Caption + "\": thiếu máy in."));
                        continue;
                    }
                    if (!PrintSingleBatch(owner, plan, batch, 1, template, flags, company, printedBy, now, settings, counterPrinter, output))
                    {
                        errors.Add("In phiếu \"" + batch.Caption + "\" không thành công.");
                        continue;
                    }
                    printedCount++;
                }

                if (skippedCount > 0)
                    errors.Add(skippedCount + " món chưa có nhóm hoặc không thuộc trạm chế biến nên không in.");

                if (errors.Count > 0)
                    message = string.Join(Environment.NewLine, errors.ToArray());

                return (printedCount + screenOnlyCount) > 0 && errors.Count == (skippedCount > 0 ? 1 : 0);
            }
            catch (Exception ex)
            {
                message = "Không thể in chế biến: " + UserError.Text(ex);
                return false;
            }
        }

        /// <summary>In thử một phiếu mẫu "IN THỬ — &lt;tên trạm&gt;" ra máy in của trạm (Cấu hình ▸ Trạm chế biến).</summary>
        public static bool PrintTestStation(
            Control host,
            string databasePath,
            UserSession session,
            KitchenStation station,
            out string errorMessage,
            IPrintOutputHandler outputOverride = null)
        {
            string usedPrinter;
            return PrintTestStation(host, databasePath, session, station, out usedPrinter, out errorMessage, outputOverride);
        }

        /// <summary>In thử trạm chế biến theo luật §3 (trạm mặc định để trống dùng máy in mặc định của Windows); trả tên máy in đã dùng.</summary>
        public static bool PrintTestStation(
            Control host,
            string databasePath,
            UserSession session,
            KitchenStation station,
            out string resolvedPrinterName,
            out string errorMessage,
            IPrintOutputHandler outputOverride = null,
            IList<string> installedPrintersOverride = null,
            string defaultWindowsPrinterOverride = null)
        {
            resolvedPrinterName = "";
            errorMessage = null;
            if (station == null)
            {
                errorMessage = "Chưa chọn trạm chế biến.";
                return false;
            }

            string defaultWin = defaultWindowsPrinterOverride != null ? defaultWindowsPrinterOverride : GetDefaultWindowsPrinter();
            string printer;
            if (outputOverride != null && installedPrintersOverride == null)
            {
                string raw = (station.PrinterName ?? "").Trim();
                if (raw.Length == 0 && KitchenStationConstants.IsDefaultStation(station.Id))
                {
                    printer = (defaultWin ?? "").Trim();
                    if (printer.Length == 0)
                    {
                        errorMessage = "Trạm \"" + station.Name + "\": Windows chưa đặt máy in mặc định.";
                        return false;
                    }
                }
                else if (raw.Length == 0)
                {
                    errorMessage = "Trạm \"" + station.Name + "\" chưa chọn máy in.";
                    return false;
                }
                else
                {
                    printer = raw;
                }
            }
            else
            {
                IList<string> installed = installedPrintersOverride ?? LoadInstalledPrinters();
                bool missing;
                printer = KitchenPrintRules.ResolveStationPrinter(
                    FeatureRules.StationForPlan(station, installed, defaultWin, out errorMessage), installed, defaultWin, out missing, out errorMessage);
                if (missing || string.IsNullOrEmpty(printer))
                    return false;
            }
            resolvedPrinterName = printer;

            try
            {
                CompanyPrintInfo company = FormPrintCoordinator.LoadCompanyInfoSafe(databasePath);
                string printedBy = DocumentPrintCoordinator.ResolvePrintedBy(session);
                PrintTemplateRecord template = KitchenTicketPrintDataBuilder.CreateBuiltInTemplate(false);
                IWin32Window owner = host == null ? null : host.FindForm();
                IPrintOutputHandler output = outputOverride ?? new WinFormsPrintOutputHandler();
                using (PrintJobData job = KitchenTicketPrintDataBuilder.BuildTestTicket(station.Name, company, printedBy, ServerClock.Now))
                {
                    var sel = new PrintSelectionResult
                    {
                        Template = template,
                        Action = PrintActionKind.Print,
                        PrinterName = printer
                    };
                    if (!PrintWorkflowService.Execute(owner, sel, job, output))
                    {
                        errorMessage = "Không in thử được ra máy in \"" + printer + "\".";
                        return false;
                    }
                }
                return true;
            }
            catch (Exception ex)
            {
                errorMessage = "Không in thử được: " + UserError.Text(ex);
                return false;
            }
        }

        private static bool PrintSingleBatch(
            IWin32Window owner,
            KitchenPrintPlan plan,
            KitchenPrintBatch batch,
            int printSeq,
            PrintTemplateRecord template,
            Dictionary<string, bool> configFlags,
            CompanyPrintInfo company,
            string printedBy,
            DateTime printedAt,
            KitchenPrintSettings settings,
            string counterPrinter,
            IPrintOutputHandler output)
        {
            var slips = new List<IList<KitchenPendingItem>>();
            if (settings.OneItemPerSlip)
            {
                for (int i = 0; i < batch.Items.Count; i++)
                    slips.Add(new List<KitchenPendingItem> { batch.Items[i] });
            }
            else
            {
                slips.Add(batch.Items);
            }

            int rawCopies = batch.Copies > 0 ? batch.Copies : settings.Copies;
            int copies = Math.Max(1, Math.Min(5, rawCopies));
            for (int s = 0; s < slips.Count; s++)
            {
                using (PrintJobData job = KitchenTicketPrintDataBuilder.Build(
                    plan.BillName,
                    plan.TableName,
                    plan.AreaName,
                    batch.Caption,
                    printSeq,
                    slips[s],
                    company,
                    printedBy,
                    printedAt))
                {
                    job.ConfigVisibilityById = configFlags;
                    var sel = new PrintSelectionResult
                    {
                        Template = template,
                        Action = PrintActionKind.Print,
                        PrinterName = batch.PrinterName
                    };

                    for (int c = 0; c < copies; c++)
                    {
                        if (!PrintWorkflowService.Execute(owner, sel, job, output))
                            return false;
                    }

                    if (settings.ExtraCounterCopy && !string.IsNullOrWhiteSpace(counterPrinter))
                    {
                        var counterSel = new PrintSelectionResult
                        {
                            Template = template,
                            Action = PrintActionKind.Print,
                            PrinterName = counterPrinter
                        };
                        if (!PrintWorkflowService.Execute(owner, counterSel, job, output))
                            return false;
                    }
                }
            }
            return true;
        }

        internal static PrintTemplateRecord ResolveKitchenTemplate(
            string databasePath,
            bool includePrice,
            Func<PrintTemplateRecord> templateOverride)
        {
            if (templateOverride != null)
                return templateOverride();

            string cfgTemplate = SystemConfig.MauInCheBien;
            if (!string.IsNullOrWhiteSpace(cfgTemplate) && !string.IsNullOrWhiteSpace(databasePath))
            {
                try
                {
                    PrintTemplateRecord dbTpl = new PrintTemplateRepository(databasePath).LoadTemplateByIdOrName(cfgTemplate);
                    if (dbTpl != null)
                        return dbTpl;
                }
                catch (DataAccessException)
                {
                }
            }
            return KitchenTicketPrintDataBuilder.CreateBuiltInTemplate(includePrice);
        }
    }
}
