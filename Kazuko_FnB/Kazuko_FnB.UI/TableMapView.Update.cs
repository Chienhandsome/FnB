using System;
using System.Collections.Generic;
using System.Drawing;
using System.Text;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Theme;

namespace Kazuko_FnB.UI
{
    // Làm tươi sơ đồ bàn mà không dựng lại ô khi khu vực và danh sách bàn không đổi
    // (docs/specs/giam-thoi-gian-nap-tab/su-dung-dich-vu.md).
    internal sealed partial class TableMapView
    {
        private string _renderedLayout;
        private ThemeTokens _renderedTheme;

        /// <summary>Đổ số liệu mới vào các ô đang có; false khi bố cục đã khác, nơi gọi phải dựng lại.</summary>
        private bool TryUpdateTiles(List<ServiceAreaInfo> topAreas, List<ServiceAreaInfo> bottomAreas)
        {
            string layout = DescribeLayout(topAreas, bottomAreas);
            bool same = string.Equals(layout, _renderedLayout, StringComparison.Ordinal)
                && ReferenceEquals(_theme, _renderedTheme);
            if (!same)
            {
                _renderedLayout = null; // chỉ nhớ lại khi dựng xong hẳn (RememberLayout)
                return false;
            }

            foreach (ServiceAreaInfo area in _areas)
                foreach (ServiceTableInfo table in TablesOf(area))
                {
                    TableTileButton tile = _tilesById[table.Id];
                    tile.Rebind(table, _icons.Get(area, table.Status == TableStatus.Empty));
                    tile.SetSelected(string.Equals(table.Id, _selectedTableId, StringComparison.Ordinal));
                }
            return true;
        }

        private void RememberLayout(List<ServiceAreaInfo> topAreas, List<ServiceAreaInfo> bottomAreas)
        {
            _renderedLayout = DescribeLayout(topAreas, bottomAreas);
            _renderedTheme = _theme;
        }

        private List<ServiceTableInfo> TablesOf(ServiceAreaInfo area)
        {
            List<ServiceTableInfo> tables = _tables.FindAll(tb => string.Equals(tb.AreaId, area.Id, StringComparison.Ordinal));
            tables.Sort((a, b) => string.Compare(a.Name, b.Name, StringComparison.CurrentCultureIgnoreCase));
            return tables;
        }

        // Mọi thứ quyết định số tab, số ô, thứ tự và cỡ ô.
        private string DescribeLayout(List<ServiceAreaInfo> topAreas, List<ServiceAreaInfo> bottomAreas)
        {
            var b = new StringBuilder();
            b.Append(_sizeMode).Append('|').Append(_showBillNote).Append('|').Append(DeviceDpi);
            foreach (List<ServiceAreaInfo> areas in new[] { topAreas, bottomAreas })
            {
                b.Append("\n#");
                foreach (ServiceAreaInfo area in areas)
                {
                    Image icon = _icons.Get(area, false);
                    b.Append("\n@").Append(area.Id).Append('\t').Append(area.Name).Append('\t').Append(icon != null);
                    foreach (ServiceTableInfo table in TablesOf(area))
                        b.Append('\n').Append(table.Id);
                }
            }
            return b.ToString();
        }
    }
}
