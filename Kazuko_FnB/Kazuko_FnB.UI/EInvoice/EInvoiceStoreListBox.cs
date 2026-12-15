using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Theme;

namespace Kazuko_FnB.UI
{
    /// <summary>Một dòng cửa hàng ở danh sách bên trái màn Cấu hình HĐĐT.</summary>
    internal sealed class EInvoiceStoreItem
    {
        public string Id;
        public string Name;
        public EInvoiceConfigState State;
        public string StateText;
        public string ErrorTooltip;
        public EInvoiceConnection Connection;

        public override string ToString()
        {
            return string.IsNullOrEmpty(StateText) ? Name : Name + " · " + StateText;
        }
    }

    /// <summary>
    /// Danh sách cửa hàng tự vẽ theo theme với chấm màu 5 mức trạng thái (docs/specs/hddt-appfood-kzpos §2.1)
    /// và tooltip câu lỗi khi rê chuột lên cửa hàng ở trạng thái Lỗi kết nối.
    /// </summary>
    internal sealed class EInvoiceStoreListBox : ListBox
    {
        private readonly ToolTip _tip = new ToolTip();
        private Font _subFont;
        private int _hoverIndex = -1;

        public EInvoiceStoreListBox()
        {
            DrawMode = DrawMode.OwnerDrawFixed;
            BorderStyle = BorderStyle.None;
            IntegralHeight = false;
            DoubleBuffered = true;
            _subFont = EInvoiceUi.Font(8.5f);
            ThemeManager.ThemeChanged += OnThemeChanged;
        }

        /// <summary>Màu chấm trạng thái 5 mức theo ThemeTokens (không hard-code màu).</summary>
        public static Color DotColor(EInvoiceConfigState state, ThemeTokens t)
        {
            switch (state)
            {
                case EInvoiceConfigState.Pending:
                    return t.TextMuted;
                case EInvoiceConfigState.SavedUntested:
                    return t.Warning;
                case EInvoiceConfigState.TestedNotActive:
                    return t.Info;
                case EInvoiceConfigState.Active:
                    return t.Success;
                case EInvoiceConfigState.TestError:
                    return t.Danger;
                default:
                    return t.TextMuted;
            }
        }

        public string GetItemTooltip(int index)
        {
            if (index < 0 || index >= Items.Count)
                return "";
            var it = Items[index] as EInvoiceStoreItem;
            return it != null && it.State == EInvoiceConfigState.TestError && !string.IsNullOrEmpty(it.ErrorTooltip)
                ? it.ErrorTooltip
                : "";
        }

        private void OnThemeChanged(object sender, EventArgs e)
        {
            Invalidate();
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int idx = IndexFromPoint(e.Location);
            if (idx == _hoverIndex)
                return;
            _hoverIndex = idx;
            _tip.SetToolTip(this, GetItemTooltip(idx));
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (_hoverIndex != -1)
            {
                _hoverIndex = -1;
                _tip.SetToolTip(this, "");
            }
        }

        protected override void OnDrawItem(DrawItemEventArgs e)
        {
            if (e.Index < 0 || e.Index >= Items.Count)
                return;

            ThemeTokens t = ThemeManager.Current;
            bool selected = (e.State & DrawItemState.Selected) != 0;
            float s = Math.Max(1f, DeviceDpi / 96f);
            Graphics g = e.Graphics;

            using (var back = new SolidBrush(selected ? t.Primary : BackColor))
                g.FillRectangle(back, e.Bounds);

            if (!selected)
            {
                using (var sep = new Pen(Draw.Mix(t.Border, BackColor, 0.35f), 1f))
                    g.DrawLine(sep, e.Bounds.Left, e.Bounds.Bottom - 1, e.Bounds.Right, e.Bounds.Bottom - 1);
            }

            var item = Items[e.Index] as EInvoiceStoreItem;
            if (item == null)
            {
                var r = new Rectangle(e.Bounds.X + (int)(10 * s), e.Bounds.Y, Math.Max(0, e.Bounds.Width - (int)(16 * s)), e.Bounds.Height);
                TextRenderer.DrawText(g, GetItemText(Items[e.Index]), Font, r, selected ? t.OnPrimary : t.Text,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
                return;
            }

            int padX = (int)(10 * s);
            int half = e.Bounds.Height / 2;
            var nameRect = new Rectangle(e.Bounds.X + padX, e.Bounds.Y + (int)(4 * s), Math.Max(0, e.Bounds.Width - padX * 2), half - (int)(2 * s));
            TextRenderer.DrawText(g, item.Name ?? "", Font, nameRect, selected ? t.OnPrimary : t.Text,
                TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);

            int dotSize = (int)Math.Round(9 * s);
            int subTop = e.Bounds.Y + half;
            int subH = e.Bounds.Height - half - (int)(3 * s);
            int dotY = subTop + Math.Max(0, (subH - dotSize) / 2);
            var dotRect = new Rectangle(e.Bounds.X + padX, dotY, dotSize, dotSize);
            Color dotColor = DotColor(item.State, t);

            SmoothingMode oldMode = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var br = new SolidBrush(dotColor))
                g.FillEllipse(br, dotRect);
            if (selected)
            {
                using (var pen = new Pen(t.OnPrimary, Math.Max(1f, 1.2f * s)))
                    g.DrawEllipse(pen, dotRect);
            }
            g.SmoothingMode = oldMode;

            int textX = dotRect.Right + (int)(6 * s);
            var stateRect = new Rectangle(textX, subTop, Math.Max(0, e.Bounds.Right - textX - padX), subH);
            Color stateColor = selected
                ? t.OnPrimary
                : (item.State == EInvoiceConfigState.TestError ? t.Danger : t.TextMuted);
            TextRenderer.DrawText(g, item.StateText ?? "", _subFont, stateRect, stateColor,
                TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                ThemeManager.ThemeChanged -= OnThemeChanged;
                _tip.Dispose();
                if (_subFont != null)
                {
                    _subFont.Dispose();
                    _subFont = null;
                }
            }
            base.Dispose(disposing);
        }
    }
}
