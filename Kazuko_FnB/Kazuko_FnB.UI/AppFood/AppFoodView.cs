using System;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Controls;

namespace Kazuko_FnB.UI
{
    /// <summary>
    /// Màn AppFood (docs/specs/appfood/giao-dien.md §2, hddt-appfood-kzpos §3.4):
    /// các tab trong màn: Đơn hàng, Ánh xạ món, Báo cáo (ai xem được Đơn hàng thì xem được), Cấu hình (chỉ quản trị viên).
    /// File dữ liệu AppFood được tạo lúc mở màn lần đầu, không tạo lúc đăng nhập.
    /// </summary>
    internal sealed class AppFoodView : Panel
    {
        private readonly TabControl _tabs = new ThemedTabControl { Dock = DockStyle.Fill };
        private readonly AppFoodOrdersPanel _orders;
        private readonly AppFoodMappingPanel _mapping;
        private readonly AppFoodReportPanel _report;
        private readonly AppFoodConfigPanel _config;

        public AppFoodView(UserSession session)
        {
            DoubleBuffered = true;
            Dock = DockStyle.Fill;
            AppFoodService service = new AppFoodService(session);
            _orders = new AppFoodOrdersPanel(session, service) { Dock = DockStyle.Fill };
            _mapping = new AppFoodMappingPanel(session, service) { Dock = DockStyle.Fill };
            _report = new AppFoodReportPanel(session, service) { Dock = DockStyle.Fill };
            AddPage("Đơn hàng", _orders);
            AddPage("Ánh xạ món", _mapping);
            AddPage("Báo cáo", _report);
            if (session.IsAdmin)
            {
                _config = new AppFoodConfigPanel(session, service) { Dock = DockStyle.Fill };
                AddPage("Cấu hình", _config);
            }
            _tabs.SelectedIndexChanged += delegate
            {
                if (_tabs.SelectedTab != null && _tabs.SelectedTab.Controls.Contains(_mapping))
                    _mapping.Reload();
                else if (_tabs.SelectedTab != null && _tabs.SelectedTab.Controls.Contains(_orders))
                    _orders.Reload();
                else if (_tabs.SelectedTab != null && _tabs.SelectedTab.Controls.Contains(_report))
                    _report.Reload();
            };
            Controls.Add(_tabs);
            ThemeManager.ThemeChanged += OnThemeChanged;
            BackColor = ThemeManager.Current.Background;
        }

        internal TabControl TabsForTest { get { return _tabs; } }
        internal AppFoodOrdersPanel OrdersPanelForTest { get { return _orders; } }
        internal AppFoodMappingPanel MappingPanelForTest { get { return _mapping; } }
        internal AppFoodReportPanel ReportPanelForTest { get { return _report; } }
        internal AppFoodConfigPanel ConfigPanelForTest { get { return _config; } }

        /// <summary>Cập nhật lưới đơn và trạng thái kết nối khi luồng polling báo có thay đổi.</summary>
        internal void RefreshFromPoller()
        {
            if (IsDisposed)
                return;
            _orders.RefreshFromPoller();
            if (_config != null && !_config.IsDisposed)
                _config.RefreshConnectionStates();
        }

        /// <summary>Chỉ cho --render-screen (tab=N).</summary>
        internal void SelectTab(int index)
        {
            if (index >= 0 && index < _tabs.TabPages.Count)
                _tabs.SelectedIndex = index;
        }

        private void AddPage(string title, Control content)
        {
            var page = new TabPage(title) { Padding = new Padding(0) };
            page.Controls.Add(content);
            _tabs.TabPages.Add(page);
        }

        private void OnThemeChanged(object sender, EventArgs e)
        {
            BackColor = ThemeManager.Current.Background;
            Invalidate(true);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
                ThemeManager.ThemeChanged -= OnThemeChanged;
            base.Dispose(disposing);
        }
    }
}
