using System;
using System.Collections.Generic;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.UI.Dialogs;

namespace Kazuko_FnB.UI.Diagnostics
{
    /// <summary>
    /// Selftest Đợt B Cụm 3: ô Nhóm mặt hàng trong dialog Thêm nhanh mặt hàng (anh-xa-combo.md, dòng Nhóm mặt hàng).
    /// </summary>
    public static partial class SelfTest
    {
        private static void ComboFooterB3Tests(string db)
        {
            UserSession saved = AppSession.Current;
            try
            {
                UserSession admin = CreateComboB3Session(db, true);
                UserSession viewOnly = CreateComboB3Session(db, false);
                ComboFooterB3_Test1_QuickAddGroupCombo(admin, true, true, true, "adm");
                ComboFooterB3_Test1_QuickAddGroupCombo(viewOnly, false, true, false, "ro");
            }
            finally
            {
                AppSession.Current = saved;
            }
        }

        private static UserSession CreateComboB3Session(string db, bool admin)
        {
            var perms = new FunctionPermissions(admin);
            if (!admin)
                perms.Add("fn_mh", ProductText.FunctionName, RoleModes.View);
            return new UserSession
            {
                UserId = admin ? "selftest_combo_b3" : "selftest_combo_b3_ro",
                UserName = admin ? "selftest_combo_b3" : "selftest_combo_b3_ro",
                DisplayName = admin ? "Admin Combo B3" : "ViewOnly Combo B3",
                IsAdmin = admin,
                DatabasePath = db,
                Permissions = perms
            };
        }

        // Tiêu chí 5, 6 & 10: ô Nhóm mặt hàng của Thêm nhanh có CatalogLink đúng khóa DNHOMMATHANG (cùng khóa dialog Mặt hàng),
        // nút mờ theo quyền, LoadItems trả đúng tập nhóm đang đổ vào combo.
        private static void ComboFooterB3_Test1_QuickAddGroupCombo(UserSession session, bool expectAdd, bool expectView, bool checkIds, string tag)
        {
            AppSession.Current = session;
            var failures = new List<string>();
            ProductQuickAddDialog dlg = null;
            try
            {
                dlg = OpenOffscreenPqaDialog(session);
                VerifyComboLink(dlg.CommonGroupComboForTest, CatalogKeys.ProductGroup, expectAdd, expectView, checkIds, failures, "PQA.Group." + tag);
            }
            catch (Exception ex)
            {
                failures.Add("exception:" + ex.Message);
            }
            finally
            {
                if (dlg != null) dlg.Close();
            }
            Check("ComboFooterB3 (" + tag + ") Tiêu chí 5,6&10: ô Nhóm mặt hàng của Thêm nhanh mặt hàng đủ CatalogLink, quyền, tập Id",
                failures.Count == 0,
                FormatB1Detail(failures, 1));
        }
    }
}
