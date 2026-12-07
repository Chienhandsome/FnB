namespace Kazuko_FnB.UI.Dialogs
{
    /// <summary>
    /// Vị trí các ô của tab thông tin (tọa độ 96 DPI). Rộng hơn bảng 1.2 của app gốc vì font và control của bản mới
    /// to hơn: cột nhãn trái, cặp ô giữa (nhãn + ô), rồi cột ảnh tách hẳn sang phải, không ô nào đè lên nhau.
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

        private void LayoutInfoTab()
        {
            PlaceLabel(_lblCode, _tabInfo, LabelX, 10, LabelWidth);
            PlaceLabel(_lblName, _tabInfo, LabelX, 36, LabelWidth);
            PlaceLabel(_lblEnglish, _tabInfo, LabelX, 61, LabelWidth);
            PlaceLabel(_lblSell, _tabInfo, LabelX, 88, LabelWidth);
            PlaceLabel(_lblSell2, _tabInfo, MidLabelX, 86, MidLabelWidth);
            PlaceLabel(_lblSell3, _tabInfo, LabelX, 114, LabelWidth);
            PlaceLabel(_lblSell4, _tabInfo, MidLabelX, 112, MidLabelWidth);
            PlaceLabel(_lblUnit, _tabInfo, LabelX, 139, LabelWidth);
            PlaceLabel(_lblBigUnit, _tabInfo, LabelX, 166, LabelWidth);
            PlaceLabel(_lblQuyDoi, _tabInfo, MidLabelX, 165, MidLabelWidth);
            PlaceLabel(_lblBuy, _tabInfo, LabelX, 192, LabelWidth);
            PlaceLabel(_lblCost, _tabInfo, MidLabelX, 192, MidLabelWidth);
            PlaceLabel(_lblGroup, _tabInfo, LabelX, 218, LabelWidth);
            PlaceLabel(_lblType, _tabInfo, LabelX, 244, LabelWidth);

            Place(_code, _tabInfo, FieldX, 6, NarrowWidth, 20, 0);
            Place(_name, _tabInfo, FieldX, 32, WideWidth, 20, 1);
            Place(_english, _tabInfo, FieldX, 58, WideWidth, 20, 2);
            Place(_sell, _tabInfo, FieldX, 84, NarrowWidth, 20, 3);
            Place(_sell2, _tabInfo, MidFieldX, 84, MidFieldWidth, 20, 4);
            Place(_sell3, _tabInfo, FieldX, 110, NarrowWidth, 20, 5);
            Place(_sell4, _tabInfo, MidFieldX, 110, MidFieldWidth, 20, 6);
            Place(_unit, _tabInfo, FieldX, 136, NarrowWidth, 21, 7);
            Place(_chkPriceByTime, _tabInfo, MidLabelX, 137, MidFieldX + MidFieldWidth - MidLabelX, 20, 8);
            Place(_bigUnit, _tabInfo, FieldX, 163, NarrowWidth, 21, 9);
            Place(_quyDoi, _tabInfo, MidFieldX, 163, 60, 20, 10);
            Place(_buy, _tabInfo, FieldX, 190, NarrowWidth, 20, 11);
            Place(_cost, _tabInfo, MidFieldX, 190, MidFieldWidth, 20, 12);
            Place(_group, _tabInfo, FieldX, 217, WideWidth, 21, 13);
            Place(_rBrew, _tabInfo, FieldX, 244, 220, 20, 14);
            Place(_rDual, _tabInfo, FieldX, 267, 220, 20, 15);
            Place(_rMaterial, _tabInfo, FieldX, 290, 220, 20, 16);
            Place(_rOpen, _tabInfo, FieldX, 313, 220, 20, 17);
            Place(_lblLegacyType, _tabInfo, FieldX, 336, WideWidth, 17, 18);

            Place(_lblImage, _tabInfo, ImageButtonX, 8, 36, 18, 25);
            Place(_pic, _tabInfo, PictureX, 6, PictureWidth, 156, 19);
            Place(_btnPasteImage, _tabInfo, ImageButtonX, 32, 32, 28, 20);
            Place(_btnPickImage, _tabInfo, ImageButtonX, 66, 32, 28, 21);
            Place(_btnClearImage, _tabInfo, ImageButtonX, 100, 32, 28, 22);
            Place(_lnkBuy, _tabInfo, PictureX, 190, PictureWidth, 19, 23);
            Place(_lnkSell, _tabInfo, PictureX, 214, PictureWidth, 19, 24);

            float s = Dpi;
            _lblQuyDoiDetail.SetBounds((int)((MidFieldX + 66) * s), (int)(165 * s), (int)(200 * s), (int)(20 * s));
            _lblQuyDoiDetail.TabStop = false;
            _tabInfo.Controls.Add(_lblQuyDoiDetail);
            _lblBuyUnit.SetBounds((int)((FieldX + NarrowWidth + 4) * s), (int)(192 * s), (int)(72 * s), (int)(20 * s));
            _lblBuyUnit.AutoEllipsis = true;
            _lblBuyUnit.TabStop = false;
            _tabInfo.Controls.Add(_lblBuyUnit);
        }
    }
}
