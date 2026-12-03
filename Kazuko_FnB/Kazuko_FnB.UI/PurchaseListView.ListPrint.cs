using System;
using System.Collections.Generic;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.UI.Printing;

namespace Kazuko_FnB.UI
{
    /// <summary>
    /// Phần "In danh sách" của <see cref="PurchaseListView"/> (docs/specs/in-phieu/giao-dien.md):
    /// nối nút "In" trên thanh công cụ và mục chuột phải "In danh sách" qua <see cref="ListPrintCoordinator"/>.
    /// Chặn toàn bộ 5 cột tiền khi người dùng không có quyền Xem giá nhập.
    /// </summary>
    internal sealed partial class PurchaseListView
    {
        private readonly ListPrintCoordinator _listPrint = new ListPrintCoordinator();

        internal IPrintOutputHandler ListPrintOutputForTest { get; set; }
        internal Func<ListPrintConfigDialog, DialogResult> ListPrintDialogOpenerForTest { get; set; }
        internal Func<string, PrintTemplateRecord> ListPrintTemplateLoaderForTest { get; set; }
        internal string LastListPrintMessageForTest { get; private set; }

        internal bool PrintList()
        {
            LastListPrintMessageForTest = null;
            ICollection<string> excluded = _canViewBuyPrice ? null : MoneyColumnNames;
            return _listPrint.Print(
                this,
                _btnPrint,
                _session.DatabasePath,
                _grid,
                "Quản lý nhập kho",
                excluded,
                ListPrintOutputForTest,
                ListPrintDialogOpenerForTest,
                ListPrintTemplateLoaderForTest,
                delegate (string msg) { LastListPrintMessageForTest = msg; });
        }
    }
}
