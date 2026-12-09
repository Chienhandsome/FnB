using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services.Remote;
using Kazuko_FnB.Services.Tv;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Controls;
using Kazuko_FnB.UI.Dialogs;

namespace Kazuko_FnB.UI.Tv
{
    /// <summary>
    /// Màn Quản trị ▸ TV quảng cáo (mở dạng tab, docs/specs/tv-quang-cao/giao-dien.md §1):
    /// dải trạng thái máy chủ LAN đầu màn, 3 tab (TV | Thư viện media | Danh sách phát) và thanh nút Ghi / Thoát.
    /// Đợt 1 (tv-d1): quản trị dữ liệu &amp; thư viện; phần ghép TV / phát web /tv/ sẽ có ở đợt 2.
    /// </summary>
    internal sealed partial class TvAdminView : UserControl, IConfirmCloseView, IScreenPreview
    {
        public const string MenuId = "admin.tv";
        public const string Title = "TV quảng cáo";

        private readonly TvService _service;
        private readonly float _scale;
        private readonly Font _font;
        private readonly Font _boldFont;
        private readonly Font _smallFont;
        private readonly ToolTip _toolTip = new ToolTip { ShowAlways = true };

        private readonly Panel _topBar = new Panel { Dock = DockStyle.Top };
        private readonly RemoteStatusPill _serverPill = new RemoteStatusPill();
        private readonly Label _lblPhaseNote = new Label
        {
            AutoSize = false,
            UseMnemonic = false,
            Tag = "muted",
            TextAlign = ContentAlignment.MiddleRight,
            Text = "Trang chiếu cho TV sẽ có ở đợt sau"
        };

        private readonly ThemedTabControl _tabs = new ThemedTabControl { Dock = DockStyle.Fill };
        private readonly TabPage _tabDevices = new TabPage("TV") { UseVisualStyleBackColor = false };
        private readonly TabPage _tabLibrary = new TabPage("Thư viện media") { UseVisualStyleBackColor = false };
        private readonly TabPage _tabPlaylists = new TabPage("Danh sách phát") { UseVisualStyleBackColor = false };

        private readonly Panel _footer = new Panel { Dock = DockStyle.Bottom, Tag = "footer" };
        private readonly Label _lblFooterStatus = new Label
        {
            Dock = DockStyle.Fill,
            AutoSize = false,
            UseMnemonic = false,
            Tag = "muted",
            TextAlign = ContentAlignment.MiddleLeft
        };
        private readonly FlowLayoutPanel _footerButtons = new FlowLayoutPanel
        {
            Dock = DockStyle.Right,
            FlowDirection = FlowDirection.RightToLeft,
            WrapContents = false,
            Tag = "footer"
        };
        private readonly FlatButton _btnSave;
        private readonly FlatButton _btnExit;

        private readonly List<FlatButton> _allButtons = new List<FlatButton>();

        private TvConfig _config;
        private List<AreaRow> _areas = new List<AreaRow>();
        private readonly Dictionary<string, string> _areaNames = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        private string _autoIp = "";
        private bool _dirty;

        public TvAdminView(UserSession session)
        {
            if (session == null)
                throw new ArgumentNullException("session");

            _service = new TvService(session.DatabasePath);
            DoubleBuffered = true;
            Dock = DockStyle.Fill;

            _scale = DeviceDpi / 96f;
            _font = TvUiHelpers.MakeFont(ThemeManager.BodyFontSize, false);
            _boldFont = TvUiHelpers.MakeFont(ThemeManager.BodyFontSize, true);
            _smallFont = TvUiHelpers.MakeFont(ThemeManager.SmallFontSize, false);

            _btnExit = RegisterButton(TvUiHelpers.MakeButton(_scale, _font, "Thoát", null, delegate { OnExitClick(); }));
            _btnSave = RegisterButton(TvUiHelpers.MakeButton(_scale, _font, "Ghi", "primary", delegate { SaveConfig(); }));

            BuildShellLayout(_scale);
            BuildDevicesTab(_scale);
            BuildLibraryTab(_scale);
            BuildPlaylistsTab(_scale);

            _tabs.TabPages.Add(_tabDevices);
            _tabs.TabPages.Add(_tabLibrary);
            _tabs.TabPages.Add(_tabPlaylists);
            _tabs.SelectedIndexChanged += OnTabChanged;

            Controls.Add(_tabs);
            Controls.Add(_footer);
            Controls.Add(_topBar);
            _tabs.BringToFront();

            LoadAllData();
            ThemeManager.ThemeChanged += OnThemeChanged;
            RemoteOrderHost.Instance.StateChanged += OnRemoteStateChanged;
            ApplyTheme(ThemeManager.Current);
        }

