using System;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.UI.Printing;

namespace Kazuko_FnB.UI
{
    /// <summary>
    /// Phần "In danh sách" của <see cref="VoucherListView"/> (docs/specs/in-phieu/giao-dien.md):
    /// nối nút "In" trên thanh công cụ và mục chuột phải "In danh sách" qua <see cref="ListPrintCoordinator"/>.
    /// </summary>
    internal sealed partial class VoucherListView
    {
        private readonly ListPrintCoordinator _listPrint = new ListPrintCoordinator();

        internal IPrintOutputHandler ListPrintOutputForTest { get; set; }
        internal Func<ListPrintConfigDialog, DialogResult> ListPrintDialogOpenerForTest { get; set; }
        internal Func<string, PrintTemplateRecord> ListPrintTemplateLoaderForTest { get; set; }
        internal string LastListPrintMessageForTest { get; private set; }

        internal bool PrintList()
        {
            if (IsTrashView)
                return false;
            LastListPrintMessageForTest = null;
            string title = _kind == VoucherKind.Expense ? "Danh mục phiếu chi" : "Danh mục phiếu thu";
            return _listPrint.Print(
                this,
                _btnPrint,
                _session.DatabasePath,
                _grid,
                title,
                null,
                ListPrintOutputForTest,
                ListPrintDialogOpenerForTest,
                ListPrintTemplateLoaderForTest,
                delegate (string msg) { LastListPrintMessageForTest = msg; });
        }
    }
}
