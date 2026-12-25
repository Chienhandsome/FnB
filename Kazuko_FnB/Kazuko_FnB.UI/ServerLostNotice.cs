using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Controls;
using Kazuko_FnB.UI.Dialogs;

namespace Kazuko_FnB.UI
{
    /// <summary>
    /// Bảng "Mất kết nối tới máy chủ" (may-chu-may-con/ket-noi.md §4): khóa mọi cửa sổ đang mở nhưng không đóng, nên màn đang
    /// làm và chữ đang gõ còn nguyên. Có mạng lại thì tự biến mất.
    /// </summary>
    internal sealed class ServerLostNotice : ThemedDialog
    {
        private readonly List<IntPtr> _disabled = new List<IntPtr>();
        private readonly Timer _closing = new Timer { Interval = 200 };
        private Action _afterClose;
        private bool _allowClose;

        [DllImport("user32.dll")]
        private static extern bool EnableWindow(IntPtr window, bool enable);

        [DllImport("user32.dll")]
        private static extern bool IsWindowEnabled(IntPtr window);

        public ServerLostNotice(string serverName, Action exit)
            : base("Mất kết nối", "", 460, 210)
        {
            float s = Dpi;
            Body.Controls.Add(new Label
            {
                AutoSize = false,
                UseMnemonic = false,
                TextAlign = ContentAlignment.MiddleCenter,
                Bounds = new Rectangle((int)(16 * s), (int)(8 * s), ClientSize.Width - (int)(32 * s), (int)(84 * s)),
                Text = "Mất kết nối tới máy chủ " + serverName + ". Đang thử lại…" + Environment.NewLine
                    + "Hãy kiểm tra dây mạng, Wi-Fi và máy chủ còn bật."
            });
            AddButton("Thoát phần mềm", null, delegate { exit(); });
            _closing.Tick += delegate { TryFinish(); };
            ApplyDialogTheme();
        }

        /// <summary>Hiện trên cửa sổ đang ở trước mặt và khóa các cửa sổ còn lại.</summary>
        internal void ShowOverAll()
        {
            Form front = null;
            foreach (Form f in Application.OpenForms)
                if (f != this && f.Visible && f.TopLevel && f.IsHandleCreated)
                {
                    if (IsWindowEnabled(f.Handle))
                    {
                        front = f;
                        _disabled.Add(f.Handle);
                    }
                }
            StartPosition = front == null ? FormStartPosition.CenterScreen : FormStartPosition.CenterParent;
            if (front != null)
            {
                StartPosition = FormStartPosition.Manual;
                Location = new Point(front.Left + (front.Width - Width) / 2, front.Top + (front.Height - Height) / 2);
                Show(front);
            }
            else
                Show();
            foreach (IntPtr h in _disabled)
                EnableWindow(h, false);
            Activate();
        }

        /// <summary>Có mạng lại. Còn hộp báo lỗi đang mở đè lên thì chờ đóng xong mới mở khóa các cửa sổ.</summary>
        internal void Finish(Action afterClose)
        {
            _afterClose = afterClose;
            _closing.Start();
            TryFinish();
        }

        private void TryFinish()
        {
            if (IsDisposed || !IsWindowEnabled(Handle))
                return;
            _closing.Stop();
            Unlock();
            _allowClose = true;
            Form owner = Owner;
            Close();
            if (owner != null && !owner.IsDisposed)
                owner.Activate();
            Action h = _afterClose;
            _afterClose = null;
            if (h != null)
                h();
        }

        /// <summary>Trước khi thoát app: cửa sổ bị khóa không nhận được lệnh đóng.</summary>
        internal void Unlock()
        {
            foreach (IntPtr h in _disabled)
                EnableWindow(h, true);
            _disabled.Clear();
            _allowClose = true;
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (!_allowClose && e.CloseReason == CloseReason.UserClosing)
            {
                e.Cancel = true; // Esc, Alt+F4, nút X
                return;
            }
            base.OnFormClosing(e);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
                _closing.Dispose();
            base.Dispose(disposing);
        }
    }
}
