using System;
using System.Collections.Generic;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.UI.Controls;

namespace Kazuko_FnB.UI.Dialogs
{
    internal static partial class CatalogLinks
    {
        /// <summary>Lý do thưởng phạt: quyền theo chức năng Thưởng phạt (spec danh-muc-ly-do-thuong-phat, Q2).</summary>
        public static LookupCatalogLink RewardPenaltyReasons(UserSession session, Func<IList<LookupItem>> loadItems)
        {
            LookupCatalogLink link = Build(
                "Lý do thưởng phạt",
                CatalogKeys.RewardPenaltyReason,
                CatalogKeys.RewardPenaltyReason,
                RewardPenaltyText.FunctionName,
                session,
                loadItems,
                delegate(IWin32Window owner)
                {
                    return RunAddDialog(owner, delegate { return new RewardPenaltyReasonEditDialog(ResolveSession(session), null); }, dlg => dlg.SavedId);
                },
                BindEdit(session, EditRewardPenaltyReason));
            link.OpenCatalog = delegate(IWin32Window owner) { RewardPenaltyReasonCatalogView.ShowCatalogDialog(owner, ResolveSession(session)); };
            return link;
        }
    }
}
