using System;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;

namespace Kazuko_FnB.UI
{
    /// <summary>Phần dùng chung của các màn hóa đơn điện tử (docs/specs/hoa-don-dien-tu/giao-dien.md).</summary>
    internal static class EInvoiceUi
    {
        public const string MenuRootId = "ext.einvoice";
        public const string MenuRootTitle = "HĐĐT";
        public const string QuickGroupTitle = "Hóa đơn điện tử";
        public const string ListMenuId = "ext.einvoice.list";
        public const string ConfigMenuId = "ext.einvoice.config";
        public const string ListTitle = "Danh sách HĐĐT";
        public const string ConfigTitle = "Cấu hình kết nối";

        /// <summary>Thư mục lưu PDF lần trước (nhớ trong phiên chạy app).</summary>
        private static string _pdfFolder;

        public static string Money(decimal value)
        {
            return value.ToString("#,##0", AppCulture.Vi);
        }

        public static string StoreName(UserSession session, string storeId)
        {
            if (session != null && session.Stores != null)
            {
                foreach (StoreRecord s in session.Stores)
                {
                    if (string.Equals(s.Id, storeId, StringComparison.OrdinalIgnoreCase))
                        return s.Name;
                }
            }
            return "";
        }

        public static Font Font(float size = 10f, bool bold = false)
        {
            return new Font(bold ? "Segoe UI Semibold" : "Segoe UI", size);
        }

        /// <summary>
        /// Chạy việc chậm (gọi nhà cung cấp, tối đa 90 giây) ngoài luồng giao diện rồi quay lại luồng giao diện.
        /// Lỗi nghiệp vụ (<see cref="EInvoiceException"/>) và lỗi khác đều chuyển thành chuỗi cho <paramref name="done"/>.
        /// </summary>
        public static async void RunAsync<T>(Control owner, Func<T> work, Action<T, string> done)
        {
            T result = default(T);
            string error = null;
            try
            {
                result = await Task.Run(work);
            }
            catch (EInvoiceException ex)
            {
                error = UserError.Text(ex);
            }
            catch (Exception ex)
            {
                error = "Lỗi: " + UserError.Text(ex);
            }
            if (owner.IsDisposed)
                return;
            done(result, error);
        }

        /// <summary>Hỏi chỗ lưu PDF (nhớ thư mục lần trước), ghi file rồi mở.</summary>
        public static void SavePdf(IWin32Window owner, EInvoiceRecord rec, byte[] pdf)
        {
            string name = "HDDT_" + (rec.Symbol ?? "") + "_" + (string.IsNullOrEmpty(rec.InvoiceNumber) ? rec.BillNumber : rec.InvoiceNumber) + ".pdf";
            foreach (char c in Path.GetInvalidFileNameChars())
                name = name.Replace(c, '_');
            using (var dlg = new SaveFileDialog { Filter = "PDF (*.pdf)|*.pdf", FileName = name })
            {
                if (!string.IsNullOrEmpty(_pdfFolder) && Directory.Exists(_pdfFolder))
                    dlg.InitialDirectory = _pdfFolder;
                if (dlg.ShowDialog(owner) != DialogResult.OK)
                    return;
                try
                {
                    File.WriteAllBytes(dlg.FileName, pdf);
                    _pdfFolder = Path.GetDirectoryName(dlg.FileName);
                    Process.Start(new ProcessStartInfo(dlg.FileName) { UseShellExecute = true });
                }
                catch (Exception ex)
                {
                    Msg.Error(owner, "Không lưu/mở được file PDF: " + UserError.Text(ex));
                }
            }
        }
    }
}
