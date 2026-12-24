using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Text;
using System.Windows.Forms;
using Aspose.Cells;
using Font = System.Drawing.Font;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Controls;
using Kazuko_FnB.UI.Printing;

namespace Kazuko_FnB.UI.Dialogs
{
    /// <summary>
    /// Hộp thoại "Lựa chọn import định lượng" (docs/specs/cap-nhat-nhanh-va-dinh-luong.md §1):
    /// xuất file mẫu (theo SuDungMaHang), chọn tệp .xls/.xlsx, gán 3 cột, kiểm tra và chuyển sang màn xem trước.
    /// </summary>
    internal sealed class RecipeImportChoiceDialog : ThemedDialog
    {
        private readonly UserSession _session;
        private readonly RecipeImportService _service;
        private readonly bool _useCode;

        private readonly FlatButton _btnExportTemplate = new FlatButton { Text = "Xuất file mẫu" };
        private readonly FlatButton _btnPickFile = new FlatButton { Text = "Chọn file Excel..." };
        private readonly TextBox _txtFilePath = new TextBox { ReadOnly = true };
        private readonly ThemedGroupBox _grpMapping = new ThemedGroupBox { Text = "Gán cột dữ liệu", TabStop = false };
        private readonly ComboBox _cmbProduct = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
        private readonly ComboBox _cmbMaterial = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
        private readonly ComboBox _cmbQuantity = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
        private readonly Label _lblStatus = new Label { AutoSize = false, TextAlign = ContentAlignment.MiddleLeft };
        private readonly FlatButton _btnContinue;
        private readonly Font _smallFont;

        private QuoteExcelSheetData _sheet = new QuoteExcelSheetData();

        internal bool SuppressPopup { get; set; }
        internal RecipeImportSaveResult SaveResult { get; private set; }
        internal RecipeImportParseResult LastParseResultForTest { get; private set; }
        internal string LastMessageForTest { get; private set; }
        internal Func<string, bool> ConfirmSkipErrorsOverrideForTest { get; set; }
        internal Func<RecipeImportPreviewDialog, DialogResult> PreviewOpenerForTest { get; set; }
        internal FlatButton ContinueButtonForTest { get { return _btnContinue; } }
        internal ComboBox ProductComboForTest { get { return _cmbProduct; } }
        internal ComboBox MaterialComboForTest { get { return _cmbMaterial; } }
        internal ComboBox QuantityComboForTest { get { return _cmbQuantity; } }

