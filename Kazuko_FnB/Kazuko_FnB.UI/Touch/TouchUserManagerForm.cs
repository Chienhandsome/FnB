using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Controls;
using Kazuko_FnB.UI.Dialogs;

namespace Kazuko_FnB.UI.Touch
{
    /// <summary>
    /// Người dùng và phân quyền bản cảm ứng (docs/specs/pos-cam-ung/man-dot-3.md §2). Trái: nhóm và tài khoản;
    /// phải: bảng phân quyền dùng chung với desktop (tích là ghi ngay).
    /// </summary>
    internal sealed class TouchUserManagerForm : BaseForm
    {
        private readonly UserSession _session;
        private readonly bool _built;
        private readonly Label _lblTitle = new Label { Text = "NGƯỜI DÙNG VÀ PHÂN QUYỀN", TextAlign = ContentAlignment.MiddleCenter };
        private readonly Label _lblGroups = new Label { Text = "NHÓM NGƯỜI DÙNG", TextAlign = ContentAlignment.MiddleLeft };
        private readonly Label _lblUsers = new Label { Text = "NGƯỜI DÙNG", TextAlign = ContentAlignment.MiddleLeft };
        private readonly ListBox _groups = new ListBox { IntegralHeight = false };
        private readonly ListBox _users = new ListBox { IntegralHeight = false };
        private readonly Panel _right = new Panel();
        private readonly Label _hint = new Label { Text = "MỜI BẠN CHỌN NHÓM NGƯỜI DÙNG BÊN PHÍA TRÁI ĐỂ PHÂN QUYỀN", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter };
        private readonly RolesPanel _roles;
        private readonly ThemedContextMenu _groupMenu = new ThemedContextMenu();
        private readonly TouchButton _btnManage, _btnAdd, _btnEdit, _btnDelete, _btnExit;
        private readonly Font _titleFont, _btnFont, _listFont;
        private List<GroupRow> _groupRows = new List<GroupRow>();
        private List<UserRow> _userRows = new List<UserRow>();

        public TouchUserManagerForm(UserSession session)
        {
            _session = session;
            Text = _lblTitle.Text;
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            Bounds = Screen.PrimaryScreen.Bounds;
            DoubleBuffered = true;
            BackColor = TouchPalette.MapBackground;

            _titleFont = TouchPalette.CreateHeadingFont(2.2f, FontStyle.Bold);
            _btnFont = TouchPalette.CreateHeadingFont(1.5f, FontStyle.Bold);
            _listFont = TouchPalette.CreateHeadingFont(1.8f, FontStyle.Regular);

            _lblTitle.Font = _titleFont;
            _lblTitle.BackColor = TouchPalette.PayHeaderBack;
            _lblTitle.ForeColor = TouchPalette.TextLight;
            foreach (Label label in new[] { _lblGroups, _lblUsers })
            {
                label.Font = _btnFont;
                label.ForeColor = TouchPalette.TextLight;
            }
            MakeTouchList(_groups);
            MakeTouchList(_users);
            _right.BackColor = TouchPalette.DialogBackground;
            _hint.Font = _btnFont;

            _roles = new RolesPanel(session.DatabasePath) { Visible = false };
            ThemeApplier.Apply(_roles, ThemeManager.Current);
            _roles.UseTouchSize();
            _right.Controls.Add(_roles);
            _right.Controls.Add(_hint);

            _groupMenu.Font = _listFont;
            _groupMenu.Items.Add("Thêm nhóm", null, delegate { EditGroup(null); });
            _groupMenu.Items.Add("Sửa nhóm", null, delegate { if (SelectedGroup != null) EditGroup(SelectedGroup); });
            _groupMenu.Items.Add("Xóa nhóm", null, delegate { DeleteGroup(); });

            _btnManage = Button("QUẢN LÝ", TouchPalette.NeutralButtonBack, ShowGroupMenu);
            _btnAdd = Button("THÊM MỚI", TouchPalette.NumpadOkBack, delegate { EditUser(null); });
            _btnEdit = Button("SỬA", TouchPalette.NeutralButtonBack, delegate { if (SelectedUser != null) EditUser(SelectedUser); });
            _btnDelete = Button("XÓA", TouchPalette.NumpadCancelBack, DeleteUser);
            _btnExit = Button("THOÁT", TouchPalette.NumpadCancelBack, Close);

            Controls.AddRange(new Control[] { _lblTitle, _lblGroups, _groups, _lblUsers, _users, _right,
                _btnManage, _btnAdd, _btnEdit, _btnDelete, _btnExit });

            _groups.SelectedIndexChanged += delegate { OnGroupSelected(); };
            _users.SelectedIndexChanged += delegate { UpdateButtons(); };
            ReloadGroups(null);
            _built = true;
            PerformLayout();
        }

