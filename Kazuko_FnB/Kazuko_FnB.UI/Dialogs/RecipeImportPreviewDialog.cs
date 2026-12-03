using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Controls;

namespace Kazuko_FnB.UI.Dialogs
{
    /// <summary>
    /// Màn xem trước "NHẬP ĐỊNH LƯỢNG TỪ EXCEL" (docs/specs/cap-nhat-nhanh-va-dinh-luong.md §1):
    /// sắp theo mặt hàng, tên mặt hàng chỉ hiện một lần mỗi nhóm; xác nhận và lưu toàn bộ trong 1 transaction.
    /// </summary>
    internal sealed class RecipeImportPreviewDialog : ThemedDialog
    {
        private static readonly CultureInfo ViCulture = CultureInfo.GetCultureInfo("vi-VN");

        private readonly UserSession _session;
        private readonly RecipeImportService _service;
        private readonly List<RecipeImportPreviewLine> _lines;

        private readonly Label _lblSummary = new Label { Dock = DockStyle.Top, AutoSize = false, TextAlign = ContentAlignment.MiddleLeft };
        private readonly DataGridView _grid = new DataGridView { Dock = DockStyle.Fill };
        private readonly FlatButton _btnAccept;
        private readonly Font _gridFont;
        private readonly Font _headerFont;
        private readonly Font _smallFont;

        internal bool SuppressPopup { get; set; }
        internal int FaultAfterProductIndexForTest { get; set; }
        internal Func<string, bool> ConfirmSaveOverrideForTest { get; set; }
        internal RecipeImportSaveResult SaveResult { get; private set; }
        internal string LastMessageForTest { get; private set; }
        internal DataGridView GridForTest { get { return _grid; } }
        internal FlatButton AcceptButtonForTest { get { return _btnAccept; } }

        internal RecipeImportPreviewDialog(UserSession session, IList<RecipeImportPreviewLine> lines)
            : base(RecipeImportText.PreviewTitle, "Kiểm tra danh sách định lượng trước khi cập nhật vào hệ thống", 760, 500)
        {
            if (session == null || string.IsNullOrEmpty(session.DatabasePath))
                throw new ArgumentException("Chưa có phiên cơ sở dữ liệu.", "session");

            _session = session;
            _service = new RecipeImportService(session.DatabasePath);
            _lines = lines == null ? new List<RecipeImportPreviewLine>() : new List<RecipeImportPreviewLine>(lines);
            FaultAfterProductIndexForTest = -1;

            float s = Dpi;
            FormBorderStyle = FormBorderStyle.Sizable;
            MaximizeBox = true;
            MinimumSize = new Size((int)(620 * s), (int)(380 * s));
            Body.Padding = new Padding((int)(14 * s), (int)(10 * s), (int)(14 * s), (int)(8 * s));

            _gridFont = new Font(ThemeManager.BodyFontName, ThemeManager.BodyFontSize);
            _headerFont = new Font(ThemeManager.HeadingFontName, ThemeManager.BodyFontSize);
            _smallFont = new Font(ThemeManager.BodyFontName, ThemeManager.SmallFontSize);

            _lblSummary.Height = (int)(26 * s);
            _lblSummary.Font = _smallFont;

            ConfigureGrid(s);

            Body.Controls.Add(_grid);
            Body.Controls.Add(_lblSummary);

            CancelButton = AddButton("Hủy bỏ", null, delegate { DialogResult = DialogResult.Cancel; Close(); });
            _btnAccept = AddButton("Chấp nhận", "primary", delegate { OnAcceptClick(); });
            AcceptButton = _btnAccept;

            PopulateGrid();
            ApplyDialogTheme();
        }

        private void ConfigureGrid(float s)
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

            var colProd = new DataGridViewTextBoxColumn
            {
                Name = "colProduct",
                HeaderText = "Mặt hàng",
                Width = (int)(240 * s),
                SortMode = DataGridViewColumnSortMode.NotSortable
            };
            var colMat = new DataGridViewTextBoxColumn
            {
                Name = "colMaterial",
                HeaderText = "Nguyên liệu",
                Width = (int)(240 * s),
                SortMode = DataGridViewColumnSortMode.NotSortable
            };
            var colUnit = new DataGridViewTextBoxColumn
            {
                Name = "colUnit",
                HeaderText = "ĐVT",
                Width = (int)(90 * s),
                SortMode = DataGridViewColumnSortMode.NotSortable
            };
            var colQty = new DataGridViewTextBoxColumn
            {
                Name = "colQuantity",
                HeaderText = "Số lượng",
                Width = (int)(120 * s),
                SortMode = DataGridViewColumnSortMode.NotSortable,
                DefaultCellStyle =
                {
                    Format = "#,##0.####",
                    FormatProvider = ViCulture,
                    Alignment = DataGridViewContentAlignment.MiddleRight
                }
            };
            colQty.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleRight;

            _grid.Columns.AddRange(new DataGridViewColumn[] { colProd, colMat, colUnit, colQty });
            colMat.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
        }

        private void PopulateGrid()
        {
            _grid.Rows.Clear();
            List<RecipeImportProductGroup> groups = RecipeImportService.BuildGroups(_lines);
            for (int g = 0; g < groups.Count; g++)
            {
                RecipeImportProductGroup grp = groups[g];
                for (int i = 0; i < grp.Lines.Count; i++)
                {
                    RecipeImportPreviewLine line = grp.Lines[i];
                    // Tên mặt hàng chỉ hiện một lần ở dòng đầu của mỗi nhóm (spec §1).
                    string displayProd = i == 0 ? (grp.ProductName ?? "") : "";
                    int idx = _grid.Rows.Add(displayProd, line.MaterialName ?? "", line.MaterialUnitName ?? "", line.Quantity);
                    _grid.Rows[idx].Tag = line;
                }
            }
            _lblSummary.Text = "Tổng cộng: " + groups.Count + " mặt hàng, " + _lines.Count + " dòng định lượng.";
            _btnAccept.Enabled = _lines.Count > 0;
        }

        private void OnAcceptClick()
        {
            if (_lines.Count == 0)
                return;

            LastMessageForTest = RecipeImportText.ConfirmSave;
            bool confirmed = ConfirmSaveOverrideForTest != null
                ? ConfirmSaveOverrideForTest(RecipeImportText.ConfirmSave)
                : Msg.Confirm(this, RecipeImportText.ConfirmSave);
            if (!confirmed)
                return;

            try
            {
                RecipeImportSaveResult result = _service.Save(_lines, _session, FaultAfterProductIndexForTest);
                SaveResult = result;
                if (!result.Ok)
                {
                    LastMessageForTest = result.ErrorMessage;
                    if (!SuppressPopup)
                        Msg.Warning(this, result.ErrorMessage);
                    return;
                }
                LastMessageForTest = RecipeImportText.SaveSuccess;
                if (!SuppressPopup)
                    Msg.Info(this, RecipeImportText.SaveSuccess);
                DialogResult = DialogResult.OK;
                Close();
            }
            catch (Exception ex)
            {
                SaveResult = RecipeImportSaveResult.Fail(ex.Message);
                LastMessageForTest = "Không cập nhật được định lượng: " + ex.Message;
                if (!SuppressPopup)
                    Msg.Error(this, LastMessageForTest);
            }
        }

        protected override void ApplyDialogTheme()
        {
            base.ApplyDialogTheme();
            ThemeTokens t = ThemeManager.Current;
            _lblSummary.ForeColor = t.TextMuted;
            ThemeApplier.ApplyGrid(_grid, t);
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
