using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Controls;

namespace Kazuko_FnB.UI
{
    /// <summary>
    /// Kiểu thẻ "Trạng thái &amp; cài đặt" theo mẫu Chiến duyệt 14/12 (yeu-cau-14-12-toi.md #9):
    /// chỉ "Lưu cổng" là nút cam đặc; các nút khác viền cam; "Hướng dẫn" nền nhạt; "Đổi mã kết nối" chữ đậm màu hơn;
    /// tiêu đề nhóm Kết nối / Quản lý có icon. Chỉ đổi giao diện, không đổi hành vi nút.
    /// </summary>
    internal sealed partial class RemoteOrderView
    {
        private bool _sectionIconsHooked;

        private void ApplyLeftPaneStyle(ThemeTokens t)
        {
            _chkEnabled.ApplyTheme(t);

            foreach (FlatButton b in new[] { _btnNetSetup, _btnPing, _btnRotateKey, _btnVietQr })
                StyleOutline(b, t);
            StyleOutline(_btnGuide, t);
            _btnGuide.FillColor = Draw.Mix(t.Surface, t.Primary, 0.12f);
            _btnGuide.BorderColor = Draw.Mix(t.Surface, t.Primary, 0.45f);
            _btnRotateKey.TextColor = Draw.Darken(t.Primary, 0.25f);
            if (!_btnRotateKey.Font.Bold)
                _btnRotateKey.Font = _boldFont;

            foreach (Label l in new[] { _lblSectionConnect, _lblSectionManage })
            {
                l.ForeColor = t.Text;
                l.Invalidate();
            }
            if (!_sectionIconsHooked)
            {
                _sectionIconsHooked = true;
                HookSectionIcon(_lblSectionConnect, "link");
                HookSectionIcon(_lblSectionManage, "settings");
            }
        }

        private static void StyleOutline(FlatButton b, ThemeTokens t)
        {
            b.FillColor = t.Surface;
            b.TextColor = t.Primary;
            b.BorderColor = t.Primary;
            b.Invalidate();
        }

        private void HookSectionIcon(Label l, string iconName)
        {
            int px = (int)(18 * _scale);
            l.Padding = new Padding(px + (int)(6 * _scale), 0, 0, (int)(2 * _scale));
            l.Paint += delegate (object sender, PaintEventArgs e)
            {
                Image img = IconCatalog.Named(iconName);
                if (img == null)
                    return;
                int y = l.Height - l.Padding.Bottom - px - (int)(1 * _scale);
                e.Graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
                e.Graphics.DrawImage(img, new Rectangle(0, y, px, px));
            };
        }
    }
}
