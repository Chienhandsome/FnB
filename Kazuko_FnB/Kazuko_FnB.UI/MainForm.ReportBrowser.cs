using System;
using System.Windows.Forms;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.UI
{
    // Tab "Báo cáo" (nút Báo cáo trên thanh nút) và mở tab kết quả kèm tham số (docs/specs/tab-bao-cao).
    internal sealed partial class MainForm
    {
        private const string ReportMenuRootId = "rpt";

        /// <summary>Màn cho một tab mới: tab Báo cáo dựng ở đây (cần MainForm để mở báo cáo), còn lại qua ScreenFactory.</summary>
        private Control CreateTabView(MenuNode node)
        {
            if (string.Equals(node.Id, ReportBrowserView.MenuId, StringComparison.Ordinal))
                return new ReportBrowserView(_session, FindReportMenuRoot(), OpenReportFromBrowser);
            return Dialogs.ScreenFactory.CreateView(node, _session);
        }

        private MenuNode FindReportMenuRoot()
        {
            foreach (MenuNode root in _model.Roots)
                if (string.Equals(root.Id, ReportMenuRootId, StringComparison.Ordinal))
                    return root;
            return null;
        }

        /// <summary>
        /// Mở báo cáo từ tab Báo cáo. parameters = null (nháy đúp): như mở từ menu, tham số mặc định.
        /// Có tham số (Hiển thị): tab mới thì gán rồi tải một lần; tab đã có thì gán tham số mới và tải lại trong tab đó.
        /// Khóa tab = ID báo cáo, trùng khóa khi mở từ menu Báo cáo nên không sinh tab thứ hai.
        /// </summary>
        internal void OpenReportFromBrowser(MenuNode report, ReportParameterSnapshot parameters)
        {
            if (report == null)
                return;
            string key = report.Id;
            if (parameters == null || parameters.Count == 0)
            {
                OpenTab(report);
                return;
            }

            Control existing;
            if (_views.TryGetValue(key, out existing) && _tabs.Find(key) != null)
            {
                var target = existing as IReportParameterView;
                // Đánh dấu là màn đang hiện để lần chuyển tab này không tự nạp lại với tham số cũ.
                _activeView = existing;
                SwitchUnderCover(delegate
                {
                    _tabs.Select(key);
                    if (target != null)
                        target.ApplyParametersAndLoad(parameters);
                });
                return;
            }

            Control view = Dialogs.ScreenFactory.CreateReportView(report, _session, false);
            var paramView = view as IReportParameterView;
            if (paramView != null)
                paramView.ApplyParametersAndLoad(parameters);
            view.Dock = DockStyle.Fill;
            view.Visible = false;
            _views[key] = view;
            _boldPending.Add(view); // #7 nhãn đậm, tô ở lần hiện đầu
            _content.Controls.Add(view);
            _tabs.Add(key, report.Title, false);
            _tabs.Select(key);
        }
    }
}
