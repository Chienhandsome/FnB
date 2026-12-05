using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Controls;

namespace Kazuko_FnB.UI.Dialogs
{
    /// <summary>
    /// Hộp thoại "Cập nhật nhanh mặt hàng từ Excel" (docs/specs/cap-nhat-nhanh-va-dinh-luong.md §2):
    /// chọn file Excel & gán cột, xem/lọc lỗi trên lưới, tùy chọn thuộc tính chung (mặc định không tích),
    /// xóa dữ liệu / xóa dữ liệu lỗi và cập nhật có chọn lọc trong một transaction.
    /// </summary>
    internal sealed partial class ProductQuickUpdateDialog : ThemedDialog
    {
        private sealed class CommonPropEditor
        {
            public ThemedCheckBox Check;
            public Control Input;
        }

        private readonly UserSession _session;
        private readonly ProductQuickUpdateService _service;
        private readonly bool _canViewBuyPrice;
        private readonly bool _useTwoUnits;
        private ProductQuickUpdateContext _context;

        private readonly FlatButton _btnChooseExcel = new FlatButton { Text = "Chọn file Excel" };
        private readonly FlatButton _btnClearData = new FlatButton { Text = "Xóa dữ liệu", Tag = "danger" };
        private readonly FlatButton _btnRemoveErrors = new FlatButton { Text = "Xóa dữ liệu lỗi", Tag = "danger" };
        private readonly Label _lblSummary = new Label { AutoSize = false, TextAlign = ContentAlignment.MiddleRight };

        private readonly SplitContainer _split = new SplitContainer { Dock = DockStyle.Fill, Orientation = Orientation.Vertical };
        private readonly DataGridView _grid = new DataGridView { Dock = DockStyle.Fill };
        private readonly ThemedGroupBox _grpCommon = new ThemedGroupBox { Text = "Thuộc tính chung (chỉ áp các mục tự tích)", Dock = DockStyle.Fill, TabStop = false };
        private readonly Dictionary<ProductQuickUpdateField, CommonPropEditor> _commonEditors =
            new Dictionary<ProductQuickUpdateField, CommonPropEditor>();

        private readonly FlatButton _btnAccept;
        private readonly Font _gridFont;
        private readonly Font _headerFont;
        private readonly Font _smallFont;

        private List<ProductQuickUpdateField> _mappedFields = new List<ProductQuickUpdateField>();
        private List<ProductQuickUpdateRow> _rows = new List<ProductQuickUpdateRow>();
        private ProductQuickUpdateValidationResult _validation = new ProductQuickUpdateValidationResult();

        internal bool SuppressPopup { get; set; }
        internal int FaultAfterRowIndexForTest { get; set; }
        internal Func<string, bool> ConfirmSaveOverrideForTest { get; set; }
        internal ProductQuickUpdateSaveResult SaveResult { get; private set; }
        internal ProductQuickUpdateValidationResult LastValidationForTest { get { return _validation; } }
        internal string LastMessageForTest { get; private set; }
        internal DataGridView GridForTest { get { return _grid; } }
        internal FlatButton AcceptButtonForTest { get { return _btnAccept; } }
        internal FlatButton ClearDataButtonForTest { get { return _btnClearData; } }
        internal FlatButton RemoveErrorsButtonForTest { get { return _btnRemoveErrors; } }

