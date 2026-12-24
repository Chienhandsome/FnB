using System;
using System.Collections.Generic;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Services.CustomerDisplay;
using Kazuko_FnB.Services.Remote;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Controls;
using Kazuko_FnB.UI.Dialogs;

namespace Kazuko_FnB.UI.CustomerDisplay
{
    /// <summary>
    /// Hộp thoại "MÀN HÌNH PHỤ…" mở từ Cấu hình toàn hệ thống (docs/specs/man-hinh-phu/giao-dien.md §3).
    /// Bố cục 2 tab gọn (Hiển thị & Cây giá | Trang web LAN), không cuộn dọc ở 1366×768 / 125% DPI.
    /// Phần bố cục ở CustomerDisplayDialog.Layout.cs; phần trang web/QR/thiết bị ở CustomerDisplayDialog.Web.cs.
    /// </summary>
    internal sealed partial class CustomerDisplayDialog : ThemedDialog
    {
        private sealed class ScreenOption
        {
            public string DeviceName;
            public string DisplayText;
            public Screen ScreenObj;

            public override string ToString()
            {
                return DisplayText ?? "";
            }
        }

        private readonly UserSession _session;
        private readonly CustomerDisplaySettingsStore _store;
        private readonly bool _canManage;
        private readonly Font _font;
        private readonly Font _boldFont;
        private readonly Font _headerFont;
        private readonly Font _smallFont;
        private readonly List<FlatButton> _cardButtons = new List<FlatButton>();
        private readonly Timer _refreshTimer = new Timer { Interval = 5000 };

        private CustomerDisplaySettings _loadedSettings;
        private string _autoIp = "127.0.0.1";
        private string _lastQrUrl;
        private bool _loading;
        private bool _dirty;
        private bool _busyNetSetup;
        private bool _busyPoleTest;
        private CustomerDisplayForm _previewForm;

        public CustomerDisplayDialog(UserSession session)
            : base(
                "MÀN HÌNH PHỤ & CÂY HIỂN THỊ GIÁ",
                "Cài đặt nội dung hiển thị cho khách, màn hình thứ 2, trang web LAN và kiểm tra cây giá",
                850,
                536)
        {
            if (session == null)
                throw new ArgumentNullException("session");

            _session = session;
            _store = new CustomerDisplaySettingsStore(session.DatabasePath);
            _canManage = RemoteOrderUi.CanManage(session);

            _font = RemoteOrderUi.Font(9.5f, false);
            _boldFont = RemoteOrderUi.Font(9.5f, true);
            _headerFont = RemoteOrderUi.Font(10.5f, true);
            _smallFont = RemoteOrderUi.Font(8.5f, false);

            FlatButton btnExit = AddButton("Đóng", null, delegate { Close(); });
            _btnSave = AddButton("Ghi", "primary", delegate { OnSaveClick(); });
            CancelButton = btnExit;

            BuildBody(Dpi);
            LoadInitialData();
            WireEvents();

            FormClosing += OnDialogClosing;
            ApplyDialogTheme();
        }

        private void LoadInitialData()
        {
            _loading = true;
            try
            {
                List<NetworkIpOption> ipOptions = RemoteNetworkHelper.GetLocalIpv4Options();
                _autoIp = RemoteNetworkHelper.GetDefaultIpv4(ipOptions);

                _loadedSettings = _store.Load();
                if (_loadedSettings.WebEnabled && _loadedSettings.EnsureWebAccessKey())
                {
                    try { _store.SaveSettingsPreserveDevices(_loadedSettings); }
                    catch { }
                }

                _txtGreeting.Text = _loadedSettings.Greeting ?? "";
                _txtThankYou.Text = _loadedSettings.ThankYouMessage ?? "";
                _numThanksSec.Value = CustomerDisplaySettings.ClampThankYouSeconds(_loadedSettings.ThankYouSeconds);
                _chkShowName.Checked = _loadedSettings.ShowStoreName;
                _chkShowAddress.Checked = _loadedSettings.ShowAddress;
                _chkShowPhone.Checked = _loadedSettings.ShowPhone;
                _chkShowLogo.Checked = _loadedSettings.ShowLogo;
                _chkWebEnabled.Checked = _loadedSettings.WebEnabled;

                PopulateScreensCombo(_loadedSettings.SelectedScreenDevice);
                LoadIdlePlaylistControls(_loadedSettings);
                RefreshPoleDisplaySummary();

                _dirty = false;
                UpdateSaveButtonState();
            }
            finally
            {
                _loading = false;
            }

            RefreshWebStatusAndQr();
            RefreshDevices();
        }

