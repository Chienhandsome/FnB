using System;
using System.Collections.Generic;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.UI.Controls;

namespace Kazuko_FnB.UI
{
    internal sealed partial class MainForm
    {
        // Màn đã hiện ít nhất một lần: lần đầu vừa nạp xong nên không nạp lại.
        private readonly HashSet<Control> _shownViews = new HashSet<Control>();
        // Màn chờ tô đậm nhãn: tô ở lần hiện đầu, sau khi đã bố cục.
        private readonly HashSet<Control> _boldPending = new HashSet<Control>();
        private Control _activeView;

        private void ActivateView(Control view)
        {
            view.BringToFront();
            Control previous = _activeView;
            bool switched = view != previous;
            _activeView = view;
            if (switched && previous != null)
                FlushAutoKitchenPrintForView(previous);
            if (_boldPending.Remove(view))
            {
                if (view.Visible && view.IsHandleCreated)
                    FieldLabels.Bold(view);
                else
                    FieldLabels.BoldWhenShown(view); // khung chính chưa hiện
            }
            if (_shownViews.Add(view) || !switched)
                return;
            var target = view as IReloadOnActivate;
            if (target == null)
                return;
            Cursor old = Cursor.Current;
            Cursor.Current = Cursors.WaitCursor;
            try
            {
                ViewState state = ViewState.Capture(view);
                using (Data.ReadScope.Begin(_session.DatabasePath))
                    target.ReloadOnActivate();
                state.Restore();
            }
            catch (Exception ex)
            {
                Msg.Error(this, "Không nạp lại được dữ liệu của tab: " + UserError.Text(ex));
            }
            finally
            {
                Cursor.Current = old;
            }
        }

        private static void FlushAutoKitchenPrintForView(Control view)
        {
            var svcView = view as ServiceOrderView;
            if (svcView != null && !svcView.IsDisposed)
                svcView.FlushAutoKitchenPrintIfPending();
        }

        private void FlushAutoKitchenPrintOnClosing()
        {
            foreach (Control v in _views.Values)
                FlushAutoKitchenPrintForView(v);
        }

        internal ServiceOrderView OpenServiceOrderTabForTest()
        {
            OpenTab(new MenuNode { Id = ServiceOrderView.MenuId, Title = "Sử dụng dịch vụ" });
            Control v;
            return _views.TryGetValue(ServiceOrderView.MenuId, out v) ? v as ServiceOrderView : null;
        }

        internal void SelectTabForTest(string key) { _tabs.Select(key); }

        internal void CloseTabForTest(string key) { CloseTab(key); }
    }
}
