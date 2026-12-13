using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.CompilerServices;
using System.Windows.Forms;
using Kazuko_FnB.Theme;

namespace Kazuko_FnB.UI.Controls
{
    /// <summary>
    /// Trạng thái lưới trống (spec style-v8-2 giao-dien.md §2): khi DataGridView không có dòng nào và không cho nhập
    /// dòng mới (AllowUserToAddRows == false), vẽ giữa vùng dữ liệu icon <c>document</c> 48px × DPI mờ 40% và dòng chữ
    /// màu <see cref="ThemeTokens.TextMuted"/> (vùng cao dưới 90px × DPI chỉ vẽ chữ). Gắn một lần mỗi lưới từ
    /// <see cref="ThemeApplier.ApplyGrid"/>.
    /// </summary>
    internal static class GridEmptyState
    {
        public const string DefaultText = "Chưa có dữ liệu";

        private sealed class State
        {
            public string Text = DefaultText;
            public bool WasEmpty;
        }

        private static readonly ConditionalWeakTable<DataGridView, State> Attached =
            new ConditionalWeakTable<DataGridView, State>();

        /// <summary>Gắn bộ vẽ lưới trống một lần cho mỗi lưới; gọi lại khi đổi theme chỉ vẽ lại.</summary>
        public static void Attach(DataGridView g)
        {
            if (g == null)
                return;
            State existing;
            if (Attached.TryGetValue(g, out existing))
            {
                g.Invalidate();
                return;
            }
            var state = new State { WasEmpty = ShouldPaint(g) };
            Attached.Add(g, state);
            g.Paint += OnGridPaint;
            g.RowsAdded += OnGridRowsChanged;
            g.RowsRemoved += OnGridRowsChanged;
            g.DataBindingComplete += OnGridDataBindingComplete;
            g.Resize += OnGridLayoutChanged;
            g.ColumnHeadersHeightChanged += OnGridLayoutChanged;
            g.Invalidate();
        }

        /// <summary>Đổi chữ hiển thị khi lưới trống (vd. "Không tìm thấy kết quả" khi đang lọc).</summary>
        public static void SetText(DataGridView g, string text)
        {
            if (g == null)
                return;
            State state;
            if (!Attached.TryGetValue(g, out state))
            {
                Attach(g);
                if (!Attached.TryGetValue(g, out state))
                    return;
            }
            string next = string.IsNullOrWhiteSpace(text) ? DefaultText : text;
            if (string.Equals(state.Text, next, StringComparison.Ordinal))
                return;
            state.Text = next;
            if (!g.IsDisposed)
                g.Invalidate();
        }

        internal static string GetText(DataGridView g)
        {
            State state;
            if (g != null && Attached.TryGetValue(g, out state))
                return state.Text;
            return DefaultText;
        }

        internal static bool IsAttached(DataGridView g)
        {
            State state;
            return g != null && Attached.TryGetValue(g, out state);
        }

        /// <summary>Có vẽ trạng thái lưới trống cho lưới này không (dùng cả trong Paint và selftest).</summary>
        internal static bool ShouldPaint(DataGridView g)
        {
            if (g == null || g.IsDisposed || g.AllowUserToAddRows)
                return false;
            if (g.Rows.Count > 0 && g.Rows.GetRowCount(DataGridViewElementStates.Visible) > 0)
                return false;
            // Nếu màn cũ đã gắn Label báo trống/lỗi hiển thị đè bên trong lưới (như lỗi đọc DB hoặc PaneGrid.AttachEmpty)
            // thì nhường để tránh hai dòng chữ chồng lên nhau.
            for (int i = 0; i < g.Controls.Count; i++)
            {
                var lbl = g.Controls[i] as Label;
                if (lbl != null && lbl.Visible)
                    return false;
            }
            return true;
        }

