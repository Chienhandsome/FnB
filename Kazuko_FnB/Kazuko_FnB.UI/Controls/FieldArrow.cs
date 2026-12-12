using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Kazuko_FnB.Theme;

namespace Kazuko_FnB.UI.Controls
{
    /// <summary>
    /// Mũi tên thả xuống dùng chung cho mọi ô chọn (T5/C2, Chiến chốt 12/12/2026): chữ V mảnh màu chữ mờ trên nền ô,
    /// thay cho nút xám vuông kèm tam giác đen mà ComboBox phẳng của Windows tự vẽ.
    /// </summary>
    internal static class FieldArrow
    {
        /// <summary>Vẽ chữ V ở giữa <paramref name="area"/>.</summary>
        public static void DrawArrow(Graphics g, Rectangle area, Color color, float scale)
        {
            float w = 8f * scale, h = 4.5f * scale;
            float cx = area.Left + area.Width / 2f, cy = area.Top + area.Height / 2f;
            SmoothingMode old = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var pen = new Pen(color, Math.Max(1.2f, 1.5f * scale)))
            {
                pen.StartCap = pen.EndCap = LineCap.Round;
                pen.LineJoin = LineJoin.Round;
                g.DrawLines(pen, new[]
                {
                    new PointF(cx - w / 2f, cy - h / 2f),
                    new PointF(cx, cy + h / 2f),
                    new PointF(cx + w / 2f, cy - h / 2f)
                });
            }
            g.SmoothingMode = old;
        }

        /// <summary>Màu mũi tên theo trạng thái ô.</summary>
        public static Color ColorFor(bool enabled)
        {
            ThemeTokens t = ThemeManager.Current;
            return enabled ? t.TextMuted : Draw.Mix(t.TextMuted, t.Surface, 0.5f);
        }

        /// <summary>
        /// Vẽ đè vùng nút thả xuống của ComboBox (FlatStyle.Flat) bằng nền ô + mũi tên chung. Gọi sau khi combo tự vẽ
        /// (WM_PAINT); vùng nút lấy từ GetComboBoxInfo nên đúng cả kiểu DropDown lẫn DropDownList.
        /// </summary>
        public static void PaintComboButton(ComboBox combo)
        {
            if (combo == null || !combo.IsHandleCreated || combo.DropDownStyle == ComboBoxStyle.Simple)
                return;
            var info = new COMBOBOXINFO();
            info.cbSize = Marshal.SizeOf(info);
            if (!GetComboBoxInfo(combo.Handle, ref info))
                return;
            var r = Rectangle.FromLTRB(info.rcButton.Left, info.rcButton.Top, info.rcButton.Right, info.rcButton.Bottom);
            if (r.Width <= 2 || r.Height <= 2)
                return;
            float scale = Math.Max(1f, combo.DeviceDpi / 96f);
            Color fill = combo.Enabled ? combo.BackColor : SystemColors.Control;
            using (Graphics g = Graphics.FromHwnd(combo.Handle))
            {
                using (var b = new SolidBrush(fill))
                    g.FillRectangle(b, r);
                DrawArrow(g, r, ColorFor(combo.Enabled), scale);
            }
        }

        /// <summary>
        /// Gắn vẽ mũi tên chung cho ComboBox không qua viền bo góc của ThemedBorder (vd. combo nằm trong FieldFrame).
        /// Gọi lại nhiều lần không gắn trùng.
        /// </summary>
        public static void Attach(ComboBox combo)
        {
            if (combo == null || Hooks.Contains(combo))
                return;
            Hooks.Add(combo);
            new ButtonHook(combo);
        }

        private static readonly System.Collections.Generic.HashSet<ComboBox> Hooks = new System.Collections.Generic.HashSet<ComboBox>();

        private sealed class ButtonHook : NativeWindow
        {
            private const int WM_PAINT = 0x000F;
            private readonly ComboBox _combo;

            public ButtonHook(ComboBox combo)
            {
                _combo = combo;
                combo.HandleCreated += delegate { if (Handle == IntPtr.Zero) AssignHandle(_combo.Handle); };
                combo.HandleDestroyed += delegate { ReleaseHandle(); };
                combo.Disposed += delegate { Hooks.Remove(_combo); };
                if (combo.IsHandleCreated)
                    AssignHandle(combo.Handle);
            }

            protected override void WndProc(ref Message m)
            {
                base.WndProc(ref m);
                if (m.Msg == WM_PAINT)
                    PaintComboButton(_combo);
            }
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct RECT
        {
            public int Left;
            public int Top;
            public int Right;
            public int Bottom;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct COMBOBOXINFO
        {
            public int cbSize;
            public RECT rcItem;
            public RECT rcButton;
            public int stateButton;
            public IntPtr hwndCombo;
            public IntPtr hwndItem;
            public IntPtr hwndList;
        }

        [DllImport("user32.dll")]
        private static extern bool GetComboBoxInfo(IntPtr hWnd, ref COMBOBOXINFO info);
    }
}
