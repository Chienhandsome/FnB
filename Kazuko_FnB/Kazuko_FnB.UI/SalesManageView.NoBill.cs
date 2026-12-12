using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Theme;

namespace Kazuko_FnB.UI
{
    /// <summary>
    /// Chưa chọn hóa đơn: phủ khung phải bằng một dòng hướng dẫn. Trước đây cả khung (ô, nút, nhãn) hiện ở trạng thái tắt,
    /// nền nhạt chữ xám, trông như màn bị hỏng. Chỉ phủ lên trên, không đổi Enabled/Visible của các control bên dưới.
    /// </summary>
    internal sealed partial class SalesManageView
    {
        private Label _noBillHint;

        private void UpdateNoBillHint(bool hasBill)
        {
            if (_noBillHint == null)
            {
                _noBillHint = new Label
                {
                    // Không Dock: Fill chỉ lấy phần còn lại giữa đầu phiếu và chân phiếu; phủ cả khung bằng Bounds + Anchor.
                    Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right,
                    Text = "Chọn một hóa đơn trong danh sách bên trái để xem hoặc điều chỉnh",
                    TextAlign = ContentAlignment.MiddleCenter,
                    Font = _bodyFont
                };
                _noBillHint.Bounds = _rightPane.ClientRectangle;
                _rightPane.Controls.Add(_noBillHint);
                _rightPane.Resize += delegate { _noBillHint.Bounds = _rightPane.ClientRectangle; };
            }
            ThemeTokens t = ThemeManager.Current;
            _noBillHint.BackColor = t.Background;
            _noBillHint.ForeColor = t.TextMuted;
            _noBillHint.Visible = !hasBill;
            if (!hasBill)
                _noBillHint.BringToFront();
        }
    }
}
