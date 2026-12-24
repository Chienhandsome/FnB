using System;
using System.Collections.Generic;
using System.Windows.Forms;
using FastReport;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.UI.Printing
{
    /// <summary>
    /// Điều phối luồng "In danh sách" dùng chung cho mọi màn có <see cref="DataGridView"/>:
    /// mở hộp "Cấu hình trang in", đọc mẫu cơ bản STEMPLATE theo tên (SFORMID trống, STATUS = 30),
    /// đọc thông tin công ty SCONFIG, dựng bảng qua <see cref="ListPrintBuilder"/> và mở cửa sổ xem trước "In danh sách".
    /// Không bao giờ ghi CSDL.
    /// </summary>
    internal sealed class ListPrintCoordinator
    {
        private bool _isBusy;

        /// <summary>In danh sách của một lưới bất kỳ bằng CSDL của phiên đăng nhập (menu chuột phải).</summary>
        public static void PrintGrid(DataGridView grid, string title)
        {
            new ListPrintCoordinator().Print(grid, null, Kazuko_FnB.Services.AppSession.DatabasePath, grid, title);
        }

        public bool IsBusy
        {
            get { return _isBusy; }
        }

        public bool Print(
            Control hostControl,
            Control triggerButton,
            string databasePath,
            DataGridView grid,
            string defaultTitle,
            ICollection<string> excludedColumnNames = null,
            IPrintOutputHandler outputOverride = null,
            Func<ListPrintConfigDialog, DialogResult> configDialogOpenerOverride = null,
            Func<string, PrintTemplateRecord> templateLoaderOverride = null,
            Action<string> recordMessage = null)
        {
            if (_isBusy || grid == null || string.IsNullOrEmpty(databasePath))
                return false;

            IPrintOutputHandler output = outputOverride ?? new WinFormsPrintOutputHandler();
            IWin32Window owner = hostControl == null ? null : hostControl.FindForm();

            List<ListPrintColumnSpec> columns = ListPrintBuilder.CollectColumns(grid, excludedColumnNames);
            if (columns.Count == 0)
            {
                ReportInfo(output, owner, ListPrintConstants.NoPrintableColumnsMessage, recordMessage);
                return false;
            }

            _isBusy = true;
            bool oldEnabled = triggerButton != null && triggerButton.Enabled;
            Cursor oldCursor = hostControl != null ? hostControl.Cursor : Cursors.Default;
            try
            {
                if (triggerButton != null)
                    triggerButton.Enabled = false;

                var templateCache = new Dictionary<string, PrintTemplateRecord>(StringComparer.OrdinalIgnoreCase);
                Func<ListPrintConfig, bool> overflowChecker = delegate (ListPrintConfig cfg)
                {
                    if (cfg == null || cfg.SelectedColumns == null || cfg.SelectedColumns.Count == 0)
                        return false;
                    string tplKey = cfg.TemplateName ?? "";
                    PrintTemplateRecord tpl;
                    if (!templateCache.TryGetValue(tplKey, out tpl))
                    {
                        try
                        {
                            tpl = templateLoaderOverride != null
                                ? templateLoaderOverride(cfg.TemplateName)
                                : new PrintTemplateRepository(databasePath).LoadBaseTemplateByName(cfg.TemplateName);
                            templateCache[tplKey] = tpl;
                        }
                        catch
                        {
                            tpl = null;
                        }
                    }
                    float tblW = ListPrintTemplateInjector.ResolveTableWidth(tpl, cfg.TemplateName);
                    return ListPrintBuilder.CheckNumericOverflow(grid, cfg, tblW, ListPrintStyle.FromTemplate(tpl));
                };

                ListPrintConfig config;
                using (var dlg = new ListPrintConfigDialog(defaultTitle ?? "", columns, overflowChecker))
                {
                    DialogResult dr = configDialogOpenerOverride != null
                        ? configDialogOpenerOverride(dlg)
                        : dlg.ShowDialog(owner);
                    if (dr != DialogResult.OK || dlg.Result == null)
                        return false;
                    config = dlg.Result;
                }

                if (config.SelectedColumns == null || config.SelectedColumns.Count == 0)
                {
                    ReportInfo(output, owner, ListPrintConstants.NoColumnSelectedMessage, recordMessage);
                    return false;
                }

                if (hostControl != null)
                    hostControl.Cursor = Cursors.WaitCursor;

                PrintTemplateRecord baseTemplate;
                try
                {
                    if (!templateCache.TryGetValue(config.TemplateName ?? "", out baseTemplate))
                    {
                        baseTemplate = templateLoaderOverride != null
                            ? templateLoaderOverride(config.TemplateName)
                            : new PrintTemplateRepository(databasePath).LoadBaseTemplateByName(config.TemplateName);
                    }
                }
                catch (DataAccessException ex)
                {
                    ReportError(output, owner, "Không đọc được mẫu in '" + (config.TemplateName ?? "") + "': " + UserError.Text(ex), recordMessage);
                    return false;
                }

                if (baseTemplate == null)
                {
                    ReportError(output, owner,
                        "Không tìm thấy mẫu in '" + (config.TemplateName ?? "") + "' trong cơ sở dữ liệu.",
                        recordMessage);
                    return false;
                }

                CompanyPrintInfo company = FormPrintCoordinator.LoadCompanyInfoSafe(databasePath);

                Report preparedReport;
                PrintJobData job;
                string prepError;
                if (!ListPrintBuilder.TryBuildAndPrepare(grid, config, baseTemplate, company, out preparedReport, out job, out prepError))
                {
                    ReportError(output, owner, prepError, recordMessage);
                    return false;
                }

                using (job)
                using (preparedReport)
                {
                    if (hostControl != null)
                        hostControl.Cursor = oldCursor;
                    try
                    {
                        output.ShowPreview(owner, preparedReport, baseTemplate, ListPrintConstants.PreviewTitle);
                        return true;
                    }
                    catch (Exception ex)
                    {
                        ReportError(output, owner,
                            FastReportEngine.FormatError(FastReportEngine.DisplayTemplateName(baseTemplate), "xem trước", ex),
                            recordMessage);
                        return false;
                    }
                }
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

        private static void ReportError(IPrintOutputHandler output, IWin32Window owner, string message, Action<string> recordMessage)
        {
            if (recordMessage != null)
                recordMessage(message);
            output.ShowError(owner, message);
        }

        private static void ReportInfo(IPrintOutputHandler output, IWin32Window owner, string message, Action<string> recordMessage)
        {
            if (recordMessage != null)
                recordMessage(message);
            output.ShowInfo(owner, message);
        }
    }
}
