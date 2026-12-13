using System;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Theme;

namespace Kazuko_FnB.UI.Controls
{
    /// <summary>
    /// Xếp các hàng "nhãn + ô nhập" cho hộp thoại. Cột nhãn rộng theo chữ dài nhất (đo theo font thật nên không bị
    /// cắt thành "…"), hàng cách đều. Tọa độ truyền theo 96 DPI.
    /// </summary>
    internal sealed class FieldLayout
    {
        private const int Left = 12;
        private const int Gap = 8;
        private const int RowHeight = 28;
        private const int RowStep = 36;

        private readonly Control _parent;
        private readonly float _s;
        private readonly int _right;
        private readonly int _labelWidth;
        private int _y = 12;

        /// <param name="right">Mép phải của cột ô nhập (96 DPI).</param>
        /// <param name="labels">Mọi nhãn của form, để đo bề rộng cột nhãn.</param>
        public FieldLayout(Control parent, float dpi, int right, params Label[] labels)
        {
            _parent = parent;
            _s = dpi;
            _right = right;
            int max = 0;
            using (var normal = AppFonts.Body(10f))
            {
                foreach (Label l in labels)
                {
                    // Nhãn chưa gắn vào form nên đo bằng font của dialog, trừ nhãn đã đặt font đậm riêng.
                    Font f = l.Font.Bold ? l.Font : normal;
                    max = Math.Max(max, TextRenderer.MeasureText(l.Text, f).Width);
                }
            }
            _labelWidth = (int)Math.Ceiling(max / _s) + 8;
        }

        /// <summary>Mép dưới (96 DPI) sau hàng cuối cùng, đã gồm khoảng đệm.</summary>
        public int Bottom96
        {
            get { return _y + 4; }
        }

        private int EditorX
        {
            get { return Left + _labelWidth + Gap; }
        }

        public void Place(Control c, int x, int y, int w, int h)
        {
            c.SetBounds((int)(x * _s), (int)(y * _s), (int)(w * _s), (int)(h * _s));
            _parent.Controls.Add(c);
        }

        private void PlaceLabel(Label label, int x, int width)
        {
            label.TextAlign = ContentAlignment.MiddleLeft;
            label.TabStop = false;
            Place(label, x, _y, width, RowHeight);
        }

        private void PlaceEditor(Control editor, int x, int width)
        {
            Place(editor, x, _y, width, RowHeight);
            // Ô một dòng và combo tự quyết chiều cao: canh giữa theo hàng cho thẳng với nhãn.
            int rowH = (int)(RowHeight * _s);
            if (editor.Height < rowH)
                editor.Top += (rowH - editor.Height) / 2;
        }

        public void Row(Label label, Control editor)
        {
            PlaceLabel(label, Left, _labelWidth);
            PlaceEditor(editor, EditorX, _right - EditorX);
            _y += RowStep;
        }

        /// <summary>Hai cặp nhãn + ô trên một hàng, hai ô rộng bằng nhau.</summary>
        public void Pair(Label first, Control firstEditor, Label second, Control secondEditor)
        {
            int secondLabel;
            using (var font = AppFonts.Body(10f))
                secondLabel = (int)Math.Ceiling(TextRenderer.MeasureText(second.Text, font).Width / _s) + 8;
            int editor = (_right - EditorX - secondLabel - 2 * Gap) / 2;
            PlaceLabel(first, Left, _labelWidth);
            PlaceEditor(firstEditor, EditorX, editor);
            PlaceLabel(second, EditorX + editor + Gap, secondLabel);
            PlaceEditor(secondEditor, _right - editor, editor);
            _y += RowStep;
        }

        /// <summary>Hàng các lựa chọn (radio) nằm ngang.</summary>
        public void Options(Label label, params Control[] options)
        {
            PlaceLabel(label, Left, _labelWidth);
            int x = EditorX;
            foreach (Control c in options)
            {
                Place(c, x, _y + 2, 90, RowHeight - 4);
                x += 100;
            }
            _y += RowStep;
        }
    }
}
