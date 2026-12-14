using System.Windows.Forms;

namespace Kazuko_FnB.UI.Dialogs
{
    /// <summary>
    /// Hộp nhận chuỗi QR CCCD từ máy quét 2D giả lập bàn phím (quet-cccd-nhan-vien.md §1):
    /// một ô nhận chuỗi, máy quét gõ chuỗi + Enter thì nhận cả chuỗi (không xử lý từng phím).
    /// Chuỗi chỉ trả cho hộp nhân viên, không ghi log.
    /// </summary>
    internal sealed class IdCardScanDialog : ThemedDialog
    {
        private readonly TextBox _input = new TextBox { MaxLength = 1000 };

        public string ScannedText { get; private set; }

        public IdCardScanDialog()
            : base("QUÉT CCCD", "Đưa mã QR trên CCCD vào máy quét (hoặc dán chuỗi rồi bấm Enter)", 460, 70)
        {
            FitBody(460, 70);
            Body.AutoScroll = false;
            float s = Dpi;
            _input.SetBounds((int)(14 * s), (int)(20 * s), (int)(432 * s), (int)(26 * s));
            Body.Controls.Add(_input);
            AddButton("Đóng", null, delegate { Close(); });
            AddButton("Nhận", "primary", delegate { Accept(); });
            Shown += delegate { _input.Focus(); };
            ApplyDialogTheme();
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == Keys.Enter)
            {
                Accept();
                return true;
            }
            if (keyData == Keys.Escape)
            {
                Close();
                return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        private void Accept()
        {
            ScannedText = _input.Text ?? "";
            DialogResult = DialogResult.OK;
            Close();
        }
    }
}
