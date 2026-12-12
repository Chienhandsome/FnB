using System;
using System.Globalization;
using System.Threading;

namespace Kazuko_FnB.UI.Printing
{
    /// <summary>
    /// Dựng báo cáo FastReport với dấu ngăn nghìn là dấu chấm, thập phân là dấu phẩy (125.000), không phụ thuộc
    /// cài đặt vùng của Windows (máy để en-US thì mẫu "#,##0" ra 125,000). Chỉ đổi định dạng số; ngày giữ theo máy
    /// vì mẫu gốc ghi định dạng ngày tường minh. Chiến chốt 12/12/2026: giữ thanh công cụ xem trước tiếng Anh.
    /// </summary>
    internal static class ReportNumberCulture
    {
        public static T Run<T>(Func<T> action)
        {
            CultureInfo old = Thread.CurrentThread.CurrentCulture;
            var c = (CultureInfo)old.Clone();
            c.NumberFormat.NumberGroupSeparator = ".";
            c.NumberFormat.NumberDecimalSeparator = ",";
            c.NumberFormat.CurrencyGroupSeparator = ".";
            c.NumberFormat.CurrencyDecimalSeparator = ",";
            c.NumberFormat.PercentGroupSeparator = ".";
            c.NumberFormat.PercentDecimalSeparator = ",";
            Thread.CurrentThread.CurrentCulture = c;
            try
            {
                return action();
            }
            finally
            {
                Thread.CurrentThread.CurrentCulture = old;
            }
        }
    }
}
