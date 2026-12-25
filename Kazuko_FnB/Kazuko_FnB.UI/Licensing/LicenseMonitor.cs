using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Threading.Tasks;
using System.Windows.Forms;
using Kazuko_FnB.Infrastructure;
using Kazuko_FnB.Services;
using Kazuko_FnB.Services.ServerMode;
using Timer = System.Windows.Forms.Timer;

namespace Kazuko_FnB.UI
{
    /// <summary>
    /// Theo dõi bản quyền suốt lúc app chạy (docs/specs/theo-kivaro/nghiep-vu.md §2–§4): hỏi máy chủ ở luồng nền,
    /// phủ và gỡ màn khóa, nhắc khai báo và nhắc hạn. Mọi việc giao diện chạy trong nhịp timer của luồng UI nên không
    /// chen giữa một lệnh ghi CSDL đang chạy.
    /// </summary>
    internal static class LicenseMonitor
    {
        private const int WaitingSeconds = 10, LockedSeconds = 15, NotActivatedSeconds = 300, ActivatedSeconds = 600;

        private static readonly Stopwatch SincePoll = new Stopwatch();
        private static Timer _timer;
        private static AppSettings _settings;
        private static LockForm _lock;
        private static int _waitingScreens;
        private static bool _pollNow = true, _polling, _promptsEnabled, _promptsPending, _prompting, _restart;
        private static volatile bool _pollDone;
        private static bool _becameUnknown;
        private static DateTime _day = DateTime.Today;

        /// <summary>Vừa hỏi máy chủ xong hoặc vừa sang ngày mới (luồng UI).</summary>
        public static event EventHandler StateChanged;
        public static event EventHandler LockShown;
        public static event EventHandler LockHidden;

        /// <summary>Người dùng chọn Thoát hoặc Chọn dữ liệu ở màn khóa: các vòng chạy phải dừng.</summary>
        public static bool ExitRequested { get; private set; }

        public static AppSettings Settings { get { return _settings; } }

        /// <summary>Chế độ cảm ứng là chế độ có gắn hộp thông báo riêng.</summary>
        public static bool IsTouch { get { return Msg.CustomOpenHandler != null; } }

        /// <summary>
        /// Bản Debug chỉ gọi mạng khi đã trỏ KIVARO_KEY_URL: mỗi lần gửi thử lên máy chủ thật là một khách giả.
        /// </summary>
        public static bool NetworkAllowed
        {
            get
            {
#if DEBUG
                return !string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("KIVARO_KEY_URL"));
#else
                return true;
#endif
            }
        }

        public static void Start(AppSettings settings)
        {
            _settings = settings;
            LicenseGate.Refresh(); // giờ mới biết máy này dùng key của mình hay của máy chủ
            EnsureTimer();
            if (LicenseGate.State == AppLicenseState.Blocked)
                Task.Run((Action)TellClientsBlocked);
        }

        /// <summary>Bật lại nhịp trước mỗi vòng thông điệp (bản cảm ứng chạy nhiều vòng nối nhau).</summary>
        public static void EnsureTimer()
        {
            if (_timer == null)
            {
                _timer = new Timer { Interval = 1000 };
                _timer.Tick += delegate { Tick(); };
            }
            _timer.Stop();
            _timer.Start();
        }

        /// <summary>Bật sau khi vào khung chính, tắt khi đăng xuất: chỉ nhắc khi đang ở trong app.</summary>
        public static void EnablePrompts(bool on)
        {
            _promptsEnabled = on;
            _promptsPending = on;
            if (!on)
                LicenseUi.OnLoggedOut();
        }

        public static void RequestPoll()
        {
            _pollNow = true;
        }

        /// <summary>Màn chờ duyệt mở (+1) hoặc đóng (-1): đang mở thì hỏi ngay rồi 10 giây một lần.</summary>
        public static void AddWaitingScreen(int delta)
        {
            _waitingScreens = Math.Max(0, _waitingScreens + delta);
            if (delta > 0)
                RequestPoll();
        }

