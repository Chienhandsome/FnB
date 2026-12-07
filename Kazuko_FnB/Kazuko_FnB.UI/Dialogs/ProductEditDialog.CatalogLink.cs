using System.Collections.Generic;
using System.Windows.Forms;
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
                OpenCatalog = OpenProductCatalog,
                CanAdd = AppSession.Can(ProductText.FunctionName, RoleModes.Add),
                CanView = AppSession.Can(ProductText.FunctionName, RoleModes.View),
                CanAddEvaluator = delegate { return AppSession.Can(ProductText.FunctionName, RoleModes.Add); },
                CanViewEvaluator = delegate { return AppSession.Can(ProductText.FunctionName, RoleModes.View); }
            };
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
