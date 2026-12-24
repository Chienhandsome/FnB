using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using Kazuko_FnB.Services;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Controls;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Infrastructure;
using Kazuko_FnB.Data;

namespace Kazuko_FnB.UI
{
    /// <summary>
    /// Màn đăng nhập toàn màn hình: không appbar (Esc để đóng), ảnh nền (chưa có ảnh thì màu trơn kèm logo),
    /// khung bên phải gồm 2 tab Đăng nhập / Cơ sở dữ liệu (chế độ máy này). Bố cục, màu và vẽ ở LoginForm.Layout.cs.
    /// </summary>
    internal sealed partial class LoginForm : BaseForm
    {
        private readonly AppSettings _settings;
        private readonly LoginService _login = new LoginService();
        private readonly DatabaseService _db = new DatabaseService();
        private Image _background;
        private Bitmap _bgCache;
        private Rectangle _card;

        private readonly FlatButton _tabLogin = new FlatButton();
        private readonly FlatButton _tabDb = new FlatButton();
        private int _tab;
        private readonly Label _version = new Label();
        private readonly MarqueeBar _marquee = new MarqueeBar();

        private readonly Panel _pageLogin = new Panel();
        private readonly Label _lblUser = new Label();
        private readonly InputBox _user = new InputBox();
        private readonly Label _lblPass = new Label();
        private readonly InputBox _pass = new InputBox();
        private readonly CheckBox _remember = new ThemedCheckBox();
        private readonly CheckBox _auto = new ThemedCheckBox();
        private readonly Label _error = new Label();
        private readonly FlatButton _btnLogin = new FlatButton();
        private readonly FlatButton _btnExit = new FlatButton();

        private readonly Panel _pageDb = new Panel();
        private readonly Label _lblConn = new Label();
        private readonly RadioButton _rbLocal = new ThemedRadioButton();
        private readonly RadioButton _rbServer = new ThemedRadioButton();
        private readonly Label _lblHost = new Label();
        private readonly InputBox _host = new InputBox();
        private readonly Label _lblPort = new Label();
        private readonly InputBox _port = new InputBox();
        private readonly InputBox _dbPath = new InputBox();
        private readonly Label _lblFbUser = new Label();
        private readonly InputBox _fbUser = new InputBox();
        private readonly Label _lblFbPass = new Label();
        private readonly InputBox _fbPass = new InputBox();
        private readonly FlatButton _btnCreate = new FlatButton();
        private readonly FlatButton _btnPick = new FlatButton();
        private readonly FlatButton _btnConnect = new FlatButton();
        private readonly Label _dbStatus = new Label();

        private enum StatusKind
        {
            Info,
            Error,
            Success
        }

        public UserSession Session { get; private set; }

        /// <summary>
        /// Bật thì đăng nhập thành công không đóng form mà báo <see cref="LoggedIn"/>; form vẫn hiện
        /// tới khi khung chính vẽ xong (AppStartFlow, Chiến chốt 15/12).
        /// </summary>
        internal bool KeepOpenOnSuccess { get; set; }

        internal event EventHandler LoggedIn;

