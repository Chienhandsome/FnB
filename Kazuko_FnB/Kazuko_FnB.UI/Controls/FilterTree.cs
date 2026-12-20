using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Theme;

namespace Kazuko_FnB.UI.Controls
{
    /// <summary>
    /// Cây phân nhóm dưới ô lọc của màn phiếu (như app gốc): thanh thêm, sửa, làm mới; gốc "Tất cả", nút
    /// "Chưa thiết lập" rồi các dòng đang dùng của bảng phân nhóm.
    /// Đồng thời cung cấp bộ vẽ nút cây theo spec style-v8 (viên chọn bo tròn, rê chuột, icon 16px) dùng chung cho CatalogView.
    /// </summary>
    internal sealed partial class FilterTree : Panel
    {
        private const int MinimumVisibleNodes = 5;
        private static readonly CultureInfo ViCulture = CultureInfo.GetCultureInfo("vi-VN");
        private static readonly ConditionalWeakTable<TreeView, TreeV8State> V8Trees =
            new ConditionalWeakTable<TreeView, TreeV8State>();

        private sealed class TreeV8State
        {
            public Func<ThemeTokens> GetTheme;
            public TreeNode HotNode;
            public Font BoldFont;
            public float BoldSize;

            public Font GetBoldFont(Font baseFont)
            {
                float size = baseFont != null ? baseFont.Size : ThemeManager.BodyFontSize;
                if (BoldFont == null || Math.Abs(BoldSize - size) > 0.01f)
                {
                    if (BoldFont != null)
                        BoldFont.Dispose();
                    BoldFont = AppFonts.Bold(size);
                    BoldSize = size;
                }
                return BoldFont;
            }

            public void DisposeFont()
            {
                if (BoldFont != null)
                {
                    BoldFont.Dispose();
                    BoldFont = null;
                }
            }
        }

        private readonly TreeView _tree = new TreeView { Dock = DockStyle.Fill, BorderStyle = BorderStyle.None };
        private readonly Panel _toolbar = new Panel { Dock = DockStyle.Top };
        private readonly FlatButton _add = Glyph("\uE710", "Thêm mới", "add");
        private readonly FlatButton _edit = Glyph("\uE70F", "Chỉnh sửa", "edit");
        private readonly FlatButton _delete = Glyph("\uE74D", "Xóa", "danger");
        private readonly FlatButton _refresh = Glyph("\uE72C", "Làm mới", null);
        private readonly ToolTip _tips = new ToolTip();
        private bool _canAdd;
        private bool _canEdit;
        private bool _canDelete;
        private bool _filling;
        private ThemeTokens _theme = ThemeManager.Current;

        public event EventHandler GroupChanged;
        public event EventHandler AddRequested;
        public event EventHandler EditRequested;
        public event EventHandler DeleteRequested;
        public event EventHandler RefreshRequested;

        /// <summary>Kiểm tra mục đang chọn (theo ID) có xóa được không (vd. chặn mục hệ thống); null = xóa được mọi mục thật.</summary>
        public Func<string, bool> CanDeleteItem { get; set; }

