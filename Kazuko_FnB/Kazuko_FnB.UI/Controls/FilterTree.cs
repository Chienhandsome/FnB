using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Theme;

namespace Kazuko_FnB.UI.Controls
{
    /// <summary>
    /// Cây phân nhóm dưới ô lọc của màn phiếu (như app gốc): thanh thêm, sửa, làm mới; gốc "Tất cả", nút
    /// "Chưa thiết lập" rồi các dòng đang dùng của bảng phân nhóm.
    /// </summary>
    internal sealed class FilterTree : Panel
    {
        private const int MinimumVisibleNodes = 5;

        private readonly TreeView _tree = new TreeView { Dock = DockStyle.Fill, BorderStyle = BorderStyle.None };
        private readonly Panel _toolbar = new Panel { Dock = DockStyle.Top };
        private readonly FlatButton _add = Glyph("", "Thêm mới");
        private readonly FlatButton _edit = Glyph("", "Chỉnh sửa");
        private readonly FlatButton _refresh = Glyph("", "Làm mới");
        private readonly ToolTip _tips = new ToolTip();
        private bool _canAdd;
        private bool _canEdit;
        private bool _filling;
        private ThemeTokens _theme = ThemeManager.Current;

        public event EventHandler GroupChanged;
        public event EventHandler AddRequested;
        public event EventHandler EditRequested;
        public event EventHandler RefreshRequested;

        public FilterTree()
        {
            Dock = DockStyle.Fill;
            float s = DeviceDpi / 96f;
            _toolbar.Height = (int)(36 * s);
            int x = (int)(8 * s);
            foreach (FlatButton b in new[] { _add, _edit, _refresh })
            {
                b.SetBounds(x, (int)(4 * s), (int)(30 * s), (int)(28 * s));
                _tips.SetToolTip(b, b.AccessibleName);
                _toolbar.Controls.Add(b);
                x += (int)(36 * s);
            }
            _add.Click += delegate { Raise(AddRequested); };
            _edit.Click += delegate { if (!string.IsNullOrEmpty(GroupId)) Raise(EditRequested); };
            _refresh.Click += delegate { Raise(RefreshRequested); };

            _tree.Font = new Font(ThemeManager.BodyFontName, ThemeManager.BodyFontSize);
            _tree.ItemHeight = (int)(26 * s);
            _tree.HideSelection = false;
            _tree.ShowNodeToolTips = true;
            _tree.DrawMode = TreeViewDrawMode.OwnerDrawText;
            _tree.DrawNode += DrawNode;
            _tree.AfterSelect += delegate
            {
                UpdateButtons();
                if (!_filling)
                    Raise(GroupChanged);
            };
            _tree.NodeMouseDoubleClick += delegate(object sender, TreeNodeMouseClickEventArgs e)
            {
                if (_canEdit && !string.IsNullOrEmpty(e.Node.Tag as string))
                    Raise(EditRequested);
            };

            Controls.Add(_tree);
            Controls.Add(_toolbar);
        }

        /// <summary>Dòng đang chọn: null = Tất cả, rỗng = Chưa thiết lập, còn lại là ID.</summary>
        public string GroupId
        {
            get { return _tree.SelectedNode == null ? null : _tree.SelectedNode.Tag as string; }
        }

        internal TreeView TreeForTest { get { return _tree; } }

        public void SetPermissions(bool canAdd, bool canEdit)
        {
            _canAdd = canAdd;
            _canEdit = canEdit;
            _add.Visible = canAdd;
            _edit.Visible = canEdit;
            UpdateButtons();
        }

        /// <summary>Nạp lại các nút, giữ dòng đang chọn nếu còn.</summary>
        public void SetItems(IEnumerable<LookupItem> items)
        {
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
            BackColor = _toolbar.BackColor = t.Background;
            _tree.BackColor = t.Surface;
            _tree.ForeColor = t.Text;
            foreach (FlatButton b in new[] { _add, _edit, _refresh })
            {
                ThemeApplier.ApplyButton(b, t, null);
                b.SurfaceColor = t.Background;
                b.Invalidate();
            }
            _tree.Invalidate();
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
            column.SizeChanged += delegate
            {
                int treeMin = tree._toolbar.Height + MinimumVisibleNodes * tree._tree.ItemHeight;
                int free = column.ClientSize.Height - title.Height - treeMin;
                int floor = Math.Min(filters.Height, tree._tree.ItemHeight * 3);
                box.Height = Math.Max(floor, Math.Min(filters.Height, free));
            };
        }

        private static FlatButton Glyph(string glyph, string name)
        {
            return new FlatButton
            {
                Text = glyph,
                Font = new Font("Segoe MDL2 Assets", 10f),
                BorderWidth = 1.2f,
                AccessibleName = name
            };
        }

        private void UpdateButtons()
        {
            _add.Enabled = _canAdd;
            _edit.Enabled = _canEdit && !string.IsNullOrEmpty(GroupId);
        }

        private void Raise(EventHandler handler)
        {
            if (handler != null)
                handler(this, EventArgs.Empty);
        }

        private void DrawNode(object sender, DrawTreeNodeEventArgs e)
        {
            if (e.Node == null || e.Bounds.IsEmpty)
                return;
            bool selected = (e.State & TreeNodeStates.Selected) != 0;
            using (var b = new SolidBrush(selected ? _theme.Primary : _tree.BackColor))
                e.Graphics.FillRectangle(b, e.Bounds);
            TextRenderer.DrawText(e.Graphics, e.Node.Text, _tree.Font, e.Bounds, selected ? _theme.OnPrimary : _theme.Text,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine
                | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
        }
    }
}
