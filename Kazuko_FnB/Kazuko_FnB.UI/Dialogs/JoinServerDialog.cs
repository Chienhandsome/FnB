using System;
using System.Collections.Generic;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services.ServerMode;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Controls;
using Kazuko_FnB.UI.Printing;

namespace Kazuko_FnB.UI.Dialogs
{
    /// <summary>Máy con: nhập địa chỉ và mã ghép, bấm "Kiểm tra và ghép", xem từng dòng Đạt hoặc Lỗi.</summary>
    internal sealed class JoinServerDialog : ThemedDialog, IBusyForm, IScreenPreview
    {
        private readonly InputBox _address = new InputBox { Placeholder = "Ví dụ 192.168.1.10" };
        private readonly InputBox _code = new InputBox { Placeholder = "6 số" };
        private readonly TableLayoutPanel _checks = new TableLayoutPanel { ColumnCount = 2, AutoScroll = true };
        private readonly FlatButton _btnClose;
        private readonly FlatButton _btnPair;
        private volatile bool _busy;
        private bool _paired;

        public bool IsBusy
        {
            get { return _busy; }
        }

        public JoinServerDialog()
            : base("Ghép với máy chủ", "Trên máy chủ bấm Thêm máy con để lấy địa chỉ và mã", 580, 420)
        {
            _btnClose = AddButton("Đóng", null, delegate { Close(); });
            _btnPair = AddButton("Kiểm tra và ghép", "primary", delegate { Pair(); });
            CancelButton = _btnClose;
            AcceptButton = _btnPair;

            float s = Dpi;
            int left = (int)(16 * s), gap = (int)(12 * s), width = ClientSize.Width - left * 2;
            int codeW = (int)(150 * s), addressW = width - codeW - gap, top = (int)(8 * s);
            AddLabel("Địa chỉ máy chủ", left, top, addressW);
            AddLabel("Mã ghép", left + addressW + gap, top, codeW);
            top += (int)(24 * s);
            _address.SetBounds(left, top, addressW, (int)(38 * s));
            _code.SetBounds(left + addressW + gap, top, codeW, (int)(38 * s));
            _code.Inner.MaxLength = 7; // cho phép dán kèm một dấu cách
            top += (int)(50 * s);
            _checks.SetBounds(left, top, width, (int)(226 * s));
            _checks.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 150 * s));
            _checks.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            Body.Controls.AddRange(new Control[] { _address, _code, _checks });

            ServerLink link = KazukoConnection.Link;
            if (link != null)
                _address.Text = link.Address;
            Shown += delegate { (_address.Text.Length == 0 ? _address : _code).Focus(); };
            ApplyDialogTheme();
        }

        private void AddLabel(string text, int x, int y, int width)
        {
            Body.Controls.Add(new Label
            {
                Text = text,
                AutoSize = false,
                TextAlign = ContentAlignment.MiddleLeft,
                Bounds = new Rectangle(x, y, width, (int)(22 * Dpi))
            });
        }

        private void Pair()
        {
            if (_busy)
                return;
            string address = _address.Text, code = _code.Text;
            ClearChecks();
            SetBusy(true);
            Task.Run(delegate
            {
                IList<string> printers = KitchenPrintCoordinator.LoadInstalledPrinters();
                return new PairingClient(c => BeginInvoke((Action)delegate { ShowCheck(c); })).Run(address, code, printers);
            }).ContinueWith(Finish, TaskScheduler.FromCurrentSynchronizationContext());
        }

        private void Finish(Task<bool> task)
        {
            SetBusy(false);
            if (task.IsFaulted)
            {
                Msg.Error(this, UserError.Text(task.Exception));
                return;
            }
            if (!task.Result)
                return;
            _paired = true;
            ShowCheck(new PairingCheck { State = PairingCheckState.Passed, Name = "Ghép máy", Detail = "Xong. Bấm Đóng rồi đăng nhập như bình thường." });
            _btnPair.Enabled = _address.Enabled = _code.Enabled = false;
            _btnClose.Focus();
        }

        private void ClearChecks()
        {
            while (_checks.Controls.Count > 0)
                _checks.Controls[0].Dispose();
            _checks.RowStyles.Clear();
            _checks.RowCount = 0;
        }

        private void ShowCheck(PairingCheck check)
        {
            ThemeTokens t = ThemeManager.Current;
            int row = _checks.RowCount++;
            string mark = check.State == PairingCheckState.Passed ? "Đạt" : check.State == PairingCheckState.Failed ? "Lỗi" : "Chú ý";
            Color color = check.State == PairingCheckState.Passed ? t.Success
                : check.State == PairingCheckState.Failed ? t.Danger : t.Warning;
            int detailW = _checks.Width - (int)(172 * Dpi);
            _checks.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            _checks.Controls.Add(CheckLabel(check.Name, t.Text, (int)(146 * Dpi)), 0, row);
            _checks.Controls.Add(CheckLabel(mark + ". " + check.Detail, color, detailW), 1, row);
        }

        private Label CheckLabel(string text, Color color, int maxWidth)
        {
            return new Label
            {
                Text = text,
                ForeColor = color,
                AutoSize = true,
                UseMnemonic = false,
                MaximumSize = new Size(maxWidth, 0),
                Margin = new Padding(0, (int)(3 * Dpi), 0, (int)(3 * Dpi))
            };
        }

        private void SetBusy(bool busy)
        {
            _busy = busy;
            UseWaitCursor = busy;
            _btnClose.Enabled = _btnPair.Enabled = !busy;
        }

        public void Preview(string option)
        {
            if (option != "checks=1")
                return;
            _address.Text = "192.168.1.10";
            _code.Text = "482913";
            ShowCheck(new PairingCheck { State = PairingCheckState.Passed, Name = "Thấy máy chủ", Detail = "QUAY-1 (192.168.1.10)" });
            ShowCheck(new PairingCheck { State = PairingCheckState.Passed, Name = "Cùng phiên bản", Detail = "1.1.2" });
            ShowCheck(new PairingCheck { State = PairingCheckState.Warning, Name = "Máy in bếp", Detail = "Máy này chưa có: BEP-NONG. Hãy cài máy in đúng tên này để in bếp được." });
            ShowCheck(new PairingCheck { State = PairingCheckState.Failed, Name = "Mã ghép", Detail = "Sai mã ghép. Hãy nhập lại đúng 6 số đang hiện trên máy chủ." });
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (_busy && e.CloseReason == CloseReason.UserClosing)
            {
                e.Cancel = true;
                return;
            }
            DialogResult = _paired ? DialogResult.OK : DialogResult.Cancel;
            base.OnFormClosing(e);
        }
    }
}
