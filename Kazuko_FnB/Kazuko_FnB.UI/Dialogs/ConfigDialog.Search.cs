using System;
using System.Collections.Generic;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Controls;

namespace Kazuko_FnB.UI.Dialogs
{
    /// <summary>
    /// Lọc ô tìm kiếm có debounce (~300 ms, Enter lọc ngay) và giữ cache dòng control trong _flow
    /// để chỉ ẩn/hiện (Visible) thay vì hủy và dựng lại toàn bộ control mỗi lần lọc hoặc đổi nhóm.
    /// </summary>
    internal sealed partial class ConfigDialog
    {
        private const int SearchDebounceMs = 300;

        private System.Windows.Forms.Timer _searchTimer;
        private bool _suppressSearchDebounce;

        private readonly Dictionary<string, int> _itemOrder = new Dictionary<string, int>(StringComparer.Ordinal);
        private readonly Dictionary<string, Control> _itemRows = new Dictionary<string, Control>(StringComparer.Ordinal);
        private readonly HashSet<string> _visibleRowNames = new HashSet<string>(StringComparer.Ordinal);
        private readonly List<int> _insertedOrders = new List<int>();
        private readonly List<Control> _numberTemplateRows = new List<Control>();
        private Control _printerSetupRow;
        private FlatButton _cachedPrinterSetupButton;
        private bool _printerSetupVisible;
        private int _cachedPageWidth = -1;
        private float _cachedPageScale = -1f;
        private int _cachedFull;
        private int _cachedHalf;

        private void InitSearchAndRowCache()
        {
            _itemOrder.Clear();
            for (int i = 0; i < _vm.AllItems.Count; i++)
                _itemOrder[_vm.AllItems[i].Name] = i;

            _searchTimer = new System.Windows.Forms.Timer { Interval = SearchDebounceMs };
            _searchTimer.Tick += OnSearchTimerTick;
            _search.TextChanged += OnSearchTextChanged;
            _search.KeyDown += OnSearchKeyDown;
        }

        private void OnSearchTextChanged(object sender, EventArgs e)
        {
            if (_suppressSearchDebounce || _searchTimer == null)
                return;
            _searchTimer.Stop();
            _searchTimer.Start();
        }

