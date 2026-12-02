using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Controls;

namespace Kazuko_FnB.UI.Dialogs
{
    /// <summary>Phần tab "Các thuộc tính chung" của <see cref="ProductQuickAddDialog"/>.</summary>
    internal sealed partial class ProductQuickAddDialog
    {
        private readonly ThemedCheckBox _chkCommonGroup = new ThemedCheckBox { Text = "Nhóm mặt hàng" };
        private readonly LookupCombo _cboCommonGroup = new LookupCombo();

        private readonly ThemedCheckBox _chkCommonType = new ThemedCheckBox { Text = "Loại mặt hàng" };
        private readonly LookupCombo _cboCommonType = new LookupCombo();

        private readonly ThemedCheckBox _chkCommonUnit = new ThemedCheckBox { Text = "Đơn vị tính" };
        private readonly LookupCombo _cboCommonUnit = new LookupCombo();

        private readonly ThemedCheckBox _chkCommonBigUnit = new ThemedCheckBox { Text = "Đơn vị tính chẵn" };
        private readonly LookupCombo _cboCommonBigUnit = new LookupCombo();

        private readonly ThemedCheckBox _chkCommonSell = new ThemedCheckBox { Text = "Giá bán" };
        private readonly NumberBox _numCommonSell = new NumberBox();

        private readonly ThemedCheckBox _chkCommonBigSell = new ThemedCheckBox { Text = "Giá bán chẵn" };
        private readonly NumberBox _numCommonBigSell = new NumberBox();

        private readonly ThemedCheckBox _chkCommonQuyDoi = new ThemedCheckBox { Text = "Quy đổi" };
        private readonly NumberBox _numCommonQuyDoi = new NumberBox();

        private readonly ThemedCheckBox _chkCommonConsign = new ThemedCheckBox { Text = "Đối tác ký gửi" };
        private readonly LookupCombo _cboCommonConsign = new LookupCombo();

        private readonly ThemedCheckBox _chkCommonLocked = new ThemedCheckBox { Text = "Tạm khóa" };
        private readonly ComboBox _cboCommonLocked = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };

