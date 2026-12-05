using System.Windows.Forms;

namespace Kazuko_FnB.UI.Controls
{
    /// <summary>Nhãn và ô lọc nằm chung một khối để thanh lọc xuống dòng không tách hai thứ.</summary>
    internal static class FilterGroup
    {
        internal static void Add(Control bar, params Control[] controls)
        {
            var group = new FlowLayoutPanel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                WrapContents = false,
                Margin = new Padding(0),
                Padding = new Padding(0)
            };
            group.Controls.AddRange(controls);
            bar.Controls.Add(group);
        }

        /// <summary>Tô nền các khối theo nền thanh lọc.</summary>
        internal static void Paint(Control bar)
        {
            foreach (Control c in bar.Controls)
                if (c is FlowLayoutPanel)
                    c.BackColor = bar.BackColor;
        }
    }
}
