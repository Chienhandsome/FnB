using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Dialogs;

namespace Kazuko_FnB.UI.Diagnostics
{
    /// <summary>Selftest chức năng Ghi chú nhanh (docs/specs/ghi-chu-nhanh.md §6, tiêu chí 1..3).</summary>
    public static partial class SelfTest
    {
        private static void QuickNoteTests(string db)
        {
            string tag = Guid.NewGuid().ToString("N").Substring(0, 8);
            string user1 = "st_qn_u1_" + tag;
            string user2 = "st_qn_u2_" + tag;
            string userAdmin = "st_qn_adm_" + tag;
            string userLegacy = "st_qn_leg_" + tag;
            ThemeTokens savedTheme = ThemeManager.Current;
            int logCountBefore = DbHelper.Read(db, conn =>
                DbHelper.Int(DbHelper.Scalar(conn, null, "SELECT COUNT(*) FROM TLUUVET WHERE CHUCNANG IS DISTINCT FROM '" + Kazuko_FnB.Services.AuditText.FuncQuickNote + "'")));
            try
            {
                QuickNote_Criterion1_InitialAndNoWriteOnClose(db, user1);
                QuickNote_Criterion2_FormatSaveAndIsolation(db, user1, user2);
                QuickNote_Criterion3_NavigationOrderQ1Q2AndModal(db, user1);
                QuickNote_Criterion4_DeleteConfirmAndFallback(db, user1);
                QuickNote_Criterion5_InsertTimeRuleQ4Q6(db, user2, userAdmin);
                QuickNote_Criterion6_LegacyRtfRoundTrip(db, userLegacy);
                QuickNote_Criterion7_ThemesAndOnlyQuickNoteWritten(db, user2, logCountBefore);
            }
            finally
            {
                if (!ReferenceEquals(ThemeManager.Current, savedTheme))
                    ThemeManager.Apply(savedTheme);
                CleanupQuickNotes(db, user1, user2, userAdmin, userLegacy);
            }
        }

        private static UserSession MakeQuickNoteSession(string db, string userId, string userName, bool isAdmin)
        {
            return new UserSession
            {
                UserId = userId,
                UserName = userName,
                DisplayName = userName,
                IsAdmin = isAdmin,
                RoleText = isAdmin ? "Quản trị viên" : "Nhân viên",
                DatabasePath = db,
                Permissions = new FunctionPermissions(isAdmin)
            };
        }

        private static QuickNoteDialog ShowQuickNoteOffscreen(UserSession session)
        {
            var dlg = new QuickNoteDialog(session);
            dlg.StartPosition = FormStartPosition.Manual;
            dlg.ShowInTaskbar = false;
            dlg.Location = new Point(-20000, -20000);
            dlg.Show();
            Application.DoEvents();
            return dlg;
        }

        private static void CleanupQuickNotes(string db, params string[] userIds)
        {
            try
            {
                DbHelper.InTransaction(db, (conn, tx) =>
                {
                    foreach (string u in userIds)
                        DbHelper.Exec(conn, tx, "DELETE FROM SQUICKNOTE WHERE USERCREATEDID = @U", "@U", u);
                });
            }
            catch (Exception)
            {
            }
        }

