using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Text;
using System.Windows.Forms;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Controls;
using Kazuko_FnB.UI.Dialogs;

namespace Kazuko_FnB.UI.Diagnostics
{
    /// <summary>Selftest chức năng Ghi chú nhanh (docs/specs/ghi-chu-nhanh.md §6, tiêu chí 4..7).</summary>
    public static partial class SelfTest
    {
        // Tiêu chí 4: xóa hỏi xác nhận; nhánh Không (qua Msg.Confirm thật) giữ nguyên; nhánh Có xóa đúng 1 dòng, xóa cuối chuyển về ghi chú gần nhất.
        private static void QuickNote_Criterion4_DeleteConfirmAndFallback(string db, string user1)
        {
            bool ok;
            string detail;
            try
            {
                var repo = new QuickNoteRepository(db);
                UserSession sess = MakeQuickNoteSession(db, user1, "nhanvien1", false);
                bool noBranchOk, yesBranchOk, deleteToZeroOk;
                using (QuickNoteDialog dlg = ShowQuickNoteOffscreen(sess))
                {
                    dlg.NextButtonForTest.PerformClick();
                    dlg.NextButtonForTest.PerformClick();
                    Application.DoEvents();
                    bool at3 = dlg.PageLabelForTest.Text == "3/3" && repo.Count(user1) == 3;

                    // Nhánh Không đi qua nút thật + Msg.Confirm (SilentForTest trả false).
                    int callsBefore = Msg.CallsForTest;
                    dlg.DeleteConfirmForTest = null;
                    dlg.DeleteButtonForTest.PerformClick();
                    Application.DoEvents();
                    noBranchOk = at3 && Msg.CallsForTest == callsBefore + 1
                        && Msg.LastTextForTest == QuickNoteConstants.DeleteConfirmMessage
                        && repo.Count(user1) == 3 && dlg.PageLabelForTest.Text == "3/3";

                    // Nhánh Có qua nút thật: xóa ghi chú cuối 3/3 -> còn 2, chuyển về 2/2.
                    string asked = null;
                    dlg.DeleteConfirmForTest = msg => { asked = msg; return true; };
                    dlg.DeleteButtonForTest.PerformClick();
                    Application.DoEvents();
                    yesBranchOk = asked == QuickNoteConstants.DeleteConfirmMessage
                        && repo.Count(user1) == 2
                        && dlg.PageLabelForTest.Text == "2/2"
                        && dlg.EditorForTest.Text.Trim() == "Ghi chu thu hai";

                    // Xóa tiếp 2/2 -> 1/1, rồi 1/1 -> 0/0 (DB giảm đúng 1 mỗi lần).
                    dlg.DeleteButtonForTest.PerformClick();
                    Application.DoEvents();
                    bool after2 = repo.Count(user1) == 1 && dlg.PageLabelForTest.Text == "1/1";
                    dlg.DeleteButtonForTest.PerformClick();
                    Application.DoEvents();
                    deleteToZeroOk = after2 && repo.Count(user1) == 0 && dlg.PageLabelForTest.Text == "0/0" && !dlg.DeleteButtonForTest.Enabled;
                    dlg.Close();
                    Application.DoEvents();
                }
                ok = noBranchOk && yesBranchOk && deleteToZeroOk && repo.Count(user1) == 0;
                detail = "no=" + noBranchOk + ", yes=" + yesBranchOk + ", zero=" + deleteToZeroOk + ", db=" + repo.Count(user1);
            }
            catch (Exception ex)
            {
                ok = false;
                detail = ex.GetType().Name + ": " + ex.Message;
            }
            Check("GCN-4 (§6.4): xóa hỏi xác nhận đúng chữ, Không giữ nguyên, Có xóa đúng 1 dòng và xóa ghi chú cuối chuyển về ghi chú gần nhất", ok, SingleLine(detail));
        }

