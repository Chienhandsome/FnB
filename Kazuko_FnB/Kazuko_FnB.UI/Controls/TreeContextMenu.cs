using System;
using System.Drawing;
using System.Runtime.CompilerServices;
using System.Windows.Forms;

namespace Kazuko_FnB.UI.Controls
{
    /// <summary>
    /// Menu chuột phải chung cho mọi cây (TreeView): Mở rộng tất cả, Thu gọn tất cả, Sao chép tên nhánh.
    /// <see cref="AttachDefault"/> được ThemeApplier (và FilterTree) gọi một lần cho mỗi cây; cây nào màn đã tự mở menu riêng
    /// thì không bị hiện thêm (cùng cách đếm với <see cref="GridContextMenu"/>). Không đổi nút đang chọn của cây.
    /// </summary>
    internal static class TreeContextMenu
    {
        private sealed class Slot
        {
            public ThemedContextMenu Menu;
            public TreeNode Target;
        }

        private static readonly ConditionalWeakTable<TreeView, Slot> Attached =
            new ConditionalWeakTable<TreeView, Slot>();

        /// <summary>Menu mặc định đã dựng của cây (null nếu chưa gắn hoặc chưa chuột phải lần nào); cho selftest.</summary>
        internal static ThemedContextMenu DefaultMenuForTest(TreeView tree)
        {
            Slot slot;
            return Attached.TryGetValue(tree, out slot) ? slot.Menu : null;
        }

        public static void AttachDefault(TreeView tree)
        {
            if (tree == null)
                return;
            Slot slot;
            if (Attached.TryGetValue(tree, out slot))
                return;
            slot = new Slot();
            Attached.Add(tree, slot);
            GridContextMenu.EnsureRightDownFilter();

            tree.MouseUp += delegate (object sender, MouseEventArgs e)
            {
                if (e.Button != MouseButtons.Right || !tree.IsHandleCreated)
                    return;
                Point where = e.Location;
                int mark = GridContextMenu.OpeningAtRightDown;
                tree.BeginInvoke(new Action(delegate
                {
                    if (tree.IsDisposed || tree.ContextMenuStrip != null || ThemedContextMenu.OpeningCount != mark)
                        return;
                    if (slot.Menu == null)
                        slot.Menu = Build(tree, slot);
                    slot.Target = tree.GetNodeAt(where) ?? tree.SelectedNode;
                    slot.Menu.Show(tree, where);
                }));
            };
            tree.Disposed += delegate { if (slot.Menu != null) slot.Menu.Dispose(); };
        }

        private static ThemedContextMenu Build(TreeView tree, Slot slot)
        {
            var menu = new ThemedContextMenu();
            ToolStripMenuItem copy = menu.AddItem("Sao chép tên nhánh", delegate
            {
                if (slot.Target != null && !string.IsNullOrEmpty(slot.Target.Text))
                    Clipboard.SetText(slot.Target.Text);
            });
            menu.AddSeparator();
            ToolStripMenuItem expand = menu.AddItem("Mở rộng tất cả", delegate { tree.ExpandAll(); });
            ToolStripMenuItem collapse = menu.AddItem("Thu gọn tất cả", delegate { tree.CollapseAll(); });
            menu.Opening += delegate
            {
                copy.Enabled = slot.Target != null && !string.IsNullOrEmpty(slot.Target.Text);
                bool any = tree.Nodes.Count > 0;
                expand.Enabled = any;
                collapse.Enabled = any;
            };
            return menu;
        }
    }
}
