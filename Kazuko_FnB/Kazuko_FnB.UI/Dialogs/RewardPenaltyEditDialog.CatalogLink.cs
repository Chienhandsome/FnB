using System.Collections.Generic;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.UI.Dialogs
{
    internal sealed partial class RewardPenaltyEditDialog
    {
        private void AttachCatalogLinks()
        {
            _employee.CatalogLink = CatalogLinks.Employees(_session, LoadEmployeeLookupItems);
            _reason.CatalogLink = CatalogLinks.RewardPenaltyReasons(_session, LoadReasonLookupItems);
        }

        /// <summary>"(Không chọn)" + lý do đang dùng; giữ lý do phiếu đang giữ dù đã vào thùng rác.</summary>
        private IList<LookupItem> LoadReasonLookupItems()
        {
            var reasons = new List<LookupItem> { new LookupItem { Id = null, Name = "(Không chọn)" } };
            try
            {
                reasons.AddRange(_service.LoadReasonLookup(_row == null ? null : _row.ReasonId));
            }
            catch (DataAccessException)
            {
                // Bỏ qua nếu không tải được lý do.
            }
            return reasons;
        }

        private IList<LookupItem> LoadEmployeeLookupItems()
        {
            return _service.LoadActiveEmployees();
        }
    }
}
