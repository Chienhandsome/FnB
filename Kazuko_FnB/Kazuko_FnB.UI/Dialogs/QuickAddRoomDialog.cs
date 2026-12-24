using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Controls;

namespace Kazuko_FnB.UI.Dialogs
{
    /// <summary>
    /// Hộp "THÊM NHANH BÀN VÀ KHU VỰC" (spec 1.4/2.2/3.11 và icon-menu-o-nhap-nut-combo §3):
    /// mỗi khu vực đang dùng là một hàng với 3 ô nhập <see cref="InputBox"/> thật (Bàn từ số, Bàn đến số, Bắt đầu bằng)
    /// và nhãn "Dữ liệu mẫu" chỉ đọc tự cập nhật khi gõ (ví dụ "B01 ... B12").
    /// Ô "Chiều dài vùng số" tự cập nhật bằng số chữ số của DENSO lớn nhất; số được đệm 0 theo độ dài này.
    /// Bấm Thực hiện: kiểm tra TOÀN BỘ trước khi ghi dòng đầu (trùng trong DB / trùng trong lần sinh);
    /// TUSO = DENSO sinh đúng 1 bàn (Q6), TUSO &gt; DENSO báo lỗi "Khoảng số không hợp lệ".
    /// Bàn mới: CACHTINHGIO = theo khu vực, DONGIA = 0, TIENMOBAN = 0.
    /// </summary>
    internal sealed class QuickAddRoomDialog : ThemedDialog
    {
        internal sealed class AreaInputRow
        {
            public string AreaId { get; internal set; }
            public string AreaName { get; internal set; }
            public Panel RowPanel { get; internal set; }
            public Label NameLabel { get; internal set; }
            public InputBox FromBox { get; internal set; }
            public InputBox ToBox { get; internal set; }
            public InputBox PrefixBox { get; internal set; }
            public Label PreviewLabel { get; internal set; }
            internal bool PreviewIsError { get; set; }
        }

        private readonly UserSession _session;
        private readonly RoomRepository _roomRepo;
        private readonly List<AreaRow> _areas = new List<AreaRow>();
        private readonly List<AreaInputRow> _rows = new List<AreaInputRow>();
        private readonly Font _bodyFont;
        private readonly Font _headerFont;

        private readonly Panel _listHost = new Panel { Dock = DockStyle.Fill, Padding = new Padding(1) };
        private readonly Panel _headerRow = new Panel { Dock = DockStyle.Top, Tag = "header" };
        private readonly Label[] _headerLabels = new Label[5];
        private readonly Panel _rowsScroll = new Panel { Dock = DockStyle.Fill, AutoScroll = true };
        private readonly Panel _bottomPanel = new Panel { Dock = DockStyle.Bottom };
        private readonly Label _lblDigits = new Label { Text = "Chiều dài vùng số", AutoSize = false, TabStop = false, TextAlign = ContentAlignment.MiddleLeft };
        private readonly NumberBox _digitLength = new NumberBox();
        private readonly FlatButton _btnRun;
        private readonly int _rowHeight;
        private readonly int _inputHeight;
        private bool _loading;
        private bool _layouting;

        internal NumberBox DigitLengthBoxForTest { get { return _digitLength; } }
        internal IList<AreaInputRow> RowsForTest { get { return _rows; } }
        internal FlatButton RunButtonForTest { get { return _btnRun; } }

        /// <summary>Số bàn đã tạo (0 nếu hủy/lỗi).</summary>
        public int CreatedCount { get; private set; }