        internal ProductQuickUpdateDialog(UserSession session)
            : base(ProductQuickUpdateText.DialogTitle, "Chỉ cập nhật các cột đã gán từ Excel (ô trống giữ nguyên giá trị cũ) và thuộc tính chung tự tích", 1080, 640)
        {
            if (session == null || string.IsNullOrEmpty(session.DatabasePath))
                throw new ArgumentException("Chưa có phiên cơ sở dữ liệu.", "session");

            _session = session;
            _service = new ProductQuickUpdateService(session.DatabasePath);
            _canViewBuyPrice = ProductQuickUpdateService.CanViewBuyPrice(session);
            _useTwoUnits = SystemConfig.SuDung2DonViTinh;
            FaultAfterRowIndexForTest = -1;

            float s = Dpi;
            FormBorderStyle = FormBorderStyle.Sizable;
            MaximizeBox = true;
            MinimumSize = new Size((int)(860 * s), (int)(500 * s));
            Body.Padding = new Padding((int)(12 * s), (int)(8 * s), (int)(12 * s), (int)(6 * s));

            _gridFont = new Font(ThemeManager.BodyFontName, ThemeManager.BodyFontSize);
            _headerFont = new Font(ThemeManager.HeadingFontName, ThemeManager.BodyFontSize);
            _smallFont = new Font(ThemeManager.BodyFontName, ThemeManager.SmallFontSize);

            _context = _service.LoadContext();

            BuildToolbar(s);
            BuildGrid(s);
            BuildCommonPropsPanel(s);

            _split.SplitterWidth = Math.Max(5, (int)(6 * s));
            _split.Panel1.Controls.Add(_grid);
            _split.Panel2.Controls.Add(_grpCommon);
            Body.Controls.Add(_split);
            _split.BringToFront();

            CancelButton = AddButton("Hủy bỏ", null, delegate { DialogResult = DialogResult.Cancel; Close(); });
            _btnAccept = AddButton("Chấp nhận", "primary", delegate { OnAcceptClick(); });
            AcceptButton = _btnAccept;

            Load += delegate
            {
                Bounds = FitInto(Bounds, Screen.FromPoint(Cursor.Position).WorkingArea);
                PlaceSplit();
            };

            RebuildGridColumns();
            RevalidateAndRender();
            ApplyDialogTheme();
        }

        // Đặt bề rộng tối thiểu của hai khung sau khi đã có kích thước thật: đặt trong constructor thì
        // SplitContainer còn rộng mặc định 150 và ném InvalidOperationException, hộp không mở được.
        private void PlaceSplit()
        {
            float s = Dpi;
            int min1 = (int)(440 * s);
            int min2 = (int)(260 * s);
            int max = _split.Width - min2 - _split.SplitterWidth;
            if (max < min1)
                return;
            _split.SplitterDistance = Math.Max(min1, Math.Min(max, _split.Width - (int)(320 * s)));
            _split.Panel1MinSize = min1;
            _split.Panel2MinSize = min2;
        }

        /// <summary>Hộp lớn hơn vùng làm việc (vd. 1366×768 ở 125%) thì thu cho vừa và canh giữa chiều đó.</summary>
        internal static Rectangle FitInto(Rectangle bounds, Rectangle area)
        {
            if (bounds.Width > area.Width)
            {
                bounds.Width = area.Width;
                bounds.X = area.X;
            }
            if (bounds.Height > area.Height)
            {
                bounds.Height = area.Height;
                bounds.Y = area.Y;
            }
            return bounds;
        }

        private void BuildToolbar(float s)
        {
            var bar = new Panel { Dock = DockStyle.Top, Height = (int)(36 * s) };
            _btnChooseExcel.SetBounds(0, (int)(3 * s), (int)(130 * s), (int)(28 * s));
            _btnClearData.SetBounds(_btnChooseExcel.Right + (int)(8 * s), (int)(3 * s), (int)(110 * s), (int)(28 * s));
            _btnRemoveErrors.SetBounds(_btnClearData.Right + (int)(8 * s), (int)(3 * s), (int)(130 * s), (int)(28 * s));
            _lblSummary.SetBounds(_btnRemoveErrors.Right + (int)(10 * s), (int)(3 * s), (int)(420 * s), (int)(28 * s));
            _lblSummary.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            _lblSummary.Font = _smallFont;

            _btnChooseExcel.Click += delegate { OnChooseExcelClick(); };
            _btnClearData.Click += delegate { OnClearDataClick(); };
            _btnRemoveErrors.Click += delegate { OnRemoveErrorsClick(); };

            bar.Controls.Add(_btnChooseExcel);
            bar.Controls.Add(_btnClearData);
            bar.Controls.Add(_btnRemoveErrors);
            bar.Controls.Add(_lblSummary);
            Body.Controls.Add(bar);
        }

        private void BuildGrid(float s)
        {
            _grid.ReadOnly = true;
            _grid.AllowUserToAddRows = false;
            _grid.AllowUserToDeleteRows = false;
            _grid.AllowUserToResizeRows = false;
            _grid.RowHeadersVisible = false;
            _grid.AutoGenerateColumns = false;
            _grid.MultiSelect = false;
            _grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            _grid.Font = _gridFont;
            _grid.ColumnHeadersDefaultCellStyle.Font = _headerFont;
            _grid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            _grid.ColumnHeadersHeight = (int)(34 * s);
            _grid.RowTemplate.Height = (int)(30 * s);
        }

