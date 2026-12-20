using System;
using System.Collections.Generic;
using System.Windows.Forms;
using Kazuko_FnB.UI.Controls;

namespace Kazuko_FnB.UI
{
    // Chuyển màn hiện đủ một lần (docs/specs/chuyen-man-mot-lan): mọi việc đổi màn chạy dưới lớp phủ.
    internal sealed partial class MainForm
    {
        private SwitchCover _cover;
        private int _switchDepth;

        /// <summary>Chạy <paramref name="change"/> dưới lớp phủ; gọi lồng nhau dùng chung một lớp, gỡ ở lần ngoài cùng.</summary>
        private void SwitchUnderCover(Action change)
        {
            // Lớp phủ đã bị hộp thoại gỡ giữa chừng thì phần đổi màn kế tiếp phủ lại.
            if (_cover == null || _cover.IsDisposed)
                _cover = SwitchCover.TryShow(this, _content);
            Cursor old = Cursor.Current;
            Cursor.Current = Cursors.WaitCursor;
            _switchDepth++;
            try
            {
                change();
            }
            finally
            {
                _switchDepth--;
                if (_switchDepth == 0)
                {
                    SwitchCover cover = _cover;
                    _cover = null;
                    if (cover != null)
                        cover.Reveal();
                }
                Cursor.Current = old;
            }
        }

        private void ShowSelectedView()
        {
            SwitchUnderCover(delegate
            {
                _tabs.Update(); // tab mới sáng ngay, trước khi nạp dữ liệu
                string key = _tabs.SelectedKey;
                foreach (KeyValuePair<string, Control> kv in _views)
                    kv.Value.Visible = kv.Key == key;
                Control shown;
                if (key != null && _views.TryGetValue(key, out shown))
                    ActivateView(shown);
                UpdateStatus();
            });
        }

        private void CloseTab(string key)
        {
            DocTab t = _tabs.Find(key);
            if (t == null || t.Fixed)
                return;
            Control view;
            _views.TryGetValue(key, out view);
            var guard = view as IConfirmCloseView;
            if (guard != null && !guard.ConfirmClose())
                return;
            if (key == _tabs.SelectedKey)
                SwitchUnderCover(delegate { RemoveTab(key, view); });
            else
                RemoveTab(key, view);
        }

        private void RemoveTab(string key, Control view)
        {
            if (view != null)
            {
                FlushAutoKitchenPrintForView(view);
                _views.Remove(key);
                _content.Controls.Remove(view);
                view.Dispose();
            }
            _tabs.Remove(key);
        }

        private void CloseAllTabs()
        {
            var toClose = new List<string>();
            foreach (DocTab t in _tabs.Tabs)
                if (!t.Fixed && !t.Pinned)
                    toClose.Add(t.Key);
            if (toClose.Count == 0)
                return;
            SwitchUnderCover(delegate
            {
                foreach (string k in toClose)
                    CloseTab(k);
            });
        }
    }
}