        public QuickAddRoomDialog(UserSession session)
            : base("THÊM NHANH BÀN VÀ KHU VỰC", "Thêm nhanh bàn theo khoảng số cho nhiều khu vực", 700, 460)
        {
            _session = session;
            _roomRepo = new RoomRepository(session.DatabasePath);
            _areas.AddRange(new AreaRepository(session.DatabasePath).LoadAll());

            float s = Dpi;
            float bodySize = ThemeManager.BodyFontSize;
            _bodyFont = AppFonts.Body(bodySize);
            _headerFont = AppFonts.Bold(bodySize);
            _inputHeight = Math.Max(32, (int)Math.Round(34 * s));
            _rowHeight = Math.Max(42, (int)Math.Round(46 * s));

            FlatButton exit = AddButton("Đóng", null, delegate { Close(); });
            _btnRun = AddButton("Thực hiện", "primary", delegate { Run(); });
            CancelButton = exit;

            BuildBottomBar(s);
            BuildListArea(s);

            Body.Controls.Add(_listHost);
            Body.Controls.Add(_bottomPanel);
            _listHost.BringToFront();

            foreach (AreaRow a in _areas)
                AppendAreaRow(a.Id, a.Name ?? "");
            LayoutColumns();

            if (_areas.Count == 0)
            {
                _btnRun.Enabled = false;
                Msg.Warning(this, "Chưa có khu vực nào. Hãy tạo khu vực trước.");
            }

            Shown += delegate
            {
                LayoutColumns();
                if (_rows.Count > 0)
                    _rows[0].FromBox.Inner.Focus();
            };
        }

        private void BuildBottomBar(float s)
        {
            _bottomPanel.Height = (int)Math.Round(42 * s);
            _bottomPanel.TabIndex = 1;
            _lblDigits.Font = _bodyFont;
            int lblW = Math.Max((int)Math.Round(132 * s),
                TextRenderer.MeasureText(_lblDigits.Text, _bodyFont).Width + (int)Math.Round(12 * s));
            int numH = Math.Max(26, (int)Math.Round(28 * s));
            int numY = Math.Max(0, (_bottomPanel.Height - numH) / 2);
            _lblDigits.SetBounds((int)Math.Round(2 * s), 0, lblW, _bottomPanel.Height);
            _digitLength.Font = _bodyFont;
            _digitLength.SetBounds(_lblDigits.Right + (int)Math.Round(8 * s), numY, (int)Math.Round(76 * s), numH);
            _digitLength.Minimum = 1m;
            _digitLength.Maximum = 10m;
            _digitLength.Value = 2m;
            _digitLength.TabIndex = 0;
            _digitLength.ValueChanged += delegate { if (!_loading) RefreshPreviews(); };
            _bottomPanel.Controls.Add(_lblDigits);
            _bottomPanel.Controls.Add(_digitLength);
        }

        private void BuildListArea(float s)
        {
            _listHost.TabIndex = 0;
            _listHost.Paint += OnListHostPaint;
            _headerRow.Height = (int)Math.Round(34 * s);

            string[] headers = { "Khu vực", "Bàn từ số", "Bàn đến số", "Bắt đầu bằng", "Dữ liệu mẫu" };
            for (int i = 0; i < headers.Length; i++)
            {
                var lbl = new Label
                {
                    Text = headers[i], Tag = "header", Font = _headerFont,
                    AutoSize = false, UseMnemonic = false, TabStop = false, TextAlign = ContentAlignment.MiddleLeft
                };
                _headerLabels[i] = lbl;
                _headerRow.Controls.Add(lbl);
            }

            _rowsScroll.TabIndex = 0;
            _rowsScroll.HorizontalScroll.Enabled = false;
            _rowsScroll.HorizontalScroll.Visible = false;
            _rowsScroll.SizeChanged += delegate { LayoutColumns(); };
            _rowsScroll.Layout += delegate { LayoutColumns(); };

            _listHost.Controls.Add(_rowsScroll);
            _listHost.Controls.Add(_headerRow);
            _rowsScroll.BringToFront();
        }

