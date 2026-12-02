using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.UI.Dialogs
{
    /// <summary>
    /// Hộp thoại "Đặt ghi chú" cho dòng món (docs/specs/ghi-chu-dong-mon.md): ô nhập tối đa 255 ký tự
    /// và cây ghi chú pha chế sẵn (DGHICHUPHACHE). Bấm nút: điền vào ô; bấm đúp: điền rồi OK.
    /// Trả về null nếu Hủy; chuỗi rỗng nghĩa là xóa ghi chú.
    /// </summary>
    internal sealed class LineNoteDialog : ThemedDialog
    {
        internal const int MaxNoteLength = 255;
        private readonly TextBox _text = new TextBox { Dock = DockStyle.Top, MaxLength = MaxNoteLength };
        private readonly TreeView _tree = new TreeView { Dock = DockStyle.Fill, HideSelection = false, ShowLines = true };

        internal LineNoteDialog(string itemName, string initial, IList<LineNoteNode> nodes)
            : base("GHI CHÚ DÒNG", itemName, 460, 420)
        {
            CancelButton = AddButton("Hủy", null, delegate { DialogResult = DialogResult.Cancel; Close(); });
            AcceptButton = AddButton("Đồng ý", "primary", delegate { DialogResult = DialogResult.OK; Close(); });

            float s = Dpi;
            _text.Text = initial ?? "";
            _text.Margin = new Padding(0);
            Body.Padding = new Padding((int)(16 * s), (int)(14 * s), (int)(16 * s), (int)(8 * s));
            FillTree(nodes);
            if (_tree.Nodes.Count > 0)
            {
                _tree.Margin = new Padding(0);
                var gap = new Panel { Dock = DockStyle.Top, Height = (int)(10 * s) };
                // Thứ tự thêm: Fill trước, rồi Top (khoảng cách), rồi Top (ô nhập) để ô nhập nằm trên cùng.
                Body.Controls.Add(_tree);
                Body.Controls.Add(gap);
                _tree.AfterSelect += delegate(object o, TreeViewEventArgs e) { if (e.Action != TreeViewAction.Unknown) _text.Text = e.Node.Text; };
                _tree.NodeMouseDoubleClick += delegate(object o, TreeNodeMouseClickEventArgs e)
                {
                    _text.Text = e.Node.Text;
                    DialogResult = DialogResult.OK;
                    Close();
                };
            }
            Body.Controls.Add(_text);
            Shown += delegate { _text.SelectAll(); _text.Focus(); };
        }

        internal TextBox NoteBox { get { return _text; } }
        internal TreeView NoteTree { get { return _tree; } }
        internal string Result { get { return _text.Text.Trim(); } }

        private void FillTree(IList<LineNoteNode> nodes)
        {
            if (nodes == null)
                return;
            var byId = new Dictionary<string, TreeNode>(StringComparer.Ordinal);
            foreach (LineNoteNode n in nodes)
                byId[n.Id] = new TreeNode(n.Name) { Tag = n };
            foreach (LineNoteNode n in nodes)
            {
                TreeNode tn = byId[n.Id];
                TreeNode parent;
                if (!string.IsNullOrEmpty(n.ParentId) && n.ParentId != n.Id && byId.TryGetValue(n.ParentId, out parent))
                    parent.Nodes.Add(tn);
                else
                    _tree.Nodes.Add(tn);
            }
            _tree.ExpandAll();
        }

        /// <summary>Dữ liệu mẫu để chụp màn hình (--render-screen preview.linenote).</summary>
        internal static LineNoteDialog CreateForPreview()
        {
            var nodes = new List<LineNoteNode>
            {
                new LineNoteNode { Id = "1", ParentId = "", Name = "Đường" },
                new LineNoteNode { Id = "2", ParentId = "1", Name = "Ít đường" },
                new LineNoteNode { Id = "3", ParentId = "1", Name = "Không đường" },
                new LineNoteNode { Id = "4", ParentId = "", Name = "Đá" },
                new LineNoteNode { Id = "5", ParentId = "4", Name = "Ít đá" },
                new LineNoteNode { Id = "6", ParentId = "4", Name = "Đá riêng" },
                new LineNoteNode { Id = "7", ParentId = "", Name = "Mang đi" }
            };
            return new LineNoteDialog("Trà đào cam sả", "Ít đường", nodes);
        }

        /// <summary>Mở hộp thoại; đọc cây từ DB (lỗi đọc thì chỉ còn ô nhập). Trả null nếu Hủy.</summary>
        public static string Ask(IWin32Window owner, string databasePath, string itemName, string initial)
        {
            List<LineNoteNode> nodes = null;
            try { nodes = new LineNoteRepository(databasePath).LoadAll(); }
            catch (Exception) { nodes = null; }
            using (var dlg = new LineNoteDialog(itemName, initial, nodes))
                return dlg.ShowDialog(owner) == DialogResult.OK ? dlg.Result : null;
        }
    }
}
