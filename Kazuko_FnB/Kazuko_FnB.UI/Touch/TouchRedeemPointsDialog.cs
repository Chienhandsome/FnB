using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Services;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Dialogs;

namespace Kazuko_FnB.UI.Touch
{
    /// <summary>Kết quả hộp trừ điểm tích lũy cảm ứng.</summary>
    internal sealed class TouchRedeemPointsResult
    {
        public decimal UsedPoints { get; set; }
        public decimal UsedMoney { get; set; }
    }

    /// <summary>
    /// Hộp "TRỪ TÍCH LŨY" bản POS cảm ứng (khach-hang-tru-diem.md §4, §5, bố cục goc-tru-diem.jpg):
    /// tiêu đề, tên khách (bỏ tên thừa của bản gốc theo §5), Điểm tích lũy, Quy đổi giá trị,
    /// Điểm sử dụng (tối đa 2 số lẻ) ↔ Giá trị sử dụng, bàn phím số tích hợp và SỬ DỤNG HẾT / CHẤP NHẬN / HỦY BỎ.
    /// Phần đồng bộ 2 chiều, bàn phím số và kiểm tra nằm ở TouchRedeemPointsDialog.Actions.cs.
    /// </summary>
    internal sealed partial class TouchRedeemPointsDialog : BaseForm, IScreenPreview
    {
        internal static Func<string, decimal, decimal, decimal, TouchRedeemPointsResult> PromptOverrideForTest { get; set; }

        private readonly decimal _availablePoints;
        private readonly decimal _netDue;
        private readonly decimal _pointRate;
        private readonly bool _built;

        private decimal _usedPoints;
        private decimal _usedMoney;
        private bool _syncing;
        private bool _activePoints = true;
        private bool _replaceOnNext = true;

        private readonly Panel _header = new Panel();
        private readonly Label _lblTitle = new Label { Text = "TRỪ TÍCH LŨY" };
        private readonly Label _lblCustomer = new Label();

        private readonly Label _lblAvailPointsCap = new Label { Text = "ĐIỂM TÍCH LŨY:" };
        private readonly Label _lblAvailPointsVal = new Label();
        private readonly Label _lblAvailMoneyCap = new Label { Text = "QUY ĐỔI GIÁ TRỊ" };
        private readonly Label _lblAvailMoneyVal = new Label();
        private readonly Label _lblUsePointsCap = new Label { Text = "ĐIỂM SỬ DỤNG" };
        private readonly TextBox _txtUsePoints = new TextBox { TextAlign = HorizontalAlignment.Right, MaxLength = 15 };
        private readonly Label _lblUseMoneyCap = new Label { Text = "GIÁ TRỊ SỬ DỤNG" };
        private readonly TextBox _txtUseMoney = new TextBox { TextAlign = HorizontalAlignment.Right, MaxLength = 15 };
        private readonly Label _lblError = new Label();

        private readonly Panel _keypadPanel = new Panel();
        private readonly Dictionary<string, TouchButton> _keyMap = new Dictionary<string, TouchButton>(StringComparer.Ordinal);
        private readonly List<TouchButton> _keypadButtons = new List<TouchButton>();
        private TouchButton _btnDot;

        private readonly TouchButton _btnUseAll = new TouchButton { Text = "SỬ DỤNG HẾT" };
        private readonly TouchButton _btnAccept = new TouchButton { Text = "CHẤP NHẬN" };
        private readonly TouchButton _btnCancel = new TouchButton { Text = "HỦY BỎ" };

        private readonly Font _titleFont;
        private readonly Font _customerFont;
        private readonly Font _capFont;
        private readonly Font _valFont;
        private readonly Font _keyFont;
        private readonly Font _btnFont;
        private readonly Font _errorFont;

        public decimal UsedPoints { get { return _usedPoints; } }
        public decimal UsedMoney { get { return _usedMoney; } }

