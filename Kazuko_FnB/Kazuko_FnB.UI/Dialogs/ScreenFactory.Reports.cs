using System;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Services.MilkTea;

namespace Kazuko_FnB.UI.Dialogs
{
    internal static partial class ScreenFactory
    {
        /// <summary>
        /// Màn của một báo cáo SREPORT (mục lá menu Báo cáo / tab Báo cáo). autoLoad = false: chưa tải dữ liệu,
        /// để gán tham số rồi tải (docs/specs/tab-bao-cao). Báo cáo chưa làm thì mở panel thông báo.
        /// </summary>
        public static Control CreateReportView(MenuNode node, UserSession session, bool autoLoad)
        {
            if (!InPlan(node))
                return NotInPlanView(node);
            if (MilkTeaService.IsMilkTeaEdition
                && string.Equals(node.ReportId, ToppingSalesConstants.ReportId, StringComparison.Ordinal))
            {
                return new MilkTea.ToppingSalesReportView(session, autoLoad);
            }
            if (ReportMenuConstants.IsBusinessResultReport(node.ReportId))
                return new BusinessResultView(session, autoLoad);
            if (ReportMenuConstants.IsDailyActivityReport(node.ReportId))
                return new DailyActivityView(session, autoLoad);
            if (SqlReportRegistry.IsImplemented(node.ReportId))
                return new ReportSqlView(session, node.ReportId, node.Title, autoLoad);
            if (AutoReportRegistry.IsImplemented(node.ReportId))
                return new AutoReportView(session, node.ReportId, node.Title, autoLoad);
            return new ReportNotImplementedView(node.Title);
        }
    }
}