        private void OnSearchKeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.Handled = true;
                e.SuppressKeyPress = true;
                ApplySearchImmediately();
            }
        }

        private void OnSearchTimerTick(object sender, EventArgs e)
        {
            if (_searchTimer != null)
                _searchTimer.Stop();
            if (IsDisposed || Disposing)
                return;
            ShowCurrent();
        }

        private void ApplySearchImmediately()
        {
            if (_searchTimer != null)
                _searchTimer.Stop();
            if (!IsDisposed && !Disposing)
                ShowCurrent();
        }

        private void SetSearchTextWithoutDebounce(string text)
        {
            _suppressSearchDebounce = true;
            try
            {
                if (_searchTimer != null)
                    _searchTimer.Stop();
                _search.Text = text ?? "";
            }
            finally
            {
                _suppressSearchDebounce = false;
            }
        }

        private void DisposeSearchTimer()
        {
            if (_searchTimer == null)
                return;
            _searchTimer.Stop();
            _searchTimer.Tick -= OnSearchTimerTick;
            _searchTimer.Dispose();
            _searchTimer = null;
        }

        private void ShowConfigItems(List<ConfigItem> items, bool showPrinterSetup = false)
        {
            _building = true;
            _flow.SuspendLayout();
            _flow.AutoScroll = false;
            try
            {
                ClearTransientPages();

                float s = PageScale;
                EnsureRowCacheLayout(s);

                ThemeTokens tokens = ThemeManager.Current;
                if (showPrinterSetup)
                {
                    if (_printerSetupRow == null)
                    {
                        _printerSetupRow = BuildPrinterSetupRow(_cachedFull, s);
                        _cachedPrinterSetupButton = _btnPrinterSetup;
                        _printerSetupVisible = true;
                        _flow.Controls.Add(_printerSetupRow);
                        _flow.Controls.SetChildIndex(_printerSetupRow, 0);
                        ThemeApplier.Apply(_printerSetupRow, tokens, tokens.Surface);
                        HookTouchKeyboard(_printerSetupRow);
                    }
                    else if (!_printerSetupVisible)
                    {
                        _printerSetupRow.Visible = true;
                        _printerSetupVisible = true;
                    }
                    _btnPrinterSetup = _cachedPrinterSetupButton;
                }
                else
                {
                    if (_printerSetupRow != null && _printerSetupVisible)
                    {
                        _printerSetupRow.Visible = false;
                        _printerSetupVisible = false;
                    }
                    _btnPrinterSetup = null;
                }

                var wantNames = new HashSet<string>(StringComparer.Ordinal);
                foreach (ConfigItem it in items)
                    wantNames.Add(it.Name);

                // Theo dõi trạng thái hiển thị bằng _visibleRowNames thay vì getter Control.Visible
                // vì Control.Visible luôn trả false khi form chưa Show().
                foreach (KeyValuePair<string, Control> kv in _itemRows)
                {
                    if (!wantNames.Contains(kv.Key) && _visibleRowNames.Contains(kv.Key))
                    {
                        kv.Value.Visible = false;
                        _visibleRowNames.Remove(kv.Key);
                    }
                }

                foreach (ConfigItem it in items)
                {
                    Control row;
                    if (!_itemRows.TryGetValue(it.Name, out row))
                    {
                        row = BuildRow(it, _cachedFull, _cachedHalf, s);
                        _itemRows[it.Name] = row;
                        _visibleRowNames.Add(it.Name);
                        _flow.Controls.Add(row);
                        PlaceCachedRowInOrder(it.Name, row);
                        ThemeApplier.Apply(row, tokens, tokens.Surface);
                        HookTouchKeyboard(row);
                    }
                    else if (!_visibleRowNames.Contains(it.Name))
                    {
                        row.Visible = true;
                        _visibleRowNames.Add(it.Name);
                    }
                }
            }
            finally
            {
                _flow.AutoScroll = true;
                _flow.ResumeLayout(true);
                _building = false;
            }
        }

        private void EnsureRowCacheLayout(float s)
        {
            if (_cachedPageWidth == _pageWidth && Math.Abs(_cachedPageScale - s) <= 0.001f)
                return;
            ClearCachedRows();
            _cachedPageWidth = _pageWidth;
            _cachedPageScale = s;
            _cachedFull = _pageWidth - (int)(8 * s);
            _cachedHalf = _cachedFull / 2 - (int)(4 * s);
            _pageLabelW = PageLabelWidth(_vm.AllItems, _cachedFull, s);
        }

        private void PlaceCachedRowInOrder(string itemName, Control row)
        {
            int order;
            if (!_itemOrder.TryGetValue(itemName, out order))
                return;
            int pos = _insertedOrders.BinarySearch(order);
            int insertIdx = pos < 0 ? ~pos : pos;
            _insertedOrders.Insert(insertIdx, order);
            int controlIdx = (_printerSetupRow != null ? 1 : 0) + insertIdx;
            if (controlIdx < _flow.Controls.Count - 1)
                _flow.Controls.SetChildIndex(row, controlIdx);
        }

        private void HideCachedRows()
        {
            if (_printerSetupRow != null && _printerSetupVisible)
            {
                _printerSetupRow.Visible = false;
                _printerSetupVisible = false;
            }
            _btnPrinterSetup = null;
            foreach (KeyValuePair<string, Control> kv in _itemRows)
            {
                if (_visibleRowNames.Contains(kv.Key))
                {
                    kv.Value.Visible = false;
                    _visibleRowNames.Remove(kv.Key);
                }
            }
        }

        private void ClearTransientPages()
        {
            if (_templatePage != null)
            {
                _flow.Controls.Remove(_templatePage);
                _templatePage.Dispose();
                _templatePage = null;
            }
            if (_numberTemplateRows.Count > 0)
            {
                foreach (Control row in _numberTemplateRows)
                {
                    _flow.Controls.Remove(row);
                    row.Dispose();
                }
                _numberTemplateRows.Clear();
                _numBoxes.Clear();
                _numButtons.Clear();
                _numLabels.Clear();
            }
        }

        private void ClearCachedRows()
        {
            if (_printerSetupRow != null)
            {
                _flow.Controls.Remove(_printerSetupRow);
                _printerSetupRow.Dispose();
                _printerSetupRow = null;
                _cachedPrinterSetupButton = null;
                _printerSetupVisible = false;
                _btnPrinterSetup = null;
            }
            foreach (KeyValuePair<string, Control> kv in _itemRows)
            {
                _flow.Controls.Remove(kv.Value);
                DisposeRowImages(kv.Value);
                kv.Value.Dispose();
            }
            _itemRows.Clear();
            _visibleRowNames.Clear();
            _insertedOrders.Clear();
        }

        private static void DisposeRowImages(Control row)
        {
            foreach (Control child in row.Controls)
            {
                var pic = child as PictureBox;
                if (pic != null && pic.Image != null)
                {
                    pic.Image.Dispose();
                    pic.Image = null;
                }
            }
        }
    }
}