        // Tiêu chí 1: chưa có ghi chú -> mở hộp tạo đúng 1 ghi chú rỗng, hiện "1/1"; đóng ngay không ghi (TIMEMODIFIED không đổi); mở lại không tạo thêm.
        private static void QuickNote_Criterion1_InitialAndNoWriteOnClose(string db, string user1)
        {
            bool ok;
            string detail;
            try
            {
                var repo = new QuickNoteRepository(db);
                int count0 = repo.Count(user1);
                UserSession sess = MakeQuickNoteSession(db, user1, "nhanvien1", false);
                string createdId;
                bool firstLabelOk, firstButtonsOk, statusOk;
                using (QuickNoteDialog dlg = ShowQuickNoteOffscreen(sess))
                {
                    firstLabelOk = dlg.PageLabelForTest.Text == "1/1";
                    firstButtonsOk = !dlg.PrevButtonForTest.Enabled && !dlg.NextButtonForTest.Enabled && dlg.DeleteButtonForTest.Enabled;
                    createdId = dlg.CurrentNoteIdForTest;
                    dlg.Close();
                    Application.DoEvents();
                }
                int count1 = repo.Count(user1);
                QuickNoteRecord rec1 = repo.LoadById(createdId);
                statusOk = DbHelper.Read(db, conn =>
                    DbHelper.Int(DbHelper.Scalar(conn, null, "SELECT STATUS FROM SQUICKNOTE WHERE ID = @I", "@I", createdId))) == 30;
                bool notModifiedOnImmediateClose = rec1 != null && rec1.TimeModified == null;

                bool reopenLabelOk, sameIdOk;
                using (QuickNoteDialog dlg2 = ShowQuickNoteOffscreen(sess))
                {
                    reopenLabelOk = dlg2.PageLabelForTest.Text == "1/1";
                    sameIdOk = dlg2.CurrentNoteIdForTest == createdId;
                    dlg2.Close();
                    Application.DoEvents();
                }
                int count2 = repo.Count(user1);
                QuickNoteRecord rec2 = repo.LoadById(createdId);
                bool stillUnmodified = rec2 != null && rec2.TimeModified == null;

                ok = count0 == 0 && count1 == 1 && count2 == 1 && firstLabelOk && firstButtonsOk
                    && statusOk && notModifiedOnImmediateClose && reopenLabelOk && sameIdOk && stillUnmodified;
                detail = "c0=" + count0 + ", c1=" + count1 + ", c2=" + count2 + ", lbl1=" + firstLabelOk
                    + ", btns=" + firstButtonsOk + ", st30=" + statusOk + ", noMod1=" + notModifiedOnImmediateClose
                    + ", sameId=" + sameIdOk + ", noMod2=" + stillUnmodified;
            }
            catch (Exception ex)
            {
                ok = false;
                detail = ex.GetType().Name + ": " + ex.Message;
            }
            Check("GCN-1 (§6.1): chưa có ghi chú tạo đúng 1 dòng rỗng 1/1 (STATUS=30), đóng ngay không ghi TIMEMODIFIED, mở lại không tạo thêm", ok, SingleLine(detail));
        }