        private FlatButton RegisterButton(FlatButton btn)
        {
            _allButtons.Add(btn);
            return btn;
        }

        private void BuildShellLayout(float s)
        {
            int pad = (int)Math.Round(8 * s);
            Padding = new Padding(pad, (int)Math.Round(6 * s), pad, 0);

            _topBar.Height = (int)Math.Round(42 * s);
            _topBar.Padding = new Padding(0, 0, 0, (int)Math.Round(6 * s));

            var topLayout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1,
                Margin = new Padding(0)
            };
            topLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 62f));
            topLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 38f));
            topLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

            _serverPill.Font = _boldFont;
            _serverPill.Dock = DockStyle.Fill;
            _lblPhaseNote.Font = _smallFont;
            _lblPhaseNote.Dock = DockStyle.Fill;
            topLayout.Controls.Add(_serverPill, 0, 0);
            topLayout.Controls.Add(_lblPhaseNote, 1, 0);
            _topBar.Controls.Add(topLayout);

            _footer.Height = (int)Math.Round(50 * s);
            _footer.Padding = new Padding((int)Math.Round(10 * s), (int)Math.Round(7 * s), (int)Math.Round(10 * s), (int)Math.Round(7 * s));
            _footerButtons.Width = (int)Math.Round(240 * s);
            _footerButtons.Controls.Add(_btnExit);
            _footerButtons.Controls.Add(_btnSave);
            _lblFooterStatus.Font = _smallFont;

            _footer.Controls.Add(_lblFooterStatus);
            _footer.Controls.Add(_footerButtons);
            _lblFooterStatus.BringToFront();
        }

        private void LoadAllData()
        {
            try
            {
                List<NetworkIpOption> ipOptions = RemoteNetworkHelper.GetLocalIpv4Options();
                _autoIp = RemoteNetworkHelper.GetDefaultIpv4(ipOptions);
            }
            catch
            {
                _autoIp = "";
            }

            _config = _service.LoadConfig();
            _areas = _service.LoadAreas();
            _areaNames.Clear();
            for (int i = 0; i < _areas.Count; i++)
            {
                AreaRow a = _areas[i];
                if (a != null && !string.IsNullOrWhiteSpace(a.Id))
                    _areaNames[a.Id] = a.Name ?? "";
            }

            RebuildFallbackIcons(ThemeManager.Current);
            RefreshServerStatusBanner();
            RefreshDevicesGrid();
            RefreshLibraryGrid();
            RefreshPlaylistsList(TvConfig.DefaultPlaylistId);
            SetDirty(false);
        }

        private void OnTabChanged(object sender, EventArgs e)
        {
            if (_tabs.SelectedTab == _tabDevices)
                RefreshDevicesGrid();
            else if (_tabs.SelectedTab == _tabLibrary)
                RefreshLibraryGrid();
            else if (_tabs.SelectedTab == _tabPlaylists)
                RefreshCurrentPlaylistDetails();
        }

        private void OnRemoteStateChanged(object sender, EventArgs e)
        {
            PostToUi(RefreshServerStatusBanner);
        }

        private void RefreshServerStatusBanner()
        {
            ThemeTokens t = ThemeManager.Current;
            string hostIp = "";
            int port = RemoteOrderSettings.DefaultPort;
            bool running = false;
            bool hasHostInfo = false;

            try
            {
                RemoteOrderHost host = RemoteOrderHost.Instance;
                RemoteOrderSettings cfg = host.GetSettingsSnapshot();
                running = host.IsRunning;
                port = running ? host.RunningPort : RemoteOrderSettings.NormalizePort(cfg != null ? cfg.Port : RemoteOrderSettings.DefaultPort);
                hostIp = cfg != null ? cfg.ResolveHost(_autoIp) : _autoIp;
                hasHostInfo = !string.IsNullOrWhiteSpace(hostIp);
            }
            catch
            {
                hasHostInfo = false;
            }

            Color statusColor;
            if (hasHostInfo)
            {
                _serverPill.Text = "Máy chủ LAN: " + hostIp + ":" + port + (running ? " · Đang chạy" : " · Đang tắt");
                statusColor = running ? t.Success : t.TextMuted;
                _lblPhaseNote.Visible = true;
            }
            else
            {
                _serverPill.Text = "Trang chiếu cho TV sẽ có ở đợt sau";
                statusColor = t.TextMuted;
                _lblPhaseNote.Visible = false;
            }

            _serverPill.StatusColor = statusColor;
            _serverPill.FillColor = Draw.Mix(t.Surface, statusColor, 0.14f);
            _serverPill.TextColor = running ? statusColor : t.Text;
            _serverPill.SurfaceColor = t.Background;
            _serverPill.Invalidate();
        }

        private void MarkDirty()
        {
            SetDirty(true);
        }

        private void SetDirty(bool dirty)
        {
            _dirty = dirty;
            _btnSave.Enabled = _dirty;
            if (_dirty)
                _lblFooterStatus.Text = "Có thay đổi chưa ghi (bấm Ghi để lưu cấu hình).";
        }

        private bool SaveConfig()
        {
            try
            {
                _service.SaveConfig(_config);
                SetDirty(false);
                _lblFooterStatus.Text = "Đã ghi cấu hình TV quảng cáo lúc " + DateTime.Now.ToString("HH:mm:ss") + ".";
                return true;
            }
            catch (Exception ex)
            {
                Msg.Error(FindForm(), "Không ghi được cấu hình TV quảng cáo: " + ex.Message);
                return false;
            }
        }

        public bool ConfirmClose()
        {
            if (_importing)
            {
                if (!Msg.Confirm(FindForm(), "Đang chép file media vào thư viện. Bạn có muốn hủy chép và đóng tab này không?"))
                    return false;
                CancelActiveImport();
            }
            if (!_dirty)
                return true;
            DialogResult r = Msg.YesNoCancel(
                FindForm(),
                "Cấu hình TV quảng cáo có thay đổi chưa ghi.\r\n\r\nCó: ghi rồi thoát.  Không: bỏ thay đổi.  Hủy: ở lại.");
            if (r == DialogResult.Yes)
                return SaveConfig();
            return r == DialogResult.No;
        }

        private void OnExitClick()
        {
            Form form = FindForm();
            var main = form as MainForm;
            if (main != null)
            {
                main.CloseTabByKey(MenuId);
                return;
            }
            if (ConfirmClose() && form != null)
                form.Close();
        }

        public void Preview(string option)
        {
            string opt = (option ?? "").Trim().ToLowerInvariant();
            if (opt == "tab=2" || opt == "library")
                _tabs.SelectedIndex = 1;
            else if (opt == "tab=3" || opt == "playlists")
                _tabs.SelectedIndex = 2;
            else if (opt == "tab=1" || opt == "devices")
                _tabs.SelectedIndex = 0;
        }

        private void PostToUi(Action action)
        {
            if (IsDisposed || Disposing || !IsHandleCreated)
                return;
            try
            {
                BeginInvoke((Action)delegate
                {
                    if (!IsDisposed && !Disposing)
                        action();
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
            ApplyTheme(ThemeManager.Current);
        }

        public void ApplyTheme(ThemeTokens t)
        {
            ThemeApplier.Apply(this, t);
            BackColor = t.Background;
            _tabDevices.BackColor = t.Background;
            _tabLibrary.BackColor = t.Background;
            _tabPlaylists.BackColor = t.Background;
            _lstPlaylists.BackColor = t.Surface;

            for (int i = 0; i < _allButtons.Count; i++)
                ThemeApplier.ApplyButton(_allButtons[i], t, _allButtons[i].Tag as string);

            RebuildFallbackIcons(t);
            RefreshServerStatusBanner();
            RefreshDevicesGrid();
            RefreshLibraryGrid();
            RefreshCurrentPlaylistDetails();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                CancelActiveImport();
                ThemeManager.ThemeChanged -= OnThemeChanged;
                RemoteOrderHost.Instance.StateChanged -= OnRemoteStateChanged;

                DisposeThumbnails();

                _toolTip.Dispose();
                _font.Dispose();
                _boldFont.Dispose();
                _smallFont.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
