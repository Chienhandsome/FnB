using System;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using System.Windows.Forms;
using Kazuko_FnB.UI.Dialogs;
using Kazuko_FnB.UI.Touch;

namespace Kazuko_FnB.UI.Diagnostics
{
    public static partial class SelfTest
    {
        /// <summary>Phụ đề hộp thanh toán của đơn tại quầy (tách từ SelfTest.MilkTea.CounterUi.cs cho gọn dưới 500 dòng).</summary>
        private static void MilkTeaCounterPaySubtitleTests(
            TableService tsA, TableService tsB, UserSession admin, UserSession userB, string idNormal, ServiceTableInfo regTable1)
        {
            // ---------------- 3. Hộp thanh toán Desktop (PaymentDialog) & Cảm ứng (TouchPaymentDialog): phụ đề "Đơn #NNN"
            ServiceOpResult openForPay = tsA.OpenCounterOrderWithItem(idNormal, 1m);
            string expectedOrderTitle = TableService.FormatCounterOrderTitle(openForPay.Bill.Name);
            PaymentDialogContext counterPayCtx = tsA.PreparePayment(openForPay.Bill.Id, openForPay.Bill.TableId);
            ServiceOpResult openRegForPay = tsB.OpenTable(regTable1.Id, true);
            tsB.AddItem(openRegForPay.Bill.Id, regTable1.Id, idNormal, 1m);
            PaymentDialogContext regPayCtx = tsB.PreparePayment(openRegForPay.Bill.Id, regTable1.Id);

            bool paySubtitleMtOk = false;
            bool paySubtitleFnbOk = false;
            try
            {
                PaymentDialog.MilkTeaEnabledOverrideForTest = true;
                TouchPaymentDialog.MilkTeaEnabledOverrideForTest = true;
                using (var dtCounter = new PaymentDialog(tsA, admin, counterPayCtx))
                using (var dtReg = new PaymentDialog(tsB, userB, regPayCtx))
                using (var tcCounter = new TouchPaymentDialog(tsA, admin, counterPayCtx))
                {
                    paySubtitleMtOk = dtCounter.SubtitleDisplayForTest.IndexOf(expectedOrderTitle, StringComparison.Ordinal) >= 0
                        && dtCounter.SubtitleDisplayForTest.IndexOf("Bàn Quầy", StringComparison.OrdinalIgnoreCase) < 0
                        && dtReg.SubtitleDisplayForTest.IndexOf(regTable1.Name, StringComparison.Ordinal) >= 0
                        && tcCounter.TitleLabelForTest.Text.IndexOf(expectedOrderTitle, StringComparison.Ordinal) >= 0
                        && tcCounter.TitleLabelForTest.Text.IndexOf("Quầy", StringComparison.OrdinalIgnoreCase) < 0;
                }

                PaymentDialog.MilkTeaEnabledOverrideForTest = false;
                TouchPaymentDialog.MilkTeaEnabledOverrideForTest = false;
                using (var dtFnb = new PaymentDialog(tsA, admin, counterPayCtx))
                using (var tcFnb = new TouchPaymentDialog(tsA, admin, counterPayCtx))
                {
                    paySubtitleFnbOk = dtFnb.SubtitleDisplayForTest.IndexOf("Bàn Quầy", StringComparison.OrdinalIgnoreCase) >= 0
                        && tcFnb.TitleLabelForTest.Text == "XÁC NHẬN THANH TOÁN";
                }
            }
            finally
            {
                PaymentDialog.MilkTeaEnabledOverrideForTest = null;
                TouchPaymentDialog.MilkTeaEnabledOverrideForTest = null;
            }

            Check("Trà sữa [Đợt 4 - 3 Hộp thanh toán Desktop & Touch]: bản Trà sữa hiện 'Đơn #NNN' thay 'Bàn Quầy XX', bản FnB giữ nguyên hành vi cũ",
                paySubtitleMtOk && paySubtitleFnbOk,
                SingleLine("mt=" + paySubtitleMtOk + ", fnb=" + paySubtitleFnbOk + ", exp=" + expectedOrderTitle));
        }

        private static bool VerifyTouchCounterLayout(TouchOrderForm tf)
        {
            if (tf == null || tf.CounterTopBarForTest == null || !tf.CounterTopBarForTest.Visible)
                return false;
            int barBottom = tf.CounterTopBarForTest.Bottom;
            Control[] cols = tf.CounterBodyColumnsForTest;
            for (int i = 0; i < cols.Length; i++)
            {
                if (cols[i].Top < barBottom)
                    return false;
            }
            return tf.CloseButtonForTest.Bottom <= cols[0].Height
                && tf.TotalsPanelForTest.Bottom <= cols[1].Height
                && tf.SearchButtonForTest.Bottom <= cols[2].Height
                && tf.ItemGridForTest.Bottom <= cols[3].Height;
        }
    }
}
