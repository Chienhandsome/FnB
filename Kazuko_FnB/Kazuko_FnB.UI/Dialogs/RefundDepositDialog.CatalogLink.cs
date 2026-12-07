using System.Collections.Generic;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.UI.Dialogs
{
    internal sealed partial class RefundDepositDialog
    {
        internal LookupCombo ReasonComboForTest { get { return _cboReason; } }

        private void AttachCatalogLinks()
        {
            _cboBank.CatalogLink = CatalogLinks.BankAccounts(_service.Session, LoadBankAccountLookupItems);
            _cboReason.CatalogLink = CatalogLinks.CashReasons(_service.Session, LoadReasonLookupItems);
        }

        private IList<LookupItem> LoadBankAccountLookupItems()
        {
            var items = new List<LookupItem> { new LookupItem { Id = "", Name = "" } };
            items.AddRange(_service.LoadBankAccounts());
            return items;
        }

        private IList<LookupItem> LoadReasonLookupItems()
        {
            var items = new List<LookupItem> { new LookupItem { Id = "", Name = "" } };
            items.AddRange(_service.LoadExpenseReasons());
            return items;
        }
    }
}
