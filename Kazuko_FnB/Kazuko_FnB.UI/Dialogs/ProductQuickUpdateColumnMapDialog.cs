using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.UI.Controls;

namespace Kazuko_FnB.UI.Dialogs
{
    /// <summary>
    /// Hộp gán cột Excel cho chức năng Cập nhật nhanh mặt hàng (docs/specs/cap-nhat-nhanh-va-dinh-luong.md §2):
    /// cột khóa "Tên mặt hàng" bắt buộc, các trường còn lại tùy chọn (ẩn Giá nhập/Giá vốn khi không có quyền Xem giá nhập).
    /// </summary>
    internal sealed class ProductQuickUpdateColumnMapDialog : ThemedDialog
    {
        private readonly List<ProductQuickUpdateFieldSpec> _fields;
        private readonly Dictionary<ProductQuickUpdateField, ComboBox> _combos = new Dictionary<ProductQuickUpdateField, ComboBox>();

        internal Dictionary<ProductQuickUpdateField, int> ColumnMap { get; private set; }
        internal bool SuppressPopup { get; set; }

        internal ProductQuickUpdateColumnMapDialog(IList<string> headers, bool canViewBuyPrice)
            : base("Chọn cột dữ liệu Excel", "Gán cột Tên mặt hàng (bắt buộc) và các trường cần cập nhật", 540, 520)
        {
            _fields = ProductQuickUpdateSchema.GetAllFields(canViewBuyPrice);
            ColumnMap = new Dictionary<ProductQuickUpdateField, int>();
            Dictionary<ProductQuickUpdateField, int> auto = ProductQuickUpdateSchema.AutoDetectColumns(headers, canViewBuyPrice);

            float s = Dpi;
            Body.Padding = new Padding((int)(14 * s), (int)(10 * s), (int)(14 * s), (int)(8 * s));

            var scroll = new Panel { Dock = DockStyle.Fill, AutoScroll = true };
            var table = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                ColumnCount = 2,
                RowCount = _fields.Count,
                Padding = new Padding(0, 0, (int)(12 * s), 0)
            };
            table.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 180f * s));
            table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));

            for (int i = 0; i < _fields.Count; i++)
            {
                ProductQuickUpdateFieldSpec spec = _fields[i];
                table.RowStyles.Add(new RowStyle(SizeType.Absolute, 32f * s));

                var lbl = new Label
                {
                    Text = spec.IsKey ? spec.DisplayName + " *" : spec.DisplayName,
                    Dock = DockStyle.Fill,
                    TextAlign = ContentAlignment.MiddleLeft
                };
                var cmb = new ComboBox
                {
                    Dock = DockStyle.Fill,
                    DropDownStyle = ComboBoxStyle.DropDownList
                };
                cmb.Items.Add(spec.IsKey ? "(Chưa chọn)" : "(Không cập nhật)");
                if (headers != null)
                {
                    for (int h = 0; h < headers.Count; h++)
                        cmb.Items.Add(RecipeImportService.ExcelColumnName(h) + " - " + headers[h]);
                }
                int detected;
                if (auto.TryGetValue(spec.Field, out detected) && detected >= 0 && detected + 1 < cmb.Items.Count)
                    cmb.SelectedIndex = detected + 1;
                else
                    cmb.SelectedIndex = 0;

                _combos[spec.Field] = cmb;
                table.Controls.Add(lbl, 0, i);
                table.Controls.Add(cmb, 1, i);
            }

            scroll.Controls.Add(table);
            Body.Controls.Add(scroll);

            CancelButton = AddButton("Hủy bỏ", null, delegate { DialogResult = DialogResult.Cancel; Close(); });
            FlatButton ok = AddButton("Đồng ý", "primary", delegate { OnAccept(); });
            AcceptButton = ok;

            ApplyDialogTheme();
        }

        private void OnAccept()
        {
            ComboBox nameCombo;
            if (!_combos.TryGetValue(ProductQuickUpdateField.Name, out nameCombo) || nameCombo.SelectedIndex <= 0)
            {
                if (!SuppressPopup)
                    Msg.Warning(this, ProductQuickUpdateText.RequiredEmpty("Tên mặt hàng"));
                return;
            }

            var result = new Dictionary<ProductQuickUpdateField, int>();
            foreach (KeyValuePair<ProductQuickUpdateField, ComboBox> kv in _combos)
            {
                if (kv.Value.SelectedIndex > 0)
                    result[kv.Key] = kv.Value.SelectedIndex - 1;
            }
            ColumnMap = result;
            DialogResult = DialogResult.OK;
            Close();
        }
    }
}
