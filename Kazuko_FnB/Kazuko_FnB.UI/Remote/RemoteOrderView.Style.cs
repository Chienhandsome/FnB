using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Controls;

namespace Kazuko_FnB.UI
{
    /// <summary>
    /// Kiểu thẻ "Trạng thái &amp; cài đặt" theo mẫu Chiến duyệt 14/12 (yeu-cau-14-12-toi.md #9):
    /// "Lưu cổng" là nút cam đặc 3D; các nút còn lại cùng kiểu đặc 3D mỗi nút một màu theo vai trò;
    /// tiêu đề nhóm Kết nối / Quản lý có icon. Chỉ đổi giao diện, không đổi hành vi nút.
    /// </summary>
    internal sealed partial class RemoteOrderView
    {
        private bool _sectionIconsHooked;

        private void ApplyLeftPaneStyle(ThemeTokens t)
        {
            _chkEnabled.ApplyTheme(t);

            // Cùng kiểu nút đặc 3D như "Lưu cổng", mỗi nút một màu theo vai trò (lấy từ token theme).
            StyleSecondaryFilled(_btnNetSetup, t, t.RoleEdit);
            StyleSecondaryFilled(_btnPing, t, t.RoleAdd);
            StyleSecondaryFilled(_btnRotateKey, t, t.RolePrint);
            StyleSecondaryFilled(_btnGuide, t, t.Neutral);
            StyleSecondaryFilled(_btnVietQr, t, Draw.Mix(t.Info, t.Success, 0.5f));
            _btnNetSetup.Icon = IconCatalog.Named("globe");
            _btnPing.Icon = IconCatalog.Named("approve");
            _btnRotateKey.Icon = IconCatalog.Named("key");
            _btnGuide.Icon = IconCatalog.Named("faq");
            _btnVietQr.Icon = IconCatalog.Named("paid");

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

        private static void StyleSecondaryFilled(FlatButton b, ThemeTokens t, Color fill)
        {
            b.FillColor = fill;
            b.TextColor = t.OnPrimary;
            b.BorderColor = Color.Empty;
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
