using Kazuko_FnB.UI.Controls;

namespace Kazuko_FnB.UI
{
    /// <summary>Bố cục gọn khi màn hẹp: danh sách bill, cột chọn món và cột lưới thu lại.</summary>
    internal sealed partial class SalesManageView
    {
        private static readonly int[] WideColumns96 = { 58, 54, 82, 52, 92, 96 };
        private bool _compact;

        private void ApplyWidthMode()
        {
            float s = DeviceDpi / 96f;
            bool compact = CompactSalesColumns.IsCompact(_mainSplit.Width, s);
            if (compact == _compact)
                return;
            _compact = compact;
            _menuPicker.SetCompact(compact);
            _menuPicker.Width = (int)((compact ? 200 : 250) * s);
            CompactSalesColumns.Apply(_detailGrid, compact, s, WideColumns96);
            _splitPlaced = false;
        }
    }
}
