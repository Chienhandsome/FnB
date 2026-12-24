using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.UI.Controls;

namespace Kazuko_FnB.UI
{
    /// <summary>
    /// Phần mở rộng thanh chân (Thêm / Sửa / Tải / Danh mục) của <see cref="LookupCombo"/>.
    /// Khi <see cref="CatalogLink"/> là null, combo chạy hoàn toàn theo hành vi mặc định, không tạo popup tùy biến.
    /// </summary>
    internal sealed partial class LookupCombo
    {
        private const int WM_LBUTTONDOWN = 0x0201;
        private const int WM_LBUTTONDBLCLK = 0x0203;
        private const int CB_SHOWDROPDOWN = 0x014F;

        private LookupCatalogLink _catalogLink;
        private LookupFooterPopup _popup;
        private bool _readOnly;
        private bool _suppressSelectionEvents;
        private int _lastDeactivateCloseTick;
        private bool _closedByDeactivate;

        /// <summary>Liên kết danh mục; null = không có thanh chân, giữ nguyên combo mặc định.</summary>
        public LookupCatalogLink CatalogLink
        {
            get { return _catalogLink; }
            set
            {
                _catalogLink = value;
                if (_catalogLink == null && _popup != null)
                {
                    _popup.ClosePopup(false);
                    _popup.Dispose();
                    _popup = null;
                }
            }
        }

        /// <summary>Hàm tra ảnh (icon) theo từng mục để vẽ trong danh sách xổ tùy biến; null = không hiện icon.</summary>
        public Func<LookupItem, Image> ItemIconResolver { get; set; }

        /// <summary>Chế độ chỉ đọc: không xổ danh sách, không nhận gõ phím thay đổi.</summary>
        public bool ReadOnly
        {
            get { return _readOnly; }
            set
            {
                _readOnly = value;
                if (_readOnly && IsPopupOpen)
                    ClosePopup(false);
            }
        }

        internal LookupFooterPopup PopupForTest
        {
            get { return _popup; }
        }

        private bool HasFooter
        {
            get { return _catalogLink != null && Enabled && !_readOnly; }
        }

        internal bool IsPopupOpen
        {
            get { return _popup != null && !_popup.IsDisposed && _popup.Visible; }
        }

        internal void OpenPopup()
        {
            if (!HasFooter)
                return;
            EnsurePopup();
            _popup.SyncFromCombo(_catalogLink);
            _popup.ShowForOwner(FindForm());
        }

        internal void ClosePopup()
        {
            ClosePopup(false);
        }

        private void ClosePopup(bool returnFocus)
        {
            if (_popup != null && !_popup.IsDisposed && _popup.Visible)
                _popup.ClosePopup(false);
            if (returnFocus && !IsDisposed && CanFocus)
                Focus();
        }

        private void EnsurePopup()
        {
            if (_popup != null && !_popup.IsDisposed)
                return;
            _popup = new LookupFooterPopup(this);
            _popup.ItemPicked += OnPopupItemPicked;
            _popup.AddClicked += delegate { HandleAddAction(); };
            _popup.EditClicked += delegate { HandleEditAction(); };
            _popup.ReloadClicked += delegate { HandleReloadAction(); };
            _popup.CatalogClicked += delegate { HandleCatalogAction(); };
            _popup.PopupClosed += OnPopupClosed;
        }

        private void OnPopupClosed(bool byDeactivate)
        {
            _closedByDeactivate = byDeactivate;
            if (byDeactivate)
                _lastDeactivateCloseTick = Environment.TickCount;
            if (byDeactivate && !Focused)
                ClearUnmatchedText();
        }

        private void OnPopupItemPicked(int index)
        {
            if (index >= 0 && index < Items.Count)
                SelectedIndex = index;
            if (!IsDisposed && CanFocus)
                Focus();
        }

        private bool WasJustClosedByDeactivate()
        {
            if (!_closedByDeactivate)
                return false;
            int elapsed = unchecked(Environment.TickCount - _lastDeactivateCloseTick);
            return elapsed >= 0 && elapsed < 250;
        }

        private void TogglePopupFromArrow()
        {
            if (IsPopupOpen)
            {
                ClosePopup(true);
                return;
            }
            if (WasJustClosedByDeactivate())
            {
                _closedByDeactivate = false;
                if (CanFocus)
                    Focus();
                return;
            }
            Focus();
            OpenPopup();
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == WM_LBUTTONDOWN || m.Msg == WM_LBUTTONDBLCLK)
            {
                if (_readOnly)
                    return;
                if (HasFooter)
                {
                    TogglePopupFromArrow();
                    return;
                }
            }
            else if (m.Msg == CB_SHOWDROPDOWN)
            {
                if (_readOnly)
                    return;
                if (HasFooter)
                {
                    if (m.WParam != IntPtr.Zero)
                        OpenPopup();
                    else
                        ClosePopup(false);
                    return;
                }
            }
            base.WndProc(ref m);
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (_readOnly)
            {
                if (keyData == Keys.F4 || keyData == (Keys.Alt | Keys.Down) || keyData == (Keys.Alt | Keys.Up)
                    || keyData == Keys.Up || keyData == Keys.Down || keyData == Keys.PageUp || keyData == Keys.PageDown
                    || keyData == Keys.Delete || keyData == Keys.Back)
                    return true;
                return base.ProcessCmdKey(ref msg, keyData);
            }