        public FilterTree()
        {
            Dock = DockStyle.Fill;
            float s = DeviceDpi / 96f;
            int btnSize = (int)Math.Round(26 * s);
            int padY = (int)Math.Round(4 * s);
            _toolbar.Height = btnSize + padY * 2;
            int radius = (int)Math.Round(6 * s);
            _delete.Visible = false;
            foreach (FlatButton b in new[] { _add, _edit, _delete, _refresh })
            {
                b.Radius = radius;
                _tips.SetToolTip(b, b.AccessibleName);
                _toolbar.Controls.Add(b);
            }
            LayoutToolbar();
            _add.Click += delegate { Raise(AddRequested); };
            _edit.Click += delegate { if (!string.IsNullOrEmpty(GroupId)) Raise(EditRequested); };
            _delete.Click += delegate { if (CanDeleteSelected()) Raise(DeleteRequested); };
            _refresh.Click += delegate { Raise(RefreshRequested); };

            _tree.Font = new Font(ThemeManager.BodyFontName, ThemeManager.BodyFontSize);
            _tree.ItemHeight = (int)Math.Round(26 * s);
            _tree.HideSelection = false;
            _tree.ShowNodeToolTips = true;
            AttachV8Tree(_tree, delegate { return _theme; });
            _tree.AfterSelect += delegate
            {
                UpdateButtons();
                if (!_filling)
                    Raise(GroupChanged);
            };
            _tree.NodeMouseDoubleClick += delegate(object sender, TreeNodeMouseClickEventArgs e)
            {
                if (_canEdit && !IsTrashNode(e.Node) && !string.IsNullOrEmpty(e.Node.Tag as string))
                    Raise(EditRequested);
            };

            Controls.Add(_tree);
            Controls.Add(_toolbar);
        }

        /// <summary>Dòng đang chọn: null = Tất cả hoặc Thùng rác, rỗng = Chưa thiết lập, còn lại là ID.</summary>
        public string GroupId
        {
            get { return _tree.SelectedNode == null || IsTrashSelected ? null : _tree.SelectedNode.Tag as string; }
        }

        internal TreeView TreeForTest { get { return _tree; } }
        internal FlatButton AddButtonForTest { get { return _add; } }
        internal FlatButton EditButtonForTest { get { return _edit; } }
        internal FlatButton DeleteButtonForTest { get { return _delete; } }
        internal FlatButton RefreshButtonForTest { get { return _refresh; } }

        public void SetPermissions(bool canAdd, bool canEdit)
        {
            SetPermissions(canAdd, canEdit, false);
        }

        public void SetPermissions(bool canAdd, bool canEdit, bool canDelete)
        {
            _canAdd = canAdd;
            _canEdit = canEdit;
            _canDelete = canDelete;
            _add.Visible = canAdd;
            _edit.Visible = canEdit;
            _delete.Visible = canDelete;
            LayoutToolbar();
            UpdateButtons();
        }

        /// <summary>Nạp lại các nút, giữ dòng đang chọn nếu còn.</summary>
        public void SetItems(IEnumerable<LookupItem> items)
        {
            bool keepTrash = IsTrashSelected;
            string keep = GroupId;
            _filling = true;
            _tree.BeginUpdate();
            _tree.Nodes.Clear();
            var root = new TreeNode("Tất cả");
            TreeNode selected = root;
            var unset = new TreeNode("Chưa thiết lập") { Tag = "" };
            root.Nodes.Add(unset);
            if (keep != null && keep.Length == 0)
                selected = unset;
            foreach (LookupItem item in items)
            {
                var node = new TreeNode(item.Name) { Tag = item.Id, ToolTipText = item.Name };
                root.Nodes.Add(node);
                if (item.Id == keep)
                    selected = node;
            }
            AppendTrashNode(root, keepTrash, ref selected);
            _tree.Nodes.Add(root);
            root.Expand();
            _tree.SelectedNode = selected;
            _tree.EndUpdate();
            _filling = false;
            UpdateButtons();
        }

        public void ApplyTheme(ThemeTokens t)
        {
            _theme = t;
            Color hostBack = Parent is CardPanel ? t.Surface : t.Background;
            BackColor = _toolbar.BackColor = hostBack;
            _tree.BackColor = t.Surface;
            _tree.ForeColor = t.Text;
            _tree.LineColor = t.Border;
            TreeContextMenu.AttachDefault(_tree); // cây con riêng của FilterTree không đi qua ThemeApplier
            foreach (FlatButton b in new[] { _add, _edit, _delete, _refresh })
            {
                ThemeApplier.ApplyButton(b, t, b.Tag as string);
                b.SurfaceColor = hostBack;
                b.Invalidate();
            }
            // Làm mới không có tag vai trò riêng: dùng t.Info + chữ sáng theo spec V3.
            _refresh.FillColor = t.Info;
            _refresh.TextColor = t.OnPrimary;
            _refresh.Invalidate();
            _tree.Invalidate();
        }

