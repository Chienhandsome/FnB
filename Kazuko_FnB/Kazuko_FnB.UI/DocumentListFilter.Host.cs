using System;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Controls;

namespace Kazuko_FnB.UI
{
    internal sealed partial class DocumentListFilter
    {
        /// <summary>
        /// Khối đặt trên cây bên trái: tiêu đề kèm bánh răng, các ô theo cấu hình, rồi ô "Tìm kiếm" luôn hiện
        /// (không thuộc cấu hình). Gọi sau khi đã BindDate/BindControl; hàm tự đọc cấu hình.
        /// </summary>
        public Control BuildHost(InputBox searchBox, float s)
        {
            var host = new Panel { Width = (int)(300 * s) }; // đặt bề rộng trước để bánh răng neo đúng mép phải
            var search = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                ColumnCount = 2,
                RowCount = 1,
                Padding = new Padding((int)(8 * s), 0, (int)(8 * s), (int)(6 * s)),
                Height = (int)(40 * s)
            };
            search.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 48f));
            search.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 52f));
            search.RowStyles.Add(new RowStyle(SizeType.Absolute, 34 * s));
            searchBox.Inner.Font = AppFonts.Body(10f);
            searchBox.Height = (int)(30 * s);
            searchBox.Anchor = AnchorStyles.Left | AnchorStyles.Right;
            searchBox.Margin = Padding.Empty;
            search.Controls.Add(new Label
            {
                Text = "Tìm kiếm",
                Dock = DockStyle.Fill,
                Margin = Padding.Empty,
                TextAlign = ContentAlignment.MiddleLeft,
                Font = AppFonts.Body(10f)
            }, 0, 0);
            search.Controls.Add(searchBox, 1, 0);

            var header = new Label
            {
                Text = "Điều kiện lọc",
                Dock = DockStyle.Top,
                Width = host.Width,
                Height = (int)(30 * s),
                Padding = new Padding((int)(8 * s), 0, 0, 0),
                TextAlign = ContentAlignment.MiddleLeft,
                Font = AppFonts.Body(10f)
            };
            _panel.ParentScrolls = true;
            EventHandler fit = delegate
            {
                _panel.Height = _panel.ContentHeight();
                host.Height = header.Height + _panel.Height + search.Height;
            };
            FieldsChanged += fit;
            host.Controls.Add(search);
            host.Controls.Add(_panel);
            host.Controls.Add(header);
            AttachGear(header);
            Load();
            fit(this, EventArgs.Empty);
            return host;
        }
    }
}
