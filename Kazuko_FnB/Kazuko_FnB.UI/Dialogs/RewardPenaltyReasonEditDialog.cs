using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.UI.Controls;

namespace Kazuko_FnB.UI.Dialogs
{
    /// <summary>Thêm/Sửa lý do thưởng phạt (spec docs/specs/danh-muc-ly-do-thuong-phat/giao-dien.md).</summary>
    internal sealed class RewardPenaltyReasonEditDialog : ThemedDialog
    {
        private readonly UserSession _session;
        private readonly RewardPenaltyReasonRepository _repo;
        private readonly RewardPenaltyReasonRow _row;
        private readonly InputBox _name = new InputBox();
        private readonly InputBox _note = new InputBox();

        /// <summary>Id đã lưu (null nếu chưa lưu).</summary>
        public string SavedId { get; private set; }

        /// <param name="existing">null = thêm mới.</param>
        public RewardPenaltyReasonEditDialog(UserSession session, RewardPenaltyReasonRow existing)
            : base(existing == null ? "LÝ DO THƯỞNG PHẠT - THÊM MỚI" : "LÝ DO THƯỞNG PHẠT - SỬA", "Thông tin lý do thưởng phạt", 440, 260)
        {
            _session = session;
            _repo = new RewardPenaltyReasonRepository(session.DatabasePath);
            _row = existing ?? new RewardPenaltyReasonRow();
            float s = Dpi;

            FlatButton exit = AddButton("Đóng", null, delegate { Close(); });
            FlatButton save = AddButton("Lưu", "primary", delegate { DoSave(); });
            CancelButton = exit;
            AcceptButton = save;

            var lblName = new Label { Text = "Tên lý do *", TextAlign = ContentAlignment.MiddleLeft, TabStop = false };
            lblName.SetBounds((int)(10 * s), (int)(14 * s), (int)(110 * s), (int)(32 * s));
            var lblNote = new Label { Text = "Ghi chú", TextAlign = ContentAlignment.MiddleLeft, TabStop = false };
            lblNote.SetBounds((int)(10 * s), (int)(56 * s), (int)(110 * s), (int)(32 * s));
            _name.SetBounds((int)(126 * s), (int)(14 * s), (int)(280 * s), (int)(32 * s));
            _note.SetBounds((int)(126 * s), (int)(56 * s), (int)(280 * s), (int)(32 * s));
            _name.Inner.MaxLength = 255;
            _note.Inner.MaxLength = 255;
            _name.TabIndex = 0;
            _note.TabIndex = 1;
            Body.Controls.Add(lblName);
            Body.Controls.Add(lblNote);
            Body.Controls.Add(_name);
            Body.Controls.Add(_note);

            _name.Text = _row.Name ?? "";
            _note.Text = _row.Note ?? "";
            Shown += delegate
            {
                _name.Inner.Focus();
                _name.Inner.SelectAll();
            };
        }

        private void DoSave()
        {
            _row.Name = _name.Text;
            _row.Note = _note.Text;
            bool isNew = string.IsNullOrEmpty(_row.Id);
            string error;
            string id;
            try
            {
                id = _repo.Save(
                    _row,
                    AppSession.UserId ?? "admin",
                    out error,
                    savedId => AuditText.RewardPenaltyReasonSavedEntries(_session.DatabasePath, _session, isNew, savedId, _row.Name));
            }
            catch (DataAccessException ex)
            {
                Msg.Error(this, "Không ghi được dữ liệu: " + UserError.Text(ex));
                return;
            }
            if (error != null)
            {
                Msg.Warning(this, error);
                _name.Inner.Focus();
                _name.Inner.SelectAll();
                return;
            }
            SavedId = id;
            DialogResult = DialogResult.OK;
            Close();
        }
    }
}
