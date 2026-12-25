using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Controls;
using Kazuko_FnB.UI.Dialogs;

namespace Kazuko_FnB.UI.MilkTea
{
    /// <summary>Hộp "Chép cách khai báo sang món khác": chọn một hoặc nhiều món gốc đích để chép cấu hình Đường/Đá và Topping.</summary>
    internal sealed class MilkTeaCopyConfigDialog : ThemedDialog
    {
        private readonly Font _bodyFont;
        private readonly Label _lblInfo = new Label
        {
            Dock = DockStyle.Top,
            AutoSize = false,
            UseMnemonic = false,
            TextAlign = ContentAlignment.MiddleLeft
        };
        private readonly FlowLayoutPanel _bar = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false
        };
        private readonly DataGridView _grid = new DataGridView { Dock = DockStyle.Fill };
        private readonly FlatButton _btnCopy;
        private readonly FlatButton _btnClose;

        public List<string> SelectedTargetIds { get; private set; }

        public MilkTeaCopyConfigDialog(MilkTeaProduct source, IList<MilkTeaProduct> otherProducts)
            : base("CHÉP CÁCH KHAI BÁO SANG MÓN KHÁC", "Chép lựa chọn Đường, Đá và danh sách Topping sang món được chọn", 480, 440)
        {
            if (source == null)
                throw new ArgumentNullException("source");
            _bodyFont = AppFonts.Body(ThemeManager.BodyFontSize);
            SelectedTargetIds = new List<string>();

            AllowResize = true;
            _btnClose = AddButton("Đóng", null, delegate { DialogResult = DialogResult.Cancel; Close(); });
            _btnCopy = AddButton("Chép", "primary", delegate { CommitCopy(); });
            CancelButton = _btnClose;
            AcceptButton = _btnCopy;

            BuildLayout(source, otherProducts);
            ApplyDialogTheme();
        }

        private void BuildLayout(MilkTeaProduct source, IList<MilkTeaProduct> otherProducts)
        {
            float s = Dpi;
            int topCount = source.ToppingProductIds != null ? source.ToppingProductIds.Count : 0;
            _lblInfo.Font = _bodyFont;
            _lblInfo.Height = (int)Math.Round(42 * s);
            _lblInfo.Text = "Nguồn: " + source.Name
                + "  (" + (source.UsesSugar ? "Đường" : "Không đường")
                + ", " + (source.UsesIce ? "Đá" : "Không đá")
                + ", " + topCount + " topping)";

            _bar.Height = (int)Math.Round(38 * s);
            _bar.Padding = new Padding(0, (int)Math.Round(2 * s), 0, (int)Math.Round(6 * s));

            var btnAll = MakeSmallButton("Chọn tất cả", s, delegate { SetAllChecked(true); });
            var btnNone = MakeSmallButton("Bỏ chọn", s, delegate { SetAllChecked(false); });
            _bar.Controls.Add(btnAll);
            _bar.Controls.Add(btnNone);

            _grid.AllowUserToAddRows = false;
            _grid.AllowUserToDeleteRows = false;
            _grid.AllowUserToResizeRows = false;
            _grid.MultiSelect = false;
            _grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            _grid.RowHeadersVisible = false;
            _grid.AutoGenerateColumns = false;
            _grid.Font = _bodyFont;
            _grid.RowTemplate.Height = Math.Max((int)Math.Round(30 * s), 28);
            _grid.ColumnHeadersHeight = (int)Math.Round(32 * s);
            _grid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            _grid.DataError += delegate (object sender, DataGridViewDataErrorEventArgs e) { e.ThrowException = false; };
            _grid.CurrentCellDirtyStateChanged += delegate
            {
                if (_grid.IsCurrentCellDirty)
                    _grid.CommitEdit(DataGridViewDataErrorContexts.Commit);
            };
            _grid.CellValueChanged += delegate { UpdateCopyButton(); };

            var colPick = new DataGridViewCheckBoxColumn
            {
                Name = "colPick",
                HeaderText = "Chọn",
                Width = (int)Math.Round(58 * s),
                SortMode = DataGridViewColumnSortMode.NotSortable
            };
            var colName = new DataGridViewTextBoxColumn
            {
                Name = "colName",
                HeaderText = "Món gốc đích",
                ReadOnly = true,
                AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill,
                SortMode = DataGridViewColumnSortMode.NotSortable
            };
            _grid.Columns.Add(colPick);
            _grid.Columns.Add(colName);

            if (otherProducts != null)
            {
                for (int i = 0; i < otherProducts.Count; i++)
                {
                    MilkTeaProduct p = otherProducts[i];
                    if (p == null || string.Equals(p.Id, source.Id, StringComparison.Ordinal))
                        continue;
                    int idx = _grid.Rows.Add(false, p.Name);
                    _grid.Rows[idx].Tag = p;
                }
            }

            Body.Controls.Add(_grid);
            Body.Controls.Add(_bar);
            Body.Controls.Add(_lblInfo);
            _grid.BringToFront();
            UpdateCopyButton();
        }

        private FlatButton MakeSmallButton(string text, float s, EventHandler onClick)
        {
            int w = Math.Max((int)Math.Round(84 * s), TextRenderer.MeasureText(text, _bodyFont).Width + (int)Math.Round(20 * s));
            var btn = new FlatButton
            {
                Text = text,
                Size = new Size(w, (int)Math.Round(30 * s)),
                Margin = new Padding(0, 0, (int)Math.Round(6 * s), 0),
                Radius = (int)Math.Round(6 * s)
            };
            btn.Click += onClick;
            return btn;
        }

        private void SetAllChecked(bool check)
        {
            for (int i = 0; i < _grid.Rows.Count; i++)
                _grid.Rows[i].Cells["colPick"].Value = check;
            UpdateCopyButton();
        }

        private void UpdateCopyButton()
        {
            int selected = 0;
            for (int i = 0; i < _grid.Rows.Count; i++)
            {
                if (Convert.ToBoolean(_grid.Rows[i].Cells["colPick"].Value ?? false))
                    selected++;
            }
            _btnCopy.Enabled = selected > 0;
        }

        private void CommitCopy()
        {
            _grid.EndEdit();
            SelectedTargetIds.Clear();
            for (int i = 0; i < _grid.Rows.Count; i++)
            {
                if (!Convert.ToBoolean(_grid.Rows[i].Cells["colPick"].Value ?? false))
                    continue;
                var p = _grid.Rows[i].Tag as MilkTeaProduct;
                if (p != null && !string.IsNullOrEmpty(p.Id))
                    SelectedTargetIds.Add(p.Id);
            }
            if (SelectedTargetIds.Count == 0)
            {
                Msg.Warning(this, "Hãy chọn ít nhất một món gốc đích để chép.");
                return;
            }
            DialogResult = DialogResult.OK;
            Close();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
                _bodyFont.Dispose();
            base.Dispose(disposing);
        }
    }
}
