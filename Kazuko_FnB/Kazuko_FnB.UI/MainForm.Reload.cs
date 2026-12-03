using System;
using System.Collections.Generic;
using System.Windows.Forms;

namespace Kazuko_FnB.UI
{
    internal sealed partial class MainForm
    {
        // Màn đã hiện ít nhất một lần: lần đầu vừa nạp xong nên không nạp lại.
        private readonly HashSet<Control> _shownViews = new HashSet<Control>();
        private Control _activeView;

        private void ActivateView(Control view)
        {
            view.BringToFront();
            bool switched = view != _activeView;
            _activeView = view;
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
                target.ReloadOnActivate();
                state.Restore();
            }
            catch (Exception ex)
            {
                Msg.Error(this, "Không nạp lại được dữ liệu của tab: " + ex.Message);
            }
            finally
            {
                Cursor.Current = old;
            }
        }
    }
}
