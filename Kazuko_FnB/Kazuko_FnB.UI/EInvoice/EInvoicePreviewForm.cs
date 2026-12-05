using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Theme;

namespace Kazuko_FnB.UI.Dialogs
{
    /// <summary>
    /// Khung chứa màn HĐĐT, chỉ để chụp bằng <c>--render-screen preview.einvoicelist</c> / <c>preview.einvoiceconfig</c>.
    /// </summary>
    internal sealed class EInvoicePreviewForm : Form, IScreenPreview
    {
        private readonly EInvoiceListView _list;
        private readonly EInvoiceConfigView _config;

        public EInvoicePreviewForm(UserSession session, bool config)
        {
            AutoScaleMode = AutoScaleMode.None;
            Text = config ? EInvoiceUi.ConfigTitle : EInvoiceUi.ListTitle;
            ClientSize = new Size(1360, 740);
            Control view;
            if (config)
                view = _config = new EInvoiceConfigView(session);
            else
                view = _list = new EInvoiceListView(session);
            view.Dock = DockStyle.Fill;
            Controls.Add(view);
            BackColor = ThemeManager.Current.Background;
        }

        public void Preview(string option)
        {
            if (_list != null)
                _list.Preview(option);
            if (_config != null)
                _config.Preview(option);
        }
    }
}
