using System.Windows.Forms;

namespace Kazuko_FnB.UI
{
    /// <summary>Vùng nội dung dưới dải tab (style-v8 V5, Chiến duyệt mục 5 ngày 13/12): chừa lề 8px × DPI quanh màn đang mở như ảnh mẫu.</summary>
    internal sealed partial class MainForm
    {
        private void LayoutContent(int y, int w, int h)
        {
            int g = (int)System.Math.Round(8 * DeviceDpi / 96f);
            var pad = new Padding(g, g, g, g);
            if (_content.Padding != pad)
                _content.Padding = pad;
            _content.SetBounds(0, y, w, h);
        }
    }
}