        internal RecipeImportChoiceDialog(UserSession session)
            : base("Lựa chọn import định lượng", "Chọn tệp Excel định lượng và gán cột tương ứng", 560, 340)
        {
            if (session == null || string.IsNullOrEmpty(session.DatabasePath))
                throw new ArgumentException("Chưa có phiên cơ sở dữ liệu.", "session");

            _session = session;
            _service = new RecipeImportService(session.DatabasePath);
            _useCode = SystemConfig.SuDungMaHang;

            float s = Dpi;
            Body.Padding = new Padding((int)(16 * s), (int)(12 * s), (int)(16 * s), (int)(8 * s));

            var topBar = new Panel { Dock = DockStyle.Top, Height = (int)(36 * s) };
            _btnExportTemplate.SetBounds(0, (int)(3 * s), (int)(122 * s), (int)(28 * s));
            _btnPickFile.SetBounds(_btnExportTemplate.Right + (int)(8 * s), (int)(3 * s), (int)(134 * s), (int)(28 * s));
            _txtFilePath.SetBounds(_btnPickFile.Right + (int)(8 * s), (int)(5 * s), (int)(250 * s), (int)(24 * s));
            _txtFilePath.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            _btnExportTemplate.Click += delegate { OnExportTemplateClick(); };
            _btnPickFile.Click += delegate { OnPickFileClick(); };
            topBar.Controls.Add(_btnExportTemplate);
            topBar.Controls.Add(_btnPickFile);
            topBar.Controls.Add(_txtFilePath);

            _grpMapping.Dock = DockStyle.Top;
            _grpMapping.Height = (int)(140 * s);
            _grpMapping.Padding = new Padding((int)(12 * s), (int)(18 * s), (int)(12 * s), (int)(10 * s));

            var mapTable = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 3
            };
            mapTable.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 140f * s));
            mapTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            for (int r = 0; r < 3; r++)
                mapTable.RowStyles.Add(new RowStyle(SizeType.Percent, 33.33f));

            AddMappingRow(mapTable, 0, RecipeImportService.ProductColumnLabel(_useCode) + " *", _cmbProduct);
            AddMappingRow(mapTable, 1, RecipeImportService.MaterialColumnLabel(_useCode) + " *", _cmbMaterial);
            AddMappingRow(mapTable, 2, RecipeImportService.QuantityColumnLabel() + " *", _cmbQuantity);
            _grpMapping.Controls.Add(mapTable);

            _smallFont = new Font(ThemeManager.BodyFontName, ThemeManager.SmallFontSize);
            _lblStatus.Dock = DockStyle.Top;
            _lblStatus.Height = (int)(28 * s);
            _lblStatus.Font = _smallFont;
            _lblStatus.ForeColor = ThemeManager.Current.TextMuted;
            _lblStatus.Text = _useCode
                ? "Đang bật Sử dụng mã hàng: đối khớp theo Mã hàng và Mã nguyên liệu."
                : "Đang đối khớp theo Tên hàng và Tên nguyên liệu.";

            var gap1 = new Panel { Dock = DockStyle.Top, Height = (int)(8 * s) };
            var gap2 = new Panel { Dock = DockStyle.Top, Height = (int)(6 * s) };

            Body.Controls.Add(_lblStatus);
            Body.Controls.Add(gap2);
            Body.Controls.Add(_grpMapping);
            Body.Controls.Add(gap1);
            Body.Controls.Add(topBar);

            CancelButton = AddButton("Hủy bỏ", null, delegate { DialogResult = DialogResult.Cancel; Close(); });
            _btnContinue = AddButton("Tiếp tục", "primary", delegate { OnContinueClick(); });
            AcceptButton = _btnContinue;

            PopulateColumnCombos(new List<string>());
            ApplyDialogTheme();
        }

        private static void AddMappingRow(TableLayoutPanel table, int row, string caption, ComboBox combo)
        {
            var lbl = new Label
            {
                Text = caption,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft
            };
            combo.Dock = DockStyle.Fill;
            table.Controls.Add(lbl, 0, row);
            table.Controls.Add(combo, 1, row);
        }

        internal static void WriteTemplateFile(string filePath, bool useCode)
        {
            if (string.IsNullOrWhiteSpace(filePath))
                throw new ArgumentException("Chưa có đường dẫn file mẫu.", "filePath");

            string[] headers = RecipeImportService.GetTemplateHeaders(useCode);
            var wb = new Workbook();
            Worksheet sheet = wb.Worksheets[0];
            sheet.Name = "DinhLuong";
            Cells cells = sheet.Cells;
            for (int c = 0; c < headers.Length; c++)
            {
                Cell cell = cells[0, c];
                cell.PutValue(headers[c]);
                Style st = cell.GetStyle();
                if (st != null)
                {
                    st.Font.IsBold = true;
                    cell.SetStyle(st);
                }
            }
            sheet.AutoFitColumns();
            FileFormatType fmt = filePath.EndsWith(".xlsx", StringComparison.OrdinalIgnoreCase)
                ? FileFormatType.Excel2007Xlsx
                : FileFormatType.Excel97To2003;
            wb.Save(filePath, fmt);
        }

        internal bool ExportTemplateToPathForTest(string filePath)
        {
            WriteTemplateFile(filePath, _useCode);
            return File.Exists(filePath);
        }

        internal bool LoadFileForTest(string filePath)
        {
            return LoadExcelFile(filePath);
        }

        internal void SelectColumnsForTest(int productCol, int materialCol, int qtyCol)
        {
            SetComboColumnIndex(_cmbProduct, productCol);
            SetComboColumnIndex(_cmbMaterial, materialCol);
            SetComboColumnIndex(_cmbQuantity, qtyCol);
        }

        private void OnExportTemplateClick()
        {
            using (var sfd = new SaveFileDialog())
            {
                sfd.Title = "Lưu file mẫu import định lượng";
                sfd.Filter = "Excel 97-2003 (*.xls)|*.xls|Excel (*.xlsx)|*.xlsx";
                sfd.DefaultExt = "xls";
                sfd.AddExtension = true;
                sfd.FileName = "MauImportDinhLuong.xls";
                if (sfd.ShowDialog(this) != DialogResult.OK)
                    return;
                try
                {
                    WriteTemplateFile(sfd.FileName, _useCode);
                    LastMessageForTest = "Đã xuất file mẫu thành công.";
                    if (!SuppressPopup)
                        ExportedFileOpener.AskAndOpen(this, sfd.FileName);
                }
                catch (Exception ex)
                {
                    ShowError("Không xuất được file mẫu: " + UserError.Text(ex));
                }
            }
        }

        private void OnPickFileClick()
        {
            using (var ofd = new OpenFileDialog())
            {
                ofd.Title = "Chọn file Excel định lượng";
                ofd.Filter = "Tệp Excel (*.xls;*.xlsx)|*.xls;*.xlsx";
                ofd.Multiselect = false;
                if (ofd.ShowDialog(this) != DialogResult.OK)
                    return;
                LoadExcelFile(ofd.FileName);
            }
        }

        private bool LoadExcelFile(string filePath)
        {
            try
            {
                QuoteExcelSheetData data = QuoteExcelReader.ReadFirstSheet(filePath);
                if (data.Headers.Count == 0)
                {
                    ShowWarning("File Excel không có dữ liệu hoặc thiếu dòng tiêu đề.");
                    return false;
                }
                _sheet = data;
                _txtFilePath.Text = filePath;
                PopulateColumnCombos(data.Headers);
                RecipeImportColumnMap autoMap = RecipeImportService.AutoDetectColumns(data.Headers, _useCode);
                SetComboColumnIndex(_cmbProduct, autoMap.ProductColIndex);
                SetComboColumnIndex(_cmbMaterial, autoMap.MaterialColIndex);
                SetComboColumnIndex(_cmbQuantity, autoMap.QuantityColIndex);
                _lblStatus.Text = "Đã đọc " + data.Rows.Count + " dòng dữ liệu từ tệp Excel.";
                return true;
            }
            catch (Exception ex)
            {
                ShowError("Không đọc được file Excel: " + UserError.Text(ex));
                return false;
            }
        }

        private void PopulateColumnCombos(IList<string> headers)
        {
            FillCombo(_cmbProduct, headers);
            FillCombo(_cmbMaterial, headers);
            FillCombo(_cmbQuantity, headers);
        }

        private static void FillCombo(ComboBox combo, IList<string> headers)
        {
            combo.Items.Clear();
            combo.Items.Add("(Chưa chọn)");
            if (headers != null)
            {
                for (int i = 0; i < headers.Count; i++)
                    combo.Items.Add(RecipeImportService.ExcelColumnName(i) + " - " + headers[i]);
            }
            combo.SelectedIndex = 0;
        }

        private static void SetComboColumnIndex(ComboBox combo, int zeroBasedColIndex)
        {
            int target = zeroBasedColIndex >= 0 ? zeroBasedColIndex + 1 : 0;
            if (target >= 0 && target < combo.Items.Count)
                combo.SelectedIndex = target;
            else if (combo.Items.Count > 0)
                combo.SelectedIndex = 0;
        }

        private static int ReadComboColumnIndex(ComboBox combo)
        {
            return combo.SelectedIndex > 0 ? combo.SelectedIndex - 1 : -1;
        }

        private void OnContinueClick()
        {
            if (_sheet == null || _sheet.Headers.Count == 0)
            {
                ShowWarning("Vui lòng chọn file Excel trước khi tiếp tục.");
                return;
            }

            var map = new RecipeImportColumnMap
            {
                ProductColIndex = ReadComboColumnIndex(_cmbProduct),
                MaterialColIndex = ReadComboColumnIndex(_cmbMaterial),
                QuantityColIndex = ReadComboColumnIndex(_cmbQuantity)
            };

            RecipeImportParseResult parsed;
            try
            {
                parsed = _service.ValidateAndParse(_sheet.Headers, _sheet.Rows, map, _useCode);
            }
            catch (Exception ex)
            {
                ShowError("Không kiểm tra được dữ liệu định lượng: " + UserError.Text(ex));
                return;
            }
            LastParseResultForTest = parsed;

            if (!string.IsNullOrEmpty(parsed.MissingColumnError))
            {
                ShowWarning(parsed.MissingColumnError);
                return;
            }

            if (parsed.HasErrors)
            {
                string errorSummary = BuildErrorSummary(parsed.Errors);
                if (parsed.Lines.Count == 0)
                {
                    ShowWarning("Tất cả các dòng dữ liệu đều có lỗi:\n" + errorSummary);
                    return;
                }
                string question = "Phát hiện " + parsed.Errors.Count + " lỗi trong tệp Excel:\n"
                    + errorSummary + "\n\nBạn có muốn tiếp tục và bỏ qua các dòng lỗi không?";
                if (!AskConfirmSkipErrors(question))
                    return;
            }

            if (parsed.Lines.Count == 0)
            {
                ShowWarning("Không có dòng định lượng hợp lệ để nhập.");
                return;
            }

            using (var preview = new RecipeImportPreviewDialog(_session, parsed.Lines))
            {
                preview.SuppressPopup = SuppressPopup;
                DialogResult res = PreviewOpenerForTest != null
                    ? PreviewOpenerForTest(preview)
                    : preview.ShowDialog(this);
                if (res == DialogResult.OK && preview.SaveResult != null && preview.SaveResult.Ok)
                {
                    SaveResult = preview.SaveResult;
                    DialogResult = DialogResult.OK;
                    Close();
                }
            }
        }

        private static string BuildErrorSummary(IList<RecipeImportRowError> errors)
        {
            var sb = new StringBuilder();
            int limit = Math.Min(errors.Count, 12);
            for (int i = 0; i < limit; i++)
            {
                if (i > 0)
                    sb.AppendLine();
                sb.Append("- ").Append(errors[i].Message);
            }
            if (errors.Count > limit)
                sb.AppendLine().Append("... và ").Append(errors.Count - limit).Append(" lỗi khác.");
            return sb.ToString();
        }

        private bool AskConfirmSkipErrors(string message)
        {
            LastMessageForTest = message;
            if (ConfirmSkipErrorsOverrideForTest != null)
                return ConfirmSkipErrorsOverrideForTest(message);
            return Msg.Confirm(this, message);
        }

        private void ShowWarning(string message)
        {
            LastMessageForTest = message;
            if (!SuppressPopup)
                Msg.Warning(this, message);
        }

        private void ShowInfo(string message)
        {
            LastMessageForTest = message;
            if (!SuppressPopup)
                Msg.Info(this, message);
        }

        private void ShowError(string message)
        {
            LastMessageForTest = message;
            if (!SuppressPopup)
                Msg.Error(this, message);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
                _smallFont.Dispose();
            base.Dispose(disposing);
        }
    }
}
