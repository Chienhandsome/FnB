using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Theme;

namespace Kazuko_FnB.UI.Touch
{
    /// <summary>
    /// Hộp chọn mục danh mục cảm ứng dùng chung cho các trường lookup trên form khách hàng cảm ứng
    /// (Nhóm khách hàng, Nhân viên, Tỉnh thành, Giá bán, Thẻ trả trước).
    /// Hỗ trợ tùy chọn cho phép bỏ chọn (Xóa trống) và hook PromptOverrideForTest cho selftest.
    /// </summary>
    internal sealed class TouchLookupPickerDialog : BaseForm
    {
        internal static Func<string, IList<LookupItem>, string, bool, Tuple<bool, string>> PromptOverrideForTest { get; set; }

        private readonly bool _allowClear;
        private readonly bool _built;
        private readonly Panel _header = new Panel();
        private readonly Label _lblTitle = new Label();
        private readonly TouchPagedGrid _grid = new TouchPagedGrid(2, 5, 0.5f);
        private readonly TouchButton _btnClear = new TouchButton { Text = "XÓA TRỐNG" };
        private readonly TouchButton _btnCancel = new TouchButton { Text = "HỦY BỎ" };
        private readonly Font _titleFont;
        private readonly Font _btnFont;

        public string SelectedId { get; private set; }
        internal TouchPagedGrid GridForTest { get { return _grid; } }
        internal TouchButton ClearButtonForTest { get { return _btnClear; } }
        internal TouchButton CancelButtonForTest { get { return _btnCancel; } }

        public TouchLookupPickerDialog(string title, IList<LookupItem> items, string currentId, bool allowClear)
        {
            _allowClear = allowClear;

            Text = title ?? "CHỌN DỮ LIỆU";
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterParent;
            DoubleBuffered = true;
            KeyPreview = true;
            BackColor = TouchPalette.PayBackground;

            float s = DeviceDpi / 96f;
            Size = new Size(Math.Min(1200, (int)(660 * s)), Math.Min(680, (int)(500 * s)));

            _titleFont = TouchPalette.CreateHeadingFont(2f, FontStyle.Bold);
            _btnFont = TouchPalette.CreateHeadingFont(1.5f, FontStyle.Bold);

            _header.BackColor = TouchPalette.PayHeaderBack;
            _lblTitle.Text = (title ?? "CHỌN DỮ LIỆU").ToUpper();
            _lblTitle.Font = _titleFont;
            _lblTitle.ForeColor = TouchPalette.TextLight;
            _lblTitle.BackColor = TouchPalette.PayHeaderBack;
            _lblTitle.TextAlign = ContentAlignment.MiddleCenter;
            _lblTitle.AutoEllipsis = true;
            _header.Controls.Add(_lblTitle);

            _grid.SurfaceBackColor = TouchPalette.PayBackground;
            _grid.EmptyText = "Không có dữ liệu để chọn.";
            var tiles = new List<TouchGridTile>();
            if (items != null)
            {
                for (int i = 0; i < items.Count; i++)
                {
                    LookupItem item = items[i];
                    if (item == null)
                        continue;
                    tiles.Add(new TouchGridTile
                    {
                        Tag = item,
                        Title = item.Name ?? "",
                        BackColor = TouchPalette.NumpadKeyBack,
                        ForeColor = TouchPalette.TextLight,
                        IsSelected = !string.IsNullOrEmpty(currentId)
                            && string.Equals(item.Id, currentId, StringComparison.Ordinal)
                    });
                }
            }
            _grid.SetItems(tiles, true);
            _grid.TileTapped += delegate(object sender, TouchTileTapEventArgs e)
            {
                var picked = e.Tile != null ? e.Tile.Tag as LookupItem : null;
                if (picked == null)
                    return;
                SelectedId = picked.Id;
                DialogResult = DialogResult.OK;
                Close();
            };

            _btnClear.Font = _btnFont;
            _btnClear.FillColor = TouchPalette.PayClosePrintBack;
            _btnClear.ForeColor = TouchPalette.TextLight;
            _btnClear.Visible = _allowClear;
            _btnClear.Click += delegate
            {
                SelectedId = null;
                DialogResult = DialogResult.OK;
                Close();
            };

            _btnCancel.Font = _btnFont;
            _btnCancel.FillColor = TouchPalette.PayCancelBack;
            _btnCancel.ForeColor = TouchPalette.TextLight;
            _btnCancel.Click += delegate { DialogResult = DialogResult.Cancel; Close(); };

            Controls.AddRange(new Control[] { _header, _grid, _btnClear, _btnCancel });
            _built = true;
            PerformLayout();
        }

        public static bool Ask(
            IWin32Window owner,
            string title,
            IList<LookupItem> items,
            string currentId,
            bool allowClear,
            out string selectedId,
            bool suppressPopup = false)
        {
            if (PromptOverrideForTest != null)
            {
                Tuple<bool, string> r = PromptOverrideForTest(title, items, currentId, allowClear);
                selectedId = r != null ? r.Item2 : null;
                return r != null && r.Item1;
            }
            if (suppressPopup)
            {
                selectedId = null;
                return false;
            }
            using (var dlg = new TouchLookupPickerDialog(title, items, currentId, allowClear))
            {
                if (dlg.ShowDialog(owner) == DialogResult.OK)
                {
                    selectedId = dlg.SelectedId;
                    return true;
                }
                selectedId = null;
                return false;
            }
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Escape)
            {
                DialogResult = DialogResult.Cancel;
                Close();
            }
        }

        protected override void OnLayout(LayoutEventArgs levent)
        {
            base.OnLayout(levent);
            if (!_built || ClientSize.Width < 200 || ClientSize.Height < 200)
                return;
            float s = DeviceDpi / 96f;
            int pad = Math.Max(8, (int)(10 * s));
            int gap = Math.Max(6, (int)(8 * s));
            int headerH = Math.Max(40, (int)(44 * s));
            int btnH = Math.Max(46, (int)(50 * s));
            int innerW = ClientSize.Width - pad * 2;

            _header.SetBounds(pad, pad, innerW, headerH);
            _lblTitle.SetBounds(pad, 0, Math.Max(40, innerW - pad * 2), headerH);

            int btnY = ClientSize.Height - pad - btnH;
            if (_allowClear)
            {
                int halfW = (innerW - gap) / 2;
                _btnClear.SetBounds(pad, btnY, halfW, btnH);
                _btnCancel.SetBounds(pad + halfW + gap, btnY, innerW - halfW - gap, btnH);
            }
            else
            {
                _btnCancel.SetBounds(pad, btnY, innerW, btnH);
            }

            _grid.SetBounds(pad, _header.Bottom + gap, innerW, Math.Max(80, btnY - _header.Bottom - gap * 2));
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            using (var pen = new Pen(TouchPalette.PayHeaderBack, 2f))
                e.Graphics.DrawRectangle(pen, 1, 1, ClientSize.Width - 2, ClientSize.Height - 2);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _titleFont.Dispose();
                _btnFont.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