        internal bool SuppressPopup { get; set; }
        internal string LastWarningForTest { get; private set; }
        internal Label CustomerLabelForTest { get { return _lblCustomer; } }
        internal Label AvailPointsLabelForTest { get { return _lblAvailPointsVal; } }
        internal Label AvailMoneyLabelForTest { get { return _lblAvailMoneyVal; } }
        internal TextBox UsePointsBoxForTest { get { return _txtUsePoints; } }
        internal TextBox UseMoneyBoxForTest { get { return _txtUseMoney; } }
        internal Label ErrorLabelForTest { get { return _lblError; } }
        internal TouchButton UseAllButtonForTest { get { return _btnUseAll; } }
        internal TouchButton AcceptButtonForTest { get { return _btnAccept; } }
        internal TouchButton CancelButtonForTest { get { return _btnCancel; } }
        internal TouchButton KeyForTest(string k) { TouchButton b; return k != null && _keyMap.TryGetValue(k, out b) ? b : null; }

        public TouchRedeemPointsDialog(
            string customerName,
            decimal availablePoints,
            decimal netDue,
            decimal pointRate,
            decimal initialUsedMoney = 0m)
        {
            _availablePoints = Math.Max(0m, availablePoints);
            _netDue = Math.Max(0m, netDue);
            _pointRate = pointRate;

            Text = "TRỪ TÍCH LŨY";
            FormBorderStyle = FormBorderStyle.None;
            WindowState = FormWindowState.Maximized;
            StartPosition = FormStartPosition.Manual;
            DoubleBuffered = true;
            KeyPreview = true;
            BackColor = TouchPalette.PayBackground;

            _titleFont = TouchPalette.CreateHeadingFont(2.5f, FontStyle.Bold);
            _customerFont = TouchPalette.CreateHeadingFont(4f, FontStyle.Bold);
            _capFont = TouchPalette.CreateHeadingFont(2f, FontStyle.Bold);
            _valFont = TouchPalette.CreateHeadingFont(4f, FontStyle.Bold);
            _keyFont = TouchPalette.CreateHeadingFont(6f, FontStyle.Bold);
            _btnFont = TouchPalette.CreateHeadingFont(2f, FontStyle.Bold);
            _errorFont = TouchPalette.CreateBodyFont(0.5f, FontStyle.Bold);

            BuildControls(customerName ?? "");
            InitValues(initialUsedMoney);
            _built = true;
            PerformLayout();
        }

        public static TouchRedeemPointsResult Ask(
            IWin32Window owner,
            string customerName,
            decimal availablePoints,
            decimal netDue,
            decimal pointRate,
            decimal initialUsedMoney,
            bool suppressPopup = false)
        {
            if (PromptOverrideForTest != null)
                return PromptOverrideForTest(customerName, availablePoints, netDue, pointRate);
            if (suppressPopup)
                return null;
            using (var dlg = new TouchRedeemPointsDialog(customerName, availablePoints, netDue, pointRate, initialUsedMoney))
            {
                if (dlg.ShowDialog(owner) != DialogResult.OK)
                    return null;
                return new TouchRedeemPointsResult
                {
                    UsedPoints = dlg.UsedPoints,
                    UsedMoney = dlg.UsedMoney
                };
            }
        }

        public static TouchRedeemPointsDialog CreateForPreview()
        {
            var dlg = new TouchRedeemPointsDialog("KHÁCH THỬ ĐIỂM", 50m, 20000m, 1000m, 0m);
            dlg.SuppressPopup = true;
            dlg.WindowState = FormWindowState.Normal;
            dlg.Size = new Size(1366, 768);
            return dlg;
        }

        public void Preview(string option)
        {
            Size sz;
            if (TouchModeRunner.ParsePreviewSize(option, out sz))
            {
                WindowState = FormWindowState.Normal;
                Size = sz;
                PerformLayout();
            }
        }

