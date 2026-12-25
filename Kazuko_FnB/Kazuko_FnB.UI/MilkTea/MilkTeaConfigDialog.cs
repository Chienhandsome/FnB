using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services.MilkTea;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Controls;
using Kazuko_FnB.UI.Dialogs;

namespace Kazuko_FnB.UI.MilkTea
{
    /// <summary>
    /// Màn khai báo "Món trà sữa" (docs/specs/kivaro-tra-sua/giao-dien.md §4):
    /// danh sách món gốc bên trái, chi tiết bên phải (Size, Lựa chọn, Topping),
    /// hai nút phụ "Các mức đường, đá" và "Danh sách topping", nút "Chép cách khai báo sang món khác".
    /// Quyền dùng đúng quyền của Danh mục mặt hàng. Phần xử lý sự kiện nằm ở MilkTeaConfigDialog.Actions.cs.
    /// </summary>
    internal sealed partial class MilkTeaConfigDialog : ThemedDialog
    {
        private readonly UserSession _session;
        private readonly MilkTeaService _service;
        private readonly bool _canAdd;
        private readonly bool _canEdit;
        private readonly bool _canRemove;

        private readonly Font _bodyFont;
        private readonly Font _boldFont;
        private readonly Font _smallFont;

        private readonly FlowLayoutPanel _topBar = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false
        };
        private readonly SplitContainer _split = new SplitContainer { Dock = DockStyle.Fill };
        private readonly SplitContainer _rightSplit = new SplitContainer
        {
            Dock = DockStyle.Fill,
            Orientation = Orientation.Horizontal
        };

        private readonly DataGridView _gridProducts = new DataGridView { Dock = DockStyle.Fill };
        private readonly InputBox _txtName = new InputBox { Placeholder = "VD: Trà sữa truyền thống..." };
        private readonly ThemedCheckBox _chkActive = new ThemedCheckBox { Text = "Đang dùng", AutoSize = false };
        private readonly ThemedCheckBox _chkSugar = new ThemedCheckBox { Text = "Đường", AutoSize = false };
        private readonly ThemedCheckBox _chkIce = new ThemedCheckBox { Text = "Đá", AutoSize = false };

        private readonly DataGridView _gridSizes = new DataGridView { Dock = DockStyle.Fill };
        private readonly Label _lblRecipeWarn = new Label
        {
            Dock = DockStyle.Bottom,
            AutoSize = false,
            UseMnemonic = false,
            TextAlign = ContentAlignment.MiddleLeft,
            Visible = false
        };
        private readonly DataGridView _gridToppings = new DataGridView { Dock = DockStyle.Fill };

        private FlatButton _btnOptions;
        private FlatButton _btnToppings;
        private FlatButton _btnCopy;
        private FlatButton _btnAddProd;
        private FlatButton _btnDelProd;
        private FlatButton _btnUpProd;
        private FlatButton _btnDownProd;
        private FlatButton _btnAddSize;
        private FlatButton _btnDelSize;
        private FlatButton _btnUpSize;
        private FlatButton _btnDownSize;
        private FlatButton _btnTopAll;
        private FlatButton _btnTopNone;
        private FlatButton _btnSave;
        private FlatButton _btnClose;

        private List<MilkTeaProduct> _products = new List<MilkTeaProduct>();
        private List<MilkTeaTopping> _allToppings = new List<MilkTeaTopping>();
        private List<MilkTeaSize> _editSizes = new List<MilkTeaSize>();
        private string _editingProductId;
        private bool _isNewDraft;
        private bool _bindingUi;

        internal DataGridView ProductsGridForTest { get { return _gridProducts; } }
        internal DataGridView SizesGridForTest { get { return _gridSizes; } }
        internal DataGridView ToppingsGridForTest { get { return _gridToppings; } }
        internal InputBox NameBoxForTest { get { return _txtName; } }
        internal Label RecipeWarningLabelForTest { get { return _lblRecipeWarn; } }
        internal FlatButton SaveButtonForTest { get { return _btnSave; } }

        public MilkTeaConfigDialog(UserSession session)
            : this(session, new MilkTeaService(session != null ? session.DatabasePath : ""))
        {
        }