        // Tiêu chí 5: Q3 chèn giờ tại con trỏ; chèn đường kẻ ngang; Q4 người khác kể cả Admin không thấy; Q6 ghi chú rỗng được giữ trong i/N.
        private static void QuickNote_Criterion5_InsertTimeRuleQ4Q6(string db, string user2, string userAdmin)
        {
            bool ok;
            string detail;
            try
            {
                var repo = new QuickNoteRepository(db);
                UserSession sess2 = MakeQuickNoteSession(db, user2, "AdminTest", false);
                DateTime fixedNow = new DateTime(2026, 12, 2, 23, 20, 0);
                string expectedStamp = "AdminTest " + fixedNow.ToString("dd/MM/yyyy hh:mm tt", CultureInfo.CurrentCulture) + " viết: ";
                bool timeOk, ruleOk, q6CreatedOk;
                using (QuickNoteDialog dlg = ShowQuickNoteOffscreen(sess2))
                {
                    dlg.NowProviderForTest = () => fixedNow;
                    dlg.EditorForTest.Text = "ABC DEF";
                    dlg.EditorForTest.SelectionStart = 4;
                    dlg.EditorForTest.SelectionLength = 0;
                    dlg.InsertTimeButtonForTest.PerformClick();
                    Application.DoEvents();
                    timeOk = dlg.EditorForTest.Text == "ABC " + expectedStamp + "DEF"
                        && dlg.EditorForTest.SelectionStart == 4 + expectedStamp.Length;

                    dlg.EditorForTest.SelectionStart = dlg.EditorForTest.TextLength;
                    dlg.InsertRuleButtonForTest.PerformClick();
                    Application.DoEvents();
                    ruleOk = dlg.EditorForTest.Text.IndexOf(QuickNoteConstants.HorizontalRule, StringComparison.Ordinal) >= 0;

                    // Tạo thêm ghi chú rỗng 2/2 rồi đóng (Q6 phải giữ lại).
                    dlg.NextButtonForTest.PerformClick();
                    Application.DoEvents();
                    q6CreatedOk = dlg.PageLabelForTest.Text == "2/2" && !dlg.NextButtonForTest.Enabled;
                    dlg.Close();
                    Application.DoEvents();
                }

                bool q6KeptOk;
                using (QuickNoteDialog dlg = ShowQuickNoteOffscreen(sess2))
                {
                    q6KeptOk = dlg.PageLabelForTest.Text == "1/2" && repo.Count(user2) == 2;
                    dlg.Close();
                    Application.DoEvents();
                }

                // Q4: Admin có UserId khác cũng chỉ thấy ghi chú của mình, không thấy của user2.
                UserSession adminSess = MakeQuickNoteSession(db, userAdmin, "Admin", true);
                bool q4AdminIsolated;
                using (QuickNoteDialog dlgAdm = ShowQuickNoteOffscreen(adminSess))
                {
                    q4AdminIsolated = dlgAdm.PageLabelForTest.Text == "1/1"
                        && string.IsNullOrWhiteSpace(dlgAdm.EditorForTest.Text)
                        && dlgAdm.EditorForTest.Text.IndexOf("AdminTest", StringComparison.Ordinal) < 0;
                    dlgAdm.Close();
                    Application.DoEvents();
                }

                ok = timeOk && ruleOk && q6CreatedOk && q6KeptOk && q4AdminIsolated;
                detail = "time=" + timeOk + ", rule=" + ruleOk + ", q6New=" + q6CreatedOk + ", q6Kept=" + q6KeptOk + ", q4Admin=" + q4AdminIsolated;
            }
            catch (Exception ex)
            {
                ok = false;
                detail = ex.GetType().Name + ": " + ex.Message;
            }
            Check("GCN-5 (§6.5): Q3 chèn giờ đúng định dạng tại con trỏ, chèn đường kẻ ngang, Q4 Admin khác không thấy, Q6 giữ ghi chú rỗng trong i/N", ok, SingleLine(detail));
        }

