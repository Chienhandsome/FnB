using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Kazuko_FnB.Theme;

namespace Kazuko_FnB.UI.Controls
{
    /// <summary>
    /// Kiểu ô nhập đợt V4 của spec style-v8 (giao-dien.md §4): ô bắt buộc nền <see cref="ThemeTokens.RequiredFill"/>
    /// thay cho dấu "*" ở nhãn, ô khóa cùng một kiểu xám, chữ gợi ý "Tên nhãn…". Chỉ đổi màu, không đổi kiểm tra khi Lưu.
    /// </summary>
    internal static class FieldStyle
    {
        private const int EM_SETCUEBANNER = 0x1501;

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, string lParam);

        private sealed class State
        {
            public bool Required;
            public bool Tracked;
            public Color Normal = Color.Empty;
        }

        private static readonly ConditionalWeakTable<Control, State> States = new ConditionalWeakTable<Control, State>();

        private static State Get(Control c)
        {
            return States.GetValue(c, delegate { return new State(); });
        }

        public static bool IsRequired(Control c)
        {
            State s;
            return c != null && States.TryGetValue(c, out s) && s.Required;
        }

        /// <summary>Nền ô khóa (Enabled = false hoặc ReadOnly): Surface pha TextMuted 12%.</summary>
        public static Color LockedFill(ThemeTokens t)
        {
            return Draw.Mix(t.Surface, t.TextMuted, 0.12f);
        }

        /// <summary>Nền ô đang mở: bắt buộc thì RequiredFill, không thì <paramref name="normal"/>.</summary>
        public static Color OpenFill(Control c, ThemeTokens t, Color normal)
        {
            return IsRequired(c) ? t.RequiredFill : normal;
        }

        private static bool IsLocked(Control c)
        {
            if (!c.Enabled)
                return true;
            var tb = c as TextBoxBase;
            if (tb != null && tb.ReadOnly)
                return true;
            var num = c as NumericUpDown;
            return num != null && num.ReadOnly;
        }

        /// <summary>Đánh dấu ô bắt buộc và tô lại theo theme hiện tại.</summary>
        public static void SetRequired(Control c, bool required)
        {
            if (c == null)
                return;
            Get(c).Required = required;
            Refresh(c, ThemeManager.Current);
        }

        /// <summary>
        /// Tô nền ô thường (TextBox, ComboBox, NumericUpDown) theo trạng thái; tự tô lại khi ô bị khóa/mở về sau
        /// (nhiều hộp khóa ô theo lựa chọn khác, ví dụ ô Nhân viên của Phiếu thu).
        /// </summary>
        public static void ApplyFill(Control c, ThemeTokens t, Color normal)
        {
            State s = Get(c);
            s.Normal = normal;
            c.BackColor = IsLocked(c) ? LockedFill(t) : OpenFill(c, t, normal);
            if (s.Tracked)
                return;
            s.Tracked = true;
            c.EnabledChanged += OnLockChanged;
            var tb = c as TextBoxBase;
            if (tb != null)
                tb.ReadOnlyChanged += OnLockChanged;
        }

        private static void OnLockChanged(object sender, EventArgs e)
        {
            var c = (Control)sender;
            State s;
            if (!States.TryGetValue(c, out s) || s.Normal.IsEmpty)
                return;
            ThemeTokens t = ThemeManager.Current;
            c.BackColor = IsLocked(c) ? LockedFill(t) : OpenFill(c, t, s.Normal);
            c.Invalidate();
        }

        private static void Refresh(Control c, ThemeTokens t)
        {
            var frame = c as FieldFrame;
            if (frame != null)
            {
                frame.ApplyTheme(t, frame.SurfaceColor);
                return;
            }
            var box = c as InputBox;
            if (box != null)
            {
                box.FieldColor = OpenFill(box, t, t.Surface);
                box.ApplyColors();
                return;
            }
            State s = Get(c);
            ApplyFill(c, t, s.Normal.IsEmpty ? t.Surface : s.Normal);
        }

        /// <summary>Chữ gợi ý mờ trong ô chữ một dòng còn trống (EM_SETCUEBANNER, ẩn khi ô có chữ).</summary>
        public static void SetCue(TextBox tb, string cue)
        {
            if (tb == null || tb.Multiline || string.IsNullOrEmpty(cue))
                return;
            if (tb.IsHandleCreated)
                SendMessage(tb.Handle, EM_SETCUEBANNER, IntPtr.Zero, cue);
            else
                tb.HandleCreated += delegate { SendMessage(tb.Handle, EM_SETCUEBANNER, IntPtr.Zero, cue); };
        }

        /// <summary>
        /// Hộp có nhãn ghi "*" (bắt buộc): tìm ô nhập đi kèm nhãn (cùng hàng bên phải, hoặc ngay bên dưới),
        /// gắn bắt buộc cho ô và bỏ "*" khỏi nhãn. Nhãn không tìm được ô thì giữ nguyên dấu "*".
        /// </summary>
        public static int MarkStarLabels(Control root)
        {
            var labels = new List<Label>();
            CollectLabels(root, labels);
            int marked = 0;
            foreach (Label l in labels)
            {
                string raw = (l.Text ?? "").TrimEnd();
                bool colon = raw.EndsWith(":", StringComparison.Ordinal);
                string core = raw.TrimEnd(':').TrimEnd();
                if (core.Length < 2 || !core.EndsWith("*", StringComparison.Ordinal))
                    continue;
                Control editor = FindEditor(l);
                if (editor == null)
                    continue;
                l.Text = core.Substring(0, core.Length - 1).TrimEnd() + (colon ? ":" : "");
                SetRequired(editor, true);
                marked++;
            }
            return marked;
        }

        internal static void CollectLabels(Control c, List<Label> into)
        {
            foreach (Control k in c.Controls)
            {
                var l = k as Label;
                if (l != null)
                    into.Add(l);
                else if (!IsEditor(k))
                    CollectLabels(k, into);
            }
        }

        internal static bool IsEditor(Control c)
        {
            return c is TextBoxBase || c is ComboBox || c is NumericUpDown || c is FieldFrame || c is InputBox;
        }

        internal static Control FindEditor(Label l)
        {
            Control parent = l.Parent;
            if (parent == null)
                return null;
            Rectangle lb = l.Bounds;
            int lcy = lb.Top + lb.Height / 2;
            Control best = null;
            int bestDist = int.MaxValue;
            foreach (Control c in parent.Controls)
            {
                if (!IsEditor(c) || !c.Visible && parent.Visible)
                    continue;
                Rectangle cb = c.Bounds;
                int ccy = cb.Top + cb.Height / 2;
                int band = Math.Max(lb.Height, cb.Height) / 2;
                int dist;
                if (cb.Left >= lb.Left + lb.Width / 2 && Math.Abs(ccy - lcy) <= band)
                    dist = cb.Left - lb.Right; // cùng hàng, bên phải nhãn
                else if (cb.Top >= lcy && cb.Top - lb.Bottom <= lb.Height * 2
                    && cb.Left < lb.Right && cb.Right > lb.Left)
                    dist = 10000 + cb.Top - lb.Bottom; // ngay dưới nhãn (nhãn đặt trên ô)
                else
                    continue;
                if (dist < bestDist)
                {
                    bestDist = dist;
                    best = c;
                }
            }
            return best;
        }
    }
}
