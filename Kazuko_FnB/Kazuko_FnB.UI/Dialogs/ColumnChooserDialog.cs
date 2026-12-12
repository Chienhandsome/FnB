using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.CompilerServices;
using System.Windows.Forms;
using Kazuko_FnB.UI.Controls;

namespace Kazuko_FnB.UI.Dialogs
{
    /// <summary>
    /// Hộp "Chọn cột hiển thị" dùng chung cho mọi lưới (như app gốc): trái là các cột ẩn, phải là các cột đang hiện
    /// theo thứ tự trên lưới; Thêm &gt;&gt; / &lt;&lt; Xóa (hoặc nháy đúp) chuyển cột qua lại, Chuyển lên / Chuyển xuống đổi thứ tự,
    /// Khôi phục về trạng thái lúc lưới mở lần đầu. Chấp nhận mới áp vào lưới.
    /// </summary>
    internal sealed class ColumnChooserDialog : ThemedDialog
    {
        private sealed class Snapshot
        {
            public readonly Dictionary<string, bool> Visible = new Dictionary<string, bool>();
            public readonly List<string> Order = new List<string>();
        }

        private static readonly ConditionalWeakTable<DataGridView, Snapshot> Defaults = new ConditionalWeakTable<DataGridView, Snapshot>();
        private static readonly ConditionalWeakTable<DataGridView, HashSet<string>> Locked = new ConditionalWeakTable<DataGridView, HashSet<string>>();

        private readonly DataGridView _grid;
        private readonly ListBox _hidden = new ThemedListBox();
        private readonly ListBox _shown = new ThemedListBox();
        private readonly List<DataGridViewColumn> _hiddenCols = new List<DataGridViewColumn>();
        private readonly List<DataGridViewColumn> _shownCols = new List<DataGridViewColumn>();
        private readonly List<DataGridViewColumn> _managed = new List<DataGridViewColumn>();
        private readonly FlatButton _btnAdd, _btnRemove, _btnUp, _btnDown;

        /// <summary>Cấm bật các cột này qua hộp (vd. cột giá vốn khi thiếu quyền Xem giá nhập).</summary>
        internal static void SetLockedColumns(DataGridView grid, IEnumerable<string> columnNames)
        {
            if (grid == null)
                return;
            HashSet<string> set;
            if (Locked.TryGetValue(grid, out set))
                set.Clear();
            else
            {
                set = new HashSet<string>(StringComparer.Ordinal);
                Locked.Add(grid, set);
            }
            if (columnNames != null)
                foreach (string n in columnNames)
                    set.Add(n);
        }

        private sealed class AttachState
        {
            public DataGridView Grid;
            public Action OnChanged;
        }

        private static readonly ConditionalWeakTable<ToolStripItem, AttachState> Attached = new ConditionalWeakTable<ToolStripItem, AttachState>();

        /// <summary>
        /// Biến mục menu "Cột hiển thị" thành mục bấm mở hộp (bỏ menu con có ô tích). Gọi lại nhiều lần (mỗi lần menu mở)
        /// chỉ cập nhật lưới và hàm gọi sau khi đổi; onChanged (nếu có) chạy sau khi bấm Chấp nhận.
        /// </summary>
        internal static void Attach(ToolStripMenuItem item, DataGridView grid, Action onChanged)
        {
            if (item == null)
                return;
            item.DropDownItems.Clear();
            AttachState st;
            if (!Attached.TryGetValue(item, out st))
            {
                st = new AttachState();
                Attached.Add(item, st);
                item.Click += delegate
                {
                    if (Show(st.Grid == null ? null : st.Grid.FindForm(), st.Grid) && st.OnChanged != null)
                        st.OnChanged();
                };
            }
            st.Grid = grid;
            st.OnChanged = onChanged;
            item.Enabled = grid != null && grid.Columns.Count > 0;
        }

        /// <summary>Mở hộp; trả true nếu người dùng bấm Chấp nhận và lưới đã đổi.</summary>
        internal static bool Show(IWin32Window owner, DataGridView grid)
        {
            if (grid == null)
                return false;
            using (var dlg = new ColumnChooserDialog(grid))
                return dlg.ShowDialog(owner) == DialogResult.OK;
        }

