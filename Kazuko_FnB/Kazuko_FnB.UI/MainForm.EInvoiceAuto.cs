using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Theme;

namespace Kazuko_FnB.UI
{
    /// <summary>
    /// Vòng đời hàng đợi HĐĐT tự động gắn với <see cref="MainForm"/> (docs/specs/hddt-tu-dong/giao-dien.md §3):
    /// - Chỉ khởi động sau đăng nhập khi file _HDDT.FDB đã tồn tại (không tạo file mới lúc đăng nhập).
    /// - Tự khởi động nếu quản trị viên bật chế độ Tự động trong phiên làm việc.
    /// - Cập nhật số Cần xuất tay lên mục menu HĐĐT và thẻ Truy cập nhanh, làm mới lưới nếu đang mở,
    ///   và hiện thông báo nhẹ góc dưới phải khi có bill mới chuyển sang Cần xuất tay.
    /// </summary>
    internal sealed partial class MainForm
    {
        private EInvoiceAutoQueue _einvoiceAutoQueue;
        private EInvoiceAutoToast _einvoiceToast;
        private int _einvoiceNeedsManual;
        private bool _einvoiceAutoWired;

        /// <summary>Chỉ bật = true ở vòng đăng nhập thật trong Program.cs (tránh chạy luồng nền khi --render-main / --selftest).</summary>
        internal bool EnableEInvoiceAutoOnShown { get; set; }

        private void StartEInvoiceAutoIfEligible()
        {
            if (_einvoiceAutoWired || SkipConfirm || !EnableEInvoiceAutoOnShown)
                return;
            if (_session == null || string.IsNullOrEmpty(_session.DatabasePath))
                return;

            _einvoiceAutoWired = true;
            WireEInvoiceBadgeClicks();
            EInvoiceAutoSignal.RegisterConfigChanged(OnEInvoiceConfigChanged);

            string path = EInvoiceStore.PathFor(_session.DatabasePath);
            if (File.Exists(path))
                EnsureEInvoiceAutoQueueStarted();
        }

        private void WireEInvoiceBadgeClicks()
        {
            ToolStripMenuItem root = FindEInvoiceMenuItem();
            if (root != null)
            {
                foreach (ToolStripItem sub in root.DropDownItems)
                {
                    var node = sub.Tag as MenuNode;
                    if (node != null && node.Id == EInvoiceUi.ListMenuId)
                    {
                        sub.Click += delegate
                        {
                            if (_einvoiceNeedsManual > 0)
                                ApplyNeedsManualFilterToOpenList();
                        };
                        break;
                    }
                }
            }
            if (_home != null)
            {
                _home.ItemClicked += delegate(object sender, MenuNode node)
                {
                    if (node != null && node.Id == EInvoiceUi.ListMenuId && _einvoiceNeedsManual > 0)
                        ApplyNeedsManualFilterToOpenList();
                };
            }
            Resize += delegate { PositionEInvoiceToast(); };
        }

        private void OnEInvoiceConfigChanged()
        {
            if (IsDisposed || Disposing || !IsHandleCreated)
                return;
            try
            {
                BeginInvoke((Action)delegate
                {
                    if (IsDisposed || Disposing || _session == null || string.IsNullOrEmpty(_session.DatabasePath))
                        return;
                    if (DataLocation.Exists(EInvoiceStore.PathFor(_session.DatabasePath)))
                        EnsureEInvoiceAutoQueueStarted();
                });
            }
            catch (ObjectDisposedException)
            {
            }
            catch (InvalidOperationException)
            {
            }
        }

        private void EnsureEInvoiceAutoQueueStarted()
        {
            if (_einvoiceAutoQueue != null)
            {
                _einvoiceAutoQueue.Wake();
                return;
            }
            if (_session == null || string.IsNullOrEmpty(_session.DatabasePath))
                return;
            try
            {
                _einvoiceAutoQueue = new EInvoiceAutoQueue();
                _einvoiceAutoQueue.Changed += OnEInvoiceAutoChanged;
                _einvoiceAutoQueue.Start(_session.DatabasePath, _session);
            }
            catch
            {
            }
        }

        private void OnEInvoiceAutoChanged(object sender, EInvoiceAutoChangedEventArgs e)
        {
            if (e == null || IsDisposed || Disposing || !IsHandleCreated)
                return;
            try
            {
                BeginInvoke((Action)delegate
                {
                    if (IsDisposed || Disposing)
                        return;
                    ApplyEInvoiceNeedsManualBadge(e.NeedsManualCount);
                    RefreshOpenEInvoiceList();
                    ShowNewNeedsManualToast(e.NewNeedsManual);
                });
            }
            catch (ObjectDisposedException)
            {
            }
            catch (InvalidOperationException)
            {
            }
        }

