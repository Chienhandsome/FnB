using System;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.UI.MilkTea;
using Kazuko_FnB.UI.Touch;

namespace Kazuko_FnB.UI.Dialogs
{
    /// <summary>
    /// Đăng ký chụp màn (--render-screen) cho các màn POS cảm ứng mốc 1:
    /// cam-ung-dang-nhap, cam-ung-so-do-ban, cam-ung-goi-mon, cam-ung-ban-phim-so,
    /// cam-ung-sua-dong, cam-ung-tim-mon, cam-ung-giam-gia-nhom, cam-ung-ghi-chu.
    /// </summary>
    internal static partial class ScreenFactory
    {
        private static Form TryCreateTouchPreview(string id, UserSession session)
        {
            if (string.Equals(id, "cam-ung-dang-nhap", StringComparison.Ordinal))
                return TouchLoginForm.CreateForPreview(session);
            if (string.Equals(id, "cam-ung-menu", StringComparison.Ordinal))
                return TouchMainMenuForm.CreateForPreview(session);
            if (string.Equals(id, "cam-ung-so-do-ban", StringComparison.Ordinal))
                return TouchTableMapForm.CreateForPreview(session);
            if (string.Equals(id, "cam-ung-goi-mon", StringComparison.Ordinal))
                return TouchOrderForm.CreateForPreview(session);
            if (string.Equals(id, "cam-ung-ban-phim-so", StringComparison.Ordinal))
                return TouchNumpadDialog.CreateForPreview();
            if (string.Equals(id, "cam-ung-sua-dong", StringComparison.Ordinal))
                return TouchLineEditDialog.CreateForPreview();
            if (string.Equals(id, "cam-ung-tim-mon", StringComparison.Ordinal))
                return TouchSearchItemDialog.CreateForPreview(session);
            if (string.Equals(id, "cam-ung-giam-gia-nhom", StringComparison.Ordinal))
                return TouchGroupDiscountDialog.CreateForPreview();
            if (string.Equals(id, "cam-ung-ghi-chu", StringComparison.Ordinal))
                return TouchLineNoteDialog.CreateForPreview(session);
            if (string.Equals(id, "cam-ung-nhap-ghi-chu", StringComparison.Ordinal))
                return TouchTextPromptDialog.CreateNoteInputForPreview();
            if (string.Equals(id, "cam-ung-danh-muc-ghi-chu", StringComparison.Ordinal))
                return TouchLineNoteCatalogForm.CreateForPreview(session);
            if (string.Equals(id, "cam-ung-chon-ban", StringComparison.Ordinal))
                return TouchTablePickerDialog.CreateForPreview(session);
            if (string.Equals(id, "cam-ung-thanh-toan", StringComparison.Ordinal))
                return TouchPaymentDialog.CreateForPreview(session);
            if (string.Equals(id, "cam-ung-dang-mo", StringComparison.Ordinal))
                return TouchOpenBillsDialog.CreateForPreview(session);
            if (string.Equals(id, "cam-ung-chuyen-hoa-don", StringComparison.Ordinal))
                return TouchTransferItemQtyDialog.CreateForPreview();
            if (string.Equals(id, "cam-ung-the-tra-truoc", StringComparison.Ordinal))
                return TouchPrepaidCardDialog.CreateForPreview();
            if (string.Equals(id, "cam-ung-thong-ke", StringComparison.Ordinal))
                return TouchStatsForm.CreateForPreview(session);
            if (string.Equals(id, "cam-ung-kiem-do", StringComparison.Ordinal))
                return TouchReturnItemsDialog.CreateForPreview(session);
            if (string.Equals(id, "cam-ung-thiet-lap-cot", StringComparison.Ordinal))
                return TouchColumnChooserForm.CreateForPreview(session);
            if (string.Equals(id, "cam-ung-chon-khach", StringComparison.Ordinal))
                return TouchCustomerSearchDialog.CreateForPreview(session);
            if (string.Equals(id, "cam-ung-khach-hang", StringComparison.Ordinal))
                return TouchCustomerEditDialog.CreateForPreview(session);
            if (string.Equals(id, "cam-ung-tru-diem", StringComparison.Ordinal))
                return TouchRedeemPointsDialog.CreateForPreview();
            if (string.Equals(id, "tra-sua-chon-ly", StringComparison.Ordinal))
                return MilkTeaCupDialog.CreateForPreview(session);
            if (string.Equals(id, "cam-ung-chon-ly", StringComparison.Ordinal))
                return TouchMilkTeaCupDialog.CreateForPreview(session);
            if (string.Equals(id, "tra-sua-khai-bao", StringComparison.Ordinal))
                return MilkTeaConfigDialog.CreateForPreview(session);
            return null;
        }
    }
}
