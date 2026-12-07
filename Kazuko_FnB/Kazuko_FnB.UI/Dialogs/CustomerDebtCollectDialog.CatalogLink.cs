using System.Collections.Generic;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.UI.Dialogs
{
    internal sealed partial class CustomerDebtCollectDialog
    {
        private void AttachCatalogLinks()
        {
            _store.CatalogLink = CatalogLinks.Stores(_session, LoadStoreLookupItems);
            _reason.CatalogLink = CatalogLinks.CashReasons(_session, LoadReasonLookupItems);
            _bank.CatalogLink = CatalogLinks.BankAccounts(_session, LoadBankAccountLookupItems);
        }

        private IList<LookupItem> LoadStoreLookupItems()
        {
            IList<LookupItem> stores = _session.IsAdmin
                ? _formRepo.LoadAll(StoreText.TableName)
                : _formRepo.LoadStoresOfUser(_session.UserId);
            if (!_session.IsAdmin && stores.Count == 0)
            {
                IList<LookupItem> all = _formRepo.LoadAll(StoreText.TableName);
                if (all.Count == 1)
                    stores = all;
            }
            return stores;
        }

        private IList<LookupItem> LoadReasonLookupItems()
        {
            return _formRepo.LoadIncomeReasons();
        }

        private IList<LookupItem> LoadBankAccountLookupItems()
        {
            return _formRepo.LoadAll(CatalogKeys.BankAccount);
        }
    }
}
