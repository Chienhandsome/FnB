using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using Kazuko_FnB.Theme;

namespace Kazuko_FnB.UI.Controls
{
    /// <summary>
    /// Khung bo góc cùng kiểu với <see cref="InputBox"/> (viền mảnh, viền màu chính khi đang focus) bọc quanh một
    /// control có sẵn như DateTimePicker hoặc ComboBox, để các ô lọc cùng một giao diện. Viền gốc của control con
    /// (DateTimePicker luôn vẽ viền riêng) được giấu bằng cách đặt con lấn ra ngoài vùng khung vài pixel.
    /// </summary>
    internal class FieldFrame : Control
    {
        private readonly Control _child;
        private readonly int _hide;
        private bool _focused;
        // ComboBox bị khóa do Windows tự vẽ (nền xám, viền riêng, bỏ qua BackColor): phủ nhãn cùng nền lên trên.
        private readonly Label _disabledCover;

        /// <summary>Chừa bên phải cho lớp dẫn xuất tự vẽ (vd. nút lịch của DateBox), px ở 96 DPI.</summary>
        protected int RightReserve { get; set; }

        /// <summary>Chừa bên trái cho lớp dẫn xuất đặt thêm control (vd. ô tích của TimeBox), px ở 96 DPI.</summary>
        protected int LeftReserve { get; set; }

        public Color FieldColor { get; set; }
        public Color BorderColor { get; set; }
        public Color FocusColor { get; set; }
        public Color SurfaceColor { get; set; }
        public Color MutedColor { get; set; }

        /// <param name="child">Control được bọc.</param>
        /// <param name="hideChildBorder">Số pixel con lấn ra ngoài để che viền gốc (0 với ComboBox phẳng).</param>
        public FieldFrame(Control child, int hideChildBorder)
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            _child = child;
            _hide = hideChildBorder;
            FieldColor = Color.White;
            BorderColor = Color.Gainsboro;
            FocusColor = Color.OrangeRed;
            SurfaceColor = Color.White;
            MutedColor = Color.Gray;
            Controls.Add(child);
            if (child is ComboBox)
            {
                _disabledCover = new Label { AutoSize = false, Visible = false, UseMnemonic = false, TextAlign = ContentAlignment.MiddleLeft };
                Controls.Add(_disabledCover);
                _disabledCover.BringToFront();
                child.TextChanged += delegate { SyncCover(); };
                FieldArrow.Attach((ComboBox)child); // mũi tên chung như mọi ô chọn (T5/C2)
            }
            child.Enter += delegate { _focused = true; Invalidate(); };
            child.Leave += delegate { _focused = false; Invalidate(); };
            // Code khóa riêng ô con (không khóa khung) thì khung cũng pha xám theo.
            child.EnabledChanged += delegate { _child.BackColor = EffectiveFill; SyncCover(); Invalidate(); };
        }

        public void ApplyTheme(ThemeTokens t, Color surface)
        {
            SurfaceColor = surface;
            FieldColor = FieldStyle.OpenFill(this, t, t.Surface);
            BorderColor = Draw.StrongBorder(t);
            FocusColor = t.Primary;
            MutedColor = t.TextMuted;
            _child.BackColor = EffectiveFill;
            _child.ForeColor = t.Text;
            SyncCover();
            Invalidate();
        }

        /// <summary>Nền ô: khung hoặc ô con bị khóa thì pha xám để thấy là không sửa được.</summary>
        protected Color EffectiveFill
        {
            get { return Enabled && _child.Enabled ? FieldColor : FieldStyle.LockedFill(ThemeManager.Current); }
        }

        protected override void OnEnabledChanged(EventArgs e)
        {
            base.OnEnabledChanged(e);
            _child.BackColor = EffectiveFill;
            SyncCover();
            Invalidate();
        }

        /// <summary>Hiện nhãn phủ (chữ mờ, nền như ô khóa) khi combo bị khóa; combo mở lại thì ẩn.</summary>
        private void SyncCover()
        {
            if (_disabledCover == null)
                return;
            bool show = !(Enabled && _child.Enabled);
            _disabledCover.Bounds = _child.Bounds;
            _disabledCover.Font = _child.Font;
            _disabledCover.Text = _child.Text;
            _disabledCover.BackColor = EffectiveFill;
            _disabledCover.ForeColor = MutedColor;
            _disabledCover.Visible = show;
        }

        protected override void OnLayout(LayoutEventArgs e)
        {
            base.OnLayout(e);
            float s = DeviceDpi / 96f;
            int pad = (int)(8 * s);
            int h = _child.PreferredSize.Height > 0 && !(_child is ComboBox) ? _child.PreferredSize.Height : _child.Height;
            int y = Math.Max(-_hide, (Height - h) / 2);
            int left = (int)(LeftReserve * s);
            _child.SetBounds(pad + left - _hide, y, Math.Max(10, Width - pad - left - (int)(4 * s) - (int)(RightReserve * s) + _hide * 2), h);
            SyncCover();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            float s = DeviceDpi / 96f;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(SurfaceColor);
            float penW = (_focused ? 2f : 1f) * s; // style-v8 V4: ô đang nhập viền màu chính 2px
            float inset = penW / 2f;
            var rect = new RectangleF(inset, inset, Width - inset * 2 - 0.5f, Height - inset * 2 - 0.5f);
            using (GraphicsPath path = Draw.Rounded(rect, 8 * s))
            {
                using (var b = new SolidBrush(EffectiveFill))
                    g.FillPath(b, path);
                using (var pen = new Pen(_focused ? FocusColor : BorderColor, penW))
                    g.DrawPath(pen, path);
            }
        }
    }
}