        private void BuildControls(string customerName)
        {
            _header.BackColor = TouchPalette.PayHeaderBack;
            _lblTitle.Font = _titleFont;
            _lblTitle.ForeColor = TouchPalette.TextLight;
            _lblTitle.BackColor = TouchPalette.PayHeaderBack;
            _lblTitle.TextAlign = ContentAlignment.MiddleCenter;
            _header.Controls.Add(_lblTitle);

            // §5: chỉ hiện "KHÁCH HÀNG: <tên khách>", bỏ tên thừa của bản gốc.
            _lblCustomer.Text = "KHÁCH HÀNG: " + customerName;
            _lblCustomer.Font = _customerFont;
            _lblCustomer.ForeColor = TouchPalette.LoginErrorFore;
            _lblCustomer.BackColor = TouchPalette.PayBackground;
            _lblCustomer.TextAlign = ContentAlignment.MiddleLeft;
            _lblCustomer.AutoEllipsis = true;

            foreach (Label cap in new[] { _lblAvailPointsCap, _lblAvailMoneyCap, _lblUsePointsCap, _lblUseMoneyCap })
            {
                cap.Font = _capFont;
                cap.ForeColor = TouchPalette.TextLight;
                cap.BackColor = TouchPalette.PayBackground;
                cap.TextAlign = ContentAlignment.MiddleLeft;
                Controls.Add(cap);
            }

            foreach (Label ro in new[] { _lblAvailPointsVal, _lblAvailMoneyVal })
            {
                ro.Font = _valFont;
                ro.ForeColor = TouchPalette.TextDark;
                ro.BackColor = TouchPalette.ReadOnlySurface;
                ro.TextAlign = ContentAlignment.MiddleRight;
                ro.Padding = new Padding(8, 0, 12, 0);
                Controls.Add(ro);
            }

            SetupInputBox(_txtUsePoints, true);
            SetupInputBox(_txtUseMoney, false);

            _lblError.Font = _errorFont;
            _lblError.ForeColor = TouchPalette.LoginErrorFore;
            _lblError.BackColor = TouchPalette.PayBackground;
            _lblError.TextAlign = ContentAlignment.MiddleLeft;
            _lblError.AutoEllipsis = true;

            _keypadPanel.BackColor = TouchPalette.PayBackground;
            string[] keys = { "1", "2", "3", "⌫", "4", "5", "6", "C", "7", "8", "9", ".", "0", "000" };
            for (int i = 0; i < keys.Length; i++)
            {
                string k = keys[i];
                var btn = new TouchButton
                {
                    Text = k,
                    Font = _keyFont,
                    FillColor = (k == "⌫" || k == "C") ? TouchPalette.PayBackspaceBack : TouchPalette.NumpadKeyBack,
                    ForeColor = TouchPalette.TextLight,
                    PreventFocus = true
                };
                string captured = k;
                btn.Click += delegate { PressKeypadKey(captured); };
                if (k == ".")
                    _btnDot = btn;
                _keyMap[k] = btn;
                _keypadButtons.Add(btn);
                _keypadPanel.Controls.Add(btn);
            }

            SetupActionBtn(_btnUseAll, TouchPalette.PayClosePrintBack);
            _btnUseAll.Click += delegate { UseAll(); };

            SetupActionBtn(_btnAccept, TouchPalette.PayDenomBack);
            _btnAccept.Click += delegate { AcceptPoints(); };

            SetupActionBtn(_btnCancel, TouchPalette.PayCancelBack);
            _btnCancel.Click += delegate { DialogResult = DialogResult.Cancel; Close(); };

            Controls.AddRange(new Control[]
            {
                _header, _lblCustomer, _txtUsePoints, _txtUseMoney, _lblError,
                _keypadPanel, _btnUseAll, _btnAccept, _btnCancel
            });
        }

        private void SetupActionBtn(TouchButton btn, Color fill)
        {
            btn.Font = _btnFont;
            btn.FillColor = fill;
            btn.ForeColor = TouchPalette.TextLight;
        }

