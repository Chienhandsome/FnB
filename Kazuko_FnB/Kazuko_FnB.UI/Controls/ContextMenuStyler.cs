using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.CompilerServices;
using System.Windows.Forms;
using Kazuko_FnB.Theme;

namespace Kazuko_FnB.UI.Controls
{
    /// <summary>
    /// Phần chung để mọi mục của <see cref="ThemedContextMenu"/> (mọi cấp, kể cả mục tạo bằng new ToolStripMenuItem rồi
    /// Items.Add / DropDownItems.Add) có chỗ giữ ảnh trong suốt cho ô icon, lề icon bật, dấu chọn không đè icon,
    /// menu con dùng đúng renderer và bo góc. Gọi từ ThemedContextMenu (lúc thêm mục, lúc mở menu) và từ
    /// DropDown.Opening của từng menu con, nên màn hình không phải sửa từng chỗ.
    /// </summary>
    internal static class ContextMenuStyler
    {
        private const int IconSize96 = 24;

        private static readonly System.Collections.Generic.Dictionary<int, Bitmap> Placeholders =
            new System.Collections.Generic.Dictionary<int, Bitmap>();

        // Menu con đã nối sự kiện Opening / Resize (mỗi menu con chỉ nối một lần).
        private static readonly ConditionalWeakTable<ToolStripDropDown, object> Hooked =
            new ConditionalWeakTable<ToolStripDropDown, object>();

        private static readonly object Marker = new object();

        /// <summary>ThemedContextMenu gốc chứa strip này (qua chuỗi menu con); null nếu không thuộc menu chuột phải nào.</summary>
        public static ThemedContextMenu RootOf(ToolStrip strip)
        {
            while (strip != null)
            {
                var root = strip as ThemedContextMenu;
                if (root != null)
                    return root;
                var dd = strip as ToolStripDropDown;
                if (dd == null || dd.OwnerItem == null)
                    return null;
                strip = dd.OwnerItem.Owner;
            }
            return null;
        }

        /// <summary>Mục thuộc ThemedContextMenu hoặc menu con của nó (không tính menu chính trên cùng).</summary>
        public static bool IsContextMenuItem(ToolStripItem item)
        {
            return item != null && RootOf(item.Owner) != null;
        }

        /// <summary>Gọi lúc menu gốc sắp mở: bật lề icon, tự đặt lề dấu chọn và xử lý lại cả cây mục.</summary>
        public static void PrepareRoot(ThemedContextMenu root)
        {
            root.ShowImageMargin = true;
            root.ShowCheckMargin = HasCheckable(root.Items);
            StyleTree(root.Items, root);
        }

        /// <summary>Xử lý một mục mới thêm vào menu gốc (và menu con của nó nếu đã có sẵn).</summary>
        public static void Adopt(ToolStripMenuItem item, ThemedContextMenu root)
        {
            StyleItem(item, root);
            if (item.HasDropDownItems)
            {
                HookDropDown(item.DropDown);
                StyleSub(item, root);
            }
        }

        /// <summary>Đổi theme lúc chạy: menu con đã dựng cũng nhận renderer mới.</summary>
        public static void RefreshRenderer(ToolStripItemCollection items, ToolStripRenderer renderer)
        {
            foreach (ToolStripItem it in items)
            {
                var mi = it as ToolStripMenuItem;
                if (mi == null || !mi.HasDropDown)
                    continue;
                mi.DropDown.Renderer = renderer;
                RefreshRenderer(mi.DropDownItems, renderer);
            }
        }

        private static void StyleTree(ToolStripItemCollection items, ThemedContextMenu root)
        {
            foreach (ToolStripItem it in items)
            {
                var mi = it as ToolStripMenuItem;
                if (mi != null)
                    Adopt(mi, root);
            }
        }

        private static void StyleItem(ToolStripMenuItem item, ThemedContextMenu root)
        {
            float s = root.DeviceDpi / 96f;
            // Ảnh trong suốt giữ chỗ cho ô icon; ThemedMenuRenderer vẽ icon đè lên đúng chỗ ảnh.
            item.ImageScaling = ToolStripItemImageScaling.None;
            if (item.Image == null)
                item.Image = Placeholder((int)(IconSize96 * s));
            var pad = new Padding((int)(6 * s), (int)(5 * s), (int)(14 * s), (int)(5 * s));
            if (item.Padding.Vertical < pad.Vertical || item.Padding.Horizontal < pad.Horizontal)
                item.Padding = pad;
        }