        public LoginForm(AppSettings settings, string initialError)
        {
            _settings = settings;

            Text = AppBrand.Name + " - Đăng nhập";
            FormBorderStyle = FormBorderStyle.None;
            WindowState = FormWindowState.Maximized;
            StartPosition = FormStartPosition.Manual;
            AutoScaleMode = AutoScaleMode.None;
            DoubleBuffered = true;
            // Font, icon và đăng ký ThemeChanged do BaseForm lo.

            BuildControls();
            LoadBackground();

            // Lần đầu (chưa lưu tên nào) điền sẵn tài khoản mặc định của dữ liệu mẫu.
            _user.Text = string.IsNullOrWhiteSpace(settings.UserName) ? "admin" : settings.UserName;
            _remember.Checked = settings.RememberLogin;
            _auto.Checked = settings.RememberLogin && settings.AutoLogin;
            if (settings.RememberLogin)
                _pass.Text = settings.GetPassword() ?? "";
            // Máy chưa có đường dẫn đã lưu: gợi ý thư mục data mặc định. Máy đã lưu đường dẫn thì giữ nguyên.
            _dbPath.Text = string.IsNullOrWhiteSpace(settings.DatabasePath)
                ? AppPaths.DefaultDatabasePath
                : settings.DatabasePath;
            _fbUser.Text = string.IsNullOrWhiteSpace(settings.FbUser) ? AppSettings.DefaultFbUser : settings.FbUser;
            _fbPass.Text = settings.GetFbPassword();
            _host.Text = settings.ServerHost ?? "";
            _port.Text = string.IsNullOrWhiteSpace(settings.ServerPort) ? AppSettings.DefaultServerPort : settings.ServerPort;
            _rbServer.Checked = settings.UseServer;
            _rbLocal.Checked = !settings.UseServer;
            OnConnectionModeChanged();

            ApplyFormTheme();
            AcceptButton = _btnLogin;

            if (!string.IsNullOrEmpty(initialError))
                ShowError(initialError);
            if (string.IsNullOrWhiteSpace(settings.DatabasePath) || !Data.DataLocation.CanTryOpen(settings.DatabasePath))
            {
                SelectTab(1);
                SetDbStatus("Chưa có tệp dữ liệu. Chọn dữ liệu có sẵn hoặc tạo dữ liệu mới.", StatusKind.Error);
            }
        }

        private float S
        {
            get { return DeviceDpi / 96f; }
        }

        /// <summary>Dùng cho lệnh --render-login: điền đường dẫn rồi bấm KẾT NỐI.</summary>
        internal void PreviewConnect(string path)
        {
            SelectTab(1);
            _dbPath.Text = path;
            DoConnect();
        }

        /// <summary>Dùng cho lệnh --render-login: chọn chế độ "Máy chủ Firebird".</summary>
        internal void PreviewServerMode()
        {
            SelectTab(1);
            _rbServer.Checked = true;
        }

        /// <summary>Chọn tab (0 = Đăng nhập, 1 = Cơ sở dữ liệu).</summary>
        internal void SelectTab(int index)
        {
            _tab = index;
            OnTabChanged();
        }

        // ------------------------------------------------------------------ dựng control

