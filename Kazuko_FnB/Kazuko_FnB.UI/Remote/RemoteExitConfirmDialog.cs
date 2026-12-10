using System;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.UI.Controls;
using Kazuko_FnB.UI.Dialogs;

namespace Kazuko_FnB.UI
{
    /// <summary>Lựa chọn khi đóng cửa sổ chính trong lúc server order từ xa đang chạy.</summary>
    internal enum RemoteExitChoice
    {
        Cancel = 0,
        MinimizeToTray = 1,
        Exit = 2
    }

    /// <summary>
    /// Hộp xác nhận 3 lựa chọn theo theme khi đóng app lúc server order từ xa đang bật (ky-thuat-va-mang.md §1):
    /// "Đang bật order từ xa. Thu xuống khay để điện thoại vẫn order được?" [Thu xuống khay] [Thoát hẳn] [Hủy].
    /// </summary>
    internal sealed class RemoteExitConfirmDialog : ThemedDialog
    {
        public const string PromptMessage = "Đang bật order từ xa. Thu xuống khay để điện thoại vẫn order được?";

        private readonly Label _lblMessage = new Label
        {
            Dock = DockStyle.Fill,
            AutoSize = false,
            UseMnemonic = false,
            TextAlign = ContentAlignment.MiddleLeft
        };
        private readonly Font _msgFont;

        public RemoteExitChoice Choice { get; private set; }

        public RemoteExitConfirmDialog()
            : base("Thoát", "Order từ xa đang hoạt động", 460, 155)
        {
            Choice = RemoteExitChoice.Cancel;
            _msgFont = RemoteOrderUi.Font(10f, false);
            _lblMessage.Font = _msgFont;
            _lblMessage.Text = PromptMessage;
            Body.Controls.Add(_lblMessage);
            FitBody(460, 72);

            // Thêm nút từ phải sang trái để hiển thị: [Thu xuống khay] [Thoát hẳn] [Hủy].
            FlatButton btnCancel = AddButton("Hủy", null, delegate
            {
                Choice = RemoteExitChoice.Cancel;
                DialogResult = DialogResult.Cancel;
                Close();
            });
            AddButton("Thoát hẳn", "danger", delegate
            {
                Choice = RemoteExitChoice.Exit;
                DialogResult = DialogResult.Yes;
                Close();
            });
            FlatButton btnTray = AddButton("Thu xuống khay", "primary", delegate
            {
                Choice = RemoteExitChoice.MinimizeToTray;
                DialogResult = DialogResult.OK;
                Close();
            });

            AcceptButton = btnTray;
            CancelButton = btnCancel;
        }

        public static RemoteExitChoice ShowPrompt(IWin32Window owner)
        {
            using (var dlg = new RemoteExitConfirmDialog())
            {
                if (owner != null)
                    dlg.ShowDialog(owner);
                else
                    dlg.ShowDialog();
                return dlg.Choice;
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
                _msgFont.Dispose();
            base.Dispose(disposing);
        }
    }
}
