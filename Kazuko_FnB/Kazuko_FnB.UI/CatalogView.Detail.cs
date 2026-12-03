using System.Collections.Generic;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Controls;

namespace Kazuko_FnB.UI
{
    /// <summary>Các tab liên quan sau tab "Thông tin" ở pane dưới của màn danh mục (xem DetailTabsHost).</summary>
    internal sealed partial class CatalogView
    {
        private readonly Dictionary<string, DetailTabsHost> _detailHosts = new Dictionary<string, DetailTabsHost>();
        private DetailTabsHost _detail;

        /// <summary>Gắn các tab của bảng đang xem, gỡ tab của chế độ trước.</summary>
        private void ShowDetailTabs(string tableName)
        {
            HideDetailTabs();
            DetailTabsHost host;
            if (!_detailHosts.TryGetValue(tableName, out host))
            {
                host = new DetailTabsHost(_infoTabs, _databasePath, tableName, this);
                _detailHosts[tableName] = host;
            }
            _detail = host;
            host.Attach();
            host.ApplyTheme(ThemeManager.Current);
            host.Refresh();
        }

        /// <summary>Chế độ không có tab liên quan: chỉ còn tab "Thông tin".</summary>
        private void HideDetailTabs()
        {
            if (_detail != null)
                _detail.Detach();
            _detail = null;
        }

        /// <summary>Báo dòng chủ đang chọn; tab đang mở nạp lại ngay, tab khác nạp khi bấm tới.</summary>
        private void SyncDetailTabs(string masterId)
        {
            if (_detail != null)
                _detail.SetMaster(masterId);
        }

        private void ApplyDetailTheme(ThemeTokens t)
        {
            if (_detail != null)
                _detail.ApplyTheme(t);
        }
    }
}
