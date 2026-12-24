using System.Drawing;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Theme
{
    /// <summary>
    /// Màu và kiểu chữ cho chế độ POS cảm ứng, theo bảng màu đang chọn (theo-kivaro/giao-dien.md §6).
    /// Mọi màn hình trong Touch/ lấy màu và cỡ chữ từ đây và ThemeManager, không ghi màu cứng trong View.
    /// </summary>
    public static class TouchPalette
    {
        // Mọi màu suy ra từ bảng màu đang chọn (mặc định Kivaro). Nền có chữ trắng dùng Main/Strong/Dark:
        // màu chính pha dần về màu chữ của bảng màu để chữ nhỏ vẫn đủ tương phản.
        private static ThemeTokens T { get { return ThemeManager.Current; } }
        private static Color Deep(float amount) { return BlendColor(T.Primary, T.Text, amount); }
        private static Color Main { get { return Deep(0.28f); } }
        private static Color Strong { get { return Deep(0.52f); } }
        private static Color Dark { get { return Deep(0.82f); } }

        // Nền các màn hình cảm ứng
        public static Color LoginBackground { get { return Dark; } }
        public static Color LoginBannerBack { get { return Main; } }
        public static Color LoginFooterPillBack { get { return Deep(0.68f); } } // dải thông tin phiên bản/CSDL
        public static Color LoginKbButtonBack { get { return Main; } } // nút bàn phím ảo cạnh ô nhập
        public static Color LoginPowerBack { get { return T.Neutral; } } // nút tắt nguồn góc dưới phải
        public static Color LoginSubmitBack { get { return Main; } } // nút Đăng nhập
        public static Color LoginResetBack { get { return T.Neutral; } } // nút Nhập lại
        public static readonly Color LoginErrorFore = Color.FromArgb(255, 208, 96);      // chữ lỗi dễ đọc trên nền tối

        public static Color MapBackground { get { return T.Background; } }
        public static Color OrderBackground { get { return Dark; } }
        public static Color PanelSurface { get { return T.Background; } }
        public static Color BillSurface { get { return T.Surface; } }
        public static Color BillHeaderSurface { get { return T.Surface; } }
        public static Color BillTotalSurface { get { return T.Surface; } }
        public static Color BillPillMain { get { return Main; } } // ô Số khách, Khách hàng, Giảm giá
        public static Color BillPillPlain { get { return T.Neutral; } } // ô Tiền hàng
        public static Color BillPillTotal { get { return T.Text; } } // ô Tổng cộng
        public static Color DialogBackground { get { return T.Background; } }
        public static Color DialogHeaderBackground { get { return Main; } }

        /// <summary>Màu "in tạm tính": tím; bảng màu có màu chính cũng tím thì dùng cam để không lẫn với bàn có khách.</summary>
        private static Color TempPrint
        {
            get
            {
                Color a = T.Primary, b = T.RolePrint;
                int distance = System.Math.Abs(a.R - b.R) + System.Math.Abs(a.G - b.G) + System.Math.Abs(a.B - b.B);
                return distance < 100 ? T.Warning : b;
            }
        }

        // Trạng thái bàn trên sơ đồ G2: màu chính = có khách, tím (hoặc cam) = đã in tạm tính, trắng = trống
        public static Color TableOccupiedBack { get { return T.Primary; } }
        public static Color TableTempPrintedBack { get { return TempPrint; } }
        public static Color TableEmptyBack { get { return T.Surface; } }
        public static Color TableTileBorder { get { return T.Border; } }

        // Màu mặc định khi MAUSAC trên dữ liệu (DKHUVUC, DNHOMMATHANG, DMATHANG) chưa đặt
        public static Color UserHeaderBack { get { return Main; } }
        public static Color DefaultAreaBack { get { return Main; } }
        public static readonly Color SelectedAreaBorder = Color.FromArgb(255, 224, 72);
        /// <summary>Viền ô đang chọn khi lưới nằm trên nền sáng (viền vàng khó thấy trên nền sáng).</summary>
        public static Color SelectedOnLightBorder { get { return T.Text; } }
        public static Color DefaultGroupBack { get { return Strong; } }
        public static Color DefaultItemBack { get { return Strong; } }
        public static Color TempLockedItemBack { get { return T.Neutral; } }

        // Dòng hóa đơn G3: chạm tô vàng và dải 4 nút đè lên đầu hóa đơn
        public static readonly Color SelectedLineBack = Color.FromArgb(255, 234, 120);
        public static Color AlternateLineBack { get { return T.Background; } }
        public static Color LineSeparator { get { return T.Border; } }
        public static Color LineActionOverlayBack { get { return Strong; } }

        // Các hộp thoại sửa dòng / ghi chú / giảm giá / chế biến
        public static Color ActiveInputBack { get { return T.RequiredFill; } }
        public static Color ReadOnlySurface { get { return T.GridInputFill; } }
        public static Color NotePresetBack { get { return Main; } }
        public static Color PriceChoiceBack { get { return Main; } }
        public static Color StationReadyBack { get { return BlendColor(T.Surface, T.Success, 0.12f); } }
        public static Color StationWarnBack { get { return BlendColor(T.Surface, T.Danger, 0.12f); } }
        public static Color StationWarnFore { get { return T.Danger; } }

        // Màu từng nút chức năng đúng theo ảnh gốc
        // G2 Sơ đồ bàn (cột phải 1 cột dọc):
        public static Color MapOpenBillsBack { get { return Main; } }
        public static Color MapStatsBack { get { return Main; } }
        public static Color MapCloseBack { get { return T.Neutral; } }
        public static Color MapLogoutBack { get { return T.Neutral; } }

        // G3 Gọi món (cột trái + Tìm kiếm):
        public static Color OrderCancelBack { get { return T.Danger; } }
        public static Color OrderDiscountBack { get { return Main; } }
        public static Color OrderMoveBack { get { return Main; } }
        public static Color OrderMergeBack { get { return Main; } }
        public static Color OrderKitchenBack { get { return Main; } }
        public static Color OrderPayBack { get { return T.Success; } }
        public static Color OrderCloseBack { get { return T.Neutral; } }
        public static Color OrderSearchBack { get { return Main; } }
        public static Color OrderCheckItemsBack { get { return Main; } }

        // G9 Chọn bàn (chuyển/gộp — goc-chon-ban.jpg)
        public static Color PickTableBackground { get { return Strong; } }
        public static Color PickRefreshBack { get { return Main; } }
        public static Color PickCancelBack { get { return T.Neutral; } }

        // G8 Xác nhận thanh toán (goc-thanh-toan.jpg)
        public static Color PayBackground { get { return Dark; } }
        public static Color PayHeaderBack { get { return Main; } } // dải tiêu đề XÁC NHẬN THANH TOÁN
        public static Color PayPanelBack { get { return Strong; } } // khung giữa
        public static Color PayDenomBack { get { return Main; } }
        public static Color PayReadOnlyBoxBack { get { return T.GridInputFill; } }
        public static Color PayTotalBoxBack { get { return T.Text; } }
        public static Color PayBackspaceBack { get { return T.Neutral; } }
        public static Color PayPrepaidBoxBack { get { return Main; } }
        public static Color PayPrepaidCaptionBack { get { return Strong; } } // nhãn nút Thẻ trả trước
        public static Color PayPrepaidClearBack { get { return T.Danger; } } // nút bỏ thẻ trả trước
        public static Color PayChangeBoxBack { get { return BlendColor(T.Surface, T.Primary, 0.35f); } }
        public static Color PayTempPrintBack { get { return TempPrint; } }
        public static Color PayClosePrintBack { get { return T.Success; } }
        public static Color PayCloseNoPrintBack { get { return Main; } }
        public static Color PayCancelBack { get { return T.Neutral; } }

        // G10 Đang mở (goc-dang-mo.jpg) và hộp chọn số lượng Chuyển hóa đơn
        public static Color OpenBillTileBack { get { return Main; } }
        public static Color OpenBillCloseBack { get { return T.Neutral; } }
        public static Color TransferAllBack { get { return Main; } }
        public static Color TransferOtherBack { get { return Strong; } }

        // G10 Thống kê cảm ứng (goc-thong-ke.jpg)
        public static Color StatsBackground { get { return Dark; } }
        public static Color StatsHeaderBack { get { return Main; } } // thanh tiêu đề THỐNG KÊ - TÀI KHOẢN
        public static Color StatsPillBack { get { return T.GridInputFill; } }
        public static Color StatsPillFore { get { return Main; } }
        public static Color StatsTabActiveBack { get { return Main; } } // tab đang chọn
        public static Color StatsTabInactiveBack { get { return T.Neutral; } } // tab không chọn
        public static Color StatsListSurface { get { return T.Background; } } // nền khung danh sách bên trái
        public static Color StatsBillTileBack { get { return Main; } } // ô hóa đơn trong danh sách 2x8
        public static Color StatsBillSelectedBack { get { return T.Primary; } } // ô hóa đơn đang chọn
        public static Color StatsTableHeaderBack { get { return Strong; } } // thanh tiêu đề cột tab Thu chi / Mặt hàng
        public static Color StatsPrintReportBack { get { return Main; } }
        public static Color StatsReprintBack { get { return Main; } }
        public static Color StatsExitBack { get { return T.Neutral; } }
        public static Color StatsDateTodayBack { get { return Strong; } } // nút Hôm nay trong hộp chọn ngày
        public static Color StatsDateSelectedBack { get { return Main; } } // ngày đang chọn trong lịch cảm ứng

        // Menu chính cảm ứng (docs/specs/pos-cam-ung/menu-chinh.md)
        public static Color MenuBackground { get { return Dark; } }
        public static Color MenuHeaderBack { get { return Main; } } // thanh tiêu đề trên
        public static Color MenuFooterBack { get { return Deep(0.68f); } } // thanh trạng thái dưới
        public static Color MenuFooterDivider { get { return T.Border; } } // đường ngăn thanh trạng thái
        public static Color MenuGroupBack { get { return Strong; } } // nút nhóm cột trái (chưa chọn)
        public static Color MenuGroupSelectedBack { get { return T.Primary; } } // nút nhóm cột trái đang chọn
        public static Color MenuSubPanelBack { get { return Deep(0.68f); } } // nền cột giữa chứa mục con
        public static Color MenuSubItemBack { get { return Main; } } // ô mục con lá
        public static Color MenuSubFolderBack { get { return Strong; } } // ô thư mục con (Cơ sở dữ liệu..., nhóm báo cáo)
        public static Color MenuSubBackButtonBack { get { return T.Neutral; } } // ô "..." quay lại cấp trên
        public static Color MenuActionServiceBack { get { return T.Success; } } // nút Sử dụng dịch vụ
        public static Color MenuActionInventoryBack { get { return Main; } } // nút Tồn kho
        public static Color MenuActionNoteBack { get { return Main; } } // nút Ghi chú
        public static Color MenuActionLogoutBack { get { return T.Neutral; } } // nút Đăng xuất
        public static Color MenuHostHeaderBack { get { return Main; } } // thanh tiêu đề cửa sổ bọc màn desktop
        public static Color MenuHostExitBack { get { return T.Neutral; } } // nút Thoát của cửa sổ bọc màn desktop

        // Cảnh báo hóa đơn mở từ ngày cũ (goc-canh-bao-ngay-cu.jpg)
        public static Color WarningDialogHeaderBack { get { return Main; } }
        public static readonly Color WarningDialogTitleFore = Color.FromArgb(248, 212, 32);
        public static Color WarningDialogBodyBack { get { return Strong; } }

        // G4 Sửa dòng (goc-sua-dong.jpg), G5 Bàn phím số (goc-ban-phim-so.jpg), G7 Giảm giá nhóm (goc-giam-gia-nhom.jpg)
        public static Color DialogBannerBack { get { return Main; } }
        public static Color GroupFrameBorder { get { return T.Border; } } // viền khung THAY ĐỔI SỐ LƯỢNG
        public static Color LineEditPlusBack { get { return T.Success; } }
        public static Color LineEditMinusBack { get { return T.Neutral; } }
        public static Color LineEditPriceBack { get { return Main; } }
        public static Color LineEditTransferBack { get { return Main; } }
        public static Color LineEditNoteBack { get { return Main; } }
        public static Color LineEditDiscountBack { get { return Main; } }
        public static Color LineEditCancelBack { get { return T.Neutral; } }
        public static Color NumpadHeaderBack { get { return Main; } }
        public static Color NumpadKeyBack { get { return Strong; } }
        public static Color NumpadBackspaceBack { get { return T.Neutral; } }
        public static Color NumpadOkBack { get { return T.Success; } }
        public static Color NumpadCancelBack { get { return T.Neutral; } }

        // Nút chung và bàn phím cảm ứng
        public static Color PrimaryButtonBack { get { return Main; } }
        public static Color SuccessButtonBack { get { return T.Success; } }
        public static Color DangerButtonBack { get { return T.Danger; } }
        public static Color WarningButtonBack { get { return T.Neutral; } }
        public static Color NeutralButtonBack { get { return T.Neutral; } }
        public static Color PagerButtonBack { get { return Strong; } }
        public static Color PagerButtonDisabledBack { get { return BlendColor(T.Neutral, T.Surface, 0.35f); } }
        public static Color GearButtonBack { get { return Strong; } }

        // Hộp "Thiết lập cột hiển thị" (banh-rang.md) và hộp chọn 48 màu
        public static Color ChooserBackground { get { return Dark; } }
        public static Color ChooserHeaderBack { get { return Main; } }
        public static Color ChooserListSurface { get { return Deep(0.68f); } }
        public static Color ChooserListHeaderBack { get { return Strong; } }
        public static Color ChooserColTileBack { get { return Main; } }
        public static Color ChooserColSelectedBack { get { return T.Primary; } }
        public static Color ChooserFormatPanelBack { get { return Deep(0.68f); } }
        public static Color ChooserPreviewSurface { get { return Strong; } }
        public static Color ChooserActionBack { get { return Main; } }
        public static Color ChooserActiveToggleBack { get { return T.Success; } }
        public static Color ChooserRemoveBack { get { return T.Neutral; } }
        public static Color ChooserRemoveAllBack { get { return T.Danger; } }
        public static Color ChooserFormatBtnBack { get { return Main; } }
        public static Color ChooserUpdateBack { get { return T.Success; } }
        public static Color ChooserExitBack { get { return T.Neutral; } }
        public static Color ColorDialogBack { get { return Dark; } }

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
        public static Color KeyButtonBack { get { return T.Background; } }
        public static Color KeyButtonPressedBack { get { return BlendColor(T.Surface, T.Primary, 0.35f); } }
        public static Color KeyAccentBack { get { return T.GridInputFill; } }
        public static Color InputSurface { get { return T.GridEditingFill; } }
        public static Color BorderColor { get { return T.Border; } }
        public static Color ButtonLightBorder { get { return T.Border; } }

        // Bo góc và viền nút phẳng dùng chung cho POS cảm ứng
        public const int ButtonCornerRadius = 10;
        public const float ButtonBorderWidthPx = 2f;
        public const float SelectedBorderWidthPx = 3f;
        public const float LowButtonHeightThresholdPx = 34f;

        public const int TileCornerRadius = 8;
        public const float TileBorderWidthPx = 2f;

        public static Color BillFrameBorderColor { get { return T.Border; } }

        // Chữ
        public static Color TextDark { get { return T.Text; } }
        public static Color TextMuted { get { return T.TextMuted; } }
        public static Color TextLight { get { return T.OnPrimary; } }
        public static Color TotalHighlightFore { get { return T.Danger; } }
        public static Color PromoFore { get { return T.Success; } }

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
