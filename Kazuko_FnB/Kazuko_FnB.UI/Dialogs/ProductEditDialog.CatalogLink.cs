using System.Collections.Generic;
using System.Windows.Forms;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.UI.Controls;

namespace Kazuko_FnB.UI.Dialogs
{
    internal sealed partial class ProductEditDialog
    {
        private const string ProductCatalogTableName = "DMATHANG";
        private const string ProductGroupCatalogKey = "DNHOMMATHANG";

        internal LookupCombo GroupComboForTest
        {
            get { return _group; }
        }

        private void AttachGroupCatalogLink()
        {
            _group.CatalogLink = new LookupCatalogLink
            {
                CatalogName = "Nhóm mặt hàng",
                CatalogKey = ProductGroupCatalogKey,
                LoadItems = LoadGroupLookupItems,
                OpenAdd = OpenAddProductGroup,
                OpenEdit = delegate(IWin32Window owner, string id) { CatalogLinks.EditProductGroup(owner, _session, id); },
                OpenCatalog = OpenProductCatalog,
                CanAdd = AppSession.Can(ProductText.FunctionName, RoleModes.Add),
                CanEdit = AppSession.Can(ProductText.FunctionName, RoleModes.Edit),
                CanView = AppSession.Can(ProductText.FunctionName, RoleModes.View),
                CanAddEvaluator = delegate { return AppSession.Can(ProductText.FunctionName, RoleModes.Add); },
                CanEditEvaluator = delegate { return AppSession.Can(ProductText.FunctionName, RoleModes.Edit); },
                CanViewEvaluator = delegate { return AppSession.Can(ProductText.FunctionName, RoleModes.View); }
            };
        }

        /// <summary>Ô ĐVT bán và ĐVT nhập: Thêm / Tải / Danh mục như app gốc (spec danh-muc-don-vi-tinh §3).</summary>
        private void AttachUnitCatalogLinks()
        {
            _unit.CatalogLink = CatalogLinks.Units(_session, LoadUnitLookupItems);
            _bigUnit.CatalogLink = CatalogLinks.Units(_session, LoadUnitLookupItems);
        }

        private IList<LookupItem> LoadUnitLookupItems()
        {
            _units = _formRepo.LoadAll(UnitText.TableName);
            return _units;
        }

        /// <summary>ĐVT cho mặt hàng mới: "Giá trị mặc định" của danh mục ĐVT; không có (hoặc đã xóa) thì lấy mục đầu.</summary>
        private string DefaultUnitId()
        {
            string defaultId = null;
            try
            {
                defaultId = new UnitRepository(_databasePath).LoadDefaultId();
            }
            catch (DataAccessException)
            {
                // Không đọc được giá trị mặc định: lấy mục đầu như trước.
            }
            foreach (LookupItem u in _units)
                if (u.Id == defaultId)
                    return u.Id;
            return _units.Count > 0 ? _units[0].Id : null;
        }

        private IList<LookupItem> LoadGroupLookupItems()
        {
            _groups = _groupRepo.LoadAll();
            var groupItems = new List<LookupItem>(_groups.Count);
            foreach (ProductGroupRow g in _groups)
                groupItems.Add(new LookupItem { Id = g.Id, Name = g.Name });
            return groupItems;
        }

        private string OpenAddProductGroup(IWin32Window owner)
        {
            string savedId = null;
            using (var dlg = new ProductGroupEditDialog(_session, null, null))
            {
                dlg.Saved += delegate
                {
                    if (!string.IsNullOrEmpty(dlg.SavedId))
                        savedId = dlg.SavedId;
                };
                dlg.ShowDialog(owner);
                if (!string.IsNullOrEmpty(dlg.SavedId))
                    savedId = dlg.SavedId;
            }
            return savedId;
        }

        private void OpenProductCatalog(IWin32Window owner)
        {
            CatalogHostDialog.ShowForTable(owner, _databasePath, ProductCatalogTableName, ProductText.FunctionName);
        }
    }
}