        // Tiêu chí 6: đọc RTF mẫu app gốc (§3) đúng; RTF bản mới ghi ra không BOM và nạp lại bằng RichTextBox khớp chữ + định dạng.
        private static void QuickNote_Criterion6_LegacyRtfRoundTrip(string db, string userLegacy)
        {
            bool ok;
            string detail;
            try
            {
                const string legacyEmptyRtf = @"{\rtf1\ansi\ansicpg1252\deff0\deflang1033{\fonttbl{\f0\fnil\fcharset0 Segoe UI;}}\viewkind4\uc1\pard\li225\f0\fs18\par}";
                const string legacyTextRtf = @"{\rtf1\ansi\ansicpg1252\deff0\deflang1033{\fonttbl{\f0\fnil\fcharset0 Segoe UI;}}\viewkind4\uc1\pard\li225\f0\fs18 Ghi chu app goc\par}";
                string id1 = DbHelper.NewId();
                string id2 = DbHelper.NewId();
                DbHelper.InTransaction(db, (conn, tx) =>
                {
                    DbHelper.Exec(conn, tx,
                        "INSERT INTO SQUICKNOTE (ID, STATUS, USERCREATEDID, TIMECREATED, NOTEDATA) VALUES (@I, 30, @U, @T, @D)",
                        "@I", id1, "@U", userLegacy, "@T", new DateTime(2026, 12, 1, 9, 0, 0), "@D", Encoding.ASCII.GetBytes(legacyEmptyRtf));
                    DbHelper.Exec(conn, tx,
                        "INSERT INTO SQUICKNOTE (ID, STATUS, USERCREATEDID, TIMECREATED, NOTEDATA) VALUES (@I, 30, @U, @T, @D)",
                        "@I", id2, "@U", userLegacy, "@T", new DateTime(2026, 12, 1, 9, 5, 0), "@D", Encoding.ASCII.GetBytes(legacyTextRtf));
                });

                UserSession sess = MakeQuickNoteSession(db, userLegacy, "legacy", false);
                bool legacyEmptyOk, legacyTextOk;
                using (QuickNoteDialog dlg = ShowQuickNoteOffscreen(sess))
                {
                    legacyEmptyOk = dlg.PageLabelForTest.Text == "1/2" && string.IsNullOrWhiteSpace(dlg.EditorForTest.Text);
                    dlg.NextButtonForTest.PerformClick();
                    Application.DoEvents();
                    dlg.EditorForTest.Select(0, 3);
                    Font lf = dlg.EditorForTest.SelectionFont;
                    legacyTextOk = dlg.PageLabelForTest.Text == "2/2"
                        && dlg.EditorForTest.Text.Trim() == "Ghi chu app goc"
                        && lf != null && string.Equals(lf.FontFamily.Name, "Segoe UI", StringComparison.OrdinalIgnoreCase)
                        && Math.Abs(lf.Size - 9f) < 0.2f;

                    // Sửa bằng tiếng Việt có dấu + đậm rồi đóng để ghi RTF mới.
                    dlg.EditorForTest.Text = "Tiếng Việt có dấu 100%";
                    dlg.EditorForTest.SelectAll();
                    dlg.BoldButtonForTest.PerformClick();
                    Application.DoEvents();
                    dlg.Close();
                    Application.DoEvents();
                }

                byte[] savedBytes = new QuickNoteRepository(db).LoadById(id2).NoteData;
                bool startsRtf = savedBytes != null && savedBytes.Length > 5
                    && savedBytes[0] == '{' && savedBytes[1] == '\\' && savedBytes[2] == 'r' && savedBytes[3] == 't' && savedBytes[4] == 'f';
                bool rtbReloadOk = false;
                if (startsRtf)
                {
                    using (var probe = new RichTextBox())
                    using (var ms = new MemoryStream(savedBytes))
                    {
                        probe.LoadFile(ms, RichTextBoxStreamType.RichText);
                        probe.Select(0, 5);
                        rtbReloadOk = probe.Text.Trim() == "Tiếng Việt có dấu 100%"
                            && probe.SelectionFont != null && probe.SelectionFont.Bold;
                    }
                }
                ok = legacyEmptyOk && legacyTextOk && startsRtf && rtbReloadOk;
                detail = "legEmpty=" + legacyEmptyOk + ", legText=" + legacyTextOk + ", hdr=" + startsRtf + ", reload=" + rtbReloadOk;
            }
            catch (Exception ex)
            {
                ok = false;
                detail = ex.GetType().Name + ": " + ex.Message;
            }
            Check("GCN-6 (§6.6): đọc RTF mẫu app gốc đúng phông Segoe UI 9; RTF bản mới không BOM và nạp lại bằng RichTextBox khớp chữ/định dạng", ok, SingleLine(detail));
        }