        internal ColumnChooserDialog(DataGridView grid)
            : base("Chọn cột hiển thị", "Mời bạn chọn các cột muốn hiển thị trên lưới", 640, 420)
        {
            _grid = grid;
            CaptureDefaults(grid);

            AddButton("Hủy bỏ", null, delegate { DialogResult = DialogResult.Cancel; Close(); });
            FlatButton ok = AddButton("Chấp nhận", "primary", delegate { Accept(); });
            AddButton("Khôi phục", null, delegate { Restore(); });
            AcceptButton = ok;

            float s = Dpi;
            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 4, RowCount = 2 };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 110 * s));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 110 * s));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 26 * s));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            layout.Controls.Add(MakeCaption("Danh sách các cột ẩn"), 0, 0);
            layout.Controls.Add(MakeCaption("Danh sách các cột hiển thị trên lưới"), 2, 0);

            _hidden.Dock = DockStyle.Fill;
            _shown.Dock = DockStyle.Fill;
            _hidden.DoubleClick += delegate { MoveItem(_hidden, _hiddenCols, _shownCols); };
            _shown.DoubleClick += delegate { MoveItem(_shown, _shownCols, _hiddenCols); };
            _hidden.SelectedIndexChanged += delegate { UpdateButtons(); };
            _shown.SelectedIndexChanged += delegate { UpdateButtons(); };
            layout.Controls.Add(_hidden, 0, 1);
            layout.Controls.Add(_shown, 2, 1);

            _btnAdd = MakeSideButton("Thêm >>", delegate { MoveItem(_hidden, _hiddenCols, _shownCols); });
            _btnRemove = MakeSideButton("<< Xóa", delegate { MoveItem(_shown, _shownCols, _hiddenCols); });
            _btnUp = MakeSideButton("Chuyển lên", delegate { Shift(-1); });
            _btnDown = MakeSideButton("Chuyển xuống", delegate { Shift(1); });
            layout.Controls.Add(MakeButtonColumn(_btnAdd, _btnRemove), 1, 1);
            layout.Controls.Add(MakeButtonColumn(_btnUp, _btnDown), 3, 1);
            Body.Controls.Add(layout);

            Populate(false);
        }

        private Label MakeCaption(string text)
        {
            return new Label { Text = text, Dock = DockStyle.Fill, TextAlign = ContentAlignment.BottomLeft, Tag = "muted" };
        }

        private FlatButton MakeSideButton(string text, EventHandler onClick)
        {
            float s = Dpi;
            var b = new FlatButton { Text = text, Size = new Size((int)(96 * s), (int)(34 * s)), Margin = new Padding(0, 0, 0, (int)(10 * s)), Radius = (int)(7 * s) };
            b.Click += onClick;
            return b;
        }

        private Control MakeButtonColumn(FlatButton first, FlatButton second)
        {
            var p = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, Padding = new Padding((int)(7 * Dpi), (int)(40 * Dpi), 0, 0) };
            p.Controls.Add(first);
            p.Controls.Add(second);
            return p;
        }

        private static void CaptureDefaults(DataGridView grid)
        {
            Snapshot snap;
            if (Defaults.TryGetValue(grid, out snap))
                return;
            snap = new Snapshot();
            var cols = new List<DataGridViewColumn>();
            foreach (DataGridViewColumn c in grid.Columns)
                cols.Add(c);
            cols.Sort((a, b) => a.DisplayIndex.CompareTo(b.DisplayIndex));
            foreach (DataGridViewColumn c in cols)
            {
                snap.Visible[c.Name] = c.Visible;
                snap.Order.Add(c.Name);
            }
            Defaults.Add(grid, snap);
        }

        private bool IsManaged(DataGridViewColumn c)
        {
            if (string.IsNullOrEmpty(c.HeaderText))
                return false;
            HashSet<string> locked;
            return !(Locked.TryGetValue(_grid, out locked) && locked.Contains(c.Name) && !c.Visible);
        }

        /// <summary>Nạp hai danh sách từ lưới (hoặc từ bản mặc định khi restore = true).</summary>
        private void Populate(bool restore)
        {
            Snapshot snap = null;
            if (restore)
                Defaults.TryGetValue(_grid, out snap);
            var cols = new List<DataGridViewColumn>();
            foreach (DataGridViewColumn c in _grid.Columns)
                cols.Add(c);
            if (snap != null)
                cols.Sort((a, b) => IndexOf(snap, a).CompareTo(IndexOf(snap, b)));
            else
                cols.Sort((a, b) => a.DisplayIndex.CompareTo(b.DisplayIndex));

            _managed.Clear();
            _hiddenCols.Clear();
            _shownCols.Clear();
            foreach (DataGridViewColumn c in cols)
            {
                if (!IsManaged(c))
                    continue;
                _managed.Add(c);
                bool visible = snap != null && snap.Visible.ContainsKey(c.Name) ? snap.Visible[c.Name] : c.Visible;
                (visible ? _shownCols : _hiddenCols).Add(c);
            }
            Refill(null, null);
        }

        private static int IndexOf(Snapshot snap, DataGridViewColumn c)
        {
            int i = snap.Order.IndexOf(c.Name);
            return i < 0 ? int.MaxValue : i;
        }

        private void Refill(DataGridViewColumn selectIn, ListBox target)
        {
            Fill(_hidden, _hiddenCols);
            Fill(_shown, _shownCols);
            if (selectIn != null && target != null)
            {
                List<DataGridViewColumn> src = target == _hidden ? _hiddenCols : _shownCols;
                int i = src.IndexOf(selectIn);
                if (i >= 0)
                    target.SelectedIndex = i;
            }
            UpdateButtons();
        }

        private static void Fill(ListBox box, List<DataGridViewColumn> cols)
        {
            box.BeginUpdate();
            box.Items.Clear();
            foreach (DataGridViewColumn c in cols)
                box.Items.Add(c.HeaderText);
            box.EndUpdate();
        }

        private void MoveItem(ListBox from, List<DataGridViewColumn> src, List<DataGridViewColumn> dst)
        {
            int i = from.SelectedIndex;
            if (i < 0 || i >= src.Count)
                return;
            DataGridViewColumn c = src[i];
            src.RemoveAt(i);
            if (dst == _shownCols)
                dst.Add(c);
            else
                InsertByOriginalOrder(dst, c);
            Refill(null, null);
            ListBox keep = from;
            if (keep.Items.Count > 0)
                keep.SelectedIndex = Math.Min(i, keep.Items.Count - 1);
        }

        private void InsertByOriginalOrder(List<DataGridViewColumn> list, DataGridViewColumn c)
        {
            int pos = list.Count;
            for (int k = 0; k < list.Count; k++)
                if (_managed.IndexOf(list[k]) > _managed.IndexOf(c)) { pos = k; break; }
            list.Insert(pos, c);
        }

        private void Shift(int delta)
        {
            int i = _shown.SelectedIndex;
            int j = i + delta;
            if (i < 0 || j < 0 || j >= _shownCols.Count)
                return;
            DataGridViewColumn c = _shownCols[i];
            _shownCols.RemoveAt(i);
            _shownCols.Insert(j, c);
            Refill(c, _shown);
        }

        private void UpdateButtons()
        {
            if (_btnAdd == null)
                return;
            _btnAdd.Enabled = _hidden.SelectedIndex >= 0;
            _btnRemove.Enabled = _shown.SelectedIndex >= 0;
            _btnUp.Enabled = _shown.SelectedIndex > 0;
            _btnDown.Enabled = _shown.SelectedIndex >= 0 && _shown.SelectedIndex < _shownCols.Count - 1;
        }

        private void Restore()
        {
            Populate(true);
        }

        private void Accept()
        {
            if (_shownCols.Count == 0)
            {
                Msg.Warning(this, "Phải có ít nhất một cột hiển thị trên lưới.");
                return;
            }
            // Thứ tự mới: cột hiện (theo hộp) rồi cột ẩn, đặt vào đúng các vị trí mà nhóm cột này đang chiếm
            // (các cột ngoài hộp như cột nút bấm giữ nguyên chỗ).
            var all = new List<DataGridViewColumn>();
            foreach (DataGridViewColumn c in _grid.Columns)
                all.Add(c);
            all.Sort((a, b) => a.DisplayIndex.CompareTo(b.DisplayIndex));
            var order = new List<DataGridViewColumn>(_shownCols);
            order.AddRange(_hiddenCols);
            int k = 0;
            for (int i = 0; i < all.Count; i++)
                if (_managed.Contains(all[i]))
                    all[i] = order[k++];
            foreach (DataGridViewColumn c in _hiddenCols)
                c.Visible = false;
            foreach (DataGridViewColumn c in _shownCols)
                c.Visible = true;
            try
            {
                for (int i = 0; i < all.Count; i++)
                    if (all[i].DisplayIndex != i)
                        all[i].DisplayIndex = i;
            }
            catch (InvalidOperationException)
            {
                // Cột cố định (Frozen) không cho đổi chéo ranh giới: giữ trạng thái ẩn/hiện, bỏ qua thứ tự.
            }
            DialogResult = DialogResult.OK;
            Close();
        }

        // Dùng cho kiểm thử.
        internal ListBox HiddenListForTest { get { return _hidden; } }
        internal ListBox ShownListForTest { get { return _shown; } }
        internal void AcceptForTest() { Accept(); }
        internal void MoveToShownForTest(int index) { _hidden.SelectedIndex = index; MoveItem(_hidden, _hiddenCols, _shownCols); }
        internal void MoveToHiddenForTest(int index) { _shown.SelectedIndex = index; MoveItem(_shown, _shownCols, _hiddenCols); }
        internal void ShiftForTest(int index, int delta) { _shown.SelectedIndex = index; Shift(delta); }
        internal void RestoreForTest() { Restore(); }
    }
}
