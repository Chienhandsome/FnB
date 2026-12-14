using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Controls;

namespace Kazuko_FnB.UI
{
    /// <summary>
    /// Đợt V3 của spec style-v8 (docs/specs/style-v8/giao-dien.md §5, giao-dien-them.md §2, §3, §5):
    /// nút thanh công cụ có icon và màu theo việc, ô "Lọc" bên phải, khung thẻ bo góc cho cây / lưới / khung dưới,
    /// cây nhóm vẽ kiểu viên, STT hai chữ số; tách thanh công cụ pane phải nằm gọn trong khung phải (không lấn đầu cây trái).
    /// </summary>
    internal sealed partial class CatalogView
    {
        private readonly Label _filterLabel = new Label { Text = "Lọc", AutoSize = false, TextAlign = ContentAlignment.MiddleRight, Visible = false };
        private readonly PaneHeaderStrip _treeHeader = new PaneHeaderStrip();
        private readonly PaneHeaderStrip _gridHeader = new PaneHeaderStrip();
        private readonly List<Control> _extraTopFilterBars = new List<Control>();
        private CardPanel _treeCard;
        private CardPanel _gridCard;
        private CardPanel _bottomCard;

        internal CardPanel TreeCardForTest { get { return _treeCard; } }
        internal CardPanel GridCardForTest { get { return _gridCard; } }
        internal CardPanel BottomCardForTest { get { return _bottomCard; } }
        internal PaneHeaderStrip TreeHeaderForTest { get { return _treeHeader; } }
        internal PaneHeaderStrip GridHeaderForTest { get { return _gridHeader; } }

        /// <summary>Gọi một lần ở cuối constructor, sau khi mọi chế độ đã dựng control.</summary>
        private void InitStyleV8()
        {
            SetRole(_btnAdd, "plus", "add");
            SetRole(_btnEdit, "view_details", "edit");
            SetRole(_btnRemove, "delete_row", "danger");
            SetRole(_btnExcelAdd, "import", "excel");
            SetRole(_btnExcelImport, "import", "excel");
            SetRole(_btnExcelExport, "export", "excel");
            SetRole(_btnPrint, "print", "print");
            SetRole(_btnPrintBarcode, "print", "print");
            _refresh.Icon = IconCatalog.Named("refresh");

            float s = DeviceDpi / 96f;
            _groupAdd.Tag = "add";
            _groupEdit.Tag = "edit";
            _groupDelete.Tag = "danger";
            _groupAdd.Radius = _groupEdit.Radius = _groupDelete.Radius = (int)Math.Round(6 * s);
            _barTips.SetToolTip(_groupAdd, "Thêm mới");
            _barTips.SetToolTip(_groupEdit, "Chỉnh sửa");
            _barTips.SetToolTip(_groupDelete, "Xóa");
            LayoutGroupBar(true, true, true);
            _groupBar.Visible = false;

            _search.IconGlyph = "";
            _filterLabel.Font = AppFonts.Body(10f);
            _bar.Controls.Add(_filterLabel);

            FilterTree.AttachV8Tree(_tree, delegate { return _theme; });

            _bar.Paint += PaintToolbarSeparator;
            _groupBar.Paint += PaintToolbarSeparator;

            // Gom các thanh lọc phụ (Dock=Top) đang nằm ở _split.Panel2 để xếp ngay dưới _bar trong cùng _gridCard.
            _extraTopFilterBars.Clear();
            foreach (Control c in _split.Panel2.Controls)
            {
                if (c != _grid && c.Dock == DockStyle.Top)
                    _extraTopFilterBars.Add(c);
            }

            _treeCard = WrapChildren(_split.Panel1);
            // Thêm tiêu đề vào đỉnh _treeCard (index cao nhất → dock trên cùng, trên _groupBar và _tree).
            _treeCard.Controls.Add(_treeHeader);

            _gridCard = WrapControl(_grid);
            _gridCard.SuspendLayout();
            foreach (Control fb in _extraTopFilterBars)
            {
                _split.Panel2.Controls.Remove(fb);
                _gridCard.Controls.Add(fb);
            }
            if (_bar.Parent != null)
                _bar.Parent.Controls.Remove(_bar);
            _bar.Dock = DockStyle.Top;
            _gridCard.Controls.Add(_bar);
            _gridCard.Controls.Add(_gridHeader);
            _gridCard.ResumeLayout(true);

            _bottomCard = WrapChildren(_bottom);
            int g = CardGap;
            _split.SplitterWidth = g;
            // Lề ngoài do vùng nội dung của MainForm chừa (MainForm.Content.cs); ở đây chỉ còn khoảng hở giữa các khung.
            UpdateCardGaps();
        }

