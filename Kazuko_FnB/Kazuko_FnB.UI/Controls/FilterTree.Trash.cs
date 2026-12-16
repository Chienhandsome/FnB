using System;
using System.Windows.Forms;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.UI.Controls
{
    /// <summary>
    /// Nút "Thùng rác" ở cuối cây <see cref="FilterTree"/> (cùng cấp "Chưa thiết lập"),
    /// chỉ bật khi màn hình gán <see cref="ShowTrashNode"/> = true (docs/specs/thung-rac-phieu-thu-chi.md §1).
    /// Các màn khác dùng <see cref="FilterTree"/> giữ mặc định false, không đổi hành vi.
    /// </summary>
    internal sealed partial class FilterTree
    {
        /// <summary>Tag nội bộ cho nút "Thùng rác" (không trùng bất kỳ GUID nào).</summary>
        internal const string TrashTag = "\u0001trash";

        private bool _showTrashNode;

        /// <summary>Bật/tắt nút "Thùng rác" ở cuối cây. Mặc định false.</summary>
        public bool ShowTrashNode
        {
            get { return _showTrashNode; }
            set
            {
                if (_showTrashNode == value)
                    return;
                _showTrashNode = value;
                SyncTrashNode();
            }
        }

        /// <summary>Đang đứng ở nút "Thùng rác".</summary>
        public bool IsTrashSelected
        {
            get { return IsTrashNode(_tree.SelectedNode); }
        }

        internal static bool IsTrashNode(TreeNode node)
        {
            return node != null && string.Equals(node.Tag as string, TrashTag, StringComparison.Ordinal);
        }

        internal TreeNode TrashNodeForTest
        {
            get
            {
                if (_tree.Nodes.Count == 0)
                    return null;
                foreach (TreeNode n in _tree.Nodes[0].Nodes)
                {
                    if (IsTrashNode(n))
                        return n;
                }
                return null;
            }
        }

        private void AppendTrashNode(TreeNode root, bool keepTrash, ref TreeNode selected)
        {
            if (!_showTrashNode || root == null)
                return;
            var trash = new TreeNode(RecycleText.TrashNodeTitle)
            {
                Tag = TrashTag,
                ToolTipText = RecycleText.TrashNodeTitle
            };
            root.Nodes.Add(trash);
            if (keepTrash)
                selected = trash;
        }

        private void SyncTrashNode()
        {
            if (_tree.Nodes.Count == 0)
                return;
            TreeNode root = _tree.Nodes[0];
            TreeNode existing = TrashNodeForTest;
            if (_showTrashNode && existing == null)
            {
                root.Nodes.Add(new TreeNode(RecycleText.TrashNodeTitle)
                {
                    Tag = TrashTag,
                    ToolTipText = RecycleText.TrashNodeTitle
                });
            }
            else if (!_showTrashNode && existing != null)
            {
                if (ReferenceEquals(_tree.SelectedNode, existing))
                    _tree.SelectedNode = root;
                existing.Remove();
            }
        }
    }
}