        private static void OnGridRowsChanged(object sender, EventArgs e)
        {
            var g = sender as DataGridView;
            if (g == null || g.IsDisposed)
                return;
            State state;
            if (!Attached.TryGetValue(g, out state))
                return;
            bool nowEmpty = ShouldPaint(g);
            if (nowEmpty != state.WasEmpty)
            {
                state.WasEmpty = nowEmpty;
                g.Invalidate();
            }
        }

        private static void OnGridDataBindingComplete(object sender, DataGridViewBindingCompleteEventArgs e)
        {
            var g = sender as DataGridView;
            if (g == null || g.IsDisposed)
                return;
            State state;
            if (Attached.TryGetValue(g, out state))
                state.WasEmpty = ShouldPaint(g);
            g.Invalidate();
        }

        private static void OnGridLayoutChanged(object sender, EventArgs e)
        {
            var g = sender as DataGridView;
            if (g == null || g.IsDisposed)
                return;
            if (ShouldPaint(g))
                g.Invalidate();
        }

        private static void OnGridPaint(object sender, PaintEventArgs e)
        {
            var g = sender as DataGridView;
            if (!ShouldPaint(g))
                return;

            int headerH = g.ColumnHeadersVisible ? g.ColumnHeadersHeight : 0;
            int border = g.BorderStyle == BorderStyle.None ? 0 : 1;
            var area = new Rectangle(
                border,
                headerH + border,
                g.ClientSize.Width - border * 2,
                g.ClientSize.Height - headerH - border * 2);
            if (area.Width <= 4 || area.Height <= 4)
                return;

            float s = Math.Max(1f, g.DeviceDpi / 96f);
            float fontSize = g.Font != null ? g.Font.Size : ThemeManager.BodyFontSize;
            string text = GetText(g);
            Color textColor = ThemeManager.Current.TextMuted;
            bool showIcon = area.Height >= (int)Math.Round(90 * s);
            Image icon = showIcon ? IconCatalog.Named("document") : null;

            using (Font font = AppFonts.Body(fontSize))
            {
                int sidePad = (int)Math.Round(12 * s);
                int maxTextW = Math.Max(1, area.Width - sidePad * 2);
                const TextFormatFlags baseFlags =
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix;

                if (icon != null)
                {
                    int iconSize = (int)Math.Round(48 * s);
                    int gap = (int)Math.Round(8 * s);
                    Size textSize = TextRenderer.MeasureText(e.Graphics, text, font, new Size(maxTextW, int.MaxValue), baseFlags);
                    int totalH = iconSize + gap + textSize.Height;
                    int y0 = area.Top + Math.Max(0, (area.Height - totalH) / 2);
                    var iconRect = new Rectangle(area.Left + (area.Width - iconSize) / 2, y0, iconSize, iconSize);
                    DrawFadedIcon(e.Graphics, icon, iconRect, 0.4f);

                    int textTop = iconRect.Bottom + gap;
                    var textRect = new Rectangle(area.Left + sidePad, textTop, maxTextW, Math.Max(1, area.Bottom - textTop));
                    TextRenderer.DrawText(e.Graphics, text, font, textRect, textColor, baseFlags | TextFormatFlags.Top);
                }
                else
                {
                    var textRect = new Rectangle(area.Left + sidePad, area.Top, maxTextW, area.Height);
                    TextRenderer.DrawText(e.Graphics, text, font, textRect, textColor, baseFlags | TextFormatFlags.VerticalCenter);
                }
            }
        }

        private static void DrawFadedIcon(Graphics g, Image icon, Rectangle dest, float opacity)
        {
            var matrix = new ColorMatrix();
            matrix.Matrix33 = opacity;
            using (var attrs = new ImageAttributes())
            {
                attrs.SetColorMatrix(matrix, ColorMatrixFlag.Default, ColorAdjustType.Bitmap);
                g.DrawImage(icon, dest, 0, 0, icon.Width, icon.Height, GraphicsUnit.Pixel, attrs);
            }
        }
    }
}
