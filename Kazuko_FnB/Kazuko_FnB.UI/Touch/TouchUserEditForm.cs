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
        private readonly LookupCombo _emp = new LookupCombo { DropDownStyle = ComboBoxStyle.DropDownList };
        private readonly ComboBox _group = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
        private readonly CheckedListBox _stores = new CheckedListBox { CheckOnClick = true, IntegralHeight = false };
        private readonly Font _storeFont = TouchPalette.CreateHeadingFont(2.6f, FontStyle.Regular);
        private readonly List<string> _storeIds = new List<string>();
        private readonly TextBox _name;
        private readonly TextBox _user;
        private readonly TextBox _pass;
        private readonly TextBox _mail;
        private readonly UserAdminRepository _repo;
        private readonly List<UserRow> _nav;
        private readonly string _defaultGroupId;
        private readonly TouchButton _btnPrev;
        private readonly TouchButton _btnNext;
        private int _navIndex;
        private UserRow _current;
        private string _original = "";
        private bool _loading;
        private bool _saved;
        private bool _closingAfterSave;

        public string SavedId { get; private set; }

        internal ComboBox EmployeeComboForTest { get { return _emp; } }

        public TouchUserEditForm(UserSession session, UserRow existing, string defaultGroupId, IList<UserRow> navigation)
            : base("TÀI KHOẢN NGƯỜI DÙNG", true)
        {
            _session = session;
            _repo = new UserAdminRepository(session.DatabasePath);
            _defaultGroupId = defaultGroupId;
            _nav = navigation == null ? new List<UserRow>() : new List<UserRow>(navigation);

            AddControl("NHÂN VIÊN", _emp);
            _name = AddField("HỌ VÀ TÊN");
            _user = AddField("TÀI KHOẢN");
            _pass = AddField("MẬT KHẨU");
            _mail = AddField("EMAIL");
            AddControl("NHÓM NGƯỜI DÙNG", _group);

            var side = new ThemedGroupBox { Text = "CỬA HÀNG TRUY CẬP" };
            _stores.Dock = DockStyle.Fill;
            _stores.Font = _storeFont;
            side.Controls.Add(_stores);
            SetSidePanel(side);

            _emp.SetItems(LoadEmployeeItems());
            _emp.CatalogLink = CatalogLinks.ForFilter(CatalogLinks.Employees(_session, LoadEmployeeItems));
            foreach (GroupRow g in new GroupRepository(session.DatabasePath).LoadAll())
                _group.Items.Add(new Choice(g.Id, g.Name));
            _emp.SelectedIndexChanged += delegate
            {
                if (_loading)
                    return;
                var emp = _emp.SelectedItem as LookupItem;
                bool linked = emp != null && !string.IsNullOrEmpty(emp.Id);
                if (linked)
                    _name.Text = emp.Name ?? "";
                _name.Enabled = !linked;
            };

            AddButton("HỦY BỎ", TouchPalette.NumpadCancelBack, Close);
            _btnPrev = AddButton("‹ TRƯỚC", TouchPalette.NeutralButtonBack, delegate { Navigate(-1); });
            _btnNext = AddButton("SAU ›", TouchPalette.NeutralButtonBack, delegate { Navigate(+1); });
            AddButton("LƯU & MỚI", TouchPalette.NeutralButtonBack, delegate { Save(true); });
            AddButton("LƯU", TouchPalette.NumpadOkBack, delegate { Save(false); });

            if (existing != null)
            {
                _navIndex = _nav.FindIndex(u => u.Id == existing.Id);
                if (_navIndex < 0)
                {
                    _nav.Add(existing);
                    _navIndex = _nav.Count - 1;
                }
            }
            LoadUser(existing);
            FinishBuild();
        }

        private void LoadUser(UserRow user)
        {
            _loading = true;
            _current = user;
            SetHeading(user == null ? "TÀI KHOẢN NGƯỜI DÙNG - THÊM MỚI" : "TÀI KHOẢN NGƯỜI DÙNG - SỬA");
            Select(_emp, user == null ? "" : user.EmployeeId);
            _name.Text = user == null ? "" : user.Name;
            _user.Text = user == null ? "" : user.UserName;
            _pass.Text = user == null ? "" : user.Password;
            _mail.Text = user == null ? "" : user.Email;
            Select(_group, user == null ? _defaultGroupId : user.GroupId);
            _storeIds.Clear();
            _stores.Items.Clear();
            foreach (StoreAccess store in _repo.LoadStores(user == null ? null : user.Id))
            {
                _storeIds.Add(store.StoreId);
                _stores.Items.Add(store.StoreName, store.Access);
            }
            _name.Enabled = Key(_emp).Length == 0;
            _btnPrev.Enabled = user != null && _navIndex > 0;
            _btnNext.Enabled = user != null && _navIndex < _nav.Count - 1;
            _loading = false;
            _original = Snapshot();
        }

        private bool ConfirmDiscard()
        {
            return Snapshot() == _original || Msg.Confirm(this, UserAdminActions.DiscardQuestion);
        }

        private void Navigate(int delta)
        {
            int i = _navIndex + delta;
            if (i < 0 || i >= _nav.Count || !ConfirmDiscard())
                return;
            _navIndex = i;
            LoadUser(_repo.Get(_nav[i].Id) ?? _nav[i]);
        }
        private IList<LookupItem> LoadEmployeeItems()
        {
            var items = new List<LookupItem> { new LookupItem { Id = "", Name = "" } };
            foreach (KeyValuePair<string, string> p in _repo.LoadEmployees())
                items.Add(new LookupItem { Id = p.Key, Name = p.Value });
            return items;
        }

        private static string Key(ComboBox box)
        {
            var li = box.SelectedItem as LookupItem;
            if (li != null)
                return li.Id ?? "";
            var choice = box.SelectedItem as Choice;
            return choice == null ? "" : choice.Key;
        }

        private static string ItemKey(object item)
        {
            var li = item as LookupItem;
            if (li != null)
                return li.Id ?? "";
            var choice = item as Choice;
            return choice == null ? "" : (choice.Key ?? "");
        }

        private static void Select(ComboBox box, string key)
        {
            for (int i = 0; i < box.Items.Count; i++)
                if (string.Equals(ItemKey(box.Items[i]), key ?? "", StringComparison.OrdinalIgnoreCase))
                {
                    box.SelectedIndex = i;
                    return;
                }
            box.SelectedIndex = box.Items.Count > 0 && ItemKey(box.Items[0]).Length == 0 ? 0 : -1;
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

        private void Save(bool newAfter)
        {
            if (_name.Text.Trim().Length == 0 || _user.Text.Trim().Length == 0 || Key(_group).Length == 0)
            {
                Msg.Warning(this, "Mời bạn nhập đủ Họ và tên, Tài khoản và Nhóm người dùng.");
                return;
            }
            // Không đổi gì thì không ghi lại.
            if (Snapshot() != _original && !Write())
                return;
            if (newAfter)
                LoadUser(null);
            else
                CloseForm();
        }

        private bool Write()
        {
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
            string savedId = UserAdminActions.TrySaveUser(this, _session, _current, row, stores);
            if (savedId == null)
                return false;
            SavedId = savedId;
            _saved = true;
            UserRow saved = _repo.Get(savedId);
            int index = _nav.FindIndex(u => u.Id == savedId);
            if (index >= 0)
                _nav[index] = saved;
            else
                _nav.Add(saved);
            _navIndex = _nav.FindIndex(u => u.Id == savedId);
            return true;
        }

        private void CloseForm()
        {
            _closingAfterSave = true;
            DialogResult = _saved ? DialogResult.OK : DialogResult.Cancel;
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
            if (!_closingAfterSave)
            {
                if (!ConfirmDiscard())
                    e.Cancel = true;
                else
                    DialogResult = _saved ? DialogResult.OK : DialogResult.Cancel;
            }
            base.OnFormClosing(e);
        }
    }
}