        private void BuildControls()
        {
            _tabLogin.Text = "ĐĂNG NHẬP";
            _tabDb.Text = "CƠ SỞ DỮ LIỆU";
            _tabLogin.Font = _tabDb.Font = AppFonts.Body(9f);
            _tabLogin.Click += delegate { SelectTab(0); };
            _tabDb.Click += delegate { SelectTab(1); };

            _version.Text = AppBrand.Name + " v" + Application.ProductVersion;
            _version.Font = AppFonts.Body(8f);
            _version.TextAlign = ContentAlignment.MiddleRight;

            // Trang đăng nhập
            SetupLabel(_lblUser, "Tài khoản");
            _user.IconGlyph = "";
            _user.IconImage = Kazuko_FnB.UI.IconCatalog.Named("businessman");
            _user.Placeholder = "Nhập tên tài khoản";
            SetupLabel(_lblPass, "Mật khẩu");
            _pass.IconGlyph = "";
            _pass.IconImage = Kazuko_FnB.UI.IconCatalog.Named("key");
            _pass.Placeholder = "Nhập mật khẩu";
            _pass.IsPassword = true;

            _remember.Text = "Ghi nhớ đăng nhập";
            _auto.Text = "Tự động đăng nhập";
            _remember.AutoSize = _auto.AutoSize = true;
            _remember.Font = _auto.Font = AppFonts.Body(9f);
            _remember.CheckedChanged += delegate { if (!_remember.Checked) _auto.Checked = false; };
            _auto.CheckedChanged += delegate { if (_auto.Checked) _remember.Checked = true; };

            _error.AutoSize = false;
            _error.Font = AppFonts.Body(9f);
            _error.TextAlign = ContentAlignment.MiddleLeft;

            _btnLogin.Text = "ĐĂNG NHẬP HỆ THỐNG";
            _btnLogin.Icon = Kazuko_FnB.UI.IconCatalog.Named("key");
            _btnLogin.Click += delegate { DoLogin(); };
            _btnExit.Text = "THOÁT";
            _btnExit.Icon = Kazuko_FnB.UI.IconCatalog.Named("cancel");
            _btnExit.Click += delegate { Close(); };
            _btnLogin.Font = _btnExit.Font = AppFonts.Body(10f);

            _pageLogin.Controls.AddRange(new Control[]
            {
                _lblUser, _user, _lblPass, _pass, _remember, _auto, _btnLogin, _btnExit, _error
            });

            // Trang cơ sở dữ liệu
            SetupLabel(_lblConn, "Kết nối:");
            _lblConn.TextAlign = ContentAlignment.MiddleLeft;
            _rbLocal.Text = "Máy này (localhost)";
            _rbServer.Text = "Máy chủ Firebird";
            _rbLocal.AutoSize = _rbServer.AutoSize = true;
            _rbLocal.Checked = true;
            _rbLocal.CheckedChanged += delegate { OnConnectionModeChanged(); };
            _rbServer.CheckedChanged += delegate { OnConnectionModeChanged(); };

            SetupLabel(_lblHost, "IP máy chủ:");
            _host.IconGlyph = "";
            _host.IconImage = Kazuko_FnB.UI.IconCatalog.Named("globe");
            _host.Placeholder = "192.168.1.10";
            SetupLabel(_lblPort, "Cổng:");
            _port.IconGlyph = "";
            _port.IconImage = Kazuko_FnB.UI.IconCatalog.Named("link");
            _port.Placeholder = AppSettings.DefaultServerPort;

            _dbPath.IconGlyph = "";

            _dbPath.IconImage = Kazuko_FnB.UI.IconCatalog.Named("database");
            _dbPath.Placeholder = "Đường dẫn tệp .FDB";

            SetupLabel(_lblFbUser, "Tài khoản Firebird:");
            _fbUser.IconGlyph = "";
            _fbUser.IconImage = Kazuko_FnB.UI.IconCatalog.Named("businessman");
            _fbUser.Placeholder = AppSettings.DefaultFbUser;
            SetupLabel(_lblFbPass, "Mật khẩu:");
            _fbPass.IconGlyph = "";
            _fbPass.IconImage = Kazuko_FnB.UI.IconCatalog.Named("key");
            _fbPass.Placeholder = "Mật khẩu Firebird";
            _fbPass.IsPassword = true;
            _btnCreate.Text = "TẠO CSDL";
            _btnPick.Text = "CHỌN CSDL";
            _btnConnect.Text = "KẾT NỐI";
            foreach (FlatButton b in new[] { _btnCreate, _btnPick, _btnConnect })
                b.Font = AppFonts.Body(9f);
            _btnCreate.Click += delegate { DoCreateDatabase(); };
            _btnPick.Click += delegate { DoPickDatabase(); };
            _btnConnect.Click += delegate { DoConnect(); };
            _dbStatus.AutoSize = false;
            _dbStatus.TextAlign = ContentAlignment.MiddleLeft;

            _pageDb.Controls.AddRange(new Control[]
            {
                _lblConn, _rbLocal, _rbServer, _lblHost, _host, _lblPort, _port, _dbPath,
                _lblFbUser, _fbUser, _lblFbPass, _fbPass, _dbStatus, _btnCreate, _btnPick, _btnConnect
            });
            _lblHost.Visible = _host.Visible = _lblPort.Visible = _port.Visible = false;
            _pageDb.Visible = false;

            _marquee.Text = "Chào mừng đến với " + AppBrand.Name + "  –  Giải pháp quản lý FnB: bán hàng, kho, công nợ, nhân sự  –  " +
                            "Mỗi đơn hàng đúng giờ, mỗi khách hàng hài lòng!";
            Controls.AddRange(new Control[] { _tabLogin, _tabDb, _pageLogin, _pageDb, _version, _marquee });

            // Thứ tự Tab
            _tabLogin.TabIndex = 0;
            _tabDb.TabIndex = 1;
            _pageLogin.TabIndex = 2;
            _pageDb.TabIndex = 3;
            int i = 0;
            foreach (Control c in new Control[] { _user, _pass, _remember, _auto, _btnLogin, _btnExit })
                c.TabIndex = i++;
            i = 0;
            foreach (Control c in new Control[] { _rbLocal, _rbServer, _host, _port, _dbPath, _fbUser, _fbPass, _btnCreate, _btnPick, _btnConnect })
                c.TabIndex = i++;
        }