        internal MilkTeaConfigDialog(UserSession session, MilkTeaService service)
            : base("MÓN TRÀ SỮA", "Khai báo món gốc, size, lựa chọn đường/đá và topping", 940, 556)
        {
            if (session == null)
                throw new ArgumentNullException("session");
            _session = session;
            _service = service ?? new MilkTeaService(session.DatabasePath);
            _canAdd = MilkTeaService.CanAdd(session);
            _canEdit = MilkTeaService.CanEdit(session);
            _canRemove = MilkTeaService.CanRemove(session);

            _bodyFont = AppFonts.Body(ThemeManager.BodyFontSize);
            _boldFont = AppFonts.Bold(ThemeManager.BodyFontSize);
            _smallFont = AppFonts.Body(ThemeManager.SmallFontSize);

            AllowResize = true;
            _btnClose = AddButton("Đóng", null, delegate { DialogResult = DialogResult.Cancel; Close(); });
            _btnSave = AddButton("Lưu", "primary", delegate { SaveCurrentProduct(); });
            CancelButton = _btnClose;
            AcceptButton = _btnSave;

            BuildLayout();
            Load += OnDialogLoad;
            ReloadAll(null);
            ApplyDialogTheme();
        }

        private void OnDialogLoad(object sender, EventArgs e)
        {
            // Không đặt Panel1MinSize/Panel2MinSize trong constructor (winforms.md: SplitContainer ném lỗi trước khi có kích thước).
            float s = Dpi;
            if (_split.Width > (int)Math.Round(520 * s))
            {
                _split.SplitterDistance = (int)Math.Round(290 * s);
                _split.Panel1MinSize = (int)Math.Round(220 * s);
                _split.Panel2MinSize = (int)Math.Round(300 * s);
            }
            if (_rightSplit.Height > (int)Math.Round(240 * s))
            {
                _rightSplit.SplitterDistance = (int)Math.Round(_rightSplit.Height * 0.54);
                _rightSplit.Panel1MinSize = (int)Math.Round(110 * s);
                _rightSplit.Panel2MinSize = (int)Math.Round(100 * s);
            }
        }

        private void BuildLayout()
        {
            float s = Dpi;
            _topBar.Height = (int)Math.Round(40 * s);
            _topBar.Padding = new Padding(0, 0, 0, (int)Math.Round(6 * s));

            _btnOptions = MakeToolbarButton("Các mức đường, đá", null, s, delegate { OpenOptionsDialog(); });
            _btnToppings = MakeToolbarButton("Danh sách topping", null, s, delegate { OpenToppingsDialog(); });
            _btnCopy = MakeToolbarButton("Chép cách khai báo sang món khác", null, s, delegate { OpenCopyConfigDialog(); });
            _topBar.Controls.AddRange(new Control[] { _btnOptions, _btnToppings, _btnCopy });

            _split.SplitterWidth = (int)Math.Round(8 * s);
            BuildLeftPanel(s);
            BuildRightPanel(s);

            Body.Controls.Add(_split);
            Body.Controls.Add(_topBar);
            _split.BringToFront();
        }

