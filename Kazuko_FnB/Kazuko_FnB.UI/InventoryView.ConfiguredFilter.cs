using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Theme;

namespace Kazuko_FnB.UI
{
    /// <summary>
    /// Cột lọc theo cấu hình (bánh răng) của Tồn kho và Tồn nhiều kho. App gốc không có ở hai màn này;
    /// Chiến chốt 16/12: mọi tiêu chí (kể cả Kho, ngày, ô tích) đều thêm, bỏ, đổi thứ tự được, thêm được cột mặt hàng,
    /// lưu riêng ở SFORM "Tồn kho" (không ảnh hưởng Danh mục mặt hàng).
    /// </summary>
    internal sealed partial class InventoryView
    {
        private const string FilterWarehouse = "_KHO";
        private const string FilterAsOf = "_TONDENNGAY";
        private const string FilterType = "_LOAIHANG";
        private const string FilterSearch = "_TIMKIEM";
        private const string FilterBelowMin = "_DUOITOITHIEU";
        private const string FilterHideZero = "_ANTON0";

        private DocumentListFilter _filter;

        /// <summary>Đang nạp dữ liệu hoặc đang dựng lại ô: đổi giá trị không được kéo theo đọc lại.</summary>
        private bool Busy
        {
            get { return _loading || (_filter != null && _filter.Panel.IsBuilding); }
        }

        private static List<CatalogFilterColumn> BuiltInFilters()
        {
            // Id cố định: đã ghi vào cấu hình thì không được đổi.
            return new List<CatalogFilterColumn>
            {
                BuiltIn("8b0c2f4e-5a51-4d0e-9d6a-1c1a6f3a0001", FilterWarehouse, "Kho", CatalogFilterKind.Choice),
                BuiltIn("8b0c2f4e-5a51-4d0e-9d6a-1c1a6f3a0002", FilterAsOf, "Tồn đến ngày", CatalogFilterKind.Text),
                BuiltIn("8b0c2f4e-5a51-4d0e-9d6a-1c1a6f3a0003", FilterType, "Loại hàng", CatalogFilterKind.Choice),
                BuiltIn("8b0c2f4e-5a51-4d0e-9d6a-1c1a6f3a0004", FilterSearch, "Tìm kiếm", CatalogFilterKind.Text),
                BuiltIn("8b0c2f4e-5a51-4d0e-9d6a-1c1a6f3a0005", FilterBelowMin, "Chỉ hiện hàng dưới mức tồn tối thiểu", CatalogFilterKind.Flag),
                BuiltIn("8b0c2f4e-5a51-4d0e-9d6a-1c1a6f3a0006", FilterHideZero, "Ẩn hàng tồn 0", CatalogFilterKind.Flag)
            };
        }

        private static CatalogFilterColumn BuiltIn(string id, string name, string caption, CatalogFilterKind kind)
        {
            return new CatalogFilterColumn
            {
                ColId = id,
                ColumnName = name,
                TableName = "DMATHANG",
                TableCaption = InventoryConstants.FunctionName,
                Caption = caption,
                Kind = kind,
                IsBuiltIn = true
            };
        }

        /// <summary>Dựng cột trái: tiêu đề kèm bánh răng, các ô theo cấu hình, dòng ngày chốt, rồi cây nhóm.</summary>
        private void BuildConfiguredColumn(Label title, float s)
        {
            string function = InventoryConstants.FunctionName;
            _filter = new DocumentListFilter(this, _session.DatabasePath, "DMATHANG", function,
                AppSession.Can(_session, function, RoleModes.Edit), function);
            _filter.BuiltIns = BuiltInFilters();
            CatalogFilterPanel panel = _filter.Panel;
            panel.Dock = DockStyle.Top;
            panel.LabelRatio = 0.4f; // nhãn ngắn, chừa chỗ cho ô tìm kiếm và ô kho
            panel.ReservedSiblingHeight = (int)(212 * s); // tiêu đề trên, dòng ngày chốt, tiêu đề cây và phần cây tối thiểu
            panel.BindControl(FilterWarehouse, _warehouse, ResetWarehouse);
            panel.BindControl(FilterAsOf, _dtAsOf, delegate { _dtAsOf.Value = ServerClock.Today; });
            panel.BindControl(FilterType, _productType, delegate
            {
                if (_productType.Items.Count > 0)
                    _productType.SelectedIndex = 0;
            });
            panel.BindControl(FilterSearch, _txtSearch, delegate { _txtSearch.Text = ""; });
            panel.BindControl(FilterBelowMin, _chkBelowMin, delegate { _chkBelowMin.Checked = false; });
            panel.BindControl(FilterHideZero, _chkHideZero, delegate { _chkHideZero.Checked = false; });
            panel.FilterKeyDown += OnKeyDown;
            panel.CriteriaChanged += delegate { if (!Busy) ApplyLocalFilter(); };
            _filter.Configured += delegate { ReloadStock(); ApplyTheme(ThemeManager.Current); };

            var note = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                ColumnCount = 1,
                RowCount = 2,
                Padding = new Padding((int)(8 * s), 0, (int)(8 * s), (int)(4 * s)),
                Height = (int)(50 * s)
            };
            note.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            note.RowStyles.Add(new RowStyle(SizeType.Absolute, 24 * s));
            note.RowStyles.Add(new RowStyle(SizeType.Absolute, 22 * s));
            note.Controls.Add(_lblCutoff, 0, 0);
            note.Controls.Add(_lblPriceNote, 0, 1);

            _split.Panel1.Controls.Add(_tree);
            _split.Panel1.Controls.Add(_treeTitle);
            _split.Panel1.Controls.Add(note);
            _split.Panel1.Controls.Add(panel);
            _split.Panel1.Controls.Add(title);
            _tree.BringToFront();

            title.Width = (int)(300 * s); // để nút bánh răng neo đúng mép phải trước khi được dock
            _filter.AttachGear(title);
            _filter.Load();
            _split.Panel1.SizeChanged += delegate { panel.FitHeight(); }; // lúc dựng màn cột trái chưa có cỡ thật
        }

        private void ResetWarehouse()
        {
            string target = _allWarehousesMode
                ? InventoryConstants.AllWarehousesId
                : _service.ResolveDefaultWarehouseId(_allowedWarehouses);
            for (int i = 0; i < _warehouse.Items.Count; i++)
            {
                var item = _warehouse.Items[i] as LookupItem;
                if (item != null && string.Equals(item.Id, target, StringComparison.Ordinal))
                {
                    _warehouse.SelectedIndex = i;
                    return;
                }
            }
        }
    }
}
