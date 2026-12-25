using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.UI.Printing
{
    /// <summary>
    /// Dấu vân tay (SHA-256) của mọi thứ quyết định nội dung một báo cáo nhúng: bảng dữ liệu, tham số, mẫu,
    /// cấu hình ẩn hiện cột, logo và ngày hiện tại. Hai lần nạp cùng dấu thì trang dựng ra giống nhau.
    /// Phải tính trước khi đưa dữ liệu cho FastReport vì script của mẫu có thể sửa thẳng vào bảng.
    /// </summary>
    internal static class ReportFingerprint
    {
        /// <summary>Trả null khi không chắc chắn so được (đọc logo lỗi, kiểu dữ liệu lạ): nơi gọi phải dựng lại.</summary>
        public static string Compute(PrintTemplateRecord template, PrintJobData job)
        {
            if (template == null || job == null)
                return null;
            byte[] logo = null;
            if (MayUseLogo(template) && !ReportLogo.TryLoad(out logo))
                return null;

            using (SHA256 sha = SHA256.Create())
            using (var crypto = new CryptoStream(Stream.Null, sha, CryptoStreamMode.Write))
            {
                using (var w = new BinaryWriter(new BufferedStream(crypto, 16384)))
                {
                    w.Write(ServerClock.Today.Ticks);
                    if (!WriteValue(w, template.Id) || !WriteValue(w, template.Name)
                        || !WriteValue(w, template.TemplateXml) || !WriteValue(w, template.TemplateBytes)
                        || !WriteValue(w, logo))
                        return null;
                    WriteFlags(w, job.ConfigVisibilityById ?? template.ConfigVisibilityById);
                    w.Write(job.RaiseStartReportWithData);
                    w.Write(job.DeduplicateVndWordsSuffix);
                    w.Write(job.HideMoneyFields);
                    if (!WriteParameters(w, job) || !WriteData(w, job.DataSet))
                        return null;
                }
                return Convert.ToBase64String(sha.Hash);
            }
        }

        private static bool MayUseLogo(PrintTemplateRecord template)
        {
            // Mẫu chỉ có dạng byte thì không dò được tên ô: cứ đọc logo.
            return string.IsNullOrEmpty(template.TemplateXml)
                || template.TemplateXml.IndexOf(ReportLogo.PictureName, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static void WriteFlags(BinaryWriter w, IDictionary<string, bool> flags)
        {
            w.Write(flags == null ? -1 : flags.Count);
            if (flags == null)
                return;
            foreach (KeyValuePair<string, bool> kv in new SortedDictionary<string, bool>(flags, StringComparer.Ordinal))
            {
                w.Write(kv.Key);
                w.Write(kv.Value);
            }
        }

        private static bool WriteParameters(BinaryWriter w, PrintJobData job)
        {
            w.Write(job.Parameters == null ? -1 : job.Parameters.Count);
            if (job.Parameters != null)
                foreach (KeyValuePair<string, object> kv in new SortedDictionary<string, object>(job.Parameters, StringComparer.Ordinal))
                {
                    w.Write(kv.Key);
                    if (!WriteValue(w, kv.Value))
                        return false;
                }
            w.Write(job.PositionalParameters == null ? -1 : job.PositionalParameters.Count);
            if (job.PositionalParameters != null)
                foreach (KeyValuePair<int, object> kv in new SortedDictionary<int, object>(job.PositionalParameters))
                {
                    w.Write(kv.Key);
                    if (!WriteValue(w, kv.Value))
                        return false;
                }
            return true;
        }

        private static bool WriteData(BinaryWriter w, DataSet data)
        {
            w.Write(data == null ? -1 : data.Tables.Count);
            if (data == null)
                return true;
            foreach (DataTable table in data.Tables)
            {
                w.Write(table.TableName);
                w.Write(table.Columns.Count);
                foreach (DataColumn col in table.Columns)
                {
                    w.Write(col.ColumnName);
                    w.Write(col.DataType.FullName);
                }
                w.Write(table.Rows.Count);
                foreach (DataRow row in table.Rows)
                {
                    if (row.RowState == DataRowState.Deleted)
                        return false;
                    for (int c = 0; c < table.Columns.Count; c++)
                        if (!WriteValue(w, row[c]))
                            return false;
                }
            }
            return true;
        }

        // Ghi kèm kiểu và độ dài để hai bộ giá trị khác nhau không ra cùng một chuỗi byte.
        private static bool WriteValue(BinaryWriter w, object value)
        {
            if (value == null || value is DBNull)
            {
                w.Write((byte)(value == null ? 0 : 1));
                return true;
            }
            w.Write((byte)2);
            w.Write(value.GetType().FullName);
            var bytes = value as byte[];
            if (bytes != null)
            {
                w.Write(bytes.Length);
                w.Write(bytes);
                return true;
            }
            if (value is DateTime)
            {
                w.Write(((DateTime)value).Ticks);
                return true;
            }
            if (value is double)
            {
                w.Write((double)value);
                return true;
            }
            if (value is float)
            {
                w.Write((float)value);
                return true;
            }
            if (!(value is IConvertible) && !(value is Guid) && !(value is TimeSpan))
                return false;
            w.Write(Convert.ToString(value, CultureInfo.InvariantCulture) ?? "");
            return true;
        }
    }
}