        private void PaintToolbarSeparator(object sender, PaintEventArgs e)
        {
            var panel = sender as Control;
            if (panel == null || panel.Height <= 1)
                return;
            ThemeTokens t = _theme ?? ThemeManager.Current;
            using (var pen = new Pen(Draw.Mix(t.Border, t.Surface, 0.35f), 1f))
                e.Graphics.DrawLine(pen, 0, panel.Height - 1, panel.Width, panel.Height - 1);
        }

        private void LayoutGroupBar(bool showAdd, bool showEdit, bool showDelete)
        {
            float s = DeviceDpi / 96f;
            int sq = (int)Math.Round(28 * s);
            int top = (_groupBar.Height - sq) / 2;
            int gap = (int)Math.Round(6 * s);
            int x = (int)Math.Round(8 * s);
            _groupAdd.Visible = showAdd;
            if (showAdd)
            {
                _groupAdd.SetBounds(x, top, sq, sq);
                x += sq + gap;
            }
            _groupEdit.Visible = showEdit;
            if (showEdit)
            {
                _groupEdit.SetBounds(x, top, sq, sq);
                x += sq + gap;
            }
            _groupDelete.Visible = showDelete;
            if (showDelete)
                _groupDelete.SetBounds(x, top, sq, sq);
            _groupBar.Visible = showAdd || showEdit || showDelete;
        }

        private int CardGap
        {
            get { return (int)Math.Round(8 * DeviceDpi / 96f); }
        }

        /// <summary>Panel2 không chừa lề ngoài (MainForm đã chừa 8px quanh màn); đồng bộ tiêu đề hai pane.</summary>
        private void UpdateCardGaps()
        {
            var want = new Padding(0);
            if (_split.Panel2.Padding != want)
                _split.Panel2.Padding = want;
            UpdatePaneHeaders();
        }

        private void UpdatePaneHeaders()
        {
            string leftTitle;
            string rightTitle;
            ResolvePaneTitles(out leftTitle, out rightTitle);
            _treeHeader.Title = leftTitle;
            _gridHeader.Title = rightTitle;
        }

        private void ResolvePaneTitles(out string leftTitle, out string rightTitle)
        {
            if (_productMode) { leftTitle = "Nhóm mặt hàng"; rightTitle = "Mặt hàng"; return; }
            if (_roomMode) { leftTitle = "Khu vực"; rightTitle = "Bàn / Phòng"; return; }
            if (_customerMode) { leftTitle = "Nhóm khách hàng"; rightTitle = "Khách hàng"; return; }
            if (_supplierMode) { leftTitle = "Nhóm nhà cung cấp"; rightTitle = "Nhà cung cấp"; return; }
            if (_giftVoucherMode) { leftTitle = "Nhóm phiếu quà tặng"; rightTitle = "Phiếu quà tặng"; return; }
            if (_prepaidCardMode) { leftTitle = "Nhóm thẻ trả trước"; rightTitle = "Thẻ trả trước"; return; }
            if (_wifiPasswordMode) { leftTitle = "Nhóm mật khẩu wifi"; rightTitle = "Mật khẩu wifi"; return; }
            if (_employeeMode) { leftTitle = "Thư mục nhân viên"; rightTitle = "Nhân viên"; return; }
            if (_warehouseMode) { leftTitle = "Nhóm kho hàng"; rightTitle = "Kho hàng"; return; }
            if (_storeMode) { leftTitle = "Nhóm cửa hàng"; rightTitle = "Cửa hàng"; return; }
            if (_promotionMode) { leftTitle = "Nhóm khuyến mại"; rightTitle = "Khuyến mại"; return; }
            if (_shiftMode) { leftTitle = "Nhóm ca làm việc"; rightTitle = "Ca làm việc"; return; }
            if (_rewardPenaltyMode) { leftTitle = "Nhóm thưởng phạt"; rightTitle = "Thưởng phạt"; return; }
            if (_repairNoticeMode) { leftTitle = "Nhóm sửa chữa"; rightTitle = "Thông báo sửa chữa"; return; }

            rightTitle = ShortCatalogTitle(_title);
            leftTitle = string.IsNullOrEmpty(rightTitle)
                ? "Nhóm"
                : "Nhóm " + rightTitle.ToLower(CultureInfo.GetCultureInfo("vi-VN"));
        }

        private static string ShortCatalogTitle(string raw)
        {
            string s = (raw ?? "").Trim();
            const string prefix = "Danh mục ";
            if (s.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) && s.Length > prefix.Length)
            {
                string rest = s.Substring(prefix.Length).Trim();
                if (rest.Length > 0)
                    return char.ToUpper(rest[0], CultureInfo.GetCultureInfo("vi-VN")) + rest.Substring(1);
            }
            return s.Length > 0 ? s : "Danh sách";
        }