        /// <summary>
        /// Gắn bộ vẽ style-v8 cho TreeView (viên chọn bo tròn Primary + chữ đậm, rê chuột pha Primary 15%,
        /// icon 16px cho "Tất cả" / "Chưa thiết lập" / "Thùng rác", giữ đường nối cây và nút +/-).
        /// </summary>
        internal static void AttachV8Tree(TreeView tree, Func<ThemeTokens> getTheme)
        {
            if (tree == null)
                return;
            TreeV8State existing;
            if (V8Trees.TryGetValue(tree, out existing))
            {
                existing.GetTheme = getTheme ?? delegate { return ThemeManager.Current; };
                return;
            }
            var state = new TreeV8State { GetTheme = getTheme ?? delegate { return ThemeManager.Current; } };
            V8Trees.Add(tree, state);

            tree.DrawMode = TreeViewDrawMode.OwnerDrawAll;
            tree.DrawNode += delegate(object sender, DrawTreeNodeEventArgs e)
            {
                PaintV8Node(tree, state, e);
            };
            tree.MouseMove += delegate(object sender, MouseEventArgs e)
            {
                TreeNode hit = tree.GetNodeAt(e.X, e.Y);
                if (!ReferenceEquals(hit, state.HotNode))
                {
                    TreeNode prev = state.HotNode;
                    state.HotNode = hit;
                    InvalidateNodeRow(tree, prev);
                    InvalidateNodeRow(tree, hit);
                }
            };
            tree.MouseLeave += delegate
            {
                if (state.HotNode != null)
                {
                    TreeNode prev = state.HotNode;
                    state.HotNode = null;
                    InvalidateNodeRow(tree, prev);
                }
            };
            tree.Disposed += delegate { state.DisposeFont(); };
        }

        internal static string ResolveNodeIconName(string nodeText)
        {
            if (string.IsNullOrWhiteSpace(nodeText))
                return null;
            string trimmed = nodeText.Trim();
            CompareInfo vi = ViCulture.CompareInfo;
            if (vi.Compare(trimmed, "Tất cả", CompareOptions.IgnoreCase) == 0)
                return "globe";
            if (vi.Compare(trimmed, "Chưa thiết lập", CompareOptions.IgnoreCase) == 0)
                return "flash_on";
            if (vi.Compare(trimmed, "Thùng rác", CompareOptions.IgnoreCase) == 0)
                return "empty_trash";
            return null;
        }

        private static readonly ConditionalWeakTable<TreeNode, Image> NodeImages = new ConditionalWeakTable<TreeNode, Image>();

        /// <summary>Gán ảnh riêng cho một nút (ảnh nhóm SIMAGEID); null = bỏ. Ảnh do bên gọi giữ và Dispose.</summary>
        internal static void SetNodeImage(TreeNode node, Image image)
        {
            if (node == null)
                return;
            NodeImages.Remove(node);
            if (image != null)
                NodeImages.Add(node, image);
        }

        internal static Image GetNodeImage(TreeNode node)
        {
            Image img;
            if (node != null && NodeImages.TryGetValue(node, out img))
                return img;
            return ResolveNodeIcon(node == null ? null : node.Text);
        }

        internal static Image ResolveNodeIcon(string nodeText)
        {
            string iconName = ResolveNodeIconName(nodeText);
            return iconName == null ? null : IconCatalog.Named(iconName);
        }

        private static void InvalidateNodeRow(TreeView tree, TreeNode node)
        {
            if (tree == null || node == null || tree.IsDisposed || !tree.IsHandleCreated)
                return;
            Rectangle nb = node.Bounds;
            if (!nb.IsEmpty)
                tree.Invalidate(new Rectangle(0, nb.Top, tree.ClientSize.Width, Math.Max(nb.Height, tree.ItemHeight)));
        }

