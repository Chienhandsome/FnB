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
    /// Hộp "Tách món" (docs/specs/tach-ban.md §2 bước 2): mỗi dòng bill nguồn một hàng gồm Tên món, Đơn giá, nút −/+ và ô SL tách / SL dòng,
    /// Thành tiền tách. Dưới cùng: tổng tiền hàng tách và tổng còn lại ở bàn gốc. Dòng không tách được hiện mờ, tooltip lý do.
    /// </summary>
    internal sealed class SplitTableDialog : ThemedDialog
    {
        private sealed class RowCtl
        {
            public ServiceOrderLine Line;
            public NumberBox Qty;
            public Label Amount;
            public bool Splittable;
        }

        private readonly List<RowCtl> _rows = new List<RowCtl>();
        private readonly ServiceOrderHeader _bill;
        private readonly Panel _list = new Panel { Dock = DockStyle.Fill, AutoScroll = true };
        private readonly Label _lblSplit = new Label { AutoSize = true };
        private readonly Label _lblRemain = new Label { AutoSize = true };
        private readonly Label _lblNote = new Label { AutoSize = true, Text = "Giảm giá cả hóa đơn ở lại bàn gốc." };
        private readonly ToolTip _tip = new ToolTip();
        private readonly FlatButton _btnOk;
        private readonly Font _bodyFont;
        private readonly Font _headingFont;

        /// <summary>Các dòng đã chọn tách (SL &gt; 0), sau khi bấm Xác nhận.</summary>
        public List<SplitLinePick> Picks { get; private set; }

        public SplitTableDialog(ServiceOrderHeader bill, string sourceTableName, string targetTableName)
            : base("TÁCH MÓN", string.Format("Tách món từ bàn '{0}' sang bàn '{1}'.", sourceTableName ?? "", targetTableName ?? ""), 760, 560)
        {
            _bill = bill;
            Picks = new List<SplitLinePick>();
            float s = Dpi;
            _bodyFont = new Font(ThemeManager.BodyFontName, ThemeManager.BodyFontSize);
            _headingFont = new Font(ThemeManager.HeadingFontName, ThemeManager.BodyFontSize, FontStyle.Bold);

            int btnH = Math.Max((int)(44 * s), 44);
            FooterPanel.Height = Math.Max((int)(64 * s), btnH + (int)(20 * s));
            FlatButton cancelBtn = AddButton("Hủy", null, delegate { DialogResult = DialogResult.Cancel; Close(); });
            cancelBtn.Height = btnH;
            CancelButton = cancelBtn;
            _btnOk = AddButton("Xác nhận", "primary", delegate { Accept(); });
            _btnOk.Height = btnH;
            FlatButton allBtn = AddButton("Tách hết", null, delegate { SetAllMax(); });
            allBtn.Height = btnH;

            BuildRows(s);
            Panel summary = BuildSummary(s);
            Body.Controls.Add(_list);
            Body.Controls.Add(summary);
            Recalc();
            ApplyDialogTheme();
        }

        private void BuildRows(float s)
        {
            int rowH = Math.Max((int)(44 * s), 44);
            var table = new TableLayoutPanel { Dock = DockStyle.Top, AutoSize = true, ColumnCount = 6, Padding = new Padding((int)(4 * s)) };
            table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            table.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 100 * s));
            table.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, rowH + 4 * s));
            table.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 150 * s));
            table.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, rowH + 4 * s));
            table.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 110 * s));
            table.RowStyles.Add(new RowStyle(SizeType.Absolute, (int)(32 * s)));
            AddHeader(table, "Tên món", 0, ContentAlignment.MiddleLeft);
            AddHeader(table, "Đơn giá", 1, ContentAlignment.MiddleRight);
            AddHeader(table, "SL tách / SL dòng", 3, ContentAlignment.MiddleCenter);
            AddHeader(table, "Thành tiền tách", 5, ContentAlignment.MiddleRight);

            int r = 1;
            foreach (ServiceOrderLine line in _bill.Lines ?? new List<ServiceOrderLine>())
            {
                if (line.IsMaterialExport)
                    continue;
                string reason = TableSplitRules.NotSplittableReason(line);
                var row = new RowCtl { Line = line, Splittable = reason == null };
                table.RowStyles.Add(new RowStyle(SizeType.Absolute, rowH));
                var name = new Label { Text = (line.IsComboChild ? "   └ " : "") + line.ItemName, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, AutoEllipsis = true, Font = _bodyFont };
                var price = new Label { Text = NumberInput.FormatForDisplay(line.UnitPrice, 0, true), Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleRight, Font = _bodyFont };
                row.Amount = new Label { Text = "0", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleRight, Font = _bodyFont };
                table.Controls.Add(name, 0, r);
                table.Controls.Add(price, 1, r);
                table.Controls.Add(row.Amount, 5, r);
                if (row.Splittable)
                {
                    row.Qty = new NumberBox { Minimum = 0m, Maximum = line.Quantity, DecimalPlaces = 2, Value = 0m, Font = _bodyFont, Width = (int)(70 * s) };
                    var max = new Label { Text = "/ " + NumberInput.FormatForDisplay(line.Quantity, 2, true), AutoSize = true, TextAlign = ContentAlignment.MiddleLeft, Font = _bodyFont, Anchor = AnchorStyles.Left };
                    var cell = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false, Padding = new Padding(0, (int)(8 * s), 0, 0) };
                    cell.Controls.Add(row.Qty);
                    cell.Controls.Add(max);
                    RowCtl captured = row;
                    row.Qty.ValueChanged += delegate { Recalc(); };
                    table.Controls.Add(StepButton("−", rowH, delegate { Step(captured, -1m); }), 2, r);
                    table.Controls.Add(cell, 3, r);
                    table.Controls.Add(StepButton("+", rowH, delegate { Step(captured, 1m); }), 4, r);
                }
                else
                {
                    var muted = new Label { Text = "— / " + NumberInput.FormatForDisplay(line.Quantity, 2, true), Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter, Font = _bodyFont, Tag = "muted" };
                    table.Controls.Add(muted, 3, r);
                    name.Tag = "muted";
                    price.Tag = "muted";
                    foreach (Control c in new Control[] { name, price, muted })
                        _tip.SetToolTip(c, reason);
                }
                _rows.Add(row);
                r++;
            }
            table.RowCount = r;
            _list.Controls.Add(table);
        }

        private void AddHeader(TableLayoutPanel table, string text, int col, ContentAlignment align)
        {
            table.Controls.Add(new Label { Text = text, Dock = DockStyle.Fill, TextAlign = align, Font = _headingFont, AutoSize = false }, col, 0);
        }

        private FlatButton StepButton(string text, int size, EventHandler onClick)
        {
            var b = new FlatButton { Text = text, Size = new Size(size, size), Font = _headingFont, Anchor = AnchorStyles.None };
            b.Click += onClick;
            return b;
        }

        private Panel BuildSummary(float s)
        {
            var panel = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = (int)(84 * s), FlowDirection = FlowDirection.TopDown, WrapContents = false, Padding = new Padding((int)(8 * s), (int)(4 * s), 0, 0) };
            _lblSplit.Font = _headingFont;
            _lblRemain.Font = _headingFont;
            _lblNote.Font = _bodyFont;
            panel.Controls.Add(_lblSplit);
            panel.Controls.Add(_lblRemain);
            panel.Controls.Add(_lblNote);
            return panel;
        }

        private static void Step(RowCtl row, decimal delta)
        {
            decimal v = row.Qty.Value + delta;
            if (v < 0m)
                v = 0m;
            if (v > row.Qty.Maximum)
                v = row.Qty.Maximum;
            row.Qty.Value = v;
        }

        private void SetAllMax()
        {
            foreach (RowCtl row in _rows)
            {
                if (row.Qty != null)
                    row.Qty.Value = row.Qty.Maximum;
            }
        }

        private void Recalc()
        {
            decimal split = 0m;
            decimal total = 0m;
            bool any = false;
            foreach (RowCtl row in _rows)
            {
                if (!row.Line.IsComboChild && !row.Line.IsPromoGift)
                    total += row.Line.Amount;
                decimal q = row.Qty != null ? row.Qty.Value : 0m;
                decimal amt = TableSplitRules.MovedAmount(row.Line, q);
                row.Amount.Text = NumberInput.FormatForDisplay(amt, 0, true);
                split += amt;
                any |= q > 0m;
            }
            _lblSplit.Text = "Tổng tiền hàng tách: " + NumberInput.FormatForDisplay(split, 0, true);
            _lblRemain.Text = "Tổng còn lại ở bàn gốc: " + NumberInput.FormatForDisplay(total - split, 0, true);
            _btnOk.Enabled = any;
        }

        private void Accept()
        {
            var picks = new List<SplitLinePick>();
            foreach (RowCtl row in _rows)
            {
                if (row.Qty != null && row.Qty.Value > 0m)
                    picks.Add(new SplitLinePick { LineId = row.Line.Id, Quantity = row.Qty.Value });
            }
            if (picks.Count == 0)
            {
                Msg.Warning(this, SplitTableText.NothingSelected);
                return;
            }
            Picks = picks;
            DialogResult = DialogResult.OK;
            Close();
        }

        protected override void ApplyDialogTheme()
        {
            base.ApplyDialogTheme();
            ThemeTokens t = ThemeManager.Current;
            if (_list == null)
                return;
            _lblNote.ForeColor = t.TextMuted;
            _lblSplit.ForeColor = t.Primary;
            _lblRemain.ForeColor = t.Text;
            MuteRows(_list, t);
        }

        private static void MuteRows(Control root, ThemeTokens t)
        {
            foreach (Control c in root.Controls)
            {
                if (c is Label && "muted".Equals(c.Tag))
                    c.ForeColor = t.TextMuted;
                MuteRows(c, t);
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _tip.Dispose();
                _bodyFont.Dispose();
                _headingFont.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
