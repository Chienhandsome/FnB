using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using Kazuko_FnB.Data;
using Kazuko_FnB.Services.ServerMode;
using Kazuko_FnB.UI.Dialogs;

namespace Kazuko_FnB.UI
{
    /// <summary>Trang "Cơ sở dữ liệu" khi máy này là máy con (may-chu-may-con/ket-noi.md §3).</summary>
    internal sealed partial class LoginForm
    {
        private bool ServerChosen
        {
            get { return _rbServer.Checked; }
        }

        /// <summary>Đổi giữa "Máy này" và "Nối tới máy chủ".</summary>
        private void OnConnectionModeChanged()
        {
            bool server = ServerChosen;
            _lblHost.Visible = _host.Visible = _lblPort.Visible = _port.Visible = false;
            foreach (Control c in new Control[] { _dbPath, _lblFbUser, _fbUser, _lblFbPass, _fbPass, _btnCreate, _btnPick })
                c.Visible = !server;
            // Firebird embedded bỏ qua tài khoản/mật khẩu nên khóa chỉ đọc.
            _fbUser.ReadOnly = _fbPass.ReadOnly = true;
            _btnConnect.Text = server ? "GHÉP VỚI MÁY CHỦ" : "KẾT NỐI";
            ServerLink link = KazukoConnection.Link;
            if (!server)
                SetDbStatus("", StatusKind.Info);
            else if (link == null)
                SetDbStatus("Máy này chưa ghép với máy chủ nào.", StatusKind.Info);
            else
                SetDbStatus("Đã ghép với máy chủ " + link.MachineName + ".", StatusKind.Success);
            LayoutAll();
        }

        private void JoinServer()
        {
            using (var dlg = new JoinServerDialog())
                if (dlg.ShowDialog(this) != DialogResult.OK)
                    return;
            _settings.UseServer = true;
            try
            {
                _settings.Save();
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                // Đăng nhập xong sẽ lưu lại lần nữa.
            }
            OnConnectionModeChanged();
        }

        /// <summary>Đường dẫn để đăng nhập; null khi chưa vào được (đã hiện câu báo).</summary>
        private string FindLoginDatabase()
        {
            string db;
            if (ServerChosen)
            {
                string error;
                Cursor = Cursors.WaitCursor;
                try
                {
                    error = ClientGate.Prepare(out db);
                }
                finally
                {
                    Cursor = Cursors.Default;
                }
                if (error == null)
                    return db;
                if (KazukoConnection.Link == null)
                {
                    SelectTab(1);
                    SetDbStatus(error, StatusKind.Error);
                }
                else
                    ShowError(error);
                return null;
            }
            db = _dbPath.Text.Trim();
            if (db.Length > 0 && File.Exists(db))
                return db;
            SelectTab(1);
            SetDbStatus("Chưa có tệp dữ liệu. Chọn hoặc tạo dữ liệu trước khi đăng nhập.", StatusKind.Error);
            return null;
        }

        /// <summary>Kết nối, dòng trạng thái và một nút ghép; các ô của tệp trên máy này ẩn đi.</summary>
        private void LayoutServerPage(int top, int width, float s)
        {
            _dbStatus.SetBounds(0, top, width, (int)(72 * s));
            _btnConnect.SetBounds(0, top + (int)(80 * s), width, (int)(42 * s));
        }
    }
}