        // Tiêu chí 2: gõ chữ có định dạng (đậm, gạch đầu dòng, nghiêng), lưu rồi đọc lại khớp; đổi định dạng bằng nút tính là đã đổi; user khác không lẫn.
        private static void QuickNote_Criterion2_FormatSaveAndIsolation(string db, string user1, string user2)
        {
            bool ok;
            string detail;
            try
            {
                var repo = new QuickNoteRepository(db);
                UserSession sess1 = MakeQuickNoteSession(db, user1, "nhanvien1", false);
                UserSession sess2 = MakeQuickNoteSession(db, user2, "nhanvien2", false);
                string note1Id;
                bool toggleUiOk;
                using (QuickNoteDialog dlg = ShowQuickNoteOffscreen(sess1))
                {
                    note1Id = dlg.CurrentNoteIdForTest;
                    dlg.EditorForTest.Text = "Ghi chú đậm có danh sách";
                    dlg.EditorForTest.SelectAll();
                    dlg.BoldButtonForTest.PerformClick();
                    dlg.BulletButtonForTest.PerformClick();
                    dlg.AlignCenterButtonForTest.PerformClick();
                    Application.DoEvents();
                    toggleUiOk = dlg.BoldButtonForTest.Selected && dlg.BulletButtonForTest.Selected && dlg.AlignCenterButtonForTest.Selected;
                    dlg.Close();
                    Application.DoEvents();
                }

                QuickNoteRecord saved = repo.LoadById(note1Id);
                bool modifiedTracked = saved != null && saved.TimeModified.HasValue && saved.UserModifiedId == user1;

                // Đặt TIMEMODIFIED về quá khứ rồi chỉ đổi định dạng bằng nút Italic (không sửa text) để kiểm cờ đã đổi.
                DateTime pastTime = new DateTime(2020, 1, 1, 8, 0, 0);
                DbHelper.InTransaction(db, (conn, tx) =>
                    DbHelper.Exec(conn, tx, "UPDATE SQUICKNOTE SET TIMEMODIFIED = @T WHERE ID = @I", "@T", pastTime, "@I", note1Id));

                bool readBackOk;
                using (QuickNoteDialog dlg = ShowQuickNoteOffscreen(sess1))
                {
                    dlg.EditorForTest.Select(0, 3);
                    Font f = dlg.EditorForTest.SelectionFont;
                    readBackOk = dlg.EditorForTest.Text.IndexOf("Ghi chú đậm có danh sách", StringComparison.Ordinal) >= 0
                        && f != null && f.Bold && dlg.EditorForTest.SelectionBullet
                        && dlg.EditorForTest.SelectionAlignment == HorizontalAlignment.Center;
                    dlg.EditorForTest.SelectAll();
                    dlg.ItalicButtonForTest.PerformClick();
                    Application.DoEvents();
                    dlg.Close();
                    Application.DoEvents();
                }
                QuickNoteRecord afterFormatOnly = repo.LoadById(note1Id);
                bool formatOnlySaved = afterFormatOnly != null && afterFormatOnly.TimeModified.HasValue && afterFormatOnly.TimeModified.Value > pastTime;

                bool italicPersisted;
                using (QuickNoteDialog dlg = ShowQuickNoteOffscreen(sess1))
                {
                    dlg.EditorForTest.Select(0, 3);
                    Font f = dlg.EditorForTest.SelectionFont;
                    italicPersisted = f != null && f.Bold && f.Italic;
                    dlg.Close();
                    Application.DoEvents();
                }

                bool isolated;
                using (QuickNoteDialog dlg2 = ShowQuickNoteOffscreen(sess2))
                {
                    isolated = dlg2.PageLabelForTest.Text == "1/1"
                        && dlg2.CurrentNoteIdForTest != note1Id
                        && string.IsNullOrWhiteSpace(dlg2.EditorForTest.Text);
                    dlg2.Close();
                    Application.DoEvents();
                }

                ok = toggleUiOk && modifiedTracked && readBackOk && formatOnlySaved && italicPersisted && isolated
                    && repo.Count(user1) == 1 && repo.Count(user2) == 1;
                detail = "ui=" + toggleUiOk + ", mod=" + modifiedTracked + ", read=" + readBackOk
                    + ", fmtOnly=" + formatOnlySaved + ", italic=" + italicPersisted + ", iso=" + isolated;
            }
            catch (Exception ex)
            {
                ok = false;
                detail = ex.GetType().Name + ": " + ex.Message;
            }
            Check("GCN-2 (§6.2): lưu và đọc lại RTF đậm/gạch đầu dòng/căn lề khớp, đổi định dạng bằng nút có lưu, user khác không lẫn", ok, SingleLine(detail));
        }

