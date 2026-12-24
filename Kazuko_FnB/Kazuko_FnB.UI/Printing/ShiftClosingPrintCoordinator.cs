using System;
using System.Collections.Generic;
using System.Windows.Forms;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.UI.Touch;

namespace Kazuko_FnB.UI.Printing
{
    /// <summary>
    /// Điều phối in Báo cáo kết ca từ màn Thống kê cảm ứng:
    /// nạp mẫu STEMPLATE theo SFORMID = 1f516fe7-3b71-4cbf-a3e8-61ad116bfa79,
    /// chọn mẫu theo cấu hình LuaChonMauKhiIn / HienThiTruocKhiIn (dùng hộp nút to cảm ứng khi phải hỏi),
    /// dựng 3 bảng + tham số qua <see cref="ShiftClosingReportDataBuilder"/> và thực thi qua <see cref="PrintWorkflowService"/>.
    /// </summary>
    internal sealed class ShiftClosingPrintCoordinator
    {
        private bool _isBusy;

        public bool IsBusy
        {
            get { return _isBusy; }
        }

        public bool Print(
            Control hostControl,
            Control triggerButton,
            string databasePath,
            UserSession session,
            TouchStatsData statsData,
            DateTime printDateTime,
            bool suppressPopup,
            IPrintOutputHandler outputOverride,
            Func<IWin32Window, IList<PrintTemplateRecord>, PrintSelectionResult> templatePickerOverride,
            Func<string, List<PrintTemplateRecord>> templateLoaderOverride,
            Action<string> recordMessage)
        {
            if (_isBusy)
                return false;

            IPrintOutputHandler output = outputOverride ?? new WinFormsPrintOutputHandler();
            IWin32Window owner = hostControl == null ? null : hostControl.FindForm();

            _isBusy = true;
            bool oldEnabled = triggerButton != null && triggerButton.Enabled;
            Cursor oldCursor = hostControl != null ? hostControl.Cursor : Cursors.Default;
            try
            {
                if (triggerButton != null)
                    triggerButton.Enabled = false;
                if (hostControl != null)
                    hostControl.Cursor = Cursors.WaitCursor;

                var repo = new PrintTemplateRepository(databasePath);
                List<PrintTemplateRecord> rawTemplates;
                try
                {
                    rawTemplates = templateLoaderOverride != null
                        ? templateLoaderOverride(PrintConstants.ShiftClosingReportFormId)
                        : repo.LoadTemplatesForForm(PrintConstants.ShiftClosingReportFormId);
                }
                catch (DataAccessException ex)
                {
                    ReportError(owner, output, recordMessage, "Không đọc được danh sách mẫu báo cáo kết ca: " + UserError.Text(ex));
                    return false;
                }

                var templates = new List<PrintTemplateRecord>();
                if (rawTemplates != null)
                {
                    for (int i = 0; i < rawTemplates.Count; i++)
                    {
                        PrintTemplateRecord t = rawTemplates[i];
                        if (t != null && (!string.IsNullOrWhiteSpace(t.TemplateXml) || (t.TemplateBytes != null && t.TemplateBytes.Length > 0)))
                            templates.Add(t);
                    }
                }

                if (templates.Count == 0)
                {
                    if (recordMessage != null)
                        recordMessage(PrintConstants.NoTemplateFoundMessage);
                    output.ShowInfo(owner, PrintConstants.NoTemplateFoundMessage);
                    return false;
                }

                PrintDialogOptions dialogOptions = PrintDialogOptions.ForShiftClosingReportDialog();
                int defaultIdx;
                List<PrintTemplateRecord> ordered = PrintTemplateOrdering.OrderAndFindDefault(templates, dialogOptions, out defaultIdx);
                PrintTemplateRecord defaultTemplate = defaultIdx >= 0 && defaultIdx < ordered.Count ? ordered[defaultIdx] : ordered[0];

                bool showSelectTemplate = SystemConfig.LuaChonMauKhiIn
                    || (Control.ModifierKeys == (Keys.Control | Keys.Shift))
                    || templatePickerOverride != null;
                bool showPreview = SystemConfig.HienThiTruocKhiIn;

                PrintSelectionResult selection;
                if (showSelectTemplate)
                {
                    if (templatePickerOverride != null)
                    {
                        selection = templatePickerOverride(owner, ordered);
                    }
                    else
                    {
                        if (hostControl != null)
                            hostControl.Cursor = oldCursor;
                        selection = TouchPrintTemplatePickerDialog.Ask(owner, ordered, defaultTemplate, suppressPopup);
                        if (hostControl != null)
                            hostControl.Cursor = Cursors.WaitCursor;
                    }
                }
                else if (showPreview)
                {
                    selection = new PrintSelectionResult
                    {
                        Template = defaultTemplate,
                        Action = PrintActionKind.Preview
                    };
                }
                else
                {
                    selection = new PrintSelectionResult
                    {
                        Template = defaultTemplate,
                        Action = PrintActionKind.Print,
                        PrinterName = ServiceInvoicePrintCoordinator.GetDefaultWindowsPrinter()
                    };
                }

                if (selection == null || selection.Template == null)
                    return false;

                Dictionary<string, bool> configFlags;
                try
                {
                    configFlags = repo.LoadConfigVisibilityForTemplate(selection.Template);
                }
                catch (DataAccessException ex)
                {
                    ReportError(owner, output, recordMessage, "Không đọc được cấu hình hiển thị cột của mẫu in: " + UserError.Text(ex));
                    return false;
                }

                CompanyPrintInfo company = FormPrintCoordinator.LoadCompanyInfoSafe(databasePath);
                string printedBy = DocumentPrintCoordinator.ResolvePrintedBy(session);
                using (PrintJobData job = ShiftClosingReportDataBuilder.Build(statsData, company, printedBy, printDateTime))
                {
                    job.ConfigVisibilityById = configFlags;
                    return PrintWorkflowService.Execute(owner, selection, job, output);
                }
            }
            catch (Exception ex)
            {
                ReportError(owner, output, recordMessage, "Không thể in báo cáo kết ca: " + UserError.Text(ex));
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

        private static void ReportError(
            IWin32Window owner,
            IPrintOutputHandler output,
            Action<string> recordMessage,
            string message)
        {
            if (recordMessage != null)
                recordMessage(message);
            if (output != null)
                output.ShowError(owner, message);
        }
    }
}
