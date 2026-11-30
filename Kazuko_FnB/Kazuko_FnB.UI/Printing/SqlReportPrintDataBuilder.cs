using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.UI.Printing
{
    /// <summary>
    /// Dựng PrintJobData (DataSet "Data" / "Table0" đúng tên cột SQL gốc và các tham số báo cáo + công ty)
    /// cho các báo cáo SQL dùng chung (đợt B1). Không truy vấn DB; FastReportEngine tự gỡ Total trùng tên tham số.
    /// </summary>
    internal static class SqlReportPrintDataBuilder
    {
        public static PrintJobData Build(
            SqlReportResult result,
            IList<SqlReportParamDefinition> paramDefs,
            IDictionary<string, object> paramValues,
            IDictionary<string, string> paramDisplayTexts,
            CompanyPrintInfo companyInfo,
            string printedBy)
        {
            if (result == null)
                throw new ArgumentNullException("result");

            var ds = new DataSet("Data");
            SqlReportDefinition def = SqlReportRegistry.GetByCode(result.Code);
            string defaultFileName = def != null && !string.IsNullOrWhiteSpace(def.DefaultFileName)
                ? def.DefaultFileName
                : "BaoCao";
            string title = !string.IsNullOrWhiteSpace(result.ReportTitle)
                ? result.ReportTitle
                : (def != null ? def.DefaultTitle : PrintConstants.DefaultPreviewTitle);

            if (result.AccessDenied)
            {
                ds.Tables.Add(new DataTable("Table0"));
                return new PrintJobData
                {
                    DataSet = ds,
                    DefaultFileName = defaultFileName,
                    PreviewTitle = title,
                    RaiseStartReportWithData = false
                };
            }

            DataTable copy = result.Table != null ? result.Table.Copy() : new DataTable("Table0");
            copy.TableName = "Table0";
            ds.Tables.Add(copy);

            if (result.ExtraTables != null)
            {
                for (int i = 0; i < result.ExtraTables.Count; i++)
                {
                    DataTable extra = result.ExtraTables[i];
                    if (extra == null)
                        continue;
                    DataTable extraCopy = extra.Copy();
                    if (string.IsNullOrWhiteSpace(extraCopy.TableName))
                        extraCopy.TableName = "Table" + (i + 1);
                    ds.Tables.Add(extraCopy);
                }
            }

            var job = new PrintJobData
            {
                DataSet = ds,
                DefaultFileName = defaultFileName,
                PreviewTitle = title,
                RaiseStartReportWithData = false
            };

            if (result.PositionalReportParams != null)
            {
                foreach (KeyValuePair<int, object> kv in result.PositionalReportParams)
                    job.PositionalParameters[kv.Key] = kv.Value;
            }

            if (paramDefs != null)
            {
                for (int i = 0; i < paramDefs.Count; i++)
                {
                    SqlReportParamDefinition p = paramDefs[i];
                    if (p == null || string.IsNullOrWhiteSpace(p.Name))
                        continue;

                    object rawVal = null;
                    if (paramValues != null)
                        paramValues.TryGetValue(p.Name, out rawVal);

                    string display = null;
                    if (paramDisplayTexts != null)
                        paramDisplayTexts.TryGetValue(p.Name, out display);

                    job.Parameters[p.Name] = FormatParameterForReport(p, rawVal, display);
                }
            }

            CompanyPrintInfo company = companyInfo ?? new CompanyPrintInfo();
            job.Parameters[PrintConstants.ConfigCompanyName] = company.CompanyName ?? "";
            job.Parameters[PrintConstants.ConfigCompanyAddress] = company.CompanyAddress ?? "";
            job.Parameters[PrintConstants.ConfigCompanyPhone] = company.CompanyPhone ?? "";
            job.Parameters[PrintConstants.ConfigCompanyEmail] = company.CompanyEmail ?? "";
            job.Parameters[PrintConstants.ConfigCompanyFax] = company.CompanyFax ?? "";
            job.Parameters[PrintConstants.PrintedByParameterName] = (printedBy ?? "").Trim();

            return job;
        }

        private static object FormatParameterForReport(
            SqlReportParamDefinition param,
            object rawValue,
            string displayText)
        {
            switch (param.ControlType)
            {
                case SqlReportParamControl.Date:
                    if (rawValue is DateTime)
                        return ((DateTime)rawValue).Date.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);
                    return "";

                case SqlReportParamControl.Lookup:
                    if (!string.IsNullOrWhiteSpace(displayText))
                        return displayText.Trim();
                    string rawStr = rawValue == null || rawValue is DBNull ? "" : Convert.ToString(rawValue, CultureInfo.InvariantCulture);
                    return string.IsNullOrWhiteSpace(rawStr) ? SqlReportRegistry.AllLookupLabel : rawStr.Trim();

                case SqlReportParamControl.Int:
                    if (rawValue == null || rawValue is DBNull)
                        return 0;
                    return Convert.ToInt32(rawValue, CultureInfo.InvariantCulture);

                case SqlReportParamControl.Checkbox:
                    return rawValue is bool && (bool)rawValue;

                default:
                    return rawValue == null || rawValue is DBNull ? "" : Convert.ToString(rawValue, CultureInfo.CurrentCulture);
            }
        }
    }
}
