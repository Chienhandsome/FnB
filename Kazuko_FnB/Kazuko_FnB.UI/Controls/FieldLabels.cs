using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace Kazuko_FnB.UI.Controls
{
    /// <summary>
    /// Nhãn tên trường đậm (yeu-cau-14-12-toi.md #7): chỉ nhãn đứng trước/trên một ô nhập
    /// (dò như <see cref="FieldStyle.MarkStarLabels"/>); không đụng lưới, ô nhập, nhãn gợi ý ("muted").
    /// Nhãn cố định độ rộng mà chữ đậm không vừa (và không nới được trước ô nhập) thì giữ chữ thường để khỏi bị cắt.
    /// </summary>
    internal static class FieldLabels
    {
        private static readonly Dictionary<Font, Font> BoldFonts = new Dictionary<Font, Font>();

        /// <summary>Tô đậm khi control hiện lần đầu (sau khi đã bố cục); trả lại chính control.</summary>
        public static T BoldWhenShown<T>(T root) where T : Control
        {
            if (root == null)
                return null;
            EventHandler handler = null;
            handler = delegate
            {
                if (!root.Visible || root.IsDisposed)
                    return;
                root.VisibleChanged -= handler;
                if (root.IsHandleCreated)
                    root.BeginInvoke((MethodInvoker)delegate { if (!root.IsDisposed) Bold(root); });
                else
                    Bold(root);
            };
            root.VisibleChanged += handler;
            return root;
        }

        public static int Bold(Control root)
        {
            if (root == null)
                return 0;
            var labels = new List<Label>();
            FieldStyle.CollectLabels(root, labels);
            int done = 0;
            foreach (Label l in labels)
            {
                if (l is LinkLabel || l.Font == null || l.Font.Bold || string.IsNullOrWhiteSpace(l.Text))
                    continue;
                string tag = l.Tag as string;
                if (tag == "muted" || tag == "header")
                    continue;
                Control editor = FieldStyle.FindEditor(l);
                if (editor == null)
                    continue;
                Font bold = BoldOf(l.Font);
                if (!Fits(l, bold))
                    continue;
                l.Font = bold;
                done++;
            }
            return done;
        }

        private static bool Fits(Label l, Font bold)
        {
            int needW = TextRenderer.MeasureText(l.Text, bold).Width + l.Padding.Horizontal;
            bool managed = l.Parent is TableLayoutPanel || l.Parent is FlowLayoutPanel;
            if (managed)
            {
                if (l.AutoSize || needW <= l.Width)
                    return true;
                if (l.Parent is FlowLayoutPanel && l.Dock == DockStyle.None)
                {
                    l.Width = needW; // Flow: nới nhãn chỉ đẩy ô sau sang phải
                    return true;
                }
                return InAutoSizeColumn(l) || WidenAbsoluteColumn(l, needW);
            }
            if (!l.AutoSize && needW <= l.Width)
                return true;
            if (l.Dock != DockStyle.None)
                return false;
            int grow = needW - l.Width;
            if (grow <= 0)
                return true;
            // Nhãn canh phải (sát ô bên phải) nới sang trái; còn lại nới sang phải. Chỉ nới khi vùng mới không chạm control khác.
            bool rightAligned = l.TextAlign == ContentAlignment.TopRight || l.TextAlign == ContentAlignment.MiddleRight
                || l.TextAlign == ContentAlignment.BottomRight;
            Rectangle next = rightAligned && !l.AutoSize
                ? new Rectangle(l.Left - grow, l.Top, needW, l.Height)
                : new Rectangle(l.Left, l.Top, needW, l.Height);
            if (next.Left < 0 || l.Parent == null || next.Right > l.Parent.ClientSize.Width)
                return false;
            foreach (Control c in l.Parent.Controls)
                if (c != l && (c.Visible || !l.Visible) && c.Bounds.IntersectsWith(next))
                    return false;
            if (!l.AutoSize)
                l.Bounds = next;
            return true;
        }

        /// <summary>Nhãn nằm trong cột AutoSize của TableLayoutPanel: cột tự nới theo chữ đậm.</summary>
        private static bool InAutoSizeColumn(Label l)
        {
            var tlp = l.Parent as TableLayoutPanel;
            if (tlp == null)
                return false;
            int col = tlp.GetColumn(l);
            int span = Math.Max(1, tlp.GetColumnSpan(l));
            if (col < 0)
                return false;
            for (int i = col; i < col + span; i++)
            {
                if (i >= tlp.ColumnStyles.Count || tlp.ColumnStyles[i].SizeType == SizeType.AutoSize)
                    return true;
            }
            return false;
        }

        /// <summary>
        /// Nhãn ở cột Absolute của TableLayoutPanel có cột Percent bù lại: nới cột vừa chữ đậm
        /// (lấy max nên nhiều nhãn cùng cột không cộng dồn).
        /// </summary>
        private static bool WidenAbsoluteColumn(Label l, int needW)
        {
            var tlp = l.Parent as TableLayoutPanel;
            if (tlp == null || tlp.GetColumnSpan(l) != 1)
                return false;
            int col = tlp.GetColumn(l);
            if (col < 0 || col >= tlp.ColumnStyles.Count || tlp.ColumnStyles[col].SizeType != SizeType.Absolute)
                return false;
            bool hasPercent = false;
            foreach (ColumnStyle cs in tlp.ColumnStyles)
                if (cs.SizeType == SizeType.Percent)
                    hasPercent = true;
            if (!hasPercent)
                return false;
            float want = needW + l.Margin.Horizontal;
            if (tlp.ColumnStyles[col].Width < want)
                tlp.ColumnStyles[col].Width = want;
            return true;
        }

        private static Font BoldOf(Font f)
        {
            lock (BoldFonts)
            {
                Font b;
                if (!BoldFonts.TryGetValue(f, out b))
                {
                    b = new Font(f, f.Style | FontStyle.Bold);
                    BoldFonts[f] = b;
                }
                return b;
            }
        }
    }
}
