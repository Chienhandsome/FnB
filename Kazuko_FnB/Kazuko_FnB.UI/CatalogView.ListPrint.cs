using System;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.UI.Printing;

namespace Kazuko_FnB.UI
{
    /// <summary>
    /// Phần "In danh sách" đợt 1 của <see cref="CatalogView"/> (docs/specs/in-danh-sach.md):
    /// nối nút "In" trên thanh công cụ và mục chuột phải "In danh sách" của Danh mục mặt hàng (_productMode).
    /// Các danh mục khác giữ nguyên thông báo chưa hỗ trợ.
    /// </summary>
    internal sealed partial class CatalogView
    {
        private readonly ListPrintCoordinator _listPrint = new ListPrintCoordinator();

        internal IPrintOutputHandler ListPrintOutputForTest { get; set; }
        internal Func<ListPrintConfigDialog, DialogResult> ListPrintDialogOpenerForTest { get; set; }
        internal Func<string, PrintTemplateRecord> ListPrintTemplateLoaderForTest { get; set; }
        internal string LastListPrintMessageForTest { get; private set; }

        internal bool PrintProductList()
        {
            if (!_productMode)
                return false;

            LastListPrintMessageForTest = null;
            string[] excludedCols = _canViewBuyPrice ? null : new[] { "p_buy" };
            return _listPrint.Print(
                this,
                _btnPrint,
                _databasePath,
                _grid,
                ListPrintConstants.ProductListDefaultTitle,
                excludedCols,
                ListPrintOutputForTest,
                ListPrintDialogOpenerForTest,
                ListPrintTemplateLoaderForTest,
                delegate (string msg) { LastListPrintMessageForTest = msg; });
        }
    }
}
