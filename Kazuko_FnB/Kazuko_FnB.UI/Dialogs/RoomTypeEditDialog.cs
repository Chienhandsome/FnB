using System;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.UI.Controls;

namespace Kazuko_FnB.UI.Dialogs
{
    /// <summary>
    /// Thêm/Sửa loại phòng (docs/specs/danh-muc-loai-phong/giao-dien.md): Tên + Ảnh cùng hàng, Màu chữ, Màu nền,
    /// Hiển thị (xem trước), Ghi chú. Hai ô màu và ô xem trước vẽ bằng màu người dùng chọn (dữ liệu), phần còn lại theo theme.
    /// </summary>
    internal sealed class RoomTypeEditDialog : ThemedDialog
    {
        private const int BodyW = 500, BodyH = 232;

        private readonly UserSession _session;
        private readonly RoomTypeRepository _repo;
        private readonly RoomTypeRow _row;
        private readonly bool _readOnly;
        private readonly InputBox _name = new InputBox();
        private readonly ImageCombo _image = new ImageCombo();
        private readonly Button _fore = new Button { Text = "", AccessibleName = "Chọn màu chữ" }; // rule-ok: ô xem màu đã chọn
        private readonly Button _back = new Button { Text = "", AccessibleName = "Chọn màu nền" }; // rule-ok: ô xem màu đã chọn
        private readonly Label _preview = new Label { TextAlign = ContentAlignment.MiddleCenter, BorderStyle = BorderStyle.FixedSingle };
        private readonly InputBox _note = new InputBox();
        private readonly FlatButton _save;
        private readonly string _original;
        private int _foreArgb;
        private int _backArgb;

        /// <summary>Id đã lưu (null nếu chưa lưu).</summary>
        public string SavedId { get; private set; }

        /// <summary>Thay hộp chọn màu khi tự kiểm (trả null = hủy).</summary>
        internal Func<Color, Color?> ColorPickerForTest { get; set; }

        internal Label PreviewForTest { get { return _preview; } }
        internal InputBox NameBoxForTest { get { return _name; } }

        /// <param name="existing">null = thêm mới (nền trắng, chữ đen).</param>
        public RoomTypeEditDialog(UserSession session, RoomTypeRow existing, bool readOnly = false)
            : base(existing == null ? "LOẠI PHÒNG - THÊM MỚI" : (readOnly ? "LOẠI PHÒNG - XEM" : "LOẠI PHÒNG - SỬA"),
                "Thông tin loại phòng", BodyW, 320)
        {
            _session = session;
            _repo = new RoomTypeRepository(session.DatabasePath);
            _row = existing ?? new RoomTypeRow();
            _readOnly = readOnly;
            _foreArgb = _row.ForeArgb;
            _backArgb = _row.BackArgb;
            float s = Dpi;

            FlatButton exit = AddButton("Đóng", null, delegate { Close(); });
            _save = AddButton("Lưu", "primary", delegate { DoSave(); });
            CancelButton = exit;
            AcceptButton = _save;
            _save.Visible = !readOnly;

            int m = (int)(14 * s), labelW = (int)(124 * s), gap = (int)(8 * s), rowH = (int)(32 * s);
            int fieldX = m + labelW, fieldW = (int)(BodyW * s) - fieldX - m;
            int imgLabelW = (int)(40 * s), imgW = (int)(150 * s);
            int y = (int)(12 * s);

            AddLabel("Tên loại phòng *", m, y, labelW, rowH);
            _name.SetBounds(fieldX, y, fieldW - imgLabelW - imgW - gap, rowH);
            AddLabel("Ảnh", _name.Right + gap, y, imgLabelW, rowH);
            _image.SetBounds(fieldX + fieldW - imgW, y, imgW, rowH);
            y += rowH + gap;
            AddLabel("Màu chữ", m, y, labelW, rowH);
            _fore.SetBounds(fieldX, y, (int)(120 * s), rowH);
            y += rowH + gap;
            AddLabel("Màu nền", m, y, labelW, rowH);
            _back.SetBounds(fieldX, y, (int)(120 * s), rowH);
            y += rowH + gap;
            AddLabel("Hiển thị", m, y, labelW, rowH);
            _preview.SetBounds(fieldX, y, fieldW, rowH);
            y += rowH + gap;
            AddLabel("Ghi chú", m, y, labelW, rowH);
            _note.SetBounds(fieldX, y, fieldW, rowH);

            _name.Inner.MaxLength = 255;
            _note.Inner.MaxLength = 255;
            _name.TabIndex = 0;
            _image.TabIndex = 1;
            _fore.TabIndex = 2;
            _back.TabIndex = 3;
            _note.TabIndex = 4;
            foreach (Button b in new[] { _fore, _back })
            {
                b.FlatStyle = FlatStyle.Flat;
                b.Cursor = Cursors.Hand;
            }
            Body.Controls.Add(_name);
            Body.Controls.Add(_image);
            Body.Controls.Add(_fore);
            Body.Controls.Add(_back);
            Body.Controls.Add(_preview);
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
            _original = Snapshot();
            ApplyColors();

            _fore.Click += delegate { PickColor(true); };
            _back.Click += delegate { PickColor(false); };
            _name.TextChanged += delegate { _preview.Text = _name.Text; };
            if (readOnly)
            {
                _name.Enabled = _image.Enabled = _fore.Enabled = _back.Enabled = _note.Enabled = false;
            }
            FormClosing += OnFormClosing;
            Load += delegate { FitBody(BodyW, BodyH); };
            Shown += delegate
            {
                _name.Inner.Focus();
                _name.Inner.SelectAll();
            };
        }

