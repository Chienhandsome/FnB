using System;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Kazuko_FnB.Services;

namespace Kazuko_FnB.UI.Controls
{
    /// <summary>
    /// Ô nhập số dùng chung thay NumericUpDown trực tiếp (docs/specs/nhap-so/, N1-N6):
    /// - Không phụ thuộc CultureInfo.CurrentCulture của Windows.
    /// - Không đang sửa: hiển thị khuôn Kivaro (ngăn nghìn ',', thập phân '.'), chỉ hiện chữ số lẻ đang có, tối đa DecimalPlaces.
    /// - Đang sửa (có focus, không chỉ đọc), fb1412-sua-nho S5: phần nguyên tách nghìn ngay lúc gõ ('1.234.567'),
    ///   '.' chỉ là dấu ngăn nghìn, ',' là thập phân; phím '.' thành ',' ở ô có số lẻ, bỏ qua '.'/',' ở ô số nguyên;
    ///   chuỗi dán/gán đổi '.' thành ',' như cũ; con trỏ giữ theo số chữ số bên trái; Backspace/Delete qua '.' xóa chữ số cạnh.
    ///   ThousandsSeparator = false thì không tách nghìn. Không chặn dấu phẩy thứ hai (khi rời ô coi là không đọc được và giữ số cũ).
    /// - Rời ô, Enter, nút mũi tên, hoặc code đọc .Value khi đang gõ dở: đọc theo N1; làm tròn AwayFromZero về DecimalPlaces (N4);
    ///   ô số nguyên (DecimalPlaces == 0) gõ số lẻ coi là không đọc được và giữ số cũ (N5).
    /// - Giá trị do code gán qua .Value được giữ nguyên từng chữ số; vào rồi ra không sửa chữ không đổi Value và không gọi ValueChanged.
    /// </summary>
    internal class NumberBox : NumericUpDown
    {
        private TextBox _editBox;
        private bool _editHooked;
        private bool _isEditing;
        private bool _internalTextChange;
        private bool _userModifiedText;
        private bool _validating;
        private bool _committing;
        private bool _hasEnterText;
        private string _enterText;
        private string _lastText = "";

        public NumberBox()
        {
            ThousandsSeparator = true;
            ZeroButtonsWidth();
            HookEditBox();
            UpdateEditText();
        }

        // Bề rộng UpDownBase chừa cho nút mũi tên khi xếp ô chữ con (trường riêng của .NET Framework 4.8).
        private static readonly FieldInfo ButtonsWidthField =
            typeof(UpDownBase).GetField("defaultButtonsWidth", BindingFlags.Instance | BindingFlags.NonPublic);

        /// <summary>
        /// Bỏ spinner (spec style-chung S3): đặt bề rộng chừa cho nút mũi tên = 0 để UpDownBase tự cho ô chữ chiếm hết
        /// bề ngang, và ẩn nút mũi tên. Phím mũi tên lên/xuống và con lăn chuột vẫn tăng/giảm như cũ.
        /// Đổi DPI làm UpDownBase tính lại bề rộng này nên đặt lại trước mỗi lần xếp.
        /// </summary>
        private void ZeroButtonsWidth()
        {
            if (ButtonsWidthField != null)
                ButtonsWidthField.SetValue(this, 0);
        }

        protected override void OnLayout(LayoutEventArgs e)
        {
            ZeroButtonsWidth();
            base.OnLayout(e);
            HideSpinner();
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            ZeroButtonsWidth();
            base.OnHandleCreated(e);
            HideSpinner();
        }

        // Khi ô còn ẩn (cha chưa hiện), Visible = false của con không có tác dụng; ẩn lại lúc ô hiện ra.
        protected override void OnVisibleChanged(EventArgs e)
        {
            base.OnVisibleChanged(e);
            if (Visible)
                HideSpinner();
        }

        private void HideSpinner()
        {
            TextBox edit = GetEditBox();
            foreach (Control c in Controls)
            {
                if (!ReferenceEquals(c, edit) && c.Visible)
                    c.Visible = false;
            }
            SetInnerMargins(edit);
        }

        private const int EM_SETMARGINS = 0xD3;
        private const int EC_LEFTMARGIN = 1, EC_RIGHTMARGIN = 2;

