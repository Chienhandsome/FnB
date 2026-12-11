using System.Windows.Forms;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Controls;
using Kazuko_FnB.UI.Dialogs;

namespace Kazuko_FnB.UI.Touch
{
    /// <summary>Thêm, sửa nhóm người dùng bản cảm ứng: cùng trường với GroupEditDialog.</summary>
    internal sealed class TouchGroupEditForm : TouchFormShell
    {
        private readonly UserSession _session;
        private readonly GroupRow _row;
        private readonly TextBox _name;
        private readonly ImageCombo _image;
        private readonly TextBox _note;
        private readonly string _original;

        public string SavedId { get; private set; }

        public TouchGroupEditForm(UserSession session, GroupRow existing)
            : base(existing == null ? "THÊM MỚI NHÓM NGƯỜI DÙNG" : "SỬA NHÓM NGƯỜI DÙNG", true)
        {
            _session = session;
            _row = existing ?? new GroupRow();
            _name = AddField("TÊN NHÓM:");
            _image = AddControl("ẢNH:", new ImageCombo { Height = (int)(36 * DeviceDpi / 96f) });
            _note = AddControl("GHI CHÚ:", new TextBox { Multiline = true });

            _image.Load(new ImageRepository(session.DatabasePath).LoadAll(), (int)(28 * DeviceDpi / 96f));
            _image.BackColor = TouchPalette.BillSurface;
            _name.Text = _row.Name ?? "";
            _note.Text = _row.Note ?? "";
            _image.SelectedId = _row.ImageId;
            _original = Snapshot();

            AddButton("HỦY BỎ", TouchPalette.NumpadCancelBack, Close);
            AddButton("LƯU", TouchPalette.NumpadOkBack, Save);
            FinishBuild();
        }

        private string Snapshot()
        {
            return _name.Text + "|" + _image.SelectedId + "|" + _note.Text;
        }

        private void Save()
        {
            if (_name.Text.Trim().Length == 0)
            {
                Msg.Warning(this, "Mời bạn nhập tên nhóm người dùng.");
                FocusField(_name);
                return;
            }
            _row.Name = _name.Text.Trim();
            _row.Note = _note.Text;
            _row.ImageId = _image.SelectedId;
            SavedId = UserAdminActions.TrySaveGroup(this, _session, _row);
            if (SavedId == null)
                return;
            DialogResult = DialogResult.OK;
            Close();
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (DialogResult != DialogResult.OK && Snapshot() != _original && !Msg.Confirm(this, UserAdminActions.DiscardQuestion))
                e.Cancel = true;
            base.OnFormClosing(e);
        }
    }
}
