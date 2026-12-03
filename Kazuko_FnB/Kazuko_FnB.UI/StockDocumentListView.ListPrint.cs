using System;
using System.Collections.Generic;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.UI.Printing;

namespace Kazuko_FnB.UI
{
    /// <summary>
    /// Phần "In danh sách" của <see cref="StockDocumentListView"/> (Quản lý xuất kho / Quản lý chuyển kho,
    /// docs/specs/in-phieu/giao-dien.md): nối nút "In" trên thanh công cụ và mục chuột phải "In danh sách".
    /// Chặn các cột tiền khi người dùng không có quyền Xem giá nhập.
    /// </summary>
    internal sealed partial class StockDocumentListView
    {
        private static readonly string[] StockMoneyColumnNames =
        {
            "colTongCong",
            "colTienGiamGia",
            "colTienHang"
        };

        private readonly ListPrintCoordinator _listPrint = new ListPrintCoordinator();

        internal IPrintOutputHandler ListPrintOutputForTest { get; set; }
        internal Func<ListPrintConfigDialog, DialogResult> ListPrintDialogOpenerForTest { get; set; }
        internal Func<string, PrintTemplateRecord> ListPrintTemplateLoaderForTest { get; set; }
        internal string LastListPrintMessageForTest { get; private set; }

        internal bool PrintList()
        {
            LastListPrintMessageForTest = null;
            string title = _kind == StockDocumentKind.Transfer ? "Quản lý chuyển kho" : "Quản lý xuất kho";
            ICollection<string> excluded = PurchaseRules.CanViewBuyPrice(_session) ? null : StockMoneyColumnNames;
            return _listPrint.Print(
                this,
                _btnPrint,
                _session.DatabasePath,
                _grid,
                title,
                excluded,
                ListPrintOutputForTest,
                ListPrintDialogOpenerForTest,
                ListPrintTemplateLoaderForTest,
                delegate (string msg) { LastListPrintMessageForTest = msg; });
        }
    }
}