        private static void SetupLabel(Label l, string text)
        {
            l.Text = text;
            l.AutoSize = false;
            l.Font = AppFonts.Body(9f);
            l.TextAlign = ContentAlignment.BottomLeft;
        }

        private void LoadBackground()
        {
            string dir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Assets");
            foreach (string name in new[] { "login-bg.png" })
            {
                string path = Path.Combine(dir, name);
                if (!File.Exists(path))
                    continue;
                try
                {
                    // Đọc qua bộ nhớ để không khóa file ảnh.
                    using (var ms = new MemoryStream(File.ReadAllBytes(path)))
                    using (Image tmp = Image.FromStream(ms))
                        _background = new Bitmap(tmp);
                    return;
                }
                catch (ArgumentException)
                {
                    // Ảnh hỏng: dùng nền màu trơn.
                }
                catch (IOException)
                {
                }
            }
        }

        // ------------------------------------------------------------------ hành động

        private void OnTabChanged()
        {
            bool login = _tab == 0;
            _pageLogin.Visible = login;
            _pageDb.Visible = !login;
            AcceptButton = login ? _btnLogin : _btnConnect;
            LayoutAll();
            ApplyFormTheme();
        }

        /// <summary>Đổi giữa "Máy này" và "Máy chủ Firebird". Chế độ máy chủ chưa được hỗ trợ.</summary>
        private void OnConnectionModeChanged()
        {
            bool server = _rbServer.Checked;
            _lblHost.Visible = _host.Visible = _lblPort.Visible = _port.Visible = server;
            _btnCreate.Enabled = _btnPick.Enabled = !server;
            // Firebird embedded bỏ qua tài khoản/mật khẩu nên khóa chỉ đọc; chỉ sửa được ở chế độ máy chủ.
            _fbUser.ReadOnly = _fbPass.ReadOnly = !server;
            if (server)
                SetDbStatus(ServerNotSupported, StatusKind.Error);
            else
                SetDbStatus("", StatusKind.Info);
            LayoutAll();
        }

        private const string ServerNotSupported = "Chế độ máy chủ Firebird chưa được hỗ trợ trong phiên bản này.";

        /// <summary>Esc đóng màn đăng nhập (thoát app, như nút đóng của appbar trước đây).</summary>
        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == Keys.Escape)
            {
                Close();
                return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            if (_tab == 0)
            {
                if (string.IsNullOrEmpty(_user.Text))
                    _user.Focus();
                else
                    _pass.Focus();
            }
        }

        private void ShowError(string message)
        {
            _error.Text = message;
        }

        private void SetDbStatus(string message, StatusKind kind)
        {
            ThemeTokens t = ThemeManager.Current;
            _dbStatus.Text = message;
            _dbStatus.ForeColor = kind == StatusKind.Error ? t.Danger
                : kind == StatusKind.Success ? t.Success
                : t.Text;
            _dbStatus.Font = kind == StatusKind.Success ? _statusBold : Font;
        }

        private readonly Font _statusBold = AppFonts.Body(10f);

        private void DoLogin()
        {
            ShowError("");
            if (_rbServer.Checked)
            {
                SelectTab(1);
                SetDbStatus(ServerNotSupported, StatusKind.Error);
                return;
            }
            Data.KazukoConnection.Configure(_fbUser.Text, _fbPass.Text);
            string db = _dbPath.Text.Trim();
            if (db.Length == 0 || !Data.DataLocation.CanTryOpen(db))
            {
                SelectTab(1);
                SetDbStatus("Chưa có tệp dữ liệu. Chọn hoặc tạo dữ liệu trước khi đăng nhập.", StatusKind.Error);
                return;
            }
            string user = _user.Text.Trim();
            if (user.Length == 0)
            {
                ShowError("Nhập tên tài khoản.");
                _user.Focus();
                return;
            }

            LoginResult result;
            Cursor = Cursors.WaitCursor;
            _btnLogin.Enabled = false;
            try
            {
                result = _login.Login(db, user, _pass.Text);
            }
            finally
            {
                Cursor = Cursors.Default;
                _btnLogin.Enabled = true;
            }

            if (!result.Success)
            {
                ShowError(result.Message);
                _pass.Focus();
                _pass.Inner.SelectAll();
                return;
            }

            _settings.DatabasePath = db;
            SaveFirebirdSettings();
            _settings.UserName = user;
            _settings.RememberLogin = _remember.Checked;
            _settings.AutoLogin = _remember.Checked && _auto.Checked;
            _settings.SetPassword(_remember.Checked ? _pass.Text : null);
            try
            {
                _settings.Save();
            }
            catch (IOException)
            {
                // Không lưu được cấu hình thì vẫn cho đăng nhập.
            }
            catch (UnauthorizedAccessException)
            {
            }

            Session = result.Session;
            if (KeepOpenOnSuccess)
            {
                EventHandler h = LoggedIn;
                if (h != null)
                    h(this, EventArgs.Empty);
                return;
            }
            DialogResult = DialogResult.OK;
            Close();
        }