        // Tiêu chí 3: chuyển ghi chú theo TIMECREATED tăng dần, nhãn i/N, nút trước/sau (Q1), tự lưu không hỏi (Q2), ScreenFactory mở modal tb.note.
        private static void QuickNote_Criterion3_NavigationOrderQ1Q2AndModal(string db, string user1)
        {
            bool ok;
            string detail;
            Func<IWin32Window, Form, DialogResult> prevOpener = ScreenFactory.ModalDialogOpenerForTest;
            try
            {
                var repo = new QuickNoteRepository(db);
                UserSession sess = MakeQuickNoteSession(db, user1, "nhanvien1", false);

                Form openedForm = null;
                ScreenFactory.ModalDialogOpenerForTest = (owner, f) => { openedForm = f; return DialogResult.OK; };
                bool modalHandled = ScreenFactory.TryOpen(null, new MenuNode { Id = QuickNoteConstants.ToolbarMenuId, Title = "Ghi chú", Action = MenuAction.OpenTab }, sess)
                    && openedForm is QuickNoteDialog;
                ScreenFactory.ModalDialogOpenerForTest = prevOpener;

                int msgBefore = Msg.CallsForTest;
                bool startOk, created2Ok, emptyBlocksNextOk, typedEnablesNextOk, prevSavedNoAskOk, created3Ok;
                using (QuickNoteDialog dlg = ShowQuickNoteOffscreen(sess))
                {
                    startOk = dlg.PageLabelForTest.Text == "1/1" && !dlg.PrevButtonForTest.Enabled && dlg.NextButtonForTest.Enabled;
                    dlg.NextButtonForTest.PerformClick();
                    Application.DoEvents();
                    created2Ok = dlg.PageLabelForTest.Text == "2/2" && repo.Count(user1) == 2
                        && dlg.PrevButtonForTest.Enabled && !dlg.NextButtonForTest.Enabled;
                    dlg.NextButtonForTest.PerformClick();
                    Application.DoEvents();
                    emptyBlocksNextOk = dlg.PageLabelForTest.Text == "2/2" && repo.Count(user1) == 2;

                    dlg.EditorForTest.Text = "Ghi chu thu hai";
                    Application.DoEvents();
                    typedEnablesNextOk = dlg.NextButtonForTest.Enabled;

                    dlg.PrevButtonForTest.PerformClick();
                    Application.DoEvents();
                    prevSavedNoAskOk = dlg.PageLabelForTest.Text == "1/2" && !dlg.PrevButtonForTest.Enabled
                        && dlg.NextButtonForTest.Enabled
                        && dlg.EditorForTest.Text.IndexOf("Ghi chú đậm", StringComparison.Ordinal) >= 0;

                    dlg.NextButtonForTest.PerformClick();
                    Application.DoEvents();
                    bool backTo2Ok = dlg.PageLabelForTest.Text == "2/2" && dlg.EditorForTest.Text.Trim() == "Ghi chu thu hai";
                    dlg.NextButtonForTest.PerformClick();
                    Application.DoEvents();
                    dlg.EditorForTest.Text = "Ghi chu thu ba";
                    Application.DoEvents();
                    created3Ok = backTo2Ok && dlg.PageLabelForTest.Text == "3/3" && repo.Count(user1) == 3;
                    dlg.Close();
                    Application.DoEvents();
                }
                bool noPrompt = Msg.CallsForTest == msgBefore;

                List<QuickNoteRecord> all = repo.LoadAll(user1);
                bool ascOrder = all.Count == 3
                    && all[0].TimeCreated.HasValue && all[1].TimeCreated.HasValue && all[2].TimeCreated.HasValue
                    && all[0].TimeCreated.Value <= all[1].TimeCreated.Value
                    && all[1].TimeCreated.Value <= all[2].TimeCreated.Value;

                bool reopenOrderOk;
                using (QuickNoteDialog dlg = ShowQuickNoteOffscreen(sess))
                {
                    bool p1 = dlg.PageLabelForTest.Text == "1/3" && dlg.EditorForTest.Text.IndexOf("Ghi chú đậm", StringComparison.Ordinal) >= 0;
                    dlg.NextButtonForTest.PerformClick();
                    Application.DoEvents();
                    bool p2 = dlg.PageLabelForTest.Text == "2/3" && dlg.EditorForTest.Text.Trim() == "Ghi chu thu hai";
                    dlg.NextButtonForTest.PerformClick();
                    Application.DoEvents();
                    bool p3 = dlg.PageLabelForTest.Text == "3/3" && dlg.EditorForTest.Text.Trim() == "Ghi chu thu ba";
                    reopenOrderOk = p1 && p2 && p3;
                    dlg.Close();
                    Application.DoEvents();
                }

                ok = modalHandled && startOk && created2Ok && emptyBlocksNextOk && typedEnablesNextOk
                    && prevSavedNoAskOk && created3Ok && noPrompt && ascOrder && reopenOrderOk;
                detail = "modal=" + modalHandled + ", s=" + startOk + ", c2=" + created2Ok + ", blk=" + emptyBlocksNextOk
                    + ", en=" + typedEnablesNextOk + ", prev=" + prevSavedNoAskOk + ", c3=" + created3Ok
                    + ", noAsk=" + noPrompt + ", asc=" + ascOrder + ", ord=" + reopenOrderOk;
            }
            catch (Exception ex)
            {
                ok = false;
                detail = ex.GetType().Name + ": " + ex.Message;
            }
            finally
            {
                ScreenFactory.ModalDialogOpenerForTest = prevOpener;
            }
            Check("GCN-3 (§6.3): tb.note mở modal, chuyển trang theo TIMECREATED tăng dần, Q1 tạo mới ở cuối khi không rỗng và khóa khi rỗng, Q2 tự lưu không hỏi", ok, SingleLine(detail));
        }
    }
}