        private AreaInputRow AppendAreaRow(string areaId, string areaName)
        {
            var rowPanel = new Panel { Height = _rowHeight, TabStop = false, TabIndex = _rows.Count };
            rowPanel.Paint += OnRowPanelPaint;

            var lblArea = new Label
            {
                Text = areaName ?? "", Font = _bodyFont, AutoSize = false, AutoEllipsis = true,
                UseMnemonic = false, TabStop = false, TextAlign = ContentAlignment.MiddleLeft
            };
            var txtFrom = CreateCellInput("VD: 1", 0);
            var txtTo = CreateCellInput("VD: 12", 1);
            var txtPrefix = CreateCellInput("VD: B", 2);
            var lblPreview = new Label
            {
                Text = "", Font = _bodyFont, Tag = "muted", AutoSize = false, AutoEllipsis = true,
                UseMnemonic = false, TabStop = false, TextAlign = ContentAlignment.MiddleLeft
            };

            var row = new AreaInputRow
            {
                AreaId = areaId, AreaName = areaName ?? "", RowPanel = rowPanel, NameLabel = lblArea,
                FromBox = txtFrom, ToBox = txtTo, PrefixBox = txtPrefix, PreviewLabel = lblPreview
            };

            txtFrom.TextChanged += delegate { OnInputsChanged(false); };
            txtTo.TextChanged += delegate { OnInputsChanged(true); };
            txtPrefix.TextChanged += delegate { OnInputsChanged(false); };
            txtFrom.Enter += delegate { _rowsScroll.ScrollControlIntoView(rowPanel); };
            txtTo.Enter += delegate { _rowsScroll.ScrollControlIntoView(rowPanel); };
            txtPrefix.Enter += delegate { _rowsScroll.ScrollControlIntoView(rowPanel); };

            rowPanel.Controls.AddRange(new Control[] { lblArea, txtFrom, txtTo, txtPrefix, lblPreview });
            _rows.Add(row);
            _rowsScroll.Controls.Add(rowPanel);
            return row;
        }

        private InputBox CreateCellInput(string placeholder, int tabIndex)
        {
            var box = new InputBox { Placeholder = placeholder, TabStop = true, TabIndex = tabIndex, Height = _inputHeight };
            box.Inner.Font = _bodyFont;
            return box;
        }

        /// <summary>Thêm một hàng khu vực thật (dùng cho selftest kiểm trùng cùng khu vực).</summary>
        internal AreaInputRow AddRowForTest(string areaId, string areaName, string fromText, string toText, string prefixText)
        {
            AreaInputRow row = AppendAreaRow(areaId, areaName);
            ApplyRowTheme(row, ThemeManager.Current, Draw.StrongBorder(ThemeManager.Current));
            LayoutColumns();
            row.FromBox.Text = fromText ?? "";
            row.ToBox.Text = toText ?? "";
            row.PrefixBox.Text = prefixText ?? "";
            return row;
        }

        private void LayoutColumns()
        {
            if (_layouting || IsDisposed)
                return;
            int contentW = _rowsScroll.ClientSize.Width;
            if (contentW <= 40)
                return;

            _layouting = true;
            try
            {
                float s = Dpi;
                int padX = (int)Math.Round(10 * s);
                int gap = (int)Math.Round(8 * s);
                int headerPad = (int)Math.Round(12 * s);

                int fromW = Math.Max((int)Math.Round(90 * s), TextRenderer.MeasureText(_headerLabels[1].Text, _headerFont).Width + headerPad);
                int toW = Math.Max((int)Math.Round(90 * s), TextRenderer.MeasureText(_headerLabels[2].Text, _headerFont).Width + headerPad);
                int prefixW = Math.Max((int)Math.Round(110 * s), TextRenderer.MeasureText(_headerLabels[3].Text, _headerFont).Width + headerPad);
                int areaW = Math.Max((int)Math.Round(140 * s), Math.Min((int)Math.Round(170 * s), contentW / 4));

                int fixedW = padX * 2 + gap * 4 + areaW + fromW + toW + prefixW;
                int previewW = Math.Max((int)Math.Round(100 * s), contentW - fixedW);

                int x0 = padX;
                int x1 = x0 + areaW + gap;
                int x2 = x1 + fromW + gap;
                int x3 = x2 + toW + gap;
                int x4 = x3 + prefixW + gap;

                int hdrH = _headerRow.Height;
                _headerLabels[0].SetBounds(x0, 0, areaW, hdrH);
                _headerLabels[1].SetBounds(x1, 0, fromW, hdrH);
                _headerLabels[2].SetBounds(x2, 0, toW, hdrH);
                _headerLabels[3].SetBounds(x3, 0, prefixW, hdrH);
                _headerLabels[4].SetBounds(x4, 0, previewW, hdrH);

                int scrollOffsetY = _rowsScroll.AutoScrollPosition.Y;
                int inputY = Math.Max(2, (_rowHeight - _inputHeight) / 2);
                for (int i = 0; i < _rows.Count; i++)
                {
                    AreaInputRow row = _rows[i];
                    row.RowPanel.SetBounds(0, scrollOffsetY + i * _rowHeight, contentW, _rowHeight);
                    row.NameLabel.SetBounds(x0, 0, areaW, _rowHeight - 1);
                    row.FromBox.SetBounds(x1, inputY, fromW, _inputHeight);
                    row.ToBox.SetBounds(x2, inputY, toW, _inputHeight);
                    row.PrefixBox.SetBounds(x3, inputY, prefixW, _inputHeight);
                    row.PreviewLabel.SetBounds(x4, 0, previewW, _rowHeight - 1);
                }

                Size minSize = new Size(0, _rows.Count * _rowHeight);
                if (_rowsScroll.AutoScrollMinSize != minSize)
                    _rowsScroll.AutoScrollMinSize = minSize;
            }
            finally
            {
                _layouting = false;
            }
        }

