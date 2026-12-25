using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Windows.Forms;
using Kazuko_FnB.Services;
using Kazuko_FnB.Services.ServerMode;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Infrastructure;
using Kazuko_FnB.Data;

namespace Kazuko_FnB
{
    internal static class Program
    {
        /// <summary>
        /// Entry point. Lệnh kiểm tra (không mở giao diện):
        ///   --db-smoke     &lt;db&gt; [file kết quả]
        ///   --login-test   &lt;db&gt; &lt;tài khoản&gt; &lt;mật khẩu&gt; &lt;file kết quả&gt;
        ///   --render-login &lt;file.png&gt; [rộng cao] [login|db|dbok=&lt;db&gt;] [tên theme]
        ///   --render-main  &lt;file.png&gt; [rộng cao] [tên theme] [vai trò] [đường dẫn DATA.FDB]
        /// </summary>
        [STAThread]
        static int Main(string[] args)
        {
            args = args ?? new string[0];
            // Bộ giả lập HĐĐT (docs/specs/hoa-don-dien-tu/nha-cung-cap.md §2): chỉ bật khi chạy kèm cờ.
            if (Array.IndexOf(args, EInvoiceProviderRegistry.SimulatorFlag) >= 0)
                EInvoiceProviderRegistry.SimulatorEnabled = true;
            // Bộ giả lập polling AppFood (docs/specs/appfood-polling): chỉ bật khi chạy kèm cờ --appfood-gia-lap.
            if (Array.IndexOf(args, AppFoodProviderRegistry.SimulatorFlag) >= 0)
                AppFoodProviderRegistry.SimulatorEnabled = true;
            // Máy chủ thử của nhà cung cấp HĐĐT (nha-cung-cap.md §5.2, sửa đổi 3); mặc định gọi máy thật.
            if (Array.IndexOf(args, EInvoiceProviderRegistry.TestServerFlag) >= 0)
                EInvoiceProviderRegistry.TestServer = true;
            EInvoiceProviderCommon.AmountWords = No1Lib.Sys.DocSo.ToVndWords;

            int? serverCommand = ServerModeService.RunCommand(args); // tiến trình quyền quản trị: bật, tắt máy chủ
            if (serverCommand.HasValue)
                return serverCommand.Value;
            try
            {
                SharedShop.AppVersion = AppVersion.Number;
                ServerModeStore.Apply();
                ClientModeStore.Apply();
            }
            catch (InvalidDataException ex)
            {
                // Mở nhúng trong khi dịch vụ đang giữ dữ liệu là sai: dừng và nói rõ.
                MessageBox.Show(ex.Message, AppBrand.Name, MessageBoxButtons.OK, MessageBoxIcon.Error);
                return 1;
            }

            if (args.Length >= 2 && args[0] == "--db-smoke")
                return RunDbSmoke(args);

            if (args.Length >= 5 && args[0] == "--login-test")
            {
                LoginResult r = new LoginService().Login(args[1], args[2], args[3]);
                File.WriteAllText(args[4], r.Success
                    ? "OK user=" + r.Session.UserName + " admin=" + r.Session.IsAdmin + " stores=" + r.Session.Stores.Count
                    : r.Code + ": " + r.Message);
                return r.Success ? 0 : 2;
            }

#if DEBUG
            // Selftest chỉ có ở bản Debug: mã của nó mô tả quy tắc nghiệp vụ, không đưa vào bản phát hành.
            if (args.Length >= 3 && args[0] == "--selftest")
                return UI.Diagnostics.SelfTest.Run(args[1], args[2]);
            if (args.Length >= 1 && args[0] == "--multi-test")
                return UI.Diagnostics.MultiClient.MultiTestCoordinator.RunCommand(args);
            if (args.Length >= 1 && args[0] == "--multi-test-worker")
                return UI.Diagnostics.MultiClient.MultiTestWorker.RunCommand(args);
#endif

            AppCulture.ApplyToProcess();
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.ThreadException += OnThreadException;
            if (args.Length >= 1 && args[0] == UI.Dialogs.UninstallBackupDialog.CommandFlag)
                return RunBeforeUninstall();
            LicenseUi.Configure();

            AppSettings settings = AppSettings.Load();
            Data.KazukoConnection.Configure(settings.FbUser, settings.GetFbPassword());
            ThemeManager.Apply(BuiltInThemes.Find(settings.ThemeName));

            if (args.Length >= 2 && args[0] == "--render-login")
                return RenderLogin(args, settings);
            if (args.Length >= 2 && args[0] == "--render-main")
                return RenderMain(args);
            if (args.Length >= 3 && args[0] == "--render-screen")
                return RenderScreen(args);

            bool touch = UI.Touch.TouchModeRunner.IsTouchArgs(args);
            if (!SingleInstance.Acquire(touch))
                return 0;
            if (touch)
            {
                int exitCode = UI.Touch.TouchModeRunner.Run(settings);
                LicenseMonitor.FinishExit();
                return exitCode;
            }

            // Đăng nhập → khung chính → (Đăng xuất) quay lại đăng nhập: một vòng thông điệp (AppStartFlow).
            LicenseMonitor.Start(settings);
            if (LicenseMonitor.EnsureUnlocked())
            {
                var flow = new AppStartFlow(settings);
                if (!LicenseMonitor.ExitRequested)
                    Application.Run(flow);
            }
            LicenseMonitor.FinishExit();
            return 0;
        }

