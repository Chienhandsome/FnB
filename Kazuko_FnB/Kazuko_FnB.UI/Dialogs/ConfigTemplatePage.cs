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
    /// Trang "Mẫu hóa đơn" của Cấu hình toàn hệ thống (docs/specs/mau-hoa-don.md đợt 1): khóa mật khẩu nhà phát triển,
    /// sau đó cây thư mục mẫu (trái) và danh sách mẫu (phải). Chỉ xem và chọn; không ghi DB.
    /// </summary>
    internal sealed class ConfigTemplatePage : Panel
    {
        private readonly UserSession _session;
        private readonly Panel _lockPanel = new Panel { Dock = DockStyle.Fill, Tag = "surface" };
        private readonly Label _lead = new Label { AutoSize = false, UseMnemonic = false, TextAlign = ContentAlignment.MiddleLeft };
        private readonly TextBox _password = new TextBox { UseSystemPasswordChar = true };
        private readonly FlatButton _unlock = new FlatButton { Text = "Mở khóa" };
        private readonly Label _error = new Label { AutoSize = false, UseMnemonic = false, TextAlign = ContentAlignment.MiddleLeft, Tag = "muted" };
        private readonly Panel _browse = new Panel { Dock = DockStyle.Fill, Tag = "surface", Visible = false };
        private readonly Panel _strip = new Panel { Dock = DockStyle.Top, Tag = "surface" };
        private readonly FlatButton _edit = new FlatButton { Text = "Sửa mẫu", Enabled = false };
        private readonly TreeView _tree = new TreeView { Dock = DockStyle.Left, HideSelection = false, ShowLines = true, FullRowSelect = false };
        private readonly ThemedListBox _list = new ThemedListBox { Dock = DockStyle.Fill, IntegralHeight = false, BorderStyle = BorderStyle.FixedSingle };
        private List<TemplateFolderRow> _folders = new List<TemplateFolderRow>();
        private List<TemplateRow> _shown = new List<TemplateRow>();

        /// <summary>Người dùng bấm Sửa mẫu: (ID mẫu, tên mẫu).</summary>
        public event Action<string, string> EditRequested;

        /// <summary>Cảm ứng không có cửa sổ chính để mở trình sửa mẫu: ẩn nút, chỉ xem danh sách.</summary>
        internal void HideEditButton()
        {
            _edit.Visible = false;
        }

        internal FlatButton EditButtonForTest { get { return _edit; } }
        internal bool IsLockedForTest { get { return !_browse.Visible; } }
        internal TextBox PasswordBoxForTest { get { return _password; } }
        internal FlatButton UnlockButtonForTest { get { return _unlock; } }
        internal string ErrorTextForTest { get { return _error.Text; } }
        internal TreeView TreeForTest { get { return _tree; } }
        internal ListBox ListForTest { get { return _list; } }
        internal List<TemplateFolderRow> FoldersForTest { get { return _folders; } }

        public ConfigTemplatePage(UserSession session, int width, int height)
        {
            _session = session;
            Tag = "surface";
            Size = new Size(width, height);
            float s = DeviceDpi / 96f;

            _lead.Text = "Phần này dành cho nhà phát triển, mời bạn nhập mật khẩu:";
            _lead.SetBounds(0, (int)(4 * s), Math.Max(100, width - 8), (int)(28 * s));
            _password.SetBounds(0, (int)(38 * s), (int)(260 * s), (int)(28 * s));
            _unlock.SetBounds(_password.Right + (int)(8 * s), (int)(36 * s), (int)(110 * s), (int)(32 * s));
            _error.SetBounds(0, (int)(74 * s), Math.Max(100, width - 8), (int)(26 * s));
            _unlock.Click += delegate { DoUnlock(); };
            _password.KeyDown += delegate(object sender, KeyEventArgs e)
            {
                if (e.KeyCode == Keys.Enter)
                {
                    e.SuppressKeyPress = true;
                    DoUnlock();
                }
            };
            _lockPanel.Controls.AddRange(new Control[] { _lead, _password, _unlock, _error });

            _tree.Width = Math.Max(160, (int)(width * 0.42));
            _tree.ItemHeight = (int)(26 * s);
            _tree.ShowNodeToolTips = true;
            _tree.DrawMode = TreeViewDrawMode.OwnerDrawText;
            _tree.DrawNode += DrawTreeNode;
            _tree.AfterSelect += delegate { ShowTemplatesOfSelectedFolder(); };
            var gap = new Panel { Dock = DockStyle.Left, Width = (int)(8 * s), Tag = "surface" };
            _browse.Controls.Add(_list);
            _browse.Controls.Add(gap);
            _browse.Controls.Add(_tree);
            _strip.Height = (int)(40 * s);
            _edit.Size = new Size((int)(110 * s), (int)(32 * s));
            _edit.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            _strip.Controls.Add(_edit);
            _strip.Resize += delegate { _edit.Location = new Point(Math.Max(0, _strip.Width - _edit.Width - (int)(4 * s)), (int)(4 * s)); };
            _edit.Click += delegate { RaiseEditRequested(); };
            _list.SelectedIndexChanged += delegate { _edit.Enabled = _list.SelectedIndex >= 0 && _list.SelectedIndex < _shown.Count; };
            _browse.Controls.Add(_strip);

            Controls.Add(_browse);
            Controls.Add(_lockPanel);

            if (DeveloperGate.IsUnlocked(_session))
                ShowBrowser();
        }

        private void DoUnlock()
        {
            if (DeveloperGate.TryUnlock(_session, _password.Text))
            {
                _error.Text = "";
                _password.Clear();
                ShowBrowser();
                return;
            }
            _error.Text = "Mật khẩu không đúng.";
            _password.Clear();
            _password.Focus();
        }

        /// <summary>Thử mở khóa bằng mật khẩu (dành cho selftest: kiểm mật khẩu sai).</summary>
        internal void TryUnlockForTest(string password)
        {
            _password.Text = password;
            DoUnlock();
        }

        private void ShowBrowser()
        {
            _lockPanel.Visible = false;
            _browse.Visible = true;
            _tree.Nodes.Clear();
            try
            {
                _folders = new TemplateBrowseRepository(_session.DatabasePath).LoadFolders();
            }
            catch (Exception ex)
            {
                _folders = new List<TemplateFolderRow>();
                _list.Items.Clear();
                _list.Items.Add("(Không đọc được danh sách mẫu: " + UserError.Text(ex) + ")");
                return;
            }
            foreach (TemplateFolderRow f in _folders)
                _tree.Nodes.Add(new TreeNode(f.Name) { Tag = f.Key, ToolTipText = f.Name });
            if (_tree.Nodes.Count > 0)
                _tree.SelectedNode = _tree.Nodes[0];
        }

        private void RaiseEditRequested()
        {
            int i = _list.SelectedIndex;
            if (i < 0 || i >= _shown.Count || EditRequested == null)
                return;
            EditRequested(_shown[i].Id, _shown[i].Name);
        }

        private void ShowTemplatesOfSelectedFolder()
        {
            _list.BeginUpdate();
            _list.Items.Clear();
            _shown = new List<TemplateRow>();
            TreeNode node = _tree.SelectedNode;
            if (node != null)
            {
                foreach (TemplateFolderRow f in _folders)
                {
                    if (!string.Equals(f.Key, node.Tag as string, StringComparison.Ordinal))
                        continue;
                    _shown = f.Templates;
                    foreach (TemplateRow t in f.Templates)
                        _list.Items.Add(t.Name);
                }
            }
            _list.EndUpdate();
        }

        private void DrawTreeNode(object sender, DrawTreeNodeEventArgs e)
        {
            if (e.Node == null || e.Bounds.IsEmpty)
                return;
            ThemeTokens t = ThemeManager.Current;
            bool selected = (e.State & TreeNodeStates.Selected) != 0;
            using (var back = new SolidBrush(selected ? t.Primary : _tree.BackColor))
                e.Graphics.FillRectangle(back, e.Bounds);
            TextRenderer.DrawText(e.Graphics, e.Node.Text, _tree.Font, e.Bounds, selected ? t.OnPrimary : t.Text,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine
                | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
        }
    }
}