        /// <summary>Đang khóa thì hiện màn khóa và chờ. false = người dùng thoát, nơi gọi phải dừng.</summary>
        public static bool EnsureUnlocked()
        {
            if (ExitRequested)
                return false;
            return !LicenseGate.IsBlocked || _lock != null || ShowLock();
        }

        /// <summary>Lớp chặn ở Services vừa từ chối một thao tác: phủ màn khóa ở nhịp kế tiếp, không chờ hết giây.</summary>
        public static void OnServiceBlocked()
        {
            if (_timer == null || _lock != null)
                return;
            LicenseGate.Refresh();
            if (LicenseGate.IsBlocked && !AnyBusyForm() && !ShowLock())
                ExitRunningApp();
        }

        /// <summary>Mở màn Đăng ký, dùng chung cho menu, hộp Thông tin, nhắc khai báo và màn khóa.</summary>
        public static void ShowRegister(IWin32Window owner, bool fromLock = false)
        {
            if (LicenseUi.IsClient)
            {
                Msg.Info(owner, SharedLicence.RegisterAtServer);
                return;
            }
            using (var form = new RegisterForm(IsTouch, fromLock))
                form.ShowDialog(owner);
        }

        /// <summary>Gọi ở cuối Program.Main: mở lại app nếu vừa chọn dữ liệu khác ở màn khóa.</summary>
        public static void FinishExit()
        {
            if (!_restart)
                return;
            _restart = false;
            string[] args = Environment.GetCommandLineArgs();
            var quoted = new string[Math.Max(0, args.Length - 1)];
            for (int i = 1; i < args.Length; i++)
                quoted[i - 1] = "\"" + args[i] + "\"";
            SingleInstance.Release(); // không nhả thì bản vừa mở lại tưởng đã có bản đang chạy
            Process.Start(Application.ExecutablePath, string.Join(" ", quoted));
        }

        private static void Tick()
        {
            if (ExitRequested)
                return;
            bool changed = TakePollResult();
            if (_day != DateTime.Today)
            {
                _day = DateTime.Today;
                _promptsPending = _promptsEnabled;
                changed = true;
            }
            StartPollIfDue();
            bool blocked = LicenseGate.IsBlocked;
            if (changed)
                Raise(StateChanged);

            if (_lock != null)
            {
                if (!blocked)
                    _lock.TryUnlock();
                return;
            }
            if (blocked)
            {
                if (AnyBusyForm())
                    return; // chờ thao tác ghi dữ liệu xong, nhịp sau khóa
                if (!ShowLock())
                    ExitRunningApp();
                return;
            }
            if (_promptsPending && !_prompting && _promptsEnabled && CanInterrupt())
                RunPrompts();
        }

        // ------------------------------------------------------------------ hỏi máy chủ

        private static int PollSeconds()
        {
            if (_waitingScreens > 0)
                return WaitingSeconds;
            if (_lock != null)
                return LockedSeconds;
            KeyInfo key = LicenseGate.Current;
            return key != null && key.Valid ? ActivatedSeconds : NotActivatedSeconds;
        }

        private static void StartPollIfDue()
        {
            if (_polling || !NetworkAllowed || LicenseUi.IsClient)
                return;
            if (!_pollNow && SincePoll.IsRunning && SincePoll.Elapsed.TotalSeconds < PollSeconds())
                return;
            _pollNow = false;
            SincePoll.Restart();
            KivaroKey key = LicenseUi.Key;
            if (!key.CanCheck)
                return;
            _polling = true;
            Task.Run(delegate
            {
                try
                {
                    bool registered = key.Registered;
                    ServerReply reply = key.Check();
                    _becameUnknown = registered && reply.Ok && reply.Status == "UNKNOWN";
                    LicenseGate.Refresh();
                    TellClientsBlocked();
                }
                catch (Exception ex)
                {
                    // Hỏi không được thì giữ nguyên key đang có, lượt sau hỏi lại.
                    Trace.TraceWarning("LicenseMonitor: " + ex.Message);
                }
                finally
                {
                    _pollDone = true;
                }
            });
        }

