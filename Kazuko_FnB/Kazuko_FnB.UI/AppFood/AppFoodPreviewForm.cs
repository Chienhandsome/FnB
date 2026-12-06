using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Theme;

namespace Kazuko_FnB.UI.Dialogs
{
    /// <summary>Khung chứa màn AppFood, chỉ để chụp bằng <c>--render-screen preview.appfood</c>.</summary>
    internal sealed class AppFoodPreviewForm : Form, IScreenPreview
    {
        private readonly AppFoodView _view;

        public AppFoodPreviewForm(UserSession session)
        {
            AutoScaleMode = AutoScaleMode.None;
            Text = AppFoodUi.Title;
            ClientSize = new Size(1360, 740);
            _view = new AppFoodView(session) { Dock = DockStyle.Fill };
            Controls.Add(_view);
            BackColor = ThemeManager.Current.Background;
        }

        public void Preview(string option)
        {
            int tab;
            if (option != null && option.StartsWith("tab=") && int.TryParse(option.Substring(4), out tab))
                _view.SelectTab(tab);
        }
    }
}
