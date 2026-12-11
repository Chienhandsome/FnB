using System;
using System.IO;
using System.Text;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Infrastructure;
using Kazuko_FnB.Services;

namespace Kazuko_FnB.UI
{
    /// <summary>Phần giao diện chung của bản quyền: nạp nguồn cho LicenseGate, câu báo, đọc file mã.</summary>
    internal static class LicenseUi
    {
        private static string _machineCode;
        private static DateTime _cachedDay;
        private static DateTime _installDate;
        private static DateTime _today;

        public static void Configure()
        {
            LicenseGate.Configure(
                () => string.IsNullOrEmpty(_machineCode) ? _machineCode = MachineCode.Get() : _machineCode,
                LicenseStore.Load,
                LicenseStore.Save,
                () => { Refresh(); return _installDate; },
                () => { Refresh(); return _today; });
        }

        /// <summary>Thanh trạng thái hỏi mỗi giây: chỉ đọc file/registry một lần mỗi ngày.</summary>
        private static void Refresh()
        {
            if (_cachedDay == DateTime.Today)
                return;
            _installDate = InstallDate.GetOrCreate();
            _today = InstallDate.Today();
            _cachedDay = DateTime.Today;
        }

        /// <summary>Cho các màn ghi thẳng xuống repository: hết hạn thì báo và trả true.</summary>
        public static bool BlocksNew(IWin32Window owner)
        {
            if (!LicenseGate.IsBlocked)
                return false;
            Msg.Warning(owner, LicenseGate.BlockedMessage);
            return true;
        }

        /// <summary>Kích hoạt và báo kết quả. Trả true khi thành công.</summary>
        public static bool Activate(IWin32Window owner, string code)
        {
            if ((code ?? "").Trim().Length == 0)
            {
                Msg.Warning(owner, "Mời bạn nhập mã đăng ký");
                return false;
            }
            switch (LicenseGate.Activate(code))
            {
                case LicenseStatus.Valid:
                    Msg.Info(owner, "Đăng ký bản quyền thành công.");
                    return true;
                case LicenseStatus.OtherMachine:
                    Msg.Warning(owner, "Mã đăng ký này cấp cho máy khác.");
                    return false;
                case LicenseStatus.SaveFailed:
                    Msg.Error(owner, "Không lưu được mã đăng ký. Hãy chạy phần mềm bằng quyền quản trị rồi thử lại.");
                    return false;
                default:
                    Msg.Warning(owner, "Mã đăng ký không đúng.");
                    return false;
            }
        }

        /// <summary>Chọn file .key/.txt; null = bỏ qua hoặc không đọc được.</summary>
        public static string PickCodeFile(IWin32Window owner)
        {
            using (var open = new OpenFileDialog { Filter = "Mã đăng ký (*.key;*.txt)|*.key;*.txt" })
            {
                if (open.ShowDialog(owner) != DialogResult.OK)
                    return null;
                try
                {
                    if (new FileInfo(open.FileName).Length <= 8192)
                        return File.ReadAllText(open.FileName, Encoding.UTF8).Trim();
                    Msg.Warning(owner, "Mã đăng ký không đúng.");
                }
                catch (IOException ex)
                {
                    Msg.Error(owner, "Không đọc được file: " + ex.Message);
                }
                catch (UnauthorizedAccessException ex)
                {
                    Msg.Error(owner, "Không đọc được file: " + ex.Message);
                }
                return null;
            }
        }
    }
}
