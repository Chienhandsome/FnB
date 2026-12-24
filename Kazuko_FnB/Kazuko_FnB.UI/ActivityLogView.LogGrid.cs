using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Windows.Forms;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Theme;

namespace Kazuko_FnB.UI
{
    internal sealed partial class ActivityLogView
    {
        private const string ColRisk = "colMucDo";
        private const string ColNote = "colNoiDung";

        private void BuildRightPane(float s)
        {
            _rightTitle.Font = _headingFont;
            _rightTitle.Height = (int)(30 * s);
            _rightTitle.Padding = new Padding((int)(10 * s), 0, (int)(8 * s), 0);

            ConfigureGrid(_logGrid, s);
            _logGrid.ShowCellToolTips = true;

            // Cột đầu "Mức độ" + đúng 9 cột của spec gốc theo thứ tự (giao-dien.md §2).
            int dotExtra = (int)Math.Ceiling(20 * s);
            AddMeasuredLogColumn(s, ColRisk, "Mức độ", 126, dotExtra, "Nghiêm trọng", "Cảnh báo", "Lưu ý");
            AddMeasuredLogColumn(s, "colNgay", "Ngày", 108, 0, "25/11/2026", "30/12/2026");
            AddMeasuredLogColumn(s, "colGio", "Giờ", 92, 0, "23:59:59", "00:00:00");
            AddMeasuredLogColumn(s, "colSoDonHang", "Số đơn hàng", 128, 0, "HD261125-0001", "LV-HUY-01");
            DataGridViewTextBoxColumn noteCol = AddTextColumn(_logGrid, s, ColNote, "Nội dung", 240);
            noteCol.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
            noteCol.MinimumWidth = (int)(200 * s);
            AddMeasuredLogColumn(s, "colTaiKhoan", "Tài khoản", 122, 0, "Administrator", "thungan_01");
            AddMeasuredLogColumn(s, "colThietBi", "Thiết bị", 140, 0, "DESKTOP-0000000", Environment.MachineName);
            AddMeasuredLogColumn(s, "colBan", "Bàn / đối tượng", 128, 0, "Bàn / đối tượng", "Bàn Chụp Hủy", "Bàn VIP 01");
            AddMeasuredLogColumn(s, "colChucNang", "Chức năng", 164, 0,
                ActivityConstants.FuncSuDungDichVu,
                ActivityConstants.FuncQuanLyBanHang,
                ActivityConstants.FuncDieuChinhHoaDon,
                ActivityConstants.FuncPosCamUng);
            AddMeasuredLogColumn(s, "colPhanLoai", "Phân loại", 190, 0,
                ActivityKindInfo.DisplayName(ActivityKind.DatGiamGiaMatHang),
                ActivityKindInfo.DisplayName(ActivityKind.ChuyenMatHang),
                ActivityKindInfo.DisplayName(ActivityKind.DatSoLuong));

            _logGrid.CellFormatting += LogGrid_CellFormatting;
            _logGrid.CellPainting += LogGrid_CellPainting;
            _logGrid.CellDoubleClick += LogGrid_CellDoubleClick;

            _logEmpty.Font = _bodyFont;
            _logEmpty.Height = (int)(32 * s);

            _split.Panel2.Controls.Add(_logGrid);
            _split.Panel2.Controls.Add(_logEmpty);
            _split.Panel2.Controls.Add(_rightTitle);
            _logGrid.BringToFront();
        }

        private static int MeasureLogColumnPadding(float s)
        {
            return (int)Math.Ceiling(20 * s);
        }

        private int MeasureLogColumnWidth(string header, int minWidthAt96, float s, int extraPx, params string[] boldSamples)
        {
            int pad = MeasureLogColumnPadding(s);
            int width = (int)Math.Ceiling(minWidthAt96 * s);
            int headerW = TextRenderer.MeasureText(header ?? "", _headingFont).Width + pad;
            if (headerW > width)
                width = headerW;
            if (boldSamples != null)
            {
                for (int i = 0; i < boldSamples.Length; i++)
                {
                    if (string.IsNullOrEmpty(boldSamples[i]))
                        continue;
                    int sampleW = TextRenderer.MeasureText(boldSamples[i], _boldGridFont).Width + pad + extraPx;
                    if (sampleW > width)
                        width = sampleW;
                }
            }
            return width;
        }

