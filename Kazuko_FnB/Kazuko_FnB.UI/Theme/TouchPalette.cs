using System.Drawing;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Theme
{
    /// <summary>
    /// Bảng màu và kiểu chữ riêng cho chế độ POS cảm ứng (đối chiếu đúng ảnh app gốc).
    /// Mọi màn hình trong Touch/ lấy màu và cỡ chữ từ đây và ThemeManager, không ghi màu cứng trong View.
    /// </summary>
    public static class TouchPalette
    {
        // Nền các màn hình cảm ứng (đối chiếu ảnh gốc)
        public static readonly Color LoginBackground = Color.FromArgb(42, 12, 8);        // nâu đỏ rất đậm
        public static readonly Color LoginBannerBack = Color.FromArgb(196, 12, 12);      // banner đỏ góc trên phải
        public static readonly Color LoginFooterPillBack = Color.FromArgb(66, 30, 24);   // dải thông tin phiên bản/CSDL
        public static readonly Color LoginKbButtonBack = Color.FromArgb(118, 36, 30);    // nút bàn phím ảo cạnh ô nhập
        public static readonly Color LoginPowerBack = Color.FromArgb(72, 22, 18);        // nút tắt nguồn góc dưới phải
        public static readonly Color LoginSubmitBack = Color.FromArgb(24, 108, 36);      // nút Đăng nhập (xanh lá đậm)
        public static readonly Color LoginResetBack = Color.FromArgb(106, 34, 118);      // nút Nhập lại (tím)
        public static readonly Color LoginErrorFore = Color.FromArgb(255, 208, 96);      // chữ lỗi dễ đọc trên nền tối

        public static readonly Color MapBackground = Color.FromArgb(56, 122, 174);       // xanh thép như ảnh gốc
        public static readonly Color OrderBackground = Color.FromArgb(56, 122, 174);     // xanh thép như ảnh gốc
        public static readonly Color PanelSurface = Color.FromArgb(240, 245, 251);
        public static readonly Color BillSurface = Color.FromArgb(255, 255, 255);
        public static readonly Color BillHeaderSurface = Color.FromArgb(255, 255, 255);
        public static readonly Color BillTotalSurface = Color.FromArgb(255, 255, 255);
        public static readonly Color BillPillBlue = Color.FromArgb(62, 128, 180);        // ô Số khách, Khách hàng, Giảm giá
        public static readonly Color BillPillGray = Color.FromArgb(150, 152, 156);       // ô Tiền hàng
        public static readonly Color BillPillRed = Color.FromArgb(156, 14, 14);          // ô Tổng cộng
        public static readonly Color DialogBackground = Color.FromArgb(244, 248, 252);
        public static readonly Color DialogHeaderBackground = Color.FromArgb(56, 122, 174);

        // Trạng thái bàn trên sơ đồ G2: đỏ tươi = có khách, tím = đã in tạm tính, xám = trống
        public static readonly Color TableOccupiedBack = Color.FromArgb(255, 18, 12);
        public static readonly Color TableTempPrintedBack = Color.FromArgb(132, 42, 168);
        public static readonly Color TableEmptyBack = Color.FromArgb(148, 152, 156);
        public static readonly Color TableTileBorder = Color.FromArgb(228, 236, 244);

        // Màu mặc định khi MAUSAC trên dữ liệu (DKHUVUC, DNHOMMATHANG, DMATHANG) chưa đặt
        public static readonly Color UserHeaderBack = Color.FromArgb(18, 112, 24);
        public static readonly Color DefaultAreaBack = Color.FromArgb(216, 102, 28);
        public static readonly Color SelectedAreaBorder = Color.FromArgb(255, 224, 72);
        public static readonly Color DefaultGroupBack = Color.FromArgb(18, 96, 108);
        public static readonly Color DefaultItemBack = Color.FromArgb(30, 88, 106);
        public static readonly Color TempLockedItemBack = Color.FromArgb(128, 134, 140);

        // Dòng hóa đơn G3: chạm tô vàng và dải 4 nút đè lên đầu hóa đơn
        public static readonly Color SelectedLineBack = Color.FromArgb(255, 234, 120);
        public static readonly Color AlternateLineBack = Color.FromArgb(246, 249, 252);
        public static readonly Color LineSeparator = Color.FromArgb(214, 222, 232);
        public static readonly Color LineActionOverlayBack = Color.FromArgb(32, 82, 126);

        // Các hộp thoại sửa dòng / ghi chú / giảm giá / chế biến
        public static readonly Color ActiveInputBack = Color.FromArgb(255, 248, 212);
        public static readonly Color ReadOnlySurface = Color.FromArgb(232, 238, 246);
        public static readonly Color NotePresetBack = Color.FromArgb(44, 108, 156);
        public static readonly Color PriceChoiceBack = Color.FromArgb(36, 102, 148);
        public static readonly Color StationReadyBack = Color.FromArgb(228, 244, 234);
        public static readonly Color StationWarnBack = Color.FromArgb(252, 226, 226);
        public static readonly Color StationWarnFore = Color.FromArgb(176, 20, 20);

        // Màu từng nút chức năng đúng theo ảnh gốc
        // G2 Sơ đồ bàn (cột phải 1 cột dọc):
        public static readonly Color MapOpenBillsBack = Color.FromArgb(164, 162, 12);    // vàng ô liu (Đang mở)
        public static readonly Color MapStatsBack = Color.FromArgb(16, 26, 106);         // xanh navy (Thống kê)
        public static readonly Color MapCloseBack = Color.FromArgb(92, 16, 18);          // nâu đỏ (Đóng)
        public static readonly Color MapLogoutBack = Color.FromArgb(18, 112, 28);        // xanh lá đậm (Đăng xuất)

        // G3 Gọi món (cột trái + Tìm kiếm):
        public static readonly Color OrderCancelBack = Color.FromArgb(214, 16, 16);      // đỏ (Hủy hóa đơn)
        public static readonly Color OrderDiscountBack = Color.FromArgb(98, 18, 18);     // nâu đỏ (Giảm giá)
        public static readonly Color OrderMoveBack = Color.FromArgb(128, 124, 12);       // vàng ô liu (Chuyển bàn)
        public static readonly Color OrderMergeBack = Color.FromArgb(20, 122, 116);      // xanh mòng két (Gộp bàn)
        public static readonly Color OrderKitchenBack = Color.FromArgb(108, 18, 112);    // tím (Chế biến)
        public static readonly Color OrderPayBack = Color.FromArgb(18, 146, 36);         // xanh lá (Thanh toán)
        public static readonly Color OrderCloseBack = Color.FromArgb(228, 92, 18);       // cam (Đóng cửa sổ)
        public static readonly Color OrderSearchBack = Color.FromArgb(20, 122, 116);     // xanh mòng két (Tìm kiếm)
        public static readonly Color OrderCheckItemsBack = Color.FromArgb(24, 88, 152);  // xanh dương (Kiểm đồ)

        // G9 Chọn bàn (chuyển/gộp — goc-chon-ban.jpg)
        public static readonly Color PickTableBackground = Color.FromArgb(132, 64, 184); // nền tím
        public static readonly Color PickRefreshBack = Color.FromArgb(12, 98, 18);       // xanh lá đậm (Làm mới)
        public static readonly Color PickCancelBack = Color.FromArgb(204, 16, 16);       // đỏ (Hủy bỏ)

        // G8 Xác nhận thanh toán (goc-thanh-toan.jpg)
        public static readonly Color PayBackground = Color.FromArgb(14, 56, 74);         // nền xanh đậm ngoài cùng
        public static readonly Color PayHeaderBack = Color.FromArgb(84, 128, 158);       // dải tiêu đề XÁC NHẬN THANH TOÁN
        public static readonly Color PayPanelBack = Color.FromArgb(84, 128, 158);        // khung giữa
        public static readonly Color PayDenomBack = Color.FromArgb(14, 86, 18);          // xanh lá đậm mệnh giá & Đóng bill không in
        public static readonly Color PayReadOnlyBoxBack = Color.FromArgb(224, 248, 252); // xanh nhạt Nợ cũ / Tiền hóa đơn
        public static readonly Color PayTotalBoxBack = Color.FromArgb(255, 16, 12);      // đỏ tươi Tổng cộng
        public static readonly Color PayBackspaceBack = Color.FromArgb(244, 138, 16);    // cam nút xóa lùi
        public static readonly Color PayPrepaidBoxBack = Color.FromArgb(16, 138, 132);   // xanh ngọc Thẻ trả trước
        public static readonly Color PayPrepaidCaptionBack = Color.FromArgb(14, 108, 104); // nhãn nút Thẻ trả trước
        public static readonly Color PayPrepaidClearBack = Color.FromArgb(164, 14, 14);  // nút bỏ thẻ trả trước
        public static readonly Color PayChangeBoxBack = Color.FromArgb(16, 186, 248);    // xanh sáng Trả lại
        public static readonly Color PayTempPrintBack = Color.FromArgb(116, 114, 16);    // vàng ô liu In tạm tính
        public static readonly Color PayClosePrintBack = Color.FromArgb(88, 18, 92);     // tím đậm Đóng bill và in
        public static readonly Color PayCloseNoPrintBack = Color.FromArgb(14, 86, 18);   // xanh lá đậm Đóng bill không in
        public static readonly Color PayCancelBack = Color.FromArgb(164, 14, 14);        // đỏ đậm Hủy bỏ

        // G10 Đang mở (goc-dang-mo.jpg) và hộp chọn số lượng Chuyển hóa đơn
        public static readonly Color OpenBillTileBack = Color.FromArgb(24, 88, 84);      // xanh rêu đậm ô hóa đơn đang mở
        public static readonly Color OpenBillCloseBack = Color.FromArgb(216, 18, 18);    // đỏ tươi nút Đóng
        public static readonly Color TransferAllBack = Color.FromArgb(14, 92, 18);       // xanh lá đậm nút Tất cả (n)
        public static readonly Color TransferOtherBack = Color.FromArgb(88, 18, 92);     // tím đậm nút Khác

        // G10 Thống kê cảm ứng (goc-thong-ke.jpg)
        public static readonly Color StatsBackground = Color.FromArgb(14, 56, 74);       // nền xanh đậm ngoài cùng
        public static readonly Color StatsHeaderBack = Color.FromArgb(84, 128, 158);     // thanh tiêu đề THỐNG KÊ - TÀI KHOẢN
        public static readonly Color StatsPillBack = Color.FromArgb(255, 255, 198);      // ô vàng kem ngày & ô tổng
        public static readonly Color StatsPillFore = Color.FromArgb(156, 20, 20);        // chữ đỏ đậm trong ô tổng
        public static readonly Color StatsTabActiveBack = Color.FromArgb(26, 132, 232);  // tab đang chọn (xanh dương sáng)
        public static readonly Color StatsTabInactiveBack = Color.FromArgb(132, 134, 136); // tab không chọn (xám)
        public static readonly Color StatsListSurface = Color.FromArgb(218, 218, 218);   // nền khung danh sách bên trái
        public static readonly Color StatsBillTileBack = Color.FromArgb(24, 88, 84);     // ô hóa đơn trong danh sách 2x8
        public static readonly Color StatsBillSelectedBack = Color.FromArgb(26, 114, 168); // ô hóa đơn đang chọn
        public static readonly Color StatsTableHeaderBack = Color.FromArgb(44, 96, 128); // thanh tiêu đề cột tab Thu chi / Mặt hàng
        public static readonly Color StatsPrintReportBack = Color.FromArgb(96, 18, 18);  // nâu đỏ đậm nút In báo cáo kết ca
        public static readonly Color StatsReprintBack = Color.FromArgb(22, 112, 138);    // xanh ngọc đậm nút In lại khi bật
        public static readonly Color StatsExitBack = Color.FromArgb(146, 20, 20);        // đỏ đậm nút Thoát
        public static readonly Color StatsDateTodayBack = Color.FromArgb(24, 122, 52);   // nút Hôm nay trong hộp chọn ngày
        public static readonly Color StatsDateSelectedBack = Color.FromArgb(26, 132, 232); // ngày đang chọn trong lịch cảm ứng

        // Menu chính cảm ứng (docs/specs/pos-cam-ung/menu-chinh.md)
        public static readonly Color MenuBackground = Color.FromArgb(14, 56, 74);        // nền xanh đậm toàn màn hình
        public static readonly Color MenuHeaderBack = Color.FromArgb(44, 96, 128);       // thanh tiêu đề trên
        public static readonly Color MenuFooterBack = Color.FromArgb(24, 68, 92);        // thanh trạng thái dưới
        public static readonly Color MenuFooterDivider = Color.FromArgb(84, 128, 158);   // đường ngăn thanh trạng thái
        public static readonly Color MenuGroupBack = Color.FromArgb(30, 88, 124);        // nút nhóm cột trái (chưa chọn)
        public static readonly Color MenuGroupSelectedBack = Color.FromArgb(216, 86, 20); // nút nhóm cột trái đang chọn (cam đậm)
        public static readonly Color MenuSubPanelBack = Color.FromArgb(24, 72, 98);      // nền cột giữa chứa mục con
        public static readonly Color MenuSubItemBack = Color.FromArgb(42, 108, 146);     // ô mục con lá
        public static readonly Color MenuSubFolderBack = Color.FromArgb(28, 96, 106);    // ô thư mục con (Cơ sở dữ liệu..., nhóm báo cáo)
        public static readonly Color MenuSubBackButtonBack = Color.FromArgb(116, 114, 16); // ô "..." quay lại cấp trên
        public static readonly Color MenuActionServiceBack = Color.FromArgb(18, 134, 48); // nút Sử dụng dịch vụ
        public static readonly Color MenuActionInventoryBack = Color.FromArgb(20, 122, 116); // nút Tồn kho
        public static readonly Color MenuActionNoteBack = Color.FromArgb(164, 162, 12);  // nút Ghi chú
        public static readonly Color MenuActionLogoutBack = Color.FromArgb(164, 14, 14); // nút Đăng xuất
        public static readonly Color MenuHostHeaderBack = Color.FromArgb(44, 96, 128);   // thanh tiêu đề cửa sổ bọc màn desktop
        public static readonly Color MenuHostExitBack = Color.FromArgb(164, 14, 14);     // nút Thoát của cửa sổ bọc màn desktop

        // Cảnh báo hóa đơn mở từ ngày cũ (goc-canh-bao-ngay-cu.jpg)
        public static readonly Color WarningDialogHeaderBack = Color.FromArgb(108, 146, 182);
        public static readonly Color WarningDialogTitleFore = Color.FromArgb(248, 212, 32);
        public static readonly Color WarningDialogBodyBack = Color.FromArgb(44, 108, 156);

        // G4 Sửa dòng (goc-sua-dong.jpg), G5 Bàn phím số (goc-ban-phim-so.jpg), G7 Giảm giá nhóm (goc-giam-gia-nhom.jpg)
        public static readonly Color DarkRedBannerBack = Color.FromArgb(128, 8, 8);      // tiêu đề đỏ đậm
        public static readonly Color GroupFrameBorder = Color.FromArgb(136, 180, 214);   // viền khung THAY ĐỔI SỐ LƯỢNG
        public static readonly Color LineEditPlusBack = Color.FromArgb(14, 92, 18);      // xanh lá đậm +1..+4, + Số khác, Đặt SL, Thực hiện
        public static readonly Color LineEditMinusBack = Color.FromArgb(216, 86, 20);    // cam đỏ -1..-4, -Số khác
        public static readonly Color LineEditPriceBack = Color.FromArgb(18, 92, 88);     // xanh mòng két đậm Đổi giá
        public static readonly Color LineEditTransferBack = Color.FromArgb(88, 18, 92);  // tím đậm Chuyển hóa đơn
        public static readonly Color LineEditNoteBack = Color.FromArgb(146, 148, 14);    // vàng ô liu Sửa ghi chú
        public static readonly Color LineEditDiscountBack = Color.FromArgb(12, 18, 134); // xanh dương đậm Giảm giá
        public static readonly Color LineEditCancelBack = Color.FromArgb(216, 16, 16);   // đỏ tươi Hủy bỏ
        public static readonly Color NumpadHeaderBack = Color.FromArgb(112, 62, 14);     // nâu tiêu đề bàn phím số
        public static readonly Color NumpadKeyBack = Color.FromArgb(30, 88, 108);        // xanh đen phím số
        public static readonly Color NumpadBackspaceBack = Color.FromArgb(228, 96, 22);  // cam phím xóa lùi
        public static readonly Color NumpadOkBack = Color.FromArgb(14, 92, 18);          // xanh lá đậm phím đồng ý
        public static readonly Color NumpadCancelBack = Color.FromArgb(164, 14, 14);     // đỏ đậm phím Hủy bỏ

        // Nút chung và bàn phím cảm ứng
        public static readonly Color PrimaryButtonBack = Color.FromArgb(25, 118, 210);
        public static readonly Color SuccessButtonBack = Color.FromArgb(24, 134, 48);
        public static readonly Color DangerButtonBack = Color.FromArgb(196, 32, 32);
        public static readonly Color WarningButtonBack = Color.FromArgb(212, 122, 18);
        public static readonly Color NeutralButtonBack = Color.FromArgb(72, 92, 116);
        public static readonly Color PagerButtonBack = Color.FromArgb(22, 68, 108);
        public static readonly Color PagerButtonDisabledBack = Color.FromArgb(78, 126, 166);
        public static readonly Color GearButtonBack = Color.FromArgb(40, 86, 126);

        // Hộp "Thiết lập cột hiển thị" (banh-rang.md) và hộp chọn 48 màu
        public static readonly Color ChooserBackground = Color.FromArgb(14, 56, 74);
        public static readonly Color ChooserHeaderBack = Color.FromArgb(44, 96, 128);
        public static readonly Color ChooserListSurface = Color.FromArgb(24, 72, 98);
        public static readonly Color ChooserListHeaderBack = Color.FromArgb(34, 86, 118);
        public static readonly Color ChooserColTileBack = Color.FromArgb(42, 108, 146);
        public static readonly Color ChooserColSelectedBack = Color.FromArgb(216, 110, 22);
        public static readonly Color ChooserFormatPanelBack = Color.FromArgb(20, 68, 92);
        public static readonly Color ChooserPreviewSurface = Color.FromArgb(56, 122, 174);
        public static readonly Color ChooserActionBack = Color.FromArgb(30, 96, 138);
        public static readonly Color ChooserActiveToggleBack = Color.FromArgb(24, 134, 48);
        public static readonly Color ChooserRemoveBack = Color.FromArgb(182, 86, 20);
        public static readonly Color ChooserRemoveAllBack = Color.FromArgb(156, 28, 28);
        public static readonly Color ChooserFormatBtnBack = Color.FromArgb(108, 36, 124);
        public static readonly Color ChooserUpdateBack = Color.FromArgb(18, 134, 42);
        public static readonly Color ChooserExitBack = Color.FromArgb(164, 18, 18);
        public static readonly Color ColorDialogBack = Color.FromArgb(24, 64, 88);

        // Đúng 48 màu theo thứ tự gốc trong banh-rang.md §2
        public static readonly Color[] GridColorChoices =
        {
            Color.FromArgb(0x40, 0x00, 0x40), Color.FromArgb(0x00, 0x00, 0x40), Color.FromArgb(0x00, 0x40, 0x40), Color.FromArgb(0x00, 0x40, 0x00),
            Color.FromArgb(0x40, 0x40, 0x00), Color.FromArgb(0x80, 0x40, 0x40), Color.FromArgb(0x40, 0x00, 0x00), Color.FromArgb(0x80, 0x00, 0x80),
            Color.FromArgb(0x00, 0x00, 0x80), Color.FromArgb(0x00, 0x80, 0x80), Color.FromArgb(0x00, 0x80, 0x00), Color.FromArgb(0x80, 0x80, 0x00),
            Color.FromArgb(0x80, 0x40, 0x00), Color.FromArgb(0x80, 0x00, 0x00), Color.FromArgb(0xC0, 0x00, 0xC0), Color.FromArgb(0x00, 0x00, 0xC0),
            Color.FromArgb(0x00, 0xC0, 0xC0), Color.FromArgb(0x00, 0xC0, 0x00), Color.FromArgb(0xC0, 0xC0, 0x00), Color.FromArgb(0xC0, 0x40, 0x00),
            Color.FromArgb(0xC0, 0x00, 0x00), Color.FromArgb(0xFF, 0x00, 0xFF), Color.FromArgb(0x00, 0x00, 0xFF), Color.FromArgb(0x00, 0xFF, 0xFF),
            Color.FromArgb(0x00, 0xFF, 0x00), Color.FromArgb(0xFF, 0xFF, 0x00), Color.FromArgb(0xFF, 0x80, 0x00), Color.FromArgb(0xFF, 0x00, 0x00),
            Color.FromArgb(0xFF, 0x80, 0xFF), Color.FromArgb(0x80, 0x80, 0xFF), Color.FromArgb(0x80, 0xFF, 0xFF), Color.FromArgb(0x80, 0xFF, 0x80),
            Color.FromArgb(0xFF, 0xFF, 0x80), Color.FromArgb(0xFF, 0xC0, 0x80), Color.FromArgb(0xFF, 0x80, 0x80), Color.FromArgb(0x00, 0x00, 0x00),
            Color.FromArgb(0x40, 0x40, 0x40), Color.FromArgb(0x80, 0x80, 0x80), Color.FromArgb(0xC0, 0xC0, 0xC0), Color.FromArgb(0xE0, 0xE0, 0xE0),
            Color.FromArgb(0xFF, 0xC0, 0xFF), Color.FromArgb(0xC0, 0xC0, 0xFF), Color.FromArgb(0xC0, 0xFF, 0xFF), Color.FromArgb(0xC0, 0xFF, 0xC0),
            Color.FromArgb(0xFF, 0xFF, 0xC0), Color.FromArgb(0xFF, 0xE0, 0xC0), Color.FromArgb(0xFF, 0xC0, 0xC0), Color.FromArgb(0xFF, 0xFF, 0xFF)
        };
        public static readonly Color KeyButtonBack = Color.FromArgb(238, 243, 249);
        public static readonly Color KeyButtonPressedBack = Color.FromArgb(188, 212, 238);
        public static readonly Color KeyAccentBack = Color.FromArgb(214, 226, 240);
        public static readonly Color InputSurface = Color.FromArgb(255, 255, 255);
        public static readonly Color BorderColor = Color.FromArgb(220, 228, 236);
        public static readonly Color ButtonLightBorder = Color.FromArgb(228, 234, 240);

        // Thông số và màu khối/bóng 3D dùng chung cho POS cảm ứng (phương án A)
        public const int ButtonCornerRadius = 10;
        public const float ButtonDepthPx = 5f;
        public const float ButtonShadowPx = 3f;
        public const float ButtonPressShiftPx = 4f;
        public const float ButtonBorderWidthPx = 2f;
        public const float SelectedBorderWidthPx = 3f;
        public const float DisabledMaxDepthPx = 2f;
        public const float LowButtonHeightThresholdPx = 34f;

        public const int TileCornerRadius = 8;
        public const float TileDepthPx = 4f;
        public const float TileShadowPx = 2f;
        public const float TilePressShiftPx = 3f;
        public const float TileBorderWidthPx = 2f;

        public static readonly Color ShadowColorOuter = Color.FromArgb(24, 0, 0, 0);
        public static readonly Color ShadowColorInner = Color.FromArgb(50, 0, 0, 0);
        public static readonly Color ShadowColorPressed = Color.FromArgb(32, 0, 0, 0);
        public static readonly Color SoftBoxShadowOuter = Color.FromArgb(18, 0, 0, 0);
        public static readonly Color SoftBoxShadowInner = Color.FromArgb(40, 0, 0, 0);
        public static readonly Color BillFrameBorderColor = Color.FromArgb(172, 190, 208);

        // Chữ
        public static readonly Color TextDark = Color.FromArgb(22, 32, 46);
        public static readonly Color TextMuted = Color.FromArgb(88, 102, 120);
        public static readonly Color TextLight = Color.FromArgb(255, 255, 255);
        public static readonly Color TotalHighlightFore = Color.FromArgb(186, 22, 22);
        public static readonly Color PromoFore = Color.FromArgb(24, 122, 52);

        /// <summary>Màu nền ô bàn theo trạng thái từ TableService (giống quy tắc xác định trạng thái của TableMapView).</summary>
        public static Color ResolveTableBackColor(TableStatus status)
        {
            switch (status)
            {
                case TableStatus.InUse:
                    return TableOccupiedBack;
                case TableStatus.TempPrinted:
                    return TableTempPrintedBack;
                default:
                    return TableEmptyBack;
            }
        }

        /// <summary>Kiểm tra dữ liệu có đặt màu MAUSAC hợp lệ (khác null, khác 0, alpha > 0) hay không.</summary>
        public static bool HasDataColor(int? colorArgb)
        {
            if (!colorArgb.HasValue || colorArgb.Value == 0)
                return false;
            return Color.FromArgb(colorArgb.Value).A != 0;
        }

        /// <summary>Chuyển ARGB lưu trong cấu hình cột/ô sang Color; 0 hoặc trong suốt thì trả fallback.</summary>
        public static Color FromArgbOrFallback(int colorArgb, Color fallback)
        {
            if (colorArgb == 0)
                return fallback;
            Color c = Color.FromArgb(colorArgb);
            return c.A == 0 ? fallback : Color.FromArgb(255, c.R, c.G, c.B);
        }

        /// <summary>Đọc màu ARGB từ cột MAUSAC của dữ liệu; null hoặc 0 hoặc alpha=0 thì trả màu mặc định.</summary>
        public static Color ResolveDataColor(int? colorArgb, Color fallback)
        {
            if (!colorArgb.HasValue || colorArgb.Value == 0)
                return fallback;
            Color c = Color.FromArgb(colorArgb.Value);
            return c.A == 0 ? fallback : c;
        }

        /// <summary>Chọn màu chữ tương phản (tối trên nền sáng, sáng trên nền tối).</summary>
        public static Color ReadableForeColor(Color background)
        {
            double lum = (0.299 * background.R + 0.587 * background.G + 0.114 * background.B) / 255.0;
            return lum > 0.62 ? TextDark : TextLight;
        }

        /// <summary>Màu nhấn nhẹ khi giữ ngón tay trên nút/ô.</summary>
        public static Color PressedShade(Color baseColor)
        {
            double lum = RelativeLuminance(baseColor);
            if (lum > 0.5)
                return Color.FromArgb(
                    MathMax(0, baseColor.R - 26),
                    MathMax(0, baseColor.G - 26),
                    MathMax(0, baseColor.B - 26));
            return Color.FromArgb(
                MathMin(255, baseColor.R + 28),
                MathMin(255, baseColor.G + 28),
                MathMin(255, baseColor.B + 28));
        }

        /// <summary>Màu sáng nhẹ khi rê chuột lên nút cảm ứng.</summary>
        public static Color HoverShade(Color baseColor)
        {
            return BlendColor(baseColor, Color.White, 0.06f);
        }

        /// <summary>
        /// Viền 2px cho nút/ô 3D: suy ra trực tiếp từ màu nền của chính nút (sáng hơn nền).
        /// Với nền rất sáng gần trắng (ô nhập/phím sáng), giảm nhẹ độ sáng để viền không bị chìm.
        /// </summary>
        public static Color ButtonBorderShade(Color fill)
        {
            double lum = RelativeLuminance(fill);
            if (lum > 0.82)
                return BlendColor(fill, Color.Black, 0.16f);
            float amount = lum < 0.20 ? 0.36f : 0.28f;
            return BlendColor(fill, Color.White, amount);
        }

        /// <summary>Cạnh dưới đậm tạo khối 3D: màu tối hơn suy ra trực tiếp từ màu nền của chính nút.</summary>
        public static Color ButtonBottomEdgeShade(Color fill)
        {
            double lum = RelativeLuminance(fill);
            if (lum > 0.82)
                return BlendColor(fill, Color.Black, 0.26f);
            float amount = lum < 0.22 ? 0.50f : 0.38f;
            return BlendColor(fill, Color.Black, amount);
        }

        /// <summary>Viền 1px mảnh cho ô tổng tiền / thẻ phẳng, suy ra từ màu nền ô.</summary>
        public static Color FlatBoxBorderShade(Color fill)
        {
            return BlendColor(fill, Color.Black, 0.24f);
        }

        private static double RelativeLuminance(Color c)
        {
            return (0.299 * c.R + 0.587 * c.G + 0.114 * c.B) / 255.0;
        }

        private static Color BlendColor(Color a, Color b, float t)
        {
            if (t < 0f) t = 0f;
            if (t > 1f) t = 1f;
            return Color.FromArgb(
                (int)(a.R + (b.R - a.R) * t),
                (int)(a.G + (b.G - a.G) * t),
                (int)(a.B + (b.B - a.B) * t));
        }

        public static Font CreateBodyFont(float sizeDelta = 0f, FontStyle style = FontStyle.Regular)
        {
            float sz = ThemeManager.BodyFontSize + sizeDelta;
            if (sz < 8f) sz = 8f;
            return new Font(ThemeManager.BodyFontName, sz, style);
        }

        public static Font CreateHeadingFont(float sizeDelta = 0f, FontStyle style = FontStyle.Bold)
        {
            float sz = ThemeManager.BodyFontSize + sizeDelta;
            if (sz < 8f) sz = 8f;
            return new Font(ThemeManager.HeadingFontName, sz, style);
        }

        /// <summary>Tạo font theo cỡ chữ và kiểu đậm/nghiêng cho ô lưới đã cấu hình cột.</summary>
        public static Font CreateColumnFont(float sizePt, bool bold, bool italic)
        {
            float sz = sizePt < 5.5f ? 5.5f : (sizePt > 72f ? 72f : sizePt);
            FontStyle style = FontStyle.Regular;
            if (bold) style |= FontStyle.Bold;
            if (italic) style |= FontStyle.Italic;
            string family = bold ? ThemeManager.HeadingFontName : ThemeManager.BodyFontName;
            return new Font(family, sz, style);
        }

        private static int MathMax(int a, int b) { return a > b ? a : b; }
        private static int MathMin(int a, int b) { return a < b ? a : b; }
    }
}