        private static void TellClientsBlocked()
        {
            try
            {
                if (!LicenseUi.IsClient)
                    SharedLicence.PublishIfBlocked();
            }
            catch (Exception ex)
            {
                Trace.TraceWarning("LicenseMonitor: " + ex.Message); // lượt hỏi sau chép lại
            }
        }

        private static bool TakePollResult()
        {
            if (!_pollDone)
                return false;
            _pollDone = false;
            _polling = false;
            if (_becameUnknown)
            {
                // Máy chủ không còn máy này: hiện lại màn khai báo, kể cả khi hôm nay đã nhắc.
                _becameUnknown = false;
                LicenseReminders.Reset(LicenseReminders.Register);
                _promptsPending = _promptsEnabled;
            }
            return true;
        }

        // ------------------------------------------------------------------ màn khóa

        private static bool AnyBusyForm()
        {
            foreach (Form f in Application.OpenForms)
            {
                var busy = f as IBusyForm;
                if (busy != null && busy.IsBusy)
                    return true;
            }
            return false;
        }

        private static bool ShowLock()
        {
            LockChoice choice;
            using (_lock = new LockForm(IsTouch))
            {
                Raise(LockShown);
                RequestPoll();
                _lock.ShowDialog();
                choice = _lock.Choice;
            }
            _lock = null;
            if (choice == LockChoice.Unlocked)
            {
                Raise(LockHidden);
                return true;
            }
            ExitRequested = true;
            _restart = choice == LockChoice.OtherData;
            return false;
        }

        public static void ExitApp()
        {
            ExitRequested = true;
            ExitRunningApp();
        }

        /// <summary>Đóng mọi màn rồi mở lại app (đổi dữ liệu, máy con phải rời máy chủ).</summary>
        public static void RestartApp()
        {
            ExitRequested = true;
            _restart = true;
            ExitRunningApp();
        }

        private static void ExitRunningApp()
        {
            var e = new CancelEventArgs();
            Application.Exit(e);
            if (!e.Cancel)
                return;
            // Có màn không chịu đóng: đã chọn Thoát ở màn khóa thì vẫn phải thoát.
            FinishExit();
            Environment.Exit(0);
        }

        // ------------------------------------------------------------------ nhắc

        /// <summary>Chỉ nhắc khi app đang ở trước mặt và không có hộp nào đang mở.</summary>
        private static bool CanInterrupt()
        {
            if (Form.ActiveForm == null || Control.MouseButtons != MouseButtons.None)
                return false;
            foreach (Form f in Application.OpenForms)
            {
                if (f.Modal)
                    return false;
            }
            return true;
        }

        private static void RunPrompts()
        {
            _promptsPending = false;
            _prompting = true;
            try
            {
                KeyInfo key = LicenseGate.Current;
                if (key == null || LicenseUi.IsClient)
                    return;
                if (!key.Valid && !LicenseUi.Key.Registered)
                {
                    if (NetworkAllowed && LicenseReminders.TakeToday(LicenseReminders.Register))
                        ShowRegister(Form.ActiveForm);
                    return;
                }
                string notice = LicenseExpiry.Notice(key, DateTime.Today);
                if (notice != null && LicenseReminders.TakeToday(LicenseReminders.Expiry))
                    Msg.Info(Form.ActiveForm, notice + "\nVui lòng liên hệ Kivaro" + LicenseUi.ContactText() + " để gia hạn.");
            }
            finally
            {
                _prompting = false;
            }
        }

        private static void Raise(EventHandler handler)
        {
            if (handler != null)
                handler(null, EventArgs.Empty);
        }
    }
}