        private DataGridViewTextBoxColumn AddMeasuredLogColumn(
            float s, string name, string header, int minWidthAt96, int extraPx, params string[] boldSamples)
        {
            int width = MeasureLogColumnWidth(header, minWidthAt96, s, extraPx, boldSamples);
            var col = new DataGridViewTextBoxColumn
            {
                Name = name,
                HeaderText = header,
                Width = width,
                SortMode = DataGridViewColumnSortMode.NotSortable
            };
            _logGrid.Columns.Add(col);
            _baseLogColumnWidths[name] = width;
            return col;
        }

        private void AdjustLogFixedColumnWidths()
        {
            float s = DeviceDpi / 96f;
            int pad = MeasureLogColumnPadding(s);
            int dotExtra = (int)Math.Ceiling(20 * s);
            foreach (DataGridViewColumn col in _logGrid.Columns)
            {
                int baseWidth;
                if (!_baseLogColumnWidths.TryGetValue(col.Name, out baseWidth))
                    continue;
                int target = baseWidth;
                int colExtra = string.Equals(col.Name, ColRisk, StringComparison.Ordinal) ? dotExtra : 0;
                for (int r = 0; r < _logGrid.Rows.Count; r++)
                {
                    var entry = _logGrid.Rows[r].Tag as ActivityLogEntry;
                    bool isBold = entry != null && entry.RiskLevel == ActivityRiskLevel.Critical;
                    Font font = isBold ? _boldGridFont : _bodyFont;
                    string text = Convert.ToString(_logGrid.Rows[r].Cells[col.Index].Value);
                    if (string.IsNullOrEmpty(text))
                        continue;
                    int needed = TextRenderer.MeasureText(text, font).Width + pad + colExtra;
                    if (needed > target)
                        target = needed;
                }
                if (col.Width != target)
                    col.Width = target;
            }
        }

        // ------------------------------------------------------------------ Nạp & lọc lưới chi tiết

        public void ReloadAllLogs()
        {
            try
            {
                bool truncated;
                _logs = _logger.LoadAllLogs(
                    _fromDate.Value,
                    _toDate.Value,
                    SelectedAccountFilter(),
                    SelectedFunctionFilter(),
                    ActivityConstants.DefaultAllLogsLimit,
                    out truncated);
                _truncated = truncated;
                ApplyLogFilter();
            }
            catch (DataAccessException ex)
            {
                _truncated = false;
                _logs.Clear();
                _logGrid.Rows.Clear();
                _logEmpty.Text = "Không đọc được lưu vết thao tác";
                _logEmpty.Visible = true;
                UpdateFooter(0, 0);
                if (!SuppressWarningPopup)
                    Msg.Error(this, "Không đọc được lưu vết hoạt động: " + UserError.Text(ex));
            }
        }

        public void ReloadLogs()
        {
            _truncated = false;
            ActivityBillItem bill = SelectedBill();
            if (bill == null || string.IsNullOrEmpty(bill.Id))
            {
                _logs.Clear();
                _logGrid.Rows.Clear();
                _logEmpty.Text = "Chọn một hóa đơn bên trái để xem chi tiết thao tác";
                _logEmpty.Visible = true;
                UpdateFooter(0, 0);
                return;
            }

            try
            {
                _logs = _logger.LoadLogs(bill.Id, SelectedAccountFilter());
                ApplyLogFilter();
            }
            catch (DataAccessException ex)
            {
                _logs.Clear();
                _logGrid.Rows.Clear();
                _logEmpty.Text = "Không đọc được lưu vết thao tác";
                _logEmpty.Visible = true;
                UpdateFooter(0, 0);
                if (!SuppressWarningPopup)
                    Msg.Error(this, "Không đọc được lưu vết hoạt động: " + UserError.Text(ex));
            }
        }

        private void ApplyLogFilter()
        {
            string filter = _txtFilter.Text ?? "";
            string funcFilter = _mode == ActivityLogViewMode.ByBill ? SelectedFunctionFilter() : "";
            ActivityRiskLevel minLevel = EffectiveMinRiskLevel();

            _logGrid.SuspendLayout();
            int alertCount = 0;
            try
            {
                _logGrid.Rows.Clear();
                foreach (ActivityLogEntry entry in _logs)
                {
                    if (entry == null)
                        continue;
                    if (funcFilter.Length > 0
                        && !string.Equals((entry.FunctionName ?? "").Trim(), funcFilter, StringComparison.Ordinal))
                    {
                        continue;
                    }
                    if (!ActivityRiskRules.PassesLevelFilter(entry.RiskLevel, minLevel))
                        continue;
                    if (!ActivityLogger.MatchesFilter(entry, filter))
                        continue;

                    int idx = _logGrid.Rows.Add(
                        ActivityRiskRules.DisplayName(entry.RiskLevel),
                        entry.Date == DateTime.MinValue ? "" : entry.Date.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture),
                        entry.Time == DateTime.MinValue ? "" : entry.Time.ToString("HH:mm:ss", CultureInfo.InvariantCulture),
                        entry.BillNumber ?? "",
                        entry.Note ?? "",
                        entry.Account ?? "",
                        entry.Device ?? "",
                        entry.TableName ?? "",
                        entry.FunctionName ?? "",
                        entry.KindDisplayName);
                    _logGrid.Rows[idx].Tag = entry;
                    _logGrid.Rows[idx].Cells[ColNote].ToolTipText = entry.Note ?? "";
                    if (ActivityRiskRules.IsAlertLevel(entry.RiskLevel))
                        alertCount++;
                }
            }
            finally
            {
                _logGrid.ResumeLayout();
            }

