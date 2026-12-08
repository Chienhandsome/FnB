using System.Windows.Forms;

namespace Kazuko_FnB.UI
{
    // Mở từ tab Báo cáo (docs/specs/tab-bao-cao): khung chỉ tham số và nhận tham số đã chọn.
    internal sealed partial class BusinessResultView : IReportParameterView
    {
        private bool _autoLoad = true;
        private bool _parametersOnly;
        private bool _holdReload;

        Control IReportParameterView.ParameterBar { get { return _topBar; } }

        bool IReportParameterView.CanShowReport { get { return true; } }

        void IReportParameterView.ShowParametersOnly()
        {
            _parametersOnly = true;
            _btnLoad.Visible = false;
            _reportController.PreviewControl.Visible = false;
        }

        void IReportParameterView.ApplyParametersAndLoad(ReportParameterSnapshot parameters)
        {
            _holdReload = true;
            try
            {
                if (parameters != null)
                    parameters.ApplyTo(_topBar);
            }
            finally
            {
                _holdReload = false;
            }
            ReloadAll();
        }
    }
}
