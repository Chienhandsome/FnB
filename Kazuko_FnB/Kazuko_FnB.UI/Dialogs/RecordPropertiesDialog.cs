using System;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Controls;

namespace Kazuko_FnB.UI.Dialogs
{
    /// <summary>
    /// Hộp thoại chỉ xem "Thuộc tính" cho một bản ghi trên lưới chỉ-xem (docs/specs/ghi-chu-va-nut.md §3):
    /// hiển thị loại bản ghi, thời điểm và người khởi tạo, thời điểm và người sửa đổi gần nhất, cùng nút Thoát.
    /// </summary>
    internal sealed class RecordPropertiesDialog : ThemedDialog
    {
        private readonly PictureBox _iconBox;
        private readonly Image _iconImage;
        private readonly Label _lblHeader;
        private readonly Label _valCreated;
        private readonly Label _valCreatedBy;
        private readonly Label _valModified;
        private readonly Label _valModifiedBy;
        private readonly Font _headerFont;

        internal RecordPropertiesDialog(RecordAuditInfo info)
            : base("Thuộc tính", null, 440, 240)
        {
            RecordAuditInfo data = info ?? new RecordAuditInfo();
            float s = Dpi;
            FitBody(440, 168);
            Body.Padding = new Padding((int)(18 * s), (int)(16 * s), (int)(18 * s), (int)(8 * s));

            _iconImage = SystemIcons.Information.ToBitmap();
            _iconBox = new PictureBox
            {
                Image = _iconImage,
                SizeMode = PictureBoxSizeMode.Zoom,
                Width = (int)(32 * s),
                Height = (int)(32 * s),
                Location = new Point((int)(18 * s), (int)(18 * s))
            };

            string typeName = string.IsNullOrWhiteSpace(data.DisplayTypeName) ? "bản ghi" : data.DisplayTypeName.Trim();
            _headerFont = new Font(ThemeManager.HeadingFontName, ThemeManager.BodyFontSize, FontStyle.Bold);
            _lblHeader = new Label
            {
                Text = "Thông tin " + typeName + " :",
                Font = _headerFont,
                AutoSize = false,
                TextAlign = ContentAlignment.MiddleLeft,
                Height = (int)(26 * s),
                Dock = DockStyle.Top
            };

            var table = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 4,
                Padding = new Padding(0, (int)(6 * s), 0, 0),
                Margin = new Padding(0)
            };
            table.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 130f * s));
            table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            for (int r = 0; r < 4; r++)
                table.RowStyles.Add(new RowStyle(SizeType.Absolute, 26f * s));

            _valCreated = AddAuditRow(table, 0, "Khởi tạo:", FormatAuditTime(data.TimeCreated));
            _valCreatedBy = AddAuditRow(table, 1, "Khởi tạo bởi:", data.UserCreatedName ?? "");
            _valModified = AddAuditRow(table, 2, "Sửa đổi gần nhất:", FormatAuditTime(data.TimeModified));
            _valModifiedBy = AddAuditRow(table, 3, "Sửa đổi bởi:", data.UserModifiedName ?? "");

            var right = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding((int)(48 * s), 0, 0, 0)
            };
            right.Controls.Add(table);
            right.Controls.Add(_lblHeader);

            Body.Controls.Add(right);
            Body.Controls.Add(_iconBox);
            _iconBox.BringToFront();

            FlatButton btnExit = AddButton("Thoát", "primary", delegate
            {
                DialogResult = DialogResult.OK;
                Close();
            });
            AcceptButton = btnExit;
            CancelButton = btnExit;
        }

        internal string HeaderText { get { return _lblHeader.Text; } }
        internal string CreatedText { get { return _valCreated.Text; } }
        internal string CreatedByText { get { return _valCreatedBy.Text; } }
        internal string ModifiedText { get { return _valModified.Text; } }
        internal string ModifiedByText { get { return _valModifiedBy.Text; } }

        internal static string FormatAuditTime(DateTime? value)
        {
            if (!value.HasValue)
                return "";
            return value.Value.ToString("dd/MM/yyyy HH:mm tt", CultureInfo.InvariantCulture);
        }

        private static Label AddAuditRow(TableLayoutPanel table, int row, string caption, string value)
        {
            var lblCaption = new Label
            {
                Text = caption,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft,
                AutoEllipsis = true
            };
            var lblValue = new Label
            {
                Text = value ?? "",
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft,
                AutoEllipsis = true
            };
            table.Controls.Add(lblCaption, 0, row);
            table.Controls.Add(lblValue, 1, row);
            return lblValue;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                if (_iconImage != null)
                    _iconImage.Dispose();
                if (_headerFont != null)
                    _headerFont.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
