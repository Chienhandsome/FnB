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
    /// cây nhóm vẽ kiểu viên, STT hai chữ số.
    /// </summary>
    internal sealed partial class CatalogView
    {
        private readonly Label _filterLabel = new Label { Text = "Lọc", AutoSize = false, TextAlign = ContentAlignment.MiddleRight, Visible = false };
        private CardPanel _treeCard;
        private CardPanel _gridCard;
        private CardPanel _bottomCard;

        internal CardPanel TreeCardForTest { get { return _treeCard; } }
        internal CardPanel GridCardForTest { get { return _gridCard; } }
        internal CardPanel BottomCardForTest { get { return _bottomCard; } }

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

            _treeCard = WrapChildren(_split.Panel1);
            _gridCard = WrapControl(_grid);
            _bottomCard = WrapChildren(_bottom);
            int g = CardGap;
            _split.SplitterWidth = g;
            // Lề ngoài do vùng nội dung của MainForm chừa (MainForm.Content.cs); ở đây chỉ còn khoảng hở giữa các khung.
            UpdateCardGaps();
        }

        private void LayoutGroupBar(bool showAdd, bool showEdit, bool showDelete)
        {
            float s = DeviceDpi / 96f;
            int sq = (int)Math.Round(26 * s);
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

        /// <summary>Panel2 không chừa lề ngoài (MainForm đã chừa 8px quanh màn).</summary>
        private void UpdateCardGaps()
        {
            var want = new Padding(0);
            if (_split.Panel2.Padding != want)
                _split.Panel2.Padding = want;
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
            _split.BackColor = page;
            _grid.BorderStyle = BorderStyle.None;
            _tree.BorderStyle = BorderStyle.None;
            _groupBar.BackColor = t.Surface;
            foreach (FlatButton b in new[] { _groupAdd, _groupEdit, _groupDelete })
            {
                b.SurfaceColor = t.Surface;
                b.Invalidate();
            }
            _infoTabs.BackColor = t.Surface;
            foreach (TabPage p in _infoTabs.TabPages)
                p.BackColor = t.Surface;
            _filterLabel.BackColor = page;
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
