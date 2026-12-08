using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Theme;

namespace Kazuko_FnB.UI.Dialogs
{
    /// <summary>Khung chứa màn "Từ xa", chỉ để chụp bằng <c>--render-screen preview.remote</c>.</summary>
    internal sealed class RemoteOrderPreviewForm : Form
    {
        public RemoteOrderPreviewForm(UserSession session)
        {
            AutoScaleMode = AutoScaleMode.None;
            Text = RemoteOrderUi.Title;
            ClientSize = new Size(1360, 700);
            Controls.Add(new RemoteOrderView(session) { Dock = DockStyle.Fill });
            BackColor = ThemeManager.Current.Background;
        }
    }
}
