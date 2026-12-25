using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Services.MilkTea;

namespace Kazuko_FnB.UI.Touch
{
    /// <summary>
    /// Điểm vào chế độ cảm ứng cho bản Kivaro Trà Sữa:
    /// mở thẳng màn Bán tại quầy (<see cref="TouchOrderForm.CreateCounterOrderForm"/>) thay vì Sơ đồ bàn;
    /// nếu thu ngân bấm "Sơ đồ bàn" thì chuyển sang <see cref="TouchTableMapForm"/> như bình thường.
    /// Bản FnB hoặc CSDL chưa có khu vực Tại quầy trả false để <see cref="TouchModeRunner"/> mở Sơ đồ bàn như cũ.
    /// </summary>
    internal static class TouchCounterRunner
    {
        public static bool RunCounterFirstStep(UserSession session, out bool logout)
        {
            logout = false;
            if (session == null || !MilkTeaService.IsMilkTeaEdition)
                return false;

            var svc = new TableService(session);
            if (!svc.HasCounterArea())
                return false;

            TouchCounterExitAction action;
            using (TouchOrderForm orderForm = TouchOrderForm.CreateCounterOrderForm(session, svc))
            {
                LicenseMonitor.EnsureTimer();
                Application.Run(orderForm);
                if (LicenseMonitor.ExitRequested)
                    return true;
                action = orderForm.CounterExitAction;
            }

            if (action == TouchCounterExitAction.Logout)
            {
                logout = true;
                return true;
            }

            if (action == TouchCounterExitAction.OpenTableMap)
            {
                using (var mapForm = new TouchTableMapForm(session))
                {
                    LicenseMonitor.EnsureTimer();
                    Application.Run(mapForm);
                    if (LicenseMonitor.ExitRequested)
                        return true;
                    if (mapForm.LogoutRequested)
                        logout = true;
                }
            }

            return true;
        }
    }
}
