using System.Windows.Forms;
using Kazuko_FnB.Theme;

namespace Kazuko_FnB.UI.Controls
{
    /// <summary>Nối nút "Tổng" với dòng tổng của một lưới: bấm để hiện/ẩn, nút lún khi đang hiện.</summary>
    internal static class GridTotalToggle
    {
        internal static void Wire(FlatButton button, DataGridView grid)
        {
            GridTotalFooter footer = null;
            string normalTag = button.Tag as string;
            button.Click += delegate
            {
                if (footer == null || footer.IsDisposed)
                    footer = GridTotalFooter.Attach(grid);
                bool on = footer.Toggle();
                string tag = on ? "selected" : normalTag;
                button.Tag = tag;
                ThemeApplier.ApplyButton(button, ThemeManager.Current, tag);
            };
        }
    }
}