        protected override void OnLayout(LayoutEventArgs levent)
        {
            base.OnLayout(levent);
            int w = ClientSize.Width;
            int h = ClientSize.Height;
            if (!_built || w < 500 || h < 420)
                return;

            float s = DeviceDpi / 96f;
            int pad = Math.Max(10, (int)(14 * s));
            int gap = Math.Max(6, (int)(8 * s));
            int innerW = w - pad * 2;

            int headerH = Math.Max(38, Math.Min((int)(46 * s), h * 6 / 100));
            _header.SetBounds(pad, pad, innerW, headerH);
            _lblTitle.SetBounds(pad, 0, Math.Max(80, innerW - pad * 2), headerH);

            int custY = _header.Bottom + gap;
            int custH = Math.Max(34, (int)(40 * s));
            _lblCustomer.SetBounds(pad, custY, innerW, custH);

            int rowY = custY + custH + gap;
            int rowH = Math.Max(36, Math.Min((int)(46 * s), h * 6 / 100));
            int valW = Math.Max((int)(220 * s), innerW * 24 / 100);
            int capW = Math.Max(180, innerW - valW - gap);
            int valX = pad + innerW - valW;

            Label[] caps = { _lblAvailPointsCap, _lblAvailMoneyCap, _lblUsePointsCap, _lblUseMoneyCap };
            Control[] vals = { _lblAvailPointsVal, _lblAvailMoneyVal, _txtUsePoints, _txtUseMoney };
            for (int i = 0; i < 4; i++)
            {
                int y = rowY + i * (rowH + gap);
                caps[i].SetBounds(pad, y, capW, rowH);
                vals[i].SetBounds(valX, y, valW, rowH);
            }

            int errY = rowY + 4 * (rowH + gap);
            int errH = Math.Max(22, (int)(26 * s));
            _lblError.SetBounds(pad, errY, innerW, errH);

            int bottomH = Math.Max(50, Math.Min((int)(62 * s), h * 8 / 100));
            int bottomY = h - pad - bottomH;
            int btnW = Math.Max((int)(160 * s), innerW * 16 / 100);
            _btnUseAll.SetBounds(pad, bottomY, btnW, bottomH);
            _btnCancel.SetBounds(w - pad - btnW, bottomY, btnW, bottomH);
            _btnAccept.SetBounds(_btnCancel.Left - gap - btnW, bottomY, btnW, bottomH);

            int kpTop = errY + errH + gap;
            int kpH = Math.Max(150, bottomY - gap - kpTop);
            int kpW = Math.Min(innerW, Math.Max((int)(440 * s), innerW * 42 / 100));
            _keypadPanel.SetBounds(pad + (innerW - kpW) / 2, kpTop, kpW, kpH);
            LayoutKeypad(kpW, kpH, gap);
        }

        private void LayoutKeypad(int kw, int kh, int gap)
        {
            float cw = (kw - gap * 3) / 4f;
            float rh = (kh - gap * 3) / 4f;
            for (int r = 0; r < 3; r++)
            {
                int y1 = (int)Math.Round(r * (rh + gap));
                int y2 = (int)Math.Round(r * (rh + gap) + rh);
                int bh = Math.Max(28, y2 - y1);
                for (int c = 0; c < 4; c++)
                {
                    int x1 = (int)Math.Round(c * (cw + gap));
                    int x2 = c == 3 ? kw : (int)Math.Round(c * (cw + gap) + cw);
                    _keypadButtons[r * 4 + c].SetBounds(x1, y1, Math.Max(24, x2 - x1), bh);
                }
            }
            int r3Y = (int)Math.Round(3 * (rh + gap));
            int r3H = Math.Max(28, kh - r3Y);
            int half = (kw - gap) / 2;
            _keypadButtons[12].SetBounds(0, r3Y, half, r3H);
            _keypadButtons[13].SetBounds(half + gap, r3Y, kw - half - gap, r3H);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _titleFont.Dispose();
                _customerFont.Dispose();
                _capFont.Dispose();
                _valFont.Dispose();
                _keyFont.Dispose();
                _btnFont.Dispose();
                _errorFont.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
