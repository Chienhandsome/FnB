using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Theme;

namespace Kazuko_FnB.UI
{
    /// <summary>
    /// Cây báo cáo một khung (tab Báo cáo): nhóm có mũi xổ và số báo cáo, báo cáo nằm ngay dưới nhóm.
    /// Tự vẽ cả dòng. Bấm một dòng nhóm chỉ xổ/thu; bấm dòng báo cáo mới chọn báo cáo.
    /// </summary>
    internal sealed class ReportTreeView : TreeView
    {
        private const int NoHorizontalScroll = 0x8000;
        private const int SetExtendedStyle = 0x1100 + 44;
        private const int DoubleBufferStyle = 0x4;
        private const int LeftDown = 0x201;
        private const int LeftDoubleClick = 0x203;

        private MenuNode _current;

        public ReportTreeView()
        {
            DrawMode = TreeViewDrawMode.OwnerDrawAll;
            ShowLines = false;
            ShowRootLines = false;
            ShowPlusMinus = false;
            FullRowSelect = true;
            HideSelection = false;
            ShowNodeToolTips = true;
        }

        /// <summary>Nháy đúp (hoặc Enter) một báo cáo.</summary>
        public event Action<MenuNode> ReportActivated;

        /// <summary>Báo cáo đang nạp tham số: được tô đậm kể cả khi con trỏ đang ở dòng nhóm.</summary>
        public MenuNode Current
        {
            get { return _current; }
            set
            {
                _current = value;
                Invalidate();
            }
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams p = base.CreateParams;
                p.Style |= NoHorizontalScroll;
                return p;
            }
        }

        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            SendMessage(Handle, SetExtendedStyle, (IntPtr)DoubleBufferStyle, (IntPtr)DoubleBufferStyle);
        }

        // Chuột trái tự xử lý: cây gốc của Windows sẽ xổ/thu thêm một lần khi nháy đúp.
        protected override void WndProc(ref Message m)
        {
            if (m.Msg == LeftDown || m.Msg == LeftDoubleClick)
            {
                long pos = m.LParam.ToInt64();
                TreeNode node = GetNodeAt((short)(pos & 0xFFFF), (short)((pos >> 16) & 0xFFFF));
                Focus();
                if (node != null)
                    Press(node, m.Msg == LeftDoubleClick);
                return;
            }
            base.WndProc(ref m);
        }

        private void Press(TreeNode node, bool isDouble)
        {
            SelectedNode = node;
            var item = node.Tag as MenuNode;
            if (ReportBrowserIndex.IsFolder(item))
                node.Toggle();
            else if (isDouble && ReportActivated != null)
                ReportActivated(item);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter && SelectedNode != null)
            {
                Press(SelectedNode, true);
                e.Handled = e.SuppressKeyPress = true;
                return;
            }
            base.OnKeyDown(e);
        }

        protected override void OnDrawNode(DrawTreeNodeEventArgs e)
        {
            if (e.Node == null || e.Bounds.Height <= 0)
                return;
            ThemeTokens t = ThemeManager.Current;
            Graphics g = e.Graphics;
            float s = DeviceDpi / 96f;
            var item = e.Node.Tag as MenuNode;
            bool folder = ReportBrowserIndex.IsFolder(item);
            bool current = !folder && ReferenceEquals(item, _current);
            bool cursor = e.Node == SelectedNode && Focused;

            var row = new Rectangle(0, e.Bounds.Y, ClientSize.Width, e.Bounds.Height);
            using (var back = new SolidBrush(BackColor))
                g.FillRectangle(back, row);

            var pill = new Rectangle(row.X + (int)(2 * s), row.Y + 1, row.Width - (int)(4 * s), row.Height - 2);
            if (current)
                FillRounded(g, pill, 6 * s, t.Primary);
            else if (folder && e.Node.Level == 0 && e.Node.IsExpanded)
                FillRounded(g, pill, 6 * s, Draw.Mix(BackColor, t.Primary, 0.13f));
            if (cursor && !current)
            {
                SmoothingMode old = g.SmoothingMode;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                using (var path = Draw.Rounded(new RectangleF(pill.X, pill.Y, pill.Width - 1, pill.Height - 1), 6 * s))
                using (var pen = new Pen(t.Primary))
                    g.DrawPath(pen, path);
                g.SmoothingMode = old;
            }

            Color fore = current ? t.OnPrimary : t.Text;
            int x = (int)(10 * s) + e.Node.Level * (int)(20 * s);
            if (folder)
                DrawChevron(g, new Point(x + (int)(5 * s), row.Y + row.Height / 2), s, e.Node.IsExpanded, t.TextMuted);
            x += (int)(18 * s);

            int right = row.Right - (int)(10 * s);
            if (folder)
            {
                string count = e.Node.Name;
                int w = Math.Max((int)(28 * s), TextRenderer.MeasureText(count, Font).Width + (int)(6 * s));
                var badge = new Rectangle(right - w, row.Y + (row.Height - (int)(20 * s)) / 2, w, (int)(20 * s));
                FillRounded(g, badge, badge.Height / 2f, Draw.Mix(t.Surface, t.Primary, 0.13f));
                TextRenderer.DrawText(g, count, Font, badge, t.TextMuted,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
                right = badge.X - (int)(6 * s);
            }

            var textRect = new Rectangle(x, row.Y, Math.Max(0, right - x), row.Height);
            TextRenderer.DrawText(g, e.Node.Text, e.Node.NodeFont ?? Font, textRect, fore,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine |
                TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }

        private static void DrawChevron(Graphics g, Point c, float s, bool open, Color color)
        {
            float a = 4 * s;
            PointF[] points = open
                ? new[] { new PointF(c.X - a, c.Y - a / 2), new PointF(c.X + a, c.Y - a / 2), new PointF(c.X, c.Y + a / 2 + 1) }
                : new[] { new PointF(c.X - a / 2, c.Y - a), new PointF(c.X - a / 2, c.Y + a), new PointF(c.X + a / 2 + 1, c.Y) };
            SmoothingMode old = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var brush = new SolidBrush(color))
                g.FillPolygon(brush, points);
            g.SmoothingMode = old;
        }

        private static void FillRounded(Graphics g, Rectangle r, float radius, Color color)
        {
            SmoothingMode old = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var path = Draw.Rounded(r, radius))
            using (var brush = new SolidBrush(color))
                g.FillPath(brush, path);
            g.SmoothingMode = old;
        }

        protected override void OnGotFocus(EventArgs e)
        {
            base.OnGotFocus(e);
            Invalidate();
        }

        protected override void OnLostFocus(EventArgs e)
        {
            base.OnLostFocus(e);
            Invalidate();
        }

        protected override void OnSizeChanged(EventArgs e)
        {
            base.OnSizeChanged(e);
            Invalidate();
        }
    }
}
