using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using Kazuko_FnB.Theme;

namespace Kazuko_FnB.UI.Controls
{
    /// <summary>
    /// Menu chuột phải dùng chung cho mọi màn hình: cùng renderer với menu chính (<see cref="ThemedMenuRenderer"/>), khung bo góc,
    /// tự đổi màu khi đổi theme. Dùng AddItem/AddSeparator thay vì tự tạo ToolStripMenuItem rồi tô màu.
    /// Gán vào control bằng <c>control.ContextMenuStrip = menu</c>.
    /// </summary>
    internal sealed class ThemedContextMenu : ContextMenuStrip
    {
        // Mỗi mục thêm vào làm cả menu bố cục lại; hoãn tới lúc menu sắp mở lần đầu.
        private bool _layoutHeld;

        /// <summary>Số lần mọi menu chuột phải bắt đầu mở (kể cả lần bị hủy); GridContextMenu dùng để biết màn đã tự mở menu riêng chưa.</summary>
        internal static int OpeningCount { get; private set; }

        public ThemedContextMenu()
        {
            float s = DeviceDpi / 96f;
            Font = AppFonts.Body(10f);
            // Lề icon luôn bật: mọi mục (mọi cấp) có ảnh trong suốt giữ chỗ, renderer vẽ icon đè lên (ContextMenuStyler).
            // Lề dấu chọn chỉ bật khi menu có mục tích chọn, để dấu chọn không đè icon.
            ShowImageMargin = true;
            ShowCheckMargin = false;
            DropShadowEnabled = true;
            Padding = new Padding((int)(6 * s));
            Renderer = new ThemedMenuRenderer(ThemeManager.Current);
            ThemeManager.ThemeChanged += OnThemeChanged;
            Resize += delegate { ApplyRoundedRegion(); };
            SuspendLayout();
            _layoutHeld = true;
        }

        /// <summary>Thêm một mục. onClick có thể null (gán sau).</summary>
        public ToolStripMenuItem AddItem(string text, EventHandler onClick)
        {
            return AddItem(text, Keys.None, onClick);
        }

        /// <summary>Thêm một mục kèm phím tắt hiển thị (shortcut = Keys.None thì không hiện).</summary>
        public ToolStripMenuItem AddItem(string text, Keys shortcut, EventHandler onClick)
        {
            float s = DeviceDpi / 96f;
            var item = new ToolStripMenuItem(text)
            {
                Font = Font,
                Padding = new Padding((int)(6 * s), (int)(5 * s), (int)(14 * s), (int)(5 * s))
            };
            if (shortcut != Keys.None)
            {
                item.ShortcutKeys = shortcut;
                item.ShowShortcutKeys = true;
            }
            if (onClick != null)
                item.Click += onClick;
            Items.Add(item);
            return item;
        }

        public void AddSeparator()
        {
            Items.Add(new ToolStripSeparator());
        }

        // Mục thêm bằng Items.Add (kể cả new ToolStripMenuItem) cũng có chỗ giữ ảnh ngay khi thêm.
        protected override void OnItemAdded(ToolStripItemEventArgs e)
        {
            base.OnItemAdded(e);
            var mi = e.Item as ToolStripMenuItem;
            if (mi != null)
                ContextMenuStyler.Adopt(mi, this);
        }

        // Phải bố cục trước base: menu chưa bố cục thì WinForms coi là không có mục nào và tự hủy việc mở.
        protected override void SetVisibleCore(bool visible)
        {
            if (visible && _layoutHeld)
            {
                _layoutHeld = false;
                ResumeLayout(true);
            }
            base.SetVisibleCore(visible);
        }

        // Sau khi các handler Opening của màn đã đổ lại mục / đổi trạng thái chọn thì xử lý lại cả cây mục.
        protected override void OnOpening(CancelEventArgs e)
        {
            OpeningCount++;
            base.OnOpening(e);
            if (!e.Cancel)
                ContextMenuStyler.PrepareRoot(this);
        }

        private void OnThemeChanged(object sender, EventArgs e)
        {
            Renderer = new ThemedMenuRenderer(ThemeManager.Current);
            ContextMenuStyler.RefreshRenderer(Items, Renderer);
            Invalidate();
        }

        // Bo góc cả khung (giống menu thả xuống của menu chính).
        private void ApplyRoundedRegion()
        {
            if (Width <= 0 || Height <= 0)
                return;
            float s = DeviceDpi / 96f;
            using (GraphicsPath gp = Draw.Rounded(new RectangleF(0, 0, Width, Height), 12 * s))
            {
                Region old = Region;
                Region = new Region(gp);
                if (old != null)
                    old.Dispose();
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
                ThemeManager.ThemeChanged -= OnThemeChanged;
            base.Dispose(disposing);
        }
    }
}