        /// <summary>Lỗi lọt khỏi màn hình: đứt mạng thì chỉ báo rồi cho làm tiếp, lỗi khác giữ hộp lỗi sẵn có của Windows.</summary>
        private static void OnThreadException(object sender, System.Threading.ThreadExceptionEventArgs e)
        {
            if (Data.DbHelper.IsConnectionLost(e.Exception))
            {
                UI.Msg.Warning(Form.ActiveForm, UserError.Text(e.Exception));
                return;
            }
            UserError.WriteLog(e.Exception);
            using (var dialog = new ThreadExceptionDialog(e.Exception))
                if (dialog.ShowDialog() == DialogResult.Abort)
                    Environment.Exit(1);
        }

        /// <summary>Trình gỡ gọi (bo-cai.md §4). Không nạp bản quyền: máy đang khóa vẫn sao lưu và gỡ được.</summary>
        private static int RunBeforeUninstall()
        {
            AppSettings settings = AppSettings.Load();
            Data.KazukoConnection.Configure(settings.FbUser, settings.GetFbPassword());
            ThemeManager.Apply(BuiltInThemes.Find(settings.ThemeName));
            return UI.Dialogs.UninstallBackupDialog.RunBeforeUninstall(settings);
        }

        private static int RunDbSmoke(string[] args)
        {
            string dbPath = args[1];
            string outFile = args.Length >= 3 ? args[2] : null;
            try
            {
                string report = Data.DbSmokeTest.Run(dbPath);
                if (outFile != null) File.WriteAllText(outFile, report);
                Console.Write(report);
                return 0;
            }
            catch (Exception ex)
            {
                string msg = "SMOKE FAIL: " + ex;
                if (outFile != null) File.WriteAllText(outFile, msg);
                Console.Error.WriteLine(msg);
                return 1;
            }
        }

        private static int RenderMain(string[] args)
        {
            int w = args.Length >= 4 ? int.Parse(args[2]) : 1600;
            int h = args.Length >= 4 ? int.Parse(args[3]) : 900;
            if (args.Length >= 5)
                ThemeManager.Apply(BuiltInThemes.Find(args[4]));
            var session = new UserSession
            {
                UserId = "demo",
                UserName = "admin",
                DisplayName = "Quản trị",
                RoleText = args.Length >= 6 ? args[5] : "Quản trị viên",
                IsAdmin = true,
                DatabasePath = args.Length >= 7 ? args[6] : null
            };
            using (var form = new MainForm(session))
            {
                form.SkipConfirm = true;
                form.WindowState = FormWindowState.Normal;
                form.ShowInTaskbar = false;
                form.StartPosition = FormStartPosition.Manual;
                form.Location = new Point(-20000, -20000);
                form.Size = new Size(w, h);
                form.Show();
                form.Size = new Size(w, h);
                form.PerformLayout();
                Application.DoEvents();

                // Tuỳ chọn thêm: tabs=N mở N chức năng; menu=I chụp menu thả xuống thứ I (file .menu.png).
                for (int i = 7; i < args.Length; i++)
                {
                    if (args[i].StartsWith("tabs=", StringComparison.Ordinal))
                    {
                        form.PreviewOpenTabs(int.Parse(args[i].Substring(5)));
                        form.PerformLayout();
                        Application.DoEvents();
                    }
                    else if (args[i].StartsWith("menu=", StringComparison.Ordinal))
                    {
                        using (Bitmap mb = form.PreviewDropDown(int.Parse(args[i].Substring(5))))
                            if (mb != null)
                                mb.Save(args[1] + ".menu.png", ImageFormat.Png);
                    }
                }

                SaveSnapshot(form, args[1]);
                form.Close();
            }
            return 0;
        }

