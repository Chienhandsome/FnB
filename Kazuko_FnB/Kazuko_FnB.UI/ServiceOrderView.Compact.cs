using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.UI.Controls;

namespace Kazuko_FnB.UI
{
    /// <summary>Bố cục gọn khi màn hẹp: sơ đồ bàn, cột chọn món, cột nút và cột lưới thu lại.</summary>
    internal sealed partial class ServiceOrderView
    {
        private static readonly int[] WideColumns96 = { 62, 56, 86, 54, 96, 100 };
        private bool _compact;
        // Phông nút theo (cỡ, kiểu): nút Xóa, Hủy bỏ bill in đậm do theme đặt, đổi cỡ phải giữ kiểu.
        private readonly Dictionary<string, Font> _actionFonts = new Dictionary<string, Font>();

        private void ApplyWidthMode()
        {
            float s = DeviceDpi / 96f;
            bool compact = CompactSalesColumns.IsCompact(_mainSplit.Width, s);
            if (compact == _compact)
                return;
            _compact = compact;
            _menuPicker.SetCompact(compact);
            UpdatePickerWidth();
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