        [DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

        /// <summary>
        /// Lề chữ trong ô (4px ở 96 DPI mỗi bên). Bỏ spinner làm số căn phải chạm sát viền ("125,000" dính mép ô);
        /// lề đặt bằng EM_SETMARGINS nên không đổi kích thước ô hay bố cục.
        /// </summary>
        private void SetInnerMargins(TextBox edit)
        {
            if (edit == null || !edit.IsHandleCreated)
                return;
            int px = (int)(4 * DeviceDpi / 96f);
            SendMessage(edit.Handle, EM_SETMARGINS, (IntPtr)(EC_LEFTMARGIN | EC_RIGHTMARGIN), (IntPtr)((px << 16) | px));
        }

        /// <summary>Nút mũi tên đang hiện hay không (kiểm thử).</summary>
        internal bool SpinnerVisibleForTest
        {
            get
            {
                TextBox edit = GetEditBox();
                foreach (Control c in Controls)
                {
                    if (!ReferenceEquals(c, edit) && c.Visible)
                        return true;
                }
                return false;
            }
        }

        /// <summary>TextBox con bên trong NumericUpDown (dùng nội bộ và kiểm thử gửi WM_CHAR/gán Text).</summary>
        internal TextBox InnerEditBox
        {
            get { return GetEditBox(); }
        }

        private TextBox GetEditBox()
        {
            if (_editBox != null)
                return _editBox;
            foreach (Control c in Controls)
            {
                var tb = c as TextBox;
                if (tb != null)
                {
                    _editBox = tb;
                    break;
                }
            }
            return _editBox;
        }

        private void HookEditBox()
        {
            if (_editHooked)
                return;
            TextBox edit = GetEditBox();
            if (edit == null)
                return;
            edit.GotFocus += OnEditBoxGotFocus;
            _editHooked = true;
        }

        private void OnEditBoxGotFocus(object sender, EventArgs e)
        {
            EnterEditMode(false);
        }

        protected override void OnEnter(EventArgs e)
        {
            base.OnEnter(e);
            EnterEditMode(true);
        }

        protected override void OnLeave(EventArgs e)
        {
            LeaveEditMode();
            base.OnLeave(e);
        }

        protected override void OnTextBoxLostFocus(object source, EventArgs e)
        {
            if (!ContainsFocus)
                LeaveEditMode();
            base.OnTextBoxLostFocus(source, e);
        }

        private void EnterEditMode(bool selectAllIfKeyboard)
        {
            if (IsDisposed || Disposing || ReadOnly || _isEditing)
                return;
            _isEditing = true;
            if (!UserEdit && !_userModifiedText)
            {
                string editText = FormatForEditing(base.Value);
                _enterText = editText;
                _hasEnterText = true;
                bool changed = SetTextInternal(editText);
                if (changed && selectAllIfKeyboard && MouseButtons == MouseButtons.None)
                    Select(0, editText.Length);
            }
        }

        private void LeaveEditMode()
        {
            if (IsDisposed || Disposing)
                return;
            bool wasEditing = _isEditing;
            _isEditing = false;
            if (UserEdit || _userModifiedText)
                ValidateEditText();
            else if (wasEditing)
                UpdateEditText();
            _hasEnterText = false;
            _enterText = null;
        }

        protected override void OnTextBoxKeyPress(object source, KeyPressEventArgs e)
        {
            // Ghi đè hoàn toàn bộ lọc theo CultureInfo.CurrentCulture của NumericUpDown, nhưng vẫn bắn sự kiện KeyPress.
            OnKeyPress(e);
            if (e.Handled || ReadOnly)
                return;

            char c = e.KeyChar;
            if (char.IsControl(c) || (ModifierKeys & (Keys.Control | Keys.Alt)) != 0)
                return;
            if (c >= '0' && c <= '9')
                return;
            if (c == '-')
                return;
            if (c == ',' || c == '.')
            {
                // Phím chấm hay phẩy đều là dấu thập phân; ô số nguyên bỏ qua (Chiến chốt 14/12).
                if (DecimalPlaces > 0)
                    e.KeyChar = '.';
                else
                    e.Handled = true;
                return;
            }
            e.Handled = true;
        }

        protected override void OnTextBoxKeyDown(object source, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter && (UserEdit || _userModifiedText))
                ValidateEditText();
            else if ((e.KeyCode == Keys.Back || e.KeyCode == Keys.Delete) && !e.Control && GroupingWhileEditing)
                StepOverGroupDot(e.KeyCode == Keys.Back);
            base.OnTextBoxKeyDown(source, e);
        }

        /// <summary>Đang sửa và có tách nghìn: mọi ',' trong ô là dấu ngăn nghìn.</summary>
        private bool GroupingWhileEditing
        {
            get { return _isEditing && !ReadOnly && ThousandsSeparator; }
        }

        private string FormatForEditing(decimal value)
        {
            return NumberInput.FormatForDisplay(value, DecimalPlaces, ThousandsSeparator);
        }

        /// <summary>Backspace/Delete ngay cạnh dấu ngăn nghìn: dời con trỏ qua dấu để xóa chữ số bên cạnh.</summary>
        private void StepOverGroupDot(bool backspace)
        {
            TextBox edit = GetEditBox();
            if (edit == null || edit.SelectionLength != 0)
                return;
            int pos = edit.SelectionStart;
            string t = edit.Text;
            if (backspace && pos > 0 && t[pos - 1] == ',')
                edit.SelectionStart = pos - 1;
            else if (!backspace && pos < t.Length && t[pos] == ',')
                edit.SelectionStart = pos + 1;
        }