        /// <summary>
        /// --render-screen &lt;file.png&gt; &lt;id màn hình&gt; [tên theme] [đường dẫn DATA.FDB] [tùy chọn...]
        /// Dựng hộp thoại chức năng ngoài màn hình rồi chụp ra PNG (kiểm tra giao diện, không cần người bấm).
        /// Tùy chọn thêm cho dialog: "tab=N", "select=...", xem từng màn.
        /// </summary>
        private static int RenderScreen(string[] args)
        {
            if (args.Length >= 4)
                ThemeManager.Apply(BuiltInThemes.Find(args[3]));
            var session = new UserSession
            {
                UserId = "demo",
                UserName = "admin",
                DisplayName = "Quản trị",
                RoleText = "Quản trị viên",
                IsAdmin = true,
                DatabasePath = args.Length >= 5 ? args[4] : null
            };
            AppSession.Current = session;
            using (Form form = UI.Dialogs.ScreenFactory.Create(args[2], session))
            {
                if (form == null)
                {
                    Console.Error.WriteLine("Chưa có màn hình: " + args[2]);
                    return 3;
                }
                form.StartPosition = FormStartPosition.Manual;
                form.ShowInTaskbar = false;
                form.Location = new Point(-20000, -20000);
                form.Show();
                for (int i = 5; i < args.Length; i++)
                {
                    var pv = form as UI.Dialogs.IScreenPreview;
                    if (pv != null)
                        pv.Preview(args[i]);
                }
                form.PerformLayout();
                Application.DoEvents();
                SaveSnapshot(form, args[1]);
                form.Close();
            }
            return 0;
        }

        /// <summary>Lưu ảnh form ra PNG. KAZUKO_RENDER_ONSCREEN=1: chụp trên màn hình thật, thấy cả viền vẽ ở vùng khung (bo góc ô nhập).</summary>
        private static void SaveSnapshot(Form form, string path)
        {
            using (var bmp = new Bitmap(form.Width, form.Height))
            {
                if (Environment.GetEnvironmentVariable("KAZUKO_RENDER_ONSCREEN") == "1")
                    CaptureOnScreen(form, bmp);
                else
                    form.DrawToBitmap(bmp, new Rectangle(0, 0, form.Width, form.Height));
                bmp.Save(path, ImageFormat.Png);
            }
        }

        private static void CaptureOnScreen(Form form, Bitmap bmp)
        {
            form.Location = new Point(0, 0);
            form.TopMost = true;
            DateTime until = DateTime.Now.AddMilliseconds(700);
            while (DateTime.Now < until)
            {
                Application.DoEvents();
                System.Threading.Thread.Sleep(20);
            }
            using (Graphics g = Graphics.FromImage(bmp))
                g.CopyFromScreen(form.Location, Point.Empty, form.Size);
        }

        private static int RenderLogin(string[] args, AppSettings settings)
        {
            int w = args.Length >= 4 ? int.Parse(args[2]) : 1600;
            int h = args.Length >= 4 ? int.Parse(args[3]) : 900;
            if (args.Length >= 6)
                ThemeManager.Apply(BuiltInThemes.Find(args[5]));
            using (var form = new LoginForm(settings, null))
            {
                // Mở ngoài vùng màn hình để control con được tạo, rồi chụp bằng WM_PRINT.
                form.WindowState = FormWindowState.Normal;
                form.ShowInTaskbar = false;
                form.Location = new Point(-20000, -20000);
                form.Size = new Size(w, h);
                form.Show();
                form.Size = new Size(w, h);
                if (args.Length >= 5 && args[4].StartsWith("dbok=", StringComparison.Ordinal))
                    form.PreviewConnect(args[4].Substring(5));
                else if (args.Length >= 5 && args[4] == "server")
                    form.PreviewServerMode();
                else if (args.Length >= 5 && args[4] == "db")
                    form.SelectTab(1);
                else
                    form.SelectTab(0);
                form.PerformLayout();
                Application.DoEvents();
                SaveSnapshot(form, args[1]);
                form.Close();
            }
            return 0;
        }
    }
}
