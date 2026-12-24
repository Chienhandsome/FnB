using System;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using Kazuko_FnB.Services.Remote;
using Kazuko_FnB.Services.Tv;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Controls;
using Kazuko_FnB.UI.Dialogs;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.UI.Tv
{
    /// <summary>
    /// Hộp thoại ghép TV quảng cáo: hiển thị mã QR lớn, đường dẫn http://&lt;IP&gt;:&lt;cổng&gt;/tv/?pair=&lt;mã&gt;,
    /// bộ đếm ngược 15 phút, nút Chép link, Mở trên máy này và Tạo mã mới.
    /// </summary>
    internal sealed class TvPairDialog : ThemedDialog
    {
        private readonly string _databasePath;
        private readonly string _deviceId;
        private readonly string _deviceName;
        private readonly string _autoIp;
        private readonly string _initialTokenHash;
        private readonly Font _boldFont;
        private readonly Font _smallFont;
        private readonly Timer _countdownTimer = new Timer { Interval = 1000 };

        private readonly PictureBox _picQr = new PictureBox { SizeMode = PictureBoxSizeMode.Zoom };
        private readonly InputBox _txtUrl = new InputBox();
        private readonly Label _lblCountdown = new Label
        {
            AutoSize = false,
            UseMnemonic = false,
            TextAlign = ContentAlignment.MiddleCenter
        };
        private readonly Label _lblHint = new Label
        {
            AutoSize = false,
            UseMnemonic = false,
            TextAlign = ContentAlignment.MiddleCenter,
            Tag = "muted",
            Text = "Quét mã QR hoặc mở đường dẫn trên trình duyệt của TV (cùng mạng Wi-Fi / LAN với máy quầy)."
        };

        private readonly FlatButton _btnCopy;
        private readonly FlatButton _btnOpenLocal;

        private TvPairCodeTicket _ticket;
        private bool _pairedSuccess;

        public bool PairedSuccess
        {
            get { return _pairedSuccess; }
        }

        public TvPairDialog(string databasePath, TvDevice device, string autoIp)
            : base(
                "GHÉP TV QUẢNG CÁO",
                "TV: " + (device != null ? (device.Name ?? "") : ""),
                500,
                475)
        {
            if (device == null)
                throw new ArgumentNullException("device");

            _databasePath = databasePath ?? "";
            _deviceId = device.Id ?? "";
            _deviceName = device.Name ?? "";
            _autoIp = autoIp ?? "";
            _initialTokenHash = device.TokenHash ?? "";

            _boldFont = TvUiHelpers.MakeFont(ThemeManager.BodyFontSize, true);
            _smallFont = TvUiHelpers.MakeFont(ThemeManager.SmallFontSize, false);

            FlatButton btnClose = AddButton("Đóng", null, delegate { Close(); });
            AddButton("Tạo mã mới", null, delegate { IssueNewCode(); });
            _btnCopy = AddButton("Chép link", null, delegate { OnCopyClick(); });
            _btnOpenLocal = AddButton("Mở trên máy này", "primary", delegate { OnOpenLocalClick(); });
            CompactFooter();
            CancelButton = btnClose;

            BuildBody(Dpi);
            IssueNewCode();

            _countdownTimer.Tick += delegate { UpdateCountdown(); };
            _countdownTimer.Start();
            RemoteOrderHost.Instance.TvDevicesChanged += OnTvDevicesChanged;

            ApplyDialogTheme();
        }

        private void BuildBody(float s)
        {
            var layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 4,
                Margin = new Padding(0)
            };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));                     // 0 QR lớn
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, (int)Math.Round(34 * s))); // 1 Link
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, (int)Math.Round(28 * s))); // 2 Đếm ngược / trạng thái
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, (int)Math.Round(38 * s))); // 3 Ghi chú

            var qrCard = new Panel
            {
                Dock = DockStyle.Fill,
                Tag = "surface",
                Padding = new Padding((int)Math.Round(10 * s)),
                Margin = new Padding(0, 0, 0, (int)Math.Round(8 * s))
            };
            _picQr.Dock = DockStyle.Fill;
            qrCard.Controls.Add(_picQr);

            _txtUrl.Inner.Font = _smallFont;
            _txtUrl.ReadOnly = true;
            _txtUrl.Dock = DockStyle.Fill;
            _txtUrl.Margin = new Padding(0, 0, 0, (int)Math.Round(4 * s));

            _lblCountdown.Font = _boldFont;
            _lblCountdown.Dock = DockStyle.Fill;

            _lblHint.Font = _smallFont;
            _lblHint.Dock = DockStyle.Fill;

            layout.Controls.Add(qrCard, 0, 0);
            layout.Controls.Add(_txtUrl, 0, 1);
            layout.Controls.Add(_lblCountdown, 0, 2);
            layout.Controls.Add(_lblHint, 0, 3);
            Body.Controls.Add(layout);
        }

        private void IssueNewCode()
        {
            _pairedSuccess = false;
            _ticket = RemoteOrderHost.Instance.IssueTvPairCode(_deviceId, _autoIp);
            string url = RemoteOrderHost.Instance.BuildTvPairUrl(_autoIp, _ticket.Code);
            _txtUrl.Text = url;

            Image old = _picQr.Image;
            _picQr.Image = null;
            if (old != null)
                old.Dispose();

            if (!string.IsNullOrWhiteSpace(url))
            {
                try
                {
                    _picQr.Image = QrBitmapRenderer.Render(url, 340, 4);
                }
                catch
                {
                }
            }

            _btnCopy.Enabled = !string.IsNullOrWhiteSpace(url);
            _btnOpenLocal.Enabled = true;
            UpdateCountdown();
        }

        private void UpdateCountdown()
        {
            if (_pairedSuccess)
                return;

            ThemeTokens t = ThemeManager.Current;
            if (_ticket == null)
            {
                _lblCountdown.Text = "Chưa có mã ghép.";
                _lblCountdown.ForeColor = t.TextMuted;
                return;
            }

            TimeSpan left = _ticket.ExpiresAt - DateTime.Now;
            if (left.TotalSeconds <= 0)
            {
                _lblCountdown.Text = "Mã ghép đã hết hạn. Bấm \"Tạo mã mới\" để ghép lại.";
                _lblCountdown.ForeColor = t.Danger;
                _btnOpenLocal.Enabled = false;
                return;
            }

            int totalSec = Math.Max(0, (int)Math.Ceiling(left.TotalSeconds));
            int mins = totalSec / 60;
            int secs = totalSec % 60;
            _lblCountdown.Text = string.Format(
                CultureInfo.InvariantCulture,
                "Mã ghép còn hiệu lực: {0:00}:{1:00} (dùng 1 lần)",
                mins,
                secs);
            _lblCountdown.ForeColor = t.Primary;
        }

        private void OnTvDevicesChanged(object sender, EventArgs e)
        {
            if (IsDisposed || Disposing || !IsHandleCreated || _pairedSuccess)
                return;
            try
            {
                BeginInvoke((Action)CheckIfPairedOnDisk);
            }
            catch (ObjectDisposedException)
            {
            }
            catch (InvalidOperationException)
            {
            }
        }

        private void CheckIfPairedOnDisk()
        {
            if (IsDisposed || Disposing || _pairedSuccess || string.IsNullOrWhiteSpace(_databasePath))
                return;
            try
            {
                TvConfig cfg = new TvConfigStore(_databasePath).Load();
                TvDevice d = TvService.FindDevice(cfg, _deviceId);
                if (d == null || string.IsNullOrWhiteSpace(d.TokenHash))
                    return;
                if (!string.Equals(d.TokenHash, _initialTokenHash, StringComparison.Ordinal))
                {
                    _pairedSuccess = true;
                    _countdownTimer.Stop();
                    ThemeTokens t = ThemeManager.Current;
                    _lblCountdown.Text = "Đã ghép thành công với \"" + _deviceName + "\"!";
                    _lblCountdown.ForeColor = t.Success;
                    _btnOpenLocal.Enabled = false;
                }
            }
            catch
            {
            }
        }

        private void OnCopyClick()
        {
            string url = _txtUrl.Text;
            if (string.IsNullOrWhiteSpace(url))
                return;
            try
            {
                Clipboard.SetText(url);
                Msg.Info(this, "Đã sao chép đường dẫn ghép TV.");
            }
            catch
            {
            }
        }

        private void OnOpenLocalClick()
        {
            if (_ticket == null || DateTime.Now > _ticket.ExpiresAt)
            {
                Msg.Warning(this, "Mã ghép đã hết hạn. Bấm \"Tạo mã mới\" trước.");
                return;
            }
            string url = RemoteOrderHost.Instance.BuildLocalTvPairUrl(_ticket.Code);
            if (string.IsNullOrWhiteSpace(url))
                return;
            try
            {
                Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
            }
            catch (Exception ex)
            {
                Msg.Error(this, "Không mở được trình duyệt: " + UserError.Text(ex));
            }
        }

        protected override void ApplyDialogTheme()
        {
            base.ApplyDialogTheme();
            if (_lblCountdown == null)
                return;
            ThemeTokens t = ThemeManager.Current;
            _picQr.BackColor = t.Surface;
            if (_pairedSuccess)
                _lblCountdown.ForeColor = t.Success;
            else
                UpdateCountdown();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                RemoteOrderHost.Instance.TvDevicesChanged -= OnTvDevicesChanged;
                _countdownTimer.Stop();
                _countdownTimer.Dispose();
                if (_picQr.Image != null)
                {
                    _picQr.Image.Dispose();
                    _picQr.Image = null;
                }
                _boldFont.Dispose();
                _smallFont.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
