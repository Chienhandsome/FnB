using System.Drawing;
using System.Windows.Forms;

namespace Kazuko_FnB.UI.Dialogs
{
    /// <summary>
    /// Vị trí các ô của tab thông tin (tọa độ 96 DPI), xếp theo HÀNG cách đều <see cref="RowPitch"/>:
    /// cột nhãn trái, cặp ô giữa (nhãn + ô), rồi cột ảnh tách hẳn sang phải. Ô nhập theo theme cao ~24px (96 DPI)
    /// nên hàng cách 30px để viền bo góc không chạm nhau. Nhãn được căn giữa theo chiều cao thật của ô cùng hàng
    /// (<see cref="AlignInfoLabels"/>), không đoán bằng tọa độ.
    /// </summary>
    internal sealed partial class ProductEditDialog
    {
        private const int LabelX = 8;
        private const int LabelWidth = 152;
        private const int FieldX = 164;
        private const int NarrowWidth = 100;
        private const int MidLabelX = 342;
        private const int MidLabelWidth = 72;
        private const int MidFieldX = 418;
        private const int MidFieldWidth = 108;
        private const int WideWidth = MidFieldX + MidFieldWidth - FieldX;
        private const int ImageButtonX = 536;
        private const int PictureX = 574;
        private const int PictureWidth = 170;
        private const int RowTop = 6;
        private const int RowPitch = 30;
        private const int RadioWidth = 180;

        private static int RowY(int row)
        {
            return RowTop + row * RowPitch;
        }