        // Menu con: lề icon bật, lề dấu chọn chỉ bật khi có mục tích chọn, cùng renderer và font với menu gốc, bo góc.
        private static void StyleSub(ToolStripMenuItem owner, ThemedContextMenu root)
        {
            var dd = owner.DropDown as ToolStripDropDownMenu;
            if (dd != null)
            {
                dd.ShowImageMargin = true;
                dd.ShowCheckMargin = HasCheckable(dd.Items);
                dd.Padding = root.Padding;
                dd.Font = root.Font;
                if (!ReferenceEquals(dd.Renderer, root.Renderer))
                    dd.Renderer = root.Renderer;
            }
            StyleTree(owner.DropDownItems, root);
        }

        private static void HookDropDown(ToolStripDropDown dd)
        {
            object seen;
            if (Hooked.TryGetValue(dd, out seen))
                return;
            Hooked.Add(dd, Marker);
            // Menu con có thể được đổ lại hoặc đổi trạng thái chọn trước lúc mở: xử lý lại ngay trước khi hiện.
            dd.Opening += OnSubOpening;
            dd.Resize += OnSubResize;
        }

        private static void OnSubOpening(object sender, CancelEventArgs e)
        {
            var dd = sender as ToolStripDropDown;
            if (dd == null)
                return;
            var owner = dd.OwnerItem as ToolStripMenuItem;
            ThemedContextMenu root = owner == null ? null : RootOf(owner.Owner);
            if (root != null)
                StyleSub(owner, root);
        }

        private static void OnSubResize(object sender, EventArgs e)
        {
            var dd = sender as ToolStripDropDown;
            if (dd == null || dd.Width <= 0 || dd.Height <= 0)
                return;
            using (GraphicsPath gp = Draw.Rounded(new RectangleF(0, 0, dd.Width, dd.Height), 12 * dd.DeviceDpi / 96f))
            {
                Region old = dd.Region;
                dd.Region = new Region(gp);
                if (old != null)
                    old.Dispose();
            }
        }

        private static bool HasCheckable(ToolStripItemCollection items)
        {
            foreach (ToolStripItem it in items)
            {
                var mi = it as ToolStripMenuItem;
                if (mi != null && (mi.Checked || mi.CheckOnClick))
                    return true;
            }
            return false;
        }

        private static Bitmap Placeholder(int size)
        {
            size = Math.Max(1, size);
            Bitmap bmp;
            if (!Placeholders.TryGetValue(size, out bmp))
            {
                bmp = new Bitmap(size, size);
                Placeholders[size] = bmp;
            }
            return bmp;
        }

        /// <summary>Dấu chọn theo theme (ô màu chủ đạo, dấu tích trắng) đặt giữa ô dấu chọn, tách khỏi ô icon.</summary>
        public static void DrawCheck(Graphics g, Rectangle area, ThemeTokens t)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float k = g.DpiX / 96f;
            int box = (int)Math.Min(Math.Min(area.Width, area.Height), 18 * k);
            if (box < 4)
                return;
            var b = new Rectangle(area.X + (area.Width - box) / 2, area.Y + (area.Height - box) / 2, box, box);
            using (GraphicsPath p = Draw.Rounded(b, 4 * k))
            using (var fill = new SolidBrush(t.Primary))
                g.FillPath(fill, p);
            using (var pen = new Pen(t.OnPrimary, Math.Max(1.6f, 1.8f * k)))
            {
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;
                pen.LineJoin = LineJoin.Round;
                g.DrawLines(pen, new[]
                {
                    new PointF(b.X + box * 0.25f, b.Y + box * 0.52f),
                    new PointF(b.X + box * 0.43f, b.Y + box * 0.70f),
                    new PointF(b.X + box * 0.76f, b.Y + box * 0.32f)
                });
            }
        }
    }
}
