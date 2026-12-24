using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Controls;

namespace Kazuko_FnB.UI.Dialogs
{
    /// <summary>
    /// Hộp thoại "Đặt ghi chú" cho dòng món (docs/specs/ghi-chu-dong-mon.md, ghi-chu-va-nut.md §1):
    /// ô nhập tối đa 255 ký tự và cây ghi chú pha chế sẵn (DGHICHUPHACHE). Bấm nút: điền vào ô;
    /// bấm đúp: điền rồi OK. Tài khoản có quyền quản trị được thêm/sửa/xóa cây qua menu chuột phải.
    /// Trả về null nếu Hủy; chuỗi rỗng nghĩa là xóa ghi chú.
    /// </summary>
    internal sealed class LineNoteDialog : ThemedDialog
    {
        internal const int MaxNoteLength = LineNoteService.MaxNameLength;
        internal const string AdminTreeHintText = "Hoặc lựa chọn từ danh mục (nháy phải để thêm/xóa các ghi chú sẵn)";

        private readonly bool _canManage;
        private readonly UserSession _actor;
        private readonly LineNoteService _service;

        private readonly TextBox _text = new TextBox { Dock = DockStyle.Top, MaxLength = MaxNoteLength };
        private readonly TreeView _tree = new TreeView { Dock = DockStyle.Fill, HideSelection = false, ShowLines = true };
        private readonly Label _lblTreeHint = new Label { Dock = DockStyle.Top, AutoSize = false };
        private readonly FlatButton _btnTrash;
        private Font _smallFont;
        private ThemedContextMenu _treeMenu;
        private ToolStripMenuItem _miAddChild;
        private ToolStripMenuItem _miRename;
        private ToolStripMenuItem _miDelete;

        internal LineNoteDialog(string itemName, string initial, IList<LineNoteNode> nodes)
            : this(null, false, null, itemName, initial, nodes)
        {
        }

