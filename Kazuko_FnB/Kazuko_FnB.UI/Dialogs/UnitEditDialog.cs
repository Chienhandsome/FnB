using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.UI.Controls;

namespace Kazuko_FnB.UI.Dialogs
{
    /// <summary>Thêm/Sửa đơn vị tính: Tên, Ảnh, Ghi chú như hộp gốc (spec docs/specs/danh-muc-don-vi-tinh.md §3).</summary>
    internal sealed class UnitEditDialog : ThemedDialog
    {
        private readonly UserSession _session;
        private readonly UnitRepository _repo;
        private readonly UnitRow _row;
        private readonly InputBox _name = new InputBox();
        private readonly ImageCombo _image = new ImageCombo();
        private readonly InputBox _note = new InputBox();

        /// <summary>Id đã lưu (null nếu chưa lưu).</summary>
        public string SavedId { get; private set; }

        /// <param name="existing">null = thêm mới.</param>
        public UnitEditDialog(UserSession session, UnitRow existing)
            : base(existing == null ? "ĐƠN VỊ TÍNH - THÊM MỚI" : "ĐƠN VỊ TÍNH - SỬA", "Chỉnh sửa đơn vị tính", 480, 250)
        {
            _session = session;
            _repo = new UnitRepository(session.DatabasePath);
            _row = existing ?? new UnitRow();
            float s = Dpi;

            FlatButton exit = AddButton("Đóng", null, delegate { Close(); });
            FlatButton save = AddButton("Lưu", "primary", delegate { DoSave(); });
            CancelButton = exit;
            AcceptButton = save;

            int m = (int)(10 * s), labelW = (int)(116 * s), rowH = (int)(32 * s), gap = (int)(8 * s);
            int fieldX = m + labelW, fieldW = (int)(446 * s) - fieldX;
            int imgLabelW = (int)(40 * s), imgW = (int)(110 * s);
            AddLabel("Tên đơn vị tính *", m, (int)(14 * s), labelW, rowH);
            _name.SetBounds(fieldX, (int)(14 * s), fieldW - imgLabelW - imgW - gap, rowH);
            AddLabel("Ảnh", _name.Right + gap, (int)(14 * s), imgLabelW, rowH);
            _image.SetBounds(fieldX + fieldW - imgW, (int)(14 * s), imgW, rowH);
            AddLabel("Ghi chú", m, (int)(56 * s), labelW, rowH);
            _note.SetBounds(fieldX, (int)(56 * s), fieldW, rowH);
            _name.Inner.MaxLength = 255;
            _note.Inner.MaxLength = 255;
            _name.TabIndex = 0;
            _image.TabIndex = 1;
            _note.TabIndex = 2;
            Body.Controls.Add(_name);
            Body.Controls.Add(_image);
            Body.Controls.Add(_note);

            try
            {
                _image.Load(new ImageRepository(session.DatabasePath).LoadAll(), (int)(20 * s));
            }
            catch (DataAccessException)
            {
                // Không tải được thư viện ảnh: vẫn cho nhập các ô khác.
            }
            _name.Text = _row.Name ?? "";
            _note.Text = _row.Note ?? "";
            _image.SelectedId = _row.ImageId;
            Shown += delegate
            {
                _name.Inner.Focus();
                _name.Inner.SelectAll();
            };
        }

        private void AddLabel(string text, int x, int y, int w, int h)
        {
            var lbl = new Label { Text = text, TextAlign = ContentAlignment.MiddleLeft, TabStop = false };
            lbl.SetBounds(x, y, w, h);
            Body.Controls.Add(lbl);
        }

        private void DoSave()
        {
            _row.Name = _name.Text;
            _row.Note = _note.Text;
            _row.ImageId = _image.SelectedId;
            bool isNew = string.IsNullOrEmpty(_row.Id);
            string error;
            string id;
            try
            {
                id = _repo.Save(
                    _row,
                    AppSession.UserId ?? "admin",
                    out error,
                    savedId => AuditText.UnitSavedEntries(_session.DatabasePath, _session, isNew, savedId, _row.Name));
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

        protected override void ApplyDialogTheme()
        {
            base.ApplyDialogTheme();
            _image.BackColor = Theme.ThemeManager.Current.Surface;
            _image.ForeColor = Theme.ThemeManager.Current.Text;
        }
    }
}