        private void BuildLeftPanel(float s)
        {
            var hdr = new Label
            {
                Text = "Danh sách món gốc",
                Dock = DockStyle.Top,
                Height = (int)Math.Round(26 * s),
                Font = _boldFont,
                TextAlign = ContentAlignment.MiddleLeft,
                UseMnemonic = false
            };

            var bar = new FlowLayoutPanel
            {
                Dock = DockStyle.Bottom,
                Height = (int)Math.Round(38 * s),
                Padding = new Padding(0, (int)Math.Round(6 * s), 0, 0),
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false
            };
            _btnAddProd = MakeSmallButton("Thêm", "add", s, delegate { StartNewProduct(); });
            _btnDelProd = MakeSmallButton("Xóa", "danger", s, delegate { DeleteSelectedProduct(); });
            _btnUpProd = MakeSmallButton("Lên", null, s, delegate { MoveSelectedProduct(-1); });
            _btnDownProd = MakeSmallButton("Xuống", null, s, delegate { MoveSelectedProduct(1); });
            bar.Controls.AddRange(new Control[] { _btnAddProd, _btnDelProd, _btnUpProd, _btnDownProd });

            ConfigureBaseGrid(_gridProducts, s, readOnly: true);
            _gridProducts.SelectionChanged += delegate
            {
                if (!_bindingUi)
                    BindSelectedProduct();
            };
            _gridProducts.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "colProdName",
                HeaderText = "Tên món gốc",
                AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill,
                SortMode = DataGridViewColumnSortMode.NotSortable
            });
            var colSzCount = new DataGridViewTextBoxColumn
            {
                Name = "colProdSizes",
                HeaderText = "Size",
                Width = (int)Math.Round(46 * s),
                SortMode = DataGridViewColumnSortMode.NotSortable
            };
            colSzCount.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            _gridProducts.Columns.Add(colSzCount);

            _split.Panel1.Controls.Add(_gridProducts);
            _split.Panel1.Controls.Add(bar);
            _split.Panel1.Controls.Add(hdr);
            _gridProducts.BringToFront();
        }

        private void BuildRightPanel(float s)
        {
            var nameBar = new Panel
            {
                Dock = DockStyle.Top,
                Height = (int)Math.Round(38 * s),
                Padding = new Padding(0, 0, 0, (int)Math.Round(6 * s))
            };
            var lblName = new Label
            {
                Text = "Tên món gốc *",
                Dock = DockStyle.Left,
                Width = (int)Math.Round(102 * s),
                Font = _bodyFont,
                TextAlign = ContentAlignment.MiddleLeft,
                UseMnemonic = false
            };
            _chkActive.Dock = DockStyle.Right;
            _chkActive.Width = (int)Math.Round(102 * s);
            _chkActive.Font = _bodyFont;
            _txtName.Dock = DockStyle.Fill;
            _txtName.Inner.Font = _bodyFont;
            _txtName.Inner.MaxLength = 200;
            nameBar.Controls.Add(_txtName);
            nameBar.Controls.Add(_chkActive);
            nameBar.Controls.Add(lblName);
            _txtName.BringToFront();

            var optBar = new Panel
            {
                Dock = DockStyle.Top,
                Height = (int)Math.Round(30 * s),
                Padding = new Padding(0, 0, 0, (int)Math.Round(4 * s))
            };
            var lblOpt = new Label
            {
                Text = "Lựa chọn:",
                Dock = DockStyle.Left,
                Width = (int)Math.Round(102 * s),
                Font = _bodyFont,
                TextAlign = ContentAlignment.MiddleLeft,
                UseMnemonic = false
            };
            _chkSugar.Dock = DockStyle.Left;
            _chkSugar.Width = (int)Math.Round(96 * s);
            _chkSugar.Font = _bodyFont;
            _chkIce.Dock = DockStyle.Left;
            _chkIce.Width = (int)Math.Round(96 * s);
            _chkIce.Font = _bodyFont;
            optBar.Controls.Add(_chkIce);
            optBar.Controls.Add(_chkSugar);
            optBar.Controls.Add(lblOpt);

            _rightSplit.SplitterWidth = (int)Math.Round(6 * s);
            BuildSizeSection(s);
            BuildToppingSection(s);

            _split.Panel2.Controls.Add(_rightSplit);
            _split.Panel2.Controls.Add(optBar);
            _split.Panel2.Controls.Add(nameBar);
            _rightSplit.BringToFront();
        }

        private void BuildSizeSection(float s)
        {
            var top = new Panel { Dock = DockStyle.Top, Height = (int)Math.Round(34 * s) };
            var lbl = new Label
            {
                Text = "Size",
                Dock = DockStyle.Left,
                Width = (int)Math.Round(56 * s),
                Font = _boldFont,
                TextAlign = ContentAlignment.MiddleLeft,
                UseMnemonic = false
            };
            var bar = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                Padding = new Padding(0, (int)Math.Round(2 * s), 0, 0)
            };
            _btnAddSize = MakeSmallButton("Thêm size", "add", s, delegate { AddSizeRow(); });
            _btnDelSize = MakeSmallButton("Xóa size", "danger", s, delegate { DeleteSelectedSize(); });
            _btnUpSize = MakeSmallButton("Lên", null, s, delegate { MoveSelectedSize(-1); });
            _btnDownSize = MakeSmallButton("Xuống", null, s, delegate { MoveSelectedSize(1); });
            bar.Controls.AddRange(new Control[] { _btnAddSize, _btnDelSize, _btnUpSize, _btnDownSize });
            top.Controls.Add(bar);
            top.Controls.Add(lbl);
            bar.BringToFront();

            _lblRecipeWarn.Height = (int)Math.Round(22 * s);
            _lblRecipeWarn.Font = _smallFont;
            _lblRecipeWarn.Text = MilkTeaConstants.MissingRecipeWarning;

            ConfigureBaseGrid(_gridSizes, s, readOnly: false);
            _gridSizes.CurrentCellDirtyStateChanged += delegate
            {
                if (_gridSizes.IsCurrentCellDirty && _gridSizes.CurrentCell is DataGridViewCheckBoxCell)
                    _gridSizes.CommitEdit(DataGridViewDataErrorContexts.Commit);
            };
            _gridSizes.CellValueChanged += OnSizeGridValueChanged;

            _gridSizes.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "colSizeName",
                HeaderText = "Tên size",
                Width = (int)Math.Round(76 * s),
                MaxInputLength = 100,
                SortMode = DataGridViewColumnSortMode.NotSortable
            });
            _gridSizes.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "colSizeItem",
                HeaderText = "Mặt hàng",
                ReadOnly = true,
                AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill,
                SortMode = DataGridViewColumnSortMode.NotSortable
            });
            var colPrice = new DataGridViewTextBoxColumn
            {
                Name = "colSizePrice",
                HeaderText = "Giá bán",
                ReadOnly = true,
                Width = (int)Math.Round(86 * s),
                SortMode = DataGridViewColumnSortMode.NotSortable
            };
            colPrice.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            _gridSizes.Columns.Add(colPrice);
            _gridSizes.Columns.Add(new DataGridViewCheckBoxColumn
            {
                Name = "colSizeDefault",
                HeaderText = "Mặc định",
                Width = (int)Math.Round(74 * s),
                SortMode = DataGridViewColumnSortMode.NotSortable
            });
            var colRecipe = new DataGridViewTextBoxColumn
            {
                Name = "colSizeRecipe",
                HeaderText = "Định lượng",
                ReadOnly = true,
                Width = (int)Math.Round(84 * s),
                SortMode = DataGridViewColumnSortMode.NotSortable
            };
            colRecipe.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
            _gridSizes.Columns.Add(colRecipe);

            _rightSplit.Panel1.Controls.Add(_gridSizes);
            _rightSplit.Panel1.Controls.Add(_lblRecipeWarn);
            _rightSplit.Panel1.Controls.Add(top);
            _gridSizes.BringToFront();
        }

        private void ConfigureBaseGrid(DataGridView grid, float s, bool readOnly)
        {
            grid.ReadOnly = readOnly;
            grid.AllowUserToAddRows = false;
            grid.AllowUserToDeleteRows = false;
            grid.AllowUserToResizeRows = false;
            grid.MultiSelect = false;
            grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            grid.RowHeadersVisible = false;
            grid.AutoGenerateColumns = false;
            grid.Font = _bodyFont;
            grid.RowTemplate.Height = Math.Max((int)Math.Round(28 * s), 26);
            grid.ColumnHeadersHeight = (int)Math.Round(30 * s);
            grid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            grid.DataError += delegate (object sender, DataGridViewDataErrorEventArgs e) { e.ThrowException = false; };
        }

        private FlatButton MakeToolbarButton(string text, string tag, float s, EventHandler onClick)
        {
            int w = Math.Max((int)Math.Round(96 * s), TextRenderer.MeasureText(text, _bodyFont).Width + (int)Math.Round(24 * s));
            var btn = new FlatButton
            {
                Text = text,
                Tag = tag,
                Size = new Size(w, (int)Math.Round(32 * s)),
                Margin = new Padding(0, 0, (int)Math.Round(6 * s), 0),
                Radius = (int)Math.Round(6 * s)
            };
            btn.Click += onClick;
            return btn;
        }

        private FlatButton MakeSmallButton(string text, string tag, float s, EventHandler onClick)
        {
            int w = Math.Max((int)Math.Round(54 * s), TextRenderer.MeasureText(text, _smallFont).Width + (int)Math.Round(20 * s));
            var btn = new FlatButton
            {
                Text = text,
                Tag = tag,
                Font = _smallFont,
                Size = new Size(w, (int)Math.Round(28 * s)),
                Margin = new Padding(0, 0, (int)Math.Round(5 * s), 0),
                Radius = (int)Math.Round(5 * s)
            };
            btn.Click += onClick;
            return btn;
        }

        protected override void ApplyDialogTheme()
        {
            base.ApplyDialogTheme();
            ThemeTokens t = ThemeManager.Current;
            _lblRecipeWarn.ForeColor = t.Warning;
            _split.BackColor = Draw.StrongBorder(t);
            _rightSplit.BackColor = Draw.StrongBorder(t);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _bodyFont.Dispose();
                _boldFont.Dispose();
                _smallFont.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
