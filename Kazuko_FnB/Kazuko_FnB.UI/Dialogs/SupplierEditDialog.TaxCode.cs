using System;
using System.Drawing;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Kazuko_FnB.Services;
using Kazuko_FnB.Theme;

namespace Kazuko_FnB.UI.Dialogs
{
    /// <summary>
    /// Ô "Mã số thuế" và tra tự động theo API VietQR (docs/specs/mst-nha-cung-cap.md §1–§3):
    /// gõ đủ 10 số hoặc 10 số-3 số thì tra (chi nhánh tra theo 10 số đầu); gõ tiếp thì bỏ lần tra cũ;
    /// điền Tên/Địa chỉ (đang có chữ thì hỏi ghi đè một lần); lỗi mạng không chặn lưu.
    /// CSDL chưa có cột MASOTHUE thì ẩn ô.
    /// </summary>
    internal sealed partial class SupplierEditDialog
    {
        internal const string TaxStatusLooking = "Đang tra...";
        internal const string TaxStatusFilled = "Đã điền theo Cục Thuế";
        internal const string TaxStatusNotFound = "Không tìm thấy MST";
        internal const string TaxStatusOffline = "Không kết nối được, nhập tay";
        internal const string TaxOverwriteQuestion = "Ghi đè Tên/Địa chỉ đang có bằng thông tin tra được?";

        private readonly TextBox _taxCode = new TextBox { MaxLength = 14 };
        private readonly Label _taxStatus = new Label { AutoSize = false, UseMnemonic = false, AutoEllipsis = true, Tag = "muted" };
        private CancellationTokenSource _taxCts;
        private bool _taxSupported;
        private bool _taxStatusWarn;

        internal TextBox TaxCodeBoxForTest { get { return _taxCode; } }
        internal Label TaxStatusLabelForTest { get { return _taxStatus; } }

        private void BuildTaxCodeRow(int x, int y, int labelW, int editX, int editW, ref int tab)
        {
            _taxSupported = _service.TaxCodeSupported;
            if (!_taxSupported)
                return;
            float s = Dpi;
            int boxW = Math.Min(editW, (int)(150 * s));
            PlaceRow("Mã số thuế", _taxCode, x, y, labelW, editX, boxW, (int)(26 * s), ref tab);
            _taxStatus.SetBounds(editX + boxW + (int)(6 * s), y, Math.Max(0, editW - boxW - (int)(6 * s)), (int)(26 * s));
            _taxStatus.TextAlign = ContentAlignment.MiddleLeft;
            _taxStatus.Font = new Font(Font.FontFamily, ThemeManager.SmallFontSize);
            Body.Controls.Add(_taxStatus);
            _taxCode.ReadOnly = _readOnly;
            _taxCode.TextChanged += OnTaxCodeTextChanged;
        }

        private void BindTaxCode()
        {
            if (!_taxSupported)
                return;
            CancelTaxLookup();
            _taxCode.Text = _row.TaxCode ?? "";
            SetTaxStatus("", false);
        }

        private void OnTaxCodeTextChanged(object sender, EventArgs e)
        {
            // Mở hộp sửa với MST đã có: không tra (chỉ tra khi người dùng đổi ô).
            if (_loading || _readOnly)
                return;
            CancelTaxLookup();
            string text = _taxCode.Text;
            if (!TaxCodeLookupService.IsComplete(text))
            {
                SetTaxStatus("", false);
                return;
            }

            SetTaxStatus(TaxStatusLooking, false);
            var cts = new CancellationTokenSource();
            _taxCts = cts;
            TaxCodeLookupService.LookupAsync(text, cts.Token).ContinueWith(task =>
            {
                if (cts.IsCancellationRequested || IsDisposed || !string.Equals(_taxCode.Text, text, StringComparison.Ordinal))
                    return;
                if (ReferenceEquals(_taxCts, cts))
                    _taxCts = null;
                ApplyTaxLookup(task.Status == TaskStatus.RanToCompletion ? task.Result : null);
            }, CancellationToken.None, TaskContinuationOptions.None, TaskScheduler.FromCurrentSynchronizationContext());
        }

        private void ApplyTaxLookup(TaxCodeLookupResult r)
        {
            if (r == null || r.ConnectionFailed)
            {
                SetTaxStatus(TaxStatusOffline, false);
                return;
            }
            if (!r.Found)
            {
                SetTaxStatus(TaxStatusNotFound, false);
                return;
            }

            bool nameDiffers = !string.IsNullOrWhiteSpace(_name.Text) && !string.Equals(_name.Text.Trim(), r.Name, StringComparison.Ordinal);
            bool addrDiffers = !string.IsNullOrWhiteSpace(_address.Text) && !string.Equals(_address.Text.Trim(), r.Address, StringComparison.Ordinal);
            bool overwrite = true;
            if ((nameDiffers || addrDiffers) && !SuppressPopup)
                overwrite = Msg.Confirm(this, TaxOverwriteQuestion);
            if (overwrite || string.IsNullOrWhiteSpace(_name.Text))
                _name.Text = r.Name ?? "";
            if (overwrite || string.IsNullOrWhiteSpace(_address.Text))
                _address.Text = r.Address ?? "";

            if (r.IsInactive)
                SetTaxStatus(TaxStatusFilled + " — " + r.Status, true);
            else
                SetTaxStatus(TaxStatusFilled, false);
        }

        private void SetTaxStatus(string text, bool warn)
        {
            _taxStatus.Text = text ?? "";
            _taxStatusWarn = warn;
            ApplyTaxStatusColor();
        }

        private void ApplyTaxStatusColor()
        {
            ThemeTokens t = ThemeManager.Current;
            _taxStatus.BackColor = Color.Transparent;
            _taxStatus.ForeColor = _taxStatusWarn ? t.Danger : t.TextMuted;
        }

        private void CancelTaxLookup()
        {
            CancellationTokenSource cts = _taxCts;
            _taxCts = null;
            if (cts != null)
            {
                cts.Cancel();
                cts.Dispose();
            }
        }
    }
}