        private void MakeTouchList(ListBox list)
        {
            list.Font = _listFont;
            list.DrawMode = DrawMode.OwnerDrawFixed;
            list.ItemHeight = (int)(42 * DeviceDpi / 96f);
            list.DrawItem += delegate(object sender, DrawItemEventArgs e)
            {
                e.DrawBackground();
                if (e.Index >= 0)
                    TextRenderer.DrawText(e.Graphics, Convert.ToString(list.Items[e.Index]), list.Font, e.Bounds, e.ForeColor,
                        TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            };
        }

        private TouchButton Button(string text, Color back, Action click)
        {
            var button = new TouchButton { Text = text, Font = _btnFont, FillColor = back, ForeColor = TouchPalette.TextLight };
            button.Click += delegate { click(); };
            return button;
        }

        // Dòng 0 là "Tất cả" như bản desktop.
        private GroupRow SelectedGroup
        {
            get { return _groups.SelectedIndex > 0 ? _groupRows[_groups.SelectedIndex - 1] : null; }
        }

        private UserRow SelectedUser
        {
            get { return _users.SelectedIndex >= 0 ? _userRows[_users.SelectedIndex] : null; }
        }

        private void ShowGroupMenu()
        {
            _groupMenu.Items[1].Enabled = SelectedGroup != null;
            _groupMenu.Items[2].Enabled = SelectedGroup != null;
            _groupMenu.Show(_btnManage, new Point(0, 0), ToolStripDropDownDirection.AboveRight);
        }

        private void ReloadGroups(string selectId)
        {
            _groupRows = new GroupRepository(_session.DatabasePath).LoadAll();
            _groups.BeginUpdate();
            _groups.Items.Clear();
            _groups.Items.Add("Tất cả");
            int pick = 0;
            for (int i = 0; i < _groupRows.Count; i++)
            {
                _groups.Items.Add(_groupRows[i].Name);
                if (_groupRows[i].Id == selectId)
                    pick = i + 1;
            }
            _groups.EndUpdate();
            _groups.SelectedIndex = pick;
            OnGroupSelected();
        }

        private void OnGroupSelected()
        {
            GroupRow group = SelectedGroup;
            ReloadUsers(null);
            _hint.Visible = group == null;
            _roles.Visible = group != null;
            if (group != null)
                _roles.SetGroup(group);
        }

        private void ReloadUsers(string selectId)
        {
            GroupRow group = SelectedGroup;
            _userRows = new UserAdminRepository(_session.DatabasePath).LoadUsers(group == null ? null : group.Id);
            _users.Items.Clear();
            for (int i = 0; i < _userRows.Count; i++)
            {
                _users.Items.Add(_userRows[i].UserName);
                if (_userRows[i].Id == selectId)
                    _users.SelectedIndex = i;
            }
            UpdateButtons();
        }

        private void UpdateButtons()
        {
            if (_btnEdit == null)
                return;
            _btnEdit.Enabled = SelectedUser != null;
            _btnDelete.Enabled = SelectedUser != null;
        }

        private void EditGroup(GroupRow group)
        {
            using (var form = new TouchGroupEditForm(_session, group))
                if (form.ShowDialog(this) == DialogResult.OK)
                    ReloadGroups(form.SavedId);
        }

        private void DeleteGroup()
        {
            GroupRow group = SelectedGroup;
            if (group != null && UserAdminActions.TryDeleteGroup(this, _session, group))
                ReloadGroups(null);
        }

        private void EditUser(UserRow user)
        {
            GroupRow group = SelectedGroup;
            UserRow full = user == null ? null : new UserAdminRepository(_session.DatabasePath).Get(user.Id) ?? user;
            using (var form = new TouchUserEditForm(_session, full, group == null ? null : group.Id))
                if (form.ShowDialog(this) == DialogResult.OK)
                    ReloadUsers(form.SavedId);
        }

        private void DeleteUser()
        {
            UserRow user = SelectedUser;
            if (user != null && UserAdminActions.TryDeleteUser(this, _session, user))
                ReloadUsers(null);
        }

        protected override void OnLayout(LayoutEventArgs levent)
        {
            base.OnLayout(levent);
            if (!_built)
                return;
            float s = DeviceDpi / 96f;
            int w = ClientSize.Width;
            int h = ClientSize.Height;
            int pad = Math.Max(6, (int)(8 * s));
            int titleH = Math.Max(44, (int)(52 * s));
            int buttonH = Math.Max(52, (int)(60 * s));
            int labelH = (int)(26 * s);
            int leftW = (int)(340 * s);

            _lblTitle.SetBounds(pad, pad, w - pad * 2, titleH);
            int top = pad * 2 + titleH;
            int buttonY = h - pad - buttonH;
            int manageY = top + labelH + (h - top) * 30 / 100;
            _lblGroups.SetBounds(pad, top, leftW, labelH);
            _groups.SetBounds(pad, top + labelH, leftW, manageY - top - labelH);
            _btnManage.SetBounds(pad, manageY + pad / 2, leftW, buttonH);
            int usersY = manageY + pad + buttonH;
            _lblUsers.SetBounds(pad, usersY, leftW, labelH);
            _users.SetBounds(pad, usersY + labelH, leftW, Math.Max(60, buttonY - pad - usersY - labelH));

            int bw = (leftW - pad * 2) / 3;
            _btnAdd.SetBounds(pad, buttonY, bw, buttonH);
            _btnEdit.SetBounds(pad * 2 + bw, buttonY, bw, buttonH);
            _btnDelete.SetBounds(pad * 3 + bw * 2, buttonY, leftW - bw * 2 - pad * 2, buttonH);
            int rightX = pad * 2 + leftW;
            _right.SetBounds(rightX, top, w - rightX - pad, buttonY - pad - top);
            int exitW = (int)(220 * s);
            _btnExit.SetBounds(w - pad - exitW, buttonY, exitW, buttonH);
        }

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
            if (disposing)
            {
                _groupMenu.Dispose();
                _titleFont.Dispose();
                _btnFont.Dispose();
                _listFont.Dispose();
            }
        }
    }
}
