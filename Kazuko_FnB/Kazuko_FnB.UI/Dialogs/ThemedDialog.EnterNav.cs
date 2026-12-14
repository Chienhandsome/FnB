using System;
using System.Windows.Forms;
using Kazuko_FnB.UI.Controls;

namespace Kazuko_FnB.UI.Dialogs
{
    /// <summary>
    /// Enter sang ô kế tiếp (spec fb1412-sua-nho S2). Bật mặc định cho hộp thêm/sửa danh mục (hộp có nút "Lưu &amp; Mới");
    /// lớp con đặt <see cref="EnterMovesToNextField"/> để bật/tắt riêng.
    /// - Enter ở ô nhập 1 dòng (TextBox, NumberBox, ComboBox, DateTimePicker, ô ngày, ô lookup) sang ô nhập được kế tiếp
    ///   theo thứ tự Tab (bỏ ô ẩn, khóa, chỉ đọc, ô nhiều dòng, lưới).
    /// - Ô cuối cùng: để Enter đi tiếp tới luật sẵn có của hộp (Lưu).
    /// - Không đụng: ô nhiều dòng, lưới, combo đang xổ, nút đang focus, phím có Ctrl/Alt/Shift.
    /// Bắt phím bằng IMessageFilter (chỉ khi hộp đang kích hoạt) để chạy trước ProcessCmdKey/KeyDown của lớp con.
    /// </summary>
    internal partial class ThemedDialog
    {
        private const int WM_KEYDOWN = 0x0100;
        private bool? _enterMovesNext;
        private bool _hasSaveNewButton;
        private EnterNavFilter _enterFilter;

        /// <summary>Enter sang ô kế tiếp. Mặc định: bật khi hộp có nút "Lưu &amp; Mới".</summary>
        protected bool EnterMovesToNextField
        {
            get { return _enterMovesNext ?? _hasSaveNewButton; }
            set { _enterMovesNext = value; }
        }

        private void NoteFooterButtonForEnterNav(string text)
        {
            if (string.Equals((text ?? "").Trim(), "Lưu & Mới", StringComparison.OrdinalIgnoreCase))
                _hasSaveNewButton = true;
        }

        protected override void OnActivated(EventArgs e)
        {
            base.OnActivated(e);
            if (_enterFilter == null)
            {
                _enterFilter = new EnterNavFilter(this);
                Application.AddMessageFilter(_enterFilter);
            }
        }

        protected override void OnDeactivate(EventArgs e)
        {
            RemoveEnterFilter();
            base.OnDeactivate(e);
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            RemoveEnterFilter();
            base.OnFormClosed(e);
        }

        private void RemoveEnterFilter()
        {
            if (_enterFilter == null)
                return;
            Application.RemoveMessageFilter(_enterFilter);
            _enterFilter = null;
        }

        /// <summary>
        /// Focus ô nhập đầu tiên (ưu tiên ô bắt buộc đầu tiên) và chọn sẵn chữ. Gọi khi hộp hiện;
        /// lớp con gọi lại sau "Lưu &amp; Mới" nếu muốn.
        /// </summary>
        protected void FocusFirstInput()
        {
            Control first = null;
            Control firstRequired = null;
            int guard = 0;
            for (Control c = GetNextControl(_body, true); c != null && guard < 2000; c = GetNextControl(c, true), guard++)
            {
                if (!_body.Contains(c) || !IsEnterTarget(c))
                    continue;
                if (first == null)
                    first = c;
                if (IsRequiredEditor(c))
                {
                    firstRequired = c;
                    break;
                }
            }
            FocusAndSelect(firstRequired ?? first);
        }

        private void FocusFirstInputIfEnabled()
        {
            if (EnterMovesToNextField)
                FocusFirstInput();
        }

        private bool IsRequiredEditor(Control c)
        {
            for (Control p = c; p != null && p != _body; p = p.Parent)
                if (FieldStyle.IsRequired(p))
                    return true;
            return false;
        }

        /// <summary>Xử lý Enter ở <paramref name="source"/>; true = đã sang ô kế (nuốt phím).</summary>
        private bool TryMoveNextOnEnter(Control source)
        {
            if (!_body.Contains(source) || !IsLineInputSource(source))
                return false;
            int guard = 0;
            for (Control c = GetNextControl(source, true); c != null && guard < 2000; c = GetNextControl(c, true), guard++)
            {
                if (!_body.Contains(c))
                    continue;
                if (c == source || c.Contains(source))
                    continue;
                if (IsEnterTarget(c))
                {
                    FocusAndSelect(c);
                    return true;
                }
            }
            return false; // ô cuối: để luật Enter sẵn có của hộp (Lưu) chạy.
        }

        private static void FocusAndSelect(Control c)
        {
            if (c == null)
                return;
            c.Focus();
            var tb = c as TextBoxBase;
            if (tb != null)
                tb.SelectAll();
            var cb = c as ComboBox;
            if (cb != null && cb.DropDownStyle != ComboBoxStyle.DropDownList)
                cb.SelectAll();
        }

        private static bool InsideGrid(Control c)
        {
            for (Control p = c; p != null; p = p.Parent)
                if (p is DataGridView)
                    return true;
            return false;
        }

        private static bool IsLineInputSource(Control c)
        {
            if (InsideGrid(c))
                return false;
            var tb = c as TextBoxBase;
            if (tb != null)
                return !tb.Multiline;
            var lookup = c as LookupCombo;
            if (lookup != null && lookup.IsPopupOpen)
                return false;
            var cb = c as ComboBox;
            if (cb != null)
                return !cb.DroppedDown;
            return c is DateTimePicker;
        }

        private static bool IsEnterTarget(Control c)
        {
            if (!c.CanSelect || !c.TabStop || !c.Enabled || !c.Visible || InsideGrid(c))
                return false;
            var tb = c as TextBoxBase;
            if (tb != null)
                return !tb.Multiline && !tb.ReadOnly;
            var lookup = c as LookupCombo;
            if (lookup != null && lookup.ReadOnly)
                return false;
            return c is ComboBox || c is DateTimePicker;
        }

        private sealed class EnterNavFilter : IMessageFilter
        {
            private readonly ThemedDialog _owner;

            public EnterNavFilter(ThemedDialog owner)
            {
                _owner = owner;
            }

            public bool PreFilterMessage(ref Message m)
            {
                if (m.Msg != WM_KEYDOWN || ((int)(long)m.WParam & 0xFFFF) != (int)Keys.Enter)
                    return false;
                if ((Control.ModifierKeys & (Keys.Control | Keys.Alt | Keys.Shift)) != Keys.None)
                    return false;
                if (_owner.IsDisposed || !_owner.Visible || !_owner.EnterMovesToNextField)
                    return false;
                Control c = Control.FromChildHandle(m.HWnd);
                if (c == null || c.FindForm() != _owner)
                    return false;
                return _owner.TryMoveNextOnEnter(c);
            }
        }
    }
}
