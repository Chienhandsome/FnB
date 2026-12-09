using System;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Services.CustomerDisplay;
using Kazuko_FnB.Theme;

namespace Kazuko_FnB.UI.CustomerDisplay
{
    /// <summary>
    /// Cửa sổ màn hình phụ phủ kín màn hình thứ 2 (docs/specs/man-hinh-phu/giao-dien.md §1, §2):
    /// - Không viền, không thanh tiêu đề, không hiện trên thanh tác vụ.
    /// - Không lấy focus (ShowWithoutActivation + WS_EX_NOACTIVATE) để không làm mất phím tắt ở quầy.
    /// - Lắng nghe CustomerDisplayHub.Changed và BeginInvoke về luồng UI.
    /// </summary>
    internal sealed partial class CustomerDisplayForm : Form
    {
        private const int WS_EX_NOACTIVATE = 0x08000000;
        private const int WS_EX_TOOLWINDOW = 0x00000080;

        private readonly CustomerDisplayHub _hub;
        private readonly bool _previewIdleOnly;
        private readonly Timer _scrollTimer = new Timer { Interval = 45 };
        private Timer _previewCloseTimer;

        private CustomerDisplayState _state;
        private long _cachedLogoVersion = -1;
        private Bitmap _cachedLogo;
        private string _cachedQrKey = "";
        private Bitmap _cachedQr;

        private float _scrollOffset;
        private int _scrollPauseTicks;
        private float _lastContentHeight;
        private float _lastViewportHeight;

        public CustomerDisplayForm(CustomerDisplayHub hub, bool previewIdleOnly = false, int previewSeconds = 10)
        {
            _hub = hub ?? CustomerDisplayHub.Instance;
            _previewIdleOnly = previewIdleOnly;

            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            ShowInTaskbar = false;
            AutoScaleMode = AutoScaleMode.None;
            DoubleBuffered = true;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);

            _scrollTimer.Tick += OnScrollTick;
            _hub.Changed += OnHubChanged;
            ThemeManager.ThemeChanged += OnThemeChanged;

            if (_previewIdleOnly)
            {
                TopMost = true;
                int ms = Math.Max(1, previewSeconds) * 1000;
                _previewCloseTimer = new Timer { Interval = ms };
                _previewCloseTimer.Tick += delegate { Close(); };
                _previewCloseTimer.Start();
                Click += delegate { Close(); };
            }

            RefreshFromHub();
        }

        protected override bool ShowWithoutActivation
        {
            get { return true; }
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= WS_EX_NOACTIVATE | WS_EX_TOOLWINDOW;
                return cp;
            }
        }

        public void PlaceOnScreen(Screen targetScreen)
        {
            if (targetScreen == null)
                return;
            Rectangle b = targetScreen.Bounds;
            if (Bounds != b)
                Bounds = b;
            Invalidate();
        }

        private void OnHubChanged(object sender, EventArgs e)
        {
            if (IsDisposed || Disposing || !IsHandleCreated)
                return;
            try
            {
                BeginInvoke((Action)delegate
                {
                    if (!IsDisposed && !Disposing)
                        RefreshFromHub();
                });
            }
            catch (ObjectDisposedException)
            {
            }
            catch (InvalidOperationException)
            {
            }
        }

        private void OnThemeChanged(object sender, EventArgs e)
        {
            if (IsDisposed || Disposing)
                return;
            if (InvokeRequired && IsHandleCreated)
            {
                try { BeginInvoke((Action)delegate { if (!IsDisposed) Invalidate(); }); }
                catch { }
            }
            else
            {
                Invalidate();
            }
        }

        private void RefreshFromHub()
        {
            _state = _hub.GetState();
            SyncCachedBitmaps();

            CustomerDisplayMode effectiveMode = EffectiveMode();
            if (effectiveMode == CustomerDisplayMode.Bill)
            {
                _scrollOffset = 0f;
                _scrollPauseTicks = 45;
                if (!_scrollTimer.Enabled)
                    _scrollTimer.Start();
            }
            else
            {
                _scrollTimer.Stop();
                _scrollOffset = 0f;
            }

            SyncIdleSlideshow();
            Invalidate();
        }

        private CustomerDisplayMode EffectiveMode()
        {
            if (_previewIdleOnly || _state == null)
                return CustomerDisplayMode.Idle;
            return _state.Mode;
        }

        private void SyncCachedBitmaps()
        {
            if (_state == null)
                return;

            CustomerDisplayStoreInfo store = _state.Store;
            bool wantLogo = store != null && store.HasLogo && _state.Content != null && _state.Content.ShowLogo;
            if (!wantLogo)
            {
                DisposeLogo();
            }
            else if (store.LogoVersion != _cachedLogoVersion || _cachedLogo == null)
            {
                DisposeLogo();
                string ct;
                byte[] bytes = _hub.GetLogo(out ct);
                _cachedLogo = CustomerDisplayThemeHelper.TryDecodeBitmap(bytes);
                _cachedLogoVersion = store.LogoVersion;
            }

            CustomerDisplayVietQr qr = (EffectiveMode() == CustomerDisplayMode.Bill && _state.Bill != null)
                ? _state.Bill.VietQr
                : null;
            if (qr == null || string.IsNullOrEmpty(qr.Payload))
            {
                DisposeQr();
            }
            else if (!string.Equals(_cachedQrKey, qr.QrKey, StringComparison.Ordinal) || _cachedQr == null)
            {
                DisposeQr();
                try
                {
                    _cachedQr = QrBitmapRenderer.Render(qr.Payload, 320, 4);
                    _cachedQrKey = qr.QrKey ?? "";
                }
                catch
                {
                    DisposeQr();
                }
            }
        }

        private void OnScrollTick(object sender, EventArgs e)
        {
            if (EffectiveMode() != CustomerDisplayMode.Bill)
            {
                _scrollTimer.Stop();
                return;
            }

            float maxScroll = _lastContentHeight - _lastViewportHeight;
            if (maxScroll <= 4f)
            {
                if (_scrollOffset != 0f)
                {
                    _scrollOffset = 0f;
                    Invalidate();
                }
                return;
            }

            if (_scrollPauseTicks > 0)
            {
                _scrollPauseTicks--;
                return;
            }

            _scrollOffset += 1.4f;
            if (_scrollOffset >= maxScroll)
            {
                _scrollOffset = maxScroll;
                Invalidate();
                _scrollOffset = 0f;
                _scrollPauseTicks = 60;
                return;
            }
            Invalidate();
        }

        private void DisposeLogo()
        {
            if (_cachedLogo != null)
            {
                _cachedLogo.Dispose();
                _cachedLogo = null;
            }
            _cachedLogoVersion = -1;
        }

        private void DisposeQr()
        {
            if (_cachedQr != null)
            {
                _cachedQr.Dispose();
                _cachedQr = null;
            }
            _cachedQrKey = "";
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _hub.Changed -= OnHubChanged;
                ThemeManager.ThemeChanged -= OnThemeChanged;
                _scrollTimer.Stop();
                _scrollTimer.Dispose();
                if (_previewCloseTimer != null)
                {
                    _previewCloseTimer.Stop();
                    _previewCloseTimer.Dispose();
                    _previewCloseTimer = null;
                }
                DisposeLogo();
                DisposeQr();
                DisposeIdleSlideshow();
            }
            base.Dispose(disposing);
        }
    }
}