        /// <summary>Sau khi người dùng đổi chữ: đổi ',' vừa chèn thành '.', nhóm lại phần nguyên, giữ con trỏ theo số ký tự.</summary>
        private void RegroupAfterUserChange(TextBox edit)
        {
            string now = edit.Text;
            int caret = edit.SelectionStart;
            string converted = NumberBoxGrouping.ConvertInsertedCommas(_lastText, now);
            string grouped = NumberBoxGrouping.Group(converted);
            if (string.Equals(grouped, now, StringComparison.Ordinal))
                return;
            int keep = NumberBoxGrouping.CountNonCommas(converted, Math.Min(caret, converted.Length));
            _internalTextChange = true;
            try
            {
                edit.Text = grouped;
                edit.SelectionStart = NumberBoxGrouping.PositionAfterNonCommas(grouped, keep);
                edit.SelectionLength = 0;
            }
            finally
            {
                _internalTextChange = false;
            }
        }

        protected override void OnTextBoxTextChanged(object source, EventArgs e)
        {
            if (_internalTextChange)
            {
                ChangingText = false;
                return;
            }
            TextBox edit = GetEditBox();
            if (ChangingText)
            {
                if (edit != null)
                    _lastText = edit.Text;
                base.OnTextBoxTextChanged(source, e);
                return;
            }

            if (edit != null && GroupingWhileEditing)
            {
                RegroupAfterUserChange(edit);
            }
            else if (edit != null)
            {
                string raw = edit.Text;
                if (!string.IsNullOrEmpty(raw) && raw.IndexOf(',') >= 0)
                {
                    int selStart = edit.SelectionStart;
                    int selLen = edit.SelectionLength;
                    string replaced = NumberInput.NormalizeEditInput(raw);
                    _internalTextChange = true;
                    try
                    {
                        edit.Text = replaced;
                        int start = Math.Min(selStart, replaced.Length);
                        edit.SelectionStart = start;
                        edit.SelectionLength = Math.Min(selLen, replaced.Length - start);
                    }
                    finally
                    {
                        _internalTextChange = false;
                    }
                }
            }

            if (edit != null)
                _lastText = edit.Text;
            _userModifiedText = true;
            base.OnTextBoxTextChanged(source, e);
        }

        protected override void OnValueChanged(EventArgs e)
        {
            if (!_committing)
            {
                UserEdit = false;
                _userModifiedText = false;
                _hasEnterText = false;
                _enterText = null;
            }
            base.OnValueChanged(e);
        }

        public override void UpButton()
        {
            if (ReadOnly)
                return;
            if (UserEdit || _userModifiedText)
                ValidateEditText();
            base.UpButton();
        }

        public override void DownButton()
        {
            if (ReadOnly)
                return;
            if (UserEdit || _userModifiedText)
                ValidateEditText();
            base.DownButton();
        }

        protected override void ValidateEditText()
        {
            if (IsDisposed || Disposing || _validating)
                return;
            _validating = true;
            try
            {
                bool hadUserEdit = UserEdit || _userModifiedText;
                UserEdit = false;
                _userModifiedText = false;

                if (!hadUserEdit)
                    return;

                TextBox edit = GetEditBox();
                string raw = edit != null ? edit.Text : Text;
                if (_hasEnterText && string.Equals(raw, _enterText, StringComparison.Ordinal))
                {
                    UpdateEditText();
                    return;
                }

                // Ô tách nghìn: mọi ',' còn trong ô là dấu ngăn nghìn (dấu phẩy gõ/dán đã đổi thành '.').
                if (ThousandsSeparator && raw != null)
                    raw = raw.Replace(",", "");
                decimal parsed;
                bool integerOnly = DecimalPlaces == 0;
                if (NumberInput.TryParseForBox(raw, DecimalPlaces, integerOnly, out parsed))
                {
                    decimal clamped = ClampToBounds(parsed);
                    if (clamped != base.Value)
                    {
                        _committing = true;
                        try
                        {
                            base.Value = clamped;
                        }
                        finally
                        {
                            _committing = false;
                        }
                    }
                }
                UpdateEditText();
            }
            finally
            {
                _validating = false;
            }
        }

        protected override void UpdateEditText()
        {
            if (IsDisposed || Disposing)
                return;
            if (UserEdit && !_validating)
            {
                ValidateEditText();
                return;
            }

            decimal current = base.Value;
            string formatted = _isEditing && !ReadOnly
                ? FormatForEditing(current)
                : NumberInput.FormatForDisplay(current, DecimalPlaces, ThousandsSeparator);
            SetTextInternal(formatted);
            if (_isEditing && !ReadOnly)
            {
                _enterText = formatted;
                _hasEnterText = true;
            }
        }

        private decimal ClampToBounds(decimal value)
        {
            if (value < Minimum)
                return Minimum;
            if (value > Maximum)
                return Maximum;
            return value;
        }

        private bool SetTextInternal(string text)
        {
            TextBox edit = GetEditBox();
            if (edit == null)
                return false;
            if (string.Equals(edit.Text, text, StringComparison.Ordinal))
                return false;
            _internalTextChange = true;
            ChangingText = true;
            try
            {
                edit.Text = text;
                _lastText = text;
            }
            finally
            {
                ChangingText = false;
                _internalTextChange = false;
            }
            return true;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                UserEdit = false;
                _userModifiedText = false;
                if (_editHooked && _editBox != null)
                {
                    _editBox.GotFocus -= OnEditBoxGotFocus;
                    _editHooked = false;
                }
            }
            base.Dispose(disposing);
        }
    }
}