        private readonly ThemedCheckBox _chkCommonTimePrice = new ThemedCheckBox { Text = "Giá theo thời giá" };
        private readonly ComboBox _cboCommonTimePrice = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };

        private readonly ThemedCheckBox _chkCommonBuy = new ThemedCheckBox { Text = "Giá nhập" };
        private readonly NumberBox _numCommonBuy = new NumberBox();

        // Expose controls cho selftest thao tác sự kiện thật.
        internal CheckBox CommonGroupCheckForTest { get { return _chkCommonGroup; } }
        internal LookupCombo CommonGroupComboForTest { get { return _cboCommonGroup; } }
        internal CheckBox CommonTypeCheckForTest { get { return _chkCommonType; } }
        internal LookupCombo CommonTypeComboForTest { get { return _cboCommonType; } }
        internal CheckBox CommonUnitCheckForTest { get { return _chkCommonUnit; } }
        internal LookupCombo CommonUnitComboForTest { get { return _cboCommonUnit; } }
        internal CheckBox CommonBigUnitCheckForTest { get { return _chkCommonBigUnit; } }
        internal LookupCombo CommonBigUnitComboForTest { get { return _cboCommonBigUnit; } }
        internal CheckBox CommonQuyDoiCheckForTest { get { return _chkCommonQuyDoi; } }
        internal CheckBox CommonBigSellPriceCheckForTest { get { return _chkCommonBigSell; } }
        internal CheckBox CommonSellPriceCheckForTest { get { return _chkCommonSell; } }
        internal NumberBox CommonSellPriceBoxForTest { get { return _numCommonSell; } }
        internal CheckBox CommonBuyPriceCheckForTest { get { return _chkCommonBuy; } }
        internal NumberBox CommonBuyPriceBoxForTest { get { return _numCommonBuy; } }
        internal CheckBox CommonTempLockedCheckForTest { get { return _chkCommonLocked; } }
        internal ComboBox CommonTempLockedComboForTest { get { return _cboCommonLocked; } }
        internal CheckBox CommonPriceByTimeCheckForTest { get { return _chkCommonTimePrice; } }
        internal ComboBox CommonPriceByTimeComboForTest { get { return _cboCommonTimePrice; } }
        internal bool HasCommonBuyPriceControlForTest { get { return _chkCommonBuy.Parent != null; } }

        private void BuildCommonTab()
        {
            float s = Dpi;
            Font bodyFont = new Font(ThemeManager.BodyFontName, ThemeManager.BodyFontSize);

            var hint = new Label
            {
                Dock = DockStyle.Top,
                Height = (int)(26 * s),
                Text = "Tích ô để áp dụng giá trị chung cho các dòng để trống trường tương ứng trong file Excel.",
                TextAlign = ContentAlignment.MiddleLeft,
                Font = new Font(ThemeManager.BodyFontName, ThemeManager.SmallFontSize),
                Tag = "muted",
                AutoEllipsis = true
            };

            int rowCount = _canViewPrice ? 6 : 5;
            var grid = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                ColumnCount = 4,
                RowCount = rowCount + 1,
                Padding = new Padding((int)(4 * s), (int)(4 * s), (int)(4 * s), (int)(4 * s))
            };
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 152 * s));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 158 * s));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
            for (int r = 0; r < rowCount; r++)
                grid.RowStyles.Add(new RowStyle(SizeType.Absolute, 36 * s));
            grid.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

            ConfigureCommonNumber(_numCommonSell);
            ConfigureCommonNumber(_numCommonBigSell);
            ConfigureCommonNumber(_numCommonQuyDoi);
            ConfigureCommonNumber(_numCommonBuy);

            ConfigureBoolCombo(_cboCommonLocked);
            ConfigureBoolCombo(_cboCommonTimePrice);

            AddCommonPair(grid, 0, 0, _chkCommonGroup, _cboCommonGroup, bodyFont, true);
            AddCommonPair(grid, 2, 0, _chkCommonType, _cboCommonType, bodyFont, true);

            AddCommonPair(grid, 0, 1, _chkCommonUnit, _cboCommonUnit, bodyFont, true);
            AddCommonPair(grid, 2, 1, _chkCommonBigUnit, _cboCommonBigUnit, bodyFont, _useTwoUnits);

            AddCommonPair(grid, 0, 2, _chkCommonSell, _numCommonSell, bodyFont, true);
            AddCommonPair(grid, 2, 2, _chkCommonBigSell, _numCommonBigSell, bodyFont, _useTwoUnits);

            AddCommonPair(grid, 0, 3, _chkCommonQuyDoi, _numCommonQuyDoi, bodyFont, _useTwoUnits);
            AddCommonPair(grid, 2, 3, _chkCommonConsign, _cboCommonConsign, bodyFont, true);

            AddCommonPair(grid, 0, 4, _chkCommonLocked, _cboCommonLocked, bodyFont, true);
            AddCommonPair(grid, 2, 4, _chkCommonTimePrice, _cboCommonTimePrice, bodyFont, true);

            if (_canViewPrice)
                AddCommonPair(grid, 0, 5, _chkCommonBuy, _numCommonBuy, bodyFont, true);

            _tabCommon.Controls.Add(grid);
            _tabCommon.Controls.Add(hint);
        }

        private void AddCommonPair(TableLayoutPanel grid, int col, int row, ThemedCheckBox chk, Control editor, Font font, bool allowFeature)
        {
            float s = Dpi;
            chk.Font = font;
            chk.AutoSize = false;
            chk.Dock = DockStyle.Fill;
            chk.Enabled = allowFeature;
            chk.Margin = new Padding(col == 0 ? 0 : (int)(10 * s), (int)(3 * s), (int)(4 * s), (int)(3 * s));

            editor.Font = font;
            editor.Anchor = AnchorStyles.Left | AnchorStyles.Right;
            editor.Enabled = false;
            editor.Margin = new Padding(0, (int)(4 * s), (int)(4 * s), (int)(4 * s));

            chk.CheckedChanged += delegate
            {
                editor.Enabled = allowFeature && chk.Checked;
                OnCommonPropertyChanged();
            };

            var combo = editor as ComboBox;
            if (combo != null)
                combo.SelectedIndexChanged += delegate { OnCommonPropertyChanged(); };
            var num = editor as NumericUpDown;
            if (num != null)
                num.ValueChanged += delegate { OnCommonPropertyChanged(); };

            grid.Controls.Add(chk, col, row);
            grid.Controls.Add(editor, col + 1, row);
        }

        private static void ConfigureCommonNumber(NumberBox box)
        {
            box.Minimum = 0m;
            box.Maximum = 1000000000000m;
            box.DecimalPlaces = 2;
            box.ThousandsSeparator = true;
            box.Value = 0m;
        }

        private static void ConfigureBoolCombo(ComboBox cbo)
        {
            cbo.Items.Clear();
            cbo.Items.Add("Không");
            cbo.Items.Add("Có");
            cbo.SelectedIndex = 0;
        }

        private void PopulateCommonLookups()
        {
            _loadingUi = true;
            try
            {
                var groupItems = new List<LookupItem>();
                for (int i = 0; i < _snapshot.ActiveGroups.Count; i++)
                {
                    ProductGroupRow g = _snapshot.ActiveGroups[i];
                    groupItems.Add(new LookupItem { Id = g.Id, Name = g.Name });
                }
                _cboCommonGroup.SetItems(groupItems);

                var typeItems = new List<LookupItem>();
                for (int i = 0; i < _snapshot.ActiveTypes.Count; i++)
                {
                    ProductTypeInfo t = _snapshot.ActiveTypes[i];
                    typeItems.Add(new LookupItem { Id = t.Id, Name = t.Name });
                }
                _cboCommonType.SetItems(typeItems);

                _cboCommonUnit.SetItems(_snapshot.ActiveUnits);
                _cboCommonBigUnit.SetItems(_snapshot.ActiveUnits);
                _cboCommonConsign.SetItems(_snapshot.ActiveConsignments);
            }
            finally
            {
                _loadingUi = false;
            }
        }

        private void OnCommonPropertyChanged()
        {
            if (_loadingUi || _rawRows.Count == 0)
                return;
            RevalidateAndRender();
        }

        private ProductQuickAddCommonValues ReadCommonValues()
        {
            return new ProductQuickAddCommonValues
            {
                UseGroup = _chkCommonGroup.Checked && _cboCommonGroup.Selected != null,
                GroupId = _cboCommonGroup.SelectedId,
                GroupName = _cboCommonGroup.Selected == null ? null : _cboCommonGroup.Selected.Name,

                UseType = _chkCommonType.Checked && _cboCommonType.Selected != null,
                TypeId = _cboCommonType.SelectedId,
                TypeName = _cboCommonType.Selected == null ? null : _cboCommonType.Selected.Name,

                UseUnit = _chkCommonUnit.Checked && _cboCommonUnit.Selected != null,
                UnitId = _cboCommonUnit.SelectedId,
                UnitName = _cboCommonUnit.Selected == null ? null : _cboCommonUnit.Selected.Name,

                UseBigUnit = _useTwoUnits && _chkCommonBigUnit.Checked && _cboCommonBigUnit.Selected != null,
                BigUnitId = _cboCommonBigUnit.SelectedId,
                BigUnitName = _cboCommonBigUnit.Selected == null ? null : _cboCommonBigUnit.Selected.Name,

                UseQuyDoi = _useTwoUnits && _chkCommonQuyDoi.Checked,
                QuyDoi = _numCommonQuyDoi.Value,

                UseSellPrice = _chkCommonSell.Checked,
                SellPrice = _numCommonSell.Value,

                UseBuyPrice = _canViewPrice && _chkCommonBuy.Checked,
                BuyPrice = _canViewPrice ? _numCommonBuy.Value : 0m,

                UseBigSellPrice = _useTwoUnits && _chkCommonBigSell.Checked,
                BigSellPrice = _useTwoUnits ? _numCommonBigSell.Value : 0m,

                UseConsignment = _chkCommonConsign.Checked && _cboCommonConsign.Selected != null,
                ConsignmentId = _cboCommonConsign.SelectedId,
                ConsignmentName = _cboCommonConsign.Selected == null ? null : _cboCommonConsign.Selected.Name,

                UseTempLocked = _chkCommonLocked.Checked,
                TempLocked = _cboCommonLocked.SelectedIndex == 1,

                UsePriceByTime = _chkCommonTimePrice.Checked,
                PriceByTime = _cboCommonTimePrice.SelectedIndex == 1
            };
        }
    }
}