        private void WireEvents()
        {
            _txtGreeting.TextChanged += delegate { MarkDirty(); };
            _txtThankYou.TextChanged += delegate { MarkDirty(); };
            _numThanksSec.ValueChanged += delegate { MarkDirty(); };
            _chkShowName.CheckedChanged += delegate { MarkDirty(); };
            _chkShowAddress.CheckedChanged += delegate { MarkDirty(); };
            _chkShowPhone.CheckedChanged += delegate { MarkDirty(); };
            _chkShowLogo.CheckedChanged += delegate { MarkDirty(); };
            _cboScreen.SelectedIndexChanged += delegate { MarkDirty(); };
            WireIdlePlaylistEvents();
            _chkWebEnabled.CheckedChanged += delegate
            {
                if (_loading)
                    return;
                if (_chkWebEnabled.Checked && string.IsNullOrWhiteSpace(_loadedSettings.WebAccessKey))
                    _loadedSettings.EnsureWebAccessKey();
                MarkDirty();
                RefreshWebStatusAndQr();
            };

            _grid.SelectionChanged += delegate { UpdateDeviceButtons(); };
            _refreshTimer.Tick += delegate { RefreshDevices(); };
            _refreshTimer.Start();

            RemoteOrderHost.Instance.StateChanged += OnHostStateChanged;
            RemoteOrderHost.Instance.CustomerDisplayDevicesChanged += OnHostDevicesChanged;
        }

        private void PopulateScreensCombo(string savedDevice)
        {
            _cboScreen.Items.Clear();
            Screen[] screens = Screen.AllScreens ?? new Screen[0];

            _cboScreen.Items.Add(new ScreenOption
            {
                DeviceName = "",
                DisplayText = "Tự động (màn hình phụ đầu tiên)",
                ScreenObj = CustomerDisplayScreenManager.ResolveTargetScreen(screens, "")
            });

            int selectedIndex = 0;
            for (int i = 0; i < screens.Length; i++)
            {
                Screen scr = screens[i];
                if (scr == null)
                    continue;
                string tag = scr.Primary ? " (màn chính)" : "";
                string text = string.Format("Màn hình {0}{1} — {2}×{3} ({4})",
                    i + 1, tag, scr.Bounds.Width, scr.Bounds.Height, scr.DeviceName);
                int idx = _cboScreen.Items.Add(new ScreenOption
                {
                    DeviceName = scr.DeviceName ?? "",
                    DisplayText = text,
                    ScreenObj = scr
                });
                if (!string.IsNullOrWhiteSpace(savedDevice)
                    && string.Equals(scr.DeviceName, savedDevice, StringComparison.OrdinalIgnoreCase))
                {
                    selectedIndex = idx;
                }
            }

            if (_cboScreen.Items.Count > 0)
                _cboScreen.SelectedIndex = selectedIndex;
        }

        private void RefreshPoleDisplaySummary()
        {
            bool enabled = SystemConfig.CoCayHienThiGia;
            string port = (SystemConfig.CongSuDung ?? "").Trim();
            bool oneLine = SystemConfig.CayHienThiGia1Dong;

            string statusText = enabled ? "Đang bật" : "Đang tắt";
            string portText = port.Length > 0 ? port : "(chưa chọn)";
            string typeText = oneLine ? "1 dòng (2400 bps)" : "2 dòng (9600 bps)";
            _lblPoleInfo.Text = "Trạng thái: " + statusText + "  ·  Cổng: " + portText + "  ·  Kiểu: " + typeText;
        }

        private CustomerDisplaySettings ReadFormSettings()
        {
            var sel = _cboScreen.SelectedItem as ScreenOption;
            var s = (_loadedSettings ?? CustomerDisplaySettings.CreateDefault()).Clone();
            s.Greeting = _txtGreeting.Text;
            s.ThankYouMessage = _txtThankYou.Text;
            s.ThankYouSeconds = (int)_numThanksSec.Value;
            s.ShowStoreName = _chkShowName.Checked;
            s.ShowAddress = _chkShowAddress.Checked;
            s.ShowPhone = _chkShowPhone.Checked;
            s.ShowLogo = _chkShowLogo.Checked;
            s.SelectedScreenDevice = sel != null ? (sel.DeviceName ?? "") : "";
            s.WebEnabled = _chkWebEnabled.Checked;
            ApplyIdlePlaylistToSettings(s);
            if (s.WebEnabled)
                s.EnsureWebAccessKey();
            s.Normalize();
            return s;
        }