        private static void SetRole(FlatButton b, string icon, string tag)
        {
            b.Icon = IconCatalog.Named(icon);
            b.Tag = tag;
        }

        /// <summary>Chuyển mọi control con của <paramref name="parent"/> vào một khung thẻ, giữ nguyên thứ tự dock.</summary>
        private static CardPanel WrapChildren(Control parent)
        {
            var card = new CardPanel { Dock = DockStyle.Fill };
            var kids = new List<Control>();
            foreach (Control c in parent.Controls)
                kids.Add(c);
            parent.SuspendLayout();
            foreach (Control c in kids)
                parent.Controls.Remove(c);
            foreach (Control c in kids)
                card.Controls.Add(c);
            parent.Controls.Add(card);
            parent.ResumeLayout(true);
            return card;
        }

        /// <summary>Bọc một control trong khung thẻ ở đúng vị trí dock cũ của nó.</summary>
        private static CardPanel WrapControl(Control c)
        {
            Control parent = c.Parent;
            var card = new CardPanel { Dock = c.Dock };
            parent.SuspendLayout();
            int idx = parent.Controls.GetChildIndex(c);
            parent.Controls.Remove(c);
            c.Dock = DockStyle.Fill;
            card.Controls.Add(c);
            parent.Controls.Add(card);
            parent.Controls.SetChildIndex(card, idx);
            parent.ResumeLayout(true);
            return card;
        }

        /// <summary>Gọi cuối <see cref="ApplyTheme"/>: phần trong khung thẻ nền Surface, khoảng hở giữa khung nền trang.</summary>
        private void ApplyStyleV8Theme(ThemeTokens t, Color page)
        {
            foreach (CardPanel card in new[] { _treeCard, _gridCard, _bottomCard })
            {
                if (card == null)
                    continue;
                card.ApplyTheme(t);
                card.SurfaceColor = page;
            }
            _treeHeader.ApplyTheme(t);
            _gridHeader.ApplyTheme(t);
            _split.BackColor = page;
            _grid.BorderStyle = BorderStyle.None;
            _tree.BorderStyle = BorderStyle.None;
            _groupBar.BackColor = t.Surface;
            _bar.BackColor = t.Surface;
            _bar.Invalidate();
            _groupBar.Invalidate();
            ThemeApplier.ApplyInput(_search, t, t.Surface, Draw.StrongBorder(t));
            foreach (Control c in _bar.Controls)
            {
                var fb = c as FlatButton;
                if (fb != null)
                {
                    fb.SurfaceColor = t.Surface;
                    fb.Invalidate();
                }
            }
            foreach (FlatButton b in new[] { _groupAdd, _groupEdit, _groupDelete })
            {
                b.SurfaceColor = t.Surface;
                b.Invalidate();
            }
            foreach (Control extra in _extraTopFilterBars)
            {
                extra.BackColor = t.Surface;
                foreach (Control child in extra.Controls)
                {
                    var fb = child as FlatButton;
                    if (fb != null)
                    {
                        fb.SurfaceColor = t.Surface;
                        fb.Invalidate();
                    }
                    else if (child is Label || child is CheckBox)
                    {
                        child.BackColor = t.Surface;
                    }
                }
            }
            _chkVoucherUsableOnly.BackColor = t.Surface;
            _infoTabs.BackColor = t.Surface;
            foreach (TabPage p in _infoTabs.TabPages)
                p.BackColor = t.Surface;
            _filterLabel.BackColor = t.Surface;
            _filterLabel.ForeColor = t.TextMuted;
        }

        /// <summary>Số thứ tự hai chữ số: 0 → "01", 98 → "99", 99 → "100".</summary>
        internal static string FormatRowNumber(int rowIndex)
        {
            return (rowIndex + 1).ToString("00", CultureInfo.InvariantCulture);
        }

        /// <summary>Cập nhật chữ trạng thái lưới trống theo ô Lọc (style-v8-2 P2).</summary>
        private void UpdateGridEmptyText()
        {
            bool hasSearch = !string.IsNullOrWhiteSpace(_search.Text);
            GridEmptyState.SetText(_grid, hasSearch ? "Không tìm thấy kết quả" : GridEmptyState.DefaultText);
        }

        /// <summary>Mép phải dành cho nhãn đếm dòng: dừng trước nhãn "Lọc" khi ô lọc nằm bên phải.</summary>
        private int CountRightEdge(int pad)
        {
            return _filterLabel.Visible ? _filterLabel.Left - pad : _bar.ClientSize.Width - pad;
        }
    }
}
