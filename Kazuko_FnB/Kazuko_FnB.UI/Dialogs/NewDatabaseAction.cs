using System;
using System.Windows.Forms;
using Kazuko_FnB.Services;

namespace Kazuko_FnB.UI.Dialogs
{
    /// <summary>Thông tin hộp thông báo đã phát sinh (dùng cho selftest xác nhận chữ/tiêu đề/nút).</summary>
    internal sealed class DatabasePopupInfo
    {
        public string Title { get; set; }
        public string Message { get; set; }
        public MessageBoxButtons Buttons { get; set; }
        public MessageBoxIcon Icon { get; set; }
        public bool IsError { get; set; }
    }

    /// <summary>
    /// Hành động cho mục menu Hệ thống ▸ Cơ sở dữ liệu... ▸ Tạo mới cơ sở dữ liệu ("sys.db.new").
    /// Mở hộp Save As (*.fdb, thư mục ban đầu C:\Users\Public), tạo CSDL mới từ TEMPLATE.FDB,
    /// báo 3 dòng thông báo chuẩn và không tự chuyển kết nối.
    /// </summary>
    internal static class NewDatabaseAction
    {
        /// <summary>Delegate thay hộp SaveFileDialog trong selftest (trả null/rỗng = Hủy).</summary>
        internal static Func<string> PickSavePathForTest { get; set; }

        /// <summary>Bật trong selftest để không bật MessageBox thật.</summary>
        internal static bool SuppressPopupForTest { get; set; }

        /// <summary>Thông tin hộp thông báo gần nhất để selftest đối chiếu.</summary>
        internal static DatabasePopupInfo LastPopupForTest { get; private set; }

        internal static SaveFileDialog CreateSaveDialog()
        {
            var dlg = new SaveFileDialog
            {
                Filter = DatabaseMaintenanceService.DatabaseFileFilter,
                DefaultExt = "fdb",
                AddExtension = true,
                OverwritePrompt = false
            };
            string initialDir = DatabaseMaintenanceService.ResolveInitialDirectory(
                DatabaseMaintenanceService.NewDatabaseInitialDirectory);
            if (!string.IsNullOrEmpty(initialDir))
                dlg.InitialDirectory = initialDir;
            return dlg;
        }

        internal static DatabaseOperationResult Execute(IWin32Window owner)
        {
            return Execute(owner, new DatabaseMaintenanceService());
        }

        internal static DatabaseOperationResult Execute(IWin32Window owner, DatabaseMaintenanceService service)
        {
            LastPopupForTest = null;
            string pickedPath;
            if (PickSavePathForTest != null)
            {
                pickedPath = PickSavePathForTest();
            }
            else
            {
                using (SaveFileDialog dlg = CreateSaveDialog())
                {
                    if (dlg.ShowDialog(owner) != DialogResult.OK)
                        return null;
                    pickedPath = dlg.FileName;
                }
            }

            if (string.IsNullOrWhiteSpace(pickedPath))
                return null;

            DatabaseOperationResult result = (service ?? new DatabaseMaintenanceService()).CreateNewDatabase(pickedPath);
            if (result.Success)
            {
                LastPopupForTest = new DatabasePopupInfo
                {
                    Title = "Thông báo",
                    Message = result.Message,
                    Buttons = MessageBoxButtons.OK,
                    Icon = MessageBoxIcon.Information,
                    IsError = false
                };
                if (!SuppressPopupForTest)
                    Msg.Info(owner, result.Message);
            }
            else
            {
                LastPopupForTest = new DatabasePopupInfo
                {
                    Title = "Lỗi",
                    Message = result.Message,
                    Buttons = MessageBoxButtons.OK,
                    Icon = MessageBoxIcon.Error,
                    IsError = true
                };
                if (!SuppressPopupForTest)
                    Msg.Error(owner, result.Message);
            }
            return result;
        }
    }
}
