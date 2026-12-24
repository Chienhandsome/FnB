using System;
using System.Windows.Forms;

namespace Kazuko_FnB.UI
{
    /// <summary>Số phiếu trên màn chỉ là dự kiến: máy khác lấy mất thì phiếu được cấp số khác lúc lưu, phải báo cho người dùng.</summary>
    internal static class SavedNumberNotice
    {
        public static void Show(IWin32Window owner, Control numberBox, string savedNumber, bool suppressPopup)
        {
            if (string.IsNullOrEmpty(savedNumber)
                || string.Equals((numberBox.Text ?? "").Trim(), savedNumber, StringComparison.OrdinalIgnoreCase))
                return;
            numberBox.Text = savedNumber;
            if (!suppressPopup)
                Msg.Info(owner, "Phiếu đã lưu với số " + savedNumber + ".");
        }
    }
}