        private void LayoutInfoTab()
        {
            PlaceLabel(_lblCode, _tabInfo, LabelX, RowY(0), LabelWidth);
            PlaceLabel(_lblName, _tabInfo, LabelX, RowY(1), LabelWidth);
            PlaceLabel(_lblEnglish, _tabInfo, LabelX, RowY(2), LabelWidth);
            PlaceLabel(_lblSell, _tabInfo, LabelX, RowY(3), LabelWidth);
            PlaceLabel(_lblSell2, _tabInfo, MidLabelX, RowY(3), MidLabelWidth);
            PlaceLabel(_lblSell3, _tabInfo, LabelX, RowY(4), LabelWidth);
            PlaceLabel(_lblSell4, _tabInfo, MidLabelX, RowY(4), MidLabelWidth);
            PlaceLabel(_lblUnit, _tabInfo, LabelX, RowY(5), LabelWidth);
            PlaceLabel(_lblBigUnit, _tabInfo, LabelX, RowY(6), LabelWidth);
            PlaceLabel(_lblQuyDoi, _tabInfo, MidLabelX, RowY(6), MidLabelWidth);
            PlaceLabel(_lblBuy, _tabInfo, LabelX, RowY(7), LabelWidth);
            PlaceLabel(_lblCost, _tabInfo, MidLabelX, RowY(7), MidLabelWidth);
            PlaceLabel(_lblGroup, _tabInfo, LabelX, RowY(8), LabelWidth);
            PlaceLabel(_lblType, _tabInfo, LabelX, RowY(9), LabelWidth);

            Place(_code, _tabInfo, FieldX, RowY(0), NarrowWidth, 20, 0);
            Place(_name, _tabInfo, FieldX, RowY(1), WideWidth, 20, 1);
            Place(_english, _tabInfo, FieldX, RowY(2), WideWidth, 20, 2);
            Place(_sell, _tabInfo, FieldX, RowY(3), NarrowWidth, 20, 3);
            Place(_sell2, _tabInfo, MidFieldX, RowY(3), MidFieldWidth, 20, 4);
            Place(_sell3, _tabInfo, FieldX, RowY(4), NarrowWidth, 20, 5);
            Place(_sell4, _tabInfo, MidFieldX, RowY(4), MidFieldWidth, 20, 6);
            Place(_unit, _tabInfo, FieldX, RowY(5), NarrowWidth, 21, 7);
            Place(_chkPriceByTime, _tabInfo, MidLabelX, RowY(5), MidFieldX + MidFieldWidth - MidLabelX, 24, 8);
            Place(_bigUnit, _tabInfo, FieldX, RowY(6), NarrowWidth, 21, 9);
            Place(_quyDoi, _tabInfo, MidFieldX, RowY(6), 60, 20, 10);
            Place(_buy, _tabInfo, FieldX, RowY(7), NarrowWidth, 20, 11);
            Place(_cost, _tabInfo, MidFieldX, RowY(7), MidFieldWidth, 20, 12);
            Place(_group, _tabInfo, FieldX, RowY(8), WideWidth, 21, 13);
            // Loại mặt hàng: 2 cột x 2 hàng cho 4 radio chính + hàng 3 là radio thứ 5 "Khác" và ô chọn bên phải,
            // vừa khít chiều cao cố định của tab ở cả 100% và 125% DPI (spec loai-mat-hang-khac §2).
            int radioTop = RowY(9) - 2;
            const int otherRadioWidth = 72;
            Place(_rBrew, _tabInfo, FieldX, radioTop, RadioWidth, 24, 14);
            Place(_rDual, _tabInfo, FieldX + RadioWidth, radioTop, RadioWidth, 24, 15);
            Place(_rMaterial, _tabInfo, FieldX, radioTop + 24, RadioWidth, 24, 16);
            Place(_rOpen, _tabInfo, FieldX + RadioWidth, radioTop + 24, RadioWidth, 24, 17);
            Place(_rOther, _tabInfo, FieldX, radioTop + 48, otherRadioWidth, 24, 18);
            Place(_otherType, _tabInfo, FieldX + otherRadioWidth + 4, radioTop + 48, WideWidth - otherRadioWidth - 4, 21, 19);
            _otherType.Visible = false;

            Place(_lblImage, _tabInfo, ImageButtonX, 8, 36, 18, 25);
            Place(_pic, _tabInfo, PictureX, 6, PictureWidth, 156, 19);
            Place(_btnPasteImage, _tabInfo, ImageButtonX, 32, 32, 28, 20);
            Place(_btnPickImage, _tabInfo, ImageButtonX, 66, 32, 28, 21);
            Place(_btnClearImage, _tabInfo, ImageButtonX, 100, 32, 28, 22);
            Place(_btnBuyHistory, _tabInfo, PictureX, RowY(7) - 4, PictureWidth, 30, 23);
            Place(_btnSellHistory, _tabInfo, PictureX, RowY(8) + 2, PictureWidth, 30, 24);

            float s = Dpi;
            _lblQuyDoiDetail.SetBounds((int)((MidFieldX + 66) * s), (int)(RowY(6) * s), (int)(200 * s), (int)(20 * s));
            _lblQuyDoiDetail.TabStop = false;
            _tabInfo.Controls.Add(_lblQuyDoiDetail);
            _lblBuyUnit.SetBounds((int)((FieldX + NarrowWidth + 4) * s), (int)(RowY(7) * s), (int)(72 * s), (int)(20 * s));
            _lblBuyUnit.AutoEllipsis = true;
            _lblBuyUnit.TabStop = false;
            _tabInfo.Controls.Add(_lblBuyUnit);

            // Ô nhập tự đặt chiều cao theo font/theme (đổi khi đổi bảng màu): căn lại nhãn mỗi lần tab bố trí.
            _tabInfo.Layout += delegate { AlignInfoLabels(); };
            AlignInfoLabels();
        }

        /// <summary>Đặt nhãn cùng đỉnh, cùng chiều cao với ô của hàng đó và căn chữ giữa theo chiều dọc.</summary>
        private void AlignInfoLabels()
        {
            AlignLabel(_lblCode, _code);
            AlignLabel(_lblName, _name);
            AlignLabel(_lblEnglish, _english);
            AlignLabel(_lblSell, _sell);
            AlignLabel(_lblSell2, _sell2);
            AlignLabel(_lblSell3, _sell3);
            AlignLabel(_lblSell4, _sell4);
            AlignLabel(_lblUnit, _unit);
            AlignLabel(_lblBigUnit, _bigUnit);
            AlignLabel(_lblQuyDoi, _quyDoi);
            AlignLabel(_lblQuyDoiDetail, _quyDoi);
            AlignLabel(_lblBuy, _buy);
            AlignLabel(_lblBuyUnit, _buy);
            AlignLabel(_lblCost, _cost);
            AlignLabel(_lblGroup, _group);
            AlignLabel(_lblType, _rBrew);
        }

        private static void AlignLabel(Label label, Control field)
        {
            if (label.TextAlign != ContentAlignment.MiddleLeft)
                label.TextAlign = ContentAlignment.MiddleLeft;
            if (label.Top != field.Top || label.Height != field.Height)
                label.SetBounds(label.Left, field.Top, label.Width, field.Height);
        }
    }
}
