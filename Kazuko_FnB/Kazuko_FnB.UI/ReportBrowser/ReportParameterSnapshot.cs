using System;
using System.Collections.Generic;
using System.Windows.Forms;
using Kazuko_FnB.UI.Controls;

namespace Kazuko_FnB.UI
{
    /// <summary>
    /// Giá trị các ô tham số của một dải lọc báo cáo, chụp theo thứ tự duyệt control (docs/specs/tab-bao-cao).
    /// Khung tham số của tab Báo cáo và tab kết quả dựng cùng một màn nên thứ tự ô trùng nhau:
    /// chụp ở khung tham số rồi gán sang tab kết quả theo đúng thứ tự đó.
    /// </summary>
    internal sealed class ReportParameterSnapshot
    {
        private sealed class Entry
        {
            public Type ControlType;
            public DateTime? Date;
            public string Text;
            public int Index;
            public bool Checked;
        }

        private readonly List<Entry> _entries = new List<Entry>();

        public int Count { get { return _entries.Count; } }

        public static ReportParameterSnapshot Capture(Control root)
        {
            var snap = new ReportParameterSnapshot();
            if (root != null)
            {
                foreach (Control c in ValueControls(root))
                    snap._entries.Add(Read(c));
            }
            return snap;
        }

        /// <summary>Gán lại giá trị vào dải lọc cùng cấu trúc; ô khác kiểu (dải lọc lệch) thì bỏ qua.</summary>
        public void ApplyTo(Control root)
        {
            if (root == null)
                return;
            List<Control> targets = ValueControls(root);
            int n = Math.Min(targets.Count, _entries.Count);
            for (int i = 0; i < n; i++)
            {
                if (targets[i].GetType() == _entries[i].ControlType)
                    Write(targets[i], _entries[i]);
            }
        }

        /// <summary>
        /// Ô ngày đi theo cặp Từ/Đến liền nhau: cặp nào có Từ &gt; Đến thì trả false kèm câu báo.
        /// </summary>
        public bool TryValidateDateOrder(out string error)
        {
            error = null;
            for (int i = 0; i + 1 < _entries.Count; i++)
            {
                Entry a = _entries[i];
                Entry b = _entries[i + 1];
                if (a.ControlType != typeof(DateBox) || b.ControlType != typeof(DateBox))
                    continue;
                if (a.Date.HasValue && b.Date.HasValue && a.Date.Value > b.Date.Value)
                {
                    error = "Từ ngày không được lớn hơn Đến ngày.";
                    return false;
                }
                i++; // cặp đã xét
            }
            return true;
        }

        private static List<Control> ValueControls(Control root)
        {
            var list = new List<Control>();
            Collect(root, list);
            return list;
        }

        private static void Collect(Control parent, List<Control> into)
        {
            foreach (Control c in parent.Controls)
            {
                if (c is DateBox || c is ComboBox || c is CheckBox)
                {
                    into.Add(c);
                    continue;
                }
                var input = c as InputBox;
                if (input != null)
                {
                    into.Add(input);
                    continue;
                }
                if (c is TextBoxBase)
                {
                    into.Add(c);
                    continue;
                }
                if (c is Button)
                    continue;
                Collect(c, into);
            }
        }

        private static Entry Read(Control c)
        {
            var e = new Entry { ControlType = c.GetType(), Index = -1 };
            var date = c as DateBox;
            if (date != null)
            {
                e.Date = date.NullableValue;
                return e;
            }
            var combo = c as ComboBox;
            if (combo != null)
            {
                e.Index = combo.SelectedIndex;
                e.Text = combo.SelectedIndex >= 0 ? combo.GetItemText(combo.SelectedItem) : null;
                return e;
            }
            var check = c as CheckBox;
            if (check != null)
            {
                e.Checked = check.Checked;
                return e;
            }
            e.Text = c.Text;
            return e;
        }

        private static void Write(Control c, Entry e)
        {
            var date = c as DateBox;
            if (date != null)
            {
                date.NullableValue = e.Date;
                return;
            }
            var combo = c as ComboBox;
            if (combo != null)
            {
                // Ưu tiên khớp theo chữ hiển thị (danh sách nạp lại có thể đổi thứ tự), không thấy thì theo vị trí.
                int idx = FindByText(combo, e.Text);
                if (idx < 0 && e.Index >= 0 && e.Index < combo.Items.Count)
                    idx = e.Index;
                if (idx >= 0 && combo.SelectedIndex != idx)
                    combo.SelectedIndex = idx;
                return;
            }
            var check = c as CheckBox;
            if (check != null)
            {
                check.Checked = e.Checked;
                return;
            }
            c.Text = e.Text ?? "";
        }

        private static int FindByText(ComboBox combo, string text)
        {
            if (text == null)
                return -1;
            for (int i = 0; i < combo.Items.Count; i++)
            {
                if (string.Equals(combo.GetItemText(combo.Items[i]), text, StringComparison.Ordinal))
                    return i;
            }
            return -1;
        }
    }

    /// <summary>
    /// Màn kết quả báo cáo mở được từ tab Báo cáo: dựng ở chế độ chỉ tham số (khung phải của tab Báo cáo)
    /// hoặc nhận tham số đã chọn rồi tải.
    /// </summary>
    internal interface IReportParameterView
    {
        /// <summary>Dải ô tham số (để chụp/gán giá trị).</summary>
        Control ParameterBar { get; }

        /// <summary>False khi người dùng không có quyền xem báo cáo này.</summary>
        bool CanShowReport { get; }

        /// <summary>Ẩn vùng kết quả và nút thao tác, không bao giờ tự tải (khung tham số của tab Báo cáo).</summary>
        void ShowParametersOnly();

        /// <summary>Gán tham số (không tải giữa chừng) rồi tải dữ liệu một lần.</summary>
        void ApplyParametersAndLoad(ReportParameterSnapshot parameters);
    }
}