        private void OnListHostPaint(object sender, PaintEventArgs e)
        {
            using (var pen = new Pen(Draw.FieldBorder(ThemeManager.Current), 1f))
                e.Graphics.DrawRectangle(pen, 0, 0, _listHost.Width - 1, _listHost.Height - 1);
        }

        private void OnRowPanelPaint(object sender, PaintEventArgs e)
        {
            var panel = sender as Panel;
            if (panel == null)
                return;
            ThemeTokens t = ThemeManager.Current;
            Color lineColor = Draw.Mix(t.Border, t.Surface, 0.4f);
            using (var pen = new Pen(lineColor, 1f))
                e.Graphics.DrawLine(pen, 0, panel.Height - 1, panel.Width - 1, panel.Height - 1);
        }

        private void OnInputsChanged(bool toChanged)
        {
            if (_loading)
                return;
            if (toChanged)
            {
                // DENSO đổi → chiều dài số tự cập nhật bằng số chữ số của DENSO lớn nhất (1.4).
                int maxDen = 0;
                foreach (AreaInputRow r in _rows)
                {
                    int to;
                    if (TryInt(r.ToBox.Text, out to) && to > maxDen)
                        maxDen = to;
                }
                _loading = true;
                try
                {
                    _digitLength.Value = Math.Max(1, RoomRules.DigitsOf(maxDen));
                }
                finally
                {
                    _loading = false;
                }
            }
            RefreshPreviews();
        }

        private void RefreshPreviews()
        {
            int digits = (int)_digitLength.Value;
            ThemeTokens t = ThemeManager.Current;
            foreach (AreaInputRow r in _rows)
            {
                int from = 0, to = 0;
                bool hasFrom = TryInt(r.FromBox.Text, out from);
                bool hasTo = TryInt(r.ToBox.Text, out to);
                if (!hasFrom || !hasTo)
                {
                    r.PreviewIsError = false;
                    r.PreviewLabel.Text = "";
                    r.PreviewLabel.ForeColor = t.TextMuted;
                    continue;
                }
                string rangeError = RoomRules.ValidateRange(from, to);
                if (rangeError != null)
                {
                    r.PreviewIsError = true;
                    r.PreviewLabel.Text = rangeError;
                    r.PreviewLabel.ForeColor = t.Danger;
                    continue;
                }
                string prefix = (r.PrefixBox.Text ?? "").Trim();
                r.PreviewIsError = false;
                r.PreviewLabel.Text = RoomRules.PreviewNames(RoomRules.GenerateNames(prefix, from, to, digits));
                r.PreviewLabel.ForeColor = t.TextMuted;
            }
        }

        private static bool TryInt(string v, out int n)
        {
            n = 0;
            if (string.IsNullOrEmpty(v))
                return false;
            return int.TryParse(v, NumberStyles.Integer, CultureInfo.InvariantCulture, out n);
        }

        private void FocusInput(AreaInputRow row, InputBox box)
        {
            if (row == null || box == null)
                return;
            _rowsScroll.ScrollControlIntoView(row.RowPanel);
            box.Inner.Focus();
            box.Inner.SelectAll();
        }