            if (HasFooter)
            {
                if (keyData == Keys.F4 || keyData == (Keys.Alt | Keys.Down))
                {
                    if (IsPopupOpen)
                        ClosePopup(true);
                    else
                        OpenPopup();
                    return true;
                }
                if (keyData == (Keys.Alt | Keys.Up) && IsPopupOpen)
                {
                    ClosePopup(true);
                    return true;
                }
                if (keyData == Keys.Escape && IsPopupOpen)
                {
                    ClosePopup(true);
                    return true;
                }
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        protected override void OnKeyPress(KeyPressEventArgs e)
        {
            if (_readOnly)
            {
                e.Handled = true;
                return;
            }
            base.OnKeyPress(e);
        }

        protected override void OnSelectedIndexChanged(EventArgs e)
        {
            if (_suppressSelectionEvents)
                return;
            base.OnSelectedIndexChanged(e);
        }

        /// <summary>Mục có tên trùng chữ đang gõ (bỏ khoảng trắng hai đầu, không phân biệt hoa thường); null nếu không có.</summary>
        private LookupItem FindItemByText()
        {
            string typed = (Text ?? "").Trim();
            if (typed.Length == 0)
                return null;
            foreach (object o in Items)
            {
                var item = o as LookupItem;
                if (item != null && string.Equals((item.Name ?? "").Trim(), typed, StringComparison.CurrentCultureIgnoreCase))
                    return item;
            }
            return null;
        }

        /// <summary>Chữ gõ trùng tên một mục mà combo chưa chọn: chọn mục đó (phát SelectedIndexChanged như khi chọn tay).</summary>
        private void CommitTypedText()
        {
            if (SelectedItem != null)
                return;
            LookupItem item = FindItemByText();
            if (item != null)
                SelectedItem = item;
        }

        private void ClearUnmatchedText()
        {
            CommitTypedText();
            if (SelectedItem == null && !string.IsNullOrEmpty(Text))
            {
                Text = "";
                SelectedIndex = -1;
            }
        }

        // ------------------------------------------------------------------ Hành vi 4 nút

        private void HandleAddAction()
        {
            LookupCatalogLink link = _catalogLink;
            if (link == null || !link.ResolveCanAdd())
                return;
            ClosePopup(false);
            if (link.OpenAdd == null)
                return;

            string addedId = link.OpenAdd(FindForm());
            if (!string.IsNullOrEmpty(addedId))
            {
                IList<LookupItem> items = TryLoadItems(link);
                if (items != null)
                {
                    ReplaceItemsAndSelect(items, addedId);
                    ReloadSiblingsWithSameCatalog(link.CatalogKey, items);
                }
            }
            if (!IsDisposed && CanFocus)
                Focus();
        }

        private void HandleEditAction()
        {
            LookupCatalogLink link = _catalogLink;
            string selectedId = SelectedId;
            if (link == null || string.IsNullOrWhiteSpace(selectedId)
                || !link.IsEditableItem(selectedId) || !link.ResolveCanEdit())
                return;
            ClosePopup(false);
            if (link.OpenEdit == null)
                return;

            link.OpenEdit(FindForm(), selectedId);

            IList<LookupItem> items = TryLoadItems(link);
            if (items != null)
            {
                ReplaceItemsAndSelect(items, selectedId);
                ReloadSiblingsWithSameCatalog(link.CatalogKey, items);
            }
            if (!IsDisposed && CanFocus)
                Focus();
        }

        private void HandleReloadAction()
        {
            LookupCatalogLink link = _catalogLink;
            if (link == null)
                return;
            string previousId = SelectedId;
            IList<LookupItem> items = TryLoadItems(link);
            if (items == null)
            {
                ClosePopup(false);
                return;
            }
            ReplaceItemsAndSelect(items, previousId);
            if (IsPopupOpen)
                _popup.SyncFromCombo(link);
        }

        private void HandleCatalogAction()
        {
            LookupCatalogLink link = _catalogLink;
            if (link == null || !link.ResolveCanView())
                return;
            ClosePopup(false);
            if (link.OpenCatalog == null)
                return;

            string previousId = SelectedId;
            link.OpenCatalog(FindForm());

            IList<LookupItem> items = TryLoadItems(link);
            if (items != null)
            {
                ReplaceItemsAndSelect(items, previousId);
                ReloadSiblingsWithSameCatalog(link.CatalogKey, items);
            }
            if (!IsDisposed && CanFocus)
                Focus();
        }

        private IList<LookupItem> TryLoadItems(LookupCatalogLink link)
        {
            if (link == null || link.LoadItems == null)
                return null;
            try
            {
                IList<LookupItem> loaded = link.LoadItems();
                return loaded ?? new List<LookupItem>();
            }
            catch (Exception ex)
            {
                ClosePopup(false);
                Msg.Error(FindForm(), "Không tải được danh sách: " + UserError.Text(ex));
                return null;
            }
        }

        /// <summary>
        /// Thay danh sách mục và chọn lại <paramref name="targetId"/>; chỉ bắn SelectedIndexChanged/ValueChanged
        /// khi Id đang chọn thực sự thay đổi (tránh đánh dấu sai trạng thái "có thay đổi" của dialog).
        /// </summary>
        /// <summary>
        /// Như SetItems rồi SelectId, nhưng danh sách không đổi thì giữ các mục đang có: nạp lại làm ô chọn
        /// tạo lại cửa sổ và danh sách gợi ý, mất khoảng 20 ms dù chỉ vài mục.
        /// </summary>
        internal void SetItemsAndSelect(IList<LookupItem> items, string id)
        {
            if (!HasSameItems(items))
                SetItems(items);
            else
            {
                // Luôn bỏ chữ đang gõ dở, như khi nạp lại. Không so bằng Text được: còn mục đang chọn thì
                // Text trả tên mục đó chứ không phải chữ đang hiện trong ô.
                SelectedIndex = -1;
                Text = "";
            }
            SelectId(id);
        }

        private bool HasSameItems(IList<LookupItem> items)
        {
            if (items == null || items.Count != Items.Count)
                return false;
            for (int i = 0; i < items.Count; i++)
            {
                var old = Items[i] as LookupItem;
                if (old == null || !string.Equals(old.Id, items[i].Id, StringComparison.Ordinal)
                    || !string.Equals(old.Name, items[i].Name, StringComparison.Ordinal)
                    || !string.Equals(old.Address, items[i].Address, StringComparison.Ordinal))
                    return false;
            }
            return true;
        }

        private void ReplaceItemsAndSelect(IList<LookupItem> items, string targetId)
        {
            string oldId = SelectedId;
            int foundIndex = -1;
            _suppressSelectionEvents = true;
            try
            {
                BeginUpdate();
                Items.Clear();
                for (int i = 0; i < items.Count; i++)
                {
                    LookupItem item = items[i];
                    Items.Add(item);
                    if (foundIndex < 0 && targetId != null && string.Equals(item.Id, targetId, StringComparison.Ordinal))
                        foundIndex = i;
                }
                EndUpdate();

                if (foundIndex >= 0)
                {
                    SelectedIndex = foundIndex;
                }
                else if (items.Count > 0 && _catalogLink != null && string.IsNullOrEmpty(items[0].Id) && !_catalogLink.IsEditableItem(items[0].Id))
                {
                    SelectedIndex = 0;
                }
                else
                {
                    SelectedIndex = -1;
                    Text = "";
                }
            }
            finally
            {
                _suppressSelectionEvents = false;
            }

            string newId = SelectedId;
            if (!string.Equals(oldId, newId, StringComparison.Ordinal))
                OnSelectedIndexChanged(EventArgs.Empty);
        }

        private void ReloadSiblingsWithSameCatalog(string catalogKey, IList<LookupItem> items)
        {
            if (string.IsNullOrEmpty(catalogKey) || items == null)
                return;
            Form form = FindForm();
            if (form == null)
                return;
            ReloadSiblingsRecursive(form, catalogKey, items);
        }

        private void ReloadSiblingsRecursive(Control parent, string catalogKey, IList<LookupItem> items)
        {
            foreach (Control child in parent.Controls)
            {
                var other = child as LookupCombo;
                if (other != null && other != this && other._catalogLink != null
                    && string.Equals(other._catalogLink.CatalogKey, catalogKey, StringComparison.OrdinalIgnoreCase))
                {
                    IList<LookupItem> otherItems = (other._catalogLink.LoadItems != null
                        && (_catalogLink == null || !ReferenceEquals(other._catalogLink.LoadItems, _catalogLink.LoadItems)))
                        ? other.TryLoadItems(other._catalogLink)
                        : items;
                    if (otherItems != null)
                        other.ReplaceItemsAndSelect(otherItems, other.SelectedId);
                }
                if (child.HasChildren)
                    ReloadSiblingsRecursive(child, catalogKey, items);
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && _popup != null)
            {
                _popup.Dispose();
                _popup = null;
            }
            base.Dispose(disposing);
        }
    }
}