        private void BuildCommonPropsPanel(float s)
        {
            var scroll = new Panel { Dock = DockStyle.Fill, AutoScroll = true, Padding = new Padding((int)(6 * s)) };
            List<ProductQuickUpdateFieldSpec> specs = ProductQuickUpdateSchema.GetSelectableFields(_canViewBuyPrice);

            var table = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                ColumnCount = 2,
                RowCount = specs.Count,
                Padding = new Padding(0, 0, (int)(8 * s), 0)
            };
            table.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 140f * s));
            table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));

            for (int i = 0; i < specs.Count; i++)
            {
                ProductQuickUpdateFieldSpec spec = specs[i];
                table.RowStyles.Add(new RowStyle(SizeType.Absolute, 32f * s));

                // Mặc định KHÔNG tích bất kỳ thuộc tính chung nào (spec §2).
                var chk = new ThemedCheckBox
                {
                    Text = spec.DisplayName,
                    Checked = false,
                    Dock = DockStyle.Fill
                };
                Control input = CreateCommonInput(spec);
                input.Enabled = false;
                input.Dock = DockStyle.Fill;

                chk.CheckedChanged += delegate
                {
                    input.Enabled = chk.Checked;
                    RevalidateAndRender();
                };
                HookCommonInputChanged(input);

                _commonEditors[spec.Field] = new CommonPropEditor { Check = chk, Input = input };
                table.Controls.Add(chk, 0, i);
                table.Controls.Add(input, 1, i);
            }

            scroll.Controls.Add(table);
            _grpCommon.Controls.Add(scroll);
        }

        private Control CreateCommonInput(ProductQuickUpdateFieldSpec spec)
        {
            switch (spec.Kind)
            {
                case ProductQuickUpdateFieldKind.Lookup:
                    var combo = new LookupCombo();
                    if (spec.Field == ProductQuickUpdateField.Group)
                        combo.SetItems(_context.ActiveGroups);
                    else if (spec.Field == ProductQuickUpdateField.Type)
                    {
                        var typeItems = new List<LookupItem>();
                        for (int i = 0; i < _context.ActiveTypes.Count; i++)
                        {
                            if (ProductRules.CanCreateType(_context.ActiveTypes[i].Id))
                                typeItems.Add(new LookupItem { Id = _context.ActiveTypes[i].Id, Name = _context.ActiveTypes[i].Name });
                        }
                        combo.SetItems(typeItems);
                    }
                    else
                        combo.SetItems(_context.ActiveUnits);
                    return combo;

                case ProductQuickUpdateFieldKind.Money:
                case ProductQuickUpdateFieldKind.Quantity:
                    return new NumberBox
                    {
                        Minimum = 0m,
                        Maximum = 1000000000000m,
                        DecimalPlaces = spec.Kind == ProductQuickUpdateFieldKind.Money ? 0 : 4,
                        ThousandsSeparator = true
                    };

                case ProductQuickUpdateFieldKind.Bool:
                    return new ThemedCheckBox { Text = "Bật", Checked = false };

                default:
                    return new TextBox { MaxLength = 255 };
            }
        }

        private void HookCommonInputChanged(Control input)
        {
            var combo = input as LookupCombo;
            if (combo != null)
            {
                combo.SelectedIndexChanged += delegate { RevalidateAndRender(); };
                return;
            }
            var num = input as NumberBox;
            if (num != null)
            {
                num.ValueChanged += delegate { RevalidateAndRender(); };
                return;
            }
            var chk = input as ThemedCheckBox;
            if (chk != null)
            {
                chk.CheckedChanged += delegate { RevalidateAndRender(); };
                return;
            }
            var txt = input as TextBox;
            if (txt != null)
                txt.TextChanged += delegate { RevalidateAndRender(); };
        }

        protected override void ApplyDialogTheme()
        {
            base.ApplyDialogTheme();
            ThemeTokens t = ThemeManager.Current;
            _lblSummary.ForeColor = t.TextMuted;
            _split.BackColor = Draw.StrongBorder(t);
            ThemeApplier.ApplyGrid(_grid, t);
            ReapplyRowErrorColors();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _gridFont.Dispose();
                _headerFont.Dispose();
                _smallFont.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
