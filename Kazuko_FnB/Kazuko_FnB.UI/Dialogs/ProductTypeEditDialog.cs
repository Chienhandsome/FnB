using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.UI.Controls;

namespace Kazuko_FnB.UI.Dialogs
{
    /// <summary>
    /// Thêm/Sửa loại mặt hàng (spec docs/specs/loai-mat-hang-khac.md §1, §2):
    /// Tên loại mặt hàng *, Ảnh (icon thư viện), 3 cờ Có bán hàng / Có tồn kho / Có định lượng.
    /// Thêm mới: 3 ô tick trống; loại có sẵn 0..7 sửa được tên và 3 cờ.
    /// </summary>
    internal sealed class ProductTypeEditDialog : ThemedDialog
    {
        private readonly UserSession _session;
        private readonly ProductTypeRepository _repo;
        private readonly ProductTypeRow _row;
        private readonly InputBox _name = new InputBox();
        private readonly ImageCombo _image = new ImageCombo();
        private readonly ThemedCheckBox _chkCanSell = new ThemedCheckBox { Text = "Có bán hàng" };
        private readonly ThemedCheckBox _chkHasStock = new ThemedCheckBox { Text = "Có tồn kho" };
        private readonly ThemedCheckBox _chkHasRecipe = new ThemedCheckBox { Text = "Có định lượng" };
        private readonly FlatButton _save;

        /// <summary>Id đã lưu (null nếu chưa lưu).</summary>
        public string SavedId { get; private set; }

        internal InputBox NameBoxForTest { get { return _name; } }
        internal ImageCombo ImageComboForTest { get { return _image; } }
        internal CheckBox CanSellCheckForTest { get { return _chkCanSell; } }
        internal CheckBox HasStockCheckForTest { get { return _chkHasStock; } }
        internal CheckBox HasRecipeCheckForTest { get { return _chkHasRecipe; } }
        internal FlatButton SaveButtonForTest { get { return _save; } }

        /// <param name="existing">null = thêm mới (3 cờ mặc định trống).</param>
        public ProductTypeEditDialog(UserSession session, ProductTypeRow existing)
            : base(existing == null ? "LOẠI MẶT HÀNG - THÊM MỚI" : "LOẠI MẶT HÀNG - SỬA", "Chỉnh sửa loại mặt hàng", 520, 310)
        {
            _session = session;
            _repo = new ProductTypeRepository(session.DatabasePath);
            _row = existing ?? new ProductTypeRow();
            float s = Dpi;

            FlatButton exit = AddButton("Đóng", null, delegate { Close(); });
            _save = AddButton("Lưu", "primary", delegate { DoSave(); });
            CancelButton = exit;
            AcceptButton = _save;

            int m = (int)(12 * s), labelW = (int)(136 * s), rowH = (int)(32 * s), gap = (int)(8 * s);
            int fieldX = m + labelW, fieldW = (int)(484 * s) - fieldX;
            int imgLabelW = (int)(38 * s), imgW = (int)(110 * s);
            int y = (int)(14 * s);

            AddLabel("Tên loại mặt hàng *", m, y, labelW, rowH);
            _name.SetBounds(fieldX, y, fieldW - imgLabelW - imgW - gap, rowH);
            AddLabel("Ảnh", _name.Right + gap, y, imgLabelW, rowH);
            _image.SetBounds(fieldX + fieldW - imgW, y, imgW, rowH);

            int chkY = y + rowH + (int)(12 * s);
            int chkH = (int)(26 * s);
            int chkPitch = (int)(30 * s);
            _chkCanSell.SetBounds(fieldX, chkY, fieldW, chkH);
            _chkHasStock.SetBounds(fieldX, chkY + chkPitch, fieldW, chkH);
            _chkHasRecipe.SetBounds(fieldX, chkY + chkPitch * 2, fieldW, chkH);

            _name.Inner.MaxLength = 255;
            _name.TabIndex = 0;
            _image.TabIndex = 1;
            _chkCanSell.TabIndex = 2;
            _chkHasStock.TabIndex = 3;
            _chkHasRecipe.TabIndex = 4;

            Body.Controls.Add(_name);
            Body.Controls.Add(_image);
            Body.Controls.Add(_chkCanSell);
            Body.Controls.Add(_chkHasStock);
            Body.Controls.Add(_chkHasRecipe);

            try
            {
                _image.Load(new ImageRepository(session.DatabasePath).LoadAll(), (int)(20 * s));
            }
            catch (DataAccessException)
            {
                // Không tải được thư viện ảnh: vẫn cho nhập các ô khác.
            }

            _name.Text = _row.Name ?? "";
            _image.SelectedId = _row.ImageId;
            _chkCanSell.Checked = _row.CanSell;
            _chkHasStock.Checked = _row.HasStock;
            _chkHasRecipe.Checked = _row.HasRecipe;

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
            _row.ImageId = _image.SelectedId;
            _row.CanSell = _chkCanSell.Checked;
            _row.HasStock = _chkHasStock.Checked;
            _row.HasRecipe = _chkHasRecipe.Checked;
            bool isNew = string.IsNullOrEmpty(_row.Id);
            string error;
            string id;
            try
            {
                id = _repo.Save(
                    _row,
                    AppSession.UserId ?? "admin",
                    out error,
                    savedId => AuditText.ProductTypeSavedEntries(_session.DatabasePath, _session, isNew, savedId, _row.Name));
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
            RaiseSaved();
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
