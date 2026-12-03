using System;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.UI.Printing;

namespace Kazuko_FnB.UI
{
    /// <summary>
    /// Phần "In danh sách" của <see cref="StockTakeListView"/> (Quản lý kiểm kê,
    /// docs/specs/in-phieu/giao-dien.md): nối nút "In" trên thanh công cụ và mục chuột phải "In danh sách".
    /// </summary>
    internal sealed partial class StockTakeListView
    {
        private readonly ListPrintCoordinator _listPrint = new ListPrintCoordinator();

        internal IPrintOutputHandler ListPrintOutputForTest { get; set; }
        internal Func<ListPrintConfigDialog, DialogResult> ListPrintDialogOpenerForTest { get; set; }
        internal Func<string, PrintTemplateRecord> ListPrintTemplateLoaderForTest { get; set; }
        internal string LastListPrintMessageForTest { get; private set; }

        internal bool PrintList()
        {
            LastListPrintMessageForTest = null;
            return _listPrint.Print(
                this,
                _btnPrint,
                _session.DatabasePath,
                _grid,
                "Quản lý kiểm kê",
                null,
                ListPrintOutputForTest,
                ListPrintDialogOpenerForTest,
                ListPrintTemplateLoaderForTest,
                delegate (string msg) { LastListPrintMessageForTest = msg; });
        }
    }
}