        private void OnSaveClick()
        {
            try
            {
                CustomerDisplaySettings toSave = ReadFormSettings();
                _loadedSettings = _store.SaveSettingsPreserveDevices(toSave);
                _dirty = false;
                UpdateSaveButtonState();

                CustomerDisplayScreenManager.Instance.RefreshFromConfig(_session);
                RemoteOrderHost.Instance.ApplyCustomerDisplayWebSettings(_session.DatabasePath, _loadedSettings);
                RefreshWebStatusAndQr();

                SubtitleText = "Đã ghi cấu hình màn hình phụ lúc " + DateTime.Now.ToString("HH:mm:ss");
            }
            catch (Exception ex)
            {
                Msg.Error(this, "Không ghi được cấu hình màn hình phụ: " + UserError.Text(ex));
            }
        }

        private void OnPreviewScreenClick()
        {
            Screen target = ResolvePreviewScreen();
            if (target == null)
            {
                Msg.Warning(this, "Không tìm thấy màn hình để mở thử.");
                return;
            }

            ClosePreviewForm();
            try
            {
                CustomerDisplaySettings previewCfg = ReadFormSettings();
                CustomerDisplayHub.Instance.SetDatabasePath(_session.DatabasePath);
                CustomerDisplayHub.Instance.UpdateContentOptions(previewCfg);
                _previewForm = new CustomerDisplayForm(CustomerDisplayHub.Instance, true, 10);
                _previewForm.FormClosed += delegate { _previewForm = null; };
                _previewForm.PlaceOnScreen(target);
                _previewForm.Show();
            }
            catch (Exception ex)
            {
                Msg.Error(this, "Không mở thử được cửa sổ màn hình phụ: " + UserError.Text(ex));
            }
        }

        private Screen ResolvePreviewScreen()
        {
            var sel = _cboScreen.SelectedItem as ScreenOption;
            if (sel != null && sel.ScreenObj != null)
                return sel.ScreenObj;
            Screen[] screens = Screen.AllScreens;
            if (screens == null || screens.Length == 0)
                return null;
            return CustomerDisplayScreenManager.ResolveTargetScreen(screens, "") ?? Screen.PrimaryScreen;
        }

        private void OnTestPoleDisplayClick()
        {
            if (_busyPoleTest)
                return;
            string port = (SystemConfig.CongSuDung ?? "").Trim();
            bool oneLine = SystemConfig.CayHienThiGia1Dong;

            if (port.Length == 0)
            {
                Msg.Warning(this, "Chưa nhập cổng COM (khóa 'CongSuDung' trong nhóm Thiết bị khác của Cấu hình toàn hệ thống).");
                return;
            }

            _busyPoleTest = true;
            _btnTestPole.Enabled = false;
            Task.Run(delegate
            {
                string err;
                bool ok = PoleDisplayWriter.TestWrite(port, oneLine, out err);
                PostToUi(delegate
                {
                    _busyPoleTest = false;
                    _btnTestPole.Enabled = true;
                    if (ok)
                    {
                        string sample = oneLine ? "123,456" : "KIVARO / 123,456";
                        Msg.Info(this, "Đã gửi thử \"" + sample + "\" ra cổng " + port + ".");
                    }
                    else
                    {
                        Msg.Warning(this, err);
                    }
                });
            });
        }

        private void MarkDirty()
        {
            if (_loading)
                return;
            _dirty = true;
            UpdateSaveButtonState();
        }

        private void UpdateSaveButtonState()
        {
            if (_btnSave != null)
                _btnSave.Enabled = _dirty;
        }

        private void OnDialogClosing(object sender, FormClosingEventArgs e)
        {
            if (e.CloseReason == CloseReason.UserClosing && _dirty)
            {
                if (!Msg.Confirm(this, "Cấu hình màn hình phụ đã thay đổi nhưng chưa ghi. Bạn có muốn thoát mà không lưu không?"))
                {
                    e.Cancel = true;
                    return;
                }
                if (_loadedSettings != null)
                    CustomerDisplayHub.Instance.UpdateContentOptions(_loadedSettings);
            }
            ClosePreviewForm();
        }

        private void ClosePreviewForm()
        {
            CustomerDisplayForm f = _previewForm;
            _previewForm = null;
            if (f != null && !f.IsDisposed)
            {
                try { f.Close(); f.Dispose(); }
                catch { }
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                RemoteOrderHost.Instance.StateChanged -= OnHostStateChanged;
                RemoteOrderHost.Instance.CustomerDisplayDevicesChanged -= OnHostDevicesChanged;
                _refreshTimer.Stop();
                _refreshTimer.Dispose();
                ClosePreviewForm();
                if (_picQr.Image != null)
                {
                    _picQr.Image.Dispose();
                    _picQr.Image = null;
                }
                _font.Dispose();
                _boldFont.Dispose();
                _headerFont.Dispose();
                _smallFont.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
