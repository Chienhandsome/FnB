using System;
using System.Data;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.UI.Printing
{
    /// <summary>
    /// Dựng DataSet ("Data" / "Table0") và các tham số đúng kiểu cho mẫu in Phiếu thu (6a447203) và Phiếu chi (9f094553)
    /// từ <see cref="VoucherPrintDocument"/> đã đọc lại từ TTHUCHI (docs/specs/in-phieu/nghiep-vu.md).
    /// </summary>
    internal static class VoucherPrintDataBuilder
    {
        public static PrintJobData Build(
            VoucherPrintDocument doc,
            CompanyPrintInfo companyInfo,
            string printedBy)
        {
            if (doc == null)
                throw new ArgumentNullException("doc");

            DateTime ngay = doc.Date == DateTime.MinValue ? ServerClock.Today : doc.Date;
            CompanyPrintInfo company = companyInfo ?? new CompanyPrintInfo();

            var ds = new DataSet("Data");
            DataTable table = CreateTable0Schema();
            ds.Tables.Add(table);

            string docNumber = doc.Name ?? "";
            string safeSuffix = BookingPrintDataBuilder.SanitizeFileNamePart(docNumber);
            string filePrefix = doc.Kind == VoucherKind.Expense ? "Phieu-chi" : "Phieu-thu";

            var job = new PrintJobData
            {
                DataSet = ds,
                DefaultFileName = safeSuffix.Length > 0 ? filePrefix + "-" + safeSuffix : filePrefix,
                PreviewTitle = PrintConstants.DefaultPreviewTitle,
                DeduplicateVndWordsSuffix = true
            };

            job.Parameters["NAME"] = docNumber;
            job.Parameters["NGAY"] = ngay;
            job.Parameters["THU"] = doc.IncomeAmount;
            job.Parameters["CHI"] = doc.ExpenseAmount;
            job.Parameters["TENDOITUONG"] = doc.ObjectName ?? "";
            job.Parameters["DIACHI"] = doc.Address ?? "";
            job.Parameters["DIENGIAI"] = doc.Description ?? "";
            job.Parameters["CHUNGTUGOC"] = doc.OriginalDoc ?? "";
            job.Parameters["NOTE"] = doc.Note ?? "";
            job.Parameters["DLYDOTHUCHI_NAME"] = doc.ReasonName ?? "";
            job.Parameters["DCUAHANG_NAME"] = doc.StoreName ?? "";
            job.Parameters["DTAIKHOANNGANHANG_NAME"] = doc.BankAccountName ?? "";
            job.Parameters[PrintConstants.PrintedByParameterName] = printedBy ?? "";
            job.Parameters[PrintConstants.ConfigCompanyName] = company.CompanyName ?? "";
            job.Parameters[PrintConstants.ConfigCompanyAddress] = company.CompanyAddress ?? "";
            job.Parameters[PrintConstants.ConfigCompanyPhone] = company.CompanyPhone ?? "";
            job.Parameters[PrintConstants.ConfigCompanyEmail] = company.CompanyEmail ?? "";
            job.Parameters[PrintConstants.ConfigCompanyFax] = company.CompanyFax ?? "";

            return job;
        }

        private static DataTable CreateTable0Schema()
        {
            var table = new DataTable("Table0");
            table.Columns.Add("SOTIEN", typeof(decimal));
            table.Columns.Add("SOPHIEU", typeof(string));
            table.Columns.Add("GIATRIDONHANG", typeof(decimal));
            return table;
        }
    }
}
