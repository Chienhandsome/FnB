using System.Windows.Forms;
using Kazuko_FnB.Services;

namespace Kazuko_FnB.UI.Dialogs
{
    internal sealed partial class PhieuThuDialog
    {
        /// <summary>Gói không có Công nợ: ẩn ô "Không thay đổi công nợ"; lớp dịch vụ tự đặt cho phiếu mới, phiếu cũ giữ nguyên.</summary>
        private void HideDebtOutOfPlan()
        {
            if (_noDebtChange == null || FeatureGate.Has(FeaturePart.CongNo))
                return;
            _noDebtChange.Visible = false;
            Label label = _form.LabelOf(_noDebtChange.Name);
            if (label != null)
                label.Visible = false;
        }
    }
}
