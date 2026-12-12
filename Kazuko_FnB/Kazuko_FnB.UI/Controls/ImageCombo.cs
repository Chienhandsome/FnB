using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Infrastructure;
using Kazuko_FnB.Theme;

namespace Kazuko_FnB.UI.Controls
{
    internal sealed class ImageEntry
    {
        public string Id;
        public string Name;
        public Bitmap Thumb;
    }

    /// <summary>
    /// Ô chọn ảnh từ thư viện (SIMAGE): hiện ảnh đang chọn, bấm mở bảng ảnh dạng lưới
    /// (<see cref="ImageGridPanel"/>). Giá trị = ID ảnh (null/"" = không chọn).
    /// </summary>
    internal sealed class ImageCombo : Control
    {
        private const int ThumbSize96 = 32;

        private readonly List<ImageEntry> _entries = new List<ImageEntry>();
        private int _index;
        private ToolStripDropDown _drop;
        private ImageGridPanel _panel;
        private int _closedTick;

        public event EventHandler SelectedIndexChanged;

        public ImageCombo()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer
                | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
            TabStop = true;
            Cursor = Cursors.Hand;
        }

        public void Load(IEnumerable<ImageRecord> images, int thumbSize)
        {
            int size = Math.Max(thumbSize, ThumbSize96 * DeviceDpi / 96);
            DisposeThumbs();
            _entries.Clear();
            _entries.Add(new ImageEntry { Id = "", Name = "" });
            foreach (ImageRecord r in images)
                _entries.Add(new ImageEntry { Id = r.Id, Name = r.Name, Thumb = ImageUtil.Thumb(r.Data, size) });
            _index = 0;
            Invalidate();
        }

        public string SelectedId
        {
            get { return _index >= 0 && _index < _entries.Count ? _entries[_index].Id : ""; }
            set
            {
                int found = 0;
                for (int i = 0; i < _entries.Count; i++)
                    if (string.Equals(_entries[i].Id, value ?? "", StringComparison.OrdinalIgnoreCase))
                    {
                        found = i;
                        break;
                    }
                SetIndex(found);
            }
        }

        private void SetIndex(int index)
        {
            if (index == _index)
                return;
            _index = index;
            Invalidate();
            if (SelectedIndexChanged != null)
                SelectedIndexChanged(this, EventArgs.Empty);
        }

        private void Open()
        {
            if (!Enabled || _entries.Count == 0)
                return;
            if (_drop == null)
            {
                _panel = new ImageGridPanel(DeviceDpi / 96f);
                _panel.Picked += delegate(int i)
                {
                    _drop.Close();
                    SetIndex(i);
                    Focus();
                };
                _panel.Cancelled += delegate
                {
                    _drop.Close();
                    Focus();
                };
                _drop = new ToolStripDropDown { Padding = Padding.Empty };
                _drop.Items.Add(new ToolStripControlHost(_panel) { Margin = Padding.Empty, Padding = Padding.Empty, AutoSize = false, Size = _panel.Size });
                _drop.Closed += delegate { _closedTick = Environment.TickCount; };
            }
            _panel.Bind(_entries, _index);
            Rectangle wa = Screen.FromControl(this).WorkingArea;
            if (PointToScreen(new Point(0, Height)).Y + _panel.Height > wa.Bottom)
                _drop.Show(this, Point.Empty, ToolStripDropDownDirection.AboveRight);
            else
                _drop.Show(this, new Point(0, Height));
            _panel.FocusSearch();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left)
                return;
            // Bấm lại vào ô khi bảng đang mở: bảng vừa tự đóng thì không mở lại.
            bool justClosed = _drop != null && unchecked(Environment.TickCount - _closedTick) < 250;
            Focus();
            if (!justClosed)
                Open();
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (Focused && (keyData == Keys.F4 || keyData == Keys.Space || keyData == (Keys.Alt | Keys.Down)))
            {
                Open();
                return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
        protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }
        protected override void OnEnabledChanged(EventArgs e) { base.OnEnabledChanged(e); Invalidate(); }
        protected override void OnBackColorChanged(EventArgs e) { base.OnBackColorChanged(e); Invalidate(); }

        protected override void OnPaint(PaintEventArgs e)
        {
            ThemeTokens t = ThemeManager.Current;
            // Cùng kiểu ô nhập chung (T5/C2): viền mảnh bo góc 8, màu chính khi focus, mũi tên chữ V.
            float sc = Math.Max(1f, DeviceDpi / 96f);
            e.Graphics.Clear(Parent != null ? Parent.BackColor : BackColor);
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using (GraphicsPath path = Draw.Rounded(new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f), 8f * sc))
            {
                using (var fill = new SolidBrush(BackColor))
                    e.Graphics.FillPath(fill, path);
                using (var pen = new Pen(Focused ? t.Primary : Draw.FieldBorder(t)))
                    e.Graphics.DrawPath(pen, path);
            }
            e.Graphics.SmoothingMode = SmoothingMode.Default;

            int side = Math.Max(8, Math.Min(Height, Width) - 6);
            // Ô hẹp (gần vuông) chỉ hiện ảnh; ô rộng hiện thêm tên và mũi tên.
            bool wide = Width >= Height * 3;
            ImageEntry en = _index >= 0 && _index < _entries.Count ? _entries[_index] : null;
            var thumbRect = new Rectangle(wide ? 4 : (Width - side) / 2, (Height - side) / 2, side, side);
            if (en != null && en.Thumb != null)
                e.Graphics.DrawImage(en.Thumb, thumbRect);
            else if (!wide)
                TextRenderer.DrawText(e.Graphics, "…", Font, ClientRectangle, t.TextMuted,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            if (!wide)
                return;

            int arrow = Height;
            var textRect = new Rectangle(thumbRect.Right + 6, 0, Math.Max(1, Width - thumbRect.Right - 6 - arrow), Height);
            bool empty = en == null || string.IsNullOrEmpty(en.Id);
            TextRenderer.DrawText(e.Graphics, empty ? "Chọn ảnh" : en.Name, Font, textRect,
                empty || !Enabled ? t.TextMuted : ForeColor,
                TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            FieldArrow.DrawArrow(e.Graphics, new Rectangle(Width - arrow, 0, arrow, Height), FieldArrow.ColorFor(Enabled), sc);
        }

        private void DisposeThumbs()
        {
            foreach (ImageEntry e in _entries)
                if (e.Thumb != null)
                    e.Thumb.Dispose();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                if (_drop != null)
                    _drop.Dispose();
                DisposeThumbs();
            }
            base.Dispose(disposing);
        }
    }
}
