using System;
using System.Collections.Generic;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.UI.Controls;
using Kazuko_FnB.UI.Dialogs;

namespace Kazuko_FnB.UI
{
    /// <summary>
    /// Phần mở hộp "Thêm nhanh mặt hàng từ Excel" trên <see cref="CatalogView"/> (docs/specs/nhap-excel.md §3).
    /// Chỉ áp cho chế độ mặt hàng (_productMode) và quyền Thêm của "Danh mục mặt hàng".
    /// </summary>
    internal sealed partial class CatalogView
    {
        internal Func<ProductQuickAddDialog, DialogResult> ProductQuickAddOpenerForTest { get; set; }
        internal Func<RecipeImportChoiceDialog, DialogResult> RecipeImportOpenerForTest { get; set; }
        internal Func<ProductQuickUpdateDialog, DialogResult> ProductQuickUpdateOpenerForTest { get; set; }
        internal ThemedContextMenu ProductGridMenuForTest { get { return _gridMenu; } }
        internal FlatButton ExcelImportButtonForTest { get { return _btnExcelImport; } }

        internal List<string> GetVisibleProductHeadersForTest()
        {
            return CollectVisibleProductHeaders();
        }

        internal void OpenProductQuickAddExcel()
        {
            if (!_productMode || !_canAdd)
                return;
            if (!AppSession.Can(ProductText.FunctionName, RoleModes.Add))
                return;
            if (AppSession.Current == null || string.IsNullOrEmpty(AppSession.Current.DatabasePath))
                return;

            List<string> visibleHeaders = CollectVisibleProductHeaders();
            using (var dlg = new ProductQuickAddDialog(AppSession.Current, visibleHeaders))
            {
                DialogResult res = ProductQuickAddOpenerForTest != null
                    ? ProductQuickAddOpenerForTest(dlg)
                    : dlg.ShowDialog(this);
                if (res == DialogResult.OK && dlg.SaveResult != null && dlg.SaveResult.Ok)
                    Reload();
            }
        }

        internal void OpenRecipeImportExcel()
        {
            if (!_productMode || !_canEdit)
                return;
            if (!RecipeImportService.CanImport(AppSession.Current))
                return;
            if (AppSession.Current == null || string.IsNullOrEmpty(AppSession.Current.DatabasePath))
                return;

            using (var dlg = new RecipeImportChoiceDialog(AppSession.Current))
            {
                DialogResult res = RecipeImportOpenerForTest != null
                    ? RecipeImportOpenerForTest(dlg)
                    : dlg.ShowDialog(this);
                if (res == DialogResult.OK && dlg.SaveResult != null && dlg.SaveResult.Ok)
                    Reload();
            }
        }

        internal void OpenProductQuickUpdateExcel()
        {
            if (!_productMode || !_canEdit)
                return;
            if (!ProductQuickUpdateService.CanEdit(AppSession.Current))
                return;
            if (AppSession.Current == null || string.IsNullOrEmpty(AppSession.Current.DatabasePath))
                return;

            using (var dlg = new ProductQuickUpdateDialog(AppSession.Current))
            {
                DialogResult res = ProductQuickUpdateOpenerForTest != null
                    ? ProductQuickUpdateOpenerForTest(dlg)
                    : dlg.ShowDialog(this);
                if (res == DialogResult.OK && dlg.SaveResult != null && dlg.SaveResult.Ok)
                    Reload();
            }
        }

        private List<string> CollectVisibleProductHeaders()
        {
            var cols = new List<DataGridViewColumn>();
            for (int i = 0; i < _grid.Columns.Count; i++)
            {
                DataGridViewColumn col = _grid.Columns[i];
                if (!col.Visible)
                    continue;
                // Không bao giờ đưa cột giá nhập vào mẫu khi người dùng thiếu quyền xem giá.
                if (!_canViewBuyPrice && string.Equals(col.Name, "p_buy", StringComparison.OrdinalIgnoreCase))
                    continue;
                cols.Add(col);
            }
            cols.Sort(delegate (DataGridViewColumn a, DataGridViewColumn b)
            {
                int d = a.DisplayIndex.CompareTo(b.DisplayIndex);
                return d != 0 ? d : a.Index.CompareTo(b.Index);
            });
            var headers = new List<string>(cols.Count);
            for (int i = 0; i < cols.Count; i++)
                headers.Add(cols[i].HeaderText ?? "");
            return headers;
        }
    }
}