        private static void PaintV8Node(TreeView tree, TreeV8State state, DrawTreeNodeEventArgs e)
        {
            if (e.Node == null || e.Bounds.IsEmpty)
                return;

            ThemeTokens t = (state.GetTheme != null ? state.GetTheme() : null) ?? ThemeManager.Current;
            Graphics g = e.Graphics;
            Rectangle row = e.Bounds;
            float s = tree.DeviceDpi / 96f;

            using (var back = new SolidBrush(tree.BackColor))
                g.FillRectangle(back, row);

            int indent = Math.Max(16, tree.Indent);
            int textStartX = NodeTextStartX(tree, e.Node, indent);
            int glyphCx = textStartX - indent / 2;
            int cy = row.Top + row.Height / 2;

            if (tree.ShowLines)
            {
                using (var linePen = new Pen(t.Border, 1f))
                {
                    for (TreeNode anc = e.Node.Parent; anc != null; anc = anc.Parent)
                    {
                        if (anc.NextNode != null)
                        {
                            int ax = NodeTextStartX(tree, anc, indent) - indent / 2;
                            if (ax >= 0)
                                g.DrawLine(linePen, ax, row.Top, ax, row.Bottom);
                        }
                    }

                    if (glyphCx >= 0 && (e.Node.Parent != null || tree.ShowRootLines))
                    {
                        int topY = (e.Node.Parent == null && e.Node.PrevNode == null) ? cy : row.Top;
                        int botY = e.Node.NextNode != null ? row.Bottom : cy;
                        if (botY > topY)
                            g.DrawLine(linePen, glyphCx, topY, glyphCx, botY);
                        if (textStartX - 2 > glyphCx)
                            g.DrawLine(linePen, glyphCx, cy, textStartX - 2, cy);
                    }
                }
            }

            if (tree.ShowPlusMinus && e.Node.Nodes.Count > 0 && glyphCx >= 0 && (e.Node.Parent != null || tree.ShowRootLines))
            {
                int box = Math.Max(9, (int)Math.Round(9 * s));
                if (box % 2 == 0)
                    box++;
                int half = box / 2;
                var boxRect = new Rectangle(glyphCx - half, cy - half, box - 1, box - 1);
                using (var bg = new SolidBrush(tree.BackColor))
                    g.FillRectangle(bg, boxRect);
                using (var pen = new Pen(t.TextMuted, 1f))
                {
                    g.DrawRectangle(pen, boxRect);
                    g.DrawLine(pen, glyphCx - half + 2, cy, glyphCx + half - 2, cy);
                    if (!e.Node.IsExpanded)
                        g.DrawLine(pen, glyphCx, cy - half + 2, glyphCx, cy + half - 2);
                }
            }

            bool selected = (e.State & TreeNodeStates.Selected) != 0 || ReferenceEquals(e.Node, tree.SelectedNode);
            bool hot = !selected && ReferenceEquals(e.Node, state.HotNode);

            int pillLeft = Math.Max(2, textStartX);
            int rightMargin = (int)Math.Round(6 * s);
            int pillW = Math.Max(20, row.Right - pillLeft - rightMargin);
            int vPad = Math.Max(1, (int)Math.Round(1.5f * s));
            int pillH = Math.Max(16, row.Height - vPad * 2);
            var pillRect = new RectangleF(pillLeft, row.Top + vPad, pillW, pillH);

            if (selected || hot)
            {
                Color pillFill = selected ? t.Primary : Draw.Mix(t.Surface, t.Primary, 0.15f);
                SmoothingMode oldMode = g.SmoothingMode;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                using (GraphicsPath path = Draw.Rounded(pillRect, pillH / 2f))
                using (var br = new SolidBrush(pillFill))
                    g.FillPath(br, path);
                g.SmoothingMode = oldMode;
            }

            int hPad = (int)Math.Round(8 * s);
            int curX = pillLeft + hPad;
            Image icon = GetNodeImage(e.Node);
            if (icon != null)
            {
                int iconPx = (int)Math.Round(16 * s);
                int iconY = row.Top + (row.Height - iconPx) / 2;
                InterpolationMode oldInterp = g.InterpolationMode;
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.DrawImage(icon, curX, iconY, iconPx, iconPx);
                g.InterpolationMode = oldInterp;
                curX += iconPx + (int)Math.Round(5 * s);
            }

            Font drawFont = selected ? state.GetBoldFont(tree.Font) : tree.Font;
            Color textColor = selected ? t.OnPrimary : t.Text;
            int textW = Math.Max(8, (int)pillRect.Right - hPad - curX);
            var textRect = new Rectangle(curX, row.Top, textW, row.Height);
            TextRenderer.DrawText(g, e.Node.Text ?? "", drawFont, textRect, textColor,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine
                | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
        }

        private static int NodeTextStartX(TreeView tree, TreeNode node, int indent)
        {
            if (node != null && node.Bounds.Left > 0)
                return node.Bounds.Left;
            int level = node != null ? node.Level : 0;
            return (level + (tree.ShowRootLines ? 1 : 0)) * indent;
        }

        /// <summary>
        /// Xếp cột trái: khung ô lọc, tiêu đề (tên của cây, nên nằm ngay trên cây), cây. Thiếu chiều cao thì khung ô lọc tự cuộn
        /// để cây còn thấy ít nhất năm nút.
        /// </summary>
        public static void Arrange(Control column, Control title, Control filters, FilterTree tree)
        {
            var box = new Panel { Dock = DockStyle.Top, AutoScroll = true, Height = filters.Height };
            filters.Dock = DockStyle.Top;
            box.Controls.Add(filters);
            // Dock Top xếp từ control thêm sau cùng: box lên đầu, rồi tiêu đề, cây lấp phần còn lại.
            column.Controls.Add(tree);
            column.Controls.Add(title);
            column.Controls.Add(box);
            EventHandler fit = delegate
            {
                int treeMin = tree._toolbar.Height + MinimumVisibleNodes * tree._tree.ItemHeight;
                int free = column.ClientSize.Height - title.Height - treeMin;
                int floor = Math.Min(filters.Height, tree._tree.ItemHeight * 3);
                box.Height = Math.Max(floor, Math.Min(filters.Height, free));
            };
            column.SizeChanged += fit;
            filters.SizeChanged += fit; // ô lọc theo cấu hình: thêm, bớt ô thì chiều cao đổi
        }

        private void LayoutToolbar()
        {
            float s = DeviceDpi / 96f;
            int btnSize = (int)Math.Round(26 * s);
            int gap = (int)Math.Round(6 * s);
            int padY = (int)Math.Round(4 * s);
            int x = (int)Math.Round(8 * s);
            foreach (FlatButton b in new[] { _add, _edit, _delete, _refresh })
            {
                if (!b.Visible)
                    continue;
                b.SetBounds(x, padY, btnSize, btnSize);
                x += btnSize + gap;
            }
        }

        private bool CanDeleteSelected()
        {
            string id = GroupId;
            if (!_canDelete || string.IsNullOrEmpty(id))
                return false;
            return CanDeleteItem == null || CanDeleteItem(id);
        }

        private static FlatButton Glyph(string glyph, string name, string roleTag)
        {
            return new FlatButton
            {
                Text = glyph,
                Tag = roleTag,
                Font = new Font(Draw.IconFont, 10f),
                BorderWidth = 1.2f,
                AccessibleName = name
            };
        }

        private void UpdateButtons()
        {
            _add.Enabled = _canAdd;
            _edit.Enabled = _canEdit && !string.IsNullOrEmpty(GroupId);
            _delete.Enabled = CanDeleteSelected();
        }

        private void Raise(EventHandler handler)
        {
            if (handler != null)
                handler(this, EventArgs.Empty);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
                _tips.Dispose();
            base.Dispose(disposing);
        }
    }
}
