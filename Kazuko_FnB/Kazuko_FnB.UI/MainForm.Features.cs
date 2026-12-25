using System;
using System.Collections.Generic;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.UI.Controls;

namespace Kazuko_FnB.UI
{
    /// <summary>
    /// Nhận gói mới khi app đang mở (docs/specs/ban-theo-goi/phan-a-cach-lam.md §3): dựng lại menu, thanh mở nhanh,
    /// trang chủ; đóng tab của phần bị mất. Hóa đơn và hộp thoại đang mở không bị đụng tới.
    /// </summary>
    internal sealed partial class MainForm
    {
        private ToolbarLayout _toolbarLayout;
        private volatile bool _featuresChanged;
        private bool _hadStock = FeatureGate.Has(FeaturePart.Kho);

        /// <summary>Đến từ luồng nền: chỉ đánh dấu, đồng hồ 1 giây của khung chính làm phần còn lại.</summary>
        private void OnFeaturesChanged(object sender, EventArgs e)
        {
            _featuresChanged = true;
        }

        private void ApplyFeatureChangeIfIdle()
        {
            // Đang có hộp thoại (thanh toán, chọn món...) thì khung chính bị khóa: đợi đóng hộp rồi mới dựng lại.
            if (!_featuresChanged || !CanFocus)
                return;
            _featuresChanged = false;
            SwitchUnderCover(delegate
            {
                RebuildShell();
                ReopenReportBrowser();
            });
            CloseTabsOutOfPlan();

            bool hasStock = FeatureGate.Has(FeaturePart.Kho);
            bool gainedStock = hasStock && !_hadStock;
            _hadStock = hasStock;
            if (gainedStock)
                Msg.Info(this, "Gói mới đã có phần Kho. Nên kiểm kê trước khi dùng số tồn.");
        }

        private void AttachToolbar()
        {
            if (_toolbarLayout != null)
                _toolbarLayout.Detach();
            _toolbarLayout = new ToolbarLayout(_model, _session);
            _toolbarLayout.Attach(_toolbar, this, HandleNode);
        }

        private void CreateHome()
        {
            _home = new QuickAccessView(_model.QuickGroups, _model.Roots); // Roots: các ô số liệu mở chức năng tương ứng
            _home.ItemClicked += delegate (object s, MenuNode n) { HandleNode(n); };
            _home.Dock = DockStyle.Fill;
            _views[HomeKey] = _home;
            _content.Controls.Add(_home);
        }

        private void RebuildShell()
        {
            _model = MainMenuBuilder.Build(_session);

            _menu.SuspendLayout();
            var old = new List<ToolStripItem>();
            foreach (ToolStripItem it in _menu.Items)
                old.Add(it);
            _menu.Items.Clear();
            foreach (ToolStripItem it in old)
                it.Dispose(); // nhả cả phím tắt của mục con
            BuildMenu();
            _menu.ResumeLayout(true);
            AttachToolbar();

            QuickAccessView oldHome = _home;
            CreateHome();
            _home.Visible = _tabs.SelectedKey == HomeKey;
            if (_home.Visible)
                _home.BringToFront();
            if (_activeView == oldHome)
                _activeView = _home;
            _shownViews.Remove(oldHome);
            _content.Controls.Remove(oldHome);
            oldHome.Dispose();
            ApplyFormTheme();
            PerformLayout(); // thanh mở nhanh có thể đổi số hàng

            if (_licenseWired)
                ShowLicenseNotice();
            if (_einvoiceAutoWired)
            {
                WireEInvoiceBadgeClicks();
                ApplyEInvoiceNeedsManualBadge(_einvoiceNeedsManual);
            }
        }

        /// <summary>Tab Báo cáo giữ cây báo cáo của gói cũ nên mở lại từ cây mới.</summary>
        private void ReopenReportBrowser()
        {
            Control view;
            if (!_views.TryGetValue(ReportBrowserView.MenuId, out view))
                return;
            string selected = _tabs.SelectedKey;
            bool pinned = _tabs.Find(ReportBrowserView.MenuId).Pinned;
            RemoveTab(ReportBrowserView.MenuId, view);
            foreach (MenuNode n in _model.Toolbar)
                if (n.Id == ReportBrowserView.MenuId)
                {
                    OpenTab(n);
                    _tabs.SetPinned(n.Id, pinned);
                    break;
                }
            if (selected != null && _tabs.Find(selected) != null)
                _tabs.Select(selected);
        }

        /// <summary>Màn đang sửa dở tự hỏi lưu hoặc bỏ; người dùng giữ lại thì tab còn đó đến khi họ đóng.</summary>
        private void CloseTabsOutOfPlan()
        {
            var lost = new List<string>();
            foreach (DocTab t in _tabs.Tabs)
                if (!t.Fixed && !(FeatureMap.AllowsMenu(t.Key) && FeatureMap.AllowsReport(t.Key)))
                    lost.Add(t.Key);
            foreach (string key in lost)
                CloseTab(key);
        }
    }
}
