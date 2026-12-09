using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Tv;

namespace Kazuko_FnB.UI.Dialogs
{
    /// <summary>Khung chứa màn "TV quảng cáo", chỉ để chụp thử bằng <c>--render-screen preview.tv</c>.</summary>
    internal sealed class TvAdminPreviewForm : Form, IScreenPreview
    {
        private readonly TvAdminView _view;

        public TvAdminPreviewForm(UserSession session)
        {
            AutoScaleMode = AutoScaleMode.None;
            Text = TvAdminView.Title;
            ClientSize = new Size(1360, 700);
            _view = new TvAdminView(session) { Dock = DockStyle.Fill };
            Controls.Add(_view);
            BackColor = ThemeManager.Current.Background;
        }

        public void Preview(string option)
        {
            _view.Preview(option);
        }
    }
}
