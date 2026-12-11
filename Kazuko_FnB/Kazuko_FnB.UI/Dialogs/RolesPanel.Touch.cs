using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.UI.Controls;

namespace Kazuko_FnB.UI.Dialogs
{
    internal sealed partial class RolesPanel
    {
        private Font _touchFont;

        /// <summary>Cỡ cảm ứng: dòng và nút to, chạm cả ô (không chỉ dấu tích). Gọi trước SetGroup.</summary>
        public void UseTouchSize()
        {
            float s = DeviceDpi / 96f;
            _touchFont = new Font(Kazuko_FnB.Theme.ThemeManager.BodyFontName, 12f);
            Font = _touchFont;
            Enlarge(this, s);
            foreach (DataGridView grid in new[] { _funcGrid, _repGrid })
            {
                grid.RowTemplate.Height = (int)(44 * s);
                grid.ColumnHeadersHeight = (int)(40 * s);
            }
            _funcGrid.CellContentClick -= OnFuncClick;
            _funcGrid.CellClick += OnFuncClick;
            _repGrid.CellContentClick -= OnReportClick;
            _repGrid.CellClick += OnReportClick;
        }

        private static void Enlarge(Control root, float s)
        {
            foreach (Control c in root.Controls)
            {
                var tree = c as TreeView;
                if (tree != null)
                {
                    tree.ItemHeight = (int)(40 * s);
                    tree.Width = (int)(250 * s);
                }
                else if (c is FlatButton)
                {
                    c.Height = (int)(44 * s);
                    c.Width = (int)(c.Width * 1.15f);
                }
                else if (c is FlowLayoutPanel)
                {
                    c.Height = (int)(54 * s);
                }
                if (!(c is DataGridView))
                    Enlarge(c, s);
            }
        }

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
            if (disposing && _touchFont != null)
                _touchFont.Dispose();
        }
    }
}
