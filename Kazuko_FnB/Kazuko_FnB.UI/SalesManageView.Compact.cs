using System.Collections.Generic;
using System.Drawing;
using Kazuko_FnB.UI.Controls;

namespace Kazuko_FnB.UI
{
    /// <summary>Bố cục gọn khi màn hẹp: danh sách bill, cột chọn món, cột nút và cột lưới thu lại.</summary>
    internal sealed partial class SalesManageView
    {
        private static readonly int[] WideColumns96 = { 58, 54, 82, 52, 92, 96 };
        private bool _compact;
        private readonly Dictionary<string, Font> _actionFonts = new Dictionary<string, Font>();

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
            SalesActionColumnStyle.ApplyFlowButtonFonts(_actionFlow, _bodyFont, compact, _actionFonts);
            ArrangeActions();
            _splitPlaced = false;
        }

        private void DisposeCompactFonts()
        {
            SalesActionColumnStyle.DisposeFonts(_actionFonts);
        }
    }
}
