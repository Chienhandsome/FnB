using System;
using System.Collections.Generic;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.UI.Controls;
using Kazuko_FnB.UI.Printing;

namespace Kazuko_FnB.UI.Dialogs
{
    /// <summary>
    /// Phần nút "Lưu &amp; In" / "Lưu &amp; Xem in" và hook kiểm thử của <see cref="StockDocumentEditDialog"/>
    /// (Xuất khác LOAI = 2 và Chuyển kho LOAI = 3, docs/specs/in-phieu/giao-dien.md).
    /// </summary>
    internal sealed partial class StockDocumentEditDialog
    {
        private readonly DocumentPrintCoordinator _printCoordinator = new DocumentPrintCoordinator();
        private FlatButton _btnSavePrint;
        private FlatButton _btnSaveViewPrint;

        internal FlatButton SavePrintButtonForTest { get { return _btnSavePrint; } }
        internal FlatButton SaveViewPrintButtonForTest { get { return _btnSaveViewPrint; } }
        internal bool DirtyForTest { get { return Dirty; } }
        internal string LastPrintMessageForTest { get; private set; }
        internal IPrintOutputHandler PrintOutputHandlerForTest { get; set; }
        internal Func<IWin32Window, IList<PrintTemplateRecord>, PrintSelectionResult> PrintTemplatePickerForTest { get; set; }
        internal Func<string, List<PrintTemplateRecord>> PrintTemplateLoaderForTest { get; set; }

        private void AddPrintButtons()
        {
            _btnSaveViewPrint = AddButton("Lưu & Xem in", null, delegate { SaveAndViewPrint(); });
            _btnSavePrint = AddButton("Lưu & In", null, delegate { SaveAndPrint(); });
        }

        private void UpdatePrintButtonsState()
        {
            if (_btnSavePrint == null || _btnSaveViewPrint == null)
                return;
            bool canPrintSaved = !_isNew && _row != null && !string.IsNullOrEmpty(_row.Id);
            bool canSavePrint = !_readOnly && (Dirty || canPrintSaved);
            _btnSavePrint.Visible = !_readOnly;
            _btnSavePrint.Enabled = canSavePrint;
            _btnSaveViewPrint.Visible = !_readOnly;
            _btnSaveViewPrint.Enabled = canSavePrint;
        }

        internal bool SaveAndPrint()
        {
            return SaveThenPrint(true, _btnSavePrint);
        }

        internal bool SaveAndViewPrint()
        {
            return SaveThenPrint(false, _btnSaveViewPrint);
        }

        private bool SaveThenPrint(bool directDefault, FlatButton triggerButton)
        {
            if (_printCoordinator.IsBusy || _readOnly)
                return false;

            string targetId;
            bool hasSavedId = !_isNew && _row != null && !string.IsNullOrEmpty(_row.Id);
            if (Dirty || !hasSavedId)
            {
                if (!DoSave())
                    return false;
                targetId = SavedId;
            }
            else
            {
                targetId = _row.Id;
            }

            if (string.IsNullOrEmpty(targetId))
                return false;

            return _printCoordinator.PrintStockDocument(
                this,
                triggerButton,
                _session.DatabasePath,
                _session,
                _kind,
                targetId,
                directDefault,
                PrintOutputHandlerForTest,
                PrintTemplatePickerForTest,
                PrintTemplateLoaderForTest,
                delegate (string msg) { LastPrintMessageForTest = msg; });
        }
    }
}