        private void ApplyEInvoiceNeedsManualBadge(int count)
        {
            _einvoiceNeedsManual = Math.Max(0, count);
            ThemeTokens t = ThemeManager.Current;

            ToolStripMenuItem root = FindEInvoiceMenuItem();
            if (root != null)
            {
                if (_einvoiceNeedsManual > 0)
                {
                    root.Text = "● " + EInvoiceUi.MenuRootTitle + " (" + _einvoiceNeedsManual + ")";
                    root.ForeColor = t.Danger;
                }
                else
                {
                    root.Text = EInvoiceUi.MenuRootTitle;
                    root.ForeColor = t.Text;
                }
                foreach (ToolStripItem sub in root.DropDownItems)
                {
                    var node = sub.Tag as MenuNode;
                    if (node != null && node.Id == EInvoiceUi.ListMenuId)
                    {
                        sub.Text = _einvoiceNeedsManual > 0
                            ? EInvoiceUi.ListTitle + " (" + _einvoiceNeedsManual + ")"
                            : EInvoiceUi.ListTitle;
                        sub.ForeColor = _einvoiceNeedsManual > 0 ? t.Danger : t.Text;
                    }
                }
                _menu.PerformLayout();
                _menu.Invalidate();
            }

            if (_home != null)
                _home.SetCardBadge(EInvoiceUi.QuickGroupTitle, _einvoiceNeedsManual);
        }

        private void RefreshOpenEInvoiceList()
        {
            Control view;
            if (_views.TryGetValue(EInvoiceUi.ListMenuId, out view))
            {
                var listView = view as EInvoiceListView;
                if (listView != null && !listView.IsDisposed)
                    listView.RefreshFromAutoQueue();
            }
        }

        private void ShowNewNeedsManualToast(List<EInvoiceAutoNeedsManualAlert> alerts)
        {
            if (alerts == null || alerts.Count == 0)
                return;
            EInvoiceAutoNeedsManualAlert latest = alerts[alerts.Count - 1];
            string msg = "Bill " + latest.BillNumber + " chưa xuất được HĐĐT: " + latest.Reason;
            if (alerts.Count > 1)
                msg += " (và " + (alerts.Count - 1) + " bill khác)";

            if (_einvoiceToast == null)
            {
                _einvoiceToast = new EInvoiceAutoToast();
                _einvoiceToast.ToastClicked += delegate { OpenEInvoiceListNeedsManual(); };
                Controls.Add(_einvoiceToast);
            }
            PositionEInvoiceToast();
            _einvoiceToast.ShowMessage(msg);
        }

        private void PositionEInvoiceToast()
        {
            if (_einvoiceToast == null || _einvoiceToast.IsDisposed)
                return;
            int pad = (int)(16 * S);
            int x = Math.Max(pad, ClientSize.Width - _einvoiceToast.Width - pad);
            int y = Math.Max(pad, ClientSize.Height - _status.Height - _einvoiceToast.Height - pad);
            _einvoiceToast.Location = new Point(x, y);
        }

        private void OpenEInvoiceListNeedsManual()
        {
            MenuNode node = FindEInvoiceListNode();
            if (node == null)
                return;
            OpenTab(node);
            ApplyNeedsManualFilterToOpenList();
        }

        private void ApplyNeedsManualFilterToOpenList()
        {
            Control view;
            if (_views.TryGetValue(EInvoiceUi.ListMenuId, out view))
            {
                var listView = view as EInvoiceListView;
                if (listView != null && !listView.IsDisposed)
                    listView.ShowNeedsManual();
            }
        }

        private ToolStripMenuItem FindEInvoiceMenuItem()
        {
            foreach (ToolStripItem it in _menu.Items)
            {
                var node = it.Tag as MenuNode;
                if (node != null && node.Id == EInvoiceUi.MenuRootId)
                    return it as ToolStripMenuItem;
            }
            return null;
        }

        private MenuNode FindEInvoiceListNode()
        {
            if (_model == null || _model.Roots == null)
                return null;
            foreach (MenuNode root in _model.Roots)
            {
                if (root.Id != EInvoiceUi.MenuRootId)
                    continue;
                foreach (MenuNode child in root.Children)
                {
                    if (child.Id == EInvoiceUi.ListMenuId)
                        return child;
                }
            }
            return null;
        }

        private void StopEInvoiceAutoOnClosing()
        {
            EInvoiceAutoSignal.UnregisterConfigChanged(OnEInvoiceConfigChanged);
            EInvoiceAutoQueue q = _einvoiceAutoQueue;
            _einvoiceAutoQueue = null;
            if (q != null)
            {
                try
                {
                    q.Changed -= OnEInvoiceAutoChanged;
                    q.Stop();
                    q.Dispose();
                }
                catch
                {
                }
            }
            if (_einvoiceToast != null)
            {
                try
                {
                    _einvoiceToast.HideToast();
                }
                catch
                {
                }
            }
        }
    }
}
