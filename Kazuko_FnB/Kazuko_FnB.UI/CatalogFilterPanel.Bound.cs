using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Controls;

namespace Kazuko_FnB.UI
{
    /// <summary>Phần gắn control có sẵn của màn chứng từ vào khung ô lọc.</summary>
    internal sealed partial class CatalogFilterPanel
    {
        private sealed class BoundSlot
        {
            public Control Field;
            public Control Host;
            public DateBox From;
            public DateBox To;
            public string FromCaption;
            public string ToCaption;
            public Action Reset;
        }

        /// <summary>Gắn control có sẵn của màn cho một cột đơn (NAME, DKHACHHANGID, DCUAHANGID...) để giữ nguyên giao diện và hành vi cũ.</summary>
        public void BindControl(string columnName, Control field, Action reset = null)
        {
            if (string.IsNullOrEmpty(columnName) || field == null)
                return;
            float s = DeviceDpi / 96f;
            Font font = AppFonts.Body(10f);
            Control host = field;
            var input = field as InputBox;
            if (input != null)
            {
                input.Inner.Font = font;
                input.Height = (int)(30 * s);
            }
            else if (field is ComboBox)
            {
                var combo = (ComboBox)field;
                combo.Font = font;
                combo.FlatStyle = FlatStyle.Flat;
                host = new FieldFrame(combo, 0) { Height = (int)(30 * s) };
            }
            else if (field is DateBox)
            {
                ((DateBox)field).Inner.Font = font;
                field.Height = (int)(30 * s);
            }
            else
            {
                field.Font = font;
                field.Height = (int)(30 * s);
            }
            _bound[columnName] = new BoundSlot { Field = field, Host = host, Reset = reset };
            _persistent.Add(field);
            _persistent.Add(host);
        }

        /// <summary>Gắn cặp DateBox có sẵn của màn cho cột ngày (NGAY).</summary>
        public void BindDate(string columnName, DateBox from, DateBox to, string fromCaption = "Từ ngày", string toCaption = "Đến ngày")
        {
            if (string.IsNullOrEmpty(columnName) || from == null || to == null)
                return;
            float s = DeviceDpi / 96f;
            Font font = AppFonts.Body(10f);
            from.Inner.Font = font;
            to.Inner.Font = font;
            from.Height = (int)(30 * s);
            to.Height = (int)(30 * s);
            _bound[columnName] = new BoundSlot
            {
                From = from,
                To = to,
                FromCaption = fromCaption,
                ToCaption = toCaption,
                Reset = delegate
                {
                    from.NullableValue = null;
                    to.NullableValue = null;
                }
            };
            _persistent.Add(from);
            _persistent.Add(to);
        }

        /// <summary>Tên các cột màn đã cấp sẵn control (không cần nạp danh sách chọn cho chúng).</summary>
        public ICollection<string> BoundColumnNames
        {
            get { return _bound.Keys; }
        }

        /// <summary>Panel cha tự cuộn và đặt chiều cao bằng nội dung: tắt cuộn bên trong để không hiện hai thanh cuộn.</summary>
        public bool ParentScrolls
        {
            set { _fields.AutoScroll = !value; }
        }

        private void ResetUnusedBound()
        {
            foreach (KeyValuePair<string, BoundSlot> pair in _bound)
            {
                if (pair.Value.Reset == null || _entries.Any(e => e.IsBound
                    && string.Equals(e.Column.ColumnName, pair.Key, StringComparison.OrdinalIgnoreCase)))
                    continue;
                pair.Value.Reset();
            }
        }

        private Entry BuildBound(CatalogFilterColumn column, BoundSlot slot)
        {
            Font font = AppFonts.Body(10f);
            var entry = new Entry { Column = column, IsBound = true };
            if (column.Kind == CatalogFilterKind.Date && slot.From != null && slot.To != null)
            {
                entry.From = slot.From;
                entry.To = slot.To;
                if (!string.IsNullOrEmpty(slot.FromCaption)
                    && string.Equals(column.Caption, "Ngày", StringComparison.OrdinalIgnoreCase))
                {
                    entry.FullDateLabels = true;
                    entry.FromLabel = MakeLabel(slot.FromCaption, font);
                    entry.ToLabel = MakeLabel(slot.ToCaption ?? "Đến ngày", font);
                    _tip.SetToolTip(entry.FromLabel, entry.FromLabel.Text);
                    _tip.SetToolTip(entry.ToLabel, entry.ToLabel.Text);
                    entry.Controls.AddRange(new Control[] { entry.FromLabel, entry.From, entry.ToLabel, entry.To });
                }
                else
                {
                    entry.Caption = MakeLabel(column.Caption, font);
                    _tip.SetToolTip(entry.Caption, column.Caption);
                    entry.FromLabel = MakeLabel("Từ", font);
                    entry.ToLabel = MakeLabel("Đến", font);
                    entry.Controls.AddRange(new Control[] { entry.Caption, entry.FromLabel, entry.From, entry.ToLabel, entry.To });
                }
                return entry;
            }

            if (slot.Field is CheckBox)
            {
                // Ô tích tự mang chữ: chiếm cả hàng, không có nhãn bên trái.
                entry.BoundField = slot.Field;
                entry.BoundHost = slot.Host;
                entry.Controls.Add(slot.Host);
                return entry;
            }
            entry.Caption = MakeLabel(column.Caption, font);
            _tip.SetToolTip(entry.Caption, column.Caption);
            entry.BoundField = slot.Field;
            entry.BoundHost = slot.Host;
            entry.Controls.Add(entry.Caption);
            entry.Controls.Add(slot.Host);
            return entry;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                foreach (BoundSlot slot in _bound.Values)
                    if (slot.Host != null && slot.Host.Parent == null && !slot.Host.IsDisposed)
                        slot.Host.Dispose();
                _tip.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