        // Tiêu chí 7: hai theme Cam Nắng & Xanh Biển đúng token, không cắt chữ nút/nhãn, đổi theme không gây ghi thừa, không ghi bảng TLUUVET.
        private static void QuickNote_Criterion7_ThemesAndOnlyQuickNoteWritten(string db, string user2, int logCountBefore)
        {
            bool ok = true;
            var problems = new List<string>();
            try
            {
                int logCountAfter = DbHelper.Read(db, conn =>
                    DbHelper.Int(DbHelper.Scalar(conn, null, "SELECT COUNT(*) FROM TLUUVET WHERE CHUCNANG IS DISTINCT FROM '" + Kazuko_FnB.Services.AuditText.FuncQuickNote + "'")));
                if (logCountAfter != logCountBefore)
                {
                    ok = false;
                    problems.Add("TLUUVET:" + logCountBefore + "->" + logCountAfter);
                }

                UserSession sess = MakeQuickNoteSession(db, user2, "AdminTest", false);
                var repo = new QuickNoteRepository(db);
                QuickNoteRecord before = repo.LoadByIndex(user2, 0);
                DateTime sentinelMod = new DateTime(2020, 1, 2, 9, 0, 0);
                if (before != null)
                {
                    DbHelper.InTransaction(db, (conn, tx) =>
                        DbHelper.Exec(conn, tx, "UPDATE SQUICKNOTE SET TIMEMODIFIED = @T WHERE ID = @I", "@T", sentinelMod, "@I", before.Id));
                }

                ThemeManager.Apply(BuiltInThemes.Orange);
                using (QuickNoteDialog dlg = ShowQuickNoteOffscreen(sess))
                {
                    foreach (ThemeTokens t in new[] { BuiltInThemes.Orange, BuiltInThemes.Ocean })
                    {
                        ThemeManager.Apply(t);
                        Application.DoEvents();
                        if (dlg.BackColor != t.Background)
                            problems.Add(t.Name + ":bg");
                        if (dlg.EditorForTest.BackColor != t.Surface)
                            problems.Add(t.Name + ":ed");
                        if (dlg.DeleteButtonForTest.FillColor != t.Danger || !dlg.DeleteButtonForTest.Font.Bold)
                            problems.Add(t.Name + ":del");
                        if (dlg.InsertTimeButtonForTest.FillColor != t.Primary)
                            problems.Add(t.Name + ":pri");
                        CheckNoClippedButtons(dlg, t.Name, problems);
                    }
                    dlg.Close();
                    Application.DoEvents();
                }

                QuickNoteRecord after = before == null ? null : repo.LoadById(before.Id);
                if (after != null && after.TimeModified != sentinelMod)
                    problems.Add("themeModified");
                ok = ok && problems.Count == 0;
            }
            catch (Exception ex)
            {
                ok = false;
                problems.Add(ex.GetType().Name + ": " + ex.Message);
            }
            Check("GCN-7 (§6.7): hộp Ghi chú nhanh đúng màu 2 theme Cam Nắng/Xanh Biển, không cắt chữ, không ghi thừa ngoài SQUICKNOTE", ok, SingleLine(ok ? "2 theme OK, không cắt chữ" : string.Join(" | ", problems.ToArray())));
        }

        private static void CheckNoClippedButtons(Control root, string themeName, List<string> problems)
        {
            var stack = new Stack<Control>();
            stack.Push(root);
            while (stack.Count > 0)
            {
                Control c = stack.Pop();
                foreach (Control child in c.Controls)
                    stack.Push(child);
                var fb = c as FlatButton;
                if (fb != null && fb.Visible && !string.IsNullOrEmpty(fb.Text))
                {
                    int need = TextRenderer.MeasureText(fb.Text, fb.Font).Width;
                    if (need > fb.Width - 4)
                        problems.Add(themeName + ":clip(" + fb.Text + ":" + need + ">" + fb.Width + ")");
                }
            }
        }
    }
}
