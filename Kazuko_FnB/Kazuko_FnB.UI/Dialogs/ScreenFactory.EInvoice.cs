using System;
using System.Windows.Forms;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.UI.Dialogs
{
    /// <summary>
    /// Mở màn hóa đơn điện tử (docs/specs/hoa-don-dien-tu/giao-dien.md §2, §3) và các màn chụp thử bằng --render-screen (kèm hộp mẫu "preview.msgbox", "preview.reducepass", "preview.bookingedit").
    /// </summary>
    internal static partial class ScreenFactory
    {
        private static Control TryCreateEInvoiceView(MenuNode node, UserSession session)
        {
            if (string.Equals(node.Id, EInvoiceUi.ListMenuId, StringComparison.Ordinal))
                return new EInvoiceListView(session);
            if (string.Equals(node.Id, EInvoiceUi.ConfigMenuId, StringComparison.Ordinal))
                return new EInvoiceConfigView(session);
            return null;
        }

        private static Form TryCreateEInvoicePreview(string id, UserSession session)
        {
            switch (id)
            {
                case "preview.einvoicelist": return new EInvoicePreviewForm(session, false);
                case "preview.einvoiceconfig": return new EInvoicePreviewForm(session, true);
                case "preview.einvoiceissue": return EInvoiceIssueDialog.CreateForPreview(session);
                case "preview.einvoicereplace": return EInvoiceIssueDialog.CreateForPreview(session, true);
                case "preview.einvoicereason": return EInvoiceTextDialog.CreateForPreview();
                case "preview.msgbox": return ThemedMessageDialog.CreateForPreview();
                case "preview.reducepass": return ReducePasswordDialog.CreateForPreview();
                case "preview.bookingedit": return new BookingEditDialog(session, null, null);
                case "preview.pricechoice": return ServicePriceChoiceDialog.CreateForPreview();
                default: return null;
            }
        }
    }
}
