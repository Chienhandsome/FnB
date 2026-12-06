using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Text;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.UI.Dialogs;

namespace Kazuko_FnB.UI
{
    /// <summary>Hộp chữ nhiều dòng theo theme: nhập lý do Đánh dấu bỏ, hoặc xem Nhật ký HĐĐT (chỉ đọc).</summary>
    internal sealed class EInvoiceTextDialog : ThemedDialog
    {
        private readonly TextBox _text = new TextBox { Multiline = true, ScrollBars = ScrollBars.Vertical, Dock = DockStyle.Fill };

        private EInvoiceTextDialog(string title, string subtitle, string text, bool readOnly, int width, int height)
            : base(title, subtitle, width, height)
        {
            _text.Font = EInvoiceUi.Font(readOnly ? 9.5f : 10f);
            _text.ReadOnly = readOnly;
            _text.Text = text ?? "";
            Body.Controls.Add(_text);
            if (readOnly)
            {
                AddButton("Đóng", "primary", delegate { Close(); });
            }
            else
            {
                AddButton("Đồng ý", "primary", delegate
                {
                    if (string.IsNullOrWhiteSpace(_text.Text))
                    {
                        Msg.Warning(this, "Nhập lý do.");
                        return;
                    }
                    DialogResult = DialogResult.OK;
                });
                AddButton("Thôi", null, delegate { DialogResult = DialogResult.Cancel; });
            }
        }

        /// <summary>Hỏi lý do; null nếu người dùng thôi.</summary>
        public static string AskReason(IWin32Window owner, string title, string subtitle)
        {
            using (var dlg = new EInvoiceTextDialog(title, subtitle, "", false, 520, 300))
                return dlg.ShowDialog(owner) == DialogResult.OK ? dlg._text.Text.Trim() : null;
        }

        /// <summary>Hộp xem chữ chỉ đọc dùng chung (nhật ký AppFood...).</summary>
        public static void ShowText(IWin32Window owner, string title, string subtitle, string text)
        {
            using (var dlg = new EInvoiceTextDialog(title, subtitle, text, true, 760, 460))
                dlg.ShowDialog(owner);
        }

        public static void ShowLogs(IWin32Window owner, string billNumber, IList<EInvoiceLogEntry> logs)
        {
            var sb = new StringBuilder();
            foreach (EInvoiceLogEntry l in logs)
            {
                sb.Append(l.Time.ToString("dd/MM/yyyy HH:mm:ss", CultureInfo.InvariantCulture))
                  .Append("  ").Append(l.Operation)
                  .Append("  [").Append(l.Result).Append(l.HttpStatus > 0 ? " " + l.HttpStatus : "").Append("]  ")
                  .Append(l.Message).Append("\r\n");
            }
            if (sb.Length == 0)
                sb.Append("Chưa có nhật ký.");
            using (var dlg = new EInvoiceTextDialog("Nhật ký HĐĐT — bill " + billNumber, "Mỗi lần gọi nhà cung cấp một dòng (không ghi mật khẩu, token).", sb.ToString(), true, 760, 460))
                dlg.ShowDialog(owner);
        }

        /// <summary>Chỉ cho --render-screen.</summary>
        internal static EInvoiceTextDialog CreateForPreview()
        {
            return new EInvoiceTextDialog("Đánh dấu bỏ", "Hóa đơn bị cơ quan thuế từ chối; nhập lý do để được xuất lại.", "", false, 520, 300);
        }
    }
}
