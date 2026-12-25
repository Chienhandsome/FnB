using System;
using System.Drawing;
using System.Linq;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services.ServerMode;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Controls;

namespace Kazuko_FnB.UI.Dialogs
{
    /// <summary>Máy chủ: hiện địa chỉ và mã ghép 6 số, chờ máy con nối vào. Đóng hộp là thôi nghe mạng.</summary>
    internal sealed class AddClientDialog : ThemedDialog
    {
        private readonly PairingHost _host;
        private readonly Label _code = new Label { AutoSize = false, TextAlign = ContentAlignment.MiddleCenter };
        private readonly Label _status = new Label { AutoSize = false, TextAlign = ContentAlignment.MiddleCenter, UseMnemonic = false };
        private readonly Font _codeFont;
        private readonly Timer _clock = new Timer { Interval = 1000 };
        private readonly FlatButton _btnNew;
        private bool _waiting;

        public AddClientDialog(UserSession session)
            : base("Thêm máy con", "Nhập địa chỉ và mã này ở màn đăng nhập máy con", 500, 330)
        {
            FlatButton close = AddButton("Đóng", null, delegate { Close(); });
            _btnNew = AddButton("Tạo mã mới", "primary", delegate { NewCode(); });
            CancelButton = close;

            float s = Dpi;
            int left = (int)(16 * s), width = ClientSize.Width - left * 2;
            _codeFont = new Font(ThemeManager.HeadingFontName, 34f, FontStyle.Bold);
            var address = new Label
            {
                AutoSize = false,
                UseMnemonic = false,
                TextAlign = ContentAlignment.MiddleCenter,
                Text = "Tên máy: " + Environment.MachineName + Environment.NewLine + "Địa chỉ: " + AddressText()
            };
            address.SetBounds(left, (int)(8 * s), width, (int)(48 * s));
            _code.Font = _codeFont;
            _code.SetBounds(left, (int)(62 * s), width, (int)(76 * s));
            _status.SetBounds(left, (int)(144 * s), width, (int)(44 * s));
            Body.Controls.AddRange(new Control[] { address, _code, _status });
            _clock.Tick += delegate { ShowTime(); };
            ApplyDialogTheme();

            _host = new PairingHost(session.DatabasePath);
            _host.Paired += name => BeginInvoke((Action)delegate { OnPaired(name); });
            _host.CodeCancelled += () => BeginInvoke((Action)delegate { End("Mã đã bị hủy vì nhập sai quá " + PairingHost.MaxWrong + " lần."); });
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            string error = _host.Start();
            if (error == null)
            {
                NewCode();
                return;
            }
            _btnNew.Enabled = false;
            End(error);
        }

        /// <summary>Địa chỉ của các card mạng đang nối; bỏ card ảo không có cổng ra.</summary>
        private static string AddressText()
        {
            string[] list = NetworkInterface.GetAllNetworkInterfaces()
                .Where(n => n.OperationalStatus == OperationalStatus.Up && n.NetworkInterfaceType != NetworkInterfaceType.Loopback)
                .Select(n => n.GetIPProperties())
                .Where(p => p.GatewayAddresses.Count > 0)
                .SelectMany(p => p.UnicastAddresses)
                .Where(a => a.Address.AddressFamily == AddressFamily.InterNetwork)
                .Select(a => a.Address.ToString()).Distinct().ToArray();
            return list.Length == 0 ? "chưa nối mạng" : string.Join(" hoặc ", list);
        }

        private void NewCode()
        {
            string code = _host.NewCode();
            _code.Text = code.Substring(0, 3) + " " + code.Substring(3);
            _waiting = true;
            _clock.Start();
            ShowTime();
        }

        private void ShowTime()
        {
            if (!_waiting)
                return;
            TimeSpan left = _host.TimeLeft;
            if (left <= TimeSpan.Zero)
            {
                End("Mã đã hết hạn. Bấm Tạo mã mới.");
                return;
            }
            _status.Text = "Đang chờ máy con. Mã còn dùng được " + (int)left.TotalMinutes + " phút " + left.Seconds + " giây.";
        }

        private void OnPaired(string machine)
        {
            End("Đã ghép máy " + machine + ". Muốn thêm máy nữa thì bấm Tạo mã mới.");
        }

        private void End(string text)
        {
            _waiting = false;
            _clock.Stop();
            _code.Text = "";
            _status.Text = text;
        }

        protected override void ApplyDialogTheme()
        {
            base.ApplyDialogTheme();
            _code.ForeColor = ThemeManager.Current.Primary;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _clock.Dispose();
                if (_host != null)
                    _host.Dispose();
                _codeFont.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