        private void AddLabel(string text, int x, int y, int w, int h)
        {
            Body.Controls.Add(new Label
            {
                Text = text,
                AutoSize = false,
                TabStop = false,
                TextAlign = ContentAlignment.MiddleLeft,
                Bounds = new Rectangle(x, y, Math.Max(w, 40), h)
            });
        }

        private void PickColor(bool fore)
        {
            if (_readOnly)
                return;
            int argb = fore ? _foreArgb : _backArgb;
            Color current = DataColor.FromArgbOr(argb, fore ? RoomTypeRow.DefaultForeArgb : RoomTypeRow.DefaultBackArgb);
            Color? chosen;
            if (ColorPickerForTest != null)
            {
                chosen = ColorPickerForTest(current);
            }
            else
            {
                using (var dlg = new ColorDialog { Color = current, FullOpen = true })
                    chosen = dlg.ShowDialog(this) == DialogResult.OK ? dlg.Color : (Color?)null;
            }
            if (!chosen.HasValue)
                return;
            if (fore)
                _foreArgb = chosen.Value.ToArgb();
            else
                _backArgb = chosen.Value.ToArgb();
            ApplyColors();
        }

        /// <summary>Tô hai ô màu và ô xem trước theo màu đang chọn (UpdateSample của app gốc).</summary>
        private void ApplyColors()
        {
            if (_row == null)
                return; // base gọi ApplyDialogTheme trước khi thân hàm dựng chạy
            // ARGB 0 = chưa đặt màu: hiện như mặc định (chữ đen, nền trắng), không tự ghi đè dữ liệu.
            Color fore = DataColor.FromArgbOr(_foreArgb, RoomTypeRow.DefaultForeArgb);
            Color back = DataColor.FromArgbOr(_backArgb, RoomTypeRow.DefaultBackArgb);
            _fore.BackColor = fore;
            _fore.FlatAppearance.BorderColor = Theme.ThemeManager.Current.Border;
            _back.BackColor = back;
            _back.FlatAppearance.BorderColor = Theme.ThemeManager.Current.Border;
            _preview.BackColor = back;
            _preview.ForeColor = fore;
            _preview.Text = _name.Text;
        }

        private string Snapshot()
        {
            return _name.Text + "|" + _image.SelectedId + "|" + _foreArgb + "|" + _backArgb + "|" + _note.Text;
        }

        private bool Dirty
        {
            get { return !_readOnly && Snapshot() != _original; }
        }

        private void DoSave()
        {
            if (_readOnly)
                return;
            _row.Name = _name.Text;
            _row.Note = _note.Text;
            _row.ImageId = _image.SelectedId;
            _row.ForeArgb = _foreArgb;
            _row.BackArgb = _backArgb;
            bool isNew = string.IsNullOrEmpty(_row.Id);
            string error;
            string id;
            try
            {
                id = _repo.Save(
                    _row,
                    AppSession.UserId ?? "admin",
                    out error,
                    savedId => AuditText.RoomTypeSavedEntries(_session.DatabasePath, _session, isNew, savedId, _row.Name));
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

        private void OnFormClosing(object sender, FormClosingEventArgs e)
        {
            if (DialogResult != DialogResult.OK && e.CloseReason == CloseReason.UserClosing && Dirty &&
                !Msg.Confirm(this, "Dữ liệu của bạn đã thay đổi, bạn có muốn hủy bỏ các thay đổi để thực hiện tiếp không?"))
                e.Cancel = true;
        }

        protected override void ApplyDialogTheme()
        {
            base.ApplyDialogTheme();
            _image.BackColor = Theme.ThemeManager.Current.Surface;
            _image.ForeColor = Theme.ThemeManager.Current.Text;
            ApplyColors();
        }
    }
}
