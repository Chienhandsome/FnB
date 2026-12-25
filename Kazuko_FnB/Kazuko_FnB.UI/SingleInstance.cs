using System;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.Threading;
using System.Windows.Forms;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.UI
{
    /// <summary>
    /// Mỗi chế độ (desktop, cảm ứng) chỉ mở một lần trên một tài khoản Windows (theo-kivaro/bo-cai.md §1).
    /// Mở lần hai thì báo cho bản đang chạy đưa cửa sổ lên rồi thoát.
    /// </summary>
    internal static class SingleInstance
    {
        /// <summary>Có khi app đang chạy ở bất kỳ chế độ nào; bộ cài đọc tên này (AppMutex trong KivaroFnB.iss).</summary>
        private const string RunningName = AppBrand.ObjectPrefix + "-dang-chay";
        private const int AnswerTimeoutMs = 5000;
        private const int SwRestore = 9;
        private const int AnyProcess = -1;

        private static Mutex _running;
        private static Mutex _mode;
        private static EventWaitHandle _show;
        private static EventWaitHandle _shown;
        private static RegisteredWaitHandle _wait;
        private static Control _uiHost;

        /// <summary>true = bản đầu tiên, chạy tiếp; false = đã có bản đang chạy, thoát ngay.</summary>
        internal static bool Acquire(bool touch)
        {
            string name = ModeName(touch);
            try
            {
                bool created;
                _mode = new Mutex(false, name, out created);
                _show = new EventWaitHandle(false, EventResetMode.AutoReset, name + "-hien");
                _shown = new EventWaitHandle(false, EventResetMode.AutoReset, name + "-da-hien");
                if (!created)
                {
                    AskRunningAppToShow();
                    Release();
                    return false;
                }
            }
            catch (UnauthorizedAccessException)
            {
                // Bản đang chạy mở bằng quyền quản trị: không báo sang được.
                Release();
                Msg.Info(null, AlreadyRunningMessage);
                return false;
            }

            _running = new Mutex(false, RunningName);
            _uiHost = new Control();
            _uiHost.CreateControl();
            IntPtr handle = _uiHost.Handle; // tạo HWND trên luồng giao diện để BeginInvoke dùng được
            _wait = ThreadPool.RegisterWaitForSingleObject(_show, OnShowRequested, handle, Timeout.Infinite, false);
            return true;
        }

        /// <summary>Tài khoản Windows này có đang mở cả bản desktop lẫn bản cảm ứng không.</summary>
        internal static bool IsOtherModeRunning()
        {
            return IsModeRunning(true) && IsModeRunning(false);
        }

        private static bool IsModeRunning(bool touch)
        {
            try
            {
                Mutex found;
                if (!Mutex.TryOpenExisting(ModeName(touch), out found))
                    return false;
                found.Dispose();
                return true;
            }
            catch (UnauthorizedAccessException)
            {
                return true; // đang chạy bằng quyền quản trị
            }
        }

        private static string ModeName(bool touch)
        {
            return @"Global\" + AppBrand.ObjectPrefix + "-" + (touch ? "cam-ung" : "desktop") + "-" + UserSid();
        }

        /// <summary>Nhả khóa: gọi trước khi app tự mở lại chính nó.</summary>
        internal static void Release()
        {
            if (_wait != null)
                _wait.Unregister(null);
            _wait = null;
            Close(ref _show);
            Close(ref _shown);
            Close(ref _mode);
            Close(ref _running);
        }

        private static string AlreadyRunningMessage
        {
            get { return AppBrand.Name + " đang chạy trên máy này. Hãy dùng cửa sổ đang mở."; }
        }

        private static void Close<T>(ref T handle) where T : WaitHandle
        {
            if (handle != null)
                handle.Dispose();
            handle = null;
        }

        private static string UserSid()
        {
            using (WindowsIdentity id = WindowsIdentity.GetCurrent())
                return id.User != null ? id.User.Value : Environment.UserName;
        }

        private static void AskRunningAppToShow()
        {
            AllowSetForegroundWindow(AnyProcess);
            _show.Set();
            if (!_shown.WaitOne(AnswerTimeoutMs))
                Msg.Info(null, AlreadyRunningMessage);
        }

        private static void OnShowRequested(object state, bool timedOut)
        {
            Control host = _uiHost;
            if (host == null || !host.IsHandleCreated)
                return;
            try
            {
                host.BeginInvoke(new Action(ShowRunningWindow));
            }
            catch (InvalidOperationException)
            {
                // App đang thoát: bản thứ hai tự báo sau khi chờ.
            }
        }

        private static void ShowRunningWindow()
        {
            Form target = null;
            foreach (Form f in Application.OpenForms)
            {
                var main = f as MainForm;
                if (main != null && !main.Visible)
                    main.ShowFromOtherLaunch();
                if (!f.Visible || !f.ShowInTaskbar)
                    continue;
                if (target == null || IsWindowEnabled(f.Handle) || !IsWindowEnabled(target.Handle))
                    target = f;
            }
            if (target == null)
                return;
            if (target.WindowState == FormWindowState.Minimized)
                ShowWindow(target.Handle, SwRestore);
            // Đang mở hộp thoại thì đưa hộp đó lên, không phải cửa sổ mẹ đang bị khóa.
            SetForegroundWindow(GetLastActivePopup(target.Handle));
            if (_shown != null)
                _shown.Set();
        }

        [DllImport("user32.dll")]
        private static extern bool AllowSetForegroundWindow(int processId);

        [DllImport("user32.dll")]
        private static extern bool SetForegroundWindow(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern IntPtr GetLastActivePopup(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern bool IsWindowEnabled(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern bool ShowWindow(IntPtr hWnd, int command);
    }
}