            AdjustLogFixedColumnWidths();
            _logGrid.ClearSelection();

            int visibleCount = _logGrid.Rows.Count;
            if (_mode == ActivityLogViewMode.All)
            {
                _logEmpty.Text = "Không có thao tác nào trong khoảng đã chọn";
                _logEmpty.Visible = visibleCount == 0;
            }
            else if (SelectedBill() == null)
            {
                _logEmpty.Text = "Chọn một hóa đơn bên trái để xem chi tiết thao tác";
                _logEmpty.Visible = true;
            }
            else
            {
                _logEmpty.Text = "Không có lưu vết thao tác";
                _logEmpty.Visible = visibleCount == 0;
            }

            UpdateFooter(visibleCount, alertCount);
        }

        // ------------------------------------------------------------------ Tô màu & vẽ chấm mức độ (giao-dien.md §2)

        private static Color RiskColor(ActivityRiskLevel level, ThemeTokens t)
        {
            switch (level)
            {
                case ActivityRiskLevel.Critical:
                    return t.Danger;
                case ActivityRiskLevel.Warning:
                    return t.Warning;
                case ActivityRiskLevel.Notice:
                    return t.Info;
                default:
                    return t.Text;
            }
        }

        private void LogGrid_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            try
            {
                if (e.RowIndex < 0 || e.RowIndex >= _logGrid.Rows.Count)
                    return;
                var entry = _logGrid.Rows[e.RowIndex].Tag as ActivityLogEntry;
                if (entry == null)
                    return;

                switch (entry.RiskLevel)
                {
                    case ActivityRiskLevel.Critical:
                        e.CellStyle.BackColor = Draw.Mix(_theme.Surface, _theme.Danger, 0.12f);
                        e.CellStyle.ForeColor = _theme.Danger;
                        e.CellStyle.Font = _boldGridFont;
                        break;
                    case ActivityRiskLevel.Warning:
                        e.CellStyle.BackColor = Draw.Mix(_theme.Surface, _theme.Warning, 0.10f);
                        e.CellStyle.ForeColor = _theme.Warning;
                        break;
                    case ActivityRiskLevel.Notice:
                        e.CellStyle.BackColor = Draw.Mix(_theme.Surface, _theme.Info, 0.06f);
                        e.CellStyle.ForeColor = _theme.Info;
                        break;
                    default:
                        e.CellStyle.ForeColor = ActivityRiskRules.IsPositive(entry) ? _theme.Success : _theme.Text;
                        break;
                }
            }
            catch (Exception)
            {
                // Lỗi định dạng một dòng không làm sập lưới.
            }
        }

        private void LogGrid_CellPainting(object sender, DataGridViewCellPaintingEventArgs e)
        {
            try
            {
                if (e.RowIndex < 0 || e.ColumnIndex != 0 || e.RowIndex >= _logGrid.Rows.Count)
                    return;
                var entry = _logGrid.Rows[e.RowIndex].Tag as ActivityLogEntry;
                if (entry == null || entry.RiskLevel == ActivityRiskLevel.Normal)
                    return;

                string label = ActivityRiskRules.DisplayName(entry.RiskLevel);
                if (label.Length == 0)
                    return;

                e.Paint(e.CellBounds, DataGridViewPaintParts.Background | DataGridViewPaintParts.Border | DataGridViewPaintParts.Focus);

                float s = DeviceDpi / 96f;
                int dotSize = Math.Max(7, (int)Math.Round(9 * s));
                int dotX = e.CellBounds.Left + (int)Math.Round(8 * s);
                int dotY = e.CellBounds.Top + (e.CellBounds.Height - dotSize) / 2;
                bool isSelected = (e.State & DataGridViewElementStates.Selected) != 0;

                Color dotColor = RiskColor(entry.RiskLevel, _theme);
                SmoothingMode prevMode = e.Graphics.SmoothingMode;
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                try
                {
                    using (var brush = new SolidBrush(dotColor))
                        e.Graphics.FillEllipse(brush, dotX, dotY, dotSize, dotSize);
                    if (isSelected)
                    {
                        using (var ring = new Pen(_theme.OnPrimary, Math.Max(1f, s)))
                            e.Graphics.DrawEllipse(ring, dotX, dotY, dotSize, dotSize);
                    }
                }
                finally
                {
                    e.Graphics.SmoothingMode = prevMode;
                }

                int textLeft = dotX + dotSize + (int)Math.Round(6 * s);
                var textRect = new Rectangle(
                    textLeft,
                    e.CellBounds.Top,
                    Math.Max(0, e.CellBounds.Right - textLeft - (int)Math.Round(4 * s)),
                    e.CellBounds.Height);
                Font font = entry.RiskLevel == ActivityRiskLevel.Critical ? _boldGridFont : _bodyFont;
                Color textColor = isSelected ? e.CellStyle.SelectionForeColor : dotColor;
                TextRenderer.DrawText(e.Graphics, label, font, textRect, textColor,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

                e.Handled = true;
            }
            catch (Exception)
            {
                // Lỗi vẽ ô không làm sập lưới.
            }
        }

        private void LogGrid_CellDoubleClick(object sender, DataGridViewCellEventArgs e)
        {
            if (_mode != ActivityLogViewMode.All || e.RowIndex < 0 || e.RowIndex >= _logGrid.Rows.Count)
                return;
            var entry = _logGrid.Rows[e.RowIndex].Tag as ActivityLogEntry;
            if (entry == null || string.IsNullOrEmpty(entry.BillId) || string.IsNullOrWhiteSpace(entry.BillNumber))
                return;
            OpenBillInByBillMode(entry.BillId, entry.BillNumber);
        }

        // ------------------------------------------------------------------ Hỗ trợ selftest (lưới chi tiết)

        internal int LogRowCount { get { return _logGrid.Rows.Count; } }
        internal Font BoldGridFont { get { return _boldGridFont; } }

        internal int LogColumnWidth(string columnName)
        {
            DataGridViewColumn col = _logGrid.Columns[columnName];
            return col == null ? -1 : col.Width;
        }

        internal bool IsLogColumnFill(string columnName)
        {
            DataGridViewColumn col = _logGrid.Columns[columnName];
            return col != null && col.AutoSizeMode == DataGridViewAutoSizeColumnMode.Fill;
        }

        internal int FindLogRowIndex(ActivityKind kind)
        {
            for (int i = 0; i < _logGrid.Rows.Count; i++)
            {
                var entry = _logGrid.Rows[i].Tag as ActivityLogEntry;
                if (entry != null && entry.KindValue == (int)kind)
                    return i;
            }
            return -1;
        }

        internal string GetLogCellText(int rowIndex, string columnName)
        {
            if (rowIndex < 0 || rowIndex >= _logGrid.Rows.Count)
                return "";
            DataGridViewColumn col = _logGrid.Columns[columnName];
            if (col == null)
                return "";
            return Convert.ToString(_logGrid.Rows[rowIndex].Cells[col.Index].Value) ?? "";
        }

        internal DataGridViewCellStyle GetLogCellStyle(int rowIndex, int columnIndex = 0)
        {
            return CaptureFormattedCellStyle(_logGrid, rowIndex, columnIndex);
        }

        private static DataGridViewCellStyle CaptureFormattedCellStyle(DataGridView grid, int rowIndex, int columnIndex)
        {
            if (rowIndex < 0 || rowIndex >= grid.Rows.Count || columnIndex < 0 || columnIndex >= grid.Columns.Count)
                return null;
            DataGridViewCellStyle captured = null;
            DataGridViewCellFormattingEventHandler spy = delegate(object sender, DataGridViewCellFormattingEventArgs e)
            {
                if (e.RowIndex == rowIndex && e.ColumnIndex == columnIndex && e.CellStyle != null)
                    captured = e.CellStyle.Clone();
            };
            grid.CellFormatting += spy;
            try
            {
                object unused = grid.Rows[rowIndex].Cells[columnIndex].FormattedValue;
                return captured;
            }
            finally
            {
                grid.CellFormatting -= spy;
            }
        }

        internal List<string> LogColumnHeaders()
        {
            var headers = new List<string>(_logGrid.Columns.Count);
            foreach (DataGridViewColumn col in _logGrid.Columns)
                headers.Add(col.HeaderText);
            return headers;
        }
    }
}
