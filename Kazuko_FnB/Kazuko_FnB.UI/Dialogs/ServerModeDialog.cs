using System;
using System.Configuration;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Services.ServerMode;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Controls;

namespace Kazuko_FnB.UI.Dialogs
{
    /// <summary>
    /// Quản trị ▸ Máy chủ và máy con ("admin.server", may-chu-may-con/ket-noi.md §2). Phần này bật và tắt máy
    /// chủ; danh sách máy con ở ServerModeDialog.Clients.cs.
    /// </summary>
    internal sealed partial class ServerModeDialog : ThemedDialog, IBusyForm
    {
        public const string MenuId = "admin.server";

        private readonly UserSession _session;
        private readonly ServerModeService _service = new ServerModeService();
        private readonly Label _state = new Label { AutoSize = false, UseMnemonic = false };
        private readonly Label _detail = new Label { AutoSize = false, UseMnemonic = false, Tag = "muted" };
        private readonly Label _progress = new Label { AutoSize = false, UseMnemonic = false };
        private readonly Font _stateFont;
        private readonly FlatButton _btnClose;
        private readonly FlatButton _btnSwitch;
        private volatile bool _busy;

        public bool IsBusy
        {
            get { return _busy; }
        }

        /// <summary>Ẩn với khách tới hết đợt 5: chỉ hiện ở bản Debug, khi bật trong tệp cấu hình, hoặc máy đang là máy chủ.</summary>
        internal static bool IsAvailable
        {
            get
            {
#if DEBUG
                return true;
#else
                return ServerModeStore.IsOn || ConfigurationManager.AppSettings["MayChuMayCon"] == "1";
#endif
            }
        }

        public ServerModeDialog(UserSession session)
            : base("Máy chủ và máy con", "Nhiều máy trong quán dùng chung một dữ liệu", 790, 470)
        {
            _session = session;
            _stateFont = new Font(ThemeManager.HeadingFontName, ThemeManager.BodyFontSize + 1f, FontStyle.Bold);
            _btnClose = AddButton("Đóng", null, delegate { Close(); });
            _btnSwitch = AddButton("Dùng máy này làm máy chủ", "primary", delegate { Switch(); });
            CancelButton = _btnClose;
            BuildClients(Dpi);

            float s = Dpi;
            int left = (int)(16 * s), width = ClientSize.Width - left * 2;
            _state.Font = _stateFont;
            _state.SetBounds(left, (int)(10 * s), width, (int)(30 * s));
            _detail.SetBounds(left, (int)(44 * s), width, (int)(64 * s));
            _progress.SetBounds(left, (int)(110 * s), width, (int)(24 * s));
            _grid.SetBounds(left, (int)(138 * s), width, (int)(190 * s));
            Body.Controls.AddRange(new Control[] { _state, _detail, _progress, _grid });
            ShowState();
            ApplyDialogTheme();
        }

        private void ShowState()
        {
            bool on = ServerModeStore.IsOn;
            _state.Text = on ? "Máy này đang là máy chủ" : "Máy này đang chạy một mình";
            _detail.Text = on
                ? "Tên máy: " + Environment.MachineName + "." + Environment.NewLine
                    + "Dữ liệu mở qua dịch vụ Windows, tự chạy cùng máy. Hãy đặt máy không tự ngủ và nên cắm dây mạng."
                : "Bật máy chủ để các máy khác trong mạng nội bộ dùng chung dữ liệu này. Phần mềm sẽ sao lưu trước, rồi Windows"
                    + " hỏi quyền quản trị một lần." + Environment.NewLine + "Quán chỉ có một máy thì không cần bật.";
            _btnSwitch.Text = on ? "Thôi làm máy chủ" : "Dùng máy này làm máy chủ";
            UpdateClientButtons();
            LoadClients(true);
        }

        private void Switch()
        {
            if (_busy)
                return;
            bool on = ServerModeStore.IsOn;
            if (!on && SingleInstance.IsOtherModeRunning())
            {
                Msg.Warning(this, "Hãy đóng cửa sổ " + AppBrand.Name + " còn lại (bản cảm ứng hoặc bản máy tính) rồi thử lại.");
                return;
            }
            if (!Msg.Confirm(this, on
                ? "Thôi làm máy chủ? " + (_grid.Rows.Count == 0 ? "" : _grid.Rows.Count + " máy con sẽ mất kết nối. ") + "Dữ liệu vẫn còn nguyên."
                : "Dùng máy này làm máy chủ? Trong lúc cài, tạm thời chưa bán hàng được."))
                return;

            SetBusy(true, "");
            Task.Run(delegate { return on ? _service.TurnOff(_session, Report) : _service.TurnOn(_session, Report); })
                .ContinueWith(Finish, TaskScheduler.FromCurrentSynchronizationContext());
        }

        private void Report(string text)
        {
            BeginInvoke((Action)delegate { _progress.Text = text; });
        }

        private void Finish(Task<ServerModeResult> task)
        {
            SetBusy(false, "");
            ShowState();
            if (task.IsFaulted)
                Msg.Error(this, UserError.Text(task.Exception));
            else if (task.Result.Success)
                Msg.Info(this, task.Result.Message);
            else if (task.Result.Cancelled)
                Msg.Warning(this, task.Result.Message);
            else
                Msg.Error(this, task.Result.Message);
        }

        private void SetBusy(bool busy, string text)
        {
            _busy = busy;
            UseWaitCursor = busy;
            _btnClose.Enabled = !busy;
            _btnSwitch.Enabled = !busy;
            _progress.Text = text;
            UpdateClientButtons();
        }

        protected override void ApplyDialogTheme()
        {
            base.ApplyDialogTheme();
            ThemeApplier.ApplyGrid(_grid, ThemeManager.Current);
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (_busy && e.CloseReason == CloseReason.UserClosing)
            {
                e.Cancel = true;
                return;
            }
            base.OnFormClosing(e);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _stateFont.Dispose();
                _refresh.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