        internal LineNoteDialog(string databasePath, bool canManage, UserSession actor,
            string itemName, string initial, IList<LineNoteNode> nodes)
            : base("GHI CHÚ DÒNG", itemName, 460, 440)
        {
            _canManage = canManage && !string.IsNullOrEmpty(databasePath) && LineNoteService.CanManage(actor);
            _actor = actor;
            _service = string.IsNullOrEmpty(databasePath) ? null : new LineNoteService(databasePath);

            CancelButton = AddButton("Hủy", null, delegate { DialogResult = DialogResult.Cancel; Close(); });
            AcceptButton = AddButton("Đồng ý", "primary", delegate { DialogResult = DialogResult.OK; Close(); });
            if (_canManage)
                _btnTrash = AddButton(RecycleText.TrashNodeTitle, null, delegate { OpenTrash(); });

            float s = Dpi;
            _text.Text = initial ?? "";
            _text.Margin = new Padding(0);
            Body.Padding = new Padding((int)(16 * s), (int)(14 * s), (int)(16 * s), (int)(8 * s));
            FillTree(nodes, null);

            if (_canManage || _tree.Nodes.Count > 0)
            {
                _tree.Margin = new Padding(0);
                // Thứ tự thêm: Fill trước, rồi các control Top từ dưới lên để ô nhập nằm trên cùng.
                Body.Controls.Add(_tree);
                if (_canManage)
                {
                    _lblTreeHint.Text = AdminTreeHintText;
                    _lblTreeHint.Height = (int)(22 * s);
                    _lblTreeHint.TextAlign = ContentAlignment.BottomLeft;
                    _lblTreeHint.Padding = new Padding(0, 0, 0, (int)(3 * s));
                    _smallFont = new Font(ThemeManager.BodyFontName, ThemeManager.SmallFontSize);
                    _lblTreeHint.Font = _smallFont;
                    _lblTreeHint.ForeColor = ThemeManager.Current.TextMuted;
                    Body.Controls.Add(_lblTreeHint);
                    BuildTreeMenu();
                }
                var gap = new Panel { Dock = DockStyle.Top, Height = (int)(8 * s) };
                Body.Controls.Add(gap);

                _tree.AfterSelect += delegate (object o, TreeViewEventArgs e)
                {
                    if (e.Action != TreeViewAction.Unknown && e.Node != null)
                        _text.Text = e.Node.Text;
                };
                _tree.NodeMouseDoubleClick += delegate (object o, TreeNodeMouseClickEventArgs e)
                {
                    if (e.Button != MouseButtons.Left || e.Node == null)
                        return;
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
        internal ThemedContextMenu TreeMenuForTest { get { return _treeMenu; } }
        internal Label TreeHintLabelForTest { get { return _canManage ? _lblTreeHint : null; } }
        internal FlatButton TrashButtonForTest { get { return _btnTrash; } }
        internal bool SuppressTrashConfirmForTest { get; set; }
        internal Func<string, string, string, string> PromptNameOverrideForTest { get; set; }
        internal Func<string, bool> ConfirmDeleteOverrideForTest { get; set; }
        internal string LastConfirmMessageForTest { get; private set; }
        internal string LastErrorMessageForTest { get; private set; }

        private bool CanDeletePermanently
        {
            get
            {
                UserSession cur = AppSession.Current ?? _actor;
                return cur != null && cur.IsAdmin;
            }
        }

        private void BuildTreeMenu()
        {
            _treeMenu = new ThemedContextMenu();
            _treeMenu.AddItem("Thêm mới", delegate { AddNode(false); });
            _miAddChild = _treeMenu.AddItem("Thêm con", delegate { AddNode(true); });
            _miRename = _treeMenu.AddItem("Đổi tên", delegate { RenameSelected(); });
            _miDelete = _treeMenu.AddItem("Xóa", delegate { DeleteSelected(); });
            _treeMenu.AddSeparator();
            _treeMenu.AddItem("Làm mới", delegate { ReloadTree(SelectedNodeId()); });

            _treeMenu.Opening += delegate { UpdateMenuState(); };
            _tree.ContextMenuStrip = _treeMenu;
            _tree.NodeMouseClick += delegate (object o, TreeNodeMouseClickEventArgs e)
            {
                if (e.Button == MouseButtons.Right)
                    _tree.SelectedNode = e.Node;
            };
            _tree.MouseDown += delegate (object o, MouseEventArgs e)
            {
                if (e.Button == MouseButtons.Right && _tree.HitTest(e.Location).Node == null)
                    _tree.SelectedNode = null;
            };
            UpdateMenuState();
        }

        private void UpdateMenuState()
        {
            bool hasNode = SelectedLineNote() != null;
            if (_miAddChild != null) _miAddChild.Enabled = hasNode;
            if (_miRename != null) _miRename.Enabled = hasNode;
            if (_miDelete != null) _miDelete.Enabled = hasNode;
        }

        private LineNoteNode SelectedLineNote()
        {
            return _tree.SelectedNode == null ? null : _tree.SelectedNode.Tag as LineNoteNode;
        }

        private string SelectedNodeId()
        {
            LineNoteNode n = SelectedLineNote();
            return n == null ? null : n.Id;
        }

        private string AskNodeName(string title, string prompt, string initial)
        {
            if (PromptNameOverrideForTest != null)
                return PromptNameOverrideForTest(title, prompt, initial);
            return PromptDialog.Ask(this, title, prompt, initial);
        }

        private bool ConfirmDelete(string message)
        {
            LastConfirmMessageForTest = message;
            if (ConfirmDeleteOverrideForTest != null)
                return ConfirmDeleteOverrideForTest(message);
            if (SuppressTrashConfirmForTest)
                return true;
            return Msg.Confirm(this, message);
        }

        private void ShowError(string message)
        {
            LastErrorMessageForTest = message;
            Msg.Warning(this, message);
        }

        private void AddNode(bool asChild)
        {
            if (!_canManage || _service == null)
                return;
            LineNoteNode parent = asChild ? SelectedLineNote() : null;
            if (asChild && parent == null)
                return;

            string title = asChild ? "Thêm ghi chú con" : "Thêm ghi chú";
            string prompt = asChild
                ? "Nhập tên ghi chú con cho '" + parent.Name + "':"
                : "Nhập tên ghi chú mới:";
            string entered = AskNodeName(title, prompt, "");
            if (entered == null)
                return;

            try
            {
                LineNoteOpResult res = _service.Add(entered, parent == null ? "" : parent.Id, _actor);
                if (!res.Ok)
                {
                    ShowError(res.ErrorMessage);
                    return;
                }
                ReloadTree(res.SavedId);
            }
            catch (Exception ex)
            {
                ShowError("Không thêm được ghi chú: " + UserError.Text(ex));
            }
        }

        private void RenameSelected()
        {
            if (!_canManage || _service == null)
                return;
            LineNoteNode current = SelectedLineNote();
            if (current == null)
                return;

            string entered = AskNodeName("Đổi tên ghi chú", "Nhập tên mới:", current.Name);
            if (entered == null)
                return;

            try
            {
                LineNoteOpResult res = _service.Rename(current.Id, entered, _actor);
                if (!res.Ok)
                {
                    ShowError(res.ErrorMessage);
                    return;
                }
                ReloadTree(current.Id);
            }
            catch (Exception ex)
            {
                ShowError("Không đổi tên được ghi chú: " + UserError.Text(ex));
            }
        }

        private void DeleteSelected()
        {
            if (!_canManage || _service == null)
                return;
            LineNoteNode current = SelectedLineNote();
            if (current == null)
                return;

            try
            {
                int count = _service.CountActiveDescendants(current.Id) + 1;
                if (!ConfirmDelete(RecycleText.MoveConfirm(count)))
                    return;

                LineNoteOpResult res = _service.MoveToRecycle(current.Id, _actor);
                if (!res.Ok)
                {
                    ShowError(res.ErrorMessage);
                    return;
                }
                ReloadTree(null);
            }
            catch (Exception ex)
            {
                ShowError("Không xóa được ghi chú: " + UserError.Text(ex));
            }
        }

        private void DeleteSelectedPermanently()
        {
            if (!_canManage || _service == null)
                return;
            LineNoteNode current = SelectedLineNote();
            if (current == null)
                return;
            if (!CanDeletePermanently)
            {
                ShowError(RecycleText.PermanentDeleteAdminOnly);
                return;
            }

            try
            {
                int count = _service.CountActiveDescendants(current.Id) + 1;
                if (!ConfirmDelete(RecycleText.PermanentConfirm(count)))
                    return;

                LineNoteOpResult res = _service.DeleteSubtree(current.Id, _actor);
                if (!res.Ok)
                {
                    ShowError(res.ErrorMessage);
                    return;
                }
                ReloadTree(null);
            }
            catch (Exception ex)
            {
                ShowError("Không xóa được ghi chú: " + UserError.Text(ex));
            }
        }

        private void OpenTrash()
        {
            if (!_canManage || _service == null)
                return;
            using (RecycleBinDialog dlg = CreateTrashDialog())
            {
                dlg.ShowDialog(this);
                if (dlg.Changed)
                    ReloadTree(SelectedNodeId());
            }
        }

        internal RecycleBinDialog CreateTrashDialogForTest()
        {
            return CreateTrashDialog();
        }

        private RecycleBinDialog CreateTrashDialog()
        {
            return new RecycleBinDialog(
                "Ghi chú pha chế",
                LoadTrashItems,
                id =>
                {
                    LineNoteOpResult r = _service.Restore(id, AppSession.Current ?? _actor);
                    return r.Ok ? null : r.ErrorMessage;
                },
                id =>
                {
                    LineNoteOpResult r = _service.DeleteSubtree(id, AppSession.Current ?? _actor);
                    return r.Ok ? null : r.ErrorMessage;
                },
                _ => RecycleText.RestoreConfirm(1),
                _ => RecycleText.PermanentConfirm(1),
                _canManage,
                CanDeletePermanently);
        }

        private IList<LookupItem> LoadTrashItems()
        {
            var list = new List<LookupItem>();
            if (_service == null)
                return list;
            foreach (LineNoteNode n in _service.LoadRecycled())
                list.Add(new LookupItem { Id = n.Id, Name = n.Name });
            return list;
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (_canManage && _tree.Focused)
            {
                if (keyData == (Keys.Shift | Keys.Delete))
                {
                    DeleteSelectedPermanently();
                    return true;
                }
                if (keyData == Keys.Delete)
                {
                    DeleteSelected();
                    return true;
                }
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        internal void ReloadTree(string selectId)
        {
            if (_service == null)
                return;
            try
            {
                List<LineNoteNode> fresh = _service.LoadAll();
                FillTree(fresh, selectId);
                UpdateMenuState();
            }
            catch (Exception ex)
            {
                ShowError("Không nạp lại được danh mục ghi chú: " + UserError.Text(ex));
            }
        }

        private void FillTree(IList<LineNoteNode> nodes, string selectId)
        {
            _tree.BeginUpdate();
            try
            {
                _tree.Nodes.Clear();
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
                TreeNode toSelect;
                if (!string.IsNullOrEmpty(selectId) && byId.TryGetValue(selectId, out toSelect))
                    _tree.SelectedNode = toSelect;
            }
            finally
            {
                _tree.EndUpdate();
            }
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
            bool loadedOk = false;
            try
            {
                nodes = new LineNoteRepository(databasePath).LoadAll();
                loadedOk = true;
            }
            catch (Exception)
            {
                nodes = null;
            }
            UserSession actor = AppSession.Current;
            bool canManage = loadedOk && LineNoteService.CanManage(actor);
            using (var dlg = new LineNoteDialog(databasePath, canManage, actor, itemName, initial, nodes))
                return dlg.ShowDialog(owner) == DialogResult.OK ? dlg.Result : null;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                if (_smallFont != null)
                    _smallFont.Dispose();
                if (_treeMenu != null)
                    _treeMenu.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
