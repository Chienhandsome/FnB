using System;
using System.Collections.Generic;
using System.Drawing;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;

namespace Kazuko_FnB.UI.Touch
{
    internal sealed partial class TouchLineNoteCatalogForm
    {
        public static TouchLineNoteCatalogForm CreateForPreview(UserSession session)
        {
            string dbPath = session != null ? session.DatabasePath : null;
            List<LineNoteNode> nodes = null;
            if (!string.IsNullOrEmpty(dbPath))
            {
                try { nodes = new LineNoteService(dbPath).LoadAll(); }
                catch (Exception) { nodes = null; }
            }
            if (nodes == null || nodes.Count == 0)
                nodes = TouchLineNoteDialog.CreatePreviewSampleNodes();

            var form = new TouchLineNoteCatalogForm(dbPath, session, nodes);
            form.SuppressPopup = true;
            form.WindowState = System.Windows.Forms.FormWindowState.Normal;
            form.Size = new Size(1366, 768);
            return form;
        }

        public void Preview(string option)
        {
            Size sz;
            if (TouchModeRunner.ParsePreviewSize(option, out sz))
            {
                WindowState = System.Windows.Forms.FormWindowState.Normal;
                Size = sz;
                PerformLayout();
            }
        }

        public void ReloadFromDatabase(string focusId)
        {
            _allNodes.Clear();
            if (_service != null)
            {
                try
                {
                    List<LineNoteNode> loaded = _service.LoadAll();
                    if (loaded != null)
                        _allNodes.AddRange(loaded);
                }
                catch (Exception ex)
                {
                    ShowWarning("Không nạp được danh mục ghi chú: " + UserError.Text(ex));
                }
            }
            RebuildVisibleRows();
            if (!string.IsNullOrEmpty(focusId))
                EnsureNodeVisible(focusId);
            ClampPage();
            RenderPage();
            PerformLayout();
        }

        private void RebuildVisibleRows()
        {
            _visibleRows.Clear();
            var byId = new Dictionary<string, LineNoteNode>(StringComparer.Ordinal);
            var children = new Dictionary<string, List<LineNoteNode>>(StringComparer.Ordinal);
            var roots = new List<LineNoteNode>();

            for (int i = 0; i < _allNodes.Count; i++)
            {
                LineNoteNode n = _allNodes[i];
                if (n == null || string.IsNullOrEmpty(n.Id))
                    continue;
                if (!byId.ContainsKey(n.Id))
                    byId[n.Id] = n;
            }

            for (int i = 0; i < _allNodes.Count; i++)
            {
                LineNoteNode n = _allNodes[i];
                if (n == null || string.IsNullOrEmpty(n.Id))
                    continue;
                if (!string.IsNullOrEmpty(n.ParentId)
                    && !string.Equals(n.ParentId, n.Id, StringComparison.Ordinal)
                    && byId.ContainsKey(n.ParentId))
                {
                    List<LineNoteNode> kids;
                    if (!children.TryGetValue(n.ParentId, out kids))
                    {
                        kids = new List<LineNoteNode>();
                        children[n.ParentId] = kids;
                    }
                    kids.Add(n);
                }
                else
                {
                    roots.Add(n);
                }
            }

            var visited = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < roots.Count; i++)
                AppendBranch(roots[i], 0, children, visited);
        }

        private void AppendBranch(
            LineNoteNode node,
            int depth,
            Dictionary<string, List<LineNoteNode>> children,
            HashSet<string> visited)
        {
            if (node == null || !visited.Add(node.Id))
                return;
            List<LineNoteNode> kids;
            bool hasChildren = children.TryGetValue(node.Id, out kids) && kids.Count > 0;
            bool collapsed = hasChildren && _collapsedIds.Contains(node.Id);
            _visibleRows.Add(new VisibleRow
            {
                Node = node,
                Depth = depth,
                HasChildren = hasChildren,
                IsCollapsed = collapsed
            });
            if (hasChildren && !collapsed)
            {
                for (int i = 0; i < kids.Count; i++)
                    AppendBranch(kids[i], depth + 1, children, visited);
            }
        }

        private void ClampPage()
        {
            int maxPage = PageCount - 1;
            if (_pageIndex > maxPage)
                _pageIndex = maxPage;
            if (_pageIndex < 0)
                _pageIndex = 0;
        }

        private void GoToPage(int page)
        {
            int next = Math.Max(0, Math.Min(PageCount - 1, page));
            if (next != _pageIndex)
            {
                _pageIndex = next;
                RenderPage();
            }
        }

        private void EnsureNodeVisible(string noteId)
        {
            for (int i = 0; i < _visibleRows.Count; i++)
            {
                if (string.Equals(_visibleRows[i].Node.Id, noteId, StringComparison.Ordinal))
                {
                    _pageIndex = i / RowsPerPage;
                    return;
                }
            }
        }

        private void RenderPage()
        {
            ClampPage();
            float s = DeviceDpi / 96f;
            bool empty = _visibleRows.Count == 0;
            _lblEmpty.Visible = empty;

            int start = _pageIndex * RowsPerPage;
            for (int i = 0; i < RowsPerPage; i++)
            {
                RowSlot slot = _slots[i];
                int idx = start + i;
                if (idx >= _visibleRows.Count)
                {
                    slot.Current = null;
                    slot.Container.Visible = false;
                    continue;
                }

                VisibleRow row = _visibleRows[idx];
                slot.Current = row;
                slot.LblName.Text = row.Node.Name ?? "";
                slot.LblName.Font = row.Depth == 0 ? _rootFont : _childFont;
                slot.BtnToggle.Visible = row.HasChildren;
                slot.BtnToggle.Text = row.IsCollapsed ? "▶" : "▼";
                slot.Container.Visible = true;
                LayoutRowContent(slot, s);
            }

            _btnPrevPage.Enabled = _pageIndex > 0;
            _btnNextPage.Enabled = _pageIndex < PageCount - 1;
            _lblPage.Text = (_pageIndex + 1) + "/" + PageCount;
        }

