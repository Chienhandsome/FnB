using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.UI.Controls;

namespace Kazuko_FnB.UI.Dialogs
{
    /// <summary>
    /// Ô "Trả cho phiếu nhập" của phiếu xuất (tra-no-ncc-theo-phieu.md §2b): chọn trong các phiếu nhập
    /// của NCC đang chọn, mới nhất trước; bắt buộc khi phiếu có NCC. Ẩn khi CSDL chưa có cột TDONHANGGOCID.
    /// </summary>
    internal sealed partial class StockDocumentEditDialog
    {
        private readonly LookupCombo _returnSource = new LookupCombo();
        private bool _returnSourceShown;
        private string _returnSourceLoadedFor;

        internal LookupCombo ReturnSourceComboForTest { get { return _returnSource; } }

        private const string ReturnSourceCaption = "Trả cho phiếu nhập";

        /// <summary>Đặt ô vào hàng "Ghi chú" (cột phải). Trả false nếu không dùng (để Ghi chú chiếm cả hàng như cũ).</summary>
        private bool PlaceReturnSource(TableLayoutPanel grid, Font bodyFont)
        {
            if (_kind != StockDocumentKind.Export || !_service.ReturnLinkSupported)
                return false;
            _returnSource.Font = bodyFont;
            _returnSource.Anchor = AnchorStyles.Left | AnchorStyles.Right;
            grid.Controls.Add(FieldLabel(ReturnSourceCaption, bodyFont), 2, 3);
            grid.Controls.Add(_returnSource, 3, 3);
            _returnSource.ValueChanged += delegate { OnDirtyChanged(); };
            _supplier.ValueChanged += delegate
            {
                if (_loading)
                    return;
                ReloadReturnSources(null);
                ApplyReturnSourcePermission();
            };
            _returnSourceShown = true;
            return true;
        }

        private void ReloadReturnSources(string selectId)
        {
            if (!_returnSourceShown)
                return;
            string supplierId = _supplier.SelectedId;
            var items = new List<LookupItem> { new LookupItem { Id = "", Name = "" } };
            if (!string.IsNullOrEmpty(supplierId))
            {
                try { items.AddRange(_service.LoadPurchasesOfSupplier(supplierId)); }
                catch (DataAccessException) { }
            }
            _returnSource.SetItems(items);
            _returnSourceLoadedFor = supplierId ?? "";
            if (string.IsNullOrEmpty(selectId))
                _returnSource.SelectedIndex = 0;
            else
                _returnSource.SelectId(selectId);
        }

        private void FillReturnSource()
        {
            ReloadReturnSources(_row == null ? null : _row.SourceOrderId);
        }

        private void ApplyReturnSourcePermission()
        {
            if (_returnSourceShown)
                _returnSource.Enabled = !_readOnly && !string.IsNullOrEmpty(_supplier.SelectedId);
        }

        private string CollectReturnSource()
        {
            if (!_returnSourceShown || string.IsNullOrEmpty(_supplier.SelectedId))
                return null;
            string id = _returnSource.SelectedId;
            return string.IsNullOrEmpty(id) ? null : id;
        }

        private string ReturnSourceSnapshot()
        {
            return _returnSourceShown ? (_returnSource.SelectedId ?? "") + "|" + (_returnSourceLoadedFor ?? "") : "";
        }
    }
}