        private void DoPickDatabase()
        {
            using (var dlg = new OpenFileDialog())
            {
                dlg.Title = "Chọn tệp dữ liệu";
                dlg.Filter = "Dữ liệu Firebird (*.fdb)|*.fdb|Tất cả tệp (*.*)|*.*";
                string cur = _dbPath.Text.Trim();
                if (cur.Length > 0 && Directory.Exists(Path.GetDirectoryName(cur) ?? ""))
                    dlg.InitialDirectory = Path.GetDirectoryName(cur);
                if (dlg.ShowDialog(this) != DialogResult.OK)
                    return;
                _dbPath.Text = dlg.FileName;
                SetDbStatus("Đã chọn tệp. Bấm KẾT NỐI để kiểm tra.", StatusKind.Info);
            }
        }

        private void DoCreateDatabase()
        {
            using (var dlg = new SaveFileDialog())
            {
                dlg.Title = "Tạo dữ liệu mới từ mẫu";
                dlg.Filter = "Dữ liệu Firebird (*.fdb)|*.fdb";
                dlg.FileName = AppPaths.DefaultDatabaseFileName;
                dlg.OverwritePrompt = false;
                string initialDir = DatabaseMaintenanceService.PrepareNewDatabaseInitialDirectory();
                if (initialDir.Length > 0)
                    dlg.InitialDirectory = initialDir;
                if (dlg.ShowDialog(this) != DialogResult.OK)
                    return;
                string err = _db.CreateFromTemplate(dlg.FileName);
                if (err != null)
                {
                    SetDbStatus(err, StatusKind.Error);
                    return;
                }
                _dbPath.Text = dlg.FileName;
                string warn = _db.LastWarning;
                SetDbStatus("Đã tạo dữ liệu mới từ mẫu. Bấm KẾT NỐI để dùng."
                    + (string.IsNullOrEmpty(warn) ? "" : " " + warn), StatusKind.Info);
            }
        }

        private void SaveFirebirdSettings()
        {
            _settings.FbUser = _fbUser.Text.Trim();
            _settings.SetFbPassword(_fbPass.Text);
            _settings.UseServer = _rbServer.Checked;
            _settings.ServerHost = _host.Text.Trim();
            _settings.ServerPort = _port.Text.Trim();
        }

        private void DoConnect()
        {
            if (_rbServer.Checked)
            {
                SetDbStatus(ServerNotSupported, StatusKind.Error);
                return;
            }
            Data.KazukoConnection.Configure(_fbUser.Text, _fbPass.Text);
            string path = _dbPath.Text.Trim();
            Cursor = Cursors.WaitCursor;
            string err;
            try
            {
                err = _db.TestConnection(path);
            }
            finally
            {
                Cursor = Cursors.Default;
            }
            if (err != null)
            {
                SetDbStatus(err, StatusKind.Error);
                return;
            }
            _settings.DatabasePath = path;
            SaveFirebirdSettings();
            try
            {
                _settings.Save();
            }
            catch (IOException)
            {
            }
            catch (UnauthorizedAccessException)
            {
            }
            // Ở lại tab này để thấy dòng xanh; người dùng tự chuyển sang tab Đăng nhập.
            SetDbStatus("Kết nối thành công.", StatusKind.Success);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                if (_background != null)
                    _background.Dispose();
                if (_bgCache != null)
                    _bgCache.Dispose();
                if (_scene != null)
                    _scene.Dispose();
                _statusBold.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