        private void ToggleExpand(string noteId)
        {
            if (string.IsNullOrEmpty(noteId))
                return;
            if (_collapsedIds.Contains(noteId))
                _collapsedIds.Remove(noteId);
            else
                _collapsedIds.Add(noteId);
            RebuildVisibleRows();
            ClampPage();
            RenderPage();
            PerformLayout();
        }

        private void DoAddNode(LineNoteNode parent)
        {
            if (_service == null || !LineNoteService.CanManage(_actor))
                return;
            bool asChild = parent != null;
            string title = asChild ? "THÊM GHI CHÚ CON" : "THÊM GHI CHÚ";
            string prompt = asChild
                ? "Nhập tên ghi chú con cho '" + parent.Name + "':"
                : "Nhập tên ghi chú mới:";
            string entered = TouchTextPromptDialog.Ask(this, title, prompt, "", true, SuppressPopup);
            if (entered == null)
                return;

            try
            {
                LineNoteOpResult res = _service.Add(entered, asChild ? parent.Id : "", _actor);
                if (!res.Ok)
                {
                    ShowWarning(res.ErrorMessage);
                    return;
                }
                if (asChild)
                    _collapsedIds.Remove(parent.Id);
                ReloadFromDatabase(res.SavedId);
            }
            catch (Exception ex)
            {
                ShowWarning("Không thêm được ghi chú: " + UserError.Text(ex));
            }
        }

        private void DoRenameNode(LineNoteNode current)
        {
            if (_service == null || current == null || !LineNoteService.CanManage(_actor))
                return;
            string entered = TouchTextPromptDialog.Ask(
                this,
                "SỬA GHI CHÚ",
                "Nhập tên mới:",
                current.Name ?? "",
                true,
                SuppressPopup);
            if (entered == null)
                return;

            try
            {
                LineNoteOpResult res = _service.Rename(current.Id, entered, _actor);
                if (!res.Ok)
                {
                    ShowWarning(res.ErrorMessage);
                    return;
                }
                ReloadFromDatabase(current.Id);
            }
            catch (Exception ex)
            {
                ShowWarning("Không đổi tên được ghi chú: " + UserError.Text(ex));
            }
        }

        private void DoDeleteNode(LineNoteNode current)
        {
            if (_service == null || current == null || !LineNoteService.CanManage(_actor))
                return;
            try
            {
                int childCount = _service.CountActiveDescendants(current.Id);
                string confirmMsg = BuildDeleteConfirmMessage(current.Name, childCount);
                LastConfirmMessageForTest = confirmMsg;
                if (!TouchConfirmDialog.Ask(this, "XÓA GHI CHÚ", confirmMsg, SuppressPopup))
                    return;

                LineNoteOpResult res = _service.DeleteSubtree(current.Id, _actor);
                if (!res.Ok)
                {
                    ShowWarning(res.ErrorMessage);
                    return;
                }
                _collapsedIds.Remove(current.Id);
                ReloadFromDatabase(null);
            }
            catch (Exception ex)
            {
                ShowWarning("Không xóa được ghi chú: " + UserError.Text(ex));
            }
        }

        internal static string BuildDeleteConfirmMessage(string name, int childCount)
        {
            return childCount > 0
                ? "Bạn có chắc chắn muốn xóa ghi chú '" + name + "' cùng " + childCount + " ghi chú con bên dưới?"
                : "Bạn có chắc chắn muốn xóa ghi chú '" + name + "'?";
        }

        private void ShowWarning(string message)
        {
            LastWarningForTest = message;
            if (!SuppressPopup)
                Msg.Warning(this, message);
        }

        internal bool HasVisibleNodeForTest(string noteId)
        {
            for (int i = 0; i < _visibleRows.Count; i++)
            {
                if (string.Equals(_visibleRows[i].Node.Id, noteId, StringComparison.Ordinal))
                    return true;
            }
            return false;
        }

        private RowSlot LocateSlotForTest(string noteId)
        {
            for (int i = 0; i < _visibleRows.Count; i++)
            {
                if (string.Equals(_visibleRows[i].Node.Id, noteId, StringComparison.Ordinal))
                {
                    int targetPage = i / RowsPerPage;
                    if (targetPage != _pageIndex)
                    {
                        _pageIndex = targetPage;
                        RenderPage();
                    }
                    int slotIdx = i - _pageIndex * RowsPerPage;
                    return slotIdx >= 0 && slotIdx < _slots.Length ? _slots[slotIdx] : null;
                }
            }
            return null;
        }

        internal TouchButton FindRowToggleButtonForTest(string noteId)
        {
            RowSlot slot = LocateSlotForTest(noteId);
            return slot != null ? slot.BtnToggle : null;
        }

        internal TouchButton FindRowAddChildButtonForTest(string noteId)
        {
            RowSlot slot = LocateSlotForTest(noteId);
            return slot != null ? slot.BtnAddChild : null;
        }

        internal TouchButton FindRowRenameButtonForTest(string noteId)
        {
            RowSlot slot = LocateSlotForTest(noteId);
            return slot != null ? slot.BtnRename : null;
        }

        internal TouchButton FindRowDeleteButtonForTest(string noteId)
        {
            RowSlot slot = LocateSlotForTest(noteId);
            return slot != null ? slot.BtnDelete : null;
        }

        internal System.Windows.Forms.Label FindRowNameLabelForTest(string noteId)
        {
            RowSlot slot = LocateSlotForTest(noteId);
            return slot != null ? slot.LblName : null;
        }
    }
}
