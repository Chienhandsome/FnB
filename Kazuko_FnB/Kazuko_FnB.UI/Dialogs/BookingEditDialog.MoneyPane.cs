using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Controls;

namespace Kazuko_FnB.UI.Dialogs
{
    /// <summary>
    /// Pane "Tiền" của Đặt hàng (yeu-cau-14-12-toi.md, 14/12): thẻ <see cref="CardPanel"/> + <see cref="PaneHeaderStrip"/>
    /// đặt sát cột trường bên trái; nhãn đậm, ô số căn phải cùng cỡ, ô tính sẵn nền nhạt (không xám như bị khóa),
    /// Tổng cộng chữ lớn đậm màu chính. Chỉ đổi giao diện: ô, sự kiện và công thức tiền giữ nguyên.
    /// </summary>
    internal sealed partial class BookingEditDialog
    {
        // Tọa độ 96 DPI. Cột trái (kể cả số biên nhận đặt cọc ở hàng 2) kết thúc ở x = 730.
        private const int MoneyPaneLeft = 742;
        private const int MoneyLabelW = 112;
        private const int MoneyBoxX = 124;
        private const int MoneyBoxW = 200;
        private const int MoneyPctW = 58;
        private const int MoneyRowH = 34;

        private CardPanel _moneyCard;
        private PaneHeaderStrip _moneyHeader;
        private readonly Label[] _moneyPct = new Label[2];

        private void BuildMoneyPanel(Panel top)
        {
            float s = Dpi;
            int paneW = MoneyBoxX + MoneyBoxW + 14;
            int bodyTop = 30 + 8;
            int paneH = bodyTop + 5 * MoneyRowH + 6;
            _moneyCard = new CardPanel();
            _moneyCard.SetBounds((int)(MoneyPaneLeft * s), (int)(2 * s), (int)(paneW * s), (int)(paneH * s));
            _moneyHeader = new PaneHeaderStrip { Title = "Tiền" };
            _moneyCard.Controls.Add(_moneyHeader);
            top.Controls.Add(_moneyCard);

            var body = new Panel { Dock = DockStyle.Fill };
            _moneyCard.Controls.Add(body);
            body.BringToFront();

            int y = 6;
            MoneyRow(body, "Tiền hàng", y, _numTienHang, null, 0);
            SetupMoneyBox(_numTienHang, true);
            y += MoneyRowH;
            MoneyRow(body, "Giảm giá", y, _numTienGiamGia, _numTileGiamGia, 0);
            SetupPercentBox(_numTileGiamGia);
            SetupMoneyBox(_numTienGiamGia, false);
            y += MoneyRowH;
            MoneyRow(body, "Thuế", y, _numTienThue, _numTileThue, 1);
            SetupPercentBox(_numTileThue);
            SetupMoneyBox(_numTienThue, true);
            y += MoneyRowH;
            MoneyRow(body, "Phí vận chuyển", y, _numPhiVanChuyen, null, 0);
            SetupMoneyBox(_numPhiVanChuyen, false);
            y += MoneyRowH;
            MoneyRow(body, "Tổng cộng", y, _numTongCong, null, 0);
            SetupMoneyBox(_numTongCong, true);
            _numTongCong.Font = AppFonts.Bold(12f);

            _numTileGiamGia.ValueChanged += delegate { if (!_loading && !_recalc) { _discountByMoney = false; RecalcTotals(); OnDirtyChanged(); } };
            _numTienGiamGia.ValueChanged += delegate { if (!_loading && !_recalc) { _discountByMoney = true; RecalcTotals(); OnDirtyChanged(); } };
            _numTileThue.ValueChanged += delegate { if (!_loading && !_recalc) { RecalcTotals(); OnDirtyChanged(); } };
            _numPhiVanChuyen.ValueChanged += delegate { if (!_loading && !_recalc) { RecalcTotals(); OnDirtyChanged(); } };
        }

        private void MoneyRow(Panel body, string caption, int y, NumberBox money, NumberBox pct, int pctIndex)
        {
            var lbl = FieldLabel(caption);
            lbl.Font = AppFonts.Bold(10f);
            lbl.TextAlign = ContentAlignment.MiddleRight;
            Place(lbl, body, 4, y + 3, MoneyLabelW - 8, 22);
            if (pct == null)
            {
                Place(money, body, MoneyBoxX, y, MoneyBoxW, 26);
                return;
            }
            Place(pct, body, MoneyBoxX, y, MoneyPctW, 26);
            var sign = new Label { Text = "%", AutoSize = false, TextAlign = ContentAlignment.MiddleLeft, Font = AppFonts.Bold(10f) };
            Place(sign, body, MoneyBoxX + MoneyPctW + 2, y + 3, 18, 22);
            _moneyPct[pctIndex] = sign;
            int moneyX = MoneyBoxX + MoneyPctW + 22;
            Place(money, body, moneyX, y, MoneyBoxX + MoneyBoxW - moneyX, 26);
        }

        private static void SetupMoneyBox(NumericUpDown num, bool readOnly)
        {
            num.DecimalPlaces = 2;
            num.ThousandsSeparator = true;
            num.Minimum = 0m;
            num.Maximum = 999999999999m;
            num.TextAlign = HorizontalAlignment.Right;
            num.Font = AppFonts.Body(10f);
            num.ReadOnly = readOnly;
        }

        private static void SetupPercentBox(NumericUpDown num)
        {
            num.DecimalPlaces = 2;
            num.Minimum = 0m;
            num.Maximum = 100m;
            num.TextAlign = HorizontalAlignment.Right;
            num.Font = AppFonts.Body(10f);
        }

        /// <summary>Gọi sau ThemeApplier: thẻ theo token; ô tính sẵn (chỉ đọc, đang bật) nền nhạt thay vì xám khóa.</summary>
        private void ApplyMoneyPaneTheme(ThemeTokens t)
        {
            if (_moneyCard == null || t == null)
                return;
            _moneyCard.SurfaceColor = t.Surface;
            _moneyCard.CardColor = t.Surface;
            _moneyCard.BorderColor = t.Border;
            _moneyHeader.ApplyTheme(t);
            Color display = Draw.Mix(t.Surface, t.Primary, 0.05f);
            foreach (NumberBox n in new[] { _numTienHang, _numTienThue, _numTongCong })
            {
                if (n.Enabled)
                    n.BackColor = display;
            }
            _numTongCong.ForeColor = t.Primary;
            foreach (Label sign in _moneyPct)
                if (sign != null)
                    sign.ForeColor = t.TextMuted;
        }
    }
}
