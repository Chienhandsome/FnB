using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Controls;
using Kazuko_FnB.UI.Dialogs;

namespace Kazuko_FnB.UI.Touch
{
    /// <summary>Thêm, sửa tài khoản bản cảm ứng: cùng trường và luật với UserEditDialog.</summary>
    internal sealed class TouchUserEditForm : TouchFormShell
    {
        private readonly UserSession _session;
        private readonly UserRow _current;
        private readonly ComboBox _emp = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
        private readonly ComboBox _group = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
        private readonly CheckedListBox _stores = new CheckedListBox { CheckOnClick = true, IntegralHeight = false };
        private readonly Font _storeFont = TouchPalette.CreateHeadingFont(2.6f, FontStyle.Regular);
        private readonly List<string> _storeIds = new List<string>();
        private readonly TextBox _name;
        private readonly TextBox _user;
        private readonly TextBox _pass;
        private readonly TextBox _mail;
        private readonly string _original;

        public string SavedId { get; private set; }

        public TouchUserEditForm(UserSession session, UserRow existing, string defaultGroupId)
            : base(existing == null ? "TÀI KHOẢN NGƯỜI DÙNG - THÊM MỚI" : "TÀI KHOẢN NGƯỜI DÙNG - SỬA", true)
        {
            _session = session;
            _current = existing;
            var repo = new UserAdminRepository(session.DatabasePath);

            AddControl("NHÂN VIÊN:", _emp);
            _name = AddField("HỌ VÀ TÊN:");
            _user = AddField("TÀI KHOẢN:");
            _pass = AddField("MẬT KHẨU:");
            _mail = AddField("EMAIL:");
            AddControl("NHÓM NGƯỜI DÙNG:", _group);

            var side = new ThemedGroupBox { Text = "CỬA HÀNG TRUY CẬP" };
            _stores.Dock = DockStyle.Fill;
            _stores.Font = _storeFont;
            side.Controls.Add(_stores);
            SetSidePanel(side);

            _emp.Items.Add(new Choice("", ""));
            foreach (KeyValuePair<string, string> p in repo.LoadEmployees())
                _emp.Items.Add(new Choice(p.Key, p.Value));
            foreach (GroupRow g in new GroupRepository(session.DatabasePath).LoadAll())
                _group.Items.Add(new Choice(g.Id, g.Name));

            Select(_emp, existing == null ? "" : existing.EmployeeId);
            _name.Text = existing == null ? "" : existing.Name;
            _user.Text = existing == null ? "" : existing.UserName;
            _pass.Text = existing == null ? "" : existing.Password;
            _mail.Text = existing == null ? "" : existing.Email;
            Select(_group, existing == null ? defaultGroupId : existing.GroupId);
            foreach (StoreAccess store in repo.LoadStores(existing == null ? null : existing.Id))
            {
                _storeIds.Add(store.StoreId);
                _stores.Items.Add(store.StoreName, store.Access);
            }

            _name.Enabled = Key(_emp).Length == 0;
            _emp.SelectedIndexChanged += delegate
            {
                var choice = _emp.SelectedItem as Choice;
                bool linked = choice != null && choice.Key.Length > 0;
                if (linked)
                    _name.Text = choice.Text;
                _name.Enabled = !linked;
            };
            _original = Snapshot();

            AddButton("HỦY BỎ", TouchPalette.NumpadCancelBack, Close);
            AddButton("LƯU", TouchPalette.NumpadOkBack, Save);
            FinishBuild();
        }

        private static string Key(ComboBox box)
        {
            var choice = box.SelectedItem as Choice;
            return choice == null ? "" : choice.Key;
        }

        private static void Select(ComboBox box, string key)
        {
            for (int i = 0; i < box.Items.Count; i++)
                if (string.Equals(((Choice)box.Items[i]).Key, key ?? "", StringComparison.OrdinalIgnoreCase))
                {
                    box.SelectedIndex = i;
                    return;
                }
            box.SelectedIndex = box.Items.Count > 0 && ((Choice)box.Items[0]).Key.Length == 0 ? 0 : -1;
        }

        private string Snapshot()
        {
            var sb = new StringBuilder();
            sb.Append(Key(_emp)).Append('|').Append(_name.Text).Append('|').Append(_user.Text).Append('|')
              .Append(_pass.Text).Append('|').Append(_mail.Text).Append('|').Append(Key(_group)).Append('|');
            for (int i = 0; i < _stores.Items.Count; i++)
                sb.Append(_stores.GetItemChecked(i) ? '1' : '0');
            return sb.ToString();
        }

        private void Save()
        {
            if (_name.Text.Trim().Length == 0 || _user.Text.Trim().Length == 0 || Key(_group).Length == 0)
            {
                Msg.Warning(this, "Mời bạn nhập đủ Họ và tên, Tài khoản và Nhóm người dùng.");
                return;
            }
            if (_current != null && Snapshot() == _original)
            {
                Close();
                return;
            }
            var row = new UserRow
            {
                Id = _current == null ? null : _current.Id,
                Name = _name.Text,
                UserName = _user.Text,
                Password = _pass.Text,
                Email = _mail.Text,
                GroupId = Key(_group),
                EmployeeId = Key(_emp)
            };
            List<string> stores = _storeIds.Where((id, i) => _stores.GetItemChecked(i)).ToList();
            SavedId = UserAdminActions.TrySaveUser(this, _session, _current, row, stores);
            if (SavedId == null)
                return;
            DialogResult = DialogResult.OK;
            Close();
        }

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
            if (disposing)
                _storeFont.Dispose();
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (DialogResult != DialogResult.OK && Snapshot() != _original && !Msg.Confirm(this, UserAdminActions.DiscardQuestion))
                e.Cancel = true;
            base.OnFormClosing(e);
        }
    }
}