        private void Run()
        {
            // Thêm nhanh theo quyền Thêm (quyết định 21/11) — tự kiểm, không chỉ dựa vào nút ở CatalogView.
            if (!AppSession.Can(RoomRules.FunctionName, RoleModes.Add))
            {
                Msg.Warning(this, "Bạn không có quyền thêm bàn.");
                return;
            }
            var requests = new List<QuickAddRequest>();
            int digits = (int)_digitLength.Value;
            foreach (AreaInputRow r in _rows)
            {
                string areaId = r.AreaId;
                if (string.IsNullOrEmpty(areaId))
                    continue;
                string fromText = r.FromBox.Text ?? "";
                string toText = r.ToBox.Text ?? "";
                bool hasFrom = fromText.Trim().Length > 0;
                bool hasTo = toText.Trim().Length > 0;
                if (!hasFrom && !hasTo)
                    continue; // Dòng không nhập gì → bỏ qua.
                int from = 0, to = 0;
                bool validFrom = hasFrom && TryInt(fromText, out from);
                bool validTo = hasTo && TryInt(toText, out to);
                if (!validFrom || !validTo)
                {
                    Msg.Warning(this, "Nhập đủ số bắt đầu và số kết thúc cho khu vực '" + r.AreaName + "'.");
                    FocusInput(r, !validFrom ? r.FromBox : r.ToBox);
                    return;
                }
                string rangeError = RoomRules.ValidateRange(from, to);
                if (rangeError != null)
                {
                    Msg.Warning(this, rangeError);
                    FocusInput(r, r.ToBox);
                    return;
                }
                string prefix = r.PrefixBox.Text ?? "";
                List<string> names = RoomRules.GenerateNames(prefix.Trim(), from, to, digits);
                requests.Add(new QuickAddRequest { AreaId = areaId, Names = names });
            }
            if (requests.Count == 0)
            {
                Msg.Warning(this, "Chưa nhập khoảng số cho khu vực nào.");
                if (_rows.Count > 0)
                    FocusInput(_rows[0], _rows[0].FromBox);
                return;
            }
            // Trùng trong cùng khu vực của lần sinh → dừng trước khi ghi (khác khu vực được phép trùng).
            string dup = RoomRules.FindBatchDuplicate(requests);
            if (dup != null)
            {
                Msg.Warning(this, RoomText.QuickAddDuplicate(dup));
                return;
            }
            // Repo kiểm trùng trong DB rồi ghi tất cả trong một transaction (2.2/3.11).
            QuickAddResult result;
            try
            {
                result = _roomRepo.QuickAddRooms(
                    requests,
                    AppSession.UserId,
                    createdNames => AuditText.RoomsQuickAddedEntries(_session.DatabasePath, _session, null, createdNames));
            }
            catch (DataAccessException ex)
            {
                Msg.Error(this, "Không ghi được dữ liệu: " + UserError.Text(ex));
                return;
            }
            if (!result.Ok)
            {
                Msg.Warning(this, result.ErrorMessage);
                return;
            }
            CreatedCount = result.CreatedCount;
            DialogResult = DialogResult.OK;
            Close();
        }

        protected override void ApplyDialogTheme()
        {
            base.ApplyDialogTheme();
            ThemeTokens t = ThemeManager.Current;
            Color border = Draw.StrongBorder(t);
            _listHost.BackColor = t.Surface;
            _rowsScroll.BackColor = t.Surface;
            for (int i = 0; i < _rows.Count; i++)
                ApplyRowTheme(_rows[i], t, border);
            _listHost.Invalidate(true);
        }

        private static void ApplyRowTheme(AreaInputRow row, ThemeTokens t, Color border)
        {
            row.RowPanel.BackColor = t.Surface;
            row.NameLabel.ForeColor = t.Text;
            ThemeApplier.ApplyInput(row.FromBox, t, t.Surface, border);
            ThemeApplier.ApplyInput(row.ToBox, t, t.Surface, border);
            ThemeApplier.ApplyInput(row.PrefixBox, t, t.Surface, border);
            row.PreviewLabel.ForeColor = row.PreviewIsError ? t.Danger : t.TextMuted;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _bodyFont.Dispose();
                _headerFont.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
