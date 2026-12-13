using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.UI.Controls;
using Kazuko_FnB.Theme;

namespace Kazuko_FnB.UI.Dialogs
{
    /// <summary>Hộp "Tùy chỉnh thanh công cụ": cây chức năng bên trái, các nút đang có bên phải.</summary>
    internal sealed class ToolbarCustomizeDialog : ThemedDialog
    {
        private const int MaxButtons = 12;
        private const string SeparatorText = "──────  vạch ngăn  ──────";

        private sealed class Row
        {
            public MenuNode Node;
            public override string ToString()
            {
                return Node.IsSeparator ? SeparatorText : Node.FullTitle ?? Node.Title;
            }
        }

        private readonly TreeView _tree = new TreeView();
        private readonly ListBox _list = new ThemedListBox();
        private readonly Label _count = new Label { AutoSize = false };
        private readonly FlatButton _btnAdd = new FlatButton { Text = "Thêm ▶" };
        private readonly FlatButton _btnRemove = new FlatButton { Text = "◀ Bỏ" };
        private readonly FlatButton _btnUp = new FlatButton { Text = "Lên" };
        private readonly FlatButton _btnDown = new FlatButton { Text = "Xuống" };
        private readonly FlatButton _btnSeparator = new FlatButton { Text = "Thêm vạch ngăn" };
        private readonly List<MenuNode> _defaults;
        private readonly Font _listFont = AppFonts.Body(10.5f);

        /// <summary>Danh sách nút khi bấm Lưu.</summary>
        public List<MenuNode> Result { get; private set; }

        public ToolbarCustomizeDialog(IEnumerable<MenuNode> menuRoots, List<MenuNode> current, List<MenuNode> defaults)
            : base("TÙY CHỈNH THANH CÔNG CỤ", "Ghi chú, Thoát và Tùy chỉnh luôn nằm cuối thanh", 760, 560)
        {
            _defaults = defaults;
            FitBody(760, 430);

            FlatButton exit = AddButton("Đóng", null, delegate { Close(); });
            AddButton("Lưu", "primary", delegate { Save(); });
            AddButton("Khôi phục mặc định", null, delegate { Fill(_defaults); });
            CancelButton = exit;

            BuildLayout();
            foreach (MenuNode root in menuRoots)
                AddTreeNode(_tree.Nodes, root);
            Fill(current);

            _tree.AfterSelect += delegate { UpdateButtons(); };
            _tree.NodeMouseDoubleClick += delegate { Add(); };
            _list.SelectedIndexChanged += delegate { UpdateButtons(); };
            _btnAdd.Click += delegate { Add(); };
            _btnRemove.Click += delegate { Remove(); };
            _btnUp.Click += delegate { Move(-1); };
            _btnDown.Click += delegate { Move(1); };
            _btnSeparator.Click += delegate { Insert(ToolbarLayout.Separator()); };
        }

        private void BuildLayout()
        {
            float s = Dpi;
            Place(new Label { Text = "Chức năng", AutoSize = false }, 12, 8, 300, 22);
            Place(new Label { Text = "Nút trên thanh", AutoSize = false }, 448, 8, 300, 22);

            _tree.Font = _listFont;
            _tree.HideSelection = false;
            _tree.ItemHeight = (int)(28 * s);
            Place(_tree, 12, 32, 300, 366);

            _list.Font = _listFont;
            _list.IntegralHeight = false;
            Place(_list, 448, 32, 300, 366);
            _list.ItemHeight = (int)(28 * s);
            Place(_count, 448, 402, 300, 22);

            int y = 92;
            foreach (FlatButton b in new[] { _btnAdd, _btnRemove, _btnUp, _btnDown, _btnSeparator })
            {
                Place(b, 320, y, 120, 38);
                y += 48;
            }
        }

        private void Place(Control c, int x, int y, int w, int h)
        {
            float s = Dpi;
            c.SetBounds((int)(x * s), (int)(y * s), (int)(w * s), (int)(h * s));
            Body.Controls.Add(c);
        }

        private static void AddTreeNode(TreeNodeCollection into, MenuNode node)
        {
            if (node.IsSeparator || node.Id == "sys.exit") // Thoát đã cố định trên thanh
                return;
            var t = new TreeNode(node.Title);
            if (node.IsLeaf)
                t.Tag = node;
            else
                foreach (MenuNode c in node.Children)
                    AddTreeNode(t.Nodes, c);
            into.Add(t);
        }

        private void Fill(List<MenuNode> items)
        {
            _list.Items.Clear();
            foreach (MenuNode n in items)
                _list.Items.Add(new Row { Node = n });
            UpdateButtons();
        }

        private int ButtonCount
        {
            get
            {
                int count = 0;
                foreach (Row r in _list.Items)
                    if (!r.Node.IsSeparator)
                        count++;
                return count;
            }
        }

        private bool Contains(string id)
        {
            foreach (Row r in _list.Items)
                if (!r.Node.IsSeparator && r.Node.Id == id)
                    return true;
            return false;
        }

        private MenuNode TreeSelection
        {
            get { return _tree.SelectedNode == null ? null : _tree.SelectedNode.Tag as MenuNode; }
        }

        private void Add()
        {
            MenuNode n = TreeSelection;
            if (n == null || Contains(n.Id) || ButtonCount >= MaxButtons)
                return;
            Insert(n);
        }

        /// <summary>Chèn ngay sau dòng đang chọn (không chọn thì thêm cuối).</summary>
        private void Insert(MenuNode n)
        {
            int at = _list.SelectedIndex < 0 ? _list.Items.Count : _list.SelectedIndex + 1;
            _list.Items.Insert(at, new Row { Node = n });
            _list.SelectedIndex = at;
            UpdateButtons();
        }

        private void Remove()
        {
            int i = _list.SelectedIndex;
            if (i < 0)
                return;
            _list.Items.RemoveAt(i);
            _list.SelectedIndex = Math.Min(i, _list.Items.Count - 1);
            UpdateButtons();
        }

        private new void Move(int dir)
        {
            int i = _list.SelectedIndex;
            int to = i + dir;
            if (i < 0 || to < 0 || to >= _list.Items.Count)
                return;
            object row = _list.Items[i];
            _list.Items.RemoveAt(i);
            _list.Items.Insert(to, row);
            _list.SelectedIndex = to;
            UpdateButtons();
        }

        private void UpdateButtons()
        {
            int i = _list.SelectedIndex;
            int count = ButtonCount;
            MenuNode n = TreeSelection;
            _btnAdd.Enabled = n != null && !Contains(n.Id) && count < MaxButtons;
            _btnRemove.Enabled = i >= 0;
            _btnUp.Enabled = i > 0;
            _btnDown.Enabled = i >= 0 && i < _list.Items.Count - 1;
            _count.Text = count >= MaxButtons
                ? "Đã đủ " + MaxButtons + " nút, bỏ bớt để thêm."
                : count + "/" + MaxButtons + " nút";
        }

        private void Save()
        {
            Result = new List<MenuNode>();
            foreach (Row r in _list.Items)
                Result.Add(r.Node);
            ToolbarLayout.Trim(Result);
            DialogResult = DialogResult.OK;
            Close();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
                _listFont.Dispose();
            base.Dispose(disposing);
        }
    }
}
