using System;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.UI.Dialogs;

namespace Kazuko_FnB.UI.Diagnostics
{
    /// <summary>
    /// Selftest: màn Bảng lương và màn xem trước bảng lương không bật hộp thông báo khi dựng với suppressPopup = true.
    /// Lần tải đầu chạy ngay trong constructor, nên cờ phải truyền vào constructor (object initializer chạy sau, không kịp).
    /// </summary>
    public static partial class SelfTest
    {
        private static void PayrollPopupTests(string db)
        {
            bool ok;
            string detail;
            try
            {
                var sess = new UserSession
                {
                    UserId = "selftest_popup",
                    UserName = "selftest_popup",
                    DisplayName = "Selftest popup",
                    IsAdmin = true,
                    DatabasePath = db,
                    Permissions = new FunctionPermissions(true)
                };
                int c0 = Msg.CallsForTest;
                using (var v = new PayrollView(sess, PayrollMode.Payroll, true))
                {
                    v.CreateControl();
                }
                int viewCalls = Msg.CallsForTest - c0;
                int c1 = Msg.CallsForTest;
                using (var f = new PayrollPreviewForm(sess, PayrollMode.Payroll))
                {
                    f.CreateControl();
                }
                int previewCalls = Msg.CallsForTest - c1;
                // Đối chứng: không tắt thì (với DB chưa có ca làm việc) hộp cảnh báo được gọi, chứng tỏ ca này kiểm đúng chỗ.
                int c2 = Msg.CallsForTest;
                using (var v = new PayrollView(sess, PayrollMode.Payroll, false))
                {
                    v.CreateControl();
                }
                int controlCalls = Msg.CallsForTest - c2;
                ok = viewCalls == 0 && previewCalls == 0;
                detail = "view=" + viewCalls + ", xem trước=" + previewCalls + ", đối chứng (không tắt)=" + controlCalls;
            }
            catch (Exception ex)
            {
                ok = false;
                detail = SingleLine(ex.GetType().Name + ": " + ex.Message);
            }
            Check("Bảng lương: dựng màn và màn xem trước với suppressPopup không bật hộp thông báo (cờ truyền vào constructor)", ok, SingleLine(detail));
        }
    }
}
